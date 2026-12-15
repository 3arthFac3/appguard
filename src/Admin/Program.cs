using System;
using System.Security.Principal;
using System.Windows.Forms;
using AppGuard.Core;

namespace AppGuard.Admin
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            Policy policy;
            try { policy = PolicyStore.Load(); }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "AppGuard", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            Strings.Lang = policy.Language;

            bool isAdmin = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
            if (!isAdmin && Environment.GetEnvironmentVariable("APPGUARD_DATA") == null)
            {
                MessageBox.Show(Strings.Get("needAdmin"), "AppGuard", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (string.IsNullOrEmpty(policy.AdminPasswordHash))
            {
                // Първо стартиране: задаване на парола
                string pw = InputDialog.AskNewPassword(null);
                if (pw == null) return;
                policy.AdminPasswordHash = Password.Hash(pw);
                PolicyStore.Save(policy, "local");
            }
            else
            {
                int attempts = 0;
                while (true)
                {
                    string pw;
                    using (InputDialog d = new InputDialog(Strings.Get("login.title") + " – AppGuard", Strings.Get("login.prompt"), "", true, null))
                    {
                        if (d.ShowDialog() != DialogResult.OK) return;
                        pw = d.Value;
                    }
                    if (Password.Verify(pw, policy.AdminPasswordHash)) break;
                    attempts++;
                    MessageBox.Show(Strings.Get("login.wrong"), "AppGuard", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    if (attempts >= 5) return;
                    System.Threading.Thread.Sleep(1000 * attempts);
                }
            }

            Application.Run(new MainForm(policy));
        }
    }
}
