using System;
using System.Globalization;
using System.IO;
using System.Runtime.Serialization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32;

namespace AppGuard.Core
{
    // Съдържанието на лиценза. Подписва се с тайния ключ на фирмата (tools/license/AppGuard-License.ps1).
    [DataContract]
    public class LicenseInfo
    {
        [DataMember] public string Id;          // напр. AG-2026-0001
        [DataMember] public string Customer;    // организацията (училище, фирма)
        [DataMember] public int MaxDevices;     // 0 = без ограничение
        [DataMember] public string Issued;      // yyyy-MM-dd
        [DataMember] public string Expires;     // yyyy-MM-dd; празно = безсрочен
        [DataMember] public string Server;      // хост на конзолата, за която е издаден; празно = без обвързване (стари лицензи)
    }

    public enum LicenseStatus
    {
        Licensed,   // валиден лиценз
        Grace,      // лицензът е изтекъл, но още е в гратисния период - работи, с предупреждение
        Trial,      // няма лиценз, пробен период
        Expired,    // лицензът е изтекъл - защитата е изключена
        TrialOver,  // пробният период е свършил - защитата е изключена
        Invalid,    // лицензът е подправен или не е за този продукт
    }

    public class LicenseState
    {
        public LicenseStatus Status;
        public LicenseInfo Info;
        public int DaysLeft;          // до края на лиценза / пробния / гратисния период
        public string Error;

        // Дали защитата (блокиране, уеб филтър, заключване) работи
        public bool Allowed { get { return Status == LicenseStatus.Licensed || Status == LicenseStatus.Grace || Status == LicenseStatus.Trial; } }

        public string Code { get { return Status.ToString(); } }

        public string Describe(string lang)
        {
            string s;
            switch (Status)
            {
                case LicenseStatus.Licensed:
                    s = string.Format(Strings.Get("lic.licensed", lang), Info.Customer, Info.Id,
                        string.IsNullOrEmpty(Info.Expires) ? Strings.Get("lic.forever", lang) : Info.Expires);
                    break;
                case LicenseStatus.Grace: s = string.Format(Strings.Get("lic.grace", lang), Info.Expires, DaysLeft); break;
                case LicenseStatus.Trial: s = string.Format(Strings.Get("lic.trial", lang), DaysLeft); break;
                case LicenseStatus.Expired: s = string.Format(Strings.Get("lic.expired", lang), Info.Expires); break;
                case LicenseStatus.TrialOver: s = Strings.Get("lic.trialover", lang); break;
                default: s = Strings.Get("lic.invalid", lang) + (string.IsNullOrEmpty(Error) ? "" : " (" + Error + ")"); break;
            }
            return s;
        }
    }

    public static class LicenseManager
    {
        public const string Prefix = "AGL1";
        public const int TrialDays = 14;
        public const int GraceDays = 14;

        public static string LicenseFile { get { return Path.Combine(Paths.DataDir, "license.lic"); } }

        // Проверява подписа. Връща null при невалиден лиценз (причината е в error).
        public static LicenseInfo Verify(string text, out string error)
        {
            error = null;
            try
            {
                if (string.IsNullOrEmpty(text)) { error = "empty"; return null; }
                // Позволяваме лицензът да е пренесен с интервали и нови редове
                StringBuilder clean = new StringBuilder();
                foreach (char c in text) if (!char.IsWhiteSpace(c)) clean.Append(c);
                string[] parts = clean.ToString().Split('.');
                if (parts.Length != 3 || parts[0] != Prefix) { error = "format"; return null; }

                byte[] signed = Encoding.ASCII.GetBytes(parts[0] + "." + parts[1]);
                byte[] sig = FromBase64Url(parts[2]);
                using (RSACryptoServiceProvider rsa = new RSACryptoServiceProvider())
                {
                    rsa.PersistKeyInCsp = false;
                    rsa.FromXmlString(LicensePublicKey.Xml);
                    if (!rsa.VerifyData(signed, "SHA256", sig)) { error = "signature"; return null; }
                }
                LicenseInfo info = Json.Deserialize<LicenseInfo>(Encoding.UTF8.GetString(FromBase64Url(parts[1])));
                if (info == null || string.IsNullOrEmpty(info.Id)) { error = "content"; return null; }
                return info;
            }
            catch (Exception ex)
            {
                error = ex.GetType().Name;
                return null;
            }
        }

        // Обвързване със сървъра: лиценз с поле Server важи само ако компютърът е свързан с тази конзола.
        public static string CheckServer(LicenseInfo info, string host)
        {
            if (info == null || string.IsNullOrEmpty(info.Server)) return null;
            if (!string.IsNullOrEmpty(host) && string.Equals(info.Server.Trim(), host, StringComparison.OrdinalIgnoreCase)) return null;
            return "server " + info.Server;
        }

        // Хостът на конзолата от настройките на компютъра (null, ако не е включено онлайн управление)
        public static string ConfiguredServerHost()
        {
            try
            {
                Policy p = PolicyStore.Load();
                if (p == null || p.Server == null || !p.Server.Enabled || string.IsNullOrEmpty(p.Server.Url)) return null;
                Uri u;
                return Uri.TryCreate(p.Server.Url.Trim(), UriKind.Absolute, out u) ? u.Host : null;
            }
            catch { return null; }
        }

        public static string Normalize(string text)
        {
            if (text == null) return null;
            StringBuilder clean = new StringBuilder();
            foreach (char c in text) if (!char.IsWhiteSpace(c)) clean.Append(c);
            return clean.ToString();
        }

        // Оценка на състоянието (за тестове - с подадени текст, начало на пробния период и текуща дата)
        public static LicenseState Evaluate(string text, DateTime trialStart, DateTime today)
        {
            LicenseState st = new LicenseState();
            today = today.Date;
            if (!string.IsNullOrEmpty(text))
            {
                string err;
                LicenseInfo info = Verify(text, out err);
                if (info == null)
                {
                    st.Error = err;
                    // Подправен лиценз не дава повече от пробния период
                    EvaluateTrial(st, trialStart, today);
                    if (!st.Allowed) st.Status = LicenseStatus.Invalid;
                    return st;
                }
                string bindErr = CheckServer(info, ConfiguredServerHost());
                if (bindErr != null)
                {
                    // Лиценз за друга конзола се третира като невалиден
                    st.Error = bindErr;
                    EvaluateTrial(st, trialStart, today);
                    if (!st.Allowed) st.Status = LicenseStatus.Invalid;
                    return st;
                }
                st.Info = info;
                DateTime exp;
                if (string.IsNullOrEmpty(info.Expires) ||
                    !DateTime.TryParseExact(info.Expires, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out exp))
                {
                    st.Status = LicenseStatus.Licensed; st.DaysLeft = int.MaxValue;
                    return st;
                }
                int left = (int)(exp - today).TotalDays;
                if (left >= 0) { st.Status = LicenseStatus.Licensed; st.DaysLeft = left; }
                else if (left >= -GraceDays) { st.Status = LicenseStatus.Grace; st.DaysLeft = GraceDays + left; }
                else { st.Status = LicenseStatus.Expired; st.DaysLeft = 0; }
                return st;
            }
            EvaluateTrial(st, trialStart, today);
            return st;
        }

        private static void EvaluateTrial(LicenseState st, DateTime trialStart, DateTime today)
        {
            int used = (int)(today - trialStart.Date).TotalDays;
            if (used < 0) used = TrialDays; // часовникът е върнат назад - не се доверяваме
            st.DaysLeft = Math.Max(0, TrialDays - used);
            st.Status = used < TrialDays ? LicenseStatus.Trial : LicenseStatus.TrialOver;
        }

        // Текущото състояние на този компютър
        public static LicenseState Current()
        {
            string text = null;
            try { if (File.Exists(LicenseFile)) text = File.ReadAllText(LicenseFile, Encoding.UTF8); } catch { }
            return Evaluate(text, TrialStart(false), DateTime.Now);
        }

        // Записва лиценза, ако е валиден. Връща информацията или null.
        public static LicenseInfo Install(string text, out string error)
        {
            LicenseInfo info = Verify(text, out error);
            if (info == null) return null;
            error = CheckServer(info, ConfiguredServerHost());
            if (error != null) return null;
            Directory.CreateDirectory(Paths.DataDir);
            File.WriteAllText(LicenseFile, Normalize(text), new UTF8Encoding(false));
            return info;
        }

        // Началото на пробния период: пази се в регистъра и в папката с данни (взема се по-ранната дата).
        // Деинсталирането не го изтрива, за да не може пробният период да се рестартира с преинсталиране.
        private const string RegPath = @"SOFTWARE\AppGuard";
        private const string RegValue = "FirstRun";

        public static DateTime TrialStart(bool create)
        {
            DateTime best = DateTime.MaxValue;
            DateTime d;
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(RegPath))
                {
                    string v = k == null ? null : k.GetValue(RegValue) as string;
                    if (v != null && DateTime.TryParseExact(v, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d) && d < best) best = d;
                }
            }
            catch { }
            string file = Path.Combine(Paths.DataDir, "firstrun.txt");
            try
            {
                if (File.Exists(file) && DateTime.TryParseExact(File.ReadAllText(file).Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out d) && d < best) best = d;
            }
            catch { }

            if (best == DateTime.MaxValue)
            {
                best = DateTime.Now.Date;
                if (!create) return best;
            }
            if (create)
            {
                string s = best.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                try { using (RegistryKey k = Registry.LocalMachine.CreateSubKey(RegPath)) k.SetValue(RegValue, s); } catch { }
                try { Directory.CreateDirectory(Paths.DataDir); File.WriteAllText(file, s); } catch { }
            }
            return best;
        }

        private static byte[] FromBase64Url(string s)
        {
            s = s.Replace('-', '+').Replace('_', '/');
            switch (s.Length % 4) { case 2: s += "=="; break; case 3: s += "="; break; }
            return Convert.FromBase64String(s);
        }
    }
}
