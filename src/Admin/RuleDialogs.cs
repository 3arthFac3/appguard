using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using AppGuard.Core;

namespace AppGuard.Admin
{
    // Избор от инсталираните програми (от менюто "Старт").
    internal class InstalledForm : Form
    {
        private readonly ListView list;
        private readonly CheckBox chkFolder;
        private readonly Label status;
        public readonly List<AppRule> Result = new List<AppRule>();

        public InstalledForm()
        {
            Text = Strings.Get("installed.title");
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9.5f);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(820, 560);
            MinimizeBox = false;

            list = new ListView();
            list.View = View.Details; list.CheckBoxes = true; list.FullRowSelect = true;
            list.SetBounds(12, 12, 796, 448);
            list.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            list.Columns.Add(Strings.Get("rules.name"), 260);
            list.Columns.Add(Strings.Get("path"), 510);

            chkFolder = new CheckBox();
            chkFolder.Text = Strings.Get("installed.folder");
            chkFolder.Checked = true;
            chkFolder.SetBounds(12, 470, 600, 24);
            chkFolder.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;

            status = new Label();
            status.Text = Strings.Get("installed.scanning");
            status.SetBounds(12, 506, 500, 24);
            status.Anchor = AnchorStyles.Bottom | AnchorStyles.Left;

            Button add = new Button(); add.Text = Strings.Get("installed.add"); add.SetBounds(560, 516, 150, 32);
            add.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            Button cancel = new Button(); cancel.Text = Strings.Get("cancel"); cancel.DialogResult = DialogResult.Cancel; cancel.SetBounds(716, 516, 92, 32);
            cancel.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            add.Click += delegate
            {
                foreach (ListViewItem it in list.CheckedItems)
                {
                    InstalledApp a = (InstalledApp)it.Tag;
                    Result.Add(PathHelper.SuggestRule(a.Name, a.Target, chkFolder.Checked));
                }
                DialogResult = DialogResult.OK;
            };
            Controls.Add(list); Controls.Add(chkFolder); Controls.Add(status); Controls.Add(add); Controls.Add(cancel);
            CancelButton = cancel;

            Shown += delegate
            {
                Thread t = new Thread(delegate()
                {
                    List<InstalledApp> apps = InstalledScanner.Scan();
                    BeginInvoke((MethodInvoker)delegate
                    {
                        list.BeginUpdate();
                        foreach (InstalledApp a in apps)
                        {
                            ListViewItem it = new ListViewItem(new string[] { a.Name, a.Target });
                            it.Tag = a;
                            list.Items.Add(it);
                        }
                        list.EndUpdate();
                        status.Text = apps.Count.ToString();
                    });
                });
                t.SetApartmentState(ApartmentState.STA); // WScript.Shell
                t.IsBackground = true;
                t.Start();
            };
        }
    }

    // Правило за конкретен .exe файл: път, отпечатък, издател или папка.
    internal class FileRuleDialog : Form
    {
        private readonly RadioButton rPath, rHash, rPub, rFolder;
        private readonly TextBox name;
        private readonly string exe, publisher;
        public AppRule Result;

        public FileRuleDialog(string exe)
        {
            this.exe = exe;
            Text = Path.GetFileName(exe);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9.5f);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(560, 330);

            string desc = Path.GetFileNameWithoutExtension(exe);
            try
            {
                System.Diagnostics.FileVersionInfo vi = System.Diagnostics.FileVersionInfo.GetVersionInfo(exe);
                if (!string.IsNullOrEmpty(vi.FileDescription)) desc = vi.FileDescription;
            }
            catch { }
            publisher = FileIdentity.OrganizationPart(FileIdentity.VerifiedPublisher(exe));
            bool prot = PathHelper.IsProtectedLocation(exe);

            Label ln = new Label(); ln.Text = Strings.Get("rules.name") + ":"; ln.SetBounds(14, 14, 530, 20);
            name = new TextBox(); name.Text = desc; name.SetBounds(14, 36, 530, 26);
            Label lq = new Label(); lq.Text = Strings.Get("file.ruleType"); lq.SetBounds(14, 74, 530, 20);

            rPath = new RadioButton(); rPath.Text = Strings.Get("type.Path") + ": " + exe; rPath.SetBounds(24, 98, 520, 24);
            rFolder = new RadioButton(); rFolder.Text = Strings.Get("type.Folder") + ": " + Path.GetDirectoryName(exe); rFolder.SetBounds(24, 126, 520, 24);
            rHash = new RadioButton(); rHash.Text = Strings.Get("type.Hash"); rHash.SetBounds(24, 154, 520, 24);
            rPub = new RadioButton(); rPub.SetBounds(24, 182, 520, 24);
            if (publisher != null) rPub.Text = Strings.Get("type.Publisher") + ": " + publisher;
            else { rPub.Text = Strings.Get("file.publisherNone"); rPub.Enabled = false; }

            Label warn = new Label(); warn.ForeColor = Color.FromArgb(160, 60, 0); warn.SetBounds(14, 214, 530, 44);
            if (!prot) { warn.Text = Strings.Get("file.userWritable"); rHash.Checked = true; rFolder.Enabled = false; }
            else rPath.Checked = true;

            Button ok = new Button(); ok.Text = "OK"; ok.SetBounds(358, 282, 90, 32);
            Button cancel = new Button(); cancel.Text = Strings.Get("cancel"); cancel.DialogResult = DialogResult.Cancel; cancel.SetBounds(454, 282, 90, 32);
            ok.Click += delegate { Build(); };
            Controls.AddRange(new Control[] { ln, name, lq, rPath, rFolder, rHash, rPub, warn, ok, cancel });
            AcceptButton = ok; CancelButton = cancel;
        }

        private void Build()
        {
            string n = name.Text.Trim();
            if (n.Length == 0) n = Path.GetFileName(exe);
            if (rPath.Checked) Result = AppRule.Create(n, RuleType.Path, PathHelper.Contract(exe));
            else if (rFolder.Checked) Result = AppRule.Create(n, RuleType.Folder, PathHelper.Contract(PolicyEngine.EnsureSlash(Path.GetDirectoryName(exe))));
            else if (rHash.Checked) Result = AppRule.Create(n, RuleType.Hash, FileIdentity.Sha256(exe) ?? "");
            else if (rPub.Checked) Result = AppRule.Create(n, RuleType.Publisher, publisher);
            if (Result != null) DialogResult = DialogResult.OK;
        }
    }

    // Ръчно правило (напр. префикс за приложение от Microsoft Store).
    internal class ManualRuleDialog : Form
    {
        public AppRule Result;

        public ManualRuleDialog()
        {
            Text = Strings.Get("rules.addManual").TrimEnd('…');
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false; MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9.5f);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(560, 230);

            Label l1 = new Label(); l1.Text = Strings.Get("rules.name") + ":"; l1.SetBounds(14, 14, 530, 20);
            TextBox name = new TextBox(); name.SetBounds(14, 36, 530, 26);
            Label l2 = new Label(); l2.Text = Strings.Get("rules.type") + ":"; l2.SetBounds(14, 70, 530, 20);
            ComboBox type = new ComboBox(); type.DropDownStyle = ComboBoxStyle.DropDownList; type.SetBounds(14, 92, 260, 26);
            foreach (string t in new string[] { RuleType.Folder, RuleType.Path, RuleType.Hash, RuleType.Publisher })
                type.Items.Add(new ComboItem(t, Strings.Get("type." + t)));
            type.SelectedIndex = 0;
            Label l3 = new Label(); l3.Text = Strings.Get("rules.value") + ":"; l3.SetBounds(14, 126, 530, 20);
            TextBox value = new TextBox(); value.SetBounds(14, 148, 530, 26);
            Button ok = new Button(); ok.Text = "OK"; ok.SetBounds(358, 186, 90, 32);
            Button cancel = new Button(); cancel.Text = Strings.Get("cancel"); cancel.DialogResult = DialogResult.Cancel; cancel.SetBounds(454, 186, 90, 32);
            ok.Click += delegate
            {
                if (value.Text.Trim().Length == 0) return;
                string n = name.Text.Trim().Length > 0 ? name.Text.Trim() : value.Text.Trim();
                Result = AppRule.Create(n, ((ComboItem)type.SelectedItem).Id, value.Text.Trim());
                DialogResult = DialogResult.OK;
            };
            Controls.AddRange(new Control[] { l1, name, l2, type, l3, value, ok, cancel });
            AcceptButton = ok; CancelButton = cancel;
        }
    }
}
