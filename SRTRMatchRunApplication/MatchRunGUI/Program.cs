using System;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Logging.Serilog;

namespace MatchRunGUI
{
    class Program
    {

        // defines for commandline output
        [DllImport("kernel32.dll")]
        static extern bool AttachConsole(int dwProcessId);
        [DllImport("kernel32.dll")]
        private static extern bool AllocConsole();
        private const int ATTACH_PARENT_PROCESS = -1;

        // Initialization code. Don't use any Avalonia, third-party APIs or any
        // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
        // yet and stuff might break.
        [STAThread]
        public static void Main(string[] args)
        {
            if (args.Length > 0)
            {
                if (!AttachConsole(ATTACH_PARENT_PROCESS))
                    AllocConsole();
                CommandLine.RunCommandLine(args);

                Console.WriteLine("Press any key to exit...");
                Console.ReadLine();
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
