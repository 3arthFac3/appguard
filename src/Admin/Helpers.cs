using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Management;
using System.Reflection;
using System.Security.Principal;
using System.Windows.Forms;
using Microsoft.Win32;
using AppGuard.Core;

namespace AppGuard.Admin
{
    internal class ComboItem
    {
        public string Id;
        public string Text;
        public ComboItem(string id, string text) { Id = id; Text = text; }
        public override string ToString() { return Text; }
    }

    internal static class PathHelper
    {
        private static string Pf { get { return Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles); } }
        private static string Pf86 { get { return Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86); } }
        private static string Win { get { return Environment.GetFolderPath(Environment.SpecialFolder.Windows); } }

        // C:\Program Files\X -> %ProgramFiles%\X (за да важи правилото на всеки компютър)
        public static string Contract(string path)
        {
            string[][] map = new string[][]
            {
                new string[] { Pf86, "%ProgramFiles(x86)%" },
                new string[] { Pf, "%ProgramFiles%" },
                new string[] { Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "%ProgramData%" },
                new string[] { Win, "%WINDIR%" }
            };
            foreach (string[] m in map)
            {
                if (string.IsNullOrEmpty(m[0])) continue;
                string root = PolicyEngine.EnsureSlash(m[0]);
                if (path.StartsWith(root, StringComparison.OrdinalIgnoreCase)) return m[1] + "\\" + path.Substring(root.Length);
            }
            return path;
        }

        // Папки, в които обикновените потребители НЕ могат да записват.
        public static bool IsProtectedLocation(string path)
        {
            foreach (string root in new string[] { Pf, Pf86, Win })
                if (!string.IsNullOrEmpty(root) && path.StartsWith(PolicyEngine.EnsureSlash(root), StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        public static bool IsProgramFilesRoot(string dir)
        {
            string d = PolicyEngine.EnsureSlash(dir);
            return string.Equals(d, PolicyEngine.EnsureSlash(Pf), StringComparison.OrdinalIgnoreCase)
                || string.Equals(d, PolicyEngine.EnsureSlash(Pf86), StringComparison.OrdinalIgnoreCase);
        }

        // Препоръчано правило за изпълним файл.
        public static AppRule SuggestRule(string name, string exe, bool wholeFolder)
        {
            string dir = Path.GetDirectoryName(exe);
            if (!IsProtectedLocation(exe))
                return AppRule.Create(name, RuleType.Hash, FileIdentity.Sha256(exe) ?? "");
            if (wholeFolder && !IsProgramFilesRoot(dir) && !string.Equals(PolicyEngine.EnsureSlash(dir), PolicyEngine.EnsureSlash(Win), StringComparison.OrdinalIgnoreCase))
                return AppRule.Create(name, RuleType.Folder, Contract(PolicyEngine.EnsureSlash(dir)));
            return AppRule.Create(name, RuleType.Path, Contract(exe));
        }
    }

    internal class InstalledApp
    {
        public string Name;
        public string Target;
    }

    internal static class InstalledScanner
    {
        public static List<InstalledApp> Scan()
        {
            Dictionary<string, InstalledApp> found = new Dictionary<string, InstalledApp>(StringComparer.OrdinalIgnoreCase);
            List<string> roots = new List<string>();
            roots.Add(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms));
            try
            {
                string users = Path.Combine(Path.GetPathRoot(Environment.SystemDirectory), "Users");
                foreach (string u in Directory.GetDirectories(users))
                    roots.Add(Path.Combine(u, @"AppData\Roaming\Microsoft\Windows\Start Menu\Programs"));
            }
            catch { }

            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            object shell = shellType != null ? Activator.CreateInstance(shellType) : null;
            string win = PolicyEngine.EnsureSlash(Environment.GetFolderPath(Environment.SpecialFolder.Windows));

            foreach (string root in roots)
            {
                if (!Directory.Exists(root) || shell == null) continue;
                string[] links;
                try { links = Directory.GetFiles(root, "*.lnk", SearchOption.AllDirectories); } catch { continue; }
                foreach (string lnk in links)
                {
                    string name = Path.GetFileNameWithoutExtension(lnk);
                    string lower = name.ToLowerInvariant();
                    if (lower.Contains("uninstall") || lower.Contains("деинсталир") || lower.Contains("remove")) continue;
                    string target = null;
                    try
                    {
                        object sc = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { lnk });
                        target = (string)sc.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, sc, null);
                    }
                    catch { }
                    if (string.IsNullOrEmpty(target) || !target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) || !File.Exists(target)) continue;
                    if (target.StartsWith(win, StringComparison.OrdinalIgnoreCase)) continue; // Windows е разрешен по подразбиране
                    if (found.ContainsKey(target)) continue;
                    InstalledApp a = new InstalledApp();
                    a.Name = name; a.Target = target;
                    found[target] = a;
                }
            }
            List<InstalledApp> list = new List<InstalledApp>(found.Values);
            list.Sort(delegate(InstalledApp x, InstalledApp y) { return string.Compare(x.Name, y.Name, StringComparison.CurrentCultureIgnoreCase); });
            return list;
        }
    }

    internal class LocalAccount
    {
        public string Sid;
        public string Name;
        public bool IsGroup;
        public bool IsAdmin;
    }

    internal static class LocalAccounts
    {
        public static List<LocalAccount> List()
        {
            Dictionary<string, LocalAccount> map = new Dictionary<string, LocalAccount>();
            try
            {
                using (ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT Name, Domain, SID, Disabled FROM Win32_UserAccount WHERE LocalAccount = TRUE"))
                    foreach (ManagementObject o in s.Get())
                    {
                        if ((bool)o["Disabled"]) continue;
                        Add(map, (string)o["SID"], o["Domain"] + "\\" + o["Name"], false);
                    }
            }
            catch { }
            // Потребители, влизали на компютъра (вкл. домейн и Microsoft Entra ID)
            try
            {
                using (RegistryKey k = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList"))
                    if (k != null)
                        foreach (string sid in k.GetSubKeyNames())
                        {
                            if (!PolicyEngine.IsInteractiveUserSid(sid) || map.ContainsKey(sid)) continue;
                            string name = sid;
                            try { name = new SecurityIdentifier(sid).Translate(typeof(NTAccount)).Value; } catch { }
                            Add(map, sid, name, false);
                        }
            }
            catch { }
            try
            {
                using (ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT Name, Domain, SID FROM Win32_Group WHERE LocalAccount = TRUE"))
                    foreach (ManagementObject o in s.Get())
                    {
                        string sid = (string)o["SID"];
                        // Показваме само създадените от администратора групи (не вградените като "Users").
                        if (!sid.StartsWith("S-1-5-21-")) continue;
                        Add(map, sid, o["Domain"] + "\\" + o["Name"], true);
                    }
            }
            catch { }
            // Членове на локалната група "Администратори" (името зависи от езика на Windows, затова търсим по SID)
            try
            {
                using (ManagementObjectSearcher g = new ManagementObjectSearcher("SELECT Name, Domain FROM Win32_Group WHERE SID = 'S-1-5-32-544'"))
                    foreach (ManagementObject grp in g.Get())
                    {
                        string q = "ASSOCIATORS OF {Win32_Group.Domain='" + grp["Domain"] + "',Name='" + grp["Name"] + "'} WHERE AssocClass = Win32_GroupUser Role = GroupComponent";
                        using (ManagementObjectSearcher m = new ManagementObjectSearcher(q))
                            foreach (ManagementObject member in m.Get())
                            {
                                object sidObj = null;
                                try { sidObj = member["SID"]; } catch { }
                                LocalAccount la;
                                if (sidObj != null && map.TryGetValue((string)sidObj, out la)) la.IsAdmin = true;
                            }
                    }
            }
            catch { }
            List<LocalAccount> list = new List<LocalAccount>(map.Values);
            list.Sort(delegate(LocalAccount a, LocalAccount b)
            {
                if (a.IsGroup != b.IsGroup) return a.IsGroup ? 1 : -1;
                return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase);
            });
            return list;
        }

        private static void Add(Dictionary<string, LocalAccount> map, string sid, string name, bool group)
        {
            if (string.IsNullOrEmpty(sid)) return;
            LocalAccount a = new LocalAccount();
            a.Sid = sid; a.Name = name; a.IsGroup = group;
            map[sid] = a;
        }
    }

    // Прост прозорец за въвеждане на текст/парола.
    internal class InputDialog : Form
    {
        private readonly TextBox box;
        private readonly TextBox box2;
        public string Value { get { return box.Text; } }
        public string Value2 { get { return box2 != null ? box2.Text : null; } }

        public InputDialog(string title, string prompt, string initial, bool password, string prompt2)
            : this(title, prompt, initial, password, prompt2, password) { }

        public InputDialog(string title, string prompt, string initial, bool password, string prompt2, bool password2)
        {
            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5f);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(440, prompt2 != null ? 200 : 140);

            Label l = new Label(); l.Text = prompt; l.SetBounds(14, 12, 410, 22);
            box = new TextBox(); box.SetBounds(14, 38, 410, 26); box.Text = initial ?? "";
            if (password) box.UseSystemPasswordChar = true;
            Controls.Add(l); Controls.Add(box);
            int y = 76;
            if (prompt2 != null)
            {
                Label l2 = new Label(); l2.Text = prompt2; l2.SetBounds(14, 72, 410, 22);
                box2 = new TextBox(); box2.SetBounds(14, 98, 410, 26);
                if (password2) box2.UseSystemPasswordChar = true;
                Controls.Add(l2); Controls.Add(box2);
                y = 136;
            }
            Button ok = new Button(); ok.Text = "OK"; ok.DialogResult = DialogResult.OK; ok.SetBounds(238, y + 10, 90, 30);
            Button cancel = new Button(); cancel.Text = Strings.Get("cancel"); cancel.DialogResult = DialogResult.Cancel; cancel.SetBounds(334, y + 10, 90, 30);
            Controls.Add(ok); Controls.Add(cancel);
            AcceptButton = ok; CancelButton = cancel;
        }

        public static string Ask(IWin32Window owner, string title, string prompt, string initial)
        {
            using (InputDialog d = new InputDialog(title, prompt, initial, false, null))
                return d.ShowDialog(owner) == DialogResult.OK ? d.Value.Trim() : null;
        }

        // Вход с потребител (немаскиран) + парола (маскирана). Връща false при отказ.
        public static bool AskLogin(IWin32Window owner, string title, string userPrompt, string pwPrompt, out string user, out string pass)
        {
            using (InputDialog d = new InputDialog(title, userPrompt, "", false, pwPrompt, true))
            {
                if (d.ShowDialog(owner) != DialogResult.OK) { user = null; pass = null; return false; }
                user = d.Value.Trim();
                pass = d.Value2;
                return true;
            }
        }

        // Задаване на нова парола (два пъти). Връща null при отказ.
        public static string AskNewPassword(IWin32Window owner)
        {
            while (true)
            {
                using (InputDialog d = new InputDialog(Strings.Get("setpw.title"), Strings.Get("setpw.prompt"), "", true, Strings.Get("setpw.repeat")))
                {
                    if (d.ShowDialog(owner) != DialogResult.OK) return null;
                    if (d.Value.Length >= 6 && d.Value == d.Value2) return d.Value;
                    MessageBox.Show(owner, Strings.Get("setpw.mismatch"), Strings.Get("error"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }
    }
}
