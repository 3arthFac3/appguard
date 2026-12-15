using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using AppGuard.Core;

namespace AppGuard.Service
{
    internal class UserSession
    {
        public int SessionId;
        public string User;   // DOMAIN\user
        public bool Active;   // на екрана в момента (а не прекъсната/заключена отдалечена сесия)
    }

    // Работа с потребителските сесии на Windows (Remote Desktop Services API).
    internal static class SessionTools
    {
        private const int WTSActive = 0;
        private const int WTSUserName = 5;
        private const int WTSDomainName = 7;

        [StructLayout(LayoutKind.Sequential)]
        private struct WTS_SESSION_INFO
        {
            public int SessionId;
            public IntPtr pWinStationName;
            public int State;
        }

        [DllImport("wtsapi32.dll", SetLastError = true)]
        private static extern bool WTSEnumerateSessions(IntPtr server, int reserved, int version, out IntPtr info, out int count);

        [DllImport("wtsapi32.dll")]
        private static extern void WTSFreeMemory(IntPtr memory);

        [DllImport("wtsapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool WTSQuerySessionInformation(IntPtr server, int sessionId, int infoClass, out IntPtr buffer, out int bytes);

        [DllImport("wtsapi32.dll", SetLastError = true)]
        private static extern bool WTSLogoffSession(IntPtr server, int sessionId, bool wait);

        [DllImport("wtsapi32.dll", SetLastError = true)]
        private static extern bool WTSQueryUserToken(int sessionId, out IntPtr token);

        [DllImport("userenv.dll", SetLastError = true)]
        private static extern bool CreateEnvironmentBlock(out IntPtr env, IntPtr token, bool inherit);

        [DllImport("userenv.dll", SetLastError = true)]
        private static extern bool DestroyEnvironmentBlock(IntPtr env);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr h);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct STARTUPINFO
        {
            public int cb;
            public string lpReserved, lpDesktop, lpTitle;
            public int dwX, dwY, dwXSize, dwYSize, dwXCountChars, dwYCountChars, dwFillAttribute, dwFlags;
            public short wShowWindow, cbReserved2;
            public IntPtr lpReserved2, hStdInput, hStdOutput, hStdError;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct PROCESS_INFORMATION
        {
            public IntPtr hProcess, hThread;
            public int dwProcessId, dwThreadId;
        }

        [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool CreateProcessAsUser(IntPtr token, string app, string cmdLine, IntPtr procAttr, IntPtr threadAttr,
            bool inherit, uint flags, IntPtr env, string dir, ref STARTUPINFO si, out PROCESS_INFORMATION pi);

        private static string QueryString(int sessionId, int cls)
        {
            IntPtr buf; int bytes;
            if (!WTSQuerySessionInformation(IntPtr.Zero, sessionId, cls, out buf, out bytes)) return null;
            try { return Marshal.PtrToStringUni(buf); }
            finally { WTSFreeMemory(buf); }
        }

        // Сесиите, в които е влязъл потребител (без сесия 0 на услугите).
        public static List<UserSession> List()
        {
            List<UserSession> list = new List<UserSession>();
            IntPtr info; int count;
            if (!WTSEnumerateSessions(IntPtr.Zero, 0, 1, out info, out count)) return list;
            try
            {
                int size = Marshal.SizeOf(typeof(WTS_SESSION_INFO));
                for (int i = 0; i < count; i++)
                {
                    WTS_SESSION_INFO s = (WTS_SESSION_INFO)Marshal.PtrToStructure(new IntPtr(info.ToInt64() + i * size), typeof(WTS_SESSION_INFO));
                    if (s.SessionId == 0) continue;
                    string user = QueryString(s.SessionId, WTSUserName);
                    if (string.IsNullOrEmpty(user)) continue;
                    string domain = QueryString(s.SessionId, WTSDomainName);
                    UserSession u = new UserSession();
                    u.SessionId = s.SessionId;
                    u.User = string.IsNullOrEmpty(domain) ? user : domain + "\\" + user;
                    u.Active = s.State == WTSActive;
                    list.Add(u);
                }
            }
            finally { WTSFreeMemory(info); }
            return list;
        }

        public static ProcessSubject GetSubject(int sessionId)
        {
            IntPtr token;
            if (WTSQueryUserToken(sessionId, out token))
            {
                try { return ProcessInspector.FromSessionToken(sessionId, token); }
                finally { CloseHandle(token); }
            }
            // Конзолен режим (не сме SYSTEM): само собствената сесия
            using (System.Diagnostics.Process me = System.Diagnostics.Process.GetCurrentProcess())
                if (me.SessionId == sessionId)
                    using (System.Security.Principal.WindowsIdentity id = System.Security.Principal.WindowsIdentity.GetCurrent())
                        return ProcessInspector.FromSessionToken(sessionId, id.Token);
            return null;
        }

        public static int LogoffAll()
        {
            int n = 0;
            foreach (UserSession s in List())
                if (WTSLogoffSession(IntPtr.Zero, s.SessionId, false)) n++;
            return n;
        }

        // Стартира програма в сесията на потребителя (работи само когато процесът е SYSTEM).
        public static bool StartInSession(int sessionId, string exe)
        {
            IntPtr token;
            if (!WTSQueryUserToken(sessionId, out token)) return false;
            IntPtr env = IntPtr.Zero;
            try
            {
                CreateEnvironmentBlock(out env, token, false);
                STARTUPINFO si = new STARTUPINFO();
                si.cb = Marshal.SizeOf(typeof(STARTUPINFO));
                si.lpDesktop = @"winsta0\default";
                PROCESS_INFORMATION pi;
                const uint CREATE_UNICODE_ENVIRONMENT = 0x00000400;
                bool ok = CreateProcessAsUser(token, exe, "\"" + exe + "\"", IntPtr.Zero, IntPtr.Zero, false,
                    CREATE_UNICODE_ENVIRONMENT, env, System.IO.Path.GetDirectoryName(exe), ref si, out pi);
                if (ok) { CloseHandle(pi.hThread); CloseHandle(pi.hProcess); }
                return ok;
            }
            finally
            {
                if (env != IntPtr.Zero) DestroyEnvironmentBlock(env);
                CloseHandle(token);
            }
        }
    }
}
