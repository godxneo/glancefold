using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Drawing.Imaging;
namespace GlanceFold;
internal static class ShellThumb
{
	private struct SIZE
	{
		public int cx;

		public int cy;
	}

	[ComImport]
	[Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b")]
	[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
	private interface IShellItemImageFactory
	{
		[PreserveSig]
		int GetImage(SIZE size, int flags, out IntPtr phbm);
	}

	[DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = false)]
	private static extern void SHCreateItemFromParsingName(string path, IntPtr pbc, ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory factory);

	[DllImport("gdi32.dll")]
	private static extern bool DeleteObject(IntPtr hObject);

	[StructLayout(LayoutKind.Sequential)]
	private struct BITMAP { public int bmType,bmWidth,bmHeight,bmWidthBytes; public short bmPlanes,bmBitsPixel; public IntPtr bmBits; }
	[StructLayout(LayoutKind.Sequential)]
	private struct BITMAPINFOHEADER
	{
		public uint biSize; public int biWidth,biHeight;
		public short biPlanes,biBitCount;
		public uint biCompression,biSizeImage;
		public int biXPelsPerMeter,biYPelsPerMeter;
		public uint biClrUsed,biClrImportant;
	}
	[DllImport("gdi32.dll")]
	private static extern int GetObject(IntPtr h, int size, ref BITMAP bm);
	[DllImport("gdi32.dll")]
	private static extern IntPtr CreateCompatibleDC(IntPtr hdc);
	[DllImport("gdi32.dll")]
	private static extern bool DeleteDC(IntPtr hdc);
	// BITMAPINFO is BITMAPINFOHEADER followed by a colour table; for
	// 32bpp BI_RGB there is no table, so the header alone is the struct.
	[DllImport("gdi32.dll")]
	private static extern int GetDIBits(IntPtr hdc,IntPtr hbmp,uint start,uint lines,
		byte[] bits,ref BITMAPINFOHEADER bmi,uint usage);

	// Row in the source DIB for destination row y. Top-down DIBs store
	// the top row first; bottom-up DIBs store the bottom row first.
	internal static int SourceRow(int y,int height,bool topDown)=>topDown?y:height-1-y;

	// Copy 32bpp BGRA rows into a top-down buffer with dstStride bytes per
	// row, un-premultiplying alpha. A thumbnail whose alpha is uniformly
	// zero (RGBX video frames) is treated as opaque instead of invisible.
	internal static byte[] ConvertRows(byte[] src,int srcStride,int width,int height,bool topDown,int dstStride)
	{
		var dst=new byte[dstStride*height];
		bool anyAlpha=false;
		for(int y=0;y<height&&!anyAlpha;y++)
			for(int x=0;x<width;x++)
				if(src[y*srcStride+x*4+3]!=0){anyAlpha=true;break;}
		for(int y=0;y<height;y++){
			int s=SourceRow(y,height,topDown)*srcStride,d=y*dstStride;
			for(int x=0;x<width;x++){
				int i=s+x*4,o=d+x*4;
				byte b=src[i],g=src[i+1],r=src[i+2],a=anyAlpha?src[i+3]:(byte)255;
				if(a>0&&a<255){
					r=(byte)Math.Min(255,(r*255+a/2)/a);
					g=(byte)Math.Min(255,(g*255+a/2)/a);
					b=(byte)Math.Min(255,(b*255+a/2)/a);
				}
				dst[o]=b;dst[o+1]=g;dst[o+2]=r;dst[o+3]=a;
			}
		}
		return dst;
	}

	// True when no pixel needs its alpha preserved: every alpha byte is
	// the same opaque value (255, or 0 for RGBX video frames). Photo and
	// video handler thumbnails are opaque like this; icons have mixed
	// or partial alpha around their edges.
	internal static bool IsOpaque(byte[] src,int srcStride,int width,int height)
	{
		byte first=src[3];
		if(first!=0&&first!=255) return false;
		for(int y=0;y<height;y++)
			for(int x=0;x<width;x++)
				if(src[y*srcStride+x*4+3]!=first) return false;
		return true;
	}

	// Orientation differs by source, verified on a real machine:
	// Image.FromHbitmap (the pre-v1.11 path) shows opaque photo/video
	// thumbnails upright but drops alpha, turning transparent icon
	// edges black/white. Copying DIB rows preserves icon alpha and
	// keeps icons upright, yet the same copy flips opaque media
	// thumbnails (video and some PNG/WEBP covers upside down), however
	// the row order is requested. So split by alpha profile: opaque
	// thumbnails go through FromHbitmap, where alpha loss is harmless;
	// only thumbnails that actually use transparency take the DIB
	// copy. Within that copy, square bitmaps are icons (upright as
	// copied) while non-square bitmaps are media with an alpha channel
	// (flipped as copied, so flip them back). GetDIBits with a
	// negative biHeight supplies the rows used for classification and
	// for the transparent copy.
	internal static bool CopyKeepsRowOrder(int width,int height)=>width==height;
	static Bitmap FromHbitmapAlpha(IntPtr h)
	{
		var bm=new BITMAP();
		if(GetObject(h,Marshal.SizeOf<BITMAP>(),ref bm)==0)
			using(Bitmap f=Image.FromHbitmap(h)) return new Bitmap(f);
		int width=bm.bmWidth,height=Math.Abs(bm.bmHeight);
		if(width<=0||height<=0||width>16384||height>16384||(long)width*height>67108864L)
			using(Bitmap f=Image.FromHbitmap(h)) return new Bitmap(f);
		var bmi=new BITMAPINFOHEADER{biSize=(uint)Marshal.SizeOf<BITMAPINFOHEADER>(),
			biWidth=width,biHeight=-height,biPlanes=1,biBitCount=32,biCompression=0};
		var src=new byte[width*height*4];
		IntPtr dc=CreateCompatibleDC(IntPtr.Zero);
		int rows=0;
		try{ if(dc!=IntPtr.Zero) rows=GetDIBits(dc,h,0,(uint)height,src,ref bmi,0); }
		finally{ if(dc!=IntPtr.Zero) DeleteDC(dc); }
		if(rows!=height||IsOpaque(src,width*4,width,height))
			using(Bitmap f=Image.FromHbitmap(h)) return new Bitmap(f);
		var bmp=new Bitmap(width,height,PixelFormat.Format32bppArgb);
		var data=bmp.LockBits(new Rectangle(0,0,width,height),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
		bool locked=true;
		try{
			if(data.Stride<width*4){locked=false;bmp.UnlockBits(data);bmp.Dispose();
				using(Bitmap f=Image.FromHbitmap(h)) return new Bitmap(f);}
			byte[] dst=ConvertRows(src,width*4,width,height,CopyKeepsRowOrder(width,height),data.Stride);
			Marshal.Copy(dst,0,data.Scan0,dst.Length);
		} finally { if(locked) bmp.UnlockBits(data); }
		return bmp;
	}

	public static Bitmap Get(string path, int width, int height)
	{
		IntPtr phbm = IntPtr.Zero;
		IShellItemImageFactory factory = null;
		try
		{
			Guid riid = typeof(IShellItemImageFactory).GUID;
			SHCreateItemFromParsingName(path, IntPtr.Zero, ref riid, out factory);
			var size = new SIZE { cx = width, cy = height };
			int image = factory.GetImage(size, 1, out phbm);
			
			if (image != 0 || phbm == IntPtr.Zero)
			{
				return null;
			}
			return FromHbitmapAlpha(phbm);
		}
		catch
		{
			return null;
		}
		finally
		{
			if (factory != null) Marshal.ReleaseComObject(factory);
			if (phbm != IntPtr.Zero)
			{
				DeleteObject(phbm);
			}
		}
	}
}
