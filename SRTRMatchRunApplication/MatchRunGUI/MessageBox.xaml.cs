using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Styling;

namespace MatchRunGUI
{
    class MessageBox : Window
    {
        public enum MessageBoxButtons
        {
            Ok,
            OkCancel,
            YesNo,
            YesNoCancel,
            None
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

        public enum MessageBoxType
        {
            Result,
            Error,
        }

        public MessageBox()
        {
            AvaloniaXamlLoader.Load(this);
        }

        /// <summary>
        /// Main message box, lets you select type and buttons
        /// </summary>
        public static Task<MessageBoxResult> Show(Window parent, string text, string title, MessageBoxButtons buttons, MessageBoxType type, int width, int height)
        {
            var msgbox = new MessageBox()
            {
                Title = title
            };
            msgbox.Width = width;
            msgbox.Height = height;
            var msgtext = msgbox.FindControl<TextBlock>("Text");
            msgtext.Text = text;
            msgtext.Width = width * 0.8;
            msgtext.Height = height * 0.8;

            var buttonPanel = msgbox.FindControl<StackPanel>("Buttons");

            var input = msgbox.FindControl<TextBox>("Input");
            input.IsVisible = false;

            var res = MessageBoxResult.Ok;

            void AddButton(string caption, MessageBoxResult r, bool def = false)
            {
                var btn = new Button { Content = caption  };
                btn.Classes.Add("message");
                if (type == MessageBoxType.Error)
                    btn.Classes.Add("stopbutton");
                btn.Click += (_, __) => {
                    res = r;
                    msgbox.Close();
                };
                buttonPanel.Children.Add(btn);
                if (def)
                    res = r;
            }

            if (buttons == MessageBoxButtons.Ok || buttons == MessageBoxButtons.OkCancel)
                AddButton("OK", MessageBoxResult.Ok, true);
            if (buttons == MessageBoxButtons.YesNo || buttons == MessageBoxButtons.YesNoCancel)
            {
                AddButton("Yes", MessageBoxResult.Yes);
                AddButton("No", MessageBoxResult.No, true);
            }
            if (buttons == MessageBoxButtons.OkCancel || buttons == MessageBoxButtons.YesNoCancel)
                AddButton("Cancel", MessageBoxResult.Cancel, true);


            var tcs = new TaskCompletionSource<MessageBoxResult>();
            msgbox.Closed += delegate { tcs.TrySetResult(res); };
            msgbox.WindowStartupLocation = WindowStartupLocation.CenterOwner;
            if (parent != null)
                msgbox.ShowDialog(parent);
            else msgbox.Show();
            return tcs.Task;
        }

        /// <summary>
        /// Main message box, lets you select type and buttons
        /// </summary>
        public static Task<MessageBoxResult> ShowAbout(Window parent, string text, string title, MessageBoxButtons buttons, MessageBoxType type, int width, int height)
        {
            var msgbox = new MessageBox()
            {
                Title = title
            };
            msgbox.Width = width;
            msgbox.Height = height;
            var msgtext = msgbox.FindControl<TextBlock>("Text");
            msgtext.Text = text;
            msgtext.Width = width * 0.8;
            msgtext.Height = height * 0.8;

            var buttonPanel = msgbox.FindControl<StackPanel>("Buttons");

            var input = msgbox.FindControl<TextBox>("Input");
            input.IsVisible = false;

            var credits = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MatchRunGUI", "credits.html");

            var res = MessageBoxResult.Ok;

            void AddButton(string caption, MessageBoxResult r, bool def = false)
            {
                var btn = new Button { Content = caption };
                btn.HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Left;
                btn.Width = width * 0.5;
                btn.Classes.Add("message");
                btn.Click += (_, __) => {
                    res = r;
                    if (File.Exists(credits))
                    {
                        Process.Start(new ProcessStartInfo(credits) { UseShellExecute = true });
                    }

                };
                buttonPanel.Children.Add(btn);
                if (def)
                    res = r;
            }

            AddButton("Open Source Credits", MessageBoxResult.Ok, true);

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
                Title = title
            };
            msgbox.Width = width;
            msgbox.Height = height;

            var msgtext = msgbox.FindControl<TextBlock>("Text");
            msgtext.Foreground = new SolidColorBrush(Colors.Red);
            msgtext.TextAlignment = TextAlignment.Center;

            var buttonPanel = msgbox.FindControl<StackPanel>("Buttons");
            var input = msgbox.FindControl<TextBox>("Input");
            input.Width *= .5;

            var res = MessageBoxResult.Ok;
            var text = input.Text;

            input.KeyUp += (a, b) =>
            {
                if (b.Key == Key.Enter)
                {
                    if (string.IsNullOrWhiteSpace(input.Text))
                    {
                        msgtext.Text = "Please enter a valid name for your profile";
                    }
                    else if (MainWindow.profilespanel.profiles.Select(x => x.name).Contains(input.Text))
                    {
                        msgtext.Text = "Profile with that name already exists";
                    }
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
                        {
                            msgtext.Text = "Please enter a valid name for your profile";
                        }
                        else if (MainWindow.profilespanel.profiles.Select(x => x.name).Contains(input.Text))
                        {
                            msgtext.Text = "Profile with that name already exists";
                        }
                        else
                        {
                            msgbox.Close();
                        }
                    }
                    else
                    {
                        msgbox.Close();
                    }
                };
                buttonPanel.Children.Add(btn);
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