// myGkeys - https://github.com/Jammermann/myGkeys - MIT License (see LICENSE)
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using Microsoft.Win32;

namespace myGkeys
{
    // "About" window: name, version, author, license, link, runtime information
    class AboutForm : Form
    {
        public const string RepoUrl = "https://github.com/Jammermann/myGkeys";

        // "1.1.0" (taken from the version stored in the exe file)
        public static string VersionText()
        {
            string v = null;
            try { v = FileVersionInfo.GetVersionInfo(Application.ExecutablePath).FileVersion; } catch { }
            Version ver;
            if (v != null && Version.TryParse(v, out ver)) return ver.Major + "." + ver.Minor + "." + (ver.Build < 0 ? 0 : ver.Build);
            return v ?? "?";
        }

        static void Open(string target)
        {
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(target);
                psi.UseShellExecute = true;
                Process.Start(psi);
            }
            catch { }
        }

        public AboutForm(string settingsDir)
        {
            Text = Loc.T("about.title");
            Icon = AppIcon.Get();
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterScreen;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            ClientSize = new Size(440, 300);

            Label name = new Label();
            name.Text = Loc.T("app.name");
            name.Font = new Font("Segoe UI", 18, FontStyle.Bold);
            name.AutoSize = true;
            name.Location = new Point(18, 12);

            Label version = new Label();
            version.Text = string.Format(Loc.T("about.version"), VersionText());
            version.Font = new Font("Segoe UI", 10);
            version.AutoSize = true;
            version.Location = new Point(21, 54);

            Label desc = new Label();
            desc.Text = Loc.T("about.desc");
            desc.AutoSize = false;
            desc.Size = new Size(400, 40);
            desc.Location = new Point(21, 84);

            Label copy = new Label();
            copy.Text = Loc.T("about.copyright") + "\r\n" + Loc.T("about.license");
            copy.AutoSize = false;
            copy.Size = new Size(400, 36);
            copy.Location = new Point(21, 130);

            LinkLabel link = new LinkLabel();
            link.Text = RepoUrl;
            link.AutoSize = true;
            link.Location = new Point(21, 174);
            link.LinkClicked += delegate { Open(RepoUrl); };

            Label runtime = new Label();
            runtime.Text = string.Format(Loc.T("about.runtime"), Environment.Version, Environment.OSVersion.Version);
            runtime.ForeColor = SystemColors.GrayText;
            runtime.AutoSize = false;
            runtime.Size = new Size(400, 36);
            runtime.Location = new Point(21, 204);

            Button folder = new Button();
            folder.Text = Loc.T("about.folder");
            folder.Location = new Point(21, 255);
            folder.Size = new Size(170, 28);
            folder.Click += delegate { Open(settingsDir); };

            Button ok = new Button();
            ok.Text = Loc.T("about.ok");
            ok.Location = new Point(329, 255);
            ok.Size = new Size(90, 28);
            ok.DialogResult = DialogResult.OK;
            AcceptButton = ok;

            Controls.Add(name);
            Controls.Add(version);
            Controls.Add(desc);
            Controls.Add(copy);
            Controls.Add(link);
            Controls.Add(runtime);
            Controls.Add(folder);
            Controls.Add(ok);
        }
    }
}
