using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using System.Threading;
using AppGuard.Core;

namespace AppGuard.Service
{
    // Канал (named pipe) между услугата и агентите в потребителските сесии.
    internal class NotifyServer
    {
        private class Client
        {
            public int SessionId;
            public NamedPipeServerStream Pipe;
            public StreamWriter Writer;
            public ProcessSubject User; // кой потребител е пуснал агента
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetNamedPipeClientSessionId(Microsoft.Win32.SafeHandles.SafePipeHandle pipe, out uint sessionId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetNamedPipeClientProcessId(Microsoft.Win32.SafeHandles.SafePipeHandle pipe, out uint processId);

        private readonly List<Client> clients = new List<Client>();
        private volatile bool running;
        private Thread acceptThread;
        private readonly Func<ProcessSubject, AgentMessage> configFactory;
        private readonly Action<int, ProcessSubject, AgentReport> onReport;
        private readonly string agentImagePath; // само този процес се приема за агент

        public NotifyServer(Func<ProcessSubject, AgentMessage> configFactory, Action<int, ProcessSubject, AgentReport> onReport, string agentExePath)
        {
            this.configFactory = configFactory;
            this.onReport = onReport;
            string full = null;
            try { if (!string.IsNullOrEmpty(agentExePath)) full = Path.GetFullPath(agentExePath); } catch { }
            this.agentImagePath = full;
        }

        // Истинският агент е точно изпълнимият файл на AppGuard в инсталационната папка
        // (тя е защитена - пише само администратор). Така локален потребител не може да се
        // представи за агент (да праща фалшиви сигнали или да чете политиката) с друг процес.
        private bool IsGenuineAgent(ProcessSubject u)
        {
            if (string.IsNullOrEmpty(agentImagePath)) return true; // не е зададен път - без проверка
            if (u == null || string.IsNullOrEmpty(u.Path)) return false;
            try { return string.Equals(Path.GetFullPath(u.Path), agentImagePath, StringComparison.OrdinalIgnoreCase); }
            catch { return false; }
        }

        public void Start()
        {
            running = true;
            acceptThread = new Thread(AcceptLoop);
            acceptThread.IsBackground = true;
            acceptThread.Name = "pipe-accept";
            acceptThread.Start();
        }

        public void Stop()
        {
            running = false;
            try
            {
                // Събуждаме чакащия WaitForConnection
                using (NamedPipeClientStream c = new NamedPipeClientStream(".", Paths.PipeName, PipeDirection.InOut))
                    c.Connect(500);
            }
            catch { }
            lock (clients)
            {
                foreach (Client c in clients) { try { c.Pipe.Dispose(); } catch { } }
                clients.Clear();
            }
        }

        private static PipeSecurity CreateSecurity()
        {
            PipeSecurity ps = new PipeSecurity();
            ps.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), PipeAccessRights.FullControl, AccessControlType.Allow));
            ps.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null), PipeAccessRights.FullControl, AccessControlType.Allow));
            ps.AddAccessRule(new PipeAccessRule(new SecurityIdentifier(WellKnownSidType.AuthenticatedUserSid, null), PipeAccessRights.ReadWrite, AccessControlType.Allow));
            // Процесът на услугата (SYSTEM, или текущият потребител в конзолен режим) създава нови инстанции.
            ps.AddAccessRule(new PipeAccessRule(WindowsIdentity.GetCurrent().User, PipeAccessRights.FullControl, AccessControlType.Allow));
            return ps;
        }

        private void AcceptLoop()
        {
            while (running)
            {
                NamedPipeServerStream pipe = null;
                try
                {
                    pipe = new NamedPipeServerStream(Paths.PipeName, PipeDirection.InOut,
                        NamedPipeServerStream.MaxAllowedServerInstances, PipeTransmissionMode.Byte,
                        PipeOptions.Asynchronous, 4096, 4096, CreateSecurity());
                    pipe.WaitForConnection();
                    if (!running) { pipe.Dispose(); break; }

                    uint sid;
                    if (!GetNamedPipeClientSessionId(pipe.SafePipeHandle, out sid)) { pipe.Dispose(); continue; }

                    Client c = new Client();
                    c.SessionId = (int)sid;
                    c.Pipe = pipe;
                    c.Writer = new StreamWriter(pipe, new UTF8Encoding(false));
                    c.Writer.AutoFlush = true;
                    uint cpid;
                    if (GetNamedPipeClientProcessId(pipe.SafePipeHandle, out cpid)) c.User = ProcessInspector.Inspect((int)cpid);
                    if (!IsGenuineAgent(c.User))
                    {
                        Log.Info("Отхвърлена връзка към канала: " + (c.User != null && c.User.Path != null ? c.User.Path : "неизвестен процес"));
                        pipe.Dispose();
                        continue;
                    }
                    lock (clients) clients.Add(c);
                    Log.Info("Агент свързан, сесия " + sid);
                    Write(c, configFactory(c.User));

                    Thread reader = new Thread(ReadLoop);
                    reader.IsBackground = true;
                    reader.Start(c);
                }
                catch (Exception ex)
                {
                    if (pipe != null) try { pipe.Dispose(); } catch { }
                    if (running) { Log.Error("Pipe: " + ex.Message); Thread.Sleep(1000); }
                }
            }
        }

        // Сигнали от агента (уеб филтър) и откриване на изключване.
        private void ReadLoop(object state)
        {
            Client c = (Client)state;
            try
            {
                StreamReader r = new StreamReader(c.Pipe, Encoding.UTF8);
                string line;
                while (running && (line = r.ReadLine()) != null)
                {
                    if (line.Length == 0 || line.Length > 1200000 || onReport == null) continue; // голям лимит заради кадрите от екрана (JPEG base64)
                    AgentReport rep;
                    try { rep = Json.Deserialize<AgentReport>(line); } catch { continue; }
                    if (rep != null) try { onReport(c.SessionId, c.User, rep); } catch (Exception ex) { Log.Error("Сигнал от агента: " + ex.Message); }
                }
            }
            catch { }
            Remove(c);
        }

        private void Remove(Client c)
        {
            lock (clients) clients.Remove(c);
            try { c.Pipe.Dispose(); } catch { }
        }

        private bool Write(Client c, AgentMessage m)
        {
            try
            {
                lock (c) c.Writer.WriteLine(Json.Serialize(m, false));
                return true;
            }
            catch { Remove(c); return false; }
        }

        // Връща true, ако поне един агент в сесията е получил съобщението.
        public bool SendToSession(int sessionId, AgentMessage m)
        {
            List<Client> targets = new List<Client>();
            lock (clients) foreach (Client c in clients) if (c.SessionId == sessionId) targets.Add(c);
            bool ok = false;
            foreach (Client c in targets) if (Write(c, m)) ok = true;
            return ok;
        }

        public bool HasClient(int sessionId)
        {
            lock (clients) foreach (Client c in clients) if (c.SessionId == sessionId) return true;
            return false;
        }

        public int Count { get { lock (clients) return clients.Count; } }

        // Изпраща на всеки агент настройките за неговия потребител.
        public void BroadcastConfig()
        {
            List<Client> targets;
            lock (clients) targets = new List<Client>(clients);
            foreach (Client c in targets) Write(c, configFactory(c.User));
        }

        public void Broadcast(AgentMessage m)
        {
            List<Client> targets;
            lock (clients) targets = new List<Client>(clients);
            foreach (Client c in targets) Write(c, m);
        }
    }
}
