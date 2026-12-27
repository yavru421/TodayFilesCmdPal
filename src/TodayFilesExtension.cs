using System.Runtime.InteropServices;
using Microsoft.CommandPalette.Extensions;
using Microsoft.CommandPalette.Extensions.Toolkit;

namespace TodayFilesCmdPal;

internal sealed partial class TodayFilesCommandProvider : CommandProvider
{
    private readonly TodayFilesSettingsManager _settings = new();
    private readonly ICommandItem[] _commands;

    public TodayFilesCommandProvider()
    {
        DisplayName = "Today's Files";
        Icon = new IconInfo("\uE8E5");
        Settings = _settings.Settings;

        _commands =
        [
            new CommandItem(new TodayFilesPage(_settings))
            {
                Title = "Today's Files",
                Subtitle = "Open recent PDFs, images, and videos straight in Chrome or VLC"
            }
        ];
    }

    public override ICommandItem[] TopLevelCommands() => _commands;
}

[ComVisible(true)]
[Guid("7e4a9f12-8b3d-4c61-a52e-9d1f3c802b14")]
[ComDefaultInterface(typeof(IExtension))]
public sealed partial class TodayFilesExtension : IExtension, IDisposable
{
    private readonly ManualResetEvent _disposedEvent;
    private readonly TodayFilesCommandProvider _provider = new();

    public TodayFilesExtension(ManualResetEvent disposedEvent)
    {
        _disposedEvent = disposedEvent;
    }

    public object? GetProvider(ProviderType providerType)
    {
        return providerType switch
        {
            ProviderType.Commands => _provider,
            _ => null
        };
    }

    public void Dispose()
    {
        _disposedEvent.Set();
    }
}
