using Microsoft.CommandPalette.Extensions;
using Shmuelie.WinRTServer;
using Shmuelie.WinRTServer.CsWinRT;

namespace TodayFilesCmdPal;

public static class Program
{
    [MTAThread]
    public static void Main(string[] args)
    {
        if (args.Length > 0 && args.Any(a => a.Equals("-RegisterProcessAsComServer", StringComparison.OrdinalIgnoreCase)))
        {
            using ManualResetEvent extensionDisposedEvent = new(false);
            ComServer server = new();
            try
            {
                TodayFilesExtension extensionInstance = new(extensionDisposedEvent);
                server.RegisterClass<TodayFilesExtension, IExtension>(() => extensionInstance);
                server.Start();

                extensionDisposedEvent.WaitOne();
            }
            finally
            {
                server.Stop();
                server.UnsafeDispose();
            }
        }
        else
        {
            Console.WriteLine("TodayFilesCmdPal is a PowerToys Command Palette extension.");
        }
    }
}
