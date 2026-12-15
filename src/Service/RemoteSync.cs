using System;
using System.IO;
using System.Net;
using System.Runtime.Serialization;
using System.Text;
using System.Threading;
using AppGuard.Core;

namespace AppGuard.Service
{
    [DataContract]
    internal class EnrollRequest
    {
        [DataMember] public string DeviceId;
        [DataMember] public string EnrollmentKey;
        [DataMember] public string Computer;
        [DataMember] public string Group;
        [DataMember] public string OsVersion;
        [DataMember] public string AgentVersion;
    }

    [DataContract]
    internal class EnrollResponse
    {
        [DataMember] public string DeviceToken;
    }

    [DataContract]
    internal class Heartbeat
    {
        [DataMember] public string DeviceId;
        [DataMember] public string Computer;
        [DataMember] public string Group;
        [DataMember] public string OsVersion;
        [DataMember] public string AgentVersion;
        [DataMember] public long PolicyRevision;
        [DataMember] public long ServerRevision;
        [DataMember] public bool Enforce;
        [DataMember] public string Time;
        [DataMember] public bool Locked;
        [DataMember] public DeviceInventory Inventory;
        [DataMember] public string LicenseId;
        [DataMember] public string LicenseStatus;
        [DataMember] public int LicenseDaysLeft;
        [DataMember] public string AccountsHash;   // приложените настройки за акаунти (отпечатък, без пароли)
        [DataMember] public string AccountsError;
    }

    [DataContract]
    internal class ManagedAccount
    {
        [DataMember] public string Name;
        [DataMember] public string Password;
        [DataMember] public string Role;   // student | teacher
    }

    [DataContract]
    internal class AccountsConfig
    {
        [DataMember] public string Hash;
        [DataMember] public bool Create;
        [DataMember] public System.Collections.Generic.List<ManagedAccount> Items;
    }

    [DataContract]
    internal class HeartbeatResponse
    {
        [DataMember] public string License;   // лицензът на клиента от конзолата (ако има)
        [DataMember] public AccountsConfig Accounts; // само ако на компютъра не са приложени последните настройки
    }

    [DataContract]
    internal class SnapshotRequest
    {
        [DataMember] public long Revision;
        [DataMember] public Policy Policy;
    }

    [DataContract]
    internal class ServerCommand
    {
        [DataMember] public long Id;
        [DataMember] public string Kind;     // sync | message
        [DataMember] public string Payload;
    }

    [DataContract]
    internal class CommandsResponse
    {
        [DataMember] public ServerCommand[] Commands;
    }

    [DataContract]
    internal class PolicyResponse
    {
        [DataMember] public long Revision;
        [DataMember] public Policy Policy;
    }

    [DataContract]
    internal class ScreenUpload
    {
        [DataMember] public string Jpeg;   // кадър от екрана (JPEG base64)
    }

    [DataContract]
    internal class ScreenResponse
    {
        [DataMember] public bool Keep;     // сървърът още ли иска кадри (учителят гледа ли)
    }

    // Онлайн управление. Протоколът е описан в docs/SERVER-API.md.
    // Работи само ако в настройките е включено "Онлайн управление".
    internal class RemoteSync : IDisposable
    {
        public const string AgentVersion = AppVersion.Current;
        private readonly Guard guard;
        private Timer timer;
        private int busy;
        private DateTime nextRun = DateTime.MinValue;
        private long uploadedRevision = -1;
        private DateTime lastHeartbeat = DateTime.MinValue;
        private int urgent; // има сигнал (забранена дума/сайт) - изпраща се веднага

        public void PushSoon()
        {
            Interlocked.Exchange(ref urgent, 1);
            ThreadPool.QueueUserWorkItem(delegate { Tick(); });
        }
        private volatile bool running = true;
        private Thread commandThread;
        private volatile bool screenOn;   // услугата качва кадри от екрана
        private Thread screenThread;

        public RemoteSync(Guard guard) { this.guard = guard; }

        public void Start()
        {
            // TLS 1.2 / 1.3
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)12288;
            timer = new Timer(delegate { Tick(); }, null, 15000, 15000);
            // Канал за мигновени команди (long polling - само изходяща връзка, без отваряне на портове)
            commandThread = new Thread(CommandLoop);
            commandThread.IsBackground = true;
            commandThread.Name = "server-commands";
            commandThread.Start();
            screenThread = new Thread(ScreenLoop);
            screenThread.IsBackground = true;
            screenThread.Name = "screen-upload";
            screenThread.Start();
        }

        // Качва кадрите от екрана към сървъра, докато учителят гледа. Токенът на устройството
        // остава в услугата - агентът само подава кадрите по канала.
        private void ScreenLoop()
        {
            while (running)
            {
                if (!screenOn) { Thread.Sleep(300); continue; }
                string baseUrl; DeviceInfo dev;
                if (!TryGetServer(out baseUrl, out dev)) { StopScreen(); continue; }
                string frame = guard.TakeScreenFrame();
                if (string.IsNullOrEmpty(frame)) { Thread.Sleep(150); continue; }
                try
                {
                    int status;
                    string body = Http("POST", baseUrl + "/api/v1/devices/" + dev.DeviceId + "/screen", dev.DeviceToken,
                                       Json.Serialize(new ScreenUpload { Jpeg = frame }, false), out status, 15000);
                    if (status == 401) { ResetToken(dev); StopScreen(); continue; }
                    if (status == 200)
                    {
                        ScreenResponse r = Json.Deserialize<ScreenResponse>(body);
                        if (r == null || !r.Keep) { StopScreen(); continue; }
                    }
                    else if (status != 202) { StopScreen(); continue; }
                }
                catch (Exception ex) { if (running) Log.Error("Жив екран: " + ex.Message); StopScreen(); continue; }
                Thread.Sleep(250);
            }
        }

        private void StopScreen()
        {
            screenOn = false;
            guard.SetScreenCapture(false);
        }

        private bool TryGetServer(out string baseUrl, out DeviceInfo dev)
        {
            baseUrl = null; dev = guard.Device;
            ServerSettings s = guard.CurrentPolicy.Server;
            if (s == null || !s.Enabled || string.IsNullOrEmpty(s.Url) || string.IsNullOrEmpty(dev.DeviceToken)) return false;
            baseUrl = s.Url.TrimEnd('/');
            return true;
        }

        private void CommandLoop()
        {
            while (running)
            {
                string baseUrl; DeviceInfo dev;
                if (!TryGetServer(out baseUrl, out dev)) { Thread.Sleep(5000); continue; }
                try
                {
                    int status;
                    string body = Http("GET", baseUrl + "/api/v1/devices/" + dev.DeviceId + "/commands?wait=50", dev.DeviceToken, null, out status, 75000);
                    if (status == 401) { Thread.Sleep(10000); continue; }
                    if (status != 200) { Thread.Sleep(10000); continue; }
                    CommandsResponse r = Json.Deserialize<CommandsResponse>(body);
                    if (r.Commands == null) continue;
                    foreach (ServerCommand c in r.Commands) Execute(c);
                }
                catch (Exception ex)
                {
                    if (running) { Log.Error("Команди от сървъра: " + ex.Message); Thread.Sleep(15000); }
                }
            }
        }

        private void Execute(ServerCommand c)
        {
            Log.Info("Команда от сървъра: " + c.Kind);
            if (c.Kind == "sync")
            {
                nextRun = DateTime.MinValue;
                ThreadPool.QueueUserWorkItem(delegate { Tick(); });
            }
            else if (c.Kind == "message")
            {
                string text = PayloadText(c);
                if (text.Length > 0) guard.ShowMessage(text);
            }
            else if (c.Kind == "lock") { guard.SetLocked(true, PayloadText(c)); Resync(); }
            else if (c.Kind == "unlock") { guard.SetLocked(false, null); Resync(); }
            else if (c.Kind == "screen_start") { guard.SetScreenCapture(true); screenOn = true; }
            else if (c.Kind == "screen_stop") StopScreen();
            else if (c.Kind == "lockscreen") guard.LockWorkstations();
            else if (c.Kind == "logoff") guard.LogoffUsers();
            else if (c.Kind == "restart" || c.Kind == "shutdown")
            {
                int delay;
                if (!int.TryParse(PayloadText(c), out delay)) delay = 60;
                guard.Restart(c.Kind == "shutdown", delay);
            }
            else Log.Error("Непозната команда: " + c.Kind);
        }

        // Веднага изпраща новото състояние към сървъра.
        private void Resync()
        {
            nextRun = DateTime.MinValue;
            ThreadPool.QueueUserWorkItem(delegate { Tick(); });
        }

        private static string PayloadText(ServerCommand c)
        {
            string text = c.Payload ?? "";
            // Payload идва като JSON низ
            if (text.StartsWith("\"")) { try { text = Json.Deserialize<string>(text); } catch { } }
            return text;
        }

        private void Tick()
        {
            if (Interlocked.Exchange(ref busy, 1) == 1) return;
            bool now = Interlocked.Exchange(ref urgent, 0) == 1; // взима се веднага, иначе би се въртяло безкрайно
            try
            {
                Policy p = guard.CurrentPolicy;
                ServerSettings s = p.Server;
                if (s == null || !s.Enabled || string.IsNullOrEmpty(s.Url)) return;
                bool full = DateTime.UtcNow >= nextRun;
                bool beat = (DateTime.UtcNow - lastHeartbeat).TotalSeconds >= 60;
                if (!full && !beat && !now) return;
                if (full) nextRun = DateTime.UtcNow.AddSeconds(Math.Max(30, s.SyncIntervalSeconds));

                string baseUrl = s.Url.TrimEnd('/');
                Uri u;
                if (!Uri.TryCreate(baseUrl, UriKind.Absolute, out u) || (u.Scheme != "https" && !u.IsLoopback))
                {
                    Log.Error("Онлайн управление: адресът трябва да започва с https://");
                    return;
                }

                DeviceInfo dev = guard.Device;
                if (string.IsNullOrEmpty(dev.DeviceToken))
                {
                    if (!Enroll(baseUrl, s, dev)) return;
                }

                if (full || beat)
                {
                    SendHeartbeat(baseUrl, dev, p);
                    lastHeartbeat = DateTime.UtcNow;
                }
                if (!full)
                {
                    if (now) PushEvents(baseUrl, dev);
                    return;
                }  // състоянието и информацията се изпращат всяка минута, останалото - по разписание
                PullPolicy(baseUrl, dev, p);
                PushSnapshot(baseUrl, dev, guard.CurrentPolicy);
                PushEvents(baseUrl, dev);
            }
            catch (Exception ex) { Log.Error("Онлайн управление: " + ex.Message); }
            finally
            {
                Interlocked.Exchange(ref busy, 0);
                // Сигнал, пристигнал докато е течала синхронизация
                if (Thread.VolatileRead(ref urgent) == 1) ThreadPool.QueueUserWorkItem(delegate { Tick(); });
            }
        }

        private bool Enroll(string baseUrl, ServerSettings s, DeviceInfo dev)
        {
            EnrollRequest req = new EnrollRequest();
            req.DeviceId = dev.DeviceId;
            req.EnrollmentKey = s.EnrollmentKey;
            req.Computer = Environment.MachineName;
            req.Group = s.Group;
            req.OsVersion = Environment.OSVersion.VersionString;
            req.AgentVersion = AgentVersion;
            int status;
            string body = Http("POST", baseUrl + "/api/v1/enroll", null, Json.Serialize(req, false), out status);
            if (status != 200 && status != 201) { Log.Error("Регистрацията е отказана (HTTP " + status + ")."); return false; }
            EnrollResponse r = Json.Deserialize<EnrollResponse>(body);
            if (string.IsNullOrEmpty(r.DeviceToken)) return false;
            dev.DeviceToken = r.DeviceToken;
            dev.EnrolledAt = DateTime.UtcNow.ToString("o");
            DeviceStore.Save(dev);
            Log.Info("Компютърът е регистриран в сървъра.");
            return true;
        }

        private void SendHeartbeat(string baseUrl, DeviceInfo dev, Policy p)
        {
            Heartbeat hb = new Heartbeat();
            hb.DeviceId = dev.DeviceId;
            hb.Computer = Environment.MachineName;
            hb.Group = p.Server.Group;
            hb.OsVersion = Environment.OSVersion.VersionString;
            hb.AgentVersion = AgentVersion;
            hb.PolicyRevision = p.Revision;
            hb.ServerRevision = p.ServerRevision;
            hb.Enforce = guard.IsEnforcing;
            hb.Time = DateTime.UtcNow.ToString("o");
            hb.Locked = guard.IsLocked;
            hb.Inventory = Inventory.Collect(guard.AgentCount);
            LicenseState lic = guard.License;
            if (lic != null)
            {
                hb.LicenseStatus = lic.Code;
                hb.LicenseId = lic.Info != null ? lic.Info.Id : null;
                hb.LicenseDaysLeft = lic.DaysLeft == int.MaxValue ? -1 : lic.DaysLeft;
            }
            hb.AccountsHash = guard.AccountsHashForServer;
            hb.AccountsError = guard.AccountsError;
            int status;
            string body = Http("POST", baseUrl + "/api/v1/devices/" + dev.DeviceId + "/heartbeat", dev.DeviceToken, Json.Serialize(hb, false), out status);
            if (status == 401) { ResetToken(dev); return; }
            if (status == 200 && !string.IsNullOrEmpty(body))
            {
                try
                {
                    HeartbeatResponse r = Json.Deserialize<HeartbeatResponse>(body);
                    if (r != null && !string.IsNullOrEmpty(r.License)) guard.InstallLicense(r.License);
                    if (r != null && r.Accounts != null) guard.ApplyAccounts(r.Accounts);
                }
                catch (Exception ex) { Log.Error("Отговор на сървъра: " + ex.Message); }
            }
        }

        private void PullPolicy(string baseUrl, DeviceInfo dev, Policy p)
        {
            int status;
            string body = Http("GET", baseUrl + "/api/v1/devices/" + dev.DeviceId + "/policy?since=" + p.ServerRevision, dev.DeviceToken, null, out status);
            if (status == 401) { ResetToken(dev); return; }
            if (status != 200 || string.IsNullOrEmpty(body)) return; // 204/304 = няма промени
            PolicyResponse r = Json.Deserialize<PolicyResponse>(body);
            if (r.Policy == null || r.Revision == p.ServerRevision) return;
            guard.ApplyServerPolicy(r.Policy, r.Revision);
            Log.Info("Получена нова политика от сървъра (версия " + r.Revision + ").");
        }

        // Изпраща текущите локални настройки (без паролата), за да могат да се копират в група.
        private void PushSnapshot(string baseUrl, DeviceInfo dev, Policy p)
        {
            if (p.Revision == uploadedRevision) return;
            Policy copy = Json.Deserialize<Policy>(Json.Serialize(p, false));
            copy.AdminPasswordHash = null;
            copy.Server = null;
            SnapshotRequest req = new SnapshotRequest();
            req.Revision = p.Revision;
            req.Policy = copy;
            int status;
            Http("POST", baseUrl + "/api/v1/devices/" + dev.DeviceId + "/snapshot", dev.DeviceToken, Json.Serialize(req, false), out status);
            if (status >= 200 && status < 300) uploadedRevision = p.Revision;
        }

        private void PushEvents(string baseUrl, DeviceInfo dev)
        {
            string sending = Paths.OutboxFile + ".sending";
            if (!File.Exists(sending))
            {
                if (!File.Exists(Paths.OutboxFile)) return;
                File.Move(Paths.OutboxFile, sending);
            }
            string[] lines = File.ReadAllLines(sending, Encoding.UTF8);
            StringBuilder sb = new StringBuilder("[");
            bool first = true;
            foreach (string l in lines)
            {
                if (l.Trim().Length == 0) continue;
                if (!first) sb.Append(',');
                sb.Append(l);
                first = false;
            }
            sb.Append(']');
            if (first) { File.Delete(sending); return; }
            int status;
            Http("POST", baseUrl + "/api/v1/devices/" + dev.DeviceId + "/events", dev.DeviceToken, sb.ToString(), out status);
            if (status >= 200 && status < 300) File.Delete(sending);
        }

        private void ResetToken(DeviceInfo dev)
        {
            Log.Error("Сървърът отказа достъп - нужна е нова регистрация.");
            dev.DeviceToken = null;
            DeviceStore.Save(dev);
        }

        private static string Http(string method, string url, string token, string body, out int status)
        {
            return Http(method, url, token, body, out status, 20000);
        }

        private static string Http(string method, string url, string token, string body, out int status, int timeoutMs)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = method;
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            req.UserAgent = "AppGuard/" + AgentVersion;
            req.Accept = "application/json";
            if (!string.IsNullOrEmpty(token)) req.Headers["Authorization"] = "Bearer " + token;
            if (body != null)
            {
                byte[] data = Encoding.UTF8.GetBytes(body);
                req.ContentType = "application/json; charset=utf-8";
                req.ContentLength = data.Length;
                using (Stream s = req.GetRequestStream()) s.Write(data, 0, data.Length);
            }
            HttpWebResponse resp;
            try { resp = (HttpWebResponse)req.GetResponse(); }
            catch (WebException wex)
            {
                resp = wex.Response as HttpWebResponse;
                if (resp == null) throw;
            }
            using (resp)
            {
                status = (int)resp.StatusCode;
                using (StreamReader r = new StreamReader(resp.GetResponseStream(), Encoding.UTF8)) return r.ReadToEnd();
            }
        }

        public void Dispose()
        {
            running = false;
            if (timer != null) timer.Dispose();
        }
    }
}
