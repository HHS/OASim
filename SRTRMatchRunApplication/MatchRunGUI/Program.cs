using System;
using Avalonia;
using Avalonia.Logging.Serilog;

namespace MatchRunGUI
{
    class Program
    {
        // Initialization code. Don't use any Avalonia, third-party APIs or any
        // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
        // yet and stuff might break.
        public static void Main(string[] args)
        {
            if (args.Length > 0)
            {
                CommandLine.RunCommandLine(args);
#if DEBUG
                Console.WriteLine("Press any key to exit...");
                Console.ReadLine();
#endif
            }
            else
            {
                BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
            }
        }

        // This method is needed for IDE previewer infrastructure
        public static AppBuilder BuildAvaloniaApp()
          => AppBuilder.Configure<App>().LogToDebug().UsePlatformDetect();
    }
}
