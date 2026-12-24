using System;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace GlanceFold;

// Native Explorer shortcut menu for files/folders, via the shell's own
// IContextMenu (the same object Explorer builds its menu from, including
// the real "Open with" submenu with icons and every registered shell
// extension). This replaces the hand-rolled registry Open With list.
//
// Notes for maintainers:
// - All COM interfaces are declared flat (base methods repeated in vtable
//   order) so slot numbers never depend on interop inheritance rules.
// - WM_INITMENUPOPUP / WM_DRAWITEM / WM_MEASUREITEM / WM_MENUCHAR must be
//   forwarded to IContextMenu2/3 while the menu is up, or owner-drawn
//   submenus such as "Open with" stay empty. MainForm.WndProc forwards
//   through HandleMessage below.
// - On Windows 11 third-party hosts get the classic full menu (the same
//   content as Explorer's "Show more options"); the compact Win11 menu
//   with the icon row is Explorer-only and not exposed to other apps.
// - CMF_CANRENAME is deliberately not passed: this host has no in-place
//   rename editor for the shell, so the shell omits Rename and the caller
//   appends the app's own rename command instead.
internal sealed class ShellMenuResult
{
    internal bool Shown;          // false = failed before display, caller may fall back
    internal int Custom = -1;     // index into the caller's custom titles, -1 = none
    internal string Verb;         // canonical verb invoked, if the shell reported one
    internal bool Invoked;        // a shell command was chosen (verb may be unknown)
}

internal static class ShellMenu
{
    const int CustomFirst = 0x8000;   // shell commands live in 1..0x7FFF
    const uint CmfItemMenu = 0x80, CmfExtendedVerbs = 0x100;
    const uint TpmReturnCmd = 0x100, TpmRightButton = 0x2;
    const uint MfString = 0, MfSeparator = 0x800;
    const int WmNull = 0, WmInitMenuPopup = 0x117, WmMeasureItem = 0x2C,
        WmDrawItem = 0x2B, WmMenuChar = 0x120;

    static IContextMenu2 active2;
    static IContextMenu3 active3;
    static bool showing;
    static int warmState; // 0 = not started, 1 = warming/warmed (once per run)

    // Called from MainForm.WndProc. Returns true when the shell handled it.
    internal static bool HandleMessage(ref Message m)
    {
        if (active2 == null && active3 == null) return false;
        try
        {
            if (m.Msg == WmMenuChar && active3 != null)
            {
                if (active3.HandleMenuMsg2((uint)m.Msg, m.WParam, m.LParam, out IntPtr result) < 0)
                    return false;
                m.Result = result;
                return true;
            }
            bool menuMessage = m.Msg == WmInitMenuPopup ||
                ((m.Msg == WmDrawItem || m.Msg == WmMeasureItem) && m.WParam == IntPtr.Zero);
            if (!menuMessage) return false;
            int hr = active3 != null
                ? active3.HandleMenuMsg((uint)m.Msg, m.WParam, m.LParam)
                : active2.HandleMenuMsg((uint)m.Msg, m.WParam, m.LParam);
            return hr >= 0;
        }
        catch (Exception) { return false; } // a broken extension must not take the app down
    }

    // One built native menu plus every COM/PIDL/HMENU resource it owns.
    // Dispose runs on the thread that built it (UI thread for Show, the
    // warmup STA thread for WarmUp) so RCWs are released in-apartment.
    sealed class BuiltMenu : IDisposable
    {
        internal IShellFolder Desktop, Folder;
        internal IContextMenu Menu;
        internal IContextMenu2 Menu2;
        internal IContextMenu3 Menu3;
        internal IntPtr HMenu;
        internal IntPtr[] Children = Array.Empty<IntPtr>();
        internal string Parent;

        public void Dispose()
        {
            if (HMenu != IntPtr.Zero) { DestroyMenu(HMenu); HMenu = IntPtr.Zero; }
            foreach (IntPtr pidl in Children)
                if (pidl != IntPtr.Zero) Marshal.FreeCoTaskMem(pidl);
            Children = Array.Empty<IntPtr>();
            if (Menu3 != null) { Marshal.ReleaseComObject(Menu3); Menu3 = null; }
            if (Menu2 != null) { Marshal.ReleaseComObject(Menu2); Menu2 = null; }
            if (Menu != null) { Marshal.ReleaseComObject(Menu); Menu = null; }
            if (Folder != null && Folder != Desktop) Marshal.ReleaseComObject(Folder);
            Folder = null;
            if (Desktop != null) { Marshal.ReleaseComObject(Desktop); Desktop = null; }
        }
    }

    // Build (QueryContextMenu) the native menu for same-parent paths.
    // Returns null on any failure, having released everything it took.
    static BuiltMenu Build(IntPtr owner, string[] paths, bool extendedVerbs)
    {
        if (paths == null || paths.Length == 0) return null;
        string parent = Path.GetDirectoryName(paths[0]);
        foreach (string path in paths)
            if (!Paths.Compare.Equals(Path.GetDirectoryName(path), parent)) return null;
        var built = new BuiltMenu { Parent = parent, Children = new IntPtr[paths.Length] };
        try
        {
            if (SHGetDesktopFolder(out IntPtr desktopPtr) < 0) { built.Dispose(); return null; }
            built.Desktop = (IShellFolder)Marshal.GetTypedObjectForIUnknown(desktopPtr, typeof(IShellFolder));
            Marshal.Release(desktopPtr);

            if (parent == null)
            {
                built.Folder = built.Desktop; // drive roots: children are absolute PIDLs
            }
            else
            {
                if (SHParseDisplayName(parent, IntPtr.Zero, out IntPtr parentPidl, 0, out _) < 0)
                { built.Dispose(); return null; }
                try
                {
                    var iid = IidShellFolder;
                    if (built.Desktop.BindToObject(parentPidl, IntPtr.Zero, ref iid, out IntPtr folderPtr) < 0)
                    { built.Dispose(); return null; }
                    built.Folder = (IShellFolder)Marshal.GetTypedObjectForIUnknown(folderPtr, typeof(IShellFolder));
                    Marshal.Release(folderPtr);
                }
                finally { Marshal.FreeCoTaskMem(parentPidl); }
            }

            for (int i = 0; i < paths.Length; i++)
            {
                if (parent == null)
                {
                    if (SHParseDisplayName(paths[i], IntPtr.Zero, out built.Children[i], 0, out _) < 0)
                    { built.Dispose(); return null; }
                }
                else
                {
                    string name = Path.GetFileName(paths[i].TrimEnd('\\'));
                    if (name.Length == 0) { built.Dispose(); return null; }
                    uint eaten = 0, attrs = 0;
                    if (built.Folder.ParseDisplayName(owner, IntPtr.Zero, name, ref eaten,
                        out built.Children[i], ref attrs) < 0) { built.Dispose(); return null; }
                }
            }

            var iidMenu = IidContextMenu;
            if (built.Folder.GetUIObjectOf(owner, (uint)built.Children.Length, built.Children,
                ref iidMenu, IntPtr.Zero, out IntPtr menuPtr) < 0) { built.Dispose(); return null; }
            try
            {
                built.Menu = (IContextMenu)Marshal.GetTypedObjectForIUnknown(menuPtr, typeof(IContextMenu));
                var iid2 = IidContextMenu2;
                if (Marshal.QueryInterface(menuPtr, ref iid2, out IntPtr ptr2) >= 0)
                {
                    built.Menu2 = (IContextMenu2)Marshal.GetTypedObjectForIUnknown(ptr2, typeof(IContextMenu2));
                    Marshal.Release(ptr2);
                }
                var iid3 = IidContextMenu3;
                if (Marshal.QueryInterface(menuPtr, ref iid3, out IntPtr ptr3) >= 0)
                {
                    built.Menu3 = (IContextMenu3)Marshal.GetTypedObjectForIUnknown(ptr3, typeof(IContextMenu3));
                    Marshal.Release(ptr3);
                }
            }
            finally { Marshal.Release(menuPtr); }

            built.HMenu = CreatePopupMenu();
            if (built.HMenu == IntPtr.Zero) { built.Dispose(); return null; }
            uint flags = CmfItemMenu | (extendedVerbs ? CmfExtendedVerbs : 0);
            if (built.Menu.QueryContextMenu(built.HMenu, 0, 1, 0x7FFF, flags) < 0)
            { built.Dispose(); return null; }
            return built;
        }
        catch (Exception)
        {
            // Shell extensions run in-process; a failure here must never
            // take the app down. Caller falls back to the custom menu.
            built.Dispose();
            return null;
        }
    }

    // Warm the shell extensions once, off the UI thread at low priority,
    // so the first real right-click does not pay their load cost. Builds
    // the menu for one sample path and destroys it without displaying.
    // Returns false when already warmed/warming or a menu is showing
    // (caller may retry later; a showing menu means it is already warm).
    internal static bool WarmUp(IntPtr owner, string samplePath)
    {
        if (showing || string.IsNullOrEmpty(samplePath)) return false;
        if (Interlocked.Exchange(ref warmState, 1) != 0) return false;
        var thread = new Thread(() =>
        {
            try { using (Build(owner, new[] { samplePath }, false)) { } }
            catch (Exception) { /* warmup is best-effort only */ }
        })
        {
            IsBackground = true,
            Priority = ThreadPriority.BelowNormal,
            Name = "GlanceFold.ShellMenuWarmUp"
        };
        thread.SetApartmentState(ApartmentState.STA); // shell extensions expect STA
        thread.Start();
        return true;
    }

    // confirmVerb, when given, may veto a verb before it runs (used to keep
    // the app's confirm-before-launching-a-program guard on native Open).
    internal static ShellMenuResult Show(IntPtr owner, Point screen, string[] paths,
        string[] customTitles, bool extendedVerbs, Func<string,bool> confirmVerb = null)
    {
        var result = new ShellMenuResult();
        if (showing || paths == null || paths.Length == 0) { result.Shown = showing; return result; }
        showing = true;
        BuiltMenu built = null;
        try
        {
            built = Build(owner, paths, extendedVerbs);
            if (built == null) return result;
            // A real menu build also warms the extensions for next time.
            Interlocked.Exchange(ref warmState, 1);
            if (customTitles != null && customTitles.Length > 0)
            {
                if (GetMenuItemCount(built.HMenu) > 0)
                    AppendMenu(built.HMenu, MfSeparator, UIntPtr.Zero, null);
                for (int i = 0; i < customTitles.Length; i++)
                    AppendMenu(built.HMenu, MfString, (UIntPtr)(CustomFirst + i),
                        customTitles[i].Replace("&", "&&"));
            }

            active2 = built.Menu2; active3 = built.Menu3;
            result.Shown = true;
            SetForegroundWindow(owner);
            int cmd;
            try
            {
                cmd = TrackPopupMenuEx(built.HMenu, TpmReturnCmd | TpmRightButton,
                    screen.X, screen.Y, owner, IntPtr.Zero);
            }
            finally
            {
                active2 = null; active3 = null;
                PostMessage(owner, WmNull, IntPtr.Zero, IntPtr.Zero);
            }
            if (cmd == 0) return result; // dismissed
            if (cmd >= CustomFirst)
            {
                int index = cmd - CustomFirst;
                if (customTitles != null && index < customTitles.Length) result.Custom = index;
                return result;
            }
            result.Verb = VerbOf(built.Menu, (uint)(cmd - 1));
            if (confirmVerb != null && result.Verb != null && !confirmVerb(result.Verb))
            { result.Verb = null; return result; }
            result.Invoked = true;
            Invoke(built.Menu, owner, screen, built.Parent, cmd - 1);
            return result;
        }
        catch (Exception)
        {
            return result;
        }
        finally
        {
            showing = false;
            active2 = null; active3 = null;
            built?.Dispose();
        }
    }

    static string VerbOf(IContextMenu menu, uint offset)
    {
        IntPtr buffer = Marshal.AllocCoTaskMem(1024);
        try
        {
            if (menu.GetCommandString(offset, 4 /*GCS_VERBW*/, IntPtr.Zero, buffer, 512) >= 0)
                return Marshal.PtrToStringUni(buffer);
            if (menu.GetCommandString(offset, 0 /*GCS_VERB*/, IntPtr.Zero, buffer, 512) >= 0)
                return Marshal.PtrToStringAnsi(buffer);
            return null;
        }
        catch (Exception) { return null; }
        finally { Marshal.FreeCoTaskMem(buffer); }
    }

    static void Invoke(IContextMenu menu, IntPtr owner, Point screen, string parent, int offset)
    {
        IntPtr dirW = parent == null ? IntPtr.Zero : Marshal.StringToHGlobalUni(parent);
        IntPtr dirA = parent == null ? IntPtr.Zero : Marshal.StringToHGlobalAnsi(parent);
        try
        {
            var info = new InvokeInfo
            {
                Size = Marshal.SizeOf(typeof(InvokeInfo)),
                Mask = 0x4000 /*CMIC_MASK_UNICODE*/ | 0x2000 /*CMIC_MASK_PTINVOKE*/,
                Owner = owner,
                Verb = (IntPtr)offset,
                VerbW = (IntPtr)offset,
                Directory = dirA,
                DirectoryW = dirW,
                Show = 1, // SW_SHOWNORMAL
                Point = screen,
            };
            menu.InvokeCommand(ref info);
        }
        finally
        {
            if (dirW != IntPtr.Zero) Marshal.FreeHGlobal(dirW);
            if (dirA != IntPtr.Zero) Marshal.FreeHGlobal(dirA);
        }
    }

    static readonly Guid IidShellFolder = new Guid("000214E6-0000-0000-C000-000000000046");
    static readonly Guid IidContextMenu = new Guid("000214E4-0000-0000-C000-000000000046");
    static readonly Guid IidContextMenu2 = new Guid("000214F4-0000-0000-C000-000000000046");
    static readonly Guid IidContextMenu3 = new Guid("BCB9F0E9-BE42-40F0-8EEA-00AA00A5E9B9");

    [StructLayout(LayoutKind.Sequential)]
    struct InvokeInfo
    {
        public int Size;
        public uint Mask;
        public IntPtr Owner, Verb, Parameters, Directory;
        public int Show;
        public uint HotKey;
        public IntPtr Icon, Title, VerbW, ParametersW, DirectoryW, TitleW;
        public Point Point;
    }

    [ComImport, Guid("000214E6-0000-0000-C000-000000000046"),
        InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IShellFolder
    {
        [PreserveSig] int ParseDisplayName(IntPtr owner, IntPtr bind,
            [MarshalAs(UnmanagedType.LPWStr)] string name, ref uint eaten,
            out IntPtr pidl, ref uint attributes);
        [PreserveSig] int EnumObjects(IntPtr owner, uint flags, out IntPtr list);
        [PreserveSig] int BindToObject(IntPtr pidl, IntPtr bind, ref Guid iid, out IntPtr result);
        [PreserveSig] int BindToStorage(IntPtr pidl, IntPtr bind, ref Guid iid, out IntPtr result);
        [PreserveSig] int CompareIDs(IntPtr lParam, IntPtr first, IntPtr second);
        [PreserveSig] int CreateViewObject(IntPtr owner, ref Guid iid, out IntPtr result);
        [PreserveSig] int GetAttributesOf(uint count, IntPtr[] pidls, ref uint attributes);
        [PreserveSig] int GetUIObjectOf(IntPtr owner, uint count,
            [MarshalAs(UnmanagedType.LPArray)] IntPtr[] pidls, ref Guid iid,
            IntPtr reserved, out IntPtr result);
        [PreserveSig] int GetDisplayNameOf(IntPtr pidl, uint flags, IntPtr name);
        [PreserveSig] int SetNameOf(IntPtr owner, IntPtr pidl,
            [MarshalAs(UnmanagedType.LPWStr)] string name, uint flags, out IntPtr result);
    }

    [ComImport, Guid("000214E4-0000-0000-C000-000000000046"),
        InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IContextMenu
    {
        [PreserveSig] int QueryContextMenu(IntPtr menu, uint index, uint first, uint last, uint flags);
        [PreserveSig] int InvokeCommand(ref InvokeInfo info);
        [PreserveSig] int GetCommandString(uint offset, uint type, IntPtr reserved,
            IntPtr buffer, uint size);
    }

    // Flat redeclaration of the IContextMenu methods, then HandleMenuMsg.
    [ComImport, Guid("000214F4-0000-0000-C000-000000000046"),
        InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IContextMenu2
    {
        [PreserveSig] int QueryContextMenu(IntPtr menu, uint index, uint first, uint last, uint flags);
        [PreserveSig] int InvokeCommand(ref InvokeInfo info);
        [PreserveSig] int GetCommandString(uint offset, uint type, IntPtr reserved,
            IntPtr buffer, uint size);
        [PreserveSig] int HandleMenuMsg(uint message, IntPtr wParam, IntPtr lParam);
    }

    [ComImport, Guid("BCB9F0E9-BE42-40F0-8EEA-00AA00A5E9B9"),
        InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IContextMenu3
    {
        [PreserveSig] int QueryContextMenu(IntPtr menu, uint index, uint first, uint last, uint flags);
        [PreserveSig] int InvokeCommand(ref InvokeInfo info);
        [PreserveSig] int GetCommandString(uint offset, uint type, IntPtr reserved,
            IntPtr buffer, uint size);
        [PreserveSig] int HandleMenuMsg(uint message, IntPtr wParam, IntPtr lParam);
        [PreserveSig] int HandleMenuMsg2(uint message, IntPtr wParam, IntPtr lParam,
            out IntPtr result);
    }

    [DllImport("shell32.dll")] static extern int SHGetDesktopFolder(out IntPtr folder);
    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    static extern int SHParseDisplayName(string name, IntPtr bind, out IntPtr pidl,
        uint attributes, out uint found);
    [DllImport("user32.dll")] static extern IntPtr CreatePopupMenu();
    [DllImport("user32.dll")] static extern bool DestroyMenu(IntPtr menu);
    [DllImport("user32.dll")] static extern int GetMenuItemCount(IntPtr menu);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool AppendMenu(IntPtr menu, uint flags, UIntPtr id, string text);
    [DllImport("user32.dll")]
    static extern int TrackPopupMenuEx(IntPtr menu, uint flags, int x, int y,
        IntPtr owner, IntPtr reserved);
    [DllImport("user32.dll")] static extern bool SetForegroundWindow(IntPtr window);
    [DllImport("user32.dll")]
    static extern bool PostMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);
}
