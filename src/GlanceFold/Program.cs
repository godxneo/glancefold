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
[assembly: AssemblyVersion("1.7.0.0")]
[assembly: AssemblyFileVersion("1.7.0.0")]
[assembly: AssemblyInformationalVersion("1.7.0")]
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
        var store = new Settings(settingsDir);
        string start = args.Length > 0 ? Paths.Normalize(args[0]) : null;
        using var form = new MainForm(store, start);
        Application.Run(form);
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
    public string Language
    {
        get
        {
            try { return File.ReadAllText(Path.Combine(directory, "language.txt")).Trim(); }
            catch (Exception ex) when (Scanner.IsFileError(ex)) { return null; }
        }
    }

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

// Each instance is the tab's stable identity. Different tabs may visit the same path.
internal sealed class Tab
{
    public readonly string Origin;
    public string Current;
    public readonly Stack<string> History = new();
    public readonly List<Entry> Items = new();
    public CancellationTokenSource Job;
    public bool Scanning, Calculating, Partial, Temporary;
    public string Error;
    public string Query = "";
    public int Sort, Scroll;
    public Tab(string path) { Current = Origin = path; }
}

internal sealed class Entry
{
    public readonly Tab Owner;
    public readonly string Path, Name, Kind;
    public readonly DateTime Changed;
    public readonly CancellationToken Lifetime;
    public bool Folder => Kind == "文件夹";
    public Stats Info;
    public Entry(Tab owner, FileSystemInfo file, bool directory, CancellationToken lifetime)
    {
        Owner = owner;
        Lifetime = lifetime;
        Path = file.FullName;
        Name = file.Name;
        Changed = file.LastWriteTimeUtc;
        Kind = directory ? "文件夹" : Scanner.Classify(file.Extension);
        if (!directory) Info = new Stats { Bytes = ((FileInfo)file).Length };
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
