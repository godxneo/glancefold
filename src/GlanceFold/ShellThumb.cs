using System;
using System.Drawing;
using System.Runtime.InteropServices;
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
			using Bitmap original = Image.FromHbitmap(phbm);
			return new Bitmap(original);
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
