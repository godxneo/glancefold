using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.Versioning;
using System.Text;
using System.Threading;
using System.Windows.Forms;

[assembly: TargetFramework(".NETFramework,Version=v4.8", FrameworkDisplayName = ".NET Framework 4.8")]
[assembly: AssemblyTitle("GlanceFold")]
[assembly: AssemblyProduct("GlanceFold")]
[assembly: AssemblyCompany("GlanceFold")]
[assembly: AssemblyVersion("1.12.0.0")]
[assembly: AssemblyFileVersion("1.12.0.0")]
[assembly: AssemblyInformationalVersion("1.12.0")]
[assembly: InternalsVisibleTo("GalleryTests")]

namespace GlanceFold;

internal static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
        string settingsDir = Path.Combine(appData, "GlanceFold");
        // Migrate settings from the pre-release FolderGallery name.
        try
        {
            string legacy = Path.Combine(appData, "FolderGallery");
            foreach (string name in new[] { "folders.txt", "language.txt", "last-folder.txt" })
            {
                string from = Path.Combine(legacy, name), to = Path.Combine(settingsDir, name);
                if (!File.Exists(to) && File.Exists(from))
                {
                    Directory.CreateDirectory(settingsDir);
                    File.Copy(from, to);
                }
            }
        }
        catch (Exception ex) when (Scanner.IsFileError(ex)) { }
        Application.ThreadException += (_, e) =>
            MessageBox.Show(e.Exception.Message, "GlanceFold", MessageBoxButtons.OK, MessageBoxIcon.Error);
        var store = new Settings(settingsDir);
        string start = args.Length > 0 ? Paths.Normalize(args[0]) : null;
        // Duplicate-launch guard, scoped to this exe copy so a candidate
        // build can still run beside the published one for comparison.
        // A second launch signals the first (restoring it from the tray)
        // and passes any folder argument through a small request file.
        string key = SingleInstance.Key(Application.ExecutablePath);
        using var mutex = new Mutex(true, "Local\\GlanceFold." + key, out bool first);
        if (!first)
        {
            try
            {
                if (start != null)
                {
                    Directory.CreateDirectory(settingsDir);
                    File.WriteAllText(Path.Combine(settingsDir, "show-request-" + key + ".txt"), start);
                }
                using var signal = EventWaitHandle.OpenExisting("Local\\GlanceFold.Show." + key);
                signal.Set();
            }
            catch (Exception ex) when (Scanner.IsFileError(ex) || ex is WaitHandleCannotBeOpenedException) { }
            return;
        }
        using var showSignal = new EventWaitHandle(false, EventResetMode.AutoReset,
            "Local\\GlanceFold.Show." + key);
        using var form = new MainForm(store, start);
        _ = form.Handle; // watcher BeginInvoke needs a handle before Shown
        var watcher = new Thread(() =>
        {
            while (showSignal.WaitOne())
            {
                string request = null;
                try
                {
                    string file = Path.Combine(settingsDir, "show-request-" + key + ".txt");
                    if (File.Exists(file)) { request = Paths.Normalize(File.ReadAllText(file)); File.Delete(file); }
                }
                catch (Exception ex) when (Scanner.IsFileError(ex)) { }
                try { form.BeginInvoke(new Action(() => form.RestoreFromTray(request))); }
                catch (Exception ex) when (ex is InvalidOperationException || ex is ObjectDisposedException) { return; }
            }
        }) { IsBackground = true, Name = "GlanceFold.ShowWatcher" };
        watcher.Start();
        Application.Run(form);
    }
}

internal static class SingleInstance
{
    // Stable per-exe-copy key (FNV-1a of the normalized path plus the
    // exe's write time). Including the stamp means an updated exe
    // dropped over the old one starts fresh instead of the guard
    // resurrecting the previous build still hidden in the tray --
    // which also kept serving its old in-memory thumbnails.
    internal static string Key(string exePath)
    {
        string path = (exePath ?? "").Trim().ToLowerInvariant();
        long stamp = 0;
        try { stamp = File.GetLastWriteTimeUtc(exePath).Ticks; }
        catch (Exception ex) when (ex is IOException || ex is ArgumentException
            || ex is NotSupportedException || ex is System.Security.SecurityException) { }
        return Key(path, stamp);
    }
    internal static string Key(string exePath, long stamp)
    {
        string path = (exePath ?? "").Trim().ToLowerInvariant() + "|" + stamp;
        uint hash = 2166136261u;
        foreach (char c in path) { hash ^= c; hash *= 16777619u; }
        return hash.ToString("x8");
    }
}

internal static class Paths
{
    public static readonly StringComparer Compare = StringComparer.OrdinalIgnoreCase;
    public static string Normalize(string p)
    {
        if (string.IsNullOrWhiteSpace(p)) return null;
        try
        {
            string full = Path.GetFullPath(p.Trim());
            string root = Path.GetPathRoot(full);
            return full.Length <= root.Length ? root : full.TrimEnd('\\', '/');
        }
        catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is IOException || ex is System.Security.SecurityException)
        { return null; }
    }

    public static string Leaf(string path)
    {
        var name = Path.GetFileName(path.TrimEnd('\\', '/'));
        return string.IsNullOrEmpty(name) ? path : name;
    }
}

internal sealed class Settings
{
    readonly string directory;
    public Settings(string dir) { directory = dir; }
    public Preferences ReadPreferences()
    {
        try {return Preferences.Parse(File.ReadAllText(Path.Combine(directory,"options.txt")));}
        catch(Exception e) when(Scanner.IsFileError(e)) {return new Preferences();}
    }
    public void SavePreferences(Preferences prefs)=>Write("options.txt",prefs.Encode());

    public string Language
    {
        get
        {
            try { return File.ReadAllText(Path.Combine(directory, "language.txt")).Trim(); }
            catch (Exception ex) when (Scanner.IsFileError(ex)) { return null; }
        }
    }

    public int CardSize
    {
        get
        {
            try
            {
                if (int.TryParse(File.ReadAllText(Path.Combine(directory, "card-size.txt")).Trim(), out int size))
                    return Math.Max(0, Math.Min(GalleryGrid.CardFactors.Length - 1, size));
            }
            catch (Exception ex) when (Scanner.IsFileError(ex)) { }
            return GalleryGrid.DefaultCardSize;
        }
    }
    public void SaveCardSize(int index) => Write("card-size.txt", index.ToString());

    public bool ShowHidden
    {
        get
        {
            try { return File.ReadAllText(Path.Combine(directory, "show-hidden.txt")).Trim() == "1"; }
            catch (Exception ex) when (Scanner.IsFileError(ex)) { return false; }
        }
    }
    public void SaveShowHidden(bool show) => Write("show-hidden.txt", show ? "1" : "0");

    public bool Details
    {
        get
        {
            try {return File.ReadAllText(Path.Combine(directory,"view-mode.txt")).Trim()=="details";}
            catch(Exception e) when(Scanner.IsFileError(e)){return false;}
        }
    }
    internal void SaveDetails(bool value)=>Write("view-mode.txt",value?"details":"cards");
    internal List<string> ReadBookmarks()
    {
        try
        {
            return File.ReadAllLines(Path.Combine(directory,"bookmarks.txt"))
                .Where(s=>s.Length>=3 && (s.StartsWith(@"\\") || (s[1]==':' && (s[2]=='\\'||s[2]=='/'))))
                .Select(Paths.Normalize).Where(p=>p!=null).Distinct(Paths.Compare).ToList();
        }
        catch(FileNotFoundException){return new List<string>();}
        catch(DirectoryNotFoundException){return new List<string>();}
    }
    internal void SaveBookmarks(IEnumerable<string> paths)=>Write("bookmarks.txt",string.Join(Environment.NewLine,paths));
    internal UiPrefs ReadUi()
    {
        try {return UiPrefs.Parse(File.ReadAllText(Path.Combine(directory,"ui-prefs.txt")));}
        catch(Exception e) when(Scanner.IsFileError(e)) {return new UiPrefs();}
    }
    internal void SaveUi(UiPrefs ui)=>Write("ui-prefs.txt",ui.Encode());
    internal TabColors ReadColors()
    {
        try {return TabColors.Parse(File.ReadAllLines(Path.Combine(directory,"tab-colors.txt")));}
        catch(Exception e) when(Scanner.IsFileError(e)) {return new TabColors();}
    }
    internal void SaveColors(TabColors colors)=>Write("tab-colors.txt",colors.Encode());
    internal AliasMap ReadAliases()
    {
        try {return AliasMap.Parse(File.ReadAllLines(Path.Combine(directory,"aliases.txt")));}
        catch(Exception e) when(Scanner.IsFileError(e)) {return new AliasMap();}
    }
    internal void SaveAliases(AliasMap aliases)=>Write("aliases.txt",aliases.Encode());
    internal List<string> ReadRecent()
    {
        try {return RecentList.Parse(File.ReadAllLines(Path.Combine(directory,"recent.txt")));}
        catch(Exception e) when(Scanner.IsFileError(e)) {return new List<string>();}
    }
    internal void SaveRecent(IEnumerable<string> paths)=>Write("recent.txt",string.Join(Environment.NewLine,paths));
    internal SessionData ReadSession()
    {
        try {return SessionData.Parse(File.ReadAllLines(Path.Combine(directory,"session.txt")));}
        catch(Exception e) when(Scanner.IsFileError(e)) {return new SessionData();}
    }
    internal void SaveSession(SessionData session)=>Write("session.txt",session.Encode());

    public List<string> ReadFolders()
    {
        var path = Path.Combine(directory, "folders.txt");
        if (!File.Exists(path)) path = Path.Combine(directory, "last-folder.txt");
        if (!File.Exists(path)) return new List<string>();
        // Never discard a saved path because a drive is offline.
        return File.ReadAllLines(path).Select(Paths.Normalize).Where(x => x != null).Distinct(Paths.Compare).ToList();
    }

    public void SaveFolders(IEnumerable<Tab> tabs) =>
        Write("folders.txt", string.Join(Environment.NewLine, tabs.Where(t => !t.Temporary).Select(t => t.Origin)));
    public void SaveLanguage(string code) => Write("language.txt", code);

    void Write(string name, string contents)
    {
        Directory.CreateDirectory(directory);
        string file = Path.Combine(directory, name);
        string tmp = file + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(tmp, contents, new UTF8Encoding(false));
            if (File.Exists(file)) File.Replace(tmp, file, null);
            else File.Move(tmp, file);
        }
        finally
        {
            // This is exclusively the scratch file of the current save operation.
            try { if (File.Exists(tmp)) File.Delete(tmp); } catch (Exception e) when (Scanner.IsFileError(e)) { }
        }
    }
}

// Keep only metadata in the history. Entries and bitmaps belong to a single scan.
internal sealed class ViewPosition
{
    public readonly string Path;
    public readonly int Index, Top;

    public ViewPosition(string path, int index, int top)
    {
        Path = path;
        Index = index;
        Top = top;
    }
}

internal sealed class TabState
{
    // All may contain multiple owners with a navigation stack. Follow the last action.
    static long sequence;
    internal readonly long Order = Interlocked.Increment(ref sequence);
    string path;
    readonly string query;
    internal void Remap(Func<string,string> map)=>path=map(path);
    readonly int sort;
    readonly int typeFilter;
    readonly ViewPosition position;

    public TabState(Tab tab)
    {
        path = tab.Current;
        query = tab.Query;
        sort = tab.Sort;
        typeFilter = tab.TypeFilter;
        position = tab.Position;
    }

    public void Restore(Tab tab)
    {
        tab.Current = path;
        tab.Query = query;
        tab.Sort = sort;
        tab.TypeFilter = typeFilter;
        tab.Position = position;
    }
}

// Each instance is the tab's stable identity. Different tabs may visit the same path.
internal sealed class Tab
{
    public string Origin;
    public string Current;
    public readonly Stack<(TabState Owner, TabState All)> History = new();
    public readonly Stack<(TabState Owner, TabState All)> Forward = new();
    public readonly List<Entry> Items = new();
    public CancellationTokenSource Job;
    public bool Scanning, Calculating, Partial, Temporary;
    public bool Slow;
    public int ScanStart;
    public string Error;
    public string Query = "";
    public int Sort;
    public int TypeFilter;
    public ViewPosition Position;
    public Tab(string path) { Current = Origin = path; }
}

internal sealed class Entry
{
    public readonly Tab Owner;
    public readonly string Path, Name, Kind;
    public readonly DateTime Changed;
    public readonly CancellationToken Lifetime;
    public bool Folder => Kind == "文件夹";
    public readonly bool Hidden;
    public Stats Info;
    public Entry(Tab owner, FileSystemInfo file, bool directory, CancellationToken lifetime)
    {
        Owner = owner;
        Lifetime = lifetime;
        Path = file.FullName;
        Name = file.Name;
        Changed = file.LastWriteTimeUtc;
        Kind = directory ? "文件夹" : Scanner.Classify(file.Extension);
        Hidden = file.Name.StartsWith(".", StringComparison.Ordinal)
            || (file.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0;
        if (!directory) Info = new Stats { Bytes = ((FileInfo)file).Length };
    }

    internal string DisplayType
    {
        get
        {
            string type=L10n.Kind(Kind);
            if(Folder)return type;
            string ext=System.IO.Path.GetExtension(Name).TrimStart('.');
            return ext.Length==0?type:ext.ToUpperInvariant()+" "+type;
        }
    }

    public string Tag(bool all)
    {
        string tag = L10n.Kind(Kind);
        if (Folder)
        {
            if (Info == null) tag += " · " + L10n.S("Calculating");
            else if (Info.Partial) tag += " · " + L10n.S("Partial");
            else tag += " · " + string.Format(L10n.S("Files"), Info.Count);
        }
        else
        {
            string ext = System.IO.Path.GetExtension(Path).TrimStart('.');
            if (ext.Length != 0) tag += " · " + ext.ToUpperInvariant();
        }
        return all ? Paths.Leaf(Owner.Origin) + " · " + tag : tag;
    }
}

internal sealed class Stats
{
    public long Bytes, Count;
    public bool Partial;

    public static string Format(long bytes)
    {
        string[] units = { "B", "KB", "MB", "GB", "TB", "PB", "EB" };
        double value = bytes;
        int i = 0;
        while (value >= 1024 && i < units.Length - 1) { value /= 1024; ++i; }
        return value.ToString(i == 0 ? "0" : "0.#") + " " + units[i];
    }
}
