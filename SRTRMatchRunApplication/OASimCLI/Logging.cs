using Microsoft.Extensions.Configuration;
using Serilog;
using Serilog.Events;
using System;
using System.IO;

namespace OASimCLI
{
    public class Logging
    {
        /// <summary>
        /// Turns on and sets up the logger (Serilog)
        /// level 0 = off (default), 1 = screening/tier matching, 2 = 1 and evaluate resuts 
        /// </summary>
        /// <param name="options">CLI input used for log level and directory</param>
        /// <returns></returns>
        public static bool SetUpLogger(Options options)
        {
            if (options.loglevel == "0")
            {
                Log.Logger = new LoggerConfiguration().MinimumLevel.Warning().CreateLogger();
                return true;
            }

            try
            {
                var config = new ConfigurationBuilder()
                                .AddJsonFile("appsettings.json")
                                .Build();

                var infologpath = Path.Combine(Path.GetDirectoryName(options.output_file), "log", "infolog.txt");
                var fulllogpath = Path.Combine(Path.GetDirectoryName(options.output_file), "log", "fulllog.txt");

                var loggerconfig = new LoggerConfiguration()
                .ReadFrom.Configuration(config)
                .MinimumLevel.Information()
                .WriteTo.File(infologpath, restrictedToMinimumLevel: LogEventLevel.Information, rollingInterval: RollingInterval.Minute);

                if (options.loglevel == "2")
                {
                    loggerconfig = loggerconfig.MinimumLevel.Debug();
                    loggerconfig = loggerconfig.WriteTo.File(fulllogpath, restrictedToMinimumLevel: LogEventLevel.Debug, rollingInterval: RollingInterval.Minute);
                }

                Log.Logger = loggerconfig.CreateLogger();

                Log.Information("Logging turned on with level {level} on " + DateTime.Now.ToString("MM/dd/yyyy hh:mm tt"), options.loglevel);

                return true;
            }
            catch (Exception e)
            {
                Console.WriteLine("Error reading log settings file" + Environment.NewLine + e.Message);
                bool waitforresponse = true;
                Console.WriteLine("Continue? Y/N");
                while (waitforresponse)
                {
                    var answer = Console.ReadLine().ToUpper();
                    if (answer == "N")
                        return false;
                    else if (answer == "Y")
                    {
                        waitforresponse = false;
                    }
                    else
                    {
                        Console.WriteLine("Continue? Y/N");
                    }
                }
                return true;
            }
        }
    }
}
