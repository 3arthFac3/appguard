using System;
using System.Drawing;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using AppGuard.Core;

namespace AppGuard.Agent
{
    // Агентът работи в сесията на всеки потребител (стартира при влизане).
    // Показва икона до часовника и прозорец, когато услугата блокира програма.
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            bool created;
            using (Mutex m = new Mutex(true, @"Local\AppGuardAgent", out created))
            {
                if (!created) return; // вече работи в тази сесия
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                string demo = args.Length > 0 ? args[0] : null;
                Application.Run(new AgentContext(demo));
            }
        }
    }

    internal class AgentContext : ApplicationContext
    {
        private readonly NotifyIcon tray;
        private readonly Control invoker;
        private readonly Thread pipeThread;
        private volatile bool running = true;
        private AgentMessage config;
        private BlockedForm current;
        private readonly LockScreen lockScreen = new LockScreen();
        private readonly WebMonitor web;
        private readonly object writerLock = new object();
        private StreamWriter writer; // към услугата (сигнали от уеб филтъра)
        private string lockText;

        public AgentContext(string demo)
        {
            web = new WebMonitor(SendReport, delegate(string url, string host)
            {
                Ui(delegate
                {
                    AgentMessage sm = new AgentMessage();
                    sm.Kind = "SiteBlocked"; sm.AppName = host; sm.Path = url;
                    sm.Language = config != null ? config.Language : "bg";
                    sm.Support = config != null ? config.Support : null;
                    ShowBlocked(sm);
                });
            });
            invoker = new Control();
            invoker.CreateControl();

            config = new AgentMessage();
            config.Language = "bg";
            config.Support = new SupportInfo();

            tray = new NotifyIcon();
            tray.Icon = SystemIcons.Shield;
            tray.Visible = true;
            tray.ContextMenuStrip = new ContextMenuStrip();
            tray.DoubleClick += delegate { ShowSupport(); };
            UpdateTray(false);

            pipeThread = new Thread(PipeLoop);
            pipeThread.IsBackground = true;
            pipeThread.Start();

            if (demo == "--demo-lock")
            {
                AgentMessage lm = new AgentMessage();
                lm.Kind = "Config"; lm.Language = "bg"; lm.Locked = true; lm.Text = "Час по математика - компютрите са заключени до 10:40.";
                lm.Support = new SupportInfo(); lm.Support.Company = "ИТ Фирма ООД"; lm.Support.Phone = "+359 888 000 000";
                ApplyLock(lm);
                System.Windows.Forms.Timer close = new System.Windows.Forms.Timer(); close.Interval = 6000; close.Tick += delegate { close.Stop(); lockScreen.Hide(); ExitThread(); }; close.Start();
            }
            if (demo == "--demo")
            {
                AgentMessage m = new AgentMessage();
                m.Kind = "Blocked"; m.Language = "bg"; m.AppName = "Demo Game (game.exe)";
                m.Path = @"C:\Users\Student\Downloads\game.exe"; m.Support = new SupportInfo();
                m.Support.Company = "ИТ Фирма ООД"; m.Support.Phone = "+359 888 000 000"; m.Support.Email = "support@example.bg";
                ShowBlocked(m);
            }
        }

        private void UpdateTray(bool connected)
        {
            string lang = config.Language;
            Strings.Lang = lang;
            string tip = !connected ? Strings.Get("tray.tooltip.offline", lang)
                : (config.Enforce ? Strings.Get("tray.tooltip", lang) : Strings.Get("tray.tooltip.audit", lang));
            tray.Text = tip.Length > 63 ? tip.Substring(0, 63) : tip;
            tray.ContextMenuStrip.Items.Clear();
            tray.ContextMenuStrip.Items.Add(Strings.Get("tray.support", lang), null, delegate { ShowSupport(); });
        }

        private void PipeLoop()
        {
            while (running)
            {
                try
                {
                    using (NamedPipeClientStream pipe = new NamedPipeClientStream(".", Paths.PipeName, PipeDirection.InOut, PipeOptions.Asynchronous))
                    {
                        pipe.Connect(5000);
                        StreamReader r = new StreamReader(pipe, Encoding.UTF8);
                        StreamWriter w = new StreamWriter(pipe, new UTF8Encoding(false));
                        w.AutoFlush = true;
                        lock (writerLock) writer = w;
                        string line;
                        while (running && (line = r.ReadLine()) != null)
                        {
                            AgentMessage m;
                            try { m = Json.Deserialize<AgentMessage>(line); } catch { continue; }
                            Ui(delegate { Handle(m); });
                        }
                    }
                }
                catch { }
                lock (writerLock) writer = null;
                Ui(delegate { UpdateTray(false); });
                if (running) Thread.Sleep(3000);
            }
        }

        [System.Runtime.InteropServices.DllImport("userenv.dll", SetLastError = true)]
        private static extern bool RefreshPolicy(bool bMachine);

        private void SendReport(AgentReport r)
        {
            lock (writerLock)
            {
                if (writer == null) return;
                try { writer.WriteLine(Json.Serialize(r, false)); } catch { writer = null; }
            }
        }

        private void Ui(MethodInvoker a)
        {
            try { if (invoker.IsHandleCreated) invoker.BeginInvoke(a); } catch { }
        }

        private void Handle(AgentMessage m)
        {
            if (m.Kind == "Config")
            {
                config = m;
                if (config.Support == null) config.Support = new SupportInfo();
                UpdateTray(true);
                ApplyLock(m);
                web.Configure(m.Web);
            }
            else if (m.Kind == "LockWorkstation")
            {
                NativeKeyboard.LockWorkStation();
            }
            else if (m.Kind == "Blocked")
            {
                ShowBlocked(m);
            }
            else if (m.Kind == "RefreshPolicy")
            {
                // Правилата за браузъра са променени - казваме на Edge/Chrome да ги прочетат веднага
                ThreadPool.QueueUserWorkItem(delegate { try { RefreshPolicy(false); } catch { } });
            }
            else if (m.Kind == "Message")
            {
                BlockedForm f = new BlockedForm(m, true);
                f.Show();
                f.Activate();
            }
        }

        private void ApplyLock(AgentMessage m)
        {
            if (m.Locked)
            {
                if (!lockScreen.IsShown || lockText != m.Text)
                {
                    lockText = m.Text;
                    lockScreen.Show(m.Text, m.Support, m.Language ?? "bg");
                }
            }
            else if (lockScreen.IsShown)
            {
                lockScreen.Hide();
                lockText = null;
            }
        }

        private void ShowBlocked(AgentMessage m)
        {
            if (current != null && !current.IsDisposed) current.Close();
            current = new BlockedForm(m, false);
            current.Show();
            current.Activate();
        }

        private void ShowSupport()
        {
            AgentMessage m = new AgentMessage();
            m.Kind = "Support"; m.Language = config.Language; m.Support = config.Support;
            BlockedForm f = new BlockedForm(m, true);
            f.Show();
            f.Activate();
        }

        protected override void Dispose(bool disposing)
        {
            running = false;
            if (disposing) { lockScreen.Hide(); web.Stop(); tray.Visible = false; tray.Dispose(); invoker.Dispose(); }
            base.Dispose(disposing);
        }
    }

    internal class BlockedForm : Form
    {
        public BlockedForm(AgentMessage m, bool supportOnly)
        {
            string lang = m.Language ?? "bg";
            bool isMessage = m.Kind == "Message";
            bool isSite = m.Kind == "SiteBlocked";
            Text = isMessage ? Strings.Get("message.title", lang) : supportOnly ? Strings.Get("support.title", lang)
                 : Strings.Get(isSite ? "site.title" : "blocked.title", lang);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true;
            ShowInTaskbar = true;
            Font = new Font("Segoe UI", 10f);
            BackColor = Color.White;
            AutoScaleMode = AutoScaleMode.Dpi;
            Width = 560; Height = 400;

            Panel band = new Panel();
            band.Dock = DockStyle.Top; band.Height = 70;
            band.BackColor = supportOnly ? Color.FromArgb(0, 95, 184) : Color.FromArgb(196, 43, 28);
            PictureBox icon = new PictureBox();
            icon.Image = (supportOnly ? SystemIcons.Information : SystemIcons.Shield).ToBitmap();
            icon.SizeMode = PictureBoxSizeMode.CenterImage;
            icon.SetBounds(16, 15, 40, 40);
            Label head = new Label();
            head.Text = isMessage ? Strings.Get("message.title", lang) : supportOnly ? Strings.Get("support.title", lang)
                      : Strings.Get(isSite ? "site.header" : "blocked.header", lang);
            head.ForeColor = Color.White;
            head.Font = new Font("Segoe UI Semibold", 13f);
            head.SetBounds(66, 12, 470, 46);
            head.TextAlign = ContentAlignment.MiddleLeft;
            band.Controls.Add(icon); band.Controls.Add(head);

            TextBox body = new TextBox();
            body.Multiline = true; body.ReadOnly = true; body.BorderStyle = BorderStyle.None;
            body.BackColor = Color.White; body.TabStop = false;
            body.ScrollBars = ScrollBars.Vertical;
            body.SetBounds(24, 86, 500, 220);
            StringBuilder sb = new StringBuilder();
            if (isMessage)
            {
                sb.Append(m.Text);
                string c = Strings.BuildContacts(m.Support, lang);
                if (c.Length > 0) sb.Append("\r\n\r\n").Append(c);
            }
            else if (supportOnly)
            {
                string c = Strings.BuildContacts(m.Support, lang);
                sb.Append(c.Length > 0 ? c : Strings.Get("support.none", lang));
            }
            else if (isSite)
            {
                sb.Append(Strings.Get("site.label", lang)).Append(": ").Append(m.AppName).Append("\r\n\r\n");
                sb.Append(Strings.Get("site.default", lang));
                string c = Strings.BuildContacts(m.Support, lang);
                if (c.Length > 0) sb.Append("\r\n\r\n").Append(c);
            }
            else
            {
                if (!string.IsNullOrEmpty(m.AppName)) sb.Append(Strings.Get("app", lang)).Append(": ").Append(m.AppName).Append("\r\n\r\n");
                sb.Append(Strings.BuildBlockedMessage(m.Support, lang));
            }
            body.Text = sb.ToString();

            Button ok = new Button();
            ok.Text = Strings.Get("ok", lang);
            ok.SetBounds(404, 316, 120, 34);
            ok.Click += delegate { Close(); };
            AcceptButton = ok; CancelButton = ok;

            Controls.Add(body); Controls.Add(band); Controls.Add(ok);
            Shown += delegate { ok.Focus(); body.SelectionLength = 0; };
        }
    }
}
