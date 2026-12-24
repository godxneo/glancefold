using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace GlanceFold;

internal sealed partial class MainForm
{
    bool busy;
    FileJob job;
    uint cutVersion;
    string[] dragging;
    int pasteTick;
    uint pasteVersion;
    string pasteTarget;
    const string EffectName="Preferred DropEffect";
    [DllImport("user32.dll",EntryPoint="GetClipboardSequenceNumber")]
    static extern uint ClipboardVersion();

    internal static DataObject FileList(string[] paths,bool cut)
    {
        var data=new DataObject();
        data.SetData(DataFormats.FileDrop,true,paths);
        data.SetData(EffectName,false,new MemoryStream(BitConverter.GetBytes(cut?2:1)));
        return data;
    }
    internal static bool IsCut(IDataObject data)
    {
        if(data.GetData(EffectName) is not MemoryStream stream)return false;
        var bytes=stream.ToArray();
        return bytes.Length>=4 && BitConverter.ToInt32(bytes,0)==2;
    }
    void PutClipboard(Entry[] entries,bool cut)
    {
        string[] paths=entries.Select(x=>x.Path).ToArray();
        Clipboard.SetDataObject(FileList(paths,cut),true,4,40);
        cutVersion=ClipboardVersion();
        Grid.Cut.Clear();
        if(cut)Grid.Cut.UnionWith(paths);
        Grid.Invalidate();
        Tell(W.Get(cut?"cut":"copy")+"   ·   "+paths.Length);
    }
    string Destination()
    {
        if(!allVisible)return Active.Current;
        using var chooser=new FolderBrowserDialog{Description=W.Get("target")};
        return chooser.ShowDialog(this)==DialogResult.OK ? chooser.SelectedPath:null;
    }
    void Paste(string target=null)
    {
        if(busy)return;
        try
        {
            uint version=ClipboardVersion();
            var data=Clipboard.GetDataObject();
            if(data?.GetData(DataFormats.FileDrop) is not string[] paths || paths.Length==0)
            {Tell(W.Get("empty"));return;}
            bool move=IsCut(data);
            target??=Destination();
            if(target==null || version!=ClipboardVersion())return;
            if(version==pasteVersion && FileJob.Same(pasteTarget,target) && (uint)(Environment.TickCount-pasteTick)<1300)
            {Tell(W.Get("busy"));return;}
            pasteTarget=target;pasteTick=Environment.TickCount;pasteVersion=version;
            Transfer(move?WorkKind.Move:WorkKind.Copy,paths,target,version);
        }
        catch(Exception ex){Warn(ex.Message);}
    }

    internal void Command(string cmd)
    {
        try
        {
            if(cmd=="cancel"){if(job!=null)job.Cancel=true;return;}
            if(cmd=="select"){Grid.MarkAll();Grid.Focus();return;}
            if(cmd=="preview"){Preview();return;}
            if(busy){Tell(W.Get("busy"));return;}
            if(cmd=="paste"){Paste();return;}
            if(cmd=="new"){string target=Destination();if(target!=null)ChangeName(target,null);return;}
            var set=Grid.Chosen;
            if(set.Length==0 || set.Any(x=>x.Lifetime.IsCancellationRequested))return;
            var item=set[0];
            switch(cmd)
            {
                case "copy": case "cut": PutClipboard(set,cmd=="cut");break;
                case "delete": Transfer(WorkKind.Recycle,set.Select(e=>e.Path).ToArray(),null);break;
                case "rename" when set.Length==1: ChangeName(Path.GetDirectoryName(item.Path),item);break;
                case "props" when set.Length==1:
                    if(!Desktop.SHObjectProperties(Handle,2,item.Path,null))Tell(L10n.S("OpenFailed"));
                    break;
            }
        }
        catch(Exception ex){Warn(ex.Message);}
    }

    async void ChangeName(string parent,Entry item)
    {
        string name=Dialogs.Name(this,item?.Name,item!=null && !item.Folder);
        if(name==null || busy || item?.Lifetime.IsCancellationRequested==true || name==item?.Name)return;
        busy=true;progress=W.Get("busy");UpdateStatus();
        try
        {
            string path=await Task.Run(()=>FileJob.NameItem(parent,item?.Path,name));
            if(stopped)return;
            if(item!=null)Redirect(item.Path,path);
            RefreshPaths(new[]{parent});
            Tell(W.Get("finished")+"  ·  "+name);
        }
        catch(Exception ex){Warn(ex.Message);}
        finally {busy=false;UpdateStatus();}
    }

    void Redirect(string before,string after)
    {
        string Map(string path)=>path==null || !FileJob.Within(path,before) ? path : after+path.Substring(before.Length);
        bool save=false;
        foreach(var t in Tabs)
        {
            if(FileJob.Within(t.Origin,before)){t.Origin=Map(t.Origin);save|=!t.Temporary;}
            t.Current=Map(t.Current);
            foreach(var state in t.History.Concat(t.Forward))state.Owner.Remap(Map);
            if(t.Position!=null)t.Position=new ViewPosition(Map(t.Position.Path),t.Position.Index,t.Position.Top);
        }
        if(save)SaveTabs();
        RemapBookmarks(Map);
        Aliases.Remap(Map);
        Save("aliases.txt",()=>store.SaveAliases(Aliases));
        Recent=Recent.Select(Map).ToList();
        Save("recent.txt",()=>store.SaveRecent(Recent));
        Colors.Remap(Map);
        Save("tab-colors.txt",()=>store.SaveColors(Colors));
    }
    void RefreshPaths(IEnumerable<string> paths)
    {
        string[] changed=paths.Where(p=>!string.IsNullOrEmpty(p)).Distinct(Paths.Compare).ToArray();
        Active.Position=Grid.CapturePosition();
        foreach(var t in Tabs.Where(t=>changed.Any(p=>FileJob.Within(t.Current,p)||FileJob.Within(p,t.Current))))
            Scan(t);
        Render(0,true,Active.Position);
    }

    async void Transfer(WorkKind kind,string[] paths,string target,uint? clipboard=null,bool drop=false)
    {
        if(busy || stopped || paths.Length==0)return;
        string verb=W.Get(kind==WorkKind.Copy?"copy":kind==WorkKind.Move?"move":"delete");
        string summary=verb+"   ·   "+paths.Length+" ?\n\n"+string.Join("\n",paths.Take(5))+
            (paths.Length>5?"\n…":"")+(target==null?"":"\n\n→ "+target);
        if((drop || (kind==WorkKind.Recycle && prefs.Confirm)) && !Confirm(summary))return;
        busy=true;
        progress=verb+"   ·   "+paths.Length+"   …";UpdateStatus();
        FileJob active=null;
        bool attempted=false;
        try
        {
            active=await Task.Run(()=>new FileJob(kind,paths,target));
            if(stopped)return;
            if(active.Sources.Length==0){Tell(W.Get("partial"));return;}
            if(active.Conflicts && active.Policy!=Collision.Both && !Dialogs.Choose(this,active))return;
            if(clipboard.HasValue && ClipboardVersion()!=clipboard.Value)return;
            job=active;
            var report=new Progress<int>(v=>{
                if(job==active && !stopped){progress=verb+"   ·   "+paths.Length+"      "+v+" %";UpdateStatus();}
            });
            active.Report=(value,n)=>((IProgress<int>)report).Report(value);
            UpdateStatus();
            IntPtr hwnd=Handle;
            attempted=true;
            bool done=await Desktop.Run(()=>Desktop.Execute(active,hwnd));
            if(stopped)return;
            if(done && kind==WorkKind.Move && clipboard.HasValue && ClipboardVersion()==clipboard.Value)
            {
                Grid.Cut.Clear();
                try { Clipboard.Clear(); } catch(ExternalException) { }
            }
            Tell(W.Get(done?"finished":"partial"));
        }
        catch(Exception ex){Warn(ex.Message);}
        finally
        {
            job=null;busy=false;
            if(clipboard.HasValue)pasteTick=Environment.TickCount;
            if(!stopped && attempted)
            {
                foreach(var pair in active.Moved)Redirect(pair.Key,pair.Value);
                var affected=paths.Select(Path.GetDirectoryName).Concat(new[]{target});
                RefreshPaths(affected);
            }
            UpdateStatus();
        }
    }

    void StartDrag()
    {
        if(busy || dragging!=null)return;
        dragging=Grid.Chosen.Select(x=>x.Path).ToArray();
        try
        {
            // A drag to another process may be handled by Explorer.
            if(dragging.Length>0 && Grid.DoDragDrop(FileList(dragging,false),DragDropEffects.Copy|DragDropEffects.Move)==DragDropEffects.Move
                && !stopped && dragging.Any(p=>!File.Exists(p) && !Directory.Exists(p)))
                RefreshPaths(dragging.Select(Path.GetDirectoryName));
        }
        catch(Exception ex){Warn(ex.Message);}
        finally {dragging=null;Grid.DropFolder=null;Grid.Invalidate();}
    }
    void InitDrop()
    {
        void Over(object sender,DragEventArgs e)
        {
            e.Effect=DragDropEffects.None;
            if(busy || !e.Data.GetDataPresent(DataFormats.FileDrop))return;
            if(sender==Grid)
            {
                var over=Grid.Hit(Grid.PointToClient(new System.Drawing.Point(e.X,e.Y)));
                var folder=over?.Folder==true ? over:null;
                if(folder!=Grid.DropFolder){Grid.DropFolder=folder;Grid.Invalidate();}
                if(dragging!=null && folder==null)return;
            }
            if(sender==Strip && Strip.Target(e.X,e.Y)==null)return;
            var preferred=dragging!=null && (e.KeyState&8)==0 ? DragDropEffects.Move:DragDropEffects.Copy;
            e.Effect=preferred&e.AllowedEffect;
        }
        void Drop(object sender,DragEventArgs e)
        {
            var folder=sender==Grid?Grid.Hit(Grid.PointToClient(new System.Drawing.Point(e.X,e.Y))):null;
            if(folder?.Folder!=true)folder=null;
            Grid.DropFolder=null;Grid.Invalidate();
            if(busy || e.Effect==DragDropEffects.None || e.Data.GetData(DataFormats.FileDrop) is not string[] paths)return;
            string target=sender==Strip ? Strip.Target(e.X,e.Y)?.Current : folder?.Path;
            if(target==null)
            {
                if(dragging==null && sender==Grid)
                    AddPaths(paths.Select(p=>File.Exists(p)?Path.GetDirectoryName(p):p).Where(Directory.Exists));
                return;
            }
            bool move=dragging!=null && e.Effect==DragDropEffects.Move;
            // Leave the drag loop before showing a confirmation.
            BeginInvoke(new Action(()=>Transfer(move?WorkKind.Move:WorkKind.Copy,paths,target,null,true)));
        }
        foreach(Control control in new Control[]{Grid,Strip})
        {
            control.AllowDrop=true;control.DragEnter+=Over;control.DragOver+=Over;control.DragDrop+=Drop;
            control.DragLeave+=(_,_)=>{Grid.DropFolder=null;Grid.Invalidate();};
        }
    }
}
