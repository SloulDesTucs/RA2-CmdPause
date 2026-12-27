using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;

static class CncDdrawManager
{
    static string StateDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "RA2-CmdPause"); } }
    static string SessionFile { get { return Path.Combine(StateDir, "widescreen-session.txt"); } }
    public static bool SelectedYuri = true;
    static string SettingsFile(string appFolder) { return Path.Combine(StateDir, SelectedYuri ? "ddraw-yuri.ini" : "ddraw-ra2.ini"); }
    static string ChildFixMigrationFile { get { return Path.Combine(StateDir, "fixchilds5-migrated.txt"); } }
    static string FullResolutionListMigrationFile { get { return Path.Combine(StateDir, "full-resolution-list-migrated.txt"); } }
    static string YuriBorderlessMigrationFile { get { return Path.Combine(StateDir, "yuri-borderless-transitions-migrated.txt"); } }
    public static bool HasPendingRestore { get { return File.Exists(SessionFile); } }
    public static bool IsGameRunning()
    {
        Process[] a = Process.GetProcessesByName("game"), b = Process.GetProcessesByName("gamemd"); bool running = a.Length + b.Length > 0;
        foreach (Process p in a) p.Dispose(); foreach (Process p in b) p.Dispose(); return running;
    }
    static void CheckInactive() { if (IsGameRunning()) throw new InvalidOperationException("Close Red Alert 2 and Yuri’s Revenge before changing display compatibility files."); }
    static string Side(string path, string suffix) { return path + ".cmdpause-" + suffix; }
    static void Backup(string path)
    {
        string saved = Side(path, "original"), absent = Side(path, "no-original"); if (File.Exists(saved) || File.Exists(absent)) return;
        if (File.Exists(path)) File.Copy(path, saved, false); else File.WriteAllText(absent, "");
    }
    static void RestoreFile(string path)
    {
        string saved = Side(path, "original"), absent = Side(path, "no-original");
        if (File.Exists(saved)) { if (File.Exists(path)) File.Delete(path); File.Move(saved, path); }
        else if (File.Exists(absent) && File.Exists(path)) File.Delete(path);
        if (File.Exists(absent)) File.Delete(absent);
    }
    public static void EnsureAdvancedSettings(string appFolder)
    {
        string f = SettingsFile(appFolder), bundled = Path.Combine(appFolder, "source", "cnc-ddraw", "ddraw-default.ini");
        if (!File.Exists(f)) { if (!File.Exists(bundled)) throw new FileNotFoundException("The bundled cnc-ddraw settings file is missing.", bundled); Directory.CreateDirectory(StateDir); string legacy = Path.Combine(StateDir, "ddraw.ini"); File.Copy(File.Exists(legacy) ? legacy : bundled, f, false); }
        string current = File.ReadAllText(f, Encoding.UTF8), cleaned = KeepRa2Profiles(current);
        // Undo the withdrawn borderless migration once, using the user's saved
        // configuration. Keep both files so no display preferences are lost.
        string rollbackMarker = Path.Combine(StateDir, "yuri-borderless-rollback.txt");
        if (SelectedYuri && File.Exists(YuriBorderlessMigrationFile) &&
            !File.Exists(rollbackMarker) && File.Exists(f + ".before-borderless"))
        {
            if (!File.Exists(f + ".before-borderless-rollback")) File.Copy(f, f + ".before-borderless-rollback", false);
            File.Copy(f + ".before-borderless", f, true);
            current = File.ReadAllText(f, Encoding.UTF8);
            cleaned = KeepRa2Profiles(current);
            File.WriteAllText(rollbackMarker, "Restored display settings preceding the withdrawn automatic borderless change.");
        }
        if (!File.Exists(ChildFixMigrationFile))
        {
            cleaned = SetKey(cleaned, "ddraw", "fixchilds", "5");
            cleaned = SetKey(cleaned, "game", "fixchilds", "5");
            cleaned = SetKey(cleaned, "gamemd", "fixchilds", "5");
            File.WriteAllText(f, cleaned, new UTF8Encoding(false));
            File.WriteAllText(ChildFixMigrationFile, "Applied RA2 menu upscaling settings.");
            current = cleaned;
        }
        if (!File.Exists(FullResolutionListMigrationFile))
        {
            cleaned = SetKey(cleaned, "ddraw", "resolutions", "2");
            File.WriteAllText(f, cleaned, new UTF8Encoding(false));
            File.WriteAllText(FullResolutionListMigrationFile, "Set cnc-ddraw to show the full game resolution list.");
            current = cleaned;
        }
        if (!String.Equals(current, cleaned, StringComparison.Ordinal)) File.WriteAllText(f, cleaned, new UTF8Encoding(false));
    }
    static string KeepRa2Profiles(string text)
    {
        string gameMarker = "; ### Game specific settings ###";
        int gameAt = text.IndexOf(gameMarker, StringComparison.OrdinalIgnoreCase);
        if (gameAt < 0) return text;
        int configAt = text.IndexOf("; ### Config program settings ###", StringComparison.OrdinalIgnoreCase);
        string prefix = text.Substring(0, configAt >= 0 && configAt < gameAt ? configAt : gameAt).TrimEnd();
        string[] lines = text.Substring(gameAt).Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
        var sections = new List<Tuple<int, int, string>>();
        for (int i = 0; i < lines.Length; i++)
        {
            string line = lines[i].Trim();
            if (line.Length < 3 || line[0] != '[' || line[line.Length - 1] != ']') continue;
            int start = i, prior = i - 1;
            while (prior >= 0 && String.IsNullOrWhiteSpace(lines[prior])) prior--;
            if (prior >= 0 && lines[prior].TrimStart().StartsWith(";")) start = prior;
            sections.Add(Tuple.Create(i, start, line.Substring(1, line.Length - 2).Trim()));
        }
        var keep = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "game", "ra2", "Red Alert 2", "gamemd", "ra2md", "gamemd-spawn", "Yuri's Revenge" };
        var selected = new List<string> { "; ### Red Alert 2 and Yuri's Revenge profiles ###", "" };
        for (int i = 0; i < sections.Count; i++)
        {
            Tuple<int, int, string> section = sections[i];
            if (!keep.Contains(section.Item3)) continue;
            int end = i + 1 < sections.Count ? sections[i + 1].Item2 : lines.Length;
            for (int j = section.Item2; j < end; j++) selected.Add(lines[j]);
            if (selected.Count > 0 && !String.IsNullOrWhiteSpace(selected[selected.Count - 1])) selected.Add("");
        }
        return prefix + Environment.NewLine + Environment.NewLine + String.Join(Environment.NewLine, selected);
    }
    public static int[] ReadDisplaySettings(string appFolder)
    {
        EnsureAdvancedSettings(appFolder); string text = File.ReadAllText(SettingsFile(appFolder), Encoding.UTF8);
        bool full = ReadKey(text, "ddraw", "fullscreen").Equals("true", StringComparison.OrdinalIgnoreCase), win = ReadKey(text, "ddraw", "windowed").Equals("true", StringComparison.OrdinalIgnoreCase);
        int mode = full ? (win ? 1 : 0) : 2; string r = ReadKey(text, "ddraw", "renderer").ToLowerInvariant();
        int render = r == "opengl" || r == "openglcore" ? 1 : r.StartsWith("direct3d9") ? 2 : r == "gdi" ? 3 : 0;
        int fixchilds;
        if (!Int32.TryParse(ReadKey(text, "ddraw", "fixchilds"), out fixchilds) || fixchilds < 0 || fixchilds > 5) fixchilds = 5;
        return new[] { mode, render, fixchilds };
    }
    public static string ReadInjectedResolution(string appFolder)
    {
        EnsureAdvancedSettings(appFolder); return ReadKey(File.ReadAllText(SettingsFile(appFolder), Encoding.UTF8), "ddraw", "inject_resolution");
    }
    public static void ApplyDisplaySettings(int mode, int render, int fixchilds, string injectedResolution)
    {
        string app = AppDomain.CurrentDomain.BaseDirectory; EnsureAdvancedSettings(app); string f = SettingsFile(app), text = File.ReadAllText(SettingsFile(app), Encoding.UTF8);
        text = SetKey(text, "ddraw", "fullscreen", mode == 2 ? "false" : "true"); text = SetKey(text, "ddraw", "windowed", mode == 0 ? "false" : "true");
        text = SetKey(text, "ddraw", "renderer", new[] { "auto", "opengl", "direct3d9", "gdi" }[Math.Max(0, Math.Min(3, render))]);
        text = SetKey(text, "ddraw", "inject_resolution", injectedResolution ?? "");
        string child = Math.Max(0, Math.Min(5, fixchilds)).ToString(); text = SetKey(text, "ddraw", "fixchilds", child); text = SetKey(text, "game", "fixchilds", child); text = SetKey(text, "gamemd", "fixchilds", child);
        File.WriteAllText(f, text, new UTF8Encoding(false));
    }
    public static void ResetAdvancedSettings(string appFolder)
    {
        string f = SettingsFile(appFolder), bundled = Path.Combine(appFolder, "source", "cnc-ddraw", "ddraw-default.ini");
        if (!File.Exists(bundled)) throw new FileNotFoundException("The default display settings file is missing.", bundled); Directory.CreateDirectory(StateDir); File.Copy(bundled, f, true);
    }
    public static string GetAdvancedSettingsPath(string appFolder) { EnsureAdvancedSettings(appFolder); return SettingsFile(appFolder); }
    public static void Prepare(string folder, bool yuri, string appFolder)
    {
        SelectedYuri = yuri; CheckInactive(); if (HasPendingRestore) RestoreIfInactive(folder);
        string dll = Path.Combine(folder, "ddraw.dll"), ini = Path.Combine(folder, "ddraw.ini"), packaged = Path.Combine(appFolder, "source", "cnc-ddraw", yuri ? "ddraw.dll" : "ddraw-ra2.dll"), template = GetAdvancedSettingsPath(appFolder);
        if (!File.Exists(packaged)) throw new FileNotFoundException("The bundled cnc-ddraw DLL is missing.", packaged);
        string video = Path.Combine(folder, yuri ? "RA2MD.INI" : "RA2.INI"), videoBackup = Side(video, "resolution");
        if (!File.Exists(video)) throw new FileNotFoundException("The game settings file was not found: " + Path.GetFileName(video));
        Directory.CreateDirectory(StateDir); Backup(dll); Backup(ini); if (!File.Exists(videoBackup)) File.WriteAllText(videoBackup, CaptureResolution(video), Encoding.UTF8);
        File.WriteAllText(SessionFile, folder, Encoding.UTF8); File.Copy(packaged, dll, true); File.Copy(template, ini, true);
        string stagedSettings = File.ReadAllText(ini, Encoding.UTF8);
        string selectedResolution = ReadKey(stagedSettings, "ddraw", "inject_resolution"); int width, height;
        if (!ParseResolution(selectedResolution, out width, out height)) { width = System.Windows.Forms.Screen.PrimaryScreen.Bounds.Width; height = System.Windows.Forms.Screen.PrimaryScreen.Bounds.Height; selectedResolution = width + "x" + height; }
        stagedSettings = SetKey(stagedSettings, "ddraw", "inject_resolution", selectedResolution);
        string resolutionCount = ReadKey(stagedSettings, "ddraw", "resolutions"); int parsedCount; if (!Int32.TryParse(resolutionCount, out parsedCount) || parsedCount < 0 || parsedCount > 2) stagedSettings = SetKey(stagedSettings, "ddraw", "resolutions", "2");
        string childMode = ReadKey(stagedSettings, "ddraw", "fixchilds"); int parsedChild; if (!Int32.TryParse(childMode, out parsedChild) || parsedChild < 0 || parsedChild > 5) childMode = "5";
        string activeChildMode = childMode;
        stagedSettings = SetKey(stagedSettings, "ddraw", "fixchilds", activeChildMode); stagedSettings = SetKey(stagedSettings, "game", "fixchilds", childMode); stagedSettings = SetKey(stagedSettings, "gamemd", "fixchilds", activeChildMode);
        // The game executable profiles can override global ddraw values. Mirror the launcher
        // selections into the active profile so RA2 and Yuri's Revenge launch consistently.
        string profile = yuri ? "gamemd" : "game";
        // Synchronize presentation with the monitor instead of a separate 60 Hz
        // timer. Applies to the staged session only; keep the saved profile intact.
        stagedSettings = SetKey(stagedSettings, profile, "vsync", "true");
        stagedSettings = SetKey(stagedSettings, profile, "maxfps", "-1");
        foreach (string key in new[] { "fullscreen", "windowed", "renderer", "inject_resolution", "resolutions" })
            stagedSettings = SetKey(stagedSettings, profile, key, ReadKey(stagedSettings, "ddraw", key));
        // RA2 menu viewport correction is implemented by the OpenGL renderer.
        if (!yuri && ReadKey(stagedSettings, "ddraw", "renderer").Equals("auto", StringComparison.OrdinalIgnoreCase))
            stagedSettings = SetKey(stagedSettings, profile, "renderer", "opengl");
        File.WriteAllText(ini, stagedSettings, new UTF8Encoding(false));
        SetVideoResolution(video, width, height, yuri);
    }
    public static void RestoreIfInactive(string fallbackFolder)
    {
        if (!HasPendingRestore || IsGameRunning()) return; CheckInactive(); string folder = File.ReadAllText(SessionFile, Encoding.UTF8).Trim(); if (folder.Length == 0) folder = fallbackFolder;
        RestoreFile(Path.Combine(folder, "ddraw.dll")); RestoreFile(Path.Combine(folder, "ddraw.ini"));
        foreach (string leaf in new[] { "RA2.INI", "RA2MD.INI" }) { string video = Path.Combine(folder, leaf), backup = Side(video, "resolution"); if (File.Exists(backup)) { RestoreResolution(video, File.ReadAllText(backup, Encoding.UTF8)); File.Delete(backup); } }
        File.Delete(SessionFile);
    }
    static void SetVideoResolution(string path, int width, int height, bool yuri)
    {
        string text = File.ReadAllText(path, Encoding.Default); text = SetKey(text, "Video", "ScreenWidth", width.ToString()); text = SetKey(text, "Video", "ScreenHeight", height.ToString());
        if (!yuri) text = SetKey(text, "Video", "StretchMovies", "yes");
        File.WriteAllText(path, text, Encoding.Default);
    }
    static string CaptureResolution(string path) { string text = File.ReadAllText(path, Encoding.Default); return ReadKey(text, "Video", "ScreenWidth") + "\n" + ReadKey(text, "Video", "ScreenHeight") + "\n" + (HasKey(text, "Video", "StretchMovies") ? ReadKey(text, "Video", "StretchMovies") : "\u001a"); }
    static void RestoreResolution(string path, string values)
    {
        string[] a = values.Split(new[] { '\n' }, 3); string text = File.ReadAllText(path, Encoding.Default);
        text = SetKey(text, "Video", "ScreenWidth", a.Length > 0 ? a[0] : ""); text = SetKey(text, "Video", "ScreenHeight", a.Length > 1 ? a[1] : ""); File.WriteAllText(path, text, Encoding.Default);
        if (a.Length > 2)
        {
            if (a[2] == "\u001a") text = RemoveKey(text, "Video", "StretchMovies");
            else text = SetKey(text, "Video", "StretchMovies", a[2]);
            File.WriteAllText(path, text, Encoding.Default);
        }
    }
    static bool HasKey(string text, string section, string key)
    {
        bool inside = false; foreach (string line in text.Replace("\r", "").Split('\n')) { string t = line.Trim(); if (t.StartsWith("[") && t.EndsWith("]")) inside = String.Equals(t.Substring(1, t.Length - 2), section, StringComparison.OrdinalIgnoreCase); else if (inside && t.StartsWith(key + "=", StringComparison.OrdinalIgnoreCase)) return true; } return false;
    }
    static string RemoveKey(string text, string section, string key)
    {
        string newline = text.Contains("\r\n") ? "\r\n" : "\n"; bool inside = false; var lines = new List<string>();
        foreach (string line in text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n')) { string t = line.Trim(); if (t.StartsWith("[") && t.EndsWith("]")) inside = String.Equals(t.Substring(1, t.Length - 2), section, StringComparison.OrdinalIgnoreCase); if (inside && t.StartsWith(key + "=", StringComparison.OrdinalIgnoreCase)) continue; lines.Add(line); }
        return String.Join(newline, lines);
    }
    static string ReadKey(string text, string section, string key)
    {
        bool inside = false; foreach (string line in text.Replace("\r", "").Split('\n')) { string t = line.Trim(); if (t.StartsWith("[") && t.EndsWith("]")) inside = String.Equals(t.Substring(1, t.Length - 2), section, StringComparison.OrdinalIgnoreCase); else if (inside && t.StartsWith(key + "=", StringComparison.OrdinalIgnoreCase)) return t.Substring(t.IndexOf('=') + 1).Trim(); } return "";
    }
    static bool ParseResolution(string value, out int width, out int height)
    {
        width = height = 0; if (String.IsNullOrWhiteSpace(value)) return false; string[] parts = value.Trim().ToLowerInvariant().Split('x');
        return parts.Length == 2 && Int32.TryParse(parts[0], out width) && Int32.TryParse(parts[1], out height) && width >= 640 && height >= 400;
    }
    static string SetKey(string text, string section, string key, string value)
    {
        string newline = text.Contains("\r\n") ? "\r\n" : "\n"; string[] lines = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n'); int start = -1, end = lines.Length;
        for (int i = 0; i < lines.Length; i++) { string t = lines[i].Trim(); if (t.StartsWith("[") && t.EndsWith("]")) { if (start >= 0) { end = i; break; } if (String.Equals(t.Substring(1, t.Length - 2), section, StringComparison.OrdinalIgnoreCase)) start = i; } }
        if (start < 0) return text.TrimEnd('\r', '\n') + newline + "[" + section + "]" + newline + key + "=" + value + newline;
        for (int i = start + 1; i < end; i++) if (lines[i].TrimStart().StartsWith(key + "=", StringComparison.OrdinalIgnoreCase)) { lines[i] = key + "=" + value; return String.Join(newline, lines); }
        var result = lines.ToList(); result.Insert(end, key + "=" + value); return String.Join(newline, result);
    }
}

