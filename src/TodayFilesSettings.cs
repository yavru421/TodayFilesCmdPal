using Microsoft.CommandPalette.Extensions.Toolkit;

namespace TodayFilesCmdPal;

internal sealed class TodayFilesSettingsManager : JsonSettingsManager
{
    private readonly TextSetting _watchedFolders;
    private readonly TextSetting _everythingPort;
    private readonly ChoiceSetSetting _defaultWindow;
    private readonly ChoiceSetSetting _pdfImageViewer;
    private readonly ChoiceSetSetting _videoPlayer;

    public TodayFilesSettingsManager()
    {
        var dir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "TodayFilesCmdPal");
        Directory.CreateDirectory(dir);
        FilePath = Path.Combine(dir, "settings.json");

        _watchedFolders = new TextSetting(
            key: "watchedFolders",
            label: "Watched Folders (semicolon-separated)",
            description: "Folders and drives to scan for recent PDFs, images, and videos. Leave blank to auto-detect your user folders and local drives.",
            defaultValue: string.Join(';', EverythingFilter.GetDefaultRoots()))
        {
            Multiline = true,
            Placeholder = @"C:\Users\You\Downloads\;C:\Users\You\Desktop\;D:\Projects\"
        };

        _everythingPort = new TextSetting(
            key: "everythingPort",
            label: "Everything HTTP Server Port",
            description: "Local port for Everything's built-in HTTP server (Tools -> Options -> HTTP Server).",
            defaultValue: "7999")
        {
            Placeholder = "7999"
        };

        _defaultWindow = new ChoiceSetSetting(
            key: "defaultWindow",
            label: "Default Time Window",
            description: "Initial recency window shown when opening Today's Files.",
            choices:
            [
                new ChoiceSetSetting.Choice("Last 24 Hours", "24h"),
                new ChoiceSetSetting.Choice("Today (since midnight)", "today"),
                new ChoiceSetSetting.Choice("Last 3 Days", "3days"),
                new ChoiceSetSetting.Choice("Last 7 Days", "7days")
            ]);

        _pdfImageViewer = new ChoiceSetSetting(
            key: "pdfImageViewer",
            label: "PDF & Image Viewer",
            description: "App used when pressing Enter on a PDF or image.",
            choices:
            [
                new ChoiceSetSetting.Choice("Google Chrome (fallback to default)", "chrome"),
                new ChoiceSetSetting.Choice("System Default App", "default")
            ]);

        _videoPlayer = new ChoiceSetSetting(
            key: "videoPlayer",
            label: "Video Player",
            description: "App used when pressing Enter on a video.",
            choices:
            [
                new ChoiceSetSetting.Choice("VLC Media Player (fallback to default)", "vlc"),
                new ChoiceSetSetting.Choice("System Default App", "default")
            ]);

        Settings.Add(_watchedFolders);
        Settings.Add(_everythingPort);
        Settings.Add(_defaultWindow);
        Settings.Add(_pdfImageViewer);
        Settings.Add(_videoPlayer);

        LoadSettings();
        Settings.SettingsChanged += (_, _) => SaveSettings();
    }

    public TodayFilesOptions GetOptions()
    {
        var roots = EverythingFilter.ParseRoots(_watchedFolders.Value);
        if (roots.Length == 0)
        {
            roots = EverythingFilter.GetDefaultRoots();
        }

        var port = int.TryParse(_everythingPort.Value?.Trim(), out var p) && p is > 0 and <= 65535
            ? p
            : 7999;

        var defaultWindow = string.IsNullOrWhiteSpace(_defaultWindow.Value) ? "24h" : _defaultWindow.Value!;
        var pdfViewer = string.IsNullOrWhiteSpace(_pdfImageViewer.Value) ? "chrome" : _pdfImageViewer.Value!;
        var videoPlayer = string.IsNullOrWhiteSpace(_videoPlayer.Value) ? "vlc" : _videoPlayer.Value!;

        return new TodayFilesOptions(roots, port, defaultWindow, pdfViewer, videoPlayer);
    }
}
