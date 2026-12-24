using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;

namespace GlanceFold;

// v1.11.0 interface preferences, kept apart from options.txt so the
// seven-field format and every older settings file stay untouched.
// Stored as ui-prefs.txt: version,bookmarkBar,lastVisible,compact,col0..col3
// [,restoreSession[,bgArgb[,closeToTray,trayHintShown]]]
// Version 1-3 files (8/9/10 fields) still parse; with no stored close
// choice, closing minimises to the tray (the default for new installs).
// A stored 0 in a 12/13-field file is kept as exit: it cannot be told
// apart from an explicit choice, so it is never overridden.
// bookmarkBar: 0 = bookmarks only (default), 1 = framed title, 2 = hidden.
// Column widths are 96-DPI logical pixels; 0 means automatic.
internal sealed class UiPrefs
{
    internal int BookmarkBar, LastVisible;
    internal bool Compact;
    internal bool RestoreSession = true;
    internal bool CloseToTray = true; // default: minimise to tray; false = exit
    internal bool TrayHintShown;
    internal int Hotkey; // packed mods<<16|vk, 0 = disabled (default off)
    internal int BgArgb; // 0 = default white
    // Stored colours are always opaque: force alpha on parse and
    // encode so a translucent/zero-alpha RGB never reads back washed
    // out. 0 alone stays the default-white sentinel.
    internal static int NormalizeBg(int argb)=>argb==0?0:unchecked((int)(0xFF000000u|(uint)argb));
    internal static readonly int[] BgPresets={unchecked((int)0xFFFFFFFF),unchecked((int)0xFFFFF8EC),unchecked((int)0xFFEFF7F0),unchecked((int)0xFFEEF4FB),unchecked((int)0xFFFDF0F3),unchecked((int)0xFFF3F4F6)};
    // Exact user colour, pure black included: BgArgb 0 alone means the
    // default white, black is 0xFF000000 and never collides with it.
    // Dark backgrounds stay dark; UI.SetPage flips page text to light
    // ink instead of lightening the chosen colour away.
    internal Color Background=>BgArgb==0?Color.White:Opaque(Color.FromArgb(BgArgb));
    internal static Color Opaque(Color c)=>Color.FromArgb(255,c.R,c.G,c.B);
    internal static bool IsDark(Color c)=>(0.2126*c.R+0.7152*c.G+0.0722*c.B)/255<0.5;
    internal readonly int[] Cols = new int[4];
    internal static readonly int[] ColMin = { 220, 87, 145, 105 };
    internal static readonly int[] ColMax = { 1200, 320, 420, 520 };

    internal string Encode() => string.Join(",", new[] { 5, BookmarkBar, LastVisible, Compact ? 1 : 0 }
        .Concat(Cols).Concat(new[] { RestoreSession ? 1 : 0, NormalizeBg(BgArgb), CloseToTray ? 1 : 0, TrayHintShown ? 1 : 0, Hotkey })
        .Select(n => n.ToString(CultureInfo.InvariantCulture)));

    internal static UiPrefs Parse(string value)
    {
        var p = new UiPrefs();
        var parts = value?.Trim().Split(',');
        if (parts == null || parts.Length < 8 || parts.Length > 13 || parts.Length == 11) return p;
        int[] n = new int[parts.Length];
        for (int i = 0; i < parts.Length; i++)
            if (!int.TryParse(parts[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out n[i])) return new UiPrefs();
        if (n[0] < 1 || n[0] > 5) return new UiPrefs();
        if (parts.Length >= 9) p.RestoreSession = n[8] != 0;
        if (parts.Length >= 10) p.BgArgb = NormalizeBg(n[9]);
        if (parts.Length >= 12) { p.CloseToTray = n[10] != 0; p.TrayHintShown = n[11] != 0; }
        if (parts.Length == 13) p.Hotkey = HotkeyName.Valid(n[12]) ? n[12] : 0;
        p.BookmarkBar = Math.Max(0, Math.Min(2, n[1]));
        p.LastVisible = Math.Max(0, Math.Min(1, n[2]));
        p.Compact = n[3] != 0;
        for (int i = 0; i < 4; i++)
            p.Cols[i] = n[4 + i] <= 0 ? 0 : Math.Max(ColMin[i], Math.Min(ColMax[i], n[4 + i]));
        return p;
    }
}

// Per-directory accent colours shared by the bookmark bar and bottom tabs.
// Stored as tab-colors.txt, one "AARRGGBB<TAB>path" record per line; bad
// records are skipped individually so one corrupt line loses nothing else.
internal sealed class TabColors
{
    internal static readonly int[] Presets =
    {
        unchecked((int)0xFF2F6FDE), unchecked((int)0xFF7B4FD0), unchecked((int)0xFFC7432B),
        unchecked((int)0xFF1E8A5A), unchecked((int)0xFFD98A00), unchecked((int)0xFF0E7C86),
        unchecked((int)0xFFC22E7A), unchecked((int)0xFF5A6B7A)
    };
    readonly Dictionary<string, int> map = new Dictionary<string, int>(Paths.Compare);
    internal int Count => map.Count;

    internal Color? For(string path) =>
        path != null && map.TryGetValue(path, out int argb) ? Color.FromArgb(argb) : (Color?)null;

    internal void Set(string path, Color? color)
    {
        if (path == null) return;
        if (color == null) map.Remove(path);
        else map[path] = color.Value.ToArgb();
    }

    internal void Remap(Func<string, string> mapPath)
    {
        foreach (var key in map.Keys.ToArray())
        {
            string next = mapPath(key);
            if (next == null || Paths.Compare.Equals(next, key)) continue;
            int argb = map[key];
            map.Remove(key);
            map[next] = argb;
        }
    }

    internal string Encode() => string.Join(Environment.NewLine, map
        .OrderBy(kv => kv.Key, Paths.Compare)
        .Select(kv => kv.Value.ToString("X8", CultureInfo.InvariantCulture) + "\t" + kv.Key));

    internal static TabColors Parse(IEnumerable<string> lines)
    {
        var colors = new TabColors();
        if (lines == null) return colors;
        foreach (string line in lines)
        {
            int tab = line?.IndexOf('\t') ?? -1;
            if (tab != 8) continue;
            if (!int.TryParse(line.Substring(0, 8), NumberStyles.HexNumber,
                    CultureInfo.InvariantCulture, out int argb)) continue;
            string path = Paths.Normalize(line.Substring(9));
            if (path != null) colors.map[path] = argb;
        }
        return colors;
    }

    // Light tint of the accent for backgrounds; text stays dark ink so even
    // pure white or pure black accents remain readable.
    internal static Color Tint(Color c, double keep = 0.16) => Color.FromArgb(255,
        (int)Math.Round(255 - (255 - c.R) * keep),
        (int)Math.Round(255 - (255 - c.G) * keep),
        (int)Math.Round(255 - (255 - c.B) * keep));
}

// Global hotkey packing: mods<<16 | virtual-key. Mods use RegisterHotKey
// flags (Alt=1, Ctrl=2, Shift=4, Win=8). Default off (0); user captures in settings.
internal static class HotkeyName
{
    internal static int Pack(int mods, int vk) => (mods << 16) | vk;
    internal static bool Valid(int packed)
    {
        if (packed == 0) return true;
        int mods = packed >> 16, vk = packed & 0xFFFF;
        if (mods < 0 || mods > 15 || vk <= 0 || vk > 0xFE) return false;
        bool function = vk >= 0x70 && vk <= 0x87; // F1-F24 stand alone
        bool strong = (mods & (1 | 2 | 8)) != 0; // Alt/Ctrl/Win combos
        if (!function && !strong) return false;
        // Never steal plain editing/navigation keys even with Shift only,
        // and reject modifier keys themselves as the main key.
        if (vk == 0x10 || vk == 0x11 || vk == 0x12 || vk == 0x5B || vk == 0x5C) return false;
        return true;
    }
    internal static string Format(int packed)
    {
        if (packed == 0) return "";
        int mods = packed >> 16, vk = packed & 0xFFFF;
        var parts = new List<string>();
        if ((mods & 2) != 0) parts.Add("Ctrl");
        if ((mods & 1) != 0) parts.Add("Alt");
        if ((mods & 4) != 0) parts.Add("Shift");
        if ((mods & 8) != 0) parts.Add("Win");
        parts.Add(KeyName(vk));
        return string.Join("+", parts);
    }
    static string KeyName(int vk)
    {
        if (vk >= 0x70 && vk <= 0x87) return "F" + (vk - 0x6F);
        if (vk >= 'A' && vk <= 'Z' || vk >= '0' && vk <= '9') return ((char)vk).ToString();
        if (vk >= 0x60 && vk <= 0x69) return "Num" + (vk - 0x60);
        return vk switch
        {
            0x20 => "Space", 0x0D => "Enter", 0x09 => "Tab", 0x1B => "Esc",
            0x25 => "Left", 0x26 => "Up", 0x27 => "Right", 0x28 => "Down",
            0x2D => "Insert", 0x2E => "Delete", 0x24 => "Home", 0x23 => "End",
            0x21 => "PageUp", 0x22 => "PageDown", 0xBA => ";", 0xBB => "=",
            0xBC => ",", 0xBD => "-", 0xBE => ".", 0xBF => "/", 0xC0 => "`",
            0xDB => "[", 0xDC => "\\", 0xDD => "]", 0xDE => "'",
            _ => "Key" + vk
        };
    }
}

// Tab display aliases, aliases.txt: one "alias<TAB>path" per line.
// The folder on disk is never renamed; empty alias clears.
internal sealed class AliasMap
{
    readonly Dictionary<string, string> map = new Dictionary<string, string>(Paths.Compare);
    internal int Count => map.Count;
    internal static string Clean(string alias)
    {
        if (string.IsNullOrWhiteSpace(alias)) return null;
        alias = alias.Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ').Trim();
        if (alias.Length > 40) alias = alias.Substring(0, 40).Trim();
        return alias.Length == 0 ? null : alias;
    }
    internal string For(string path) =>
        path != null && map.TryGetValue(path, out string alias) ? alias : null;
    internal void Set(string path, string alias)
    {
        if (path == null) return;
        alias = Clean(alias);
        if (alias == null) map.Remove(path); else map[path] = alias;
    }
    internal void Remap(Func<string, string> mapPath)
    {
        foreach (var key in map.Keys.ToArray())
        {
            string next = mapPath(key);
            if (next == null || Paths.Compare.Equals(next, key)) continue;
            string alias = map[key]; map.Remove(key); map[next] = alias;
        }
    }
    internal string Encode() => string.Join(Environment.NewLine, map
        .OrderBy(kv => kv.Key, Paths.Compare).Select(kv => kv.Value + "\t" + kv.Key));
    internal static AliasMap Parse(IEnumerable<string> lines)
    {
        var aliases = new AliasMap();
        if (lines == null) return aliases;
        foreach (string line in lines)
        {
            int tab = line?.IndexOf('\t') ?? -1;
            if (tab <= 0) continue;
            string path = Paths.Normalize(line.Substring(tab + 1));
            if (path != null) aliases.Set(path, line.Substring(0, tab));
        }
        return aliases;
    }
}

// Recent folders, most-recent first, capped. Pure list logic for tests.
internal static class RecentList
{
    internal const int Cap = 15;
    internal static List<string> Touch(IEnumerable<string> current, string path)
    {
        var next = new List<string>();
        string normalized = Paths.Normalize(path);
        if (normalized != null) next.Add(normalized);
        foreach (string p in current ?? Enumerable.Empty<string>())
        {
            string n = Paths.Normalize(p);
            if (n != null && !next.Contains(n, Paths.Compare)) next.Add(n);
            if (next.Count >= Cap) break;
        }
        return next.Take(Cap).ToList();
    }
    internal static List<string> Parse(IEnumerable<string> lines) =>
        (lines ?? Enumerable.Empty<string>()).Select(Paths.Normalize)
            .Where(p => p != null).Distinct(Paths.Compare).Take(Cap).ToList();
}
