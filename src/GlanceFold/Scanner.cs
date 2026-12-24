using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Threading;

namespace GlanceFold;

internal static class Scanner
{
    static readonly string[] Pictures = { ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".webp", ".avif" };
    static readonly string[] Priority = { "cover", "封面", "poster", "folder", "thumb", "thumbnail", "preview" };
    static readonly Dictionary<string, string> Types = new(Paths.Compare);
    static Scanner()
    {
        void Map(string kind, params string[] extensions)
        {
            foreach (string ext in extensions) Types[ext] = kind;
        }
        Map("图片", Pictures);
        Map("视频", ".mp4", ".mkv", ".mov", ".webm", ".avi", ".m4v", ".wmv", ".mpeg");
        Map("音频", ".mp3", ".wav", ".flac", ".m4a", ".ogg", ".aac");
        Map("文档", ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".txt", ".md");
        Map("程序", ".exe", ".bat", ".lnk", ".msi", ".cmd", ".com", ".ps1", ".vbs", ".js", ".url",
            ".scr", ".reg", ".hta", ".wsf", ".pif", ".cpl", ".msc", ".msp", ".vbe", ".jse", ".appref-ms");
    }

    public static string Classify(string ext) => Types.TryGetValue(ext, out var kind) ? kind : "其他";

    public static bool IsFileError(Exception e) => e is IOException || e is UnauthorizedAccessException ||
        e is System.Security.SecurityException || e is ArgumentException || e is NotSupportedException;

    // User toggle: show hidden items (Hidden/System attributes, dotfiles).
    // $-prefixed system folders (e.g. $Recycle.Bin) stay hidden either way.
    public static bool ShowHidden;
    static bool Visible(FileSystemInfo file)
    {
        if (file.Name.StartsWith("$", StringComparison.Ordinal)) return false;
        if (ShowHidden) return true;
        if (file.Name.StartsWith(".", StringComparison.Ordinal)) return false;
        return (file.Attributes & (FileAttributes.Hidden | FileAttributes.System)) == 0;
    }
    static bool CanDescend(FileSystemInfo file) => (file.Attributes & FileAttributes.ReparsePoint) == 0;

    // Directory enumeration does no image decoding or recursive size calculation.
    public static bool Read(Tab owner, string path, CancellationToken token, Action<List<Entry>> publish)
    {
        bool partial = false;
        var batch = new List<Entry>();
        int threshold = 48;
        foreach (var file in new DirectoryInfo(path).EnumerateFileSystemInfos())
        {
            token.ThrowIfCancellationRequested();
            try
            {
                if (!Visible(file)) continue;
                batch.Add(new Entry(owner, file, file is DirectoryInfo, token));
            }
            catch (Exception ex) when (IsFileError(ex)) { partial = true; }
            if (batch.Count >= threshold)
            {
                publish(batch);
                batch = new List<Entry>();
                threshold = 1024;
            }
        }
        if (batch.Count > 0) publish(batch);
        return partial;
    }

    // Full traversal with cancellation. Never rank an incomplete total as exact.
    public static Stats Measure(string path, CancellationToken token)
    {
        var result = new Stats();
        var stack = new Stack<DirectoryInfo>();
        stack.Push(new DirectoryInfo(path));
        while (stack.Count > 0)
        {
            token.ThrowIfCancellationRequested();
            var root = stack.Pop();
            try
            {
                if (!root.Exists || !CanDescend(root)) { result.Partial = true; continue; }
                foreach (var file in root.EnumerateFileSystemInfos())
                {
                    token.ThrowIfCancellationRequested();
                    try
                    {
                        if (!Visible(file)) continue;
                        if (file is DirectoryInfo child)
                        {
                            if (CanDescend(child)) stack.Push(child);
                            else result.Partial = true;
                        }
                        else
                        {
                            result.Bytes += ((FileInfo)file).Length;
                            result.Count++;
                        }
                    }
                    catch (Exception ex) when (IsFileError(ex)) { result.Partial = true; }
                }
            }
            catch (Exception ex) when (IsFileError(ex)) { result.Partial = true; }
        }
        return result;
    }

    public static string FindCover(string path, CancellationToken token)
    {
        try
        {
            var dir = new DirectoryInfo(path);
            if (!dir.Exists || !CanDescend(dir)) return null;
            // Named covers have priority regardless of enumeration order or folder size.
            foreach (string name in Priority)
                foreach (string ext in Pictures)
                {
                    token.ThrowIfCancellationRequested();
                    var candidate = new FileInfo(Path.Combine(path, name + ext));
                    if (candidate.Exists && Visible(candidate)) return candidate.FullName;
                }
            string first = FirstPicture(dir, 3000, token);
            if (first != null) return first;
            foreach (var child in dir.EnumerateDirectories().Take(20))
            {
                token.ThrowIfCancellationRequested();
                try
                {
                    if (!Visible(child) || !CanDescend(child)) continue;
                    first = FirstPicture(child, 500, token);
                    if (first != null) return first;
                }
                catch (Exception ex) when (IsFileError(ex)) { }
            }
        }
        catch (Exception ex) when (IsFileError(ex)) { }
        return null;
    }

    static string FirstPicture(DirectoryInfo dir, int limit, CancellationToken token)
    {
        string best = null;
        foreach (var file in dir.EnumerateFiles().Take(limit))
        {
            token.ThrowIfCancellationRequested();
            if (Classify(file.Extension) != "图片" || !Visible(file)) continue;
            if (best == null || Paths.Compare.Compare(file.FullName, best) < 0) best = file.FullName;
        }
        return best;
    }

    public static Bitmap Thumbnail(Entry item, int tw = 262, int th = 148, bool details = false)
    {
        item.Lifetime.ThrowIfCancellationRequested();
        string picture = item.Folder ? FindCover(item.Path, item.Lifetime) : item.Kind == "图片" ? item.Path : null;
        item.Lifetime.ThrowIfCancellationRequested();
        if (picture != null)
        {
            var bmp = Decode(picture, tw, th, item.Folder,details);
            if (bmp != null) return bmp;
            return ShellThumb.Get(picture, tw, th);
        }
        return item.Folder ? null : ShellThumb.Get(item.Path, tw, th);
    }

    static Bitmap Decode(string path, int tw, int th, bool folder,bool details)
    {
        Bitmap result = null;
        try
        {
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
            using var source = Image.FromStream(stream, false, false);
            // Phone photos carry EXIF orientation; cards must honour it
            // like the preview does, before any size maths.
            if (source.PropertyIdList.Contains(274))
            {
                var flags = new[] { 0, 0, 4, 2, 6, 5, 1, 7, 3 };
                int orientation = source.GetPropertyItem(274).Value[0];
                if (orientation < flags.Length) source.RotateFlip((RotateFlipType)flags[orientation]);
            }
            // Keep all edges of custom artwork and square logos. Normal photos still fill the card.
            bool named=folder && Priority.Contains(Path.GetFileNameWithoutExtension(path),Paths.Compare);
            bool square=Math.Abs(source.Width-source.Height)<=Math.Max(source.Width,source.Height)*0.10;
            bool preserve=details || named || square;
            if(preserve)
            {
                double fit=Math.Min((double)tw/source.Width,(double)th/source.Height);
                tw=Math.Max(1,(int)Math.Round(source.Width*fit));
                th=Math.Max(1,(int)Math.Round(source.Height*fit));
            }
            double scale = Math.Max((double)tw / source.Width, (double)th / source.Height);
            int w = Math.Max(1, (int)(tw / scale)), h = Math.Max(1, (int)(th / scale));
            result = new Bitmap(tw, th);
            using var g = Graphics.FromImage(result);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(source, new Rectangle(0, 0, tw, th), preserve
                ? new Rectangle(0,0,source.Width,source.Height)
                : new Rectangle((source.Width - w) / 2, (source.Height - h) / 2, w, h), GraphicsUnit.Pixel);
            return result;
        }
        catch (Exception)
        {
            result?.Dispose();
            return null; // GDI+ may report a malformed image as OutOfMemoryException.
        }
    }
}

// Folder-size cache: details list shows the last measured size at once on
// rescan while the background recount runs; entries expire after 10
// minutes so a stale total is never presented for long. Thread-safe.
internal sealed class FolderStatsCache
{
    internal const int Cap = 2000;
    static readonly TimeSpan Ttl = TimeSpan.FromMinutes(10);
    readonly object gate = new object();
    readonly Dictionary<string, (DateTime At, Stats Info)> map =
        new Dictionary<string, (DateTime, Stats)>(Paths.Compare);
    readonly Queue<string> order = new Queue<string>();

    internal Stats TryGet(string path) => TryGet(path, DateTime.UtcNow);
    internal Stats TryGet(string path, DateTime now)
    {
        if (path == null) return null;
        lock (gate)
        {
            if (!map.TryGetValue(path, out var hit)) return null;
            if (now - hit.At > Ttl) { map.Remove(path); return null; }
            return new Stats { Bytes = hit.Info.Bytes, Count = hit.Info.Count, Partial = hit.Info.Partial };
        }
    }
    internal void Set(string path, Stats info) => Set(path, info, DateTime.UtcNow);
    internal void Set(string path, Stats info, DateTime now)
    {
        if (path == null || info == null) return;
        lock (gate)
        {
            if (!map.ContainsKey(path)) order.Enqueue(path);
            map[path] = (now, new Stats { Bytes = info.Bytes, Count = info.Count, Partial = info.Partial });
            while (map.Count > Cap && order.Count > 0) map.Remove(order.Dequeue());
        }
    }
    internal int Count { get { lock (gate) return map.Count; } }
}
