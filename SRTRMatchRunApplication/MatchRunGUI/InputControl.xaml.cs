using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Media;
using Avalonia.VisualTree;
using MatchRunEngine;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using static MatchRunEngine.MRFunction;
using static MatchRunReader.FileReader;

namespace MatchRunGUI
{
    public class InputControl : UserControl
    {
        public InputControl()
        {
            this.InitializeComponent();
        }

        private void InitializeComponent()
        {
            AvaloniaXamlLoader.Load(this);
            var brush = new RadialGradientBrush();
            var a = new GradientStop
            {
                Color = Color.FromRgb(176, 224, 230),
                Offset = 0
            };
            var b = new GradientStop
            {
                Color = Color.FromRgb(30, 144, 255),
                Offset = 1
            };
            var c = new GradientStop
            {
                Color = Color.FromRgb(65, 105, 225),
                Offset = 2
            };
            brush.GradientOrigin = new RelativePoint(5, 3, RelativeUnit.Relative);
            brush.GradientStops.Add(a);
            brush.GradientStops.Add(b);
            brush.Opacity = 0.5;
            this.FindControl<Button>("policy_button").Background = brush;
            this.FindControl<Button>("derived_button").Background = brush;
            this.FindControl<Button>("screened_button").Background = brush;
            this.FindControl<Button>("candidate_button").Background = brush;
            this.FindControl<Button>("donor_button").Background = brush;
            this.FindControl<Button>("output_button").Background = brush;
        }

        public void OnButtonClick(object sender, RoutedEventArgs e)
        {
            var textbox = this.FindControl<TextBox>((sender as Button).Name + "_fill");
            var selected_file = GetPath(textbox);
        }

        public void OnDirectoryClick(object sender, RoutedEventArgs e)
        {
            var textbox = this.FindControl<TextBox>((sender as Button).Name + "_fill");
            var selected_directory= GetDirectory(textbox);
        }

        public void ShowLogInfo(object sender, RoutedEventArgs e)
        {
            var loglevel = Int32.Parse((sender as RadioButton).Name);
            var loginfo = this.FindControl<TextBlock>("log_info");
            switch (loglevel)
            {
                case 0:
                    loginfo.Text = "";
                    break;
                case 1:
                    loginfo.Text = "Information: patient screening and matching";
                    break;
                case 2:
                    loginfo.Text = "Debug: Information and evaluation results";
                    break;
            }
        }

        public async Task<string> GetPath(TextBox textbox)
        {
            OpenFileDialog file_selector = new OpenFileDialog
            {
                Title = "Select " + textbox.Watermark,
                AllowMultiple = false,  
            };
            file_selector.Filters.Add(new FileDialogFilter { Name = "Text Files", Extensions = { "csv", "txt", "yml" } });
            var file_selected = await file_selector.ShowAsync((Window)this.GetVisualRoot());
            textbox.Text = Path.GetRelativePath(Directory.GetCurrentDirectory(), file_selected.FirstOrDefault());
            textbox.SetValue(ToolTip.TipProperty, file_selected.FirstOrDefault().ToString());
            return textbox.Text;
        }

        public async Task<string> GetDirectory(TextBox textbox)
        {
            OpenFolderDialog folder_selector = new OpenFolderDialog
            {
                Title = "Select " + textbox.Watermark,               
            };
            var folder_selected = await folder_selector.ShowAsync((Window)this.GetVisualRoot());
            textbox.Text = Path.GetRelativePath(Directory.GetCurrentDirectory(), folder_selected) + "\\matchrun.csv";
            textbox.SetValue(ToolTip.TipProperty, folder_selected.FirstOrDefault().ToString());
            return textbox.Text;
        }
    }
}
