using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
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
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            string demo = args.Length > 0 ? args[0] : null;
            bool created;
            using (Mutex m = new Mutex(true, @"Local\AppGuardAgent", out created))
            {
                if (!created) return; // вече работи в тази сесия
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
        private volatile bool screenOn;
        private Thread screenThread;
        private ScreenIndicator indicator;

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
            tray.Icon = AppIcon.Get(SystemInformation.SmallIconSize.Width);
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
            else if (m.Kind == "ScreenStart") StartScreen();
            else if (m.Kind == "ScreenStop") StopScreen();
        }

        // Жив екран: заснемаме екрана и го пращаме на услугата, докато учителят гледа.
        // На ученика се показва видим надпис, че екранът се наблюдава (прозрачно наблюдение).
        private void StartScreen()
        {
            if (screenOn) return;
            screenOn = true;
            if (indicator == null || indicator.IsDisposed) indicator = new ScreenIndicator(config != null ? config.Language : "bg");
            indicator.Show();
            screenThread = new Thread(ScreenLoop);
            screenThread.IsBackground = true;
            screenThread.Start();
        }

        private void StopScreen()
        {
            screenOn = false;
            if (indicator != null && !indicator.IsDisposed) { try { indicator.Hide(); } catch { } }
        }

        private void ScreenLoop()
        {
            while (running && screenOn)
            {
                string frame = null;
                try { frame = CaptureBase64(); } catch { }
                if (frame != null) SendReport(new AgentReport { Kind = "Screen", Frame = frame });
                for (int i = 0; i < 6 && running && screenOn; i++) Thread.Sleep(45); // ~3-4 кадъра/сек
            }
        }

        // Заснема основния екран, смалява до макс. 1152px ширина и го връща като JPEG (base64).
        private static string CaptureBase64()
        {
            Rectangle b = Screen.PrimaryScreen.Bounds;
            if (b.Width <= 0 || b.Height <= 0) return null;
            using (Bitmap shot = new Bitmap(b.Width, b.Height, PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(shot)) g.CopyFromScreen(b.Location, Point.Empty, b.Size);
                int maxW = 1152;
                Bitmap outp = shot;
                bool scaled = false;
                if (b.Width > maxW)
                {
                    int w = maxW, hh = (int)((long)b.Height * maxW / b.Width);
                    outp = new Bitmap(w, hh, PixelFormat.Format24bppRgb);
                    using (Graphics g2 = Graphics.FromImage(outp))
                    {
                        g2.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        g2.DrawImage(shot, 0, 0, w, hh);
                    }
                    scaled = true;
                }
                try
                {
                    using (MemoryStream ms = new MemoryStream())
                    {
                        EncoderParameters ep = new EncoderParameters(1);
                        ep.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 45L);
                        outp.Save(ms, JpegCodec(), ep);
                        return Convert.ToBase64String(ms.ToArray());
                    }
                }
                finally { if (scaled) outp.Dispose(); }
            }
        }

        private static ImageCodecInfo jpegCodec;
        private static ImageCodecInfo JpegCodec()
        {
            if (jpegCodec == null)
                foreach (ImageCodecInfo c in ImageCodecInfo.GetImageEncoders())
                    if (c.FormatID == ImageFormat.Jpeg.Guid) { jpegCodec = c; break; }
            return jpegCodec;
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
            screenOn = false;
            if (disposing) { lockScreen.Hide(); web.Stop(); tray.Visible = false; tray.Dispose(); if (indicator != null) indicator.Dispose(); invoker.Dispose(); }
            base.Dispose(disposing);
        }
    }

    // Малък надпис в горния край на екрана: показва на ученика, че екранът се наблюдава.
    internal class ScreenIndicator : Form
    {
        protected override bool ShowWithoutActivation { get { return true; } }

        public ScreenIndicator(string lang)
        {
            bool en = lang == "en";
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            ShowInTaskbar = false;
            TopMost = true;
            BackColor = Color.FromArgb(28, 28, 30);
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            FlowLayoutPanel row = new FlowLayoutPanel();
            row.AutoSize = true;
            row.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            row.Padding = new Padding(12, 6, 12, 6);
            row.WrapContents = false;
            Label dot = new Label();
            dot.AutoSize = true;
            dot.Margin = new Padding(0, 1, 7, 0);
            dot.ForeColor = Color.FromArgb(255, 69, 58);
            dot.Font = new Font("Segoe UI", 10f);
            dot.Text = "●";
            Label l = new Label();
            l.AutoSize = true;
            l.Margin = new Padding(0);
            l.ForeColor = Color.White;
            l.Font = new Font("Segoe UI Semibold", 9.5f);
            l.Text = en ? "Your screen is being viewed by a teacher" : "Екранът се наблюдава от учител";
            row.Controls.Add(dot);
            row.Controls.Add(l);
            Controls.Add(row);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            Left = wa.Left + (wa.Width - Width) / 2;
            Top = wa.Top + 8;
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE
                cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW (без бутон в лентата)
                return cp;
            }
        }
    }

    internal class BlockedForm : Form
    {
        public BlockedForm(AgentMessage m, bool supportOnly)
        {
            string lang = m.Language ?? "bg";
            bool isMessage = m.Kind == "Message";
            bool isSite = m.Kind == "SiteBlocked";
            bool danger = !supportOnly && !isMessage;   // блокиране = червено; поддръжка/съобщение = синьо

            Color brand = Color.FromArgb(37, 99, 235);      // EduSafe синьо
            Color brandDk = Color.FromArgb(29, 78, 216);
            Color red = Color.FromArgb(211, 47, 47);
            Color redDk = Color.FromArgb(185, 28, 28);
            Color ink = Color.FromArgb(31, 42, 68);
            Color bandColor = danger ? red : brand;
            Color btnColor = danger ? red : brand;
            Color btnHover = danger ? redDk : brandDk;

            string title = isMessage ? Strings.Get("message.title", lang)
                         : supportOnly ? Strings.Get("support.title", lang)
                         : Strings.Get(isSite ? "site.title" : "blocked.title", lang);
            string header = isMessage ? Strings.Get("message.title", lang)
                          : supportOnly ? Strings.Get("support.title", lang)
                          : Strings.Get(isSite ? "site.header" : "blocked.header", lang);

            Text = title;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            TopMost = true; ShowInTaskbar = true;
            Font = new Font("Segoe UI", 10f);
            BackColor = Color.White;
            AutoScaleMode = AutoScaleMode.Dpi;
            try { Icon = AppIcon.Get(32); } catch { }

            // --- текст на съобщението ---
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
            string bodyText = sb.ToString();

            // --- размери според дължината на текста ---
            int bandH = 92, pad = 28, footerH = 76, W = 580;
            int bodyW = W - pad * 2;
            Font bodyFont = new Font("Segoe UI", 10.5f);
            int measured = TextRenderer.MeasureText(bodyText, bodyFont,
                new Size(bodyW - 6, int.MaxValue), TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl).Height + 12;
            int bodyH = Math.Max(96, Math.Min(360, measured));
            int H = bandH + 18 + bodyH + footerH;
            ClientSize = new Size(W, H);

            // --- цветна лента с лого и заглавие ---
            Panel band = new Panel();
            band.SetBounds(0, 0, W, bandH);
            band.BackColor = bandColor;

            Panel chip = new Panel();
            chip.SetBounds(26, (bandH - 56) / 2, 56, 56);
            chip.BackColor = Color.White;
            PictureBox icon = new PictureBox();
            icon.Dock = DockStyle.Fill;
            icon.SizeMode = PictureBoxSizeMode.CenterImage;
            try { icon.Image = AppIcon.Get(34).ToBitmap(); } catch { }
            chip.Controls.Add(icon);

            Label head = new Label();
            head.Text = header;
            head.ForeColor = Color.White;
            head.Font = new Font("Segoe UI Semibold", 14.25f);
            head.SetBounds(98, 0, W - 122, bandH);
            head.TextAlign = ContentAlignment.MiddleLeft;

            band.Controls.Add(chip); band.Controls.Add(head);

            // --- тяло ---
            TextBox body = new TextBox();
            body.Multiline = true; body.ReadOnly = true; body.BorderStyle = BorderStyle.None;
            body.BackColor = Color.White; body.ForeColor = ink; body.TabStop = false;
            body.Font = bodyFont;
            body.ScrollBars = measured > bodyH ? ScrollBars.Vertical : ScrollBars.None;
            body.SetBounds(pad, bandH + 18, bodyW, bodyH);
            body.Text = bodyText;

            // --- разделител + бутон ---
            Panel sep = new Panel();
            sep.SetBounds(0, H - footerH, W, 1);
            sep.BackColor = Color.FromArgb(230, 234, 240);

            Button ok = new Button();
            ok.Text = Strings.Get("ok", lang);
            ok.Font = new Font("Segoe UI Semibold", 10f);
            ok.ForeColor = Color.White;
            ok.BackColor = btnColor;
            ok.FlatStyle = FlatStyle.Flat;
            ok.FlatAppearance.BorderSize = 0;
            ok.FlatAppearance.MouseOverBackColor = btnHover;
            ok.Cursor = Cursors.Hand;
            ok.SetBounds(W - pad - 128, H - footerH + (footerH - 42) / 2, 128, 42);
            ok.Click += delegate { Close(); };
            AcceptButton = ok; CancelButton = ok;

            Controls.Add(body); Controls.Add(sep); Controls.Add(ok); Controls.Add(band);

            Shown += delegate
            {
                RoundControl(chip, 16);
                RoundControl(ok, 10);
                ok.Focus();
                body.SelectionStart = 0; body.SelectionLength = 0;
            };
        }

        private static void RoundControl(Control c, int r)
        {
            int w = c.Width, h = c.Height;
            using (GraphicsPath p = new GraphicsPath())
            {
                p.AddArc(0, 0, r, r, 180, 90);
                p.AddArc(w - r, 0, r, r, 270, 90);
                p.AddArc(w - r, h - r, r, r, 0, 90);
                p.AddArc(0, h - r, r, r, 90, 90);
                p.CloseFigure();
                c.Region = new Region(p);
            }
        }
    }
}
