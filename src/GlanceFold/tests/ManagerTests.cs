using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using System.Reflection;
using GlanceFold;
using Tab=GlanceFold.Tab;

internal static partial class GalleryTests
{
    static void ManagerTests()
    {
        FeedbackTests();
        L10n.Load("zh");
        Check(W.Complete,"10 languages in management UI");
        var settings=new Settings(Folder("settings"));
        var prefs=settings.ReadPreferences();
        Check(!prefs.Quick && prefs.Guard && prefs.Seconds==3 && prefs.Confirm && prefs.Preview,"safe defaults");
        prefs.Seconds=5;prefs.Quick=true;prefs.CacheMB=64;
        settings.SavePreferences(prefs);
        Check(settings.ReadPreferences().Encode()==prefs.Encode(),"settings persisted");
        Check(!Preferences.Parse("bad").Quick && Preferences.Parse("1").Confirm,"invalid settings fallback");
        settings.SavePreferences(new Preferences());
        var gate=new OpenGate();
        Check(gate.Begin("ABC",prefs) && !gate.Begin("abc",prefs),"one pending request per path");
        gate.End("abc",false);
        Check(gate.Begin("ABC",prefs),"immediate retry on failure");
        gate.End("ABC",true);
        Check(!gate.Begin("abc",prefs) && gate.Begin("other",prefs),"cooldown and independent paths");
        var root=Folder("Photos");
        var destination=Folder("Copies");
        var inside=Folder(@"Photos\A");
        string source=Path.Combine(root,"first.png");
        ImageFile(source,Color.Teal);
        ImageFile(Path.Combine(root,"last.png"),Color.IndianRed);
        ImageFile(Path.Combine(root,"next.png"),Color.Goldenrod);
        ImageFile(Path.Combine(inside,"child.png"),Color.SteelBlue);
        using(var picture=ImagePreview.LoadPicture(source))
            Check(picture.Width==320 && picture.Height==180,"preview preserves aspect");
        using(var handle=File.Open(source,FileMode.Open,FileAccess.ReadWrite,FileShare.None))
            Check(handle.Length>0,"preview releases file handle");
        var data=MainForm.FileList(new[]{source},true);
        Check(((string[])data.GetData(DataFormats.FileDrop)).Single()==source && MainForm.IsCut(data),"in-memory file drop and move marker");
        Check(!MainForm.IsCut(MainForm.FileList(new[]{source},false)),"copy marker");
        Check(new FileJob(WorkKind.Move,new[]{source},root).Sources.Length==0,"ignore same-folder move");
        Check(new FileJob(WorkKind.Copy,new[]{source},root).Policy==Collision.Both,"same-folder copy never overwrites");
        Check(new FileJob(WorkKind.Copy,new[]{inside,inside,Path.Combine(inside,"child.png")},destination).Sources.Length==1,"deduplicate nested source");
        bool blocked=false;
        try {new FileJob(WorkKind.Move,new[]{root},inside);} catch(IOException){blocked=true;}
        Check(blocked,"reject recursive move");
        foreach(var name in new[]{"..","CON","x/y","x:y","a.","a ","nul.txt","a\\b"})
        {
            blocked=false;
            try{FileJob.NewPath(root,name);}catch(ArgumentException){blocked=true;}
            if(!blocked)throw new Exception("accepted "+name);
        }
        Check(true,"invalid names rejected");
        var newFolder=FileJob.NameItem(destination,null,"新建 A");
        var renamed=FileJob.NameItem(destination,newFolder,"新建 B");
        Check(Directory.Exists(renamed) && !Directory.Exists(newFolder),"create and rename folder");
        bool conflict=false;
        try{FileJob.NameItem(root,source,"last.png");}catch(IOException){conflict=true;}
        Check(conflict && File.Exists(source),"rename never replaces another file");
        var cancelled=new FileJob(WorkKind.Copy,new[]{source},destination){Cancel=true};
        Check(!Desktop.Execute(cancelled,IntPtr.Zero,true) && !File.Exists(Path.Combine(destination,"first.png")),"cancel before submission");
        var copy=new FileJob(WorkKind.Copy,new[]{source},destination);
        int reported=-1;
        copy.Report=(value,count)=>reported=value;
        bool Execute(FileJob job)=>Desktop.Run(()=>Desktop.Execute(job,IntPtr.Zero,true)).GetAwaiter().GetResult();
        Check(Execute(copy) && File.ReadAllBytes(source).SequenceEqual(File.ReadAllBytes(Path.Combine(destination,"first.png"))),"Shell STA copy verified byte by byte");
        Check(reported>=0,"Shell progress callback");
        var skip=new FileJob(WorkKind.Copy,new[]{source},destination){Policy=Collision.Skip};
        Check(skip.Conflicts && !Execute(skip) && File.Exists(source),"skip conflict");
        var both=new FileJob(WorkKind.Copy,new[]{source},destination){Policy=Collision.Both};
        Check(Execute(both) && Directory.GetFiles(destination).Length==2,"keep both creates another file");
        string moved=Path.Combine(destination,"first.png");
        Check(Execute(new FileJob(WorkKind.Move,new[]{moved},renamed)) && !File.Exists(moved) &&
            File.Exists(Path.Combine(renamed,"first.png")),"Shell STA move");
        var recycle=new FileJob(WorkKind.Recycle,new[]{source});
        var sink=new Desktop.Progress(recycle);
        Check(sink.PreDeleteItem(0,IntPtr.Zero)<0 && sink.Blocked && File.Exists(source),"permanent deletion veto");
        Check(new Desktop.Progress(recycle).PreDeleteItem(0x80,IntPtr.Zero)==0,"accept a recycle proposal");

        settings.SaveLanguage("zh");settings.SaveFolders(new[]{new Tab(root),new Tab(destination)});
        using var host=new Panel{Size=new Size(2800,1800)};
        using var f=new MainForm(settings,null,1f);
        f.TopLevel=false;host.Controls.Add(f);f.Size=new Size(1280,780);f.Visible=true;Pump(340);WaitFor(f);
        var g=f.Grid;
        Entry first=g.Items.Single(x=>x.Name=="first.png"),last=g.Items.Single(x=>x.Name=="last.png");
        int requests=0;
        using var release=new ManualResetEventSlim();
        f.Launch=x=>{Interlocked.Increment(ref requests);release.Wait(3500);};
        void Down(int n){var r=g.Cell(n);Pointer(g,"OnMouseDown",r.Left+20,r.Top+20);}
        void Up(int n){var r=g.Cell(n);Pointer(g,"OnMouseUp",r.Left+20,r.Top+20);}
        void Click(int n){Down(n);Up(n);}
        var srcCase=FileJob.NameItem(destination,null,"case-a");
        Check(Path.GetFileName(FileJob.NameItem(destination,srcCase,"CASE-A"))=="CASE-A","case-only folder rename");
        g.MarkAll();Pump(55);
        Snapshot(f,"selected");
        var bar=Desc(f).OfType<ToolStrip>().Single(x=>x!=f.Library);
        Check(bar.Visible && bar.Items.Cast<ToolStripItem>().Count(i=>i.Placement==ToolStripItemPlacement.Main && i.Available)==5,"action bar fits five actions");
        g.ClearSelection();
        Click(1);
        Check(requests==0 && g.Current==first,"single selects");
        Click(1);
        for(int j=0;j<5;j++)Click(1);
        Until(()=>requests==1,"one launch");
        f.OpenFile(first);Pump(45);
        Check(requests==1,"double and five rapid clicks only launch once");
        Snapshot(f,"opening");
        g.Quick=true;
        Click(2);Click(2);
        Until(()=>requests==2,"second launch");
        Check(requests==2,"quick mode independent file, double suppressed");
        release.Set();Pump(140);
        f.OpenFile(first);Pump(20);
        Check(requests==2,"still blocked during cooldown");
        Down(3);Up(2);
        Check(requests==2,"cancel click on a different card");
        Down(3);g.SetCardSize(3);Up(3);
        Check(requests==2,"zoom cancels a pending gesture");
        g.SetCardSize(2);
        g.Choose(first,Keys.None);g.Choose(last,Keys.Control);
        Check(g.SelectedCount==2 && g.Chosen.Contains(last),"Ctrl multiselect");
        g.Choose(g.Items[3],Keys.Shift);
        Check(g.SelectedCount==2 && g.Chosen.Contains(last),"Shift range");
        g.MarkAll();Pump(40);
        Check(g.SelectedCount==4,"select all");
        Snapshot(f,"multiple");
        var end=g.Cell(1);
        Pointer(g,"OnMouseDown",2,3);Pointer(g,"OnMouseMove",end.Right-3,end.Bottom-2);
        Pointer(g,"OnMouseUp",end.Right-3,end.Bottom-2);
        Check(g.SelectedCount==2 && requests==2,"marquee selects without launching");
        g.ClearSelection();Click(0);WaitFor(f);Click(0);Pump(70);
        Check(f.Active.Current==inside && requests==2,"quick-mode folder consumes the second click");
        f.Back();WaitFor(f);
        Check(f.Active.Current==root,"back after quick entry");
        g.Quick=false;Click(1);GridKey(g,Keys.Enter);Pump(60);
        Check(requests==2,"keyboard and pointer share the same gate");
        int previous=requests;
        g.Choose(g.Items[3],Keys.None);
        f.ManageKey(Keys.Enter,true);Pump(55);
        Check(requests==previous,"autorepeat Enter ignored");
        g.MarkAll();
        f.Size=new Size(UI.Px(675),UI.Px(660));Pump(30);
        Check(bar.Items.Cast<ToolStripItem>().Count(i=>i.Placement==ToolStripItemPlacement.Main && i.Available)==5,"actions fit a compact Chinese window");
        f.Size=new Size(1200,740);
        g.ClearSelection();
        f.Switch(f.Tabs[1]);
        Check(g.SelectedCount==0,"tab switch drops old selection");
    }
}
