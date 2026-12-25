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
                MessageBox.Show(ex.Message, "EduSafe", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            Strings.Lang = policy.Language;

            bool isAdmin = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
            if (!isAdmin && Environment.GetEnvironmentVariable("APPGUARD_DATA") == null)
            {
                MessageBox.Show(Strings.Get("needAdmin"), "EduSafe", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Управлявана от конзола машина: входът в панела се проверява ОНЛАЙН срещу конзолата
            // (администраторите на конзолата), а не с локална парола. Така паролите на собствениците
            // не се пазят по ученическите компютри. Самостоятелна инсталация (без конзола) ползва
            // локална парола, както преди.
            bool managed = policy.Server != null && policy.Server.Enabled && !string.IsNullOrEmpty(policy.Server.Url);
            DeviceInfo device = managed ? DeviceStore.LoadOrCreate() : null;
            bool online = managed && device != null && !string.IsNullOrEmpty(device.DeviceId) && !string.IsNullOrEmpty(device.DeviceToken);

            if (online)
            {
                int attempts = 0;
                while (true)
                {
                    string user, pass;
                    if (!InputDialog.AskLogin(null, Strings.Get("login.title") + " – EduSafe",
                            Strings.Get("login.user"), Strings.Get("login.pass"), out user, out pass))
                        return;
                    ServerAuthResult res = ServerClient.VerifyAdmin(policy.Server.Url, device.DeviceId, device.DeviceToken, user, pass);
                    if (res == ServerAuthResult.Ok) break;
                    if (res == ServerAuthResult.NoConnection)
                    {
                        MessageBox.Show(Strings.Get("login.offline"), "EduSafe", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    MessageBox.Show(Strings.Get(res == ServerAuthResult.TooMany ? "login.throttled" : "login.wrong"),
                        "EduSafe", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    if (res == ServerAuthResult.TooMany) return;
                    attempts++;
                    if (attempts >= 5) return;
                    System.Threading.Thread.Sleep(1000 * attempts);
                }
            }
            else if (string.IsNullOrEmpty(policy.AdminPasswordHash))
            {
                // Самостоятелна инсталация (без конзола): първо стартиране – задаване на локална парола.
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
                    using (InputDialog d = new InputDialog(Strings.Get("login.title") + " – EduSafe", Strings.Get("login.prompt"), "", true, null))
                    {
                        if (d.ShowDialog() != DialogResult.OK) return;
                        pw = d.Value;
                    }
                    if (Password.Verify(pw, policy.AdminPasswordHash)) break;
                    attempts++;
                    MessageBox.Show(Strings.Get("login.wrong"), "EduSafe", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    if (attempts >= 5) return;
                    System.Threading.Thread.Sleep(1000 * attempts);
                }
            }

            Application.Run(new MainForm(policy));
        }
    }
}
