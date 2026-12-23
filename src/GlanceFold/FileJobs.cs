using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GlanceFold;

internal enum WorkKind { Copy, Move, Recycle }
internal enum Collision { Ask, Both, Skip }

internal sealed class FileJob
{
    internal readonly WorkKind Kind;
    internal readonly string[] Sources;
    internal readonly string Destination;
    internal readonly bool Conflicts;
    internal Collision Policy;
    internal volatile bool Cancel;
    internal Action<int,int> Report;
    internal bool Skipped;
    internal readonly Dictionary<string,string> Moved=new(Paths.Compare);
    internal static bool Same(string a,string b) => Paths.Compare.Equals(a,b);
    internal static bool Within(string path,string folder) => Same(path,folder) ||
        path.StartsWith(folder.TrimEnd('\\')+"\\",StringComparison.OrdinalIgnoreCase);

    internal static string NewPath(string directory,string name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length>255 || name.IndexOfAny(Path.GetInvalidFileNameChars())>=0 ||
            name.EndsWith(".") || name.EndsWith(" ") ||
            System.Text.RegularExpressions.Regex.IsMatch(name.Split('.')[0].TrimEnd(),@"^(CON|PRN|AUX|NUL|CONIN\$|CONOUT\$|COM[0-9¹²³]|LPT[0-9¹²³])$",System.Text.RegularExpressions.RegexOptions.IgnoreCase))
            throw new ArgumentException(W.Get("invalid"));
        return Path.Combine(directory,name);
    }

    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern bool MoveFile(string before,string after);
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    static extern bool CreateDirectory(string path,IntPtr security);
    internal static string NameItem(string parent,string before,string name)
    {
        string path=NewPath(parent,name);
        if (before==null)
        {
            string full=path.Length<248 ? path : (path.StartsWith(@"\\") ? @"\\?\UNC\"+path.Substring(2) : @"\\?\"+path);
            if (!CreateDirectory(full,IntPtr.Zero)) throw new Win32Exception();
        }
        else if (!string.Equals(before,path,StringComparison.Ordinal))
        {
            if (Same(before,path)) { if(!MoveFile(before,path))throw new Win32Exception(); }
            else if (Directory.Exists(before)) Directory.Move(before,path);
            else File.Move(before,path);
        }
        return path;
    }

    static string CheckedPath(string p)
    {
        if (string.IsNullOrWhiteSpace(p) || p.StartsWith(@"\\.\") || p.StartsWith(@"\\?\") ||
            !(p.StartsWith(@"\\") || (p.Length>2 && p[1]==':' && p[2]=='\\')) || p.IndexOf(':',2)>=0)
            throw new ArgumentException(W.Get("invalid"));
        var full=Path.GetFullPath(p);
        return full.Length>Path.GetPathRoot(full).Length ? full.TrimEnd('\\') : full;
    }

    internal FileJob(WorkKind kind,IEnumerable<string> source,string destination=null)
    {
        Kind=kind;
        if (kind!=WorkKind.Recycle)
        {
            Destination=CheckedPath(destination);
            if (!Directory.Exists(Destination)) throw new DirectoryNotFoundException(Destination);
        }
        var distinct=new HashSet<string>(source.Select(CheckedPath),Paths.Compare);
        var targets=new HashSet<string>(Paths.Compare);
        var keep=new List<string>();
        foreach(string p in distinct)
        {
            string parent=Path.GetDirectoryName(p);
            if (string.IsNullOrEmpty(parent)) throw new IOException(W.Get("invalid"));
            bool nested=false;
            for(string dir=parent;dir!=null;dir=Path.GetDirectoryName(dir))
                if(distinct.Contains(dir)) { nested=true; break; }
            if (nested) continue;
            File.GetAttributes(p);
            if (kind==WorkKind.Recycle)
            {
                if (p.StartsWith(@"\\") || new DriveInfo(Path.GetPathRoot(p)).DriveType!=DriveType.Fixed)
                    throw new IOException(W.Get("unsafe"));
            }
            else
            {
                if (Within(Destination,p)) throw new IOException(W.Get("inside"));
                if (kind==WorkKind.Move && Same(parent,Destination)) { Skipped=true; continue; }
                var dest=Path.Combine(Destination,Path.GetFileName(p));
                if (Same(dest,p)) Policy=Collision.Both;
                if (File.Exists(dest) || Directory.Exists(dest) || !targets.Add(dest)) Conflicts=true;
            }
            keep.Add(p);
        }
        Sources=keep.ToArray();
    }

    internal string[] Filter()
    {
        if (Policy!=Collision.Skip || Kind==WorkKind.Recycle) return Sources;
        var seen=new HashSet<string>(Paths.Compare);
        var chosen=Sources.Where(s=>{
            string path=Path.Combine(Destination,Path.GetFileName(s));
            return seen.Add(path) && !File.Exists(path) && !Directory.Exists(path);
        }).ToArray();
        if (chosen.Length!=Sources.Length) Skipped=true;
        return chosen;
    }
}

// Shell operations and launching run on a separate apartment. Shell dialogs
// own their native conflict handling, cancellation and detailed transfer UI.
internal static class Desktop
{
    internal static Task<T> Run<T>(Func<T> work)
    {
        var result=new TaskCompletionSource<T>(TaskCreationOptions.RunContinuationsAsynchronously);
        var worker=new Thread(()=>{
            try { result.SetResult(work()); }
            catch(Exception ex) { result.SetException(ex); }
        }) { IsBackground=true };
        worker.SetApartmentState(ApartmentState.STA);
        worker.Start();
        return result.Task;
    }

    [DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
    internal static extern bool SHObjectProperties(IntPtr owner,uint type,string path,string page);
    [DllImport("shell32.dll",CharSet=CharSet.Unicode,PreserveSig=false)]
    static extern void SHCreateItemFromParsingName(string path,IntPtr bind,ref Guid iid,out IntPtr item);
    static IntPtr ShellItem(string path)
    {
        var iid=new Guid("43826D1E-E718-42EE-BC55-A1E261C37BFE");
        SHCreateItemFromParsingName(path,IntPtr.Zero,ref iid,out var item);
        return item;
    }
    [ComImport, Guid("947AAB5F-0A5C-4C13-B4D6-4BF7836FC9F8"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IFileOperation
    {
        void Advise([MarshalAs(UnmanagedType.Interface)] IProgressSink sink,out uint cookie);
        void Unadvise(uint cookie);
        void SetOperationFlags(uint flags);
        void SetProgressMessage(IntPtr message);
        void SetProgressDialog(IntPtr progress);
        void SetProperties(IntPtr props);
        void SetOwnerWindow(IntPtr hwnd);
        void ApplyPropertiesToItem(IntPtr item);
        void ApplyPropertiesToItems(IntPtr items);
        void RenameItem(IntPtr item,IntPtr name,IntPtr sink);
        void RenameItems(IntPtr items,IntPtr name);
        void MoveItem(IntPtr item,IntPtr dest,IntPtr name,IntPtr sink);
        void MoveItems(IntPtr items,IntPtr dest);
        void CopyItem(IntPtr item,IntPtr dest,IntPtr name,IntPtr sink);
        void CopyItems(IntPtr items,IntPtr dest);
        void DeleteItem(IntPtr item,IntPtr sink);
        void DeleteItems(IntPtr items);
        void NewItem(IntPtr dest,uint attr,IntPtr name,IntPtr template,IntPtr sink);
        void PerformOperations();
        void GetAnyOperationsAborted([MarshalAs(UnmanagedType.Bool)] out bool aborted);
    }
    [ComVisible(true),Guid("04B0F1A7-9490-44BC-96E1-4296A31252E2"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    public interface IProgressSink
    {
        [PreserveSig] int StartOperations();
        [PreserveSig] int FinishOperations(int result);
        [PreserveSig] int PreRenameItem(uint f,IntPtr a,IntPtr b);
        [PreserveSig] int PostRenameItem(uint f,IntPtr a,IntPtr b,int hr,IntPtr item);
        [PreserveSig] int PreMoveItem(uint f,IntPtr a,IntPtr b,IntPtr name);
        [PreserveSig] int PostMoveItem(uint f,IntPtr a,IntPtr b,IntPtr name,int hr,IntPtr item);
        [PreserveSig] int PreCopyItem(uint f,IntPtr a,IntPtr b,IntPtr name);
        [PreserveSig] int PostCopyItem(uint f,IntPtr a,IntPtr b,IntPtr name,int hr,IntPtr item);
        [PreserveSig] int PreDeleteItem(uint f,IntPtr item);
        [PreserveSig] int PostDeleteItem(uint f,IntPtr a,int hr,IntPtr item);
        [PreserveSig] int PreNewItem(uint f,IntPtr a,IntPtr name);
        [PreserveSig] int PostNewItem(uint f,IntPtr a,IntPtr name,IntPtr tpl,uint attr,int hr,IntPtr item);
        [PreserveSig] int UpdateProgress(uint total,uint done);
        [PreserveSig] int ResetTimer();
        [PreserveSig] int PauseTimer();
        [PreserveSig] int ResumeTimer();
    }

    [ComVisible(true),ClassInterface(ClassInterfaceType.None)]
    internal sealed class Progress : IProgressSink
    {
        readonly FileJob job;
        internal bool Blocked;
        internal int Error,Completed;
        int last=-1;
        internal Progress(FileJob job) { this.job=job; }
        const int Abort=unchecked((int)0x800704C7);
        int Check()=>job.Cancel ? Abort : 0;
        int After(int hr) { if(hr<0) Error=hr; else Completed++; return Check(); }
        public int StartOperations()=>Check();
        public int FinishOperations(int result) { if(result<0) Error=result;return 0; }
        public int PreRenameItem(uint f,IntPtr a,IntPtr b)=>Check();
        public int PostRenameItem(uint f,IntPtr a,IntPtr b,int hr,IntPtr item)=>After(hr);
        public int PreMoveItem(uint f,IntPtr a,IntPtr b,IntPtr name)=>Check();
        [DllImport("shell32.dll")] static extern int SHGetIDListFromObject(IntPtr item,out IntPtr list);
        [DllImport("shell32.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]
        static extern bool SHGetPathFromIDListEx(IntPtr pidl,System.Text.StringBuilder path,uint capacity,uint flags);
        static string PathOf(IntPtr item)
        {
            if(item==IntPtr.Zero || SHGetIDListFromObject(item,out var pidl)<0)return null;
            try
            {
                var path=new System.Text.StringBuilder(32768);
                return SHGetPathFromIDListEx(pidl,path,32768,0)?path.ToString():null;
            }
            finally {Marshal.FreeCoTaskMem(pidl);}
        }
        public int PostMoveItem(uint f,IntPtr a,IntPtr b,IntPtr name,int hr,IntPtr item)
        {
            if(hr==0 && job.Kind==WorkKind.Move)
            {
                try
                {
                    string before=PathOf(a),after=PathOf(item);
                    if(before!=null && after!=null && Directory.Exists(after) && !Directory.Exists(before) &&
                       job.Sources.Contains(before,Paths.Compare))job.Moved[before]=after;
                }
                catch(Exception) { /* A refresh still detects moved or offline folders. */ }
            }
            return After(hr);
        }
        public int PreCopyItem(uint f,IntPtr a,IntPtr b,IntPtr name)=>Check();
        public int PostCopyItem(uint f,IntPtr a,IntPtr b,IntPtr name,int hr,IntPtr item)=>After(hr);
        public int PreDeleteItem(uint flags,IntPtr item)
        {
            // Decline a permanent-delete proposal, including Shell fallbacks.
            if (job.Kind==WorkKind.Recycle && (flags & 0x80)==0) { Blocked=true; return Abort; }
            return Check();
        }
        public int PostDeleteItem(uint f,IntPtr a,int hr,IntPtr item)=>After(hr);
        public int PreNewItem(uint f,IntPtr a,IntPtr name)=>Check();
        public int PostNewItem(uint f,IntPtr a,IntPtr name,IntPtr tpl,uint attr,int hr,IntPtr item)=>After(hr);
        public int UpdateProgress(uint total,uint done)
        {
            int value=total==0 ? 0 : (int)Math.Min(100,100L*done/total);
            if (value!=last) {last=value;job.Report?.Invoke(value,Completed);}
            return Check();
        }
        public int ResetTimer()=>0;
        public int PauseTimer()=>0;
        public int ResumeTimer()=>0;
    }

    internal static bool Execute(FileJob job,IntPtr owner,bool quiet=false)
    {
        string[] files=job.Filter();
        if (files.Length==0 || job.Cancel) return false;
        var op=(IFileOperation)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("3AD05575-8857-4850-9277-11B85BDB8E09")));
        IntPtr dest=IntPtr.Zero;
        var progress=new Progress(job);
        uint cookie=0;
        try
        {
            const uint Recycle=0x80000, Undo=0x20000000, RenameCollision=8, NoErrorUI=0x400, EarlyFail=0x100000, Silent=4;
            uint flags=Undo|0x200;
            if(job.Kind==WorkKind.Recycle) flags|=Recycle|0x40|NoErrorUI|EarlyFail|0x10;
            else if(job.Policy==Collision.Both) flags|=RenameCollision;
            if (quiet) flags|=NoErrorUI|EarlyFail|Silent;
            op.SetOperationFlags(flags);
            if(owner!=IntPtr.Zero) op.SetOwnerWindow(owner);
            op.Advise(progress,out cookie);
            if(job.Destination!=null) dest=ShellItem(job.Destination);
            foreach(var path in files)
            {
                if (job.Cancel) return false;
                var src=ShellItem(path);
                try
                {
                    if (job.Kind==WorkKind.Copy) op.CopyItem(src,dest,IntPtr.Zero,IntPtr.Zero);
                    else if(job.Kind==WorkKind.Move) op.MoveItem(src,dest,IntPtr.Zero,IntPtr.Zero);
                    else op.DeleteItem(src,IntPtr.Zero);
                }
                finally { Marshal.Release(src); }
            }
            op.PerformOperations();
            op.GetAnyOperationsAborted(out bool aborted);
            if(progress.Blocked) throw new IOException(W.Get("unsafe"));
            if (aborted || job.Cancel) return false;
            if (progress.Error<0) Marshal.ThrowExceptionForHR(progress.Error);
            return !job.Skipped && progress.Completed>0 &&
                (job.Kind==WorkKind.Copy || files.All(p=>!File.Exists(p) && !Directory.Exists(p)));
        }
        catch(COMException) when(progress.Blocked) { throw new IOException(W.Get("unsafe")); }
        catch(COMException e) when(job.Cancel || e.ErrorCode==unchecked((int)0x800704C7)) { return false; }
        finally
        {
            if(dest!=IntPtr.Zero) Marshal.Release(dest);
            if(cookie!=0) op.Unadvise(cookie);
            Marshal.FinalReleaseComObject(op);
        }
    }
}
