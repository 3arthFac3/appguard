using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace AppGuard.Core
{
    // Информация за стартиран процес.
    public class ProcessSubject
    {
        public int ProcessId;
        public int SessionId;
        public string Path;
        public string UserSid;
        public string UserName;
        public List<string> GroupSids = new List<string>();
        public bool IsAdministrator;
    }

    public class Decision
    {
        public bool Allowed;
        public string Reason;
        public Profile Profile;
    }

    // Решава дали даден процес може да работи според политиката.
    public class PolicyEngine
    {
        private readonly Policy policy;
        private readonly string installDir;
        private readonly string windowsDir;
        private readonly List<string> windowsWritable = new List<string>();

        // Подпапки на Windows, в които обикновен потребител може да записва файлове.
        // Те НЕ се разрешават автоматично (известен начин за заобикаляне на подобни защити).
        private static readonly string[] WindowsWritableRelative = new string[]
        {
            @"Temp\", @"Tasks\", @"tracing\", @"debug\", @"PLA\", @"Registration\CRMLog\",
            @"System32\Tasks\", @"System32\Tasks_Migrated\", @"System32\spool\drivers\color\",
            @"System32\spool\PRINTERS\", @"System32\spool\SERVERS\", @"System32\Microsoft\Crypto\RSA\MachineKeys\",
            @"System32\FxsTmp\", @"System32\com\dmp\", @"System32\LogFiles\",
            @"SysWOW64\Tasks\", @"SysWOW64\FxsTmp\", @"SysWOW64\com\dmp\"
        };

        public PolicyEngine(Policy policy, string installDir)
        {
            this.policy = policy;
            this.installDir = EnsureSlash(installDir);
            windowsDir = EnsureSlash(Environment.GetFolderPath(Environment.SpecialFolder.Windows));
            foreach (string rel in WindowsWritableRelative) windowsWritable.Add(windowsDir + rel);
        }

        public Policy Policy { get { return policy; } }

        public static string EnsureSlash(string dir)
        {
            if (string.IsNullOrEmpty(dir)) return dir;
            return dir.EndsWith("\\") ? dir : dir + "\\";
        }

        public static string NormalizePath(string p)
        {
            if (string.IsNullOrEmpty(p)) return p;
            if (p.StartsWith(@"\\?\")) p = p.Substring(4);
            try { p = System.IO.Path.GetFullPath(p); } catch { }
            return p;
        }

        // Само реални потребители: локални/домейн (S-1-5-21-…) и Microsoft Entra ID (S-1-12-1-…).
        // SYSTEM, LOCAL SERVICE, NETWORK SERVICE, DWM, UMFD и т.н. не се ограничават.
        public static bool IsInteractiveUserSid(string sid)
        {
            if (string.IsNullOrEmpty(sid)) return false;
            return sid.StartsWith("S-1-5-21-") || sid.StartsWith("S-1-12-1-");
        }

        // Само за тестове: всички потребители се третират с този профил.
        public string ForceProfileId;

        public Profile ResolveProfile(ProcessSubject s)
        {
            if (ForceProfileId != null) return policy.FindProfile(ForceProfileId);
            // 1) Изрично зададен профил за потребителя
            foreach (UserAssignment a in policy.Assignments)
                if (!a.IsGroup && (string.IsNullOrEmpty(a.Sid)
                        ? AccountMatches(a.Account, s.UserName)
                        : string.Equals(a.Sid, s.UserSid, StringComparison.OrdinalIgnoreCase)))
                {
                    Profile p = policy.FindProfile(a.ProfileId);
                    if (p != null) return p;
                }
            // 2) Профил по група
            foreach (UserAssignment a in policy.Assignments)
                if (a.IsGroup && s.GroupSids.Contains(a.Sid))
                {
                    Profile p = policy.FindProfile(a.ProfileId);
                    if (p != null) return p;
                }
            // 3) Администратори на компютъра
            if (s.IsAdministrator)
            {
                Profile p = policy.FindProfile(policy.AdministratorsProfileId);
                if (p != null) return p;
            }
            // 4) Всички останали
            Profile d = policy.FindProfile(policy.DefaultProfileId);
            if (d != null) return d;
            foreach (Profile p in policy.Profiles) if (!p.IsBase && p.IsRestricted) return p;
            return null;
        }

        // "Uchitel" или ".\Uchitel" съвпада с "PC01\Uchitel" на всеки компютър; "DOMAIN\user" - точно.
        public static bool AccountMatches(string account, string userName)
        {
            if (string.IsNullOrEmpty(account) || string.IsNullOrEmpty(userName)) return false;
            string a = account.Trim();
            if (a.StartsWith(".\\")) a = a.Substring(2);
            if (a.IndexOf('\\') >= 0) return string.Equals(a, userName, StringComparison.OrdinalIgnoreCase);
            int i = userName.LastIndexOf('\\');
            return string.Equals(a, i >= 0 ? userName.Substring(i + 1) : userName, StringComparison.OrdinalIgnoreCase);
        }

        public Decision Evaluate(ProcessSubject s)
        {
            Decision d = new Decision();
            d.Allowed = true;
            if (string.IsNullOrEmpty(s.Path)) { d.Reason = "no-path"; return d; }
            if (!IsInteractiveUserSid(s.UserSid)) { d.Reason = "system-account"; return d; }

            Profile profile = ResolveProfile(s);
            d.Profile = profile;
            if (profile == null || !profile.IsRestricted) { d.Reason = "unrestricted-profile"; return d; }

            string path = NormalizePath(s.Path);
            string file = System.IO.Path.GetFileName(path);

            if (path.StartsWith(installDir, StringComparison.OrdinalIgnoreCase)) { d.Reason = "appguard"; return d; }

            // Системни инструменти (cmd, PowerShell, regedit…) - блокират се, ако профилът го изисква
            if (profile.BlockSystemTools && profile.SystemTools != null)
            {
                foreach (string tool in profile.SystemTools)
                    if (string.Equals(tool.Trim(), file, StringComparison.OrdinalIgnoreCase))
                    {
                        d.Allowed = false; d.Reason = "system-tool"; return d;
                    }
            }

            // Самият Windows е разрешен, без подпапките, в които потребителите могат да пишат
            if (path.StartsWith(windowsDir, StringComparison.OrdinalIgnoreCase))
            {
                bool writable = false;
                foreach (string w in windowsWritable)
                    if (path.StartsWith(w, StringComparison.OrdinalIgnoreCase)) { writable = true; break; }
                if (!writable) { d.Reason = "windows"; return d; }
            }

            AppRule hit = MatchRules(profile, path);
            if (hit == null)
            {
                Profile baseP = policy.BaseProfile;
                if (baseP != null) hit = MatchRules(baseP, path);
            }
            if (hit != null) { d.Reason = "rule:" + hit.Name; return d; }

            d.Allowed = false;
            d.Reason = "not-allowed";
            return d;
        }

        private AppRule MatchRules(Profile p, string path)
        {
            foreach (AppRule r in p.Rules)
            {
                if (!r.Enabled || string.IsNullOrEmpty(r.Value)) continue;
                if (Matches(r, path)) return r;
            }
            return null;
        }

        public static bool Matches(AppRule r, string path)
        {
            switch (r.Type)
            {
                case RuleType.Path:
                    return string.Equals(NormalizePath(Environment.ExpandEnvironmentVariables(r.Value)), path, StringComparison.OrdinalIgnoreCase);
                case RuleType.Folder:
                    return path.StartsWith(Environment.ExpandEnvironmentVariables(r.Value), StringComparison.OrdinalIgnoreCase);
                case RuleType.Hash:
                    string h = FileIdentity.Sha256(path);
                    return h != null && string.Equals(h, r.Value.Trim(), StringComparison.OrdinalIgnoreCase);
                case RuleType.Publisher:
                    string subj = FileIdentity.VerifiedPublisher(path);
                    return !string.IsNullOrEmpty(subj) && subj.IndexOf(r.Value.Trim(), StringComparison.OrdinalIgnoreCase) >= 0;
            }
            return false;
        }
    }

    // Отпечатък (SHA-256) и проверен цифров подпис на файл, с кеширане.
    public static class FileIdentity
    {
        private static readonly Dictionary<string, string> hashCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        private static readonly Dictionary<string, string> pubCache = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        private static string Key(string path)
        {
            FileInfo fi = new FileInfo(path);
            if (!fi.Exists) return null;
            return path + "|" + fi.Length + "|" + fi.LastWriteTimeUtc.Ticks;
        }

        public static string Sha256(string path)
        {
            try
            {
                string key = Key(path);
                if (key == null) return null;
                lock (hashCache)
                {
                    string cached;
                    if (hashCache.TryGetValue(key, out cached)) return cached;
                }
                string hex;
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (SHA256 sha = SHA256.Create())
                    hex = BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "");
                lock (hashCache)
                {
                    if (hashCache.Count > 5000) hashCache.Clear();
                    hashCache[key] = hex;
                }
                return hex;
            }
            catch { return null; }
        }

        // Връща Subject на сертификата, само ако подписът е валиден (WinVerifyTrust).
        public static string VerifiedPublisher(string path)
        {
            try
            {
                string key = Key(path);
                if (key == null) return null;
                lock (pubCache)
                {
                    string cached;
                    if (pubCache.TryGetValue(key, out cached)) return cached;
                }
                string subject = "";
                if (WinTrust.Verify(path))
                {
                    try { subject = X509Certificate.CreateFromSignedFile(path).Subject; } catch { subject = ""; }
                }
                lock (pubCache)
                {
                    if (pubCache.Count > 5000) pubCache.Clear();
                    pubCache[key] = subject;
                }
                return subject;
            }
            catch { return null; }
        }

        // От "CN=Mozilla Corporation, O=Mozilla Corporation, L=..." връща "O=Mozilla Corporation".
        public static string OrganizationPart(string subject)
        {
            if (string.IsNullOrEmpty(subject)) return null;
            foreach (string part in subject.Split(','))
            {
                string t = part.Trim();
                if (t.StartsWith("O=", StringComparison.OrdinalIgnoreCase)) return t;
            }
            foreach (string part in subject.Split(','))
            {
                string t = part.Trim();
                if (t.StartsWith("CN=", StringComparison.OrdinalIgnoreCase)) return t;
            }
            return subject;
        }
    }

    internal static class WinTrust
    {
        private static readonly Guid ActionGenericVerifyV2 = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WINTRUST_FILE_INFO
        {
            public uint cbStruct;
            public string pcwszFilePath;
            public IntPtr hFile;
            public IntPtr pgKnownSubject;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct WINTRUST_DATA
        {
            public uint cbStruct;
            public IntPtr pPolicyCallbackData;
            public IntPtr pSIPClientData;
            public uint dwUIChoice;
            public uint fdwRevocationChecks;
            public uint dwUnionChoice;
            public IntPtr pFile;
            public uint dwStateAction;
            public IntPtr hWVTStateData;
            public IntPtr pwszURLReference;
            public uint dwProvFlags;
            public uint dwUIContext;
            public IntPtr pSignatureSettings;
        }

        [DllImport("wintrust.dll", CharSet = CharSet.Unicode)]
        private static extern int WinVerifyTrust(IntPtr hwnd, [MarshalAs(UnmanagedType.LPStruct)] Guid pgActionID, IntPtr pWVTData);

        public static bool Verify(string path)
        {
            WINTRUST_FILE_INFO fi = new WINTRUST_FILE_INFO();
            fi.cbStruct = (uint)Marshal.SizeOf(typeof(WINTRUST_FILE_INFO));
            fi.pcwszFilePath = path;
            IntPtr pFile = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(WINTRUST_FILE_INFO)));
            IntPtr pData = IntPtr.Zero;
            try
            {
                Marshal.StructureToPtr(fi, pFile, false);
                WINTRUST_DATA wd = new WINTRUST_DATA();
                wd.cbStruct = (uint)Marshal.SizeOf(typeof(WINTRUST_DATA));
                wd.dwUIChoice = 2;            // WTD_UI_NONE
                wd.fdwRevocationChecks = 0;   // WTD_REVOKE_NONE
                wd.dwUnionChoice = 1;         // WTD_CHOICE_FILE
                wd.pFile = pFile;
                wd.dwStateAction = 0;
                wd.dwProvFlags = 0x00001000;  // WTD_CACHE_ONLY_URL_RETRIEVAL (без мрежа)
                pData = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(WINTRUST_DATA)));
                Marshal.StructureToPtr(wd, pData, false);
                return WinVerifyTrust(IntPtr.Zero, ActionGenericVerifyV2, pData) == 0;
            }
            finally
            {
                Marshal.FreeHGlobal(pFile);
                if (pData != IntPtr.Zero) Marshal.FreeHGlobal(pData);
            }
        }
    }
}
