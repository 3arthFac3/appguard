using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;

namespace AppGuard.Core
{
    public static class Json
    {
        public static string Serialize<T>(T obj, bool indent)
        {
            DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(T));
            using (MemoryStream ms = new MemoryStream())
            {
                using (var w = JsonReaderWriterFactory.CreateJsonWriter(ms, Encoding.UTF8, false, indent))
                {
                    ser.WriteObject(w, obj);
                    w.Flush();
                }
                return Encoding.UTF8.GetString(ms.ToArray());
            }
        }

        public static T Deserialize<T>(string json)
        {
            DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(T));
            using (MemoryStream ms = new MemoryStream(Encoding.UTF8.GetBytes(json)))
            {
                return (T)ser.ReadObject(ms);
            }
        }
    }

    public static class Paths
    {
        public static string DataDir
        {
            get
            {
                string over = Environment.GetEnvironmentVariable("APPGUARD_DATA");
                if (!string.IsNullOrEmpty(over)) return over;
                return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "AppGuard");
            }
        }
        public static string PolicyFile { get { return Path.Combine(DataDir, "policy.json"); } }
        public static string DeviceFile { get { return Path.Combine(DataDir, "device.json"); } }
        public static string LogDir { get { return Path.Combine(DataDir, "logs"); } }
        public static string OutboxFile { get { return Path.Combine(DataDir, "outbox.jsonl"); } }
        public static string StateFile { get { return Path.Combine(DataDir, "state.json"); } }
        public const string PipeName = "AppGuard.Notify";
        public const string ServiceName = "AppGuard";
    }

    public static class PolicyStore
    {
        private static readonly object Sync = new object();

        public static Policy Load()
        {
            lock (Sync)
            {
                string f = Paths.PolicyFile;
                if (!File.Exists(f))
                {
                    Policy def = DefaultPolicy.Create();
                    def.Normalize();
                    return def;
                }
                Policy p = Json.Deserialize<Policy>(File.ReadAllText(f, Encoding.UTF8));
                p.Normalize();
                return p;
            }
        }

        public static bool Exists { get { return File.Exists(Paths.PolicyFile); } }

        public static void Save(Policy p, string updatedBy)
        {
            lock (Sync)
            {
                EnsureDataDir();
                p.Revision++;
                p.UpdatedAt = DateTime.UtcNow.ToString("o");
                p.UpdatedBy = updatedBy;
                string tmp = Paths.PolicyFile + ".tmp";
                File.WriteAllText(tmp, Json.Serialize(p, true), new UTF8Encoding(false));
                if (File.Exists(Paths.PolicyFile)) File.Replace(tmp, Paths.PolicyFile, null);
                else File.Move(tmp, Paths.PolicyFile);
            }
        }

        // Папката с данни е достъпна само за SYSTEM и администраторите.
        public static void EnsureDataDir()
        {
            string dir = Paths.DataDir;
            if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
            if (!Directory.Exists(Paths.LogDir)) Directory.CreateDirectory(Paths.LogDir);
            if (Environment.GetEnvironmentVariable("APPGUARD_DATA") != null) return; // тестов режим
            try
            {
                DirectorySecurity ds = new DirectorySecurity();
                ds.SetAccessRuleProtection(true, false);
                InheritanceFlags inh = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;
                ds.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), FileSystemRights.FullControl, inh, PropagationFlags.None, AccessControlType.Allow));
                ds.AddAccessRule(new FileSystemAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null), FileSystemRights.FullControl, inh, PropagationFlags.None, AccessControlType.Allow));
                Directory.SetAccessControl(dir, ds);
            }
            catch (Exception ex) { Log.Error("ACL на папката с данни: " + ex.Message); }
        }
    }

    public static class DeviceStore
    {
        public static DeviceInfo LoadOrCreate()
        {
            try
            {
                if (File.Exists(Paths.DeviceFile))
                {
                    DeviceInfo d = Json.Deserialize<DeviceInfo>(File.ReadAllText(Paths.DeviceFile, Encoding.UTF8));
                    if (!string.IsNullOrEmpty(d.DeviceId)) return d;
                }
            }
            catch (Exception ex) { Log.Error("device.json: " + ex.Message); }
            DeviceInfo n = new DeviceInfo();
            n.DeviceId = Guid.NewGuid().ToString();
            Save(n);
            return n;
        }

        public static void Save(DeviceInfo d)
        {
            PolicyStore.EnsureDataDir();
            File.WriteAllText(Paths.DeviceFile, Json.Serialize(d, true), new UTF8Encoding(false));
        }
    }

    public static class Password
    {
        private const int Iterations = 100000;

        public static string Hash(string password)
        {
            byte[] salt = new byte[16];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create()) rng.GetBytes(salt);
            byte[] hash;
            using (Rfc2898DeriveBytes kdf = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256)) hash = kdf.GetBytes(32);
            return "pbkdf2-sha256$" + Iterations + "$" + Convert.ToBase64String(salt) + "$" + Convert.ToBase64String(hash);
        }

        public static bool Verify(string password, string stored)
        {
            if (string.IsNullOrEmpty(stored) || password == null) return false;
            string[] parts = stored.Split('$');
            if (parts.Length != 4) return false;
            int it = int.Parse(parts[1]);
            byte[] salt = Convert.FromBase64String(parts[2]);
            byte[] expected = Convert.FromBase64String(parts[3]);
            byte[] actual;
            using (Rfc2898DeriveBytes kdf = new Rfc2898DeriveBytes(password, salt, it, HashAlgorithmName.SHA256)) actual = kdf.GetBytes(expected.Length);
            int diff = 0;
            for (int i = 0; i < expected.Length; i++) diff |= expected[i] ^ actual[i];
            return diff == 0;
        }
    }

    // Дневници: service.log (диагностика) и events-ГГГГ-ММ.jsonl (блокирани програми).
    public static class Log
    {
        private static readonly object Sync = new object();
        public static bool Console;

        public static void Info(string msg) { Write("INFO ", msg); }
        public static void Error(string msg) { Write("ERROR", msg); }

        private static void Write(string level, string msg)
        {
            string line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + level + " " + msg;
            if (Console) System.Console.WriteLine(line);
            try
            {
                lock (Sync)
                {
                    if (!Directory.Exists(Paths.LogDir)) Directory.CreateDirectory(Paths.LogDir);
                    string f = Path.Combine(Paths.LogDir, "service.log");
                    FileInfo fi = new FileInfo(f);
                    if (fi.Exists && fi.Length > 5 * 1024 * 1024)
                    {
                        string old = f + ".1";
                        if (File.Exists(old)) File.Delete(old);
                        File.Move(f, old);
                    }
                    File.AppendAllText(f, line + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch { }
        }

        public static void Event(GuardEvent e)
        {
            string json = Json.Serialize(e, false);
            try
            {
                lock (Sync)
                {
                    if (!Directory.Exists(Paths.LogDir)) Directory.CreateDirectory(Paths.LogDir);
                    File.AppendAllText(Path.Combine(Paths.LogDir, "events-" + DateTime.Now.ToString("yyyy-MM") + ".jsonl"), json + "\n", Encoding.UTF8);
                    // Опашка за изпращане към сървъра (когато онлайн управлението е включено).
                    FileInfo ob = new FileInfo(Paths.OutboxFile);
                    if (!ob.Exists || ob.Length < 10 * 1024 * 1024)
                        File.AppendAllText(Paths.OutboxFile, json + "\n", Encoding.UTF8);
                }
            }
            catch { }
        }

        public static List<GuardEvent> ReadRecentEvents(int max)
        {
            List<GuardEvent> list = new List<GuardEvent>();
            if (!Directory.Exists(Paths.LogDir)) return list;
            string[] files = Directory.GetFiles(Paths.LogDir, "events-*.jsonl");
            Array.Sort(files);
            for (int i = files.Length - 1; i >= 0 && list.Count < max; i--)
            {
                string[] lines;
                try { lines = File.ReadAllLines(files[i], Encoding.UTF8); } catch { continue; }
                for (int j = lines.Length - 1; j >= 0 && list.Count < max; j--)
                {
                    if (lines[j].Trim().Length == 0) continue;
                    try { list.Add(Json.Deserialize<GuardEvent>(lines[j])); } catch { }
                }
            }
            return list;
        }
    }
}
