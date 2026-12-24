using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using GlanceFold;
using Tab = GlanceFold.Tab;

internal static partial class GalleryTests
{
    static void SessionTests()
    {
        // Roundtrip: tabs, sub-path, sort, filter, active, details view.
        var data = new SessionData { Active = 1, Details = true };
        data.Tabs.Add(new SessionTab { Origin = @"F:\", Current = @"F:\Games", Sort = 4, TypeFilter = 2 });
        data.Tabs.Add(new SessionTab { Origin = @"G:\Photos", Current = @"G:\Photos", Sort = 0, TypeFilter = 0 });
        var back = SessionData.Parse(data.Encode().Split('\n'));
        Check(back.Tabs.Count == 2 && back.Active == 1 && back.Details
            && back.Tabs[0].Origin == @"F:\" && back.Tabs[0].Current == @"F:\Games"
            && back.Tabs[0].Sort == 4 && back.Tabs[0].TypeFilter == 2,
            "session roundtrip");

        // Corrupt lines skipped individually; values clamped; dup origins dropped.
        var messy = SessionData.Parse(new[]
        {
            "1\t9\t0",
            "garbage",
            @"C:\A" + "\t" + @"C:\A\B" + "\t99\t-3",
            @"c:\a" + "\t" + @"c:\a" + "\t0\t0",
            @"\\nas\share" + "\t" + @"\\nas\share\pics" + "\t2\t5",
            "only\ttwo"
        });
        Check(messy.Tabs.Count == 2 && messy.Active == 1
            && messy.Tabs[0].Sort == 8 && messy.Tabs[0].TypeFilter == 0
            && messy.Tabs[1].TypeFilter == 5,
            "session corrupt lines skipped and clamped");
        Check(SessionData.Parse(new[] { "junk" }).Tabs.Count == 0
            && SessionData.Parse(null).Tabs.Count == 0, "bad session means no session");

        // Capture excludes temporary tabs; active temp restores to All (-1).
        var keep = new Tab(@"C:\Keep") { Current = @"C:\Keep\Sub", Sort = 2, TypeFilter = 3 };
        var tempTab = new Tab(@"C:\Temp") { Temporary = true };
        var captured = SessionData.Capture(new[] { keep, tempTab }, tempTab, false);
        Check(captured.Tabs.Count == 1 && captured.Active == -1
            && captured.Tabs[0].Current == @"C:\Keep\Sub", "session capture excludes temporary");
        Check(SessionData.Capture(new[] { keep, tempTab }, keep, true).Active == 0,
            "session capture active index");

        // UiPrefs v1 file still parses, restore defaults on; v2 roundtrips off.
        Check(UiPrefs.Parse("1,0,0,0,0,0,0,0").RestoreSession, "ui prefs v1 restore defaults on");
        var ui = new UiPrefs { RestoreSession = false };
        Check(!UiPrefs.Parse(ui.Encode()).RestoreSession, "ui prefs v2 restore off roundtrip");
        // Close-to-tray (v1.12.0): unset/old files default to tray; a stored
        // 0 (explicit exit) is preserved; v4 roundtrips; a truncated
        // 11-field file falls back to defaults instead of half-applying.
        Check(new UiPrefs().CloseToTray, "close defaults to tray for new installs");
        Check(UiPrefs.Parse("3,0,0,0,0,0,0,0,1,0").CloseToTray, "ui prefs v3 close defaults to tray");
        Check(!UiPrefs.Parse("5,0,0,0,0,0,0,0,1,0,0,0,0").CloseToTray, "stored exit choice preserved");
        var tray = new UiPrefs { CloseToTray = true, TrayHintShown = true };
        var trayBack = UiPrefs.Parse(tray.Encode());
        Check(trayBack.CloseToTray && trayBack.TrayHintShown, "ui prefs v4 tray roundtrip");
        Check(UiPrefs.Parse("4,0,0,0,0,0,0,0,1,0,1").CloseToTray, "ui prefs truncated tray fields fall back to tray default");
        Check(UiPrefs.Parse("4,0,0,0,0,0,0,0,1,0,1,1").Hotkey == 0, "hotkey defaults off for old prefs");
        var hk = new UiPrefs { Hotkey = HotkeyName.Pack(2|1, 'G') };
        Check(UiPrefs.Parse(hk.Encode()).Hotkey == hk.Hotkey
            && HotkeyName.Format(hk.Hotkey) == "Ctrl+Alt+G", "hotkey capture roundtrip");
        Check(HotkeyName.Valid(HotkeyName.Pack(0, 0x77)) && HotkeyName.Format(0x77) == "F8"
            && !HotkeyName.Valid(HotkeyName.Pack(0, 'A'))
            && !HotkeyName.Valid(HotkeyName.Pack(4, 'A'))
            && HotkeyName.Valid(HotkeyName.Pack(4, 0x77)), "hotkey validation rules");
        Check(new UiPrefs().Hotkey == 0, "hotkey unset by default");
        Check(SingleInstance.Key(@"C:\Apps\GlanceFold.exe") == SingleInstance.Key(@"c:\apps\glancefold.exe")
            && SingleInstance.Key(@"C:\Apps\GlanceFold.exe") != SingleInstance.Key(@"D:\Apps\GlanceFold.exe")
            && SingleInstance.Key(@"C:\Apps\GlanceFold.exe", 100) != SingleInstance.Key(@"C:\Apps\GlanceFold.exe", 200),
            "single-instance key is per exe copy and build stamp");

        // Settings persistence + startup restore precedence over folders.txt.
        string root = Folder("session-root"), sub = Folder(@"session-root\Sub"), other = Folder("session-other");
        File.WriteAllText(Path.Combine(sub, "a.txt"), "a");
        File.WriteAllText(Path.Combine(sub, "b.txt"), "b");
        var settings = new Settings(Folder("session-settings"));
        settings.SaveLanguage("zh");
        settings.SaveFolders(new[] { new Tab(other) });
        var saved = new SessionData { Active = 0, Details = true };
        saved.Tabs.Add(new SessionTab { Origin = root, Current = sub, Sort = 4, TypeFilter = 2 });
        saved.Tabs.Add(new SessionTab { Origin = @"Z:\Offline", Current = @"Z:\Offline", Sort = 0, TypeFilter = 0 });
        settings.SaveSession(saved);
        Check(settings.ReadSession().Tabs.Count == 2, "session persisted atomically");

        using var panel = new Panel { Size = new System.Drawing.Size(4000, 2400) };
        var form = new MainForm(settings, null, 1f) { TopLevel = false };
        panel.Controls.Add(form);
        form.ClientSize = new System.Drawing.Size(UI.Px(1240), UI.Px(780));
        form.Visible = true;
        Pump(320);
        Check(form.Tabs.Count == 2 && form.Active.Origin == root && form.Active.Current == sub
            && form.Active.Sort == 4 && form.Active.TypeFilter == 2 && form.Grid.Details,
            "startup restores session over folders.txt");
        Check(form.Tabs.Any(t => t.Origin == @"Z:\Offline"), "offline session tab retained");
        WaitFor(form);

        // Copy path: multi-select joins with newlines.
        form.SetFilter(0); // The restored image filter excludes both text files.
        WaitFor(form);
        form.Grid.MarkAll();
        string clip = null;
        form.WritePathText = value => clip = value;
        form.CopyPaths();
        Check(clip.Split('\n').Length == 2 && clip.Contains("a.txt") && clip.Contains("b.txt"),
            "copy paths multi-select multi-line");
        form.Dispose();

        // Disabled restore: session ignored, folders.txt used.
        var off = new Settings(Folder("session-off"));
        off.SaveLanguage("zh");
        off.SaveUi(new UiPrefs { RestoreSession = false });
        off.SaveFolders(new[] { new Tab(other) });
        off.SaveSession(saved);
        var form2 = new MainForm(off, null, 1f) { TopLevel = false };
        panel.Controls.Add(form2);
        form2.ClientSize = new System.Drawing.Size(UI.Px(1240), UI.Px(780));
        form2.Visible = true;
        Pump(320);
        Check(form2.Tabs.Count == 1 && form2.Tabs[0].Origin == other,
            "restore disabled falls back to folders.txt");
        WaitFor(form2);
        form2.Dispose();
    }
}
