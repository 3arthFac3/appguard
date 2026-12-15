using System;
using System.Collections.Generic;
using System.Text;
using Microsoft.Win32;
using AppGuard.Core;

namespace AppGuard.Service
{
    // Уеб филтър чрез официалните политики на Chrome, Edge и Brave, записани за конкретния потребител
    // (HKEY_USERS\<SID>\Software\Policies). Потребителят не може да ги промени - ключът е само за четене за него.
    // Браузърът сам показва страница "Блокирано от администратора".
    internal static class BrowserPolicy
    {
        private class Browser
        {
            public string Key, Private, PrivateValueOff;
            public bool Bing, Tor;
            public Browser(string key, string priv, bool bing, bool tor) { Key = key; Private = priv; Bing = bing; Tor = tor; }
        }

        private static readonly Browser[] Browsers =
        {
            new Browser(@"Google\Chrome", "IncognitoModeAvailability", false, false),
            new Browser(@"Microsoft\Edge", "InPrivateModeAvailability", true, false),
            new Browser(@"BraveSoftware\Brave", "IncognitoModeAvailability", false, true),
        };

        // Стойностите, които управляваме (всичко останало в ключа не се пипа).
        private static readonly string[] OwnedValues =
        {
            "IncognitoModeAvailability", "InPrivateModeAvailability", "BrowserGuestModeEnabled",
            "ForceGoogleSafeSearch", "ForceBingSafeSearch", "ForceYouTubeRestrict", "TorDisabled",
        };

        private static readonly Dictionary<string, string> applied = new Dictionary<string, string>();

        public static void Reset() { lock (applied) applied.Clear(); }

        // Нормализира запис от списъка: "https://www.YouTube.com/" -> "www.youtube.com"
        public static string NormalizeSite(string s)
        {
            if (s == null) return null;
            s = s.Trim().ToLowerInvariant();
            int i = s.IndexOf("://", StringComparison.Ordinal);
            if (i >= 0) s = s.Substring(i + 3);
            s = s.TrimEnd('/');
            if (s.Length == 0 || s.IndexOf(' ') >= 0 || s.Length > 500) return null;
            return s;
        }

        public static List<string> NormalizeList(IEnumerable<string> list)
        {
            List<string> r = new List<string>();
            if (list == null) return r;
            foreach (string s in list)
            {
                string n = NormalizeSite(s);
                if (n != null && !r.Contains(n)) r.Add(n);
            }
            return r;
        }

        private static RegistryKey OpenPoliciesRoot(string sid)
        {
            string testRoot = Environment.GetEnvironmentVariable("APPGUARD_REGROOT"); // за тестове без администраторски права
            if (!string.IsNullOrEmpty(testRoot))
                return Registry.CurrentUser.CreateSubKey(testRoot + "\\" + sid + "\\Software\\Policies");
            using (RegistryKey user = Registry.Users.OpenSubKey(sid + "\\Software", true))
            {
                if (user == null) return null; // профилът на потребителя не е зареден
                return user.CreateSubKey("Policies");
            }
        }

        // Връща true, ако правилата са променени (тогава браузърът трябва да ги презареди).
        public static bool Apply(string sid, Profile p)
        {
            if (string.IsNullOrEmpty(sid)) return false;
            bool on = p != null && p.WebFilter;
            List<string> blocked = on ? NormalizeList(p.BlockedSites) : new List<string>();
            List<string> allowed = on ? NormalizeList(p.AllowedSites) : new List<string>();
            if (on && p.AllowOnlyListed) blocked = new List<string>(new[] { "*" });

            StringBuilder fp = new StringBuilder();
            fp.Append(on).Append('|').Append(on && p.SafeSearch).Append('|').Append(on && p.BlockPrivateBrowsing).Append('|')
              .Append(string.Join(",", blocked)).Append('|').Append(string.Join(",", allowed));
            string fingerprint = fp.ToString();
            lock (applied)
            {
                string prev;
                if (applied.TryGetValue(sid, out prev) && prev == fingerprint) return false;
            }

            try
            {
                using (RegistryKey root = OpenPoliciesRoot(sid))
                {
                    if (root == null) return false;
                    foreach (Browser b in Browsers)
                    {
                        if (!on)
                        {
                            using (RegistryKey k = root.OpenSubKey(b.Key, true))
                            {
                                if (k == null) continue;
                                foreach (string v in OwnedValues) k.DeleteValue(v, false);
                                k.DeleteSubKeyTree("URLBlocklist", false);
                                k.DeleteSubKeyTree("URLAllowlist", false);
                            }
                            continue;
                        }
                        using (RegistryKey k = root.CreateSubKey(b.Key))
                        {
                            WriteList(k, "URLBlocklist", blocked);
                            WriteList(k, "URLAllowlist", allowed);
                            SetDword(k, b.Private, p.BlockPrivateBrowsing ? 1 : -1);
                            SetDword(k, "BrowserGuestModeEnabled", p.BlockPrivateBrowsing ? 0 : -1);
                            if (b.Tor) SetDword(k, "TorDisabled", p.BlockPrivateBrowsing ? 1 : -1);
                            SetDword(k, "ForceGoogleSafeSearch", p.SafeSearch ? 1 : -1);
                            SetDword(k, "ForceYouTubeRestrict", p.SafeSearch ? 1 : -1);
                            if (b.Bing) SetDword(k, "ForceBingSafeSearch", p.SafeSearch ? 2 : -1);
                        }
                    }
                }
                lock (applied) applied[sid] = fingerprint;
                Log.Info("Уеб филтър " + (on ? "приложен (" + blocked.Count + " забранени, " + allowed.Count + " разрешени)" : "премахнат") +
                         " за " + sid);
                return true;
            }
            catch (Exception ex)
            {
                lock (applied) applied[sid] = fingerprint; // не опитваме всеки 10 секунди
                Log.Error("Уеб филтър за " + sid + ": " + ex.Message);
                return false;
            }
        }

        private static void SetDword(RegistryKey k, string name, int value)
        {
            if (value < 0) k.DeleteValue(name, false);
            else k.SetValue(name, value, RegistryValueKind.DWord);
        }

        private static void WriteList(RegistryKey parent, string name, List<string> items)
        {
            parent.DeleteSubKeyTree(name, false);
            if (items.Count == 0) return;
            using (RegistryKey k = parent.CreateSubKey(name))
                for (int i = 0; i < items.Count; i++) k.SetValue((i + 1).ToString(), items[i], RegistryValueKind.String);
        }
    }
}
