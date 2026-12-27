using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace TodayFilesCmdPal;

internal sealed partial class TodayFilesFilters : Filters
{
    public TodayFilesFilters(string defaultFilterId)
    {
        CurrentFilterId = defaultFilterId;
    }

    public override IFilterItem[] GetFilters() =>
    [
        new Filter { Id = "24h", Name = "Last 24 Hours" },
        new Filter { Id = "today", Name = "Today" },
        new Filter { Id = "pdfs", Name = "PDFs" },
        new Filter { Id = "images", Name = "Images" },
        new Filter { Id = "videos", Name = "Videos" },
        new Filter { Id = "3days", Name = "Last 3 Days" },
        new Filter { Id = "7days", Name = "Last 7 Days" }
    ];
}

internal sealed partial class OpenFilePrimaryCommand : InvokableCommand
{
    private readonly RecentFileEntry _entry;
    private readonly TodayFilesOptions _options;

    public OpenFilePrimaryCommand(RecentFileEntry entry, TodayFilesOptions options)
    {
        _entry = entry;
        _options = options;
        Name = entry.Kind == MediaKind.Video
            ? (options.VideoPlayer == "vlc" ? "Open in VLC" : "Open Video")
            : (options.PdfImageViewer == "chrome" ? "Open in Chrome" : "Open File");
    }

    public override CommandResult Invoke()
    {
        try
        {
            FileLauncher.OpenPrimary(_entry.FullPath, _entry.Kind, _options);
            return CommandResult.Dismiss();
        }
        catch (Exception ex)
        {
            return CommandResult.ShowToast($"Failed to open {_entry.Name}: {ex.Message}");
        }
    }
}

internal sealed partial class OpenFolderCommand : InvokableCommand
{
    private readonly string _fullPath;

    public OpenFolderCommand(string fullPath)
    {
        _fullPath = fullPath;
        Name = "Open Containing Folder";
    }

    public override CommandResult Invoke()
    {
        try
        {
            FileLauncher.OpenContainingFolder(_fullPath);
            return CommandResult.Dismiss();
        }
        catch (Exception ex)
        {
            return CommandResult.ShowToast($"Failed to open folder: {ex.Message}");
        }
    }
}

internal sealed partial class CopyPathCommand : InvokableCommand
{
    private readonly string _fullPath;

    public CopyPathCommand(string fullPath)
    {
        _fullPath = fullPath;
        Name = "Copy Full Path";
    }

    public override CommandResult Invoke()
    {
        var ok = FileLauncher.CopyTextToClipboard(_fullPath);
        return ok
            ? CommandResult.ShowToast("Copied path to clipboard")
            : CommandResult.ShowToast("Clipboard busy — try again");
    }
}

internal sealed partial class OpenDefaultAppCommand : InvokableCommand
{
    private readonly string _fullPath;

    public OpenDefaultAppCommand(string fullPath)
    {
        _fullPath = fullPath;
        Name = "Open in Default App";
    }

    public override CommandResult Invoke()
    {
        try
        {
            FileLauncher.OpenDefaultApp(_fullPath);
            return CommandResult.Dismiss();
        }
        catch (Exception ex)
        {
            return CommandResult.ShowToast($"Failed to open file: {ex.Message}");
        }
    }
}

internal sealed partial class TodayFilesPage : DynamicListPage
{
    private readonly EverythingClient _client = new();
    private readonly TodayFilesSettingsManager _settings;
    private readonly TodayFilesFilters _filters;
    private readonly object _gate = new();
    private CancellationTokenSource? _cts;
    private IListItem[] _items = [];
    private DateTime _lastRefreshUtc = DateTime.MinValue;

    public TodayFilesPage(TodayFilesSettingsManager settings)
    {
        _settings = settings;
        var initialOpts = _settings.GetOptions();
        _filters = new TodayFilesFilters(initialOpts.DefaultWindow);

        Name = "Today's Files";
        Title = "Today's Files";
        PlaceholderText = "Filter recent PDFs, images, and videos...";
        Icon = new IconInfo("\uE8E5");
        Filters = _filters;

        _filters.PropChanged += (_, _) => TriggerRefresh(SearchText, immediate: true);
        _settings.Settings.SettingsChanged += (_, _) => TriggerRefresh(SearchText, immediate: true);
    }

    public override void UpdateSearchText(string oldSearch, string newSearch)
    {
        TriggerRefresh(newSearch, immediate: false);
    }

    public override IListItem[] GetItems()
    {
        var shouldRefresh = false;
        lock (_gate)
        {
            if ((DateTime.UtcNow - _lastRefreshUtc).TotalSeconds >= 3)
            {
                _lastRefreshUtc = DateTime.UtcNow;
                shouldRefresh = true;
            }
        }

        if (shouldRefresh)
        {
            TriggerRefresh(SearchText, immediate: true);
        }

        lock (_gate)
        {
            return _items;
        }
    }

    private void TriggerRefresh(string query, bool immediate)
    {
        CancellationTokenSource nextCts;
        lock (_gate)
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = new CancellationTokenSource();
            nextCts = _cts;
        }

        var token = nextCts.Token;
        var options = _settings.GetOptions();
        var filterId = _filters.CurrentFilterId ?? options.DefaultWindow;
        IsLoading = true;

        _ = Task.Run(async () =>
        {
            try
            {
                if (!immediate)
                {
                    await Task.Delay(140, token).ConfigureAwait(false);
                }

                var result = await _client.QueryAsync(query, filterId, options, token).ConfigureAwait(false);
                if (token.IsCancellationRequested) return;

                var now = DateTime.Now;
                IListItem[] built;

                if (result.ErrorMessage is not null)
                {
                    built =
                    [
                        new ListItem(new NoOpCommand())
                        {
                            Title = $"Everything HTTP (:{options.EverythingPort}) is not responding",
                            Subtitle = result.ErrorMessage
                        }
                    ];
                }
                else if (result.Items.Count == 0)
                {
                    built =
                    [
                        new ListItem(new NoOpCommand())
                        {
                            Title = "No recent files matched",
                            Subtitle = "Try switching the filter to Last 3 Days or updating Watched Folders in Extension Settings."
                        }
                    ];
                }
                else
                {
                    built = result.Items.Select(entry => BuildListItem(entry, options, now)).ToArray();
                }

                lock (_gate)
                {
                    if (token.IsCancellationRequested) return;
                    _items = built;
                }

                IsLoading = false;
                RaiseItemsChanged(built.Length);
            }
            catch (OperationCanceledException)
            {
                // Superseded by newer keystroke
            }
            catch (Exception ex)
            {
                lock (_gate)
                {
                    _items =
                    [
                        new ListItem(new NoOpCommand())
                        {
                            Title = "Error querying recent files",
                            Subtitle = ex.Message
                        }
                    ];
                }
                IsLoading = false;
                RaiseItemsChanged(1);
            }
        }, token);
    }

    private static IListItem BuildListItem(RecentFileEntry entry, TodayFilesOptions options, DateTime nowLocal)
    {
        var tagText = entry.Kind switch
        {
            MediaKind.Pdf => "PDF",
            MediaKind.Image => "IMAGE",
            MediaKind.Video => "VIDEO",
            _ => "FILE"
        };

        var glyph = entry.Kind switch
        {
            MediaKind.Pdf => "\uEA90",
            MediaKind.Image => "\uEB9F",
            MediaKind.Video => "\uE714",
            _ => "\uE8A5"
        };

        var rel = entry.ModifiedLocal == DateTime.MinValue
            ? ""
            : EverythingFilter.FormatRelativeTime(entry.ModifiedLocal, nowLocal);
        var size = EverythingFilter.FormatSize(entry.SizeBytes);

        return new ListItem(new OpenFilePrimaryCommand(entry, options))
        {
            Title = entry.Name,
            Subtitle = $"{entry.DirectoryPath} • {size} • {rel}",
            Icon = new IconInfo(glyph),
            Tags = [new Tag(tagText)],
            MoreCommands =
            [
                new CommandContextItem(new OpenFolderCommand(entry.FullPath)),
                new CommandContextItem(new CopyPathCommand(entry.FullPath)),
                new CommandContextItem(new OpenDefaultAppCommand(entry.FullPath))
            ]
        };
    }
}
