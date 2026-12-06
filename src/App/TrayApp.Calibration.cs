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
        // ---------------- Calibration ----------------
        // Keys 1..18 are G1..G18, keys 19..21 are M1..M3, key 22 is MR.
        // One physical press produces several reports and sometimes extra "noise" bits.
        // For each key we collect every bit seen during ~0.5 s, and afterwards remove bits that
        // show up for more than one key (those are noise). The lowest remaining bit is the key.
        static string KeyName(int n) { return n <= 18 ? "G" + n : (n <= 21 ? "M" + (n - 18) : "MR"); }

        void StartCalibration(int first, int last)
        {
            if (devListener != null) return;
            int total = last - first + 1;
            Form form = new Form();
            form.Text = Loc.T("cal.title");
            form.Icon = AppIcon.Get();
            form.FormBorderStyle = FormBorderStyle.FixedDialog;
            form.StartPosition = FormStartPosition.CenterScreen;
            form.MaximizeBox = false;
            form.MinimizeBox = false;
            form.TopMost = true;
            form.ClientSize = new Size(420, 130);

            Label label = new Label();
            label.AutoSize = false;
            label.Location = new Point(15, 15);
            label.Size = new Size(390, 50);
            label.Font = new Font("Segoe UI", 11);
            form.Controls.Add(label);

            Button skip = new Button();
            skip.Text = Loc.T("cal.skip");
            skip.Location = new Point(15, 85);
            skip.Size = new Size(140, 28);
            form.Controls.Add(skip);

            Button cancel = new Button();
            cancel.Text = Loc.T("cal.cancel");
            cancel.Location = new Point(265, 85);
            cancel.Size = new Size(140, 28);
            form.Controls.Add(cancel);

            Dictionary<int, List<string>> captured = new Dictionary<int, List<string>>(); // key number -> bits seen
            int[] idx = new int[] { first - 1 };
            List<string>[] cur = new List<string>[] { null };
            DateTime[] lastAccept = new DateTime[] { DateTime.MinValue };
            string[] calDevice = new string[] { null };
            System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
            timer.Interval = 500;

            Action refresh = delegate
            {
                label.Text = string.Format(Loc.T("cal.prompt"), KeyName(idx[0] + 1), idx[0] - first + 2, total);
            };
            Action next = delegate
            {
                idx[0]++;
                lastAccept[0] = DateTime.UtcNow;
                if (idx[0] >= last) form.Close();
                else refresh();
            };

            devListener = delegate(List<string> bits)
            {
                // only the G-key interface may be calibrated (not the mouse receiver or the normal keyboard)
                if (gKeyDevices.Count > 0 && (lastEventDevice == null || !gKeyDevices.Contains(lastEventDevice))) return;
                // ignore the tail of the previous press
                if (cur[0] == null && (DateTime.UtcNow - lastAccept[0]).TotalMilliseconds < 700) return;
                if (cur[0] == null)
                {
                    cur[0] = new List<string>();
                    if (calDevice[0] == null) calDevice[0] = lastEventDevice;
                    timer.Start();
                }
                foreach (string b in bits) if (!cur[0].Contains(b)) cur[0].Add(b);
            };
            timer.Tick += delegate
            {
                timer.Stop();
                if (cur[0] != null) captured[idx[0] + 1] = cur[0];
                cur[0] = null;
                next();
            };
            skip.Click += delegate { timer.Stop(); cur[0] = null; next(); };
            cancel.Click += delegate { form.Close(); };
            form.FormClosed += delegate
            {
                timer.Stop();
                devListener = null;
                if (captured.Count == 0) return;

                // bits already known as noise are dropped first
                foreach (List<string> bits in captured.Values) bits.RemoveAll(delegate(string x) { return gNoise.Contains(x); });

                // bits that appear for 2+ different keys in this run are noise too
                if (captured.Count >= 2)
                {
                    Dictionary<string, int> freq = new Dictionary<string, int>();
                    foreach (List<string> bits in captured.Values)
                        foreach (string b in bits)
                        {
                            int c;
                            freq.TryGetValue(b, out c);
                            freq[b] = c + 1;
                        }
                    foreach (KeyValuePair<string, int> f in freq) if (f.Value >= 2) gNoise.Add(f.Key);
                    foreach (List<string> bits in captured.Values) bits.RemoveAll(delegate(string x) { return gNoise.Contains(x); });
                }

                // forget old assignments that turned out to be noise
                List<string> stale = new List<string>();
                foreach (KeyValuePair<string, string> kv in gMap) if (gNoise.Contains(kv.Value)) stale.Add(kv.Key);
                foreach (string k in stale) gMap.Remove(k);

                int saved = 0;
                List<string> failed = new List<string>();
                foreach (KeyValuePair<int, List<string>> kv in captured)
                {
                    string name = KeyName(kv.Key);
                    if (kv.Value.Count == 0) { gMap.Remove(name); failed.Add(name); continue; }
                    string best = kv.Value[0];
                    foreach (string b in kv.Value) if (BitOrder(b) < BitOrder(best)) best = b;
                    gMap[name] = best;
                    saved++;
                }
                if (calDevice[0] != null) gDevice = calDevice[0];
                SaveGKeys();
                LoadConfig(false);
                SetModeLed(mode);
                DisableFKeyEmulation("after calibration", false);
                if (failed.Count > 0) Tip(string.Format(Loc.T("tip.calfail"), string.Join(", ", failed.ToArray())));
                else Tip(string.Format(Loc.T("tip.calsaved"), saved));
            };

            refresh();
            form.Show();
        }

        void SaveGKeys()
        {
            List<string> lines = new List<string>();
            if (!string.IsNullOrEmpty(gDevice)) lines.Add("device=" + gDevice);
            if (gNoise.Count > 0) lines.Add("noise=" + string.Join(",", new List<string>(gNoise).ToArray()));
            for (int n = 1; n <= 99; n++)
            {
                string id;
                if (gMap.TryGetValue("G" + n, out id)) lines.Add("G" + n + "=" + id);
            }
            for (int m = 1; m <= 3; m++)
            {
                string id;
                if (gMap.TryGetValue("M" + m, out id)) lines.Add("M" + m + "=" + id);
            }
            string mrBit;
            if (gMap.TryGetValue("MR", out mrBit)) lines.Add("MR=" + mrBit);
            try { File.WriteAllLines(gkeysPath, lines.ToArray(), Encoding.UTF8); }
            catch (Exception ex) { Tip(ex.Message); }
        }
    }
}
