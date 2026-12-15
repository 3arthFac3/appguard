using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.ServiceProcess;
using System.Windows.Forms;
using AppGuard.Core;

namespace AppGuard.Admin
{
    internal class MainForm : Form
    {
        private readonly Policy policy;
        private bool dirty;
        private bool loading;

        // Профили
        private ListBox lstProfiles;
        private ComboBox cmbMode;
        private CheckBox chkTools;
        private TextBox txtTools;
        private Label lblBaseHint;
        private ListView lvRules;
        private Button btnRename, btnDelete;

        // Потребители
        private ListView lvUsers;
        private ComboBox cmbAssign, cmbDefault, cmbAdmins;

        // Настройки
        private ComboBox cmbLang;
        private RadioButton rbEnforce, rbAudit;
        private TextBox txtCompany, txtPhone, txtEmail, txtWeb, txtMsgBg, txtMsgEn;
        private CheckBox chkServer;
        private TextBox txtUrl, txtKey, txtGroup;
        private NumericUpDown numInterval;

        // Събития
        private ListView lvEvents;

        private Label lblService;

        public MainForm(Policy policy)
        {
            this.policy = policy;
            Text = Strings.Get("admin.title") + "  v" + AppVersion.Current;
            Font = new Font("Segoe UI", 9.5f);
            AutoScaleMode = AutoScaleMode.Dpi;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1040, 700);
            MinimumSize = new Size(900, 600);
            Icon = SystemIcons.Shield;

            TabControl tabs = new TabControl();
            tabs.SetBounds(8, 8, 1024, 630);
            tabs.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            tabs.TabPages.Add(BuildProfilesTab());
            tabs.TabPages.Add(BuildUsersTab());
            tabs.TabPages.Add(BuildSettingsTab());
            tabs.TabPages.Add(BuildEventsTab());
            tabs.TabPages.Add(BuildLicenseTab());
            tabs.SelectedIndexChanged += delegate { if (tabs.SelectedIndex == 1) RefreshUserProfileCombos(); };

            lblService = new Label();
            lblService.SetBounds(12, 652, 600, 30);
            lblService.TextAlign = ContentAlignment.MiddleLeft;
            lblService.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;

            Button save = new Button();
            save.Text = Strings.Get("save");
            save.SetBounds(830, 648, 200, 38);
            save.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            save.Font = new Font("Segoe UI Semibold", 10f);
            save.Click += delegate { Save(); };

            Controls.Add(tabs); Controls.Add(lblService); Controls.Add(save);

            LoadProfiles();
            LoadSettings();
            LoadUsers();
            LoadEvents();
            UpdateServiceStatus();
            Timer t = new Timer(); t.Interval = 3000; t.Tick += delegate { UpdateServiceStatus(); }; t.Start();

            FormClosing += OnClosing;
        }

        private void MarkDirty() { if (!loading) dirty = true; }

        // ---------------------------------------------------------------- Профили
        private TabPage BuildProfilesTab()
        {
            TabPage p = new TabPage(Strings.Get("tab.profiles"));
            p.Size = new Size(1016, 600); // размерът трябва да е зададен преди котвите (Anchor)

            lstProfiles = new ListBox();
            lstProfiles.SetBounds(10, 10, 240, 520);
            lstProfiles.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
            lstProfiles.IntegralHeight = false;
            lstProfiles.SelectedIndexChanged += delegate { ShowProfile(); };

            Button add = new Button(); add.Text = Strings.Get("profile.add"); add.SetBounds(10, 540, 240, 28);
            btnRename = new Button(); btnRename.Text = Strings.Get("profile.rename"); btnRename.SetBounds(10, 570, 118, 28);
            btnDelete = new Button(); btnDelete.Text = Strings.Get("profile.delete"); btnDelete.SetBounds(132, 570, 118, 28);
            foreach (Control c in new Control[] { add, btnRename, btnDelete }) c.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            add.Click += delegate { AddProfile(); };
            btnRename.Click += delegate { RenameProfile(); };
            btnDelete.Click += delegate { DeleteProfile(); };

            Label lm = new Label(); lm.Text = Strings.Get("profile.mode"); lm.SetBounds(270, 14, 90, 24);
            cmbMode = new ComboBox(); cmbMode.DropDownStyle = ComboBoxStyle.DropDownList; cmbMode.SetBounds(360, 10, 300, 26);
            cmbMode.Items.Add(new ComboItem(ProfileMode.Restricted, Strings.Get("mode.restricted")));
            cmbMode.Items.Add(new ComboItem(ProfileMode.Unrestricted, Strings.Get("mode.unrestricted")));
            cmbMode.SelectedIndexChanged += delegate
            {
                Profile pr = SelectedProfile;
                if (pr == null || loading || pr.IsBase) return;
                pr.Mode = ((ComboItem)cmbMode.SelectedItem).Id;
                MarkDirty(); UpdateProfileEnabled();
            };

            chkTools = new CheckBox(); chkTools.Text = Strings.Get("profile.blocktools"); chkTools.SetBounds(270, 44, 400, 24);
            chkTools.CheckedChanged += delegate
            {
                Profile pr = SelectedProfile; if (pr == null || loading) return;
                pr.BlockSystemTools = chkTools.Checked; MarkDirty(); txtTools.Enabled = chkTools.Checked;
            };
            txtTools = new TextBox(); txtTools.SetBounds(270, 70, 735, 26);
            txtTools.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtTools.TextChanged += delegate
            {
                Profile pr = SelectedProfile; if (pr == null || loading) return;
                pr.SystemTools = new List<string>();
                foreach (string s in txtTools.Text.Split(new char[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries)) pr.SystemTools.Add(s.Trim());
                MarkDirty();
            };

            lblBaseHint = new Label(); lblBaseHint.Text = Strings.Get("rules.base.hint"); lblBaseHint.SetBounds(270, 44, 735, 50);
            lblBaseHint.ForeColor = Color.FromArgb(0, 80, 160);
            lblBaseHint.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;

            lvRules = new ListView(); lvRules.View = View.Details; lvRules.FullRowSelect = true; lvRules.HideSelection = false;
            lvRules.SetBounds(270, 106, 735, 424);
            lvRules.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            lvRules.Columns.Add(Strings.Get("rules.name"), 220);
            lvRules.Columns.Add(Strings.Get("rules.type"), 140);
            lvRules.Columns.Add(Strings.Get("rules.value"), 360);

            Button bInst = new Button(); bInst.Text = Strings.Get("rules.fromInstalled"); bInst.SetBounds(270, 540, 190, 30);
            Button bFile = new Button(); bFile.Text = Strings.Get("rules.addFile"); bFile.SetBounds(464, 540, 130, 30);
            Button bFolder = new Button(); bFolder.Text = Strings.Get("rules.addFolder"); bFolder.SetBounds(598, 540, 130, 30);
            Button bManual = new Button(); bManual.Text = Strings.Get("rules.addManual"); bManual.SetBounds(732, 540, 140, 30);
            Button bRemove = new Button(); bRemove.Text = Strings.Get("rules.remove"); bRemove.SetBounds(876, 540, 129, 30);
            foreach (Control c in new Control[] { bInst, bFile, bFolder, bManual, bRemove }) c.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            bInst.Click += delegate { AddFromInstalled(); };
            bFile.Click += delegate { AddFile(); };
            bFolder.Click += delegate { AddFolder(); };
            bManual.Click += delegate { using (ManualRuleDialog d = new ManualRuleDialog()) if (d.ShowDialog(this) == DialogResult.OK) AddRules(new AppRule[] { d.Result }); };
            bRemove.Click += delegate { RemoveRules(); };
            lvRules.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Delete) RemoveRules(); };

            p.Controls.AddRange(new Control[] { lstProfiles, add, btnRename, btnDelete, lm, cmbMode, chkTools, txtTools, lblBaseHint, lvRules, bInst, bFile, bFolder, bManual, bRemove });
            return p;
        }

        private Profile SelectedProfile
        {
            get { ComboItem it = lstProfiles.SelectedItem as ComboItem; return it == null ? null : policy.FindProfile(it.Id); }
        }

        private string DisplayName(Profile p) { return p.IsBase ? Strings.Get("profile.base") : p.Name; }

        private void LoadProfiles()
        {
            string sel = SelectedProfile != null ? SelectedProfile.Id : null;
            lstProfiles.Items.Clear();
            foreach (Profile p in policy.Profiles) lstProfiles.Items.Add(new ComboItem(p.Id, DisplayName(p)));
            int idx = 0;
            for (int i = 0; i < lstProfiles.Items.Count; i++) if (((ComboItem)lstProfiles.Items[i]).Id == (sel ?? DefaultPolicy.StudentsId)) idx = i;
            if (lstProfiles.Items.Count > 0) lstProfiles.SelectedIndex = idx;
        }

        private void ShowProfile()
        {
            Profile p = SelectedProfile;
            if (p == null) return;
            loading = true;
            cmbMode.SelectedIndex = p.IsRestricted ? 0 : 1;
            chkTools.Checked = p.BlockSystemTools;
            txtTools.Text = string.Join(", ", p.SystemTools.ToArray());
            lvRules.Items.Clear();
            foreach (AppRule r in p.Rules)
            {
                ListViewItem it = new ListViewItem(new string[] { r.Name, Strings.Get("type." + r.Type), r.Value });
                it.Tag = r;
                lvRules.Items.Add(it);
            }
            loading = false;
            UpdateProfileEnabled();
        }

        private void UpdateProfileEnabled()
        {
            Profile p = SelectedProfile;
            if (p == null) return;
            bool isBase = p.IsBase;
            cmbMode.Enabled = !isBase;
            chkTools.Visible = txtTools.Visible = !isBase;
            lblBaseHint.Visible = isBase;
            txtTools.Enabled = chkTools.Checked;
            lvRules.Enabled = p.IsRestricted;
            btnRename.Enabled = btnDelete.Enabled = !isBase;
        }

        private void AddProfile()
        {
            string name = InputDialog.Ask(this, Strings.Get("profile.add"), Strings.Get("profile.name"), "");
            if (string.IsNullOrEmpty(name)) return;
            Profile p = new Profile();
            p.Id = Guid.NewGuid().ToString("N").Substring(0, 12);
            p.Name = name;
            p.Mode = ProfileMode.Restricted;
            p.BlockSystemTools = true;
            p.SystemTools = new List<string>(DefaultPolicy.DefaultSystemTools);
            p.Rules = new List<AppRule>();
            policy.Profiles.Add(p);
            MarkDirty();
            LoadProfiles();
            lstProfiles.SelectedIndex = lstProfiles.Items.Count - 1;
        }

        private void RenameProfile()
        {
            Profile p = SelectedProfile;
            if (p == null || p.IsBase) return;
            string name = InputDialog.Ask(this, Strings.Get("profile.rename"), Strings.Get("profile.name"), p.Name);
            if (string.IsNullOrEmpty(name)) return;
            p.Name = name;
            MarkDirty();
            LoadProfiles();
        }

        private void DeleteProfile()
        {
            Profile p = SelectedProfile;
            if (p == null || p.IsBase) return;
            bool used = policy.DefaultProfileId == p.Id || policy.AdministratorsProfileId == p.Id;
            if (used)
            {
                MessageBox.Show(this, Strings.Get("profile.cannotdelete"), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (MessageBox.Show(this, string.Format(Strings.Get("confirm.delete"), p.Name), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            policy.Profiles.Remove(p);
            policy.Assignments.RemoveAll(delegate(UserAssignment a) { return a.ProfileId == p.Id; });
            MarkDirty();
            LoadProfiles();
            LoadUsers();
        }

        private void AddRules(IEnumerable<AppRule> rules)
        {
            Profile p = SelectedProfile;
            if (p == null) return;
            foreach (AppRule r in rules)
            {
                if (r == null || string.IsNullOrEmpty(r.Value)) continue;
                bool dup = false;
                foreach (AppRule e in p.Rules)
                    if (e.Type == r.Type && string.Equals(e.Value, r.Value, StringComparison.OrdinalIgnoreCase)) { dup = true; break; }
                if (!dup) p.Rules.Add(r);
            }
            MarkDirty();
            ShowProfile();
        }

        private void AddFromInstalled()
        {
            using (InstalledForm f = new InstalledForm())
                if (f.ShowDialog(this) == DialogResult.OK) AddRules(f.Result);
        }

        private void AddFile()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = "Programs (*.exe)|*.exe|All files (*.*)|*.*";
                if (d.ShowDialog(this) != DialogResult.OK) return;
                using (FileRuleDialog f = new FileRuleDialog(d.FileName))
                    if (f.ShowDialog(this) == DialogResult.OK) AddRules(new AppRule[] { f.Result });
            }
        }

        private void AddFolder()
        {
            using (FolderBrowserDialog d = new FolderBrowserDialog())
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                string dir = PolicyEngine.EnsureSlash(d.SelectedPath);
                if (!PathHelper.IsProtectedLocation(dir) || PathHelper.IsProgramFilesRoot(dir))
                {
                    if (MessageBox.Show(this, Strings.Get("folder.userWritable"), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
                }
                AddRules(new AppRule[] { AppRule.Create(Path.GetFileName(dir.TrimEnd('\\')), RuleType.Folder, PathHelper.Contract(dir)) });
            }
        }

        private void RemoveRules()
        {
            Profile p = SelectedProfile;
            if (p == null || lvRules.SelectedItems.Count == 0) return;
            foreach (ListViewItem it in lvRules.SelectedItems) p.Rules.Remove((AppRule)it.Tag);
            MarkDirty();
            ShowProfile();
        }

        // ---------------------------------------------------------------- Потребители
        private TabPage BuildUsersTab()
        {
            TabPage p = new TabPage(Strings.Get("tab.users"));
            p.Size = new Size(1016, 600); // размерът трябва да е зададен преди котвите (Anchor)

            Label ld = new Label(); ld.Text = Strings.Get("users.default"); ld.SetBounds(10, 14, 330, 24);
            cmbDefault = new ComboBox(); cmbDefault.DropDownStyle = ComboBoxStyle.DropDownList; cmbDefault.SetBounds(350, 10, 300, 26);
            Label la = new Label(); la.Text = Strings.Get("users.admins"); la.SetBounds(10, 46, 330, 24);
            cmbAdmins = new ComboBox(); cmbAdmins.DropDownStyle = ComboBoxStyle.DropDownList; cmbAdmins.SetBounds(350, 42, 300, 26);
            cmbDefault.SelectedIndexChanged += delegate { if (!loading && cmbDefault.SelectedItem != null) { policy.DefaultProfileId = ((ComboItem)cmbDefault.SelectedItem).Id; MarkDirty(); LoadUsers(); } };
            cmbAdmins.SelectedIndexChanged += delegate { if (!loading && cmbAdmins.SelectedItem != null) { policy.AdministratorsProfileId = ((ComboItem)cmbAdmins.SelectedItem).Id; MarkDirty(); } };

            lvUsers = new ListView(); lvUsers.View = View.Details; lvUsers.FullRowSelect = true; lvUsers.HideSelection = false;
            lvUsers.SetBounds(10, 82, 995, 450);
            lvUsers.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            lvUsers.Columns.Add(Strings.Get("users.account"), 380);
            lvUsers.Columns.Add(Strings.Get("users.kind"), 130);
            lvUsers.Columns.Add(Strings.Get("users.profile"), 300);

            Label ls = new Label(); ls.Text = Strings.Get("users.setProfile"); ls.SetBounds(10, 546, 250, 24);
            cmbAssign = new ComboBox(); cmbAssign.DropDownStyle = ComboBoxStyle.DropDownList; cmbAssign.SetBounds(262, 542, 300, 26);
            Button apply = new Button(); apply.Text = "OK"; apply.SetBounds(568, 541, 80, 28);
            Button refresh = new Button(); refresh.Text = Strings.Get("users.refresh"); refresh.SetBounds(885, 541, 120, 28);
            foreach (Control c in new Control[] { ls, cmbAssign, apply }) c.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            refresh.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            apply.Click += delegate { AssignSelected(); };
            refresh.Click += delegate { LoadUsers(); };

            p.Controls.AddRange(new Control[] { ld, cmbDefault, la, cmbAdmins, lvUsers, ls, cmbAssign, apply, refresh });
            return p;
        }

        private void FillProfileCombo(ComboBox c, string selectedId, bool withDefault)
        {
            c.Items.Clear();
            if (withDefault) c.Items.Add(new ComboItem(null, Strings.Get("users.auto")));
            foreach (Profile p in policy.Profiles)
            {
                if (p.IsBase) continue;
                c.Items.Add(new ComboItem(p.Id, p.Name));
                if (p.Id == selectedId) c.SelectedIndex = c.Items.Count - 1;
            }
            if (c.SelectedIndex < 0 && c.Items.Count > 0) c.SelectedIndex = 0;
        }

        private void RefreshUserProfileCombos()
        {
            loading = true;
            FillProfileCombo(cmbDefault, policy.DefaultProfileId, false);
            FillProfileCombo(cmbAdmins, policy.AdministratorsProfileId, false);
            FillProfileCombo(cmbAssign, null, true);
            loading = false;
            LoadUsers();
        }

        private void LoadUsers()
        {
            if (cmbDefault.Items.Count == 0) { RefreshUserProfileCombos(); return; }
            List<LocalAccount> accounts = LocalAccounts.List();
            // Присвоявания за акаунти, които вече не съществуват на този компютър, също се показват.
            foreach (UserAssignment a in policy.Assignments)
            {
                bool found = false;
                foreach (LocalAccount la in accounts) if (la.Sid == a.Sid) { found = true; break; }
                if (!found) { LocalAccount x = new LocalAccount(); x.Sid = a.Sid; x.Name = a.Account ?? a.Sid; x.IsGroup = a.IsGroup; accounts.Add(x); }
            }
            Profile def = policy.FindProfile(policy.DefaultProfileId);
            Profile adm = policy.FindProfile(policy.AdministratorsProfileId);
            lvUsers.BeginUpdate();
            lvUsers.Items.Clear();
            foreach (LocalAccount la in accounts)
            {
                UserAssignment asg = policy.Assignments.Find(delegate(UserAssignment a) { return a.Sid == la.Sid; });
                Profile pr = asg != null ? policy.FindProfile(asg.ProfileId) : null;
                Profile eff = la.IsAdmin && adm != null ? adm : def;
                string prof = pr != null ? pr.Name : Strings.Get("users.auto") + (eff != null && !la.IsGroup ? " → " + eff.Name : "");
                ListViewItem it = new ListViewItem(new string[] { la.Name, Strings.Get(la.IsGroup ? "users.group" : "users.user"), prof });
                it.Tag = la;
                if (pr != null) it.Font = new Font(lvUsers.Font, FontStyle.Bold);
                lvUsers.Items.Add(it);
            }
            lvUsers.EndUpdate();
        }

        private void AssignSelected()
        {
            ComboItem target = cmbAssign.SelectedItem as ComboItem;
            if (target == null) return;
            foreach (ListViewItem it in lvUsers.SelectedItems)
            {
                LocalAccount la = (LocalAccount)it.Tag;
                policy.Assignments.RemoveAll(delegate(UserAssignment a) { return a.Sid == la.Sid; });
                if (target.Id != null)
                {
                    UserAssignment a = new UserAssignment();
                    a.Sid = la.Sid; a.Account = la.Name; a.IsGroup = la.IsGroup; a.ProfileId = target.Id;
                    policy.Assignments.Add(a);
                }
            }
            MarkDirty();
            LoadUsers();
        }

        // ---------------------------------------------------------------- Настройки
        private TabPage BuildSettingsTab()
        {
            TabPage p = new TabPage(Strings.Get("tab.settings"));
            p.Size = new Size(1016, 600); // размерът трябва да е зададен преди котвите (Anchor)

            Label ll = new Label(); ll.Text = Strings.Get("settings.language"); ll.SetBounds(14, 16, 200, 24);
            cmbLang = new ComboBox(); cmbLang.DropDownStyle = ComboBoxStyle.DropDownList; cmbLang.SetBounds(220, 12, 200, 26);
            cmbLang.Items.Add(new ComboItem("bg", "Български"));
            cmbLang.Items.Add(new ComboItem("en", "English"));
            cmbLang.SelectedIndexChanged += delegate { if (!loading) { policy.Language = ((ComboItem)cmbLang.SelectedItem).Id; MarkDirty(); } };

            GroupBox gm = new GroupBox(); gm.Text = Strings.Get("settings.mode"); gm.SetBounds(14, 46, 970, 78);
            rbEnforce = new RadioButton(); rbEnforce.Text = Strings.Get("settings.enforce"); rbEnforce.SetBounds(14, 22, 960, 24);
            rbAudit = new RadioButton(); rbAudit.Text = Strings.Get("settings.audit"); rbAudit.SetBounds(14, 48, 960, 24);
            rbEnforce.CheckedChanged += delegate { if (!loading) { policy.Enforce = rbEnforce.Checked; MarkDirty(); } };
            gm.Controls.Add(rbEnforce); gm.Controls.Add(rbAudit);

            GroupBox gs = new GroupBox(); gs.Text = Strings.Get("settings.support"); gs.SetBounds(14, 130, 970, 240);
            txtCompany = AddField(gs, Strings.Get("support.company") + ":", 24, 420, 10);
            txtPhone = AddField(gs, Strings.Get("support.phone") + ":", 56, 420, 10);
            txtEmail = AddField(gs, Strings.Get("support.email") + ":", 88, 420, 10);
            txtWeb = AddField(gs, Strings.Get("support.web") + ":", 120, 420, 10);
            txtMsgBg = AddField(gs, Strings.Get("settings.msgBg"), 152, 800, 10);
            txtMsgEn = AddField(gs, Strings.Get("settings.msgEn"), 184, 800, 10);
            Label hint = new Label(); hint.Text = Strings.Get("settings.msgHint"); hint.ForeColor = Color.Gray; hint.SetBounds(150, 212, 400, 22);
            gs.Controls.Add(hint);

            GroupBox gv = new GroupBox(); gv.Text = Strings.Get("settings.server"); gv.SetBounds(14, 376, 970, 156);
            chkServer = new CheckBox(); chkServer.Text = Strings.Get("settings.serverEnabled"); chkServer.SetBounds(14, 24, 200, 24);
            chkServer.CheckedChanged += delegate { if (!loading) { policy.Server.Enabled = chkServer.Checked; MarkDirty(); } };
            gv.Controls.Add(chkServer);
            txtUrl = AddField(gv, Strings.Get("settings.serverUrl"), 54, 420, 10);
            txtKey = AddField(gv, Strings.Get("settings.serverKey"), 86, 420, 10);
            txtGroup = AddField(gv, Strings.Get("settings.serverGroup"), 118, 420, 10);
            Label li = new Label(); li.Text = Strings.Get("settings.serverInterval"); li.SetBounds(600, 58, 160, 24);
            numInterval = new NumericUpDown(); numInterval.Minimum = 30; numInterval.Maximum = 86400; numInterval.SetBounds(770, 54, 100, 26);
            numInterval.ValueChanged += delegate { if (!loading) { policy.Server.SyncIntervalSeconds = (int)numInterval.Value; MarkDirty(); } };
            Label ldev = new Label(); ldev.SetBounds(600, 90, 380, 44);
            ldev.Text = Strings.Get("settings.deviceId") + "\r\n" + ReadDeviceId();
            gv.Controls.Add(li); gv.Controls.Add(numInterval); gv.Controls.Add(ldev);

            Button pw = new Button(); pw.Text = Strings.Get("settings.changePw"); pw.SetBounds(14, 542, 220, 30);
            pw.Click += delegate
            {
                string np = InputDialog.AskNewPassword(this);
                if (np != null) { policy.AdminPasswordHash = Password.Hash(np); MarkDirty(); }
            };

            p.Controls.AddRange(new Control[] { ll, cmbLang, gm, gs, gv, pw });
            return p;
        }

        private TextBox AddField(Control parent, string label, int y, int width, int x)
        {
            Label l = new Label(); l.Text = label; l.SetBounds(x + 4, y + 4, 136, 22);
            TextBox t = new TextBox(); t.SetBounds(x + 140, y, width, 26);
            t.TextChanged += delegate { if (!loading) { ReadSettingsFields(); MarkDirty(); } };
            parent.Controls.Add(l); parent.Controls.Add(t);
            return t;
        }

        private static string ReadDeviceId()
        {
            try
            {
                if (File.Exists(Paths.DeviceFile)) return Json.Deserialize<DeviceInfo>(File.ReadAllText(Paths.DeviceFile)).DeviceId;
            }
            catch { }
            return "—";
        }

        private void LoadSettings()
        {
            loading = true;
            cmbLang.SelectedIndex = policy.Language == "en" ? 1 : 0;
            rbEnforce.Checked = policy.Enforce;
            rbAudit.Checked = !policy.Enforce;
            SupportInfo s = policy.Support;
            txtCompany.Text = s.Company; txtPhone.Text = s.Phone; txtEmail.Text = s.Email; txtWeb.Text = s.Website;
            txtMsgBg.Text = s.MessageBg; txtMsgEn.Text = s.MessageEn;
            chkServer.Checked = policy.Server.Enabled;
            txtUrl.Text = policy.Server.Url; txtKey.Text = policy.Server.EnrollmentKey; txtGroup.Text = policy.Server.Group;
            numInterval.Value = Math.Max(30, Math.Min(86400, policy.Server.SyncIntervalSeconds));
            loading = false;
        }

        private void ReadSettingsFields()
        {
            SupportInfo s = policy.Support;
            s.Company = txtCompany.Text.Trim(); s.Phone = txtPhone.Text.Trim(); s.Email = txtEmail.Text.Trim(); s.Website = txtWeb.Text.Trim();
            s.MessageBg = txtMsgBg.Text.Trim(); s.MessageEn = txtMsgEn.Text.Trim();
            if (txtUrl != null)
            {
                policy.Server.Url = txtUrl.Text.Trim();
                policy.Server.EnrollmentKey = txtKey.Text.Trim();
                policy.Server.Group = txtGroup.Text.Trim();
            }
        }

        // ---------------------------------------------------------------- Събития
        // ---------------------------------------------------------------- Лиценз
        private Label lblLicense;
        private TextBox txtLicense;

        private TabPage BuildLicenseTab()
        {
            TabPage p = new TabPage(Strings.Get("tab.license"));
            p.Size = new Size(1016, 600);
            lblLicense = new Label();
            lblLicense.SetBounds(16, 16, 960, 70);
            lblLicense.Font = new Font("Segoe UI Semibold", 11f);
            Label info = new Label();
            info.Text = Strings.Get("lic.info");
            info.SetBounds(16, 90, 960, 40);
            info.ForeColor = Color.DimGray;
            Button load = new Button();
            load.Text = Strings.Get("lic.load");
            load.SetBounds(16, 136, 260, 32);
            load.Click += delegate
            {
                using (OpenFileDialog d = new OpenFileDialog())
                {
                    d.Filter = "AppGuard (*.lic)|*.lic|*.*|*.*";
                    if (d.ShowDialog(this) == DialogResult.OK) ApplyLicense(File.ReadAllText(d.FileName));
                }
            };
            Label pasteLbl = new Label();
            pasteLbl.Text = Strings.Get("lic.paste");
            pasteLbl.SetBounds(16, 182, 600, 22);
            txtLicense = new TextBox();
            txtLicense.Multiline = true; txtLicense.ScrollBars = ScrollBars.Vertical;
            txtLicense.SetBounds(16, 206, 980, 140);
            txtLicense.Font = new Font("Consolas", 9f);
            Button apply = new Button();
            apply.Text = Strings.Get("lic.apply");
            apply.SetBounds(16, 354, 160, 32);
            apply.Click += delegate { ApplyLicense(txtLicense.Text); };
            p.Controls.AddRange(new Control[] { lblLicense, info, load, pasteLbl, txtLicense, apply });
            ShowLicense();
            return p;
        }

        private void ShowLicense()
        {
            LicenseState st = LicenseManager.Current();
            lblLicense.Text = st.Describe(Strings.Lang);
            lblLicense.ForeColor = st.Status == LicenseStatus.Licensed ? Color.FromArgb(20, 120, 50)
                                 : st.Allowed ? Color.FromArgb(170, 110, 0) : Color.FromArgb(170, 30, 20);
        }

        private void ApplyLicense(string text)
        {
            string err;
            LicenseInfo info = LicenseManager.Install(text, out err);
            if (info == null)
            {
                MessageBox.Show(this, Strings.Get("lic.bad") + " (" + err + ")", Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            txtLicense.Text = "";
            ShowLicense();
            MessageBox.Show(this, Strings.Get("lic.ok") + "\r\n\r\n" + lblLicense.Text, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private TabPage BuildEventsTab()
        {
            TabPage p = new TabPage(Strings.Get("tab.events"));
            p.Size = new Size(1016, 600); // размерът трябва да е зададен преди котвите (Anchor)
            lvEvents = new ListView(); lvEvents.View = View.Details; lvEvents.FullRowSelect = true; lvEvents.HideSelection = false;
            lvEvents.SetBounds(10, 10, 995, 520);
            lvEvents.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            lvEvents.Columns.Add(Strings.Get("events.time"), 140);
            lvEvents.Columns.Add(Strings.Get("events.action"), 100);
            lvEvents.Columns.Add(Strings.Get("events.user"), 170);
            lvEvents.Columns.Add(Strings.Get("events.profile"), 150);
            lvEvents.Columns.Add(Strings.Get("events.app"), 140);
            lvEvents.Columns.Add(Strings.Get("events.path"), 400);

            Button refresh = new Button(); refresh.Text = Strings.Get("events.refresh"); refresh.SetBounds(10, 540, 120, 30);
            Button allow = new Button(); allow.Text = Strings.Get("events.allow"); allow.SetBounds(136, 540, 320, 30);
            refresh.Anchor = allow.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;
            refresh.Click += delegate { LoadEvents(); };
            allow.Click += delegate { AllowSelectedEvents(); };
            p.Controls.AddRange(new Control[] { lvEvents, refresh, allow });
            return p;
        }

        private void LoadEvents()
        {
            lvEvents.BeginUpdate();
            lvEvents.Items.Clear();
            foreach (GuardEvent e in Log.ReadRecentEvents(1000))
            {
                DateTime t;
                string time = DateTime.TryParse(e.Time, out t) ? t.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss") : e.Time;
                ListViewItem it = new ListViewItem(new string[] { time, Strings.Get("action." + e.Action), e.User, e.ProfileName, e.ProcessName, e.Path });
                it.Tag = e;
                if (e.Action == "Blocked") it.ForeColor = Color.FromArgb(170, 30, 20);
                lvEvents.Items.Add(it);
            }
            lvEvents.EndUpdate();
        }

        private void AllowSelectedEvents()
        {
            int added = 0;
            foreach (ListViewItem it in lvEvents.SelectedItems)
            {
                GuardEvent e = (GuardEvent)it.Tag;
                Profile p = policy.FindProfile(e.ProfileId);
                if (p == null || string.IsNullOrEmpty(e.Path) || !File.Exists(e.Path)) continue;
                AppRule r = PathHelper.SuggestRule(Path.GetFileNameWithoutExtension(e.Path), e.Path, false);
                if (string.IsNullOrEmpty(r.Value)) continue;
                bool dup = false;
                foreach (AppRule x in p.Rules) if (x.Type == r.Type && string.Equals(x.Value, r.Value, StringComparison.OrdinalIgnoreCase)) { dup = true; break; }
                if (dup) continue;
                p.Rules.Add(r);
                added++;
            }
            if (added > 0) { MarkDirty(); ShowProfile(); }
            MessageBox.Show(this, string.Format(Strings.Get("events.allowed"), added), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        // ---------------------------------------------------------------- Запис / състояние
        private void UpdateServiceStatus()
        {
            try
            {
                using (ServiceController sc = new ServiceController(Paths.ServiceName))
                {
                    bool running = sc.Status == ServiceControllerStatus.Running;
                    lblService.Text = "● " + Strings.Get(running ? "svc.running" : "svc.stopped") + "   |   rev. " + policy.Revision;
                    lblService.ForeColor = running ? Color.FromArgb(0, 130, 60) : Color.FromArgb(190, 30, 20);
                }
            }
            catch
            {
                lblService.Text = "● " + Strings.Get("svc.missing");
                lblService.ForeColor = Color.FromArgb(190, 30, 20);
            }
        }

        private bool Save()
        {
            try
            {
                ReadSettingsFields();
                string oldLang = Strings.Lang;
                PolicyStore.Save(policy, "local");
                dirty = false;
                UpdateServiceStatus();
                string msg = Strings.Get("saved");
                if (policy.Language != oldLang) msg += "\r\n" + Strings.Get("settings.langRestart", policy.Language);
                MessageBox.Show(this, msg, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, Strings.Get("error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private void OnClosing(object sender, FormClosingEventArgs e)
        {
            if (!dirty) return;
            DialogResult r = MessageBox.Show(this, Strings.Get("unsaved"), Text, MessageBoxButtons.YesNoCancel, MessageBoxIcon.Question);
            if (r == DialogResult.Cancel) e.Cancel = true;
            else if (r == DialogResult.Yes && !Save()) e.Cancel = true;
        }
    }
}
