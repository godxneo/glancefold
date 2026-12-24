using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace GlanceFold;

// Type filter for the current directory only (no index): chips narrow the
// already-scanned listing and combine with the search text.
internal static class TypeFilters
{
    // Index 0 = all; the rest map to Scanner kinds. Programs/other show under all.
    internal static readonly string[] Kinds = { null, "文件夹", "图片", "视频", "音频", "文档" };
    internal static readonly string[] Keys =
        { "filterAll", "filterFolders", "filterImages", "filterVideo", "filterMusic", "filterDocs" };

    internal static bool Matches(Entry entry, int filter) =>
        filter <= 0 || filter >= Kinds.Length || entry.Kind == Kinds[filter];

    internal static int[] Counts(IEnumerable<Entry> entries)
    {
        var counts = new int[Kinds.Length];
        foreach (var entry in entries)
        {
            counts[0]++;
            int index = Array.IndexOf(Kinds, entry.Kind);
            if (index > 0) counts[index]++;
        }
        return counts;
    }
}

internal sealed class FilterButton:Button
{
    bool hover;
    internal FilterButton(){DoubleBuffered=true;}
    protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);if(!hover){hover=true;Invalidate();}}
    protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);if(hover){hover=false;Invalidate();}}
    protected override void OnPaint(PaintEventArgs e)
    {
        var g=e.Graphics;
        using var outside=new SolidBrush(Parent?.BackColor??Color.White);
        g.FillRectangle(outside,ClientRectangle);
        var state=g.Save();
        g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
        var face=ClientRectangle;
        if(Focused&&ShowFocusCues)
        {
            BarArt.Round(g,face,UI.Ink,Height/2);
            face.Inflate(-BarArt.Edge,-BarArt.Edge);
        }
        var color=hover?
            Color.FromArgb(BackColor.R*94/100,BackColor.G*94/100,BackColor.B*94/100):BackColor;
        BarArt.Round(g,face,color,face.Height/2);
        g.Restore(state);
        BarArt.Text(g,Text,Font,ClientRectangle,ForeColor,true);
    }
}

internal sealed partial class MainForm
{
    internal readonly FlowLayoutPanel FilterBar = new FlowLayoutPanel
    {
        Dock = DockStyle.Fill, Margin = Padding.Empty, WrapContents = false,
        BackColor = Color.White, Padding = new Padding(UI.Px(10), UI.Px(4), UI.Px(10), UI.Px(2))
    };
    internal readonly Button[] FilterChips = new Button[TypeFilters.Kinds.Length];

    void InitFilter()
    {
        for (int i = 0; i < FilterChips.Length; i++)
        {
            int index = i;
            var chip = new FilterButton
            {
                AutoSize = false,
                FlatStyle = FlatStyle.Flat, UseMnemonic = false, TabStop = true,
                Margin = new Padding(0, 0, UI.Px(6), 0),
                Padding = new Padding(UI.Px(8), UI.Px(2), UI.Px(8), UI.Px(2)),
                Font = new Font("Microsoft YaHei UI", UI.Px(13), FontStyle.Regular, GraphicsUnit.Pixel),
                Cursor = Cursors.Hand
            };
            chip.FlatAppearance.BorderSize = 0;
            chip.Click += (_, _) => SetFilter(index);
            FilterChips[i] = chip;
            FilterBar.Controls.Add(chip);
        }
        FilterBar.SizeChanged+=(_,_)=>FitFilters();
        RefreshFilter(new int[TypeFilters.Kinds.Length]);
    }

    internal void SetFilter(int filter)
    {
        if (filter < 0 || filter >= TypeFilters.Kinds.Length) return;
        if (Active.TypeFilter == filter) { Grid.Focus(); return; }
        Active.TypeFilter = filter;
        SaveSession();
        Render(0);
        Grid.Focus();
    }

    // Counts reflect the search text, so each chip shows its result size.
    void RefreshFilter(int[] counts)
    {
        for (int i = 0; i < FilterChips.Length; i++)
        {
            var chip = FilterChips[i];
            string label = W.Get(TypeFilters.Keys[i]);
            string text = label + " " + counts[i];
            if (chip.Text != text) chip.Text = text;
            chip.AccessibleName = label + " (Alt+" + (i + 1) + ")";
            bool selected = Active.TypeFilter == i;
            chip.BackColor = selected ? UI.Accent : Color.FromArgb(238,242,246);
            chip.ForeColor = selected ? Color.White : UI.Muted;
            
        }
        FitFilters();
    }

    bool fittingFilters;
    void FitFilters()
    {
        if(fittingFilters||FilterBar.Width<UI.Px(310)||FilterChips[0]==null)return;
        fittingFilters=true;
        FilterBar.SuspendLayout();
        try
        {
            int gap=UI.Px(6),pad=UI.Px(12),h=UI.Px(28);
            int available=FilterBar.Width-2*pad;
            int[] widths=FilterChips.Select(b=>BarArt.Width(b.Text,b.Font)+UI.Px(18)).ToArray();
            int total=widths.Sum()+gap*(widths.Length-1);
            int shrink=Math.Max(0,(total-available+5)/6);
            bool wrap=shrink>UI.Px(11);
            if(wrap)shrink=0;
            FilterBar.WrapContents=wrap;
            FilterBar.Padding=new Padding(pad,UI.Px(5),pad,0);
            for(int i=0;i<FilterChips.Length;i++)
            {
                var b=FilterChips[i];
                b.Margin=new Padding(0,0,i==FilterChips.Length-1?0:gap,gap);
                b.Size=new Size(widths[i]-shrink,h);
            }
            int rows=wrap?2:1;
            int height=UI.Px(10)+h*rows+(rows-1)*gap;
            if(layout.RowStyles[2].Height!=height)
            {
                layout.RowStyles[2].Height=height;
                layout.PerformLayout();
            }
        }
        finally{FilterBar.ResumeLayout(true);fittingFilters=false;}
    }
}
