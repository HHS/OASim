using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Markup.Xaml;
using Avalonia.Media;

namespace MRCalc
{
    class MessageBox : Window
    {
        public static TextBlock msgtext;
        public static StackPanel buttonpanel;

        public enum MessageType
        {
            Result,
            Error,
            ErrorContinue
        }

        public enum MessageBoxResult
        {
            Ok,
            Cancel,
            Yes,
            No
        }

        public class SelectedTextResult
        {
            public string text;
            public MessageBoxResult res;

            public SelectedTextResult(string text, MessageBoxResult res)
            {
                this.text = text;
                this.res = res;
            }
        }

        public MessageBox()
        {
            AvaloniaXamlLoader.Load(this);
        }

        /// <summary>
        /// Main message box, lets you select type to show
        /// </summary>
        public static Task<MessageBoxResult> Show(Window parent, string text, string title, MessageType type, int width, int height)
        {
            var msgbox = new MessageBox()
            {
                Title = title,
                Width = width,
                Height = height
            };
            msgtext = msgbox.FindControl<TextBlock>("Text");
            msgtext.Text = text;
            msgtext.Width = width * 0.8;
            msgtext.Height = height * 0.8;

            buttonpanel = msgbox.FindControl<StackPanel>("Buttons");

            var res = MessageBoxResult.Ok;

            void AddButton(string caption, MessageBoxResult r, string type, bool def = false)
            {
                var btn = new Button { Content = caption  };
                btn.Classes.Add(type);
                btn.Click += (_, __) => {
                    res = r;
                    msgbox.Close();
                };
                buttonpanel.Children.Add(btn);
                if (def)
                    res = r;
            }

            if (type == MessageType.Result)               
                AddButton("OK", MessageBoxResult.Ok, "msgbox_cont", true);
            else if (type == MessageType.Error)
                AddButton("OK", MessageBoxResult.Ok, "msgbox_stop", true);
            else if (type == MessageType.ErrorContinue)
            {
                AddButton("Yes", MessageBoxResult.Yes, "msgbox_cont");
                AddButton("No", MessageBoxResult.No, "msgbox_stop", true);
            }

            var tcs = new TaskCompletionSource<MessageBoxResult>();
            msgbox.Closed += delegate { tcs.TrySetResult(res); };

            if (parent != null && parent.IsVisible)
            {
                msgbox.WindowStartupLocation = WindowStartupLocation.CenterOwner;
                msgbox.ShowDialog(parent);
            }
            else
            {
                msgbox.WindowStartupLocation = WindowStartupLocation.CenterScreen;
                msgbox.Topmost = true;
                msgbox.Show();
            }
            return tcs.Task;
        }

        /// <summary>
        /// Message box to show the about page with link to the credits
        /// </summary>
        public static Task<MessageBoxResult> ShowAbout(Window parent, string text, string title, int width, int height)
        {
            var msgbox = new MessageBox()
            {
                Title = title,
                Width = width,
                Height = height
            };
            msgtext = msgbox.FindControl<TextBlock>("Text");
            msgtext.Text = text;
            msgtext.Width = width * 0.8;
            msgtext.Height = height * 0.8;

            buttonpanel = msgbox.FindControl<StackPanel>("Buttons");

            //var credits = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "SRTR", "MRCalc", "credits.html");
            var credits = Path.Combine("Assets", "credits.html");
            if (!File.Exists(credits))
                credits = "http://192.168.65.125/docs/develop/credits/";

            var res = MessageBoxResult.Ok;

            var btn = new Button { Content = "Open Source Credits" };
            btn.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left;
            btn.Classes.Add("message");
            btn.Click += (_, __) => {
                res = MessageBoxResult.Ok;
                Process.Start(new ProcessStartInfo(credits) { UseShellExecute = true });
            };
            buttonpanel.Children.Add(btn);

            var tcs = new TaskCompletionSource<MessageBoxResult>();
            msgbox.Closed += delegate { tcs.TrySetResult(res); };
            msgbox.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            if (parent != null)
                msgbox.ShowDialog(parent);
            else msgbox.Show();
            return tcs.Task;
        }

        /// <summary>
        /// Message box for displaying profile name selector and returning the given value
        /// </summary>
        public static Task<SelectedTextResult> ShowProfileSelector(Window parent, string title, int width, int height)
        {
            var msgbox = new MessageBox()
            {
                Title = title,
                Width = width,
                Height = height
            };
            msgtext = msgbox.FindControl<TextBlock>("Text");
            msgtext.Foreground = new SolidColorBrush(Colors.Red);
            msgtext.TextAlignment = TextAlignment.Center;

            buttonpanel = msgbox.FindControl<StackPanel>("Buttons");
            var input = msgbox.FindControl<TextBox>("Input");
            input.IsVisible = true;
            input.Width *= .5;

            var res = MessageBoxResult.Ok;
            var text = input.Text;

            input.KeyUp += (a, b) =>
            {
                if (b.Key == Key.Enter)
                {
                    if (string.IsNullOrWhiteSpace(input.Text))
                        msgtext.Text = "Please enter a valid name for your profile";
                    else if (MainWindow.profilespanel.profiles.Select(x => x.name).Contains(input.Text))
                        msgtext.Text = "Profile with that name already exists";
                    else
                    {
                        res = MessageBoxResult.Ok;
                        msgbox.Close();
                    }
                }
            };

            void AddButton(string caption, MessageBoxResult r, bool def = false)
            {
                var btn = new Button { Content = caption };
                btn.Width *= .5;
                btn.Height *= .5;
                btn.Classes.Add("message");
                btn.Click += (_, __) => {
                    res = r;
                    if (res == MessageBoxResult.Ok)
                    {
                        if (string.IsNullOrWhiteSpace(input.Text))
                            msgtext.Text = "Please enter a valid name for your profile";
                        else if (MainWindow.profilespanel.profiles.Select(x => x.name).Contains(input.Text))
                            msgtext.Text = "Profile with that name already exists";
                        else
                            msgbox.Close();
                    }
                    else
                        msgbox.Close();
                };
                buttonpanel.Children.Add(btn);
                if (def)
                    res = r;
            }

            AddButton("OK", MessageBoxResult.Ok, true);
            AddButton("Cancel", MessageBoxResult.Cancel, true);
          
            var tcs = new TaskCompletionSource<SelectedTextResult>();
            msgbox.Closed += delegate { tcs.TrySetResult(new SelectedTextResult(input.Text, res)); };
            msgbox.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            if (parent != null)
                msgbox.ShowDialog(parent);
            else msgbox.Show();
            return tcs.Task;
        }
    }
}