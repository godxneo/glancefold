using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace GlanceFold;

// Widths and heights are in device pixels. Measure and paint each line with
// identical flags so spaces, ampersands and unbroken names survive wrapping.
internal sealed class CardCaption
{
    internal const TextFormatFlags Flags = TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix |
        TextFormatFlags.PreserveGraphicsClipping;
    internal readonly Font Font;
    internal readonly string[] Lines;
    internal readonly int LineHeight;
    internal int Height => Lines.Length * LineHeight;

    internal CardCaption(Font font, string[] lines, int lineHeight)
    {
        Font=font;
        Lines=lines;
        LineHeight=lineHeight;
    }

    internal void Draw(Graphics graphics, Rectangle area, Color color)
    {
        area.Height=LineHeight;
        foreach (var line in Lines)
        {
            TextRenderer.DrawText(graphics,line,Font,area,color,Flags);
            area.Y+=LineHeight;
        }
    }
}

internal sealed class CardCaptions : IDisposable
{
    readonly Font regular, compact;
    internal readonly Font Detail;
    internal readonly int Width, Side, Top, Bottom, Separation, DetailHeight, Minimum;
    readonly int normalLine, compactLine;
    readonly ConditionalWeakTable<Entry,CardCaption> cache = new();
    // Adjacent photos and versions often share the same long prefix.
    // Keep only a small, bounded set of intermediate wrap measurements.
    readonly Dictionary<string,Size> regularParts=new(), compactParts=new();
    readonly ConditionalWeakTable<Entry,CardCaption>.CreateValueCallback measure;

    internal CardCaptions(int size, int cardWidth, bool detailName=false)
    {
        Font Make(int px, FontStyle style) =>
            new Font("Microsoft YaHei UI",UI.Px(px),style,GraphicsUnit.Pixel);
        regular=Make(new[]{12,13,14,17,19}[size],detailName?FontStyle.Regular:FontStyle.Bold);
        compact=Make(new[]{12,12,12,14,15}[size],FontStyle.Bold);
        Detail=Make(new[]{11,11,12,13,14}[size],FontStyle.Regular);
        int HeightOf(Font font) => Math.Max(font.Height,Measure("文件 Agjp",font).Height) + UI.Px(1);
        normalLine=HeightOf(regular);
        compactLine=HeightOf(compact);
        DetailHeight=HeightOf(Detail);
        Side=UI.Px(size==0 ? 8 : 10);
        Width=Math.Max(1,cardWidth-2*Side);
        Top=UI.Px(7);
        Bottom=UI.Px(8);
        Separation=UI.Px(5);
        Minimum=Math.Max(UI.Px(82),AreaHeight(normalLine*2));
        measure=entry=>Fit(entry.Name);
    }

    int AreaHeight(int title) => Top+title+Separation+DetailHeight+Bottom;
    internal int BodyHeight(CardCaption caption) => Math.Max(Minimum,AreaHeight(caption.Height));
    internal CardCaption For(Entry entry) => cache.GetValue(entry,measure);

    static Size Measure(string s,Font font) => TextRenderer.MeasureText(s,font,new Size(32767,32767),CardCaption.Flags);

    Size MeasurePart(string text,Font font)
    {
        var parts=font==regular ? regularParts : compactParts;
        if (parts.TryGetValue(text,out var size)) return size;
        if (parts.Count>=512) parts.Clear();
        return parts[text]=Measure(text,font);
    }

    // .NET Framework's text elements include surrogate pairs and combining marks.
    // Also join emoji modifiers, regional indicator pairs and ZWJ sequences.
    static int[] Boundaries(string s)
    {
        int[] values=StringInfo.ParseCombiningCharacters(s);
        int count=0, regional=0;
        foreach (int i in values)
        {
            int c=char.IsSurrogatePair(s,i) ? char.ConvertToUtf32(s,i) : s[i];
            regional=c>=0x1f1e6 && c<=0x1f1ff ? regional+1 : 0;
            if (i!=0 && (c==0x200d || s[i-1]==0x200d || (c>=0x1f3fb && c<=0x1f3ff) ||
                (regional!=0 && regional%2==0))) continue;
            values[count++]=i;
        }
        Array.Resize(ref values,count+1);
        values[count]=s.Length;
        return values;
    }

    static bool BreakAfter(char c) => char.IsWhiteSpace(c) || c=='_' || c=='-' || c=='.' || c=='、';

    // Prefer a nearby word boundary. Never discard separator characters.
    static int BreakAt(string text,int[] boundaries,int start,int fit,int end)
    {
        if (fit==end || fit<=start+1) return fit;
        int dot=text.LastIndexOf('.');
        // Keep an extension attached to part of the stem and avoid splitting
        // a trailing date, word or serial at the last character.
        int max=fit;
        if (dot>0 && text.Length-dot<=10 && boundaries[fit]>=dot && dot>boundaries[start+1])
        {
            int index=Array.BinarySearch(boundaries,dot);
            if (index>start+1 && index<=fit) max=index-1;
        }
        int floor=Math.Max(start+1,fit-Math.Max(3,(fit-start)/3));
        int alternative=-1;
        for (int i=max;i>=floor;i--)
        {
            int index=boundaries[i];
            char prev=text[index-1], next=text[index];
            if (BreakAfter(prev) || next=='（' || next=='(' || next=='【') return i;
            if (alternative<0 && ((char.IsLower(prev) && char.IsUpper(next)) ||
                char.IsDigit(prev)!=char.IsDigit(next))) alternative=i;
        }
        if (alternative>0) return alternative;
        if (max>=start+3 && (end-max==1 || text[boundaries[max]-1]=='（' ||
            text[boundaries[max]-1]=='(' || "，。）》】、".Contains(text[boundaries[max]].ToString()))) max--;
        return max;
    }

    internal CardCaption Fit(string name)
    {
        var full=Measure(name,regular);
        if (full.Width<=Width)
            return new CardCaption(regular,new[]{name},Math.Max(normalLine,full.Height));
        var breaks=Boundaries(name);
        int end=breaks.Length-1;

        CardCaption Wrap(Font font,int lineHeight,bool twoOnly)
        {
            var lines=new List<string>();
            int start=0;
            var rest=font==regular ? full : Measure(name,font);
            while (start<end)
            {
                int pos=breaks[start];
                if (rest.Width<=Width)
                {
                    lines.Add(name.Substring(pos));
                    lineHeight=Math.Max(lineHeight,rest.Height);
                    break;
                }
                if (twoOnly && lines.Count==1) return null;
                int lo=start+1, hi=end-1;
                // The next line is never empty, even for a single wide grapheme.
                while (lo<hi)
                {
                    int mid=lo+(hi-lo+1)/2;
                    if (MeasurePart(name.Substring(pos,breaks[mid]-pos),font).Width<=Width) lo=mid;
                    else hi=mid-1;
                }
                int next=BreakAt(name,breaks,start,lo,end);
                string part=name.Substring(pos,breaks[next]-pos);
                lineHeight=Math.Max(lineHeight,MeasurePart(part,font).Height);
                lines.Add(part);
                start=next;
                if (start<end) rest=MeasurePart(name.Substring(breaks[start]),font);
            }
            return new CardCaption(font,lines.ToArray(),lineHeight);
        }
        if (regular.Size==compact.Size) return Wrap(regular,normalLine,false);
        // Only reduce the type size for names that would need more than two lines.
        if (full.Width<=2*Width)
        {
            var normal=Wrap(regular,normalLine,true);
            if (normal!=null) return normal;
        }
        return Wrap(compact,compactLine,false);
    }

    public void Dispose()
    {
        regularParts.Clear();
        compactParts.Clear();
        regular.Dispose();
        compact.Dispose();
        Detail.Dispose();
    }
}
