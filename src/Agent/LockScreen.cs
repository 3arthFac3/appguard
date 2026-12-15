using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;
using AppGuard.Core;

namespace AppGuard.Agent
{
    // Заключване от администратора: прозорец на цял екран върху всички монитори,
    // който потребителят не може да затвори, докато не дойде команда "Отключи".
    internal class LockScreen
    {
        private readonly List<LockForm> forms = new List<LockForm>();
        private readonly Timer keepOnTop = new Timer();
        private IntPtr hook = IntPtr.Zero;
        private NativeKeyboard.HookProc hookProc; // пазим референция, за да не я събере GC

        public bool IsShown { get { return forms.Count > 0; } }

        public LockScreen()
        {
            keepOnTop.Interval = 1000;
            keepOnTop.Tick += delegate
            {
                foreach (LockForm f in forms) { f.TopMost = true; f.BringToFront(); }
                if (forms.Count > 0) forms[0].Activate();
            };
        }

        public void Show(string message, SupportInfo support, string lang)
        {
            Hide();
            foreach (Screen s in Screen.AllScreens)
            {
                LockForm f = new LockForm(s, s.Primary ? message : null, support, lang);
                f.Show();
                forms.Add(f);
            }
            if (forms.Count > 0) forms[0].Activate();
            keepOnTop.Start();
            hookProc = HookCallback;
            using (Process p = Process.GetCurrentProcess())
            using (ProcessModule m = p.MainModule)
                hook = NativeKeyboard.SetWindowsHookEx(13 /* WH_KEYBOARD_LL */, hookProc, NativeKeyboard.GetModuleHandle(m.ModuleName), 0);
        }

        public void Hide()
        {
            keepOnTop.Stop();
            if (hook != IntPtr.Zero) { NativeKeyboard.UnhookWindowsHookEx(hook); hook = IntPtr.Zero; }
            foreach (LockForm f in forms) { f.AllowClose = true; f.Close(); f.Dispose(); }
            forms.Clear();
        }

        // Спира клавишите, с които може да се излезе от екрана (Win, Alt+Tab, Alt+Esc, Ctrl+Esc, Alt+F4).
        // Ctrl+Alt+Del не може да бъде спрян от програма - затова Диспечерът на задачите е блокиран за учениците,
        // а услугата пуска агента отново, ако някой го затвори.
        private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0)
            {
                int vk = Marshal.ReadInt32(lParam);
                int flags = Marshal.ReadInt32(lParam, 8);
                bool alt = (flags & 0x20) != 0;
                bool ctrl = (NativeKeyboard.GetAsyncKeyState(0x11) & 0x8000) != 0;
                Keys k = (Keys)vk;
                if (k == Keys.LWin || k == Keys.RWin || k == Keys.Apps ||
                    (alt && (k == Keys.Tab || k == Keys.Escape || k == Keys.F4 || k == Keys.Space)) ||
                    (ctrl && k == Keys.Escape))
                    return (IntPtr)1;
            }
            return NativeKeyboard.CallNextHookEx(hook, nCode, wParam, lParam);
        }
    }

    internal class LockForm : Form
    {
        public bool AllowClose;

        public LockForm(Screen screen, string message, SupportInfo support, string lang)
        {
            FormBorderStyle = FormBorderStyle.None;
            StartPosition = FormStartPosition.Manual;
            Bounds = screen.Bounds;
            TopMost = true;
            ShowInTaskbar = false;
            BackColor = Color.FromArgb(18, 32, 56);
            KeyPreview = true;

            if (message == null && !screen.Primary) return; // на допълнителните монитори - само фон

            Label icon = new Label();
            icon.Text = "🔒";
            icon.Font = new Font("Segoe UI Emoji", 64f);
            icon.ForeColor = Color.White;
            icon.TextAlign = ContentAlignment.MiddleCenter;
            icon.SetBounds(0, Height / 2 - 230, Width, 130);

            Label title = new Label();
            title.Text = Strings.Get("lock.title", lang);
            title.Font = new Font("Segoe UI Semibold", 30f);
            title.ForeColor = Color.White;
            title.TextAlign = ContentAlignment.MiddleCenter;
            title.SetBounds(0, Height / 2 - 90, Width, 70);

            Label text = new Label();
            text.Text = string.IsNullOrEmpty(message) ? Strings.Get("lock.default", lang) : message;
            text.Font = new Font("Segoe UI", 16f);
            text.ForeColor = Color.FromArgb(220, 228, 240);
            text.TextAlign = ContentAlignment.TopCenter;
            text.SetBounds(Width / 2 - 450, Height / 2 - 5, 900, 120);

            Label contacts = new Label();
            contacts.Text = Strings.BuildContacts(support, lang);
            contacts.Font = new Font("Segoe UI", 11f);
            contacts.ForeColor = Color.FromArgb(150, 165, 190);
            contacts.TextAlign = ContentAlignment.TopCenter;
            contacts.SetBounds(Width / 2 - 450, Height / 2 + 130, 900, 110);

            Controls.Add(icon); Controls.Add(title); Controls.Add(text); Controls.Add(contacts);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (!AllowClose && e.CloseReason != CloseReason.WindowsShutDown) e.Cancel = true;
            base.OnFormClosing(e);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x80; // WS_EX_TOOLWINDOW - не се показва в Alt+Tab
                return cp;
            }
        }
    }

    internal static class NativeKeyboard
    {
        public delegate IntPtr HookProc(int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern IntPtr SetWindowsHookEx(int idHook, HookProc fn, IntPtr hMod, uint threadId);

        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool UnhookWindowsHookEx(IntPtr hhk);

        [DllImport("user32.dll")]
        public static extern IntPtr CallNextHookEx(IntPtr hhk, int nCode, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        public static extern short GetAsyncKeyState(int vKey);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
        public static extern IntPtr GetModuleHandle(string name);

        [DllImport("user32.dll")]
        public static extern bool LockWorkStation();
    }
}
