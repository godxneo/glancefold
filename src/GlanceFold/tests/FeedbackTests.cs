using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using System.Reflection;
using GlanceFold;
using Tab=GlanceFold.Tab;

internal static partial class GalleryTests
{
    static void FeedbackTests()
    {
        L10n.Load("zh");
        float old=UI.Scale;
        try {StartupTests();CoverTests();}
        finally {UI.Scale=old;L10n.Load("zh");}
    }

    // Never read or modify the user's real startup entries during regression tests.
    static void StartupTests()
    {
        const string path=@"C:\My Tools\旅行\GlanceFold.exe";
        const string expected="\""+path+"\"";
        string entry=null;
        int writes=0;
        var option=new StartupOption(path,()=>entry,value=>{entry=value;writes++;});
        Check(!option.Enabled && option.Apply(false)==null && writes==0,"startup opt-in only");
        Check(option.Apply(true)==null && entry==expected && writes==1,"startup exact quoted Unicode path");
        Check(option.Enabled && option.Apply(true)==null && writes==1,"startup idempotent");
        var reopened=new StartupOption(path,()=>entry,value=>entry=value);
        Check(reopened.Enabled && reopened.Apply(false)==null && entry==null,"read back and disable startup");
        entry="\"C:\\old\\GlanceFold.exe\"";
        var moved=new StartupOption(path,()=>entry,value=>entry=value);
        Check(moved.OtherCopy && moved.Apply(false)==null && entry.Contains("old"),"leave old copy intact unless opted in");
        Check(moved.Apply(true)==null && entry==expected,"explicitly retarget to current path");
        entry="other app";
        Check(moved.Apply(false)!=null && entry=="other app","never delete an entry changed externally");
        var other=new StartupOption(path,()=>entry,value=>entry=value);
        Check(other.Error!=null && other.Apply(true)!=null && entry=="other app","protect an unrelated entry");
        var denied=new StartupOption(path,()=>throw new UnauthorizedAccessException(),value=>throw new Exception());
        Check(denied.Error!=null && denied.Apply(true)!=null,"read denied is recoverable");
        var locked=new StartupOption(path,()=>null,value=>throw new IOException());
        Check(locked.Apply(true)!=null && !locked.Enabled,"write denied is recoverable");
        var tooLong=new StartupOption(@"C:\"+new string('A',256)+@"\GlanceFold.exe",()=>null,value=>throw new Exception());
        Check(tooLong.Apply(true)!=null,"length limit including quotes");
        var prefs=Preferences.Parse("True,False,True,False,True,7,128");
        entry=null;writes=0;
        var edited=new StartupOption(path,()=>entry,value=>{entry=value;writes++;});
        UI.Scale=1.5f;
        using var host=new Panel{Size=new Size(1500,1200)};
        foreach(string lang in L10n.Codes)
        {
            L10n.Load(lang);
            using var f=Dialogs.SettingsForm(prefs,edited,out var result);
            f.TopLevel=false;host.Controls.Add(f);f.Visible=true;Pump(15);
            var box=Desc(f).OfType<CheckBox>().Single(c=>c.Name=="Startup");
            Check(!box.Checked && box.Enabled && !string.IsNullOrWhiteSpace(box.Text)
                && !f.Controls.Cast<Control>().Any(c=>c!=box && c.Bounds.IntersectsWith(box.Bounds))
                && Inside(f,box) && TextRenderer.MeasureText(box.Text,box.Font).Width+UI.Px(22)<=box.Width
                && result().Encode()==prefs.Encode(),"settings layout and legacy format "+lang);
            if(lang=="zh")
            {
                var palette=Desc(f).OfType<SwatchCombo>().Single();
                Check(palette.Items.Count==7 && palette.Items.Cast<SwatchItem>().Take(6).Select(i=>i.Color.ToArgb()).SequenceEqual(UiPrefs.BgPresets),"six background swatches");
                var initial=new UiPrefs{BgArgb=unchecked((int)0xFFE3DBFE)};
                using var custom=Dialogs.SettingsForm(prefs,edited,out _,initial,out var uiResult);
                var chooser=Desc(custom).OfType<SwatchCombo>().Single();
                Check(chooser.SelectedIndex==6 && chooser.SelectedItem is SwatchItem sw && sw.Name.Contains("#E3DBFE") && sw.Color.ToArgb()==initial.BgArgb && uiResult().BgArgb==initial.BgArgb,"custom swatch label and color");
                // Background live preview: preset selection previews at
                // once, Cancel restores the original, OK keeps the preview.
                var previews=new List<int>();
                using(var pf=Dialogs.SettingsForm(prefs,edited,out _,new UiPrefs{BgArgb=UiPrefs.BgPresets[3]},out var previewUi,a=>previews.Add(a)))
                {
                    pf.TopLevel=false;host.Controls.Add(pf);pf.Visible=true;Pump(15);
                    Desc(pf).OfType<SwatchCombo>().Single().SelectedIndex=2;
                    Check(previews.Count>0&&previews[previews.Count-1]==UiPrefs.BgPresets[2]
                        &&previewUi().BgArgb==UiPrefs.BgPresets[2],"background preset live preview");
                    pf.DialogResult=DialogResult.Cancel;pf.Close();
                    Check(previews[previews.Count-1]==UiPrefs.BgPresets[3],"settings cancel restores background preview");
                }
                previews.Clear();
                using(var pf=Dialogs.SettingsForm(prefs,edited,out _,new UiPrefs{BgArgb=UiPrefs.BgPresets[3]},out var okUi,a=>previews.Add(a)))
                {
                    pf.TopLevel=false;host.Controls.Add(pf);pf.Visible=true;Pump(15);
                    Desc(pf).OfType<SwatchCombo>().Single().SelectedIndex=5;
                    pf.DialogResult=DialogResult.OK;pf.Close();
                    Check(previews[previews.Count-1]==UiPrefs.BgPresets[5]
                        &&okUi().BgArgb==UiPrefs.BgPresets[5],"settings OK keeps previewed background");
                }
                var closeBox=Desc(f).OfType<ComboBox>().Single(c=>c.Name=="CloseAction");
                Check(closeBox.Items.Count==2 && closeBox.SelectedIndex==0 && Inside(f,closeBox),
                    "close action defaults to exit");
                using(var cf=Dialogs.SettingsForm(prefs,edited,out _,new UiPrefs{CloseToTray=true},out var closeUi))
                {
                    var combo=Desc(cf).OfType<ComboBox>().Single(c=>c.Name=="CloseAction");
                    Check(combo.SelectedIndex==1 && closeUi().CloseToTray, "close action tray selection");
                    combo.SelectedIndex=0;
                    Check(!closeUi().CloseToTray, "close action back to exit");
                }
                var hotkeyButton=Desc(f).OfType<Button>().Single(c=>c.Name=="Hotkey");
                var hotkeyOff=Desc(f).OfType<Button>().Single(c=>c.Name=="HotkeyOff");
                Check(hotkeyButton.Text==W.Get("hotkeySet") && Inside(f,hotkeyButton)
                    && hotkeyOff.Text==W.Get("hotkeyOff") && !hotkeyOff.Enabled
                    && Inside(f,hotkeyOff)
                    && Desc(f).OfType<Button>().Count(c=>c.Text==W.Get("hotkeyOff"))==1,
                    "hotkey unset by default, one disable button only");
                Snapshot(f,"settings-zh");
                var list=Desc(f).OfType<ComboBox>().Single(x=>x.Items.Count==10);
                list.SelectedIndex=9;
                Check(result().Seconds==10 && result().CacheMB==128,"change cooldown without resetting cache");
            }
            box.Checked=true;
            f.DialogResult=DialogResult.Cancel;
            f.Close();
        }
        Check(writes==0,"cancel does not register startup");
        L10n.Load("zh");
        using var ok=Dialogs.SettingsForm(prefs,edited,out _);
        ok.TopLevel=false;host.Controls.Add(ok);ok.Visible=true;Pump(20);
        ((CheckBox)ok.Controls["Startup"]).Checked=true;
        ok.DialogResult=DialogResult.OK;ok.Close();
        Check(writes==1 && entry==expected,"settings OK writes exactly once");
    }

    static void CoverTests()
    {
        string dir=Folder("icon-proof");
        string office=Folder(@"icon-proof\Office"),links=Folder(@"icon-proof\Office Links");
        Folder(@"icon-proof\Office Empty");
        foreach(string ext in new[]{".docx",".pptx",".xlsx"})File.WriteAllText(Path.Combine(office,"Report"+ext),"sample");
        File.WriteAllText(Path.Combine(links,"Word.lnk"),"sample");
        var square=Folder(@"icon-proof\Square");
        var portrait=Folder(@"icon-proof\Portrait");
        void Sample(string file,int width,int height)
        {
            using var b=new Bitmap(width,height);
            using(var g=Graphics.FromImage(b)){
                g.Clear(Color.Navy);g.FillRectangle(Brushes.Red,0,0,width,15);
                g.FillRectangle(Brushes.Lime,0,height-15,width,15);
            }
            b.Save(file,System.Drawing.Imaging.ImageFormat.Png);
        }
        Sample(Path.Combine(square,"cover.png"),220,220);
        Sample(Path.Combine(portrait,"poster.png"),160,260);
        var tab=new Tab(dir);
        Scanner.Read(tab,dir,CancellationToken.None,tab.Items.AddRange);
        var items=tab.Items.OrderBy(t=>t.Name).ToList();
        foreach(var item in items)item.Info=Scanner.Measure(item.Path,CancellationToken.None);
        Check(items.Count==5 && items.Take(3).All(e=>Scanner.FindCover(e.Path,e.Lifetime)==null),"Office documents, empty and shortcut folders use fallback");
        foreach(float scale in new[]{1f,1.25f,1.5f,2f})
        {
            UI.Scale=scale;
            using var grid=new GalleryGrid();
            grid.CreateControl();
            grid.Bind(items,false,0,"");
            for(int i=0;i<5;i++)
            {
                grid.Size=new Size(UI.Px((int)(1400*GalleryGrid.CardFactors[i])+48),UI.Px(470));
                grid.SetCardSize(i);
                Until(()=>grid.Running==0 && grid.Cached==5,"icon fetch");
                using var image=new Bitmap(grid.Width,grid.Height);
                grid.DrawToBitmap(image,grid.ClientRectangle);
                for(int j=0;j<3;j++)
                {
                    var r=grid.Cell(j);
                    int h=UI.Px((int)Math.Round(148*GalleryGrid.CardFactors[i]));
                    // The white paper strip must span both sides of the folder. No initials.
                    Color At(double x,double y)=>image.GetPixel(r.Left+(int)(r.Width*x),r.Top+(int)(h*y));
                    if(At(.4,.37).R<245 || At(.6,.37).R<245 || At(.5,.55).R>235 || At(.5,.08).R<210)
                        throw new Exception($"folder artwork {j} {scale} {i}");
                }
                foreach(var e in items.Skip(3))
                {
                    var b=grid.Picture(e);
                    if(b==null || b.Width>b.Height || b.GetPixel(b.Width/2,3).R<225 || b.GetPixel(b.Width/2,b.Height-4).G<225)
                        throw new Exception("cropped artwork "+e.Name);
                }
                Check(true,$"folder icon and uncropped edges scale {scale} size {i}");
            }
        }
    }
}
