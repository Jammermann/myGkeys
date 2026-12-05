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
    // ------------------------------------------------------------------
    // Editor window: one table per mode (M1, M2, M3, All modes) + an "Advanced" text tab
    // ------------------------------------------------------------------
    class EditorForm : Form
    {
        const int KEYS = 18;
        readonly string path;
        readonly Action onSaved;
        DataGridView[] grids = new DataGridView[4];   // index = mode (0 = all modes)
        TextBox advanced;
        TabControl tabs;
        Label status;

        static readonly string[] Types = new string[] { "(none)", "text", "run", "shortcut", "mode", "macro" };

        public EditorForm(string path, int currentMode, Action onSaved)
        {
            this.path = path;
            this.onSaved = onSaved;

            Text = Loc.T("ed.title");
            Icon = AppIcon.Get();
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(760, 600);
            MinimumSize = new Size(560, 400);

            tabs = new TabControl();
            tabs.Dock = DockStyle.Fill;
            for (int mode = 1; mode <= 3; mode++) tabs.TabPages.Add(MakeGridTab("M" + mode, mode, string.Format(Loc.T("ed.helpMode"), mode)));
            tabs.TabPages.Add(MakeGridTab(Loc.T("ed.tabAll"), 0, Loc.T("ed.helpAll")));

            TabPage advPage = new TabPage(Loc.T("ed.tabAdv"));
            advanced = new TextBox();
            advanced.Multiline = true;
            advanced.AcceptsReturn = true;
            advanced.ScrollBars = ScrollBars.Both;
            advanced.WordWrap = false;
            advanced.Font = new Font("Consolas", 9.5f);
            advanced.Dock = DockStyle.Fill;
            Label advHelp = new Label();
            advHelp.Text = Loc.T("ed.helpAdv");
            advHelp.Dock = DockStyle.Top;
            advHelp.Height = 40;
            advHelp.Padding = new Padding(4);
            advPage.Controls.Add(advanced);
            advPage.Controls.Add(advHelp);
            tabs.TabPages.Add(advPage);

            Panel bottom = new Panel();
            bottom.Dock = DockStyle.Bottom;
            bottom.Height = 44;
            Button save = new Button();
            save.Text = Loc.T("ed.save");
            save.Location = new Point(8, 8);
            save.Size = new Size(110, 28);
            save.Click += delegate { Save(); };
            Button close = new Button();
            close.Text = Loc.T("ed.close");
            close.Location = new Point(126, 8);
            close.Size = new Size(110, 28);
            close.Click += delegate { Close(); };
            status = new Label();
            status.Location = new Point(250, 13);
            status.AutoSize = true;
            bottom.Controls.Add(save);
            bottom.Controls.Add(close);
            bottom.Controls.Add(status);

            Controls.Add(tabs);
            Controls.Add(bottom);

            LoadFile();
            if (currentMode >= 1 && currentMode <= 3) tabs.SelectedIndex = currentMode - 1;
        }

        TabPage MakeGridTab(string title, int mode, string help)
        {
            TabPage page = new TabPage(title);
            DataGridView g = new DataGridView();
            g.Dock = DockStyle.Fill;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            g.RowHeadersVisible = false;
            g.BackgroundColor = SystemColors.Window;

            DataGridViewTextBoxColumn cKey = new DataGridViewTextBoxColumn();
            cKey.HeaderText = Loc.T("ed.key");
            cKey.ReadOnly = true;
            cKey.Width = 60;
            cKey.SortMode = DataGridViewColumnSortMode.NotSortable;

            DataGridViewComboBoxColumn cType = new DataGridViewComboBoxColumn();
            cType.HeaderText = Loc.T("ed.action");
            cType.Width = 110;
            cType.FlatStyle = FlatStyle.Flat;
            cType.SortMode = DataGridViewColumnSortMode.NotSortable;
            foreach (string t in Types) cType.Items.Add(t);

            DataGridViewTextBoxColumn cValue = new DataGridViewTextBoxColumn();
            cValue.HeaderText = Loc.T("ed.value");
            cValue.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
            cValue.SortMode = DataGridViewColumnSortMode.NotSortable;

            g.Columns.Add(cKey);
            g.Columns.Add(cType);
            g.Columns.Add(cValue);
            for (int n = 1; n <= KEYS; n++) g.Rows.Add("G" + n, Types[0], "");

            g.CurrentCellDirtyStateChanged += delegate
            {
                if (g.IsCurrentCellDirty) g.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };
            g.DataError += delegate(object s, DataGridViewDataErrorEventArgs e) { e.ThrowException = false; };

            Label l = new Label();
            l.Text = help;
            l.Dock = DockStyle.Top;
            l.Height = 44;
            l.Padding = new Padding(4);

            page.Controls.Add(g);
            page.Controls.Add(l);
            grids[mode] = g;
            return page;
        }

        public void Reload()
        {
            foreach (DataGridView g in grids)
            {
                if (g == null) continue;
                foreach (DataGridViewRow r in g.Rows)
                {
                    r.Cells[1].Value = Types[0];
                    r.Cells[2].Value = "";
                }
            }
            LoadFile();
            status.Text = "";
        }

        void LoadFile()
        {
            List<string> extra = new List<string>();
            string[] lines = new string[0];
            try { lines = File.ReadAllLines(path, Encoding.UTF8); } catch { }

            foreach (string raw in lines)
            {
                string line = raw.Trim();
                if (line.Length == 0 || line[0] == '#' || line[0] == ';') continue; // comments are not kept

                string left, kind, arg;
                int mods, mode;
                string keyToken;
                bool placed = false;
                if (Cfg.SplitLine(line, out left, out kind, out arg) && Cfg.ParseTrigger(left, out mods, out mode, out keyToken))
                {
                    string nk = Cfg.NormKind(kind);
                    int n = Cfg.GNumber(keyToken);
                    if (nk != null && mods == 0 && n >= 1 && n <= KEYS)
                    {
                        DataGridViewRow row = grids[mode].Rows[n - 1];
                        row.Cells[1].Value = nk;
                        row.Cells[2].Value = arg;
                        placed = true;
                    }
                }
                if (!placed) extra.Add(line);
            }
            advanced.Text = string.Join("\r\n", extra.ToArray());
        }

        void Save()
        {
            foreach (DataGridView g in grids) if (g != null) g.EndEdit();

            List<string> lines = new List<string>();
            lines.Add("# myGkeys configuration (written by the editor; comments are not kept).");
            lines.Add("# Format: [modifier+][mode+]KEY = type: value");
            lines.Add("");
            int[] order = new int[] { 1, 2, 3, 0 };
            foreach (int mode in order)
            {
                DataGridView g = grids[mode];
                for (int n = 1; n <= KEYS; n++)
                {
                    DataGridViewRow row = g.Rows[n - 1];
                    string type = Convert.ToString(row.Cells[1].Value);
                    string value = Convert.ToString(row.Cells[2].Value);
                    if (string.IsNullOrEmpty(type) || type == Types[0]) continue;
                    if (string.IsNullOrEmpty(value)) continue;
                    value = value.Replace("\r\n", "\\n").Replace("\n", "\\n").Trim();
                    lines.Add((mode > 0 ? "M" + mode + "+" : "") + "G" + n + " = " + type + ": " + value);
                }
            }
            lines.Add("");
            foreach (string l in advanced.Lines)
            {
                string t = l.Trim();
                if (t.Length > 0) lines.Add(t);
            }

            try
            {
                File.WriteAllLines(path, lines.ToArray(), new UTF8Encoding(true));
                status.Text = Loc.T("ed.saved");
                if (onSaved != null) onSaved();
            }
            catch (Exception ex) { status.Text = ex.Message; }
        }
    }
}
