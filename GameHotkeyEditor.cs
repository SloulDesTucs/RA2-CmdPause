using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

sealed class GameHotkeyEditor : UserControl
{
    sealed class Entry
    {
        public string Name;
        public int Value;
        public int Line;
        public string Label;
        public bool IsPause;
        public int PanIndex;
        public bool IsPan;
        public bool IsForceMove;
    }

    static readonly string[] BuiltInHotkeys = new string[]
    {
        "[Hotkey]",
        "CenterView=12",
        "Options=27",
        "CenterOnRadarEvent=86",
        "TeamSelect_10=48",
        "TeamSelect_1=49",
        "TeamSelect_2=50",
        "TeamSelect_3=51",
        "TeamSelect_4=52",
        "TeamSelect_5=53",
        "TeamSelect_6=54",
        "TeamSelect_7=55",
        "TeamSelect_8=56",
        "TeamSelect_9=57",
        "ToggleAlliance=65",
        "PlaceBeacon=66",
        "DeployObject=68",
        "InfantryTab=69",
        "ToggleRepair=70",
        "GuardObject=71",
        "CenterBase=72",
        "Follow=74",
        "AllToCheer=77",
        "NextObject=78",
        "CombatantSelect=80",
        "StructureTab=81",
        "UnitTab=82",
        "StopObject=83",
        "TypeSelect=84",
        "PageUser=85",
        "ToggleSell=0",
        "DefenseTab=87",
        "ScatterObject=88",
        "VeterancyNav=89",
        "PlanningMode=90",
        "SidebarDown=98",
        "SidebarUp=104",
        "Delete=110",
        "View1=112",
        "View2=113",
        "View3=114",
        "View4=115",
        "Taunt_1=116",
        "Taunt_2=117",
        "Taunt_3=118",
        "Taunt_4=119",
        "Taunt_5=120",
        "Taunt_6=121",
        "Taunt_7=122",
        "Taunt_8=123",
        "TeamAddSelect_10=304",
        "TeamAddSelect_1=305",
        "TeamAddSelect_2=306",
        "TeamAddSelect_3=307",
        "TeamAddSelect_4=308",
        "TeamAddSelect_5=309",
        "TeamAddSelect_6=310",
        "TeamAddSelect_7=311",
        "TeamAddSelect_8=312",
        "TeamAddSelect_9=313",
        "ScreenCapture=339",
        "TeamCreate_10=560",
        "TeamCreate_1=561",
        "TeamCreate_2=562",
        "TeamCreate_3=563",
        "TeamCreate_4=564",
        "TeamCreate_5=565",
        "TeamCreate_6=566",
        "TeamCreate_7=567",
        "TeamCreate_8=568",
        "TeamCreate_9=569",
        "SetView1=624",
        "SetView2=625",
        "SetView3=626",
        "SetView4=627",
        "TeamCenter_10=1072",
        "TeamCenter_1=1073",
        "TeamCenter_2=1074",
        "TeamCenter_3=1075",
        "TeamCenter_4=1076",
        "TeamCenter_5=1077",
        "TeamCenter_6=1078",
        "TeamCenter_7=1079",
        "TeamCenter_8=1080",
        "TeamCenter_9=1081",
    };

    readonly TextBox search = new TextBox();
    readonly ListView rows = new ListView();
    readonly Timer searchTimer = new Timer();
    readonly Font clearGlyphFont;
    readonly Font tacticalPauseFont;
    readonly Button save = new Button();
    readonly Button restore = new Button();
    readonly Button cancel = new Button();
    readonly Func<int> getPauseKey;
    readonly Func<int, bool> setPauseKey;
    readonly Action saveAndPlay;
    readonly Func<int, int> getPanKey;
    readonly Func<int, int, bool> setPanKey;
    readonly Func<int> getForceMoveKey;
    readonly Func<int, bool> setForceMoveKey;
    List<string> lines = new List<string>();
    List<Entry> entries = new List<Entry>();
    bool capturing;
    bool dirty;
    bool shortcutsDirty;
    Entry clickedEntry;
    string backupLoaded;
    string[] loadedLines;
    string gameFolder;
    bool yuriEdition;
    bool usingYuriFallback;

    public GameHotkeyEditor(string initialDirectory, bool yuri, Func<int> readPauseKey, Func<int, bool> writePauseKey, Func<int, int> readPanKey, Func<int, int, bool> writePanKey, Func<int> readForceMoveKey, Func<int, bool> writeForceMoveKey, Action playAction)
    {
        Dock = DockStyle.Fill;
        getPauseKey = readPauseKey;
        setPauseKey = writePauseKey;
        saveAndPlay = playAction;
        getPanKey = readPanKey;
        setPanKey = writePanKey;
        getForceMoveKey = readForceMoveKey;
        setForceMoveKey = writeForceMoveKey;
        gameFolder = initialDirectory ?? "";
        yuriEdition = yuri;
        Font = new Font("Segoe UI", 9.5f);
        BackColor = Color.FromArgb(35, 36, 40);
        ForeColor = Color.FromArgb(255, 224, 70);
        clearGlyphFont = new Font("Segoe UI", 15, FontStyle.Bold);
        tacticalPauseFont = new Font(Font, FontStyle.Bold);

        Controls.Add(new Label { Text = "Keybinds", Font = new Font(Font.FontFamily, Font.Size + 2, FontStyle.Bold), AutoSize = true, Location = new Point(8, 4), ForeColor = Color.Silver });
        search.SetBounds(8, 36, 700, 28);
        search.BackColor = Color.FromArgb(23, 24, 27);
        search.ForeColor = Color.White;
        searchTimer.Interval = 125;
        searchTimer.Tick += (s, e) => { searchTimer.Stop(); RefreshRows(); };
        search.TextChanged += (s, e) => { searchTimer.Stop(); searchTimer.Start(); };
        Controls.Add(search);

        rows.SetBounds(8, 72, 700, 382);
        rows.View = View.Details;
        rows.FullRowSelect = true;
        // Native ListView grid lines are repainted inconsistently on hover in
        // some Windows themes. Draw the separators ourselves with the cells.
        rows.GridLines = false;
        // ListView row height follows its small image list. Without this, Windows
        // compresses owner-drawn rows to the font's bare line height and clips
        // the raised key/clear button borders and glyphs.
        ImageList rowHeight = new ImageList();
        rowHeight.ImageSize = new Size(1, 28);
        rows.SmallImageList = rowHeight;
        rows.MultiSelect = false;
        rows.HideSelection = false;
        rows.HotTracking = false;
        rows.HoverSelection = false;
        rows.BackColor = Color.FromArgb(21, 22, 24);
        rows.ForeColor = Color.White;
        rows.Columns.Add("Action / game command", 360);
        rows.Columns.Add("Keybinds (click to edit)", 260);
        rows.Columns.Add("Clear", 70);
        rows.OwnerDraw = true;
        rows.DrawColumnHeader += (s, e) =>
        {
            using (SolidBrush brush = new SolidBrush(Color.FromArgb(30, 32, 36))) e.Graphics.FillRectangle(brush, e.Bounds);
            ControlPaint.DrawBorder(e.Graphics, e.Bounds, Color.FromArgb(125, 130, 138), ButtonBorderStyle.Outset);
            TextRenderer.DrawText(e.Graphics, e.Header.Text, rows.Font, Rectangle.Inflate(e.Bounds, -6, 0), Color.White, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        };
        rows.DrawSubItem += (s, e) =>
        {
            if (e.ColumnIndex == 0)
            {
                Entry rowEntry = e.Item.Tag as Entry;
                Color rowColor = e.Item.Selected ? Color.FromArgb(55, 64, 76) : rowEntry != null && rowEntry.IsPause ? Color.FromArgb(75, 52, 28) : Color.FromArgb(21, 22, 24);
                using (SolidBrush brush = new SolidBrush(rowColor)) e.Graphics.FillRectangle(brush, e.Bounds);
                TextRenderer.DrawText(e.Graphics, e.SubItem.Text, e.Item.Font, Rectangle.Inflate(e.Bounds, -5, 0), e.Item.ForeColor, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                using (Pen separator = new Pen(Color.FromArgb(78, 82, 88)))
                    e.Graphics.DrawLine(separator, e.Bounds.Left, e.Bounds.Bottom - 1, rows.Columns[0].Width + rows.Columns[1].Width + rows.Columns[2].Width, e.Bounds.Bottom - 1);
                return;
            }
            bool clearColumn = e.ColumnIndex == 2;
            Rectangle buttonBounds = Rectangle.Inflate(e.Bounds, -3, -3);
            bool clickFlash = !clearColumn && clickedEntry != null && e.Item.Tag == clickedEntry;
            Color fill = clickFlash ? Color.FromArgb(255, 205, 72) : e.Item.Selected ? Color.FromArgb(45, 62, 78) : clearColumn ? Color.FromArgb(50, 24, 24) : Color.FromArgb(32, 52, 62);
            using (SolidBrush brush = new SolidBrush(fill)) e.Graphics.FillRectangle(brush, buttonBounds);
            ControlPaint.DrawBorder(e.Graphics, buttonBounds, clickFlash ? Color.FromArgb(255, 245, 190) : Color.FromArgb(140, 150, 158), clickFlash ? ButtonBorderStyle.Inset : ButtonBorderStyle.Outset);
            string label = clearColumn ? "×" : e.SubItem.Text;
            Color ink = clearColumn ? Color.FromArgb(255, 55, 45) : clickFlash ? Color.FromArgb(24, 30, 35) : Color.White;
            Font cellFont = clearColumn ? clearGlyphFont : rows.Font;
            TextRenderer.DrawText(e.Graphics, label, cellFont, Rectangle.Inflate(e.Bounds, -4, 0), ink, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        };
        rows.SelectedIndexChanged += (s, e) => UpdateButtons();
        rows.MouseUp += (s, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            ListViewHitTestInfo hit = rows.HitTest(e.Location);
            if (hit.Item != null && hit.SubItem != null && hit.Item.SubItems.IndexOf(hit.SubItem) == 2)
            {
                Entry entry = hit.Item.Tag as Entry;
                if (entry != null) SetValue(entry, 0);
            }
        };
        Controls.Add(rows);
        rows.MouseDown += (s, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            ListViewHitTestInfo hit = rows.HitTest(e.Location);
            if (hit.Item == null || hit.SubItem == null || hit.Item.SubItems.IndexOf(hit.SubItem) != 1) return;
            clickedEntry = hit.Item.Tag as Entry;
            rows.Invalidate(hit.Item.Bounds);
        };

        cancel.Text = "Cancel";
        cancel.SetBounds(755, 36, 175, 36);
        StyleButton(cancel, false);
        cancel.Click += (s, e) => { if (ConfirmDiscard()) LoadKeyboardFile(); };
        Controls.Add(cancel);
        restore.Text = "Restore defaults";
        restore.SetBounds(755, 78, 175, 36);
        StyleButton(restore, false);
        restore.Click += (s, e) => RestoreDefaults();
        Controls.Add(restore);
        save.Text = "Save changes";
        save.SetBounds(755, 120, 175, 36);
        StyleButton(save, false);
        save.Click += (s, e) => SaveChanges();
        Controls.Add(save);

        Button launch = new Button { Text = "Save\n&\nPlay", UseMnemonic = false };
        launch.SetBounds(755, 308, 175, 142);
        StyleButton(launch, true);
        launch.Font = new Font("Segoe UI", 13, FontStyle.Bold);
        launch.Click += (s, e) => { if (saveAndPlay != null) saveAndPlay(); };
        Controls.Add(launch);
        rows.MouseClick += (s, e) =>
        {
            if (e.Button != MouseButtons.Left) return;
            ListViewHitTestInfo hit = rows.HitTest(e.Location);
            if (hit.Item == null || hit.SubItem == null) return;
            rows.Focus();
            if (hit.Item.SubItems.IndexOf(hit.SubItem) == 1)
            {
                hit.Item.Selected = true;
                StartCapture();
            }
        };
        LoadKeyboardFile();
    }

    string TargetPath
    {
        get { return Path.Combine(gameFolder.Trim(), yuriEdition ? "KeyboardMD.ini" : "Keyboard.ini"); }
    }

    public bool CurrentYuri { get { return yuriEdition; } }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            searchTimer.Dispose();
            clearGlyphFont.Dispose();
            tacticalPauseFont.Dispose();
        }
        base.Dispose(disposing);
    }

    public bool SetGameFolder(string path, bool yuri, Action beforeReload = null)
    {
        if (!ConfirmDiscard()) return false;
        if (beforeReload != null) beforeReload();
        gameFolder = path ?? "";
        yuriEdition = yuri;
        LoadKeyboardFile();
        return true;
    }

    void LoadKeyboardFile()
    {
        dirty = false;
        shortcutsDirty = false;
        backupLoaded = null;
        usingYuriFallback = false;
        string path = TargetPath;
        if (!File.Exists(path))
        {
            string sharedPath = Path.Combine(gameFolder.Trim(), "Keyboard.ini");
            if (yuriEdition && File.Exists(sharedPath))
            {
                try
                {
                    lines = File.ReadAllLines(sharedPath, Encoding.Default).ToList();
                    loadedLines = lines.ToArray();
                    ParseEntries(); AddPauseEntry(); RefreshRows(); UpdateButtons();
                    usingYuriFallback = true;
                    return;
                }
                catch (Exception)
                {
                }
            }
            LoadBuiltInHotkeys();
            return;
        }
        try
        {
            lines = File.ReadAllLines(path, Encoding.Default).ToList();
            loadedLines = lines.ToArray();
            ParseEntries();
            AddPauseEntry();
            RefreshRows();
            UpdateButtons();
        }
        catch (Exception)
        {
            LoadBuiltInHotkeys();
        }
    }

    void LoadBuiltInHotkeys()
    {
        lines = BuiltInHotkeys.ToList();
        loadedLines = lines.ToArray();
        ParseEntries();
        AddPauseEntry();
        RefreshRows();
        UpdateButtons();
    }

    bool ConfirmDiscard()
    {
        return !dirty || MessageBox.Show(this, "Discard unsaved hotkey changes?", "Unsaved changes", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    }

    void ParseEntries()
    {
        entries.Clear();
        bool inHotkeys = false;
        for (int i = 0; i < lines.Count; i++)
        {
            string trimmed = lines[i].Trim();
            if (trimmed.StartsWith("[")) { inHotkeys = string.Equals(trimmed, "[Hotkey]", StringComparison.OrdinalIgnoreCase); continue; }
            if (!inHotkeys || trimmed.Length == 0 || trimmed.StartsWith(";") || trimmed.StartsWith("#")) continue;
            int split = trimmed.IndexOf('=');
            if (split <= 0) continue;
            string name = trimmed.Substring(0, split).Trim();
            int value;
            if (!int.TryParse(trimmed.Substring(split + 1).Trim(), out value)) continue;
            if (name.Equals("CenterOnRadarEvent", StringComparison.OrdinalIgnoreCase) && value == 0) value = 86;
            entries.Add(new Entry { Name = name, Value = value, Line = i, Label = FriendlyName(name) });
        }
    }

    void AddPauseEntry()
    {
        Entry radar = entries.FirstOrDefault(x => x.Name.Equals("CenterOnRadarEvent", StringComparison.OrdinalIgnoreCase));
        Entry deploy = entries.FirstOrDefault(x => x.Name.Equals("DeployObject", StringComparison.OrdinalIgnoreCase));
        Entry typeSelect = entries.FirstOrDefault(x => x.Name.Equals("TypeSelect", StringComparison.OrdinalIgnoreCase));
        if (radar != null) { entries.Remove(radar); radar.Value = 86; } // V
        if (deploy != null) entries.Remove(deploy);
        if (typeSelect != null) entries.Remove(typeSelect);

        int position = 0;
        entries.Insert(position++, new Entry { Name = "CmdPause_TacticalPause", Value = getPauseKey == null ? 32 : getPauseKey(), Line = -1, Label = "Tactical Pause", IsPause = true });
        if (radar != null) entries.Insert(position++, radar);
        if (deploy != null) entries.Insert(position++, deploy);
        entries.Insert(position++, new Entry { Name = "CmdPause_ForceMove", Value = getForceMoveKey == null ? (int)Keys.Menu : getForceMoveKey(), Line = -1, Label = "Force Move", IsForceMove = true });
        if (typeSelect != null) entries.Insert(position++, typeSelect);
        string[] labels = new string[] { "Pan Up", "Pan Down", "Pan Left", "Pan Right" };
        for (int i = 0; i < labels.Length; i++)
            entries.Insert(position++, new Entry { Name = "CmdPause_" + labels[i].Replace(" ", ""), Value = getPanKey == null ? 0 : getPanKey(i), Line = -1, Label = labels[i], IsPan = true, PanIndex = i });
    }

    string FriendlyName(string name)
    {
        Match m = Regex.Match(name, "^(TeamSelect|TeamAddSelect|TeamCreate|TeamCenter)_(\\d+)$");
        if (m.Success)
        {
            string what = m.Groups[1].Value;
            string n = m.Groups[2].Value;
            if (what == "TeamSelect") return "Select team " + n;
            if (what == "TeamAddSelect") return "Add selected units to team " + n;
            if (what == "TeamCreate") return "Create team " + n;
            return "Center camera on team " + n;
        }
        if (name.Equals("TypeSelect", StringComparison.OrdinalIgnoreCase)) return "Select Matching Type";
        if (name.Equals("DeployObject", StringComparison.OrdinalIgnoreCase)) return "Deploy";
        m = Regex.Match(name, "^(View|SetView|Taunt)(\\d+)$");
        if (m.Success) return m.Groups[1].Value + " " + m.Groups[2].Value;
        string[] parts = Regex.Split(name, "(?<=[a-z])(?=[A-Z])|_");
        return string.Join(" ", parts.Where(x => x.Length > 0).Select(x => char.ToUpper(x[0]) + x.Substring(1)));
    }

    void RefreshRows()
    {
        rows.BeginUpdate();
        rows.Items.Clear();
        string query = search.Text.Trim();
        foreach (Entry entry in entries)
        {
            if (query.Length > 0 && entry.Label.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0 && entry.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0) continue;
            ListViewItem item = new ListViewItem(entry.Label);
            item.SubItems.Add(FormatKey(entry.Value));
            ListViewItem.ListViewSubItem clearCell = item.SubItems.Add("×");
            item.UseItemStyleForSubItems = false;
            clearCell.ForeColor = Color.FromArgb(230, 90, 72);
            if (entry.IsPause)
            {
                item.BackColor = Color.FromArgb(75, 52, 28);
                item.ForeColor = Color.FromArgb(255, 224, 70);
                item.Font = tacticalPauseFont;
            }
            item.Tag = entry;
            rows.Items.Add(item);
        }
        rows.EndUpdate();
        UpdateButtons();
    }

    string FormatKey(int value)
    {
        if (value == 0) return "Unassigned";
        Keys key = (Keys)(value & 0xff);
        int flags = value & 0xff00;
        List<string> names = new List<string>();
        if ((flags & 0x200) != 0) names.Add("Ctrl");
        if ((flags & 0x400) != 0) names.Add("Alt");
        if ((flags & 0x100) != 0) names.Add("Shift");
        names.Add(key == Keys.Menu ? "Alt" : key.ToString());
        return string.Join(" + ", names.ToArray());
    }

    bool SameShortcut(int a, int b)
    {
        return (a & 0x7ff) == (b & 0x7ff);
    }

    Entry SelectedEntry()
    {
        return rows.SelectedItems.Count == 0 ? null : rows.SelectedItems[0].Tag as Entry;
    }

    void UpdateButtons()
    {
        bool fileReady = (File.Exists(TargetPath) || (yuriEdition && File.Exists(Path.Combine(gameFolder.Trim(), "Keyboard.ini")))) && entries.Any(x => !x.IsPause && !x.IsPan && !x.IsForceMove);
        save.Enabled = (fileReady && dirty) || shortcutsDirty;
        restore.Enabled = dirty || shortcutsDirty;
        cancel.Enabled = dirty || shortcutsDirty;
    }

    void StartCapture()
    {
        if (SelectedEntry() == null) return;
        capturing = true;
        clickedEntry = SelectedEntry();
        rows.Invalidate();
        Focus();
    }

    void StyleButton(Button button, bool accent)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderColor = accent ? Color.FromArgb(215, 55, 35) : Color.FromArgb(130, 130, 130);
        button.FlatAppearance.BorderSize = 1;
        button.BackColor = accent ? Color.FromArgb(203, 43, 28) : Color.FromArgb(55, 55, 58);
        button.ForeColor = accent ? Color.FromArgb(255, 225, 86) : Color.White;
        button.Font = new Font("Segoe UI", 9, FontStyle.Bold);
    }

    void SetValue(Entry entry, int value)
    {
        if (value != 0)
        {
            List<Entry> conflicts = entries.Where(x => x != entry && x.Value != 0 && SameShortcut(x.Value, value)).ToList();
            if (conflicts.Count > 0)
            {
                using (ReassignDialog prompt = new ReassignDialog(entry.Label, conflicts.Select(x => x.Label).ToArray(), FormatKey(value)))
                {
                    if (prompt.ShowDialog(FindForm()) != DialogResult.Yes) return;
                }
                foreach (Entry conflict in conflicts) SetValue(conflict, 0);
            }
        }
        if (entry.IsPause || entry.IsPan || entry.IsForceMove)
        {
            bool accepted = entry.IsPause ? (setPauseKey != null && setPauseKey(value)) : entry.IsPan ? (setPanKey != null && setPanKey(entry.PanIndex, value)) : (setForceMoveKey != null && setForceMoveKey(value));
            if (accepted)
            {
                entry.Value = value;
                shortcutsDirty = true;
                RefreshEntryRow(entry);
                foreach (ListViewItem item in rows.Items) if (item.Tag == entry) { item.Selected = true; item.EnsureVisible(); break; }
                UpdateButtons();
            }
            return;
        }
        entry.Value = value;
        lines[entry.Line] = Regex.Replace(lines[entry.Line], "(=\\s*)-?\\d+\\s*$", m => m.Groups[1].Value + value.ToString());
        dirty = true;
        RefreshEntryRow(entry);
        foreach (ListViewItem item in rows.Items) if (item.Tag == entry) { item.Selected = true; item.EnsureVisible(); break; }
        UpdateButtons();
    }

    void RefreshEntryRow(Entry entry)
    {
        foreach (ListViewItem item in rows.Items)
        {
            if (item.Tag != entry) continue;
            item.SubItems[1].Text = FormatKey(entry.Value);
            rows.Invalidate(item.Bounds);
            break;
        }
    }

    bool IsExtendedKey(Keys k)
    {
        return k == Keys.Left || k == Keys.Right || k == Keys.Up || k == Keys.Down || k == Keys.Insert || k == Keys.Delete || k == Keys.Home || k == Keys.End || k == Keys.PageUp || k == Keys.PageDown || k == Keys.NumLock || k == Keys.Divide || k == Keys.RControlKey || k == Keys.RMenu || k == Keys.LWin || k == Keys.RWin || k == Keys.Apps;
    }

    public bool CaptureKey(Keys data)
    {
        if (!capturing) return false;
        Keys key = data & Keys.KeyCode;
        if (key == Keys.Escape)
        {
            capturing = false; clickedEntry = null; rows.Invalidate(); return true;
        }
        if (key == Keys.Menu && SelectedEntry() != null && SelectedEntry().IsForceMove)
        {
            Entry forceMove = SelectedEntry();
            capturing = false;
            SetValue(forceMove, (int)Keys.Menu);
            clickedEntry = null;
            rows.Invalidate();
            return true;
        }
        if (key == Keys.ControlKey || key == Keys.ShiftKey || key == Keys.Menu || key == Keys.LWin || key == Keys.RWin)
            return true;
        int value = (int)key;
        if ((data & Keys.Control) != 0) value |= 0x200;
        if ((data & Keys.Alt) != 0) value |= 0x400;
        if ((data & Keys.Shift) != 0) value |= 0x100;
        if (IsExtendedKey(key)) value |= 0x800;
        Entry entry = SelectedEntry();
        capturing = false;
        if (entry != null) SetValue(entry, value);
        clickedEntry = null;
        rows.Invalidate();
        return true;
    }

    public bool IsCapturing { get { return capturing; } }

    protected override bool ProcessCmdKey(ref Message msg, Keys data)
    {
        if (CaptureKey(data)) return true;
        return base.ProcessCmdKey(ref msg, data);
    }

    void RestoreDefaults()
    {
        if (setPauseKey != null) setPauseKey(32);
        if (setForceMoveKey != null) setForceMoveKey((int)Keys.Menu);
        int[] defaultPanKeys = new int[] { 38, 40, 37, 39 };
        if (setPanKey != null)
            for (int i = 0; i < defaultPanKeys.Length; i++) setPanKey(i, defaultPanKeys[i]);
        SyncLauncherShortcutRows();
        shortcutsDirty = false;

        string[] backups = new string[0];
        try
        {
            string folder = Path.GetDirectoryName(TargetPath);
            if (Directory.Exists(folder)) backups = Directory.GetFiles(folder, Path.GetFileName(TargetPath) + ".cmdpause-*.bak");
        }
        catch (Exception ex) { MessageBox.Show("CmdPause shortcuts reset, but could not search for a game keyboard backup: " + ex.Message, "RA2 - CmdPause", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        if (backups.Length == 0)
        {
            lines = File.Exists(TargetPath) ? File.ReadAllLines(TargetPath, Encoding.Default).ToList() : BuiltInHotkeys.ToList();
            ParseEntries();
            AddPauseEntry();
            Entry radarDefault = entries.FirstOrDefault(x => x.Name.Equals("CenterOnRadarEvent", StringComparison.OrdinalIgnoreCase));
            if (radarDefault != null)
            {
                radarDefault.Value = 86;
                lines[radarDefault.Line] = Regex.Replace(lines[radarDefault.Line], "(=\\s*)-?\\d+\\s*$", m => m.Groups[1].Value + "86");
            }
            SyncLauncherShortcutRows();
            dirty = loadedLines != null && !SameKeyboardSettings(lines, loadedLines);
            RefreshRows();
            if (dirty) SaveChanges();
            UpdateButtons();
            return;
        }
        string backup = backups.OrderBy(x => File.GetLastWriteTimeUtc(x)).First();
        try
        {
            backupLoaded = backup;
            lines = File.ReadAllLines(backup, Encoding.Default).ToList();
            ParseEntries();
            AddPauseEntry();
            Entry radar = entries.FirstOrDefault(x => x.Name.Equals("CenterOnRadarEvent", StringComparison.OrdinalIgnoreCase));
            if (radar != null)
            {
                radar.Value = 86;
                lines[radar.Line] = Regex.Replace(lines[radar.Line], "(=\\s*)-?\\d+\\s*$", m => m.Groups[1].Value + "86");
            }
            SyncLauncherShortcutRows();
            RefreshRows();
            dirty = loadedLines != null && !SameKeyboardSettings(lines, loadedLines);
            if (dirty) SaveChanges();
            UpdateButtons();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Could not read the game keyboard backup: " + ex.Message, "RA2 - CmdPause", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            RefreshRows();
            UpdateButtons();
        }
    }

    void SyncLauncherShortcutRows()
    {
        foreach (Entry entry in entries)
        {
            if (entry.IsPause) entry.Value = getPauseKey == null ? 32 : getPauseKey();
            else if (entry.IsPan) entry.Value = getPanKey == null ? 0 : getPanKey(entry.PanIndex);
            else if (entry.IsForceMove) entry.Value = getForceMoveKey == null ? (int)Keys.Menu : getForceMoveKey();
        }
    }

    bool SameKeyboardSettings(List<string> current, string[] original)
    {
        if (original == null || current.Count != original.Length) return false;
        List<string> normalizedCurrent = NormalizeRadarDefault(current);
        List<string> normalizedOriginal = NormalizeRadarDefault(original);
        return normalizedCurrent.SequenceEqual(normalizedOriginal, StringComparer.Ordinal);
    }

    List<string> NormalizeRadarDefault(IEnumerable<string> source)
    {
        List<string> result = source.ToList();
        bool inHotkeys = false;
        for (int i = 0; i < result.Count; i++)
        {
            string trimmed = result[i].Trim();
            if (trimmed.StartsWith("[")) { inHotkeys = string.Equals(trimmed, "[Hotkey]", StringComparison.OrdinalIgnoreCase); continue; }
            if (!inHotkeys) continue;
            int split = trimmed.IndexOf('=');
            if (split <= 0 || !trimmed.Substring(0, split).Trim().Equals("CenterOnRadarEvent", StringComparison.OrdinalIgnoreCase)) continue;
            int value;
            if (int.TryParse(trimmed.Substring(split + 1).Trim(), out value) && value == 0)
                result[i] = Regex.Replace(result[i], "(=\\s*)-?\\d+\\s*$", m => m.Groups[1].Value + "86");
        }
        return result;
    }

    void SaveChanges()
    {
        string target = TargetPath;
        if (!dirty)
        {
            shortcutsDirty = false;
            UpdateButtons();
            return;
        }
        if (!File.Exists(target) && lines.Count == 0) return;
        var collisions = entries.Where(x => !x.IsPause && !x.IsPan && !x.IsForceMove && x.Value != 0).GroupBy(x => x.Value & 0x7ff).Where(g => g.Count() > 1).ToList();
        if (collisions.Count > 0)
        {
            string detail = string.Join(Environment.NewLine, collisions.Select(g => FormatKey(g.Key) + ": " + string.Join(", ", g.Select(x => x.Label).ToArray())).ToArray());
            MessageBox.Show("Cannot save duplicate keys:" + Environment.NewLine + detail, "RA2 - CmdPause", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        string temp = target + ".cmdpause.tmp";
        string backup = target + ".cmdpause-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".bak";
        try
        {
            foreach (Entry entry in entries.Where(x => !x.IsPause && !x.IsPan && !x.IsForceMove && x.Line >= 0))
            {
                int value = entry.Value;
                lines[entry.Line] = Regex.Replace(lines[entry.Line], "(=\\s*)-?\\d+\\s*$", m => m.Groups[1].Value + value.ToString());
            }
            File.WriteAllLines(temp, lines.ToArray(), Encoding.Default);
            bool targetExists = File.Exists(target);
            if (targetExists) File.Replace(temp, target, backup);
            else File.Move(temp, target);
            dirty = false; shortcutsDirty = false; backupLoaded = null; loadedLines = lines.ToArray(); UpdateButtons();
            usingYuriFallback = false;
        }
        catch (Exception ex)
        {
            try { if (File.Exists(temp)) File.Delete(temp); } catch { }
            MessageBox.Show("Could not save hotkeys. If installed under Program Files, run CmdPause with matching permissions. " + ex.Message, "RA2 - CmdPause", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }
}
