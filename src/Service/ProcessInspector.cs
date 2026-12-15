using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using AppGuard.Core;

namespace AppGuard.Service
{
    // Извлича път, потребител и групи на процес по неговия PID (Win32 API).
    internal static class ProcessInspector
    {
        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        private const uint PROCESS_TERMINATE = 0x0001;
        private const uint TOKEN_QUERY = 0x0008;
        private const int TokenUser = 1;
        private const int TokenGroups = 2;
        private const string AdministratorsSid = "S-1-5-32-544";

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint access, bool inherit, int pid);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr h);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool QueryFullProcessImageName(IntPtr h, int flags, StringBuilder name, ref int size);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool TerminateProcess(IntPtr h, uint exitCode);

        [DllImport("kernel32.dll")]
        private static extern bool ProcessIdToSessionId(int pid, out int session);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool OpenProcessToken(IntPtr process, uint access, out IntPtr token);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool GetTokenInformation(IntPtr token, int cls, IntPtr info, int len, out int retLen);

        private static readonly Dictionary<string, string> nameCache = new Dictionary<string, string>();

        public static ProcessSubject Inspect(int pid)
        {
            if (pid <= 4) return null;
            IntPtr h = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (h == IntPtr.Zero) return null;
            try
            {
                ProcessSubject s = new ProcessSubject();
                s.ProcessId = pid;
                int session;
                if (ProcessIdToSessionId(pid, out session)) s.SessionId = session;

                StringBuilder sb = new StringBuilder(1024);
                int size = sb.Capacity;
                if (QueryFullProcessImageName(h, 0, sb, ref size)) s.Path = sb.ToString(0, size);

                IntPtr token;
                if (OpenProcessToken(h, TOKEN_QUERY, out token))
                {
                    try
                    {
                        s.UserSid = ReadUserSid(token);
                        // Всички групи, включително "deny-only" (така администраторите се разпознават и при UAC).
                        foreach (string g in ReadGroupSids(token))
                        {
                            s.GroupSids.Add(g);
                            if (g == AdministratorsSid) s.IsAdministrator = true;
                        }
                    }
                    finally { CloseHandle(token); }
                }
                s.UserName = ResolveName(s.UserSid);
                return s;
            }
            finally { CloseHandle(h); }
        }

        // Потребителят на сесия (за уеб филтъра). Работи като SYSTEM; в конзолен режим - само за собствената сесия.
        public static ProcessSubject FromSessionToken(int sessionId, IntPtr token)
        {
            ProcessSubject s = new ProcessSubject();
            s.SessionId = sessionId;
            s.UserSid = ReadUserSid(token);
            foreach (string g in ReadGroupSids(token))
            {
                s.GroupSids.Add(g);
                if (g == AdministratorsSid) s.IsAdministrator = true;
            }
            s.UserName = ResolveName(s.UserSid);
            return s;
        }

        public static bool Kill(int pid)
        {
            IntPtr h = OpenProcess(PROCESS_TERMINATE, false, pid);
            if (h == IntPtr.Zero) return false;
            try { return TerminateProcess(h, 1); }
            finally { CloseHandle(h); }
        }

        private static IntPtr ReadInfo(IntPtr token, int cls)
        {
            int len;
            GetTokenInformation(token, cls, IntPtr.Zero, 0, out len);
            if (len <= 0) return IntPtr.Zero;
            IntPtr buf = Marshal.AllocHGlobal(len);
            if (!GetTokenInformation(token, cls, buf, len, out len)) { Marshal.FreeHGlobal(buf); return IntPtr.Zero; }
            return buf;
        }

        internal static string ReadUserSid(IntPtr token)
        {
            IntPtr buf = ReadInfo(token, TokenUser);
            if (buf == IntPtr.Zero) return null;
            try { return new SecurityIdentifier(Marshal.ReadIntPtr(buf)).Value; }
            finally { Marshal.FreeHGlobal(buf); }
        }

        internal static List<string> ReadGroupSids(IntPtr token)
        {
            List<string> list = new List<string>();
            IntPtr buf = ReadInfo(token, TokenGroups);
            if (buf == IntPtr.Zero) return list;
            try
            {
                int count = Marshal.ReadInt32(buf);
                // TOKEN_GROUPS: DWORD GroupCount; SID_AND_ATTRIBUTES Groups[] (подравнени по указател)
                int offset = IntPtr.Size;
                int entry = IntPtr.Size * 2;
                for (int i = 0; i < count; i++)
                {
                    IntPtr sidPtr = Marshal.ReadIntPtr(buf, offset + i * entry);
                    try { list.Add(new SecurityIdentifier(sidPtr).Value); } catch { }
                }
            }
            finally { Marshal.FreeHGlobal(buf); }
            return list;
        }

        internal static string ResolveName(string sid)
        {
            if (sid == null) return null;
            lock (nameCache)
            {
                string n;
                if (nameCache.TryGetValue(sid, out n)) return n;
                try { n = new SecurityIdentifier(sid).Translate(typeof(NTAccount)).Value; } catch { n = sid; }
                nameCache[sid] = n;
                return n;
            }
        }
    }

    // Изскачащо съобщение в сесията на потребителя, ако агентът не работи.
    internal static class SessionMessage
    {
        [DllImport("wtsapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool WTSSendMessage(IntPtr server, int sessionId, string title, int titleLen,
            string message, int messageLen, int style, int timeout, out int response, bool wait);

        public static void Show(int sessionId, string title, string text)
        {
            int resp;
            // MB_OK | MB_ICONWARNING | MB_SETFOREGROUND | MB_TOPMOST
            WTSSendMessage(IntPtr.Zero, sessionId, title, title.Length * 2, text, text.Length * 2,
                0x00000030 | 0x00010000 | 0x00040000, 60, out resp, false);
        }
    }
}
