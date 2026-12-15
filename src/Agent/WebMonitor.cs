using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;
using AppGuard.Core;

namespace AppGuard.Agent
{
    // Следи само браузърите: адреса в адресната лента и текстовите полета, в които потребителят пише
    // (адресна лента, търсачки). Пароли не се четат. Към услугата се изпраща САМО при съвпадение -
    // забранен сайт или забранена дума. Нищо друго не се записва.
    internal class WebMonitor
    {
        private static readonly HashSet<string> Browsers = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            { "chrome", "msedge", "brave", "firefox", "opera", "vivaldi" };

        private class Pending
        {
            public string Keyword, Text, Url, Browser;
            public DateTime First, LastChange;
        }

        private volatile WebConfig cfg;
        private readonly Action<AgentReport> send;
        private readonly Action<string, string> onBlockedSite; // (url, host) - показва съобщение
        private DateTime lastClose = DateTime.MinValue;
        private Thread thread;
        private volatile bool running;

        private IntPtr lastHwnd = IntPtr.Zero;
        private AutomationElement addressBar;
        private string lastUrl;
        private readonly Dictionary<int, string> procNames = new Dictionary<int, string>();
        private readonly Dictionary<string, Pending> pending = new Dictionary<string, Pending>();
        private readonly Dictionary<string, DateTime> sent = new Dictionary<string, DateTime>();

        public WebMonitor(Action<AgentReport> send, Action<string, string> onBlockedSite)
        {
            this.send = send;
            this.onBlockedSite = onBlockedSite;
        }

        public void Configure(WebConfig c)
        {
            cfg = c;
            if (c != null && (c.Filter || (c.Keywords != null && c.Keywords.Count > 0))) Start();
        }

        private void Start()
        {
            if (running) return;
            running = true;
            thread = new Thread(Loop);
            thread.IsBackground = true;
            thread.Name = "web-monitor";
            thread.Start();
        }

        public void Stop() { running = false; }

        private void Loop()
        {
            while (running)
            {
                Thread.Sleep(700);
                try { Step(); }
                catch { addressBar = null; }
            }
        }

        private void Step()
        {
            WebConfig c = cfg;
            FlushPending(false);
            if (c == null) return;
            bool keywords = c.Keywords != null && c.Keywords.Count > 0;
            if (!c.Filter && !keywords) return;

            IntPtr hwnd = GetForegroundWindow();
            if (hwnd == IntPtr.Zero) return;
            uint pid;
            GetWindowThreadProcessId(hwnd, out pid);
            string browser = ProcessName((int)pid);
            if (browser == null || !Browsers.Contains(browser)) return;

            // 1) Адресът на отворената страница
            if (hwnd != lastHwnd || addressBar == null)
            {
                lastHwnd = hwnd;
                addressBar = FindAddressBar(hwnd);
            }
            // Докато потребителят пише в адресната лента, там е текстът, а не отворената страница
            AutomationElement focused = null;
            try { focused = AutomationElement.FocusedElement; } catch { }
            bool typingInAddressBar = focused != null && addressBar != null && Automation.Compare(focused, addressBar);
            string url = typingInAddressBar ? null : ReadValue(addressBar);
            if (url != null && url != lastUrl)
            {
                lastUrl = url;
                string matched;
                if (c.Filter && IsBlocked(c, url, out matched))
                {
                    Report("WebBlocked", url, null, null, browser, "site|" + HostOf(url), 60);
                    CloseTab(hwnd, url);
                }
                if (keywords && LooksLikeUrl(url)) CheckKeywords(c, SearchTextFromUrl(url), url, browser);
            }

            // 2) Полето, в което потребителят пише в момента (адресна лента, търсачка, чат…)
            if (keywords)
            {
                AutomationElement f = AutomationElement.FocusedElement;
                if (f != null && f.Current.ProcessId == (int)pid && !f.Current.IsPassword)
                {
                    string typed = ReadValue(f);
                    if (!string.IsNullOrEmpty(typed)) CheckKeywords(c, LooksLikeUrl(typed) ? SearchTextFromUrl(typed) : typed, lastUrl, browser);
                }
            }
        }

        // Затваря раздела със забранения сайт (Ctrl+W) и показва съобщение.
        // Браузърът обикновено вече показва "Блокирано от администратора"; това е втора защита -
        // например докато браузърът още не е прочел новите правила.
        private void CloseTab(IntPtr hwnd, string url)
        {
            if ((DateTime.UtcNow - lastClose).TotalSeconds < 2) return;
            lastClose = DateTime.UtcNow;
            if (GetForegroundWindow() == hwnd)
            {
                keybd_event(0x11, 0, 0, UIntPtr.Zero);              // Ctrl
                keybd_event(0x57, 0, 0, UIntPtr.Zero);              // W
                keybd_event(0x57, 0, 2, UIntPtr.Zero);
                keybd_event(0x11, 0, 2, UIntPtr.Zero);
            }
            lastUrl = null; // ако го отвори отново - пак се затваря
            addressBar = null;
            try { onBlockedSite(url, HostOf(url)); } catch { }
        }

        // ------------------------------------------------ думи
        private void CheckKeywords(WebConfig c, string text, string url, string browser)
        {
            if (string.IsNullOrEmpty(text)) return;
            if (text.Length > 2000) text = text.Substring(0, 2000);
            string low = text.ToLowerInvariant();
            foreach (string kw in c.Keywords)
            {
                if (kw.Length == 0 || low.IndexOf(kw, StringComparison.Ordinal) < 0) continue;
                Pending p;
                if (!pending.TryGetValue(kw, out p))
                {
                    p = new Pending();
                    p.Keyword = kw; p.First = DateTime.UtcNow;
                    pending[kw] = p;
                }
                if (p.Text != text) { p.Text = text; p.LastChange = DateTime.UtcNow; }
                p.Url = url; p.Browser = browser;
            }
        }

        // Изпращаме, когато потребителят спре да пише (2.5 сек), за да се види цялото изречение.
        private void FlushPending(bool all)
        {
            if (pending.Count == 0) return;
            List<string> done = new List<string>();
            foreach (KeyValuePair<string, Pending> kv in pending)
            {
                Pending p = kv.Value;
                if (all || (DateTime.UtcNow - p.LastChange).TotalSeconds >= 2.5 || (DateTime.UtcNow - p.First).TotalSeconds >= 15)
                {
                    Report("Keyword", p.Url, p.Keyword, p.Text.Trim(), p.Browser, "kw|" + p.Keyword + "|" + p.Text.Trim().ToLowerInvariant(), 600);
                    done.Add(kv.Key);
                }
            }
            foreach (string k in done) pending.Remove(k);
        }

        private void Report(string kind, string url, string keyword, string text, string browser, string dedupeKey, int dedupeSeconds)
        {
            DateTime last;
            if (sent.TryGetValue(dedupeKey, out last) && (DateTime.UtcNow - last).TotalSeconds < dedupeSeconds) return;
            sent[dedupeKey] = DateTime.UtcNow;
            if (sent.Count > 500) sent.Clear();
            AgentReport r = new AgentReport();
            r.Kind = kind; r.Url = url; r.Keyword = keyword; r.Text = text; r.Browser = browser;
            try { send(r); } catch { }
        }

        // ------------------------------------------------ сайтове
        public static bool LooksLikeUrl(string s)
        {
            if (string.IsNullOrEmpty(s) || s.IndexOf(' ') >= 0) return false;
            return s.Contains("://") || s.Contains(".");
        }

        public static string HostOf(string url)
        {
            string s = url.Trim().ToLowerInvariant();
            int i = s.IndexOf("://", StringComparison.Ordinal);
            if (i >= 0) s = s.Substring(i + 3);
            int end = s.IndexOfAny(new[] { '/', '?', '#' });
            string host = end >= 0 ? s.Substring(0, end) : s;
            int at = host.LastIndexOf('@');
            if (at >= 0) host = host.Substring(at + 1);
            int colon = host.IndexOf(':');
            if (colon >= 0) host = host.Substring(0, colon);
            return host;
        }

        private static string PathOf(string url)
        {
            string s = url.Trim().ToLowerInvariant();
            int i = s.IndexOf("://", StringComparison.Ordinal);
            if (i >= 0) s = s.Substring(i + 3);
            int slash = s.IndexOf('/');
            return slash >= 0 ? s.Substring(slash) : "/";
        }

        private static bool SiteMatches(string pattern, string host, string path)
        {
            if (pattern == "*") return true;
            string pHost = pattern, pPath = null;
            int slash = pattern.IndexOf('/');
            if (slash >= 0) { pHost = pattern.Substring(0, slash); pPath = pattern.Substring(slash); }
            if (pHost.StartsWith("www.")) pHost = pHost.Substring(4);
            bool hostOk = host == pHost || host.EndsWith("." + pHost, StringComparison.Ordinal);
            return hostOk && (pPath == null || path.StartsWith(pPath, StringComparison.Ordinal));
        }

        public static bool IsBlocked(WebConfig c, string url, out string matched)
        {
            matched = null;
            if (!LooksLikeUrl(url)) return false;
            string host = HostOf(url);
            if (host.Length == 0 || host.IndexOf('.') < 0) return false; // вътрешни страници на браузъра
            string path = PathOf(url);
            if (c.Allowed != null) foreach (string a in c.Allowed) if (SiteMatches(a, host, path)) return false;
            if (c.AllowOnly) { matched = "*"; return true; }
            if (c.Blocked != null) foreach (string b in c.Blocked) if (SiteMatches(b, host, path)) { matched = b; return true; }
            return false;
        }

        // Търсене в Google/Bing/YouTube/DuckDuckGo/Yandex -> самият текст на търсенето.
        public static string SearchTextFromUrl(string url)
        {
            int q = url.IndexOf('?');
            if (q >= 0)
            {
                foreach (string part in url.Substring(q + 1).Split('&', '#'))
                {
                    int eq = part.IndexOf('=');
                    if (eq <= 0) continue;
                    string name = part.Substring(0, eq).ToLowerInvariant();
                    if (name == "q" || name == "query" || name == "search_query" || name == "text" || name == "p" || name == "search")
                        return Decode(part.Substring(eq + 1));
                }
            }
            return Decode(url);
        }

        private static string Decode(string s)
        {
            try { return Uri.UnescapeDataString(s.Replace('+', ' ')); } catch { return s; }
        }

        // ------------------------------------------------ UI Automation
        private static AutomationElement FindAddressBar(IntPtr hwnd)
        {
            try
            {
                AutomationElement root = AutomationElement.FromHandle(hwnd);
                // Първото текстово поле в прозореца на Chrome/Edge/Brave/Firefox е адресната лента.
                return root.FindFirst(TreeScope.Descendants, new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Edit));
            }
            catch { return null; }
        }

        private static string ReadValue(AutomationElement e)
        {
            if (e == null) return null;
            try
            {
                if (e.Current.IsPassword) return null;
                object vp;
                if (e.TryGetCurrentPattern(ValuePattern.Pattern, out vp)) return ((ValuePattern)vp).Current.Value;
            }
            catch { }
            return null;
        }

        private string ProcessName(int pid)
        {
            string n;
            if (procNames.TryGetValue(pid, out n)) return n;
            try { using (Process p = Process.GetProcessById(pid)) n = p.ProcessName; } catch { n = null; }
            if (procNames.Count > 300) procNames.Clear();
            procNames[pid] = n;
            return n;
        }

        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint pid);
    }
}
