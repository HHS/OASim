using Avalonia;
using Avalonia.Markup.Xaml;

namespace MatchRunGUI
{
    public class App : Application
    {
        public override void Initialize()
        {
            AvaloniaXamlLoader.Load(this);
        }
    }
}
