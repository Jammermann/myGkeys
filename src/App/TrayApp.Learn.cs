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
    partial class TrayApp
    {
        // ---------------- Learn window ----------------
        void SetLearn(bool on)
        {
            learn = on;
            if (on)
            {
                if (learnForm != null) return;
                learnForm = new Form();
                learnForm.Text = Loc.T("learn.title");
                learnForm.Icon = AppIcon.Get();
                learnForm.StartPosition = FormStartPosition.CenterScreen;
                learnForm.ClientSize = new Size(820, 440);
                learnForm.TopMost = true;

                Label hint = new Label();
                hint.Text = Loc.T("learn.hint");
                hint.Dock = DockStyle.Top;
                hint.Height = 26;
                hint.Padding = new Padding(6, 6, 0, 0);

                learnBox = new TextBox();
                learnBox.Multiline = true;
                learnBox.ReadOnly = true;
                learnBox.ScrollBars = ScrollBars.Both;
                learnBox.WordWrap = false;
                learnBox.Font = new Font("Consolas", 9.5f);
                learnBox.Dock = DockStyle.Fill;

                Panel bottom = new Panel();
                bottom.Dock = DockStyle.Bottom;
                bottom.Height = 40;
                Button copy = new Button();
                copy.Text = Loc.T("learn.copy");
                copy.Location = new Point(8, 6);
                copy.Size = new Size(110, 28);
                copy.Click += delegate { if (learnBox.TextLength > 0) Clipboard.SetText(learnBox.Text); };
                Button clear = new Button();
                clear.Text = Loc.T("learn.clear");
                clear.Location = new Point(126, 6);
                clear.Size = new Size(110, 28);
                clear.Click += delegate { learnBox.Clear(); };
                bottom.Controls.Add(copy);
                bottom.Controls.Add(clear);

                learnForm.Controls.Add(learnBox);
                learnForm.Controls.Add(bottom);
                learnForm.Controls.Add(hint);
                learnForm.FormClosed += delegate
                {
                    learnForm = null;
                    learnBox = null;
                    learn = false;
                    learnItem.Checked = false;
                };
                learnForm.Show();

                Log(Loc.T("learn.devs"));
                List<DevInfo> devs = LogitechDevices();
                if (devs.Count == 0) Log("  " + Loc.T("learn.nodev"));
                foreach (DevInfo d in devs) Log("  " + d.Describe());
                foreach (string r in regLog) Log(r);
                Log("Mode: M" + mode + "   M-key LED: " + ledStatus);
                Log("G-key F1-F12 emulation switch-off: " + fkeyStatus);
                Log("G-key interfaces found: " + (gKeyDevices.Count == 0 ? "(none)" : string.Join(", ", new List<string>(gKeyDevices).ToArray())));
                Log("Calibrated device: " + (gDevice ?? "(none)") + "   noise bits: " + (gNoise.Count == 0 ? "(none)" : string.Join(",", new List<string>(gNoise).ToArray())));
                List<string> cal = new List<string>();
                for (int n = 1; n <= 22; n++)
                {
                    string cid;
                    string nm = KeyName(n);
                    if (gMap.TryGetValue(nm, out cid)) cal.Add(nm + "=" + cid);
                    else cal.Add(nm + "=?");
                }
                Log("Calibration: " + string.Join("  ", cal.ToArray()));
                Log("-----");
            }
            else if (learnForm != null)
            {
                Form f = learnForm;
                f.Close();
            }
        }

        void Log(string s)
        {
            TextBox box = learnBox;
            if (box == null || box.IsDisposed) return;
            if (box.InvokeRequired)
            {
                try { box.BeginInvoke(new Action<string>(Log), s); } catch { }
                return;
            }
            if (box.TextLength > 300000) box.Clear();
            box.AppendText(DateTime.Now.ToString("HH:mm:ss.fff", CultureInfo.InvariantCulture) + "  " + s + "\r\n");
        }
    }
}
