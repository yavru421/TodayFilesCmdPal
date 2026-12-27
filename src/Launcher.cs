using System.Diagnostics;
using System.Runtime.InteropServices;

namespace TodayFilesCmdPal;

public static class FileLauncher
{
    public const string ChromePath = @"C:\Program Files\Google\Chrome\Application\chrome.exe";
    public const string VlcPath = @"C:\Program Files\VideoLAN\VLC\vlc.exe";

    public static (string Binary, string Arguments) ResolveLaunchCommand(
        string fullPath,
        MediaKind kind,
        string pdfImageViewer = "chrome",
        string videoPlayer = "vlc")
    {
        return kind switch
        {
            MediaKind.Pdf or MediaKind.Image
                when string.Equals(pdfImageViewer, "chrome", StringComparison.OrdinalIgnoreCase) && File.Exists(ChromePath)
                => (ChromePath, $"\"{fullPath}\""),
            MediaKind.Video
                when string.Equals(videoPlayer, "vlc", StringComparison.OrdinalIgnoreCase) && File.Exists(VlcPath)
                => (VlcPath, $"\"{fullPath}\""),
            _ => (fullPath, string.Empty)
        };
    }

    public static void OpenPrimary(string fullPath, MediaKind kind, TodayFilesOptions? options = null)
    {
        var pdfViewer = options?.PdfImageViewer ?? "chrome";
        var videoPlayer = options?.VideoPlayer ?? "vlc";
        var (binary, args) = ResolveLaunchCommand(fullPath, kind, pdfViewer, videoPlayer);
        var psi = new ProcessStartInfo
        {
            FileName = binary,
            Arguments = args,
            UseShellExecute = string.IsNullOrEmpty(args)
        };
        Process.Start(psi);
    }

    public static void OpenContainingFolder(string fullPath)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = "explorer.exe",
            Arguments = $"/select,\"{fullPath}\"",
            UseShellExecute = true
        });
    }

    public static void OpenDefaultApp(string fullPath)
    {
        Process.Start(new ProcessStartInfo
        {
            FileName = fullPath,
            UseShellExecute = true
        });
    }

    public static bool CopyTextToClipboard(string text)
    {
        if (!OpenClipboard(IntPtr.Zero))
            return false;

        try
        {
            EmptyClipboard();
            var bytes = (text.Length + 1) * sizeof(char);
            var hGlobal = GlobalAlloc(GMEM_MOVEABLE, (UIntPtr)bytes);
            if (hGlobal == IntPtr.Zero)
                return false;

            var ptr = GlobalLock(hGlobal);
            if (ptr == IntPtr.Zero)
                return false;

            try
            {
                Marshal.Copy(text.ToCharArray(), 0, ptr, text.Length);
                Marshal.WriteInt16(ptr, text.Length * sizeof(char), 0);
            }
            finally
            {
                GlobalUnlock(hGlobal);
            }

            return SetClipboardData(CF_UNICODETEXT, hGlobal) != IntPtr.Zero;
        }
        finally
        {
            CloseClipboard();
        }
    }

    private const uint CF_UNICODETEXT = 13;
    private const uint GMEM_MOVEABLE = 0x0002;

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool OpenClipboard(IntPtr hWndNewOwner);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool CloseClipboard();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EmptyClipboard();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetClipboardData(uint uFormat, IntPtr hMem);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalAlloc(uint uFlags, UIntPtr dwBytes);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr GlobalLock(IntPtr hMem);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalUnlock(IntPtr hMem);
}
