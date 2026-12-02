using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media.Imaging;

namespace FolderCompass.Services;

public class FileIconService
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SHFILEINFO
    {
        public IntPtr hIcon;
        public int iIcon;
        public uint dwAttributes;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string szDisplayName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)] public string szTypeName;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr SHGetFileInfo(string pszPath, uint dwFileAttributes,
        ref SHFILEINFO psfi, uint cbSizeFileInfo, uint uFlags);

    [DllImport("user32.dll")]
    private static extern bool DestroyIcon(IntPtr hIcon);

    private const uint SHGFI_ICON = 0x000000100;
    private const uint SHGFI_SMALLICON = 0x000000001;
    private const uint SHGFI_USEFILEATTRIBUTES = 0x000000010;
    private const uint FILE_ATTRIBUTE_NORMAL = 0x00000080;
    private const uint FILE_ATTRIBUTE_DIRECTORY = 0x00000010;

    private readonly Dictionary<string, BitmapSource?> _cache = new();

    public BitmapSource? GetIcon(string path, bool isDirectory)
    {
        var key = isDirectory ? "dir" : Path.GetExtension(path).ToLowerInvariant();
        if (_cache.TryGetValue(key, out var cached)) return cached;

        var shinfo = new SHFILEINFO();
        var attrs = isDirectory ? FILE_ATTRIBUTE_DIRECTORY : FILE_ATTRIBUTE_NORMAL;
        var name = isDirectory ? "folder" : Path.GetExtension(path);
        if (string.IsNullOrEmpty(name)) name = Path.GetFileName(path);

        var res = SHGetFileInfo(name, attrs, ref shinfo,
            (uint)Marshal.SizeOf(shinfo), SHGFI_ICON | SHGFI_SMALLICON | SHGFI_USEFILEATTRIBUTES);

        BitmapSource? img = null;
        if (res != IntPtr.Zero && shinfo.hIcon != IntPtr.Zero)
        {
            img = Imaging.CreateBitmapSourceFromHIcon(shinfo.hIcon, Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
            img.Freeze();
            DestroyIcon(shinfo.hIcon);
        }
        _cache[key] = img;
        return img;
    }
}