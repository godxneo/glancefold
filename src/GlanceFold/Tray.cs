using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace GlanceFold;

// Close-to-tray (v1.12.0; default, exit selectable in settings). Logic only:
// the tray uses the existing app icon and a plain system menu, no drawing.
// While hidden, tab scans are cancelled (items kept) and thumbnail prefetch
// is paused; both resume on show. Session is saved on hide and on exit.
internal sealed partial class MainForm
{
    NotifyIcon tray;
    ContextMenuStrip trayMenu;
    ToolStripMenuItem trayRecent;
    bool hotkeyRegistered;
    int registeredHotkey;
    const int HotkeyId = 0x4746, WmHotkey = 0x0312;
    [DllImport("user32.dll", SetLastError = true)]
    static extern bool RegisterHotKey(IntPtr hwnd, int id, int mods, int vk);
    [DllImport("user32.dll")]
    static extern bool UnregisterHotKey(IntPtr hwnd, int id);
    bool exitRequested, trayHidden;
    FormWindowState preHideState = FormWindowState.Normal;
    readonly HashSet<Tab> pausedTabs = new HashSet<Tab>();

    internal bool TrayHidden => trayHidden;

    void EnsureTray()
    {
        if (tray != null) { RefreshTrayText(); return; }
        trayMenu = new ContextMenuStrip();
        var open = new ToolStripMenuItem();
        open.Click += (_, _) => RestoreFromTray();
        var exit = new ToolStripMenuItem();
        exit.Click += (_, _) => ExitFromTray();
        trayRecent = new ToolStripMenuItem();
        trayMenu.Items.Add(open);
        trayMenu.Items.Add(trayRecent);
        trayMenu.Items.Add(new ToolStripSeparator());
        trayMenu.Items.Add(exit);
        trayMenu.Opening += (_, _) => FillRecentMenu(trayRecent);
        tray = new NotifyIcon
        {
            Icon = Icon ?? SystemIcons.Application,
            ContextMenuStrip = trayMenu,
            Visible = false
        };
        tray.DoubleClick += (_, _) => RestoreFromTray();
        tray.BalloonTipClicked += (_, _) => RestoreFromTray();
        RefreshTrayText();
    }

    void RefreshTrayText()
    {
        if (tray == null) return;
        tray.Text = "GlanceFold";
        trayMenu.Items[0].Text = W.Get("trayOpen");
        trayRecent.Text = W.Get("recent");
        trayMenu.Items[3].Text = W.Get("closeExit");
    }

    internal void HideToTray()
    {
        if (stopped || trayHidden) return;
        SaveSession();
        preHideState = WindowState == FormWindowState.Minimized
            ? FormWindowState.Normal : WindowState;
        // Pause work: cancel scans/statistics, keep items already read.
        pausedTabs.Clear();
        foreach (var tab in Tabs)
        {
            if (tab.Job == null && !tab.Scanning && !tab.Calculating) continue;
            pausedTabs.Add(tab);
            var job = tab.Job;
            tab.Job = null;
            job?.Cancel();
            job?.Dispose();
            tab.Scanning = tab.Calculating = false;
            tab.Slow = false;
        }
        Grid.SetBackgroundPaused(true);
        searchTimer.Stop();
        renderTimer.Stop();
        EnsureTray();
        tray.Visible = true;
        trayHidden = true;
        Hide();
        if (!Ui.TrayHintShown)
        {
            Ui.TrayHintShown = true;
            // Persist silently: a write-warning dialog must not pop up
            // over the desktop while the window is hidden in the tray.
            try { store.SaveUi(Ui); } catch (Exception) { }
            try { tray.ShowBalloonTip(3000, "GlanceFold", W.Get("trayHint"), ToolTipIcon.Info); }
            catch (Exception) { /* balloon is a hint, never fatal */ }
        }
    }

    // Also used by the duplicate-launch guard: a second copy of this exe
    // signals us instead of opening another window.
    internal void RestoreFromTray(string openPath = null)
    {
        if (stopped || IsDisposed) return;
        bool wasHidden = trayHidden;
        trayHidden = false;
        if (tray != null) tray.Visible = false;
        if (!Visible) Show();
        if (WindowState == FormWindowState.Minimized) WindowState = preHideState;
        Activate();
        BringToFront();
        Grid.SetBackgroundPaused(false);
        if (wasHidden)
        {
            foreach (var tab in pausedTabs)
                if (Tabs.Contains(tab)) Scan(tab);
            pausedTabs.Clear();
            Render(Grid.Offset, true, Grid.CapturePosition(), true);
        }
        if (openPath != null) AddPaths(new[] { openPath });
        Grid.Focus();
    }

    void ExitFromTray()
    {
        exitRequested = true;
        if (busy)
        {
            // Surface the busy message instead of refusing invisibly;
            // FormClosing clears exitRequested when it cancels.
            RestoreFromTray();
        }
        Close();
    }

    void DisposeTray()
    {
        if (hotkeyRegistered && IsHandleCreated) UnregisterHotKey(Handle, HotkeyId);
        hotkeyRegistered = false; registeredHotkey = 0;
        if (tray != null) { tray.Visible = false; tray.Dispose(); tray = null; }
        trayMenu?.Dispose();
        trayMenu = null;
    }

    // Global hotkey show/hide. Registration is the conflict test: Windows
    // refuses a combo another app already owns. Returns false on conflict
    // (previous registration is restored in that case).
    internal bool TryApplyHotkey(int packed)
    {
        if (!IsHandleCreated) return packed == 0 || HotkeyName.Valid(packed);
        if (hotkeyRegistered && registeredHotkey == packed) return true;
        int previous = hotkeyRegistered ? registeredHotkey : 0;
        if (hotkeyRegistered) { UnregisterHotKey(Handle, HotkeyId); hotkeyRegistered = false; registeredHotkey = 0; }
        if (packed == 0) return true;
        if (RegisterHotKey(Handle, HotkeyId, packed >> 16, packed & 0xFFFF))
        { hotkeyRegistered = true; registeredHotkey = packed; return true; }
        if (previous != 0 && RegisterHotKey(Handle, HotkeyId, previous >> 16, previous & 0xFFFF))
        { hotkeyRegistered = true; registeredHotkey = previous; }
        return false;
    }

    internal void RegisterConfiguredHotkey(bool warn)
    {
        if (Ui.Hotkey == 0 || !IsHandleCreated) return;
        if (!TryApplyHotkey(Ui.Hotkey) && warn)
            Tell(string.Format(W.Get("hotkeyConflict"), HotkeyName.Format(Ui.Hotkey)));
    }

    void ToggleFromHotkey()
    {
        if (stopped || IsDisposed) return;
        if (trayHidden || !Visible || WindowState == FormWindowState.Minimized)
        { RestoreFromTray(); return; }
        if (busy) { Tell(W.Get("busy")); return; }
        if (Application.OpenForms.Count > 1) return; // modal dialog open
        HideToTray();
    }

    protected override void WndProc(ref Message m)
    {
        // Owner-drawn shell submenus (e.g. native "Open with") need these
        // forwarded to IContextMenu2/3 while the native menu is showing.
        if (ShellMenu.HandleMessage(ref m)) return;
        if (m.Msg == WmHotkey && m.WParam.ToInt32() == HotkeyId)
        { ToggleFromHotkey(); return; }
        base.WndProc(ref m);
    }
}
