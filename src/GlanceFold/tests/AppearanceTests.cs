using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using GlanceFold;

internal static partial class GalleryTests
{
    // v1.11.0: column model (A01-A03), bookmark bar modes (A05),
    // tab colours (A06-A08) and tolerant settings parsing (A09).
    static void AppearanceTests()
    {
        var ui = UiPrefs.Parse("1,2,1,1,480,0,9999,10");
        Check(ui.BookmarkBar == 2 && ui.LastVisible == 1 && ui.Compact, "ui prefs parse");
        Check(ui.Cols[0] == 480 && ui.Cols[1] == 0 && ui.Cols[2] == UiPrefs.ColMax[2]
            && ui.Cols[3] == UiPrefs.ColMin[3], "column widths clamped");
        Check(UiPrefs.Parse("garbage").BookmarkBar == 0, "bad ui prefs fall back to defaults");
        Check(UiPrefs.Parse(ui.Encode()).Cols.SequenceEqual(ui.Cols), "ui prefs roundtrip");
        var bg = new UiPrefs { BgArgb = unchecked((int)0xFFEEF4FB) };
        Check(UiPrefs.Parse(bg.Encode()).BgArgb == bg.BgArgb, "background colour roundtrip");
        Check(UiPrefs.Parse("2,0,0,0,0,0,0,0,1").BgArgb == 0, "v2 prefs migrate, background default");
        var black = new UiPrefs { BgArgb = Color.Black.ToArgb() };
        Check(black.BgArgb == unchecked((int)0xFF000000) && black.BgArgb != 0,
            "pure black background is not the default sentinel");
        Check(UiPrefs.Parse(black.Encode()).BgArgb == black.BgArgb,
            "pure black background roundtrips");
        Check(black.Background.ToArgb() == Color.Black.ToArgb(),
            "pure black background applied exactly, not lightened");
        Check(UiPrefs.Parse("5,0,0,0,0,0,0,0,1,-16777216,0,0,0").Background.ToArgb()
            == Color.Black.ToArgb(), "stored pure black reloads black after restart");
        Check(UiPrefs.NormalizeBg(0) == 0
            && UiPrefs.NormalizeBg(0x00000000) == 0
            && UiPrefs.Parse(new UiPrefs { BgArgb = 0x00112233 }.Encode()).BgArgb
                == unchecked((int)0xFF112233),
            "background alpha forced opaque on save/load");
        Check(UiPrefs.Opaque(Color.White).ToArgb() == Color.White.ToArgb(), "light background unchanged");
        Check(UiPrefs.IsDark(Color.Black) && !UiPrefs.IsDark(Color.White), "dark background detection");
        UI.SetPage(Color.Black);
        Check(UI.PageInk.R > 200 && UI.PageMuted.R > 140, "page text flips light on black");
        UI.SetPage(Color.White);
        Check(UI.PageInk == UI.Ink && UI.PageMuted == UI.Muted, "page text dark on white");

        var colors = TabColors.Parse(new[]
        {
            "FF2F6FDE\tC:\\Photos", "not-a-record", "ZZZZZZZZ\tC:\\Bad", "FF000000\tD:\\Games"
        });
        Check(colors.Count == 2, "bad colour records skipped individually");
        Check(colors.For(@"c:\photos")?.ToArgb() == unchecked((int)0xFF2F6FDE),
            "colour lookup is case-insensitive");
        colors.Remap(p => p.StartsWith(@"C:\Photos", StringComparison.OrdinalIgnoreCase)
            ? @"C:\Pictures" + p.Substring(9) : p);
        Check(colors.For(@"C:\Pictures") != null && colors.For(@"C:\Photos") == null,
            "colour follows renamed folder");
        Check(TabColors.Parse(colors.Encode().Split('\n')).Count == 2, "colours roundtrip");
        Check(colors.For(@"D:\Games")?.ToArgb() == Color.Black.ToArgb()
            && colors.Encode().Contains("FF000000"), "pure black tab colour stored exactly");
        var aliases = AliasMap.Parse(new[] { "照片\tC:\\Photos", "bad", " \tC:\\X" });
        Check(aliases.Count == 1 && aliases.For(@"c:\photos") == "照片", "alias parse skips bad records");
        aliases.Set(@"C:\Photos", "  我的照片\t ");
        Check(aliases.For(@"C:\Photos") == "我的照片", "alias cleaned");
        aliases.Remap(p => p.Replace("Photos", "Pictures"));
        Check(aliases.For(@"C:\Pictures") == "我的照片"
            && AliasMap.Parse(aliases.Encode().Split('\n')).Count == 1, "alias follows rename and roundtrips");
        aliases.Set(@"C:\Pictures", "");
        Check(aliases.Count == 0, "empty alias clears");
        var recent = RecentList.Touch(new[] { @"C:\A", @"C:\B" }, @"c:\b");
        Check(recent.Count == 2 && recent[0] == @"c:\b", "recent moves to front deduped");
        var many = RecentList.Parse(Enumerable.Range(0, 30).Select(i => @"C:\R" + i));
        Check(many.Count == RecentList.Cap, "recent capped");
        var cache = new FolderStatsCache();
        var now = DateTime.UtcNow;
        cache.Set(@"C:\Big", new Stats { Bytes = 123, Count = 4, Partial = true }, now);
        Check(cache.TryGet(@"c:\big", now.AddMinutes(5)).Bytes == 123, "folder size cache hit");
        Check(cache.TryGet(@"C:\Big", now.AddMinutes(11)) == null, "folder size cache expires");
        var tint = TabColors.Tint(Color.Black);
        Check(tint.R > 200 && tint.G > 200, "black accent tints light, text stays readable");

        float scale = UI.Scale;
        try
        {
            UI.Scale = 1f;
            Array.Clear(DetailHeader.Manual, 0, 4);
            DetailHeader.AutoName = 400;
            int wide = 1440;
            Check(DetailHeader.Edge(1, wide) == 400, "auto name column is compact on wide windows");
            Check(DetailHeader.Edge(4, wide) == 400 + 106 + 168 + 150,
                "columns end early, spare space stays right");
            DetailHeader.Manual[0] = 600;
            Check(DetailHeader.Edge(1, wide) == 600, "manual width wins over automatic");
            int narrow = 700;
            Check(DetailHeader.Edge(4, narrow) <= narrow, "narrow window compresses columns");
            Check(DetailHeader.Edge(1, narrow) >= UiPrefs.ColMin[0] - 1
                || DetailHeader.Edge(4, narrow) <= narrow, "compression keeps name usable");
            Array.Clear(DetailHeader.Manual, 0, 4);
            Check(DetailHeader.Edge(1, wide) == 400, "restore automatic widths");
            // Large tiers: name floor follows the thumbnail name-start, and
            // an ultra-narrow window keeps the floor (wrap width) by
            // squeezing size/time/type below their minimums instead.
            int oldPad = DetailHeader.NamePad;
            try
            {
                DetailHeader.AutoName = 320;
                DetailHeader.NamePad = 224; // large: 30+180+14
                Check(DetailHeader.NameFloorLogical == 302
                    && DetailHeader.Edge(1, 633) >= 302 && DetailHeader.Edge(4, 633) <= 633,
                    "large tier name floor in narrow window");
                DetailHeader.NamePad = 264; // extra large: 30+220+14
                Check(DetailHeader.NameFloorLogical == 342
                    && DetailHeader.Edge(1, 633) - DetailHeader.NamePad >= 72
                    && DetailHeader.Edge(4, 633) <= 633,
                    "extra-large tier keeps name wrap width in narrow window");
                DetailHeader.Manual[0] = 220; // stored narrow width, display floors only
                Check(DetailHeader.Edge(1, 1440) == 342 && DetailHeader.Manual[0] == 220,
                    "manual name width floored for display, stored value untouched");
                Array.Clear(DetailHeader.Manual, 0, 4);
                DetailHeader.NamePad = 124; // medium tier unchanged
                Check(DetailHeader.NameFloorLogical == UiPrefs.ColMin[0],
                    "medium tier name floor unchanged");
            }
            finally { DetailHeader.NamePad = oldPad; DetailHeader.AutoName = 440; }
        }
        finally { UI.Scale = scale; }

        // Details thumbnail tiers: only large/extra-large grew.
        Check(GalleryGrid.DetailThumbW.SequenceEqual(new[] { 40, 58, 80, 180, 220 })
            && GalleryGrid.DetailThumbH.SequenceEqual(new[] { 24, 36, 50, 120, 140 }),
            "details thumbnail tiers");
        using (var grid = new GalleryGrid())
        {
            grid.ChangeView(true, null);
            grid.SetCardSize(3);
            Check(grid.ThumbW == UI.Px(180) && grid.ThumbH == UI.Px(120)
                && grid.ListHeight == UI.Px(132), "large details row height");
            grid.SetCardSize(4);
            Check(grid.ThumbW == UI.Px(220) && grid.ThumbH == UI.Px(140)
                && grid.ListHeight == UI.Px(152), "extra-large details row height");
            grid.Compact = true;
            Check(grid.ListHeight == UI.Px(146), "compact extra-large row height");
            grid.SetCardSize(2);
            Check(grid.ThumbW == UI.Px(80) && grid.ListHeight == UI.Px(50),
                "medium details tier unchanged");
        }

        // Bookmark reorder (pure): insertion index is pre-removal position.
        var marks = new[] { @"C:\A", @"C:\B", @"C:\C", @"C:\D" };
        Check(MainForm.ReorderedBookmarks(marks, @"C:\A", 3)
            .SequenceEqual(new[] { @"C:\B", @"C:\C", @"C:\A", @"C:\D" }), "bookmark drag forward");
        Check(MainForm.ReorderedBookmarks(marks, @"c:\d", 0)
            .SequenceEqual(new[] { @"C:\D", @"C:\A", @"C:\B", @"C:\C" }), "bookmark drag to front, case-insensitive");
        Check(MainForm.ReorderedBookmarks(marks, @"C:\B", 1) == null
            && MainForm.ReorderedBookmarks(marks, @"C:\B", 2) == null
            && MainForm.ReorderedBookmarks(marks, @"C:\Z", 0) == null
            && MainForm.ReorderedBookmarks(new string[0], @"C:\A", 0) == null,
            "bookmark reorder no-ops");
        Check(MainForm.ReorderedBookmarks(marks, @"C:\A", 99)
            .SequenceEqual(new[] { @"C:\B", @"C:\C", @"C:\D", @"C:\A" })
            && MainForm.ReorderedBookmarks(marks, @"C:\D", -5)[0] == @"C:\D",
            "bookmark reorder index clamped");

        using (var header = new DetailHeader())
        {
            header.UpdateSort(0, true);
            Check(header.Buttons[0].AccessibleName.Length > 0
                && !header.Buttons[0].Font.Underline && !header.Buttons[0].Font.Bold
                && header.Buttons[0].BackColor != System.Drawing.Color.FromArgb(255,232,222),
                "clean header: small gray arrow, no underline or pink tint");
            header.UpdateSort(2, true);
            Check(header.Buttons[1].AccessibleName.Length > 0, "sort column moves to size");
        }
        // Type filter: kinds, counts, all-fallback for programs/other.
        string dir = Folder("FilterKinds");
        var owner = new Tab(dir);
        Entry Make(string name, bool folder = false)
        {
            string path = Path.Combine(dir, name);
            if (folder) Directory.CreateDirectory(path); else File.WriteAllText(path, "x");
            FileSystemInfo info = folder ? (FileSystemInfo)new DirectoryInfo(path) : new FileInfo(path);
            return new Entry(owner, info, folder, CancellationToken.None);
        }
        var entries = new[]
        {
            Make("sub", true), Make("a.png"), Make("b.JPG"), Make("c.mp4"),
            Make("d.mp3"), Make("e.pdf"), Make("f.exe"), Make("g.xyz")
        };
        var counts = TypeFilters.Counts(entries);
        Check(counts.SequenceEqual(new[] { 8, 1, 2, 1, 1, 1 }), "type filter counts");
        Check(entries.Count(e => TypeFilters.Matches(e, 2)) == 2
            && entries.Single(e => TypeFilters.Matches(e, 5)).Name == "e.pdf",
            "type filter matches images and documents");
        Check(entries.All(e => TypeFilters.Matches(e, 0))
            && !TypeFilters.Matches(entries[6], 1) && !TypeFilters.Matches(entries[7], 3),
            "programs/other only under all");
        var stateTab = new Tab(dir) { TypeFilter = 4 };
        var saved = new TabState(stateTab);
        stateTab.TypeFilter = 0;
        saved.Restore(stateTab);
        Check(stateTab.TypeFilter == 4, "type filter preserved in tab history state");

        // Shell thumbnail orientation: GetDIBits delivers top-down rows;
        // ConvertRows keeps that order and flips bottom-up buffers.
        Check(ShellThumb.SourceRow(0,3,true)==0&&ShellThumb.SourceRow(2,3,true)==2
            &&ShellThumb.SourceRow(0,3,false)==2&&ShellThumb.SourceRow(2,3,false)==0,
            "thumbnail source row by orientation");
        // 1x2 BGRA: top pixel red, bottom blue (premultiplied, opaque).
        var topDownSrc=new byte[]{0,0,255,255, 255,0,0,255};
        var kept=ShellThumb.ConvertRows(topDownSrc,4,1,2,true,4);
        Check(kept[2]==255&&kept[4]==255&&kept[6]==0,"top-down thumbnail not flipped");
        var bottomUpSrc=new byte[]{255,0,0,255, 0,0,255,255};
        var flipped=ShellThumb.ConvertRows(bottomUpSrc,4,1,2,false,4);
        Check(flipped[2]==255&&flipped[4]==255&&flipped[6]==0,"bottom-up thumbnail flipped upright");
        // Padded source/destination strides are honoured.
        var padded=new byte[]{0,0,255,255,9,9,9,9, 255,0,0,255,9,9,9,9};
        var unpadded=ShellThumb.ConvertRows(padded,8,1,2,true,8);
        Check(unpadded[2]==255&&unpadded[8]==255&&unpadded[10]==0,"thumbnail strides honoured");
        // Uniform zero alpha (RGBX frames) becomes opaque; real
        // premultiplied alpha is un-premultiplied.
        var rgbx=ShellThumb.ConvertRows(new byte[]{10,20,30,0},4,1,1,true,4);
        Check(rgbx[3]==255&&rgbx[2]==30,"zero-alpha thumbnail treated opaque");
        var premul=ShellThumb.ConvertRows(new byte[]{0,0,128,128},4,1,1,true,4);
        Check(premul[3]==128&&premul[2]==255,"premultiplied alpha restored");
        // Per-source orientation split: opaque media (uniform 255 or
        // uniform 0 alpha) bypasses the DIB copy via FromHbitmap;
        // mixed/partial alpha (icons, transparent media) keeps it.
        Check(ShellThumb.IsOpaque(new byte[]{0,0,0,255,9,9,9,255},8,2,1)
            &&ShellThumb.IsOpaque(new byte[]{0,0,0,0,9,9,9,0},8,2,1),
            "uniform alpha thumbnail classified opaque");
        Check(!ShellThumb.IsOpaque(new byte[]{0,0,0,0,9,9,9,255},8,2,1)
            &&!ShellThumb.IsOpaque(new byte[]{0,0,0,128,9,9,9,128},8,2,1),
            "mixed or partial alpha thumbnail keeps alpha copy");
        // Within the alpha copy, square icons keep row order and
        // non-square transparent media flips back upright.
        Check(ShellThumb.CopyKeepsRowOrder(48,48)
            &&!ShellThumb.CopyKeepsRowOrder(262,148)
            &&!ShellThumb.CopyKeepsRowOrder(148,262),
            "square icon keeps rows, non-square media flips");

    }
}
