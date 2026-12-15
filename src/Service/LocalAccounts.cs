using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using AppGuard.Core;

namespace AppGuard.Service
{
    // Локалните акаунти в Windows, които конзолата управлява (напр. Uchenik, Uchitel):
    // създава ги, ако липсват, и задава паролата на училището. Администраторски акаунти не се пипат.
    internal static class LocalAccounts
    {
        public const string RoleStudent = "student";
        public const string RoleTeacher = "teacher";

        // Връща текст за грешка (празно = всичко е наред)
        public static string Apply(List<ManagedAccount> accounts, bool create)
        {
            List<string> errors = new List<string>();
            if (accounts == null) return "";
            foreach (ManagedAccount a in accounts)
            {
                if (a == null || string.IsNullOrEmpty(a.Name)) continue;
                try
                {
                    string err = ApplyOne(a, create);
                    if (!string.IsNullOrEmpty(err)) errors.Add(a.Name + ": " + err);
                }
                catch (Exception ex) { errors.Add(a.Name + ": " + ex.Message); }
            }
            return string.Join("; ", errors.ToArray());
        }

        private static string ApplyOne(ManagedAccount a, bool create)
        {
            string name = a.Name.Trim();
            string password = a.Password ?? "";
            bool student = a.Role == RoleStudent;

            if (!Exists(name))
            {
                if (!create) return "акаунтът липсва";
                USER_INFO_1 ui = new USER_INFO_1();
                ui.usri1_name = name;
                ui.usri1_password = password;
                ui.usri1_priv = USER_PRIV_USER;
                ui.usri1_flags = UF_SCRIPT | UF_DONT_EXPIRE_PASSWD | UF_NORMAL_ACCOUNT | (student ? UF_PASSWD_CANT_CHANGE : 0);
                ui.usri1_comment = student ? "AppGuard - ученик" : "AppGuard - учител";
                uint parm;
                int rc = NetUserAdd(null, 1, ref ui, out parm);
                if (rc != 0) return Describe(rc);
                AddToUsersGroup(name);
                Log.Info("Създаден е акаунт в Windows: " + name + (student ? " (ученик)" : " (учител)"));
                return "";
            }

            // Администраторските акаунти не се управляват от конзолата
            if (IsAdministrator(name)) return "акаунтът е администратор – не се променя";

            USER_INFO_1003 pw = new USER_INFO_1003();
            pw.usri1003_password = password;
            uint parmErr;
            int r = NetUserSetInfo(null, name, 1003, ref pw, out parmErr);
            if (r != 0) return Describe(r);

            // Паролата не изтича; ученикът не може да я сменя; акаунтът е активен
            IntPtr buf;
            if (NetUserGetInfo(null, name, 1, out buf) == 0)
            {
                try
                {
                    USER_INFO_1 cur = (USER_INFO_1)Marshal.PtrToStructure(buf, typeof(USER_INFO_1));
                    uint flags = (cur.usri1_flags | UF_DONT_EXPIRE_PASSWD) & ~UF_ACCOUNTDISABLE & ~UF_LOCKOUT;
                    flags = student ? (flags | UF_PASSWD_CANT_CHANGE) : (flags & ~UF_PASSWD_CANT_CHANGE);
                    if (flags != cur.usri1_flags)
                    {
                        USER_INFO_1008 f = new USER_INFO_1008();
                        f.usri1008_flags = flags;
                        NetUserSetInfo(null, name, 1008, ref f, out parmErr);
                    }
                }
                finally { NetApiBufferFree(buf); }
            }
            AddToUsersGroup(name);
            Log.Info("Паролата на акаунта " + name + " е зададена от конзолата.");
            return "";
        }

        public static bool Exists(string name)
        {
            IntPtr buf;
            int rc = NetUserGetInfo(null, name, 0, out buf);
            if (rc == 0) { NetApiBufferFree(buf); return true; }
            return false;
        }

        private static bool IsAdministrator(string name)
        {
            try
            {
                SecurityIdentifier sid = (SecurityIdentifier)new NTAccount(Environment.MachineName, name).Translate(typeof(SecurityIdentifier));
                if (sid.IsWellKnown(WellKnownSidType.AccountAdministratorSid)) return true;
                string admins = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null).Translate(typeof(NTAccount)).Value;
                int slash = admins.IndexOf('\\');
                if (slash >= 0) admins = admins.Substring(slash + 1);
                IntPtr buf; int read, total; IntPtr resume = IntPtr.Zero;
                if (NetLocalGroupGetMembers(null, admins, 0, out buf, -1, out read, out total, ref resume) != 0) return false;
                try
                {
                    int size = Marshal.SizeOf(typeof(LOCALGROUP_MEMBERS_INFO_0));
                    for (int i = 0; i < read; i++)
                    {
                        LOCALGROUP_MEMBERS_INFO_0 m = (LOCALGROUP_MEMBERS_INFO_0)Marshal.PtrToStructure(new IntPtr(buf.ToInt64() + i * size), typeof(LOCALGROUP_MEMBERS_INFO_0));
                        if (new SecurityIdentifier(m.lgrmi0_sid).Equals(sid)) return true;
                    }
                }
                finally { NetApiBufferFree(buf); }
            }
            catch { }
            return false;
        }

        private static void AddToUsersGroup(string name)
        {
            try
            {
                // Името на групата зависи от езика на Windows ("Users", "Потребители") - търси се по SID
                string users = new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null).Translate(typeof(NTAccount)).Value;
                int slash = users.IndexOf('\\');
                if (slash >= 0) users = users.Substring(slash + 1);
                LOCALGROUP_MEMBERS_INFO_3 m = new LOCALGROUP_MEMBERS_INFO_3();
                m.lgrmi3_domainandname = Environment.MachineName + "\\" + name;
                NetLocalGroupAddMembers(null, users, 3, ref m, 1); // 1378 = вече е член - няма проблем
            }
            catch { }
        }

        private static string Describe(int rc)
        {
            switch (rc)
            {
                case 2245: return "паролата не отговаря на изискванията на Windows (дължина/сложност)";
                case 2224: return "акаунтът вече съществува";
                case 2221: return "акаунтът липсва";
                case 5: return "няма права (услугата трябва да работи като SYSTEM)";
                case 2202: return "невалидно име на акаунт";
                default: return "грешка " + rc;
            }
        }

        // ------------------------------------------------ netapi32
        private const uint USER_PRIV_USER = 1;
        private const uint UF_SCRIPT = 0x0001;
        private const uint UF_ACCOUNTDISABLE = 0x0002;
        private const uint UF_LOCKOUT = 0x0010;
        private const uint UF_PASSWD_CANT_CHANGE = 0x0040;
        private const uint UF_NORMAL_ACCOUNT = 0x0200;
        private const uint UF_DONT_EXPIRE_PASSWD = 0x10000;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct USER_INFO_1
        {
            public string usri1_name;
            public string usri1_password;
            public uint usri1_password_age;
            public uint usri1_priv;
            public string usri1_home_dir;
            public string usri1_comment;
            public uint usri1_flags;
            public string usri1_script_path;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct USER_INFO_1003 { public string usri1003_password; }

        [StructLayout(LayoutKind.Sequential)]
        private struct USER_INFO_1008 { public uint usri1008_flags; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct LOCALGROUP_MEMBERS_INFO_3 { public string lgrmi3_domainandname; }

        [StructLayout(LayoutKind.Sequential)]
        private struct LOCALGROUP_MEMBERS_INFO_0 { public IntPtr lgrmi0_sid; }

        [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
        private static extern int NetUserAdd(string server, int level, ref USER_INFO_1 buf, out uint parmErr);
        [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
        private static extern int NetUserSetInfo(string server, string user, int level, ref USER_INFO_1003 buf, out uint parmErr);
        [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
        private static extern int NetUserSetInfo(string server, string user, int level, ref USER_INFO_1008 buf, out uint parmErr);
        [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
        private static extern int NetUserGetInfo(string server, string user, int level, out IntPtr buf);
        [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
        private static extern int NetLocalGroupAddMembers(string server, string group, int level, ref LOCALGROUP_MEMBERS_INFO_3 buf, int count);
        [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
        private static extern int NetLocalGroupGetMembers(string server, string group, int level, out IntPtr buf, int prefmax, out int read, out int total, ref IntPtr resume);
        [DllImport("netapi32.dll")]
        private static extern int NetApiBufferFree(IntPtr buf);
    }
}
