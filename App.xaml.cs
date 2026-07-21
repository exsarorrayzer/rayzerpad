using System.Windows;
using RayzerPad.Properties;

namespace RayzerPad
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            var savedTheme = Settings.Default.CurrentTheme ?? "dark";
            Themes.ThemeManager.ApplyTheme(savedTheme, 0);

            var mainWindow = new MainWindow(e.Args);
            MainWindow = mainWindow;
            mainWindow.Show();
        }
    }
}
