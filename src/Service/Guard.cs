using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Threading;
using AppGuard.Core;

namespace AppGuard.Service
{
    // Сърцето на защитата: следи стартираните процеси и спира неразрешените.
    internal class Guard : IDisposable
    {
        private readonly object policyLock = new object();
        private Policy policy;
        private PolicyEngine engine;
        private DeviceInfo device;
        private readonly bool forceAudit;
        private readonly string installDir;

        private ManagementEventWatcher wmi;
        private Timer sweepTimer;
        private Timer reloadTimer;
        private FileSystemWatcher fsw;
        private NotifyServer notify;
        private DeviceState state = new DeviceState();
        private Timer agentTimer;
        private readonly Dictionary<int, DateTime> agentStarts = new Dictionary<int, DateTime>();
        private RemoteSync remote;
        private volatile bool screenActive;      // учителят гледа живия екран
        private volatile string screenFrameB64;  // последният кадър от агента (JPEG base64)

        // PID -> път, за да не проверяваме един процес многократно
        private readonly Dictionary<int, string> seen = new Dictionary<int, string>();
        private readonly Dictionary<string, DateTime> lastNotified = new Dictionary<string, DateTime>();
        private readonly Dictionary<string, DateTime> lastLogged = new Dictionary<string, DateTime>();

        private readonly string simulateProfile;
        public string TestScope; // само за тестове: проверяват се само програми в тази папка

        public Guard(bool forceAudit, string simulateProfile)
        {
            this.forceAudit = forceAudit;
            this.simulateProfile = simulateProfile;
            installDir = AppDomain.CurrentDomain.BaseDirectory;
        }

        public Policy CurrentPolicy { get { lock (policyLock) return policy; } }
        public DeviceInfo Device { get { return device; } }

        public void Start()
        {
            PolicyStore.EnsureDataDir();
            if (!PolicyStore.Exists)
            {
                Policy def = DefaultPolicy.Create();
                def.Normalize();
                PolicyStore.Save(def, "local");
                Log.Info("Създадена е начална политика (режим на наблюдение).");
            }
            device = DeviceStore.LoadOrCreate();
            LoadState();
            LoadPolicy();
            LicenseManager.TrialStart(true);
            RefreshLicense(true);

            notify = new NotifyServer(BuildConfigMessage, OnAgentReport, Path.Combine(installDir, "AppGuardAgent.exe"));
            notify.Start();

            try
            {
                wmi = new ManagementEventWatcher(new WqlEventQuery("SELECT * FROM Win32_ProcessStartTrace"));
                wmi.EventArrived += OnProcessStarted;
                wmi.Start();
                Log.Info("Следене на процеси чрез WMI: включено.");
            }
            catch (Exception ex)
            {
                wmi = null;
                Log.Error("WMI не е достъпно (" + ex.Message + "). Използва се само периодична проверка.");
            }

            // Допълнителна периодична проверка - хваща всичко, което WMI е изпуснало.
            sweepTimer = new Timer(delegate { Sweep(); }, null, 1000, 2000);

            reloadTimer = new Timer(delegate { ReloadPolicy(); }, null, Timeout.Infinite, Timeout.Infinite);
            fsw = new FileSystemWatcher(Paths.DataDir, "policy.json");
            fsw.NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.FileName | NotifyFilters.Size;
            FileSystemEventHandler h = delegate { reloadTimer.Change(800, Timeout.Infinite); };
            fsw.Changed += h; fsw.Created += h;
            fsw.Renamed += delegate { reloadTimer.Change(800, Timeout.Infinite); };
            fsw.EnableRaisingEvents = true;

            remote = new RemoteSync(this);
            remote.Start();

            // Агентът трябва да работи във всяка сесия - ако някой го затвори, пускаме го отново.
            agentTimer = new Timer(delegate { RefreshLicense(false); ApplyWebPolicies(); EnsureAgents(); }, null, 3000, 10000);

            Log.Info("AppGuard " + AppVersion.Current + " стартира. Режим: " + (IsEnforcing ? "БЛОКИРАНЕ" : "наблюдение") + ", ID: " + device.DeviceId);
        }

        public bool IsEnforcing { get { Policy p = CurrentPolicy; return p != null && p.Enforce && !forceAudit && LicenseAllowed; } }

        // ------------------------------------------------ лиценз
        private LicenseState license;
        private DateTime licenseFileTime = DateTime.MinValue;
        private DateTime licenseCheckedAt = DateTime.MinValue;

        public LicenseState License { get { return license; } }
        public bool LicenseAllowed { get { LicenseState l = license; return l != null && l.Allowed; } }

        // Преоценява лиценза при смяна на файла и веднъж на час (заради датата).
        public void RefreshLicense(bool force)
        {
            DateTime ft = DateTime.MinValue;
            try { if (File.Exists(LicenseManager.LicenseFile)) ft = File.GetLastWriteTimeUtc(LicenseManager.LicenseFile); } catch { }
            if (!force && ft == licenseFileTime && (DateTime.UtcNow - licenseCheckedAt).TotalMinutes < 60) return;
            licenseFileTime = ft;
            licenseCheckedAt = DateTime.UtcNow;
            LicenseState old = license;
            LicenseState now = LicenseManager.Current();
            license = now;
            if (old == null || old.Status != now.Status || old.Info == null != (now.Info == null) || (old.Info != null && now.Info != null && old.Info.Id != now.Info.Id))
            {
                string text = now.Describe("bg");
                if (now.Allowed) Log.Info("Лиценз: " + text); else Log.Error("Лиценз: " + text + " Защитата е ИЗКЛЮЧЕНА (само наблюдение).");
                if (old != null && old.Allowed != now.Allowed)
                {
                    BrowserPolicy.Reset();
                    lock (seen) seen.Clear();
                    if (notify != null) notify.BroadcastConfig();
                }
            }
        }

        // ------------------------------------------------ акаунти в Windows (паролата на училището)
        // Отпечатъкът се "забравя" на всеки 6 часа - конзолата изпраща настройките пак и паролата се възстановява,
        // ако някой я е сменил на компютъра.
        public string AccountsHashForServer
        {
            get
            {
                DateTime at;
                if (string.IsNullOrEmpty(state.AccountsHash)) return null;
                if (DateTime.TryParse(state.AccountsAppliedAt, null, System.Globalization.DateTimeStyles.RoundtripKind, out at)
                    && (DateTime.UtcNow - at.ToUniversalTime()).TotalHours < 6) return state.AccountsHash;
                return null;
            }
        }
        public string AccountsError { get { return state.AccountsError; } }

        public void ApplyAccounts(AccountsConfig cfg)
        {
            if (cfg == null || string.IsNullOrEmpty(cfg.Hash)) return;
            if (!LicenseAllowed) { state.AccountsError = "няма лиценз"; return; }
            string err = LocalAccounts.Apply(cfg.Items, cfg.Create);
            state.AccountsHash = cfg.Hash;
            state.AccountsError = string.IsNullOrEmpty(err) ? null : err;
            state.AccountsAppliedAt = DateTime.UtcNow.ToString("o");
            if (!string.IsNullOrEmpty(err)) Log.Error("Акаунти: " + err);
            SaveState();
        }

        private void SaveState()
        {
            try { File.WriteAllText(Paths.StateFile, Json.Serialize(state, true), new System.Text.UTF8Encoding(false)); }
            catch (Exception ex) { Log.Error("state.json: " + ex.Message); }
        }

        // Лиценз, получен от сървъра или поставен в админ панела
        public bool InstallLicense(string text)
        {
            string err;
            LicenseState cur = license;
            string norm = LicenseManager.Normalize(text);
            try { if (File.Exists(LicenseManager.LicenseFile) && File.ReadAllText(LicenseManager.LicenseFile).Trim() == norm) return true; } catch { }
            LicenseInfo info = LicenseManager.Install(text, out err);
            if (info == null) { Log.Error("Получен е невалиден лиценз (" + err + ") - не е приложен."); return false; }
            Log.Info("Инсталиран е лиценз " + info.Id + " за „" + info.Customer + "“.");
            RefreshLicense(true);
            return true;
        }

        private void LoadPolicy()
        {
            Policy p;
            try { p = PolicyStore.Load(); }
            catch (Exception ex)
            {
                Log.Error("Политиката не може да бъде прочетена: " + ex.Message + ". Запазва се предишната.");
                if (policy != null) return;
                p = DefaultPolicy.Create(); p.Normalize();
            }
            lock (policyLock)
            {
                policy = p;
                engine = new PolicyEngine(p, installDir);
                engine.ForceProfileId = simulateProfile;
            }
            lock (seen) seen.Clear(); // преоценяваме всички работещи процеси по новите правила
            Strings.Lang = p.Language;
        }

        public void ReloadPolicy()
        {
            BrowserPolicy.Reset();
            LoadPolicy();
            Log.Info("Политиката е презаредена (версия " + CurrentPolicy.Revision + ").");
            if (notify != null) notify.BroadcastConfig();
        }

        // Прилагане на политика, получена от сървъра.
        public void ApplyServerPolicy(Policy incoming, long serverRevision)
        {
            Policy local = CurrentPolicy;
            incoming.AdminPasswordHash = local.AdminPasswordHash; // паролата остава локална
            incoming.Server = local.Server;                       // настройките за връзка - също
            incoming.Revision = local.Revision;
            incoming.ServerRevision = serverRevision;
            incoming.Normalize();
            PolicyStore.Save(incoming, "server");
            // FileSystemWatcher ще презареди политиката
        }

        // ------------------------------------------------ отдалечено управление
        public bool IsLocked { get { return state.Locked; } }
        public int AgentCount { get { return notify != null ? notify.Count : 0; } }

        private void LoadState()
        {
            try
            {
                if (File.Exists(Paths.StateFile))
                    state = Json.Deserialize<DeviceState>(File.ReadAllText(Paths.StateFile, System.Text.Encoding.UTF8)) ?? new DeviceState();
            }
            catch (Exception ex) { Log.Error("state.json: " + ex.Message); }
        }

        public void SetLocked(bool locked, string message)
        {
            state.Locked = locked;
            state.LockMessage = locked ? message : null;
            state.LockedAt = locked ? DateTime.UtcNow.ToString("o") : null;
            try { File.WriteAllText(Paths.StateFile, Json.Serialize(state, true), new System.Text.UTF8Encoding(false)); }
            catch (Exception ex) { Log.Error("state.json: " + ex.Message); }
            Log.Info(locked ? "Компютърът е ЗАКЛЮЧЕН от администратора." : "Компютърът е отключен.");
            if (notify != null) notify.BroadcastConfig();
            if (locked) EnsureAgents();
        }

        public void LockWorkstations()
        {
            AgentMessage m = new AgentMessage();
            m.Kind = "LockWorkstation";
            if (notify != null) notify.Broadcast(m);
        }

        public int LogoffUsers()
        {
            int n = SessionTools.LogoffAll();
            Log.Info("Отписани потребители: " + n);
            return n;
        }

        public void Restart(bool shutdown, int delaySeconds)
        {
            Policy p = CurrentPolicy;
            delaySeconds = Math.Max(0, Math.Min(delaySeconds, 600));
            string text = string.Format(Strings.Get(shutdown ? "shutdown.msg" : "restart.msg", p.Language), delaySeconds);
            if (delaySeconds > 0) ShowMessage(text);
            Log.Info(shutdown ? "Изключване по команда от сървъра." : "Рестарт по команда от сървъра.");
            ProcessStartInfo psi = new ProcessStartInfo("shutdown.exe",
                (shutdown ? "/s" : "/r") + " /t " + delaySeconds + " /d p:0:0 /c \"" + text.Replace("\"", "'") + "\"");
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            Process.Start(psi);
        }

        private void EnsureAgents()
        {
            if (notify == null) return;
            string agentExe = Path.Combine(installDir, "AppGuardAgent.exe");
            if (!File.Exists(agentExe)) return;
            try
            {
                foreach (UserSession s in SessionTools.List())
                {
                    if (notify.HasClient(s.SessionId)) continue;
                    lock (agentStarts)
                    {
                        DateTime last;
                        if (agentStarts.TryGetValue(s.SessionId, out last) && (DateTime.UtcNow - last).TotalSeconds < 30) continue;
                        agentStarts[s.SessionId] = DateTime.UtcNow;
                    }
                    if (SessionTools.StartInSession(s.SessionId, agentExe)) Log.Info("Агентът е стартиран отново в сесия " + s.SessionId + " (" + s.User + ")");
                }
            }
            catch (Exception ex) { Log.Error("EnsureAgents: " + ex.Message); }
        }

        public void ShowMessage(string text)
        {
            Policy p = CurrentPolicy;
            AgentMessage m = new AgentMessage();
            m.Kind = "Message";
            m.Language = p.Language;
            m.Support = p.Support;
            m.Text = text;
            if (notify != null) notify.Broadcast(m);
            Log.Info("Съобщение от сървъра: " + text);
        }

        private AgentMessage BuildConfigMessage(ProcessSubject user)
        {
            Policy p = CurrentPolicy;
            Profile prof = ResolveUserProfile(user);
            AgentMessage m = new AgentMessage();
            m.Kind = "Config";
            m.Language = p.Language;
            m.Support = p.Support;
            m.Enforce = IsEnforcing;
            m.Locked = state.Locked && LicenseAllowed;
            m.Text = state.LockMessage;
            if (prof != null && LicenseAllowed && (prof.WebFilter || prof.MonitorKeywords))
            {
                WebConfig w = new WebConfig();
                w.Filter = prof.WebFilter;
                w.Blocked = prof.WebFilter ? BrowserPolicy.NormalizeList(prof.BlockedSites) : new List<string>();
                w.Allowed = prof.WebFilter ? BrowserPolicy.NormalizeList(prof.AllowedSites) : new List<string>();
                w.AllowOnly = prof.WebFilter && prof.AllowOnlyListed;
                w.Keywords = new List<string>();
                if (prof.MonitorKeywords && p.Keywords != null)
                    foreach (string k in p.Keywords) if (!string.IsNullOrEmpty(k) && k.Trim().Length > 0) w.Keywords.Add(k.Trim().ToLowerInvariant());
                m.Web = w;
            }
            return m;
        }

        private Profile ResolveUserProfile(ProcessSubject user)
        {
            if (user == null || !PolicyEngine.IsInteractiveUserSid(user.UserSid)) return null;
            PolicyEngine eng;
            lock (policyLock) eng = engine;
            return eng.ResolveProfile(user);
        }

        // ------------------------------------------------ уеб филтър
        private void ApplyWebPolicies()
        {
            try
            {
                foreach (UserSession s in SessionTools.List())
                {
                    ProcessSubject u = SessionTools.GetSubject(s.SessionId);
                    if (u == null || !PolicyEngine.IsInteractiveUserSid(u.UserSid)) continue;
                    if (BrowserPolicy.Apply(u.UserSid, LicenseAllowed ? ResolveUserProfile(u) : null) && notify != null)
                    {
                        AgentMessage r = new AgentMessage();
                        r.Kind = "RefreshPolicy";
                        notify.SendToSession(s.SessionId, r);
                    }
                }
            }
            catch (Exception ex) { Log.Error("Уеб филтър: " + ex.Message); }
        }

        private readonly Dictionary<int, Queue<DateTime>> reportRate = new Dictionary<int, Queue<DateTime>>();

        private void OnAgentReport(int sessionId, ProcessSubject user, AgentReport r)
        {
            if (r.Kind == "Screen")
            {
                if (screenActive && !string.IsNullOrEmpty(r.Frame)) screenFrameB64 = r.Frame;
                return;
            }
            if (user == null || (r.Kind != "WebBlocked" && r.Kind != "Keyword")) return;
            // Най-много 30 сигнала в минута от една сесия
            lock (reportRate)
            {
                Queue<DateTime> q;
                if (!reportRate.TryGetValue(sessionId, out q)) reportRate[sessionId] = q = new Queue<DateTime>();
                while (q.Count > 0 && (DateTime.UtcNow - q.Peek()).TotalSeconds > 60) q.Dequeue();
                if (q.Count >= 30) return;
                q.Enqueue(DateTime.UtcNow);
            }
            Profile prof = ResolveUserProfile(user);
            GuardEvent ev = new GuardEvent();
            ev.Time = DateTime.UtcNow.ToString("o");
            ev.Action = r.Kind;
            ev.Computer = Environment.MachineName;
            ev.DeviceId = device.DeviceId;
            ev.User = user.UserName;
            ev.UserSid = user.UserSid;
            ev.SessionId = sessionId;
            ev.ProcessName = Cut(r.Browser, 60);
            ev.Url = Cut(r.Url, 1000);
            ev.Path = ev.Url;
            ev.Keyword = Cut(r.Keyword, 100);
            ev.Text = Cut(r.Text, 500);
            ev.ProfileId = prof != null ? prof.Id : null;
            ev.ProfileName = prof != null ? prof.Name : null;
            ev.Reason = r.Kind == "Keyword" ? "keyword:" + ev.Keyword : "site-blocked";
            Log.Event(ev);
            Log.Info((r.Kind == "Keyword" ? "ДУМА \"" + ev.Keyword + "\": " + ev.Text : "ЗАБРАНЕН САЙТ: " + ev.Url) + " | " + ev.User);
            if (remote != null) remote.PushSoon();
        }

        // Жив екран: учителят (конзолата) поиска да гледа - казваме на агентите да заснемат.
        public void SetScreenCapture(bool on)
        {
            if (screenActive == on) return;
            screenActive = on;
            if (!on) screenFrameB64 = null;
            if (notify != null) notify.Broadcast(new AgentMessage { Kind = on ? "ScreenStart" : "ScreenStop" });
            Log.Info(on ? "Жив екран: включен (гледа се от конзолата)." : "Жив екран: изключен.");
        }

        public bool ScreenActive { get { return screenActive; } }

        // Връща последния кадър и го изчиства (за да не се качва един и същ два пъти).
        public string TakeScreenFrame()
        {
            return System.Threading.Interlocked.Exchange(ref screenFrameB64, null);
        }

        private static string Cut(string s, int max)
        {
            if (s == null) return null;
            s = s.Replace("\r", " ").Replace("\n", " ");
            return s.Length > max ? s.Substring(0, max) : s;
        }

        private void OnProcessStarted(object sender, EventArrivedEventArgs e)
        {
            try
            {
                int pid = Convert.ToInt32(e.NewEvent["ProcessID"]);
                int session = Convert.ToInt32(e.NewEvent["SessionID"]);
                if (session == 0) return;
                Check(pid);
            }
            catch (Exception ex) { Log.Error("WMI събитие: " + ex.Message); }
        }

        private int sweeping;

        private void Sweep()
        {
            if (Interlocked.Exchange(ref sweeping, 1) == 1) return; // предишната проверка още тече
            try
            {
                HashSet<int> alive = new HashSet<int>();
                foreach (Process p in Process.GetProcesses())
                {
                    int pid = p.Id;
                    int session = 0;
                    try { session = p.SessionId; } catch { }
                    p.Dispose();
                    alive.Add(pid);
                    if (session != 0) Check(pid);
                }
                lock (seen)
                {
                    List<int> dead = new List<int>();
                    foreach (int pid in seen.Keys) if (!alive.Contains(pid)) dead.Add(pid);
                    foreach (int pid in dead) seen.Remove(pid);
                }
            }
            catch (Exception ex) { Log.Error("Проверка на процесите: " + ex.Message); }
            finally { Interlocked.Exchange(ref sweeping, 0); }
        }

        private void Check(int pid)
        {
            ProcessSubject s = ProcessInspector.Inspect(pid);
            if (s == null || s.Path == null) return;
            if (TestScope != null && !s.Path.StartsWith(TestScope, StringComparison.OrdinalIgnoreCase)) return;
            lock (seen)
            {
                string prev;
                if (seen.TryGetValue(pid, out prev) && string.Equals(prev, s.Path, StringComparison.OrdinalIgnoreCase)) return;
                seen[pid] = s.Path;
            }

            PolicyEngine eng;
            lock (policyLock) eng = engine;
            Decision d = eng.Evaluate(s);
            if (d.Allowed) return;

            bool enforce = IsEnforcing;
            bool silent = IsSilent(s.Path);
            // Една и съща програма за един потребител се записва най-много веднъж на 10 минути (при наблюдение
            // и при тихо блокиране - веднъж на час). Така програми, които се пускат отново и отново, не затрупват събитията.
            bool logIt = true;
            string akey = s.UserSid + "|" + s.Path.ToLowerInvariant();
            lock (lastLogged)
            {
                DateTime t;
                double minutes = (!enforce || silent) ? 60 : 10;
                if (lastLogged.TryGetValue(akey, out t) && (DateTime.UtcNow - t).TotalMinutes < minutes) logIt = false;
                else lastLogged[akey] = DateTime.UtcNow;
                if (lastLogged.Count > 5000) lastLogged.Clear();
            }
            if (!enforce && !logIt) return;
            bool killed = false;
            if (enforce)
            {
                killed = ProcessInspector.Kill(pid);
                if (!killed) Log.Error("Неуспешно спиране на " + s.Path + " (PID " + pid + ")");
            }

            if (logIt) LogProcessEvent(s, pid, d, enforce, silent);
            if (enforce && !silent) NotifyUser(s);
        }

        private bool IsSilent(string path)
        {
            List<string> list = CurrentPolicy.SilentBlock;
            if (list == null) return false;
            string file = Path.GetFileName(path);
            foreach (string f in list) if (string.Equals(f.Trim(), file, StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        private void LogProcessEvent(ProcessSubject s, int pid, Decision d, bool enforce, bool silent)
        {
            GuardEvent ev = new GuardEvent();
            ev.Time = DateTime.UtcNow.ToString("o");
            ev.Action = enforce ? "Blocked" : "Audit";
            ev.Computer = Environment.MachineName;
            ev.DeviceId = device.DeviceId;
            ev.User = s.UserName;
            ev.UserSid = s.UserSid;
            ev.SessionId = s.SessionId;
            ev.ProcessId = pid;
            ev.ProcessName = Path.GetFileName(s.Path);
            ev.Path = s.Path;
            ev.ProfileId = d.Profile != null ? d.Profile.Id : null;
            ev.ProfileName = d.Profile != null ? d.Profile.Name : null;
            ev.Reason = silent ? d.Reason + " (silent)" : d.Reason;
            Log.Event(ev);
            Log.Info((enforce ? "БЛОКИРАНО: " : "НАБЛЮДЕНИЕ: ") + s.Path + " | " + s.UserName + " | " + ev.ProfileName + " | " + ev.Reason);
            // Блокиранията стигат до конзолата веднага (не чакат синхронизацията на 5 минути)
            if (enforce && remote != null) remote.PushSoon();
        }

        private void NotifyUser(ProcessSubject s)
        {
            string key = s.SessionId + "|" + s.Path.ToLowerInvariant();
            lock (lastNotified)
            {
                DateTime last;
                if (lastNotified.TryGetValue(key, out last) && (DateTime.UtcNow - last).TotalSeconds < 15) return;
                lastNotified[key] = DateTime.UtcNow;
                if (lastNotified.Count > 1000) lastNotified.Clear();
            }

            Policy p = CurrentPolicy;
            AgentMessage m = new AgentMessage();
            m.Kind = "Blocked";
            m.Language = p.Language;
            m.Support = p.Support;
            m.AppName = DescribeApp(s.Path);
            m.Path = s.Path;
            m.Enforce = true;

            bool delivered = notify != null && notify.SendToSession(s.SessionId, m);
            if (!delivered)
            {
                // Резервен вариант, ако агентът не работи: стандартен прозорец на Windows.
                string text = Strings.Get("blocked.header", p.Language) + ":\r\n" + m.AppName + "\r\n\r\n" + Strings.BuildBlockedMessage(p.Support, p.Language);
                ThreadPool.QueueUserWorkItem(delegate { try { SessionMessage.Show(s.SessionId, Strings.Get("blocked.title", p.Language), text); } catch { } });
            }
        }

        private static string DescribeApp(string path)
        {
            try
            {
                FileVersionInfo vi = FileVersionInfo.GetVersionInfo(path);
                if (!string.IsNullOrEmpty(vi.FileDescription)) return vi.FileDescription + " (" + Path.GetFileName(path) + ")";
            }
            catch { }
            return Path.GetFileName(path);
        }

        public void Dispose()
        {
            if (agentTimer != null) agentTimer.Dispose();
            if (remote != null) remote.Dispose();
            if (fsw != null) fsw.Dispose();
            if (wmi != null) { try { wmi.Stop(); } catch { } wmi.Dispose(); }
            if (sweepTimer != null) sweepTimer.Dispose();
            if (reloadTimer != null) reloadTimer.Dispose();
            if (notify != null) notify.Stop();
            Log.Info("AppGuard спря.");
        }
    }
}
