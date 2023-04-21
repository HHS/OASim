using Microsoft.Win32;
using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Threading;

namespace MatchRunProfileUpdater
{
    class Program
    {
        /// <summary>
        /// Code for updating registry taken from https://devio.wordpress.com/2011/04/06/adding-application-directory-to-path-variable-in-visual-studio-setup-projects/
        /// </summary>
        /// <param name="hWnd"></param>
        /// <param name="Msg"></param>
        /// <param name="wParam"></param>
        /// <param name="lParam"></param>
        /// <param name="fuFlags"></param>
        /// <param name="uTimeout"></param>
        /// <param name="lpdwResult"></param>
        /// <returns></returns>
        [DllImport("user32.dll", CharSet = CharSet.Auto, SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        public static extern bool SendMessageTimeout(
          IntPtr hWnd,
          int Msg,
          int wParam,
          string lParam,
          int fuFlags,
          int uTimeout,
          out int lpdwResult
        );

        public const int HWND_BROADCAST = 0xffff;
        public const int WM_SETTINGCHANGE = 0x001A;
        public const int SMTO_NORMAL = 0x0000;
        public const int SMTO_BLOCK = 0x0001;
        public const int SMTO_ABORTIFHUNG = 0x0002;
        public const int SMTO_NOTIMEOUTIFNOTHUNG = 0x0008;

        static void BroadcastEnvironment()
        {
            int result;
            SendMessageTimeout((IntPtr)HWND_BROADCAST, WM_SETTINGCHANGE, 0, "Environment",
              SMTO_BLOCK | SMTO_ABORTIFHUNG | SMTO_NOTIMEOUTIFNOTHUNG, 5000, out result);
        }

        /// <summary>
        /// Takes a string and a flag and updates the profile file to point to the correct location on the users computer
        /// The flag is used to either write path to registry ('add') or remove it ('remove')
        /// Currently only {MyDocLocation} is supported to point to users MyDocuments folder
        /// </summary>
        /// <param name="args"></param>
        [SupportedOSPlatform("windows")]
        static void Main(string[] args)
        {
            if (args.Length < 2) Environment.Exit(0);
            Console.WriteLine("Updating MRCalc profile file...");
            var profile = new FileInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SRTR", "MRCalc", "profiles.json"));
            var docpath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "Organ Allocation Policy Files");

            if (profile.Exists && Directory.Exists(docpath))
            {
                // add extra backslashes to make path json parsable
                docpath = docpath.Replace(@"\", @"\\");
                var profiletext = File.ReadAllText(profile.FullName);
                var newprofile = profiletext.Replace(args[0], docpath);
                File.WriteAllText(profile.FullName, newprofile);
                Console.WriteLine("MRCalc profile file updated to point to {0}", docpath);
            }
            else
            {
                Console.WriteLine("Failed to update MRCalc profile");
            }

            Console.WriteLine("Updating OASim profile file...");
            profile = new FileInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "SRTR", "OASim", "profiles.json"));
            if (profile.Exists && Directory.Exists(docpath))
            {
                var profiletext = File.ReadAllText(profile.FullName);
                var newprofile = profiletext.Replace(args[0], docpath);
                File.WriteAllText(profile.FullName, newprofile);
                Console.WriteLine("OASim profile file updated to point to {0}", docpath);
            }
            else
            {
                Console.WriteLine("Failed to update OASim profile");
            }

            var oasimpath = ";" + Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SRTR", "OASim");
            var mrcalcpath = ";" + Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SRTR", "MRCalc");
            var env = Registry.CurrentUser.OpenSubKey(@"Environment", true);
            var currentpath = env.GetValue("Path").ToString();
            string newpath;
            if ((args[1] == "add") && !currentpath.Contains("OASim"))
            {
                newpath = Path.Combine(currentpath, oasimpath + mrcalcpath);
                env.SetValue("Path", newpath);
                Console.WriteLine("Path updated with {0} and {1}", oasimpath, mrcalcpath);
            }
            else if (args[1] == "remove")
            {
                newpath = currentpath.Replace(oasimpath, string.Empty).Replace(mrcalcpath, string.Empty);
                env.SetValue("Path", newpath);
                Console.WriteLine("{0} and {1} removed from Path", oasimpath, mrcalcpath);
            }
            BroadcastEnvironment();
        }
    }
}
