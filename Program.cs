using System;
using System.Threading;
using System.Windows;

namespace AwakeGlass
{
    internal static class Program
    {
        [STAThread]
        internal static void Main(string[] args)
        {
            bool startInBackground = false;
            if (args != null)
            {
                foreach (string arg in args)
                {
                    if (string.Equals(arg, "--background", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(arg, "/background", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(arg, "--tray", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(arg, "/tray", StringComparison.OrdinalIgnoreCase))
                    {
                        startInBackground = true;
                    }
                }
            }

            bool createdNew;
            using (var mutex = new Mutex(true, "ScreenAwake_SingleInstance_Mutex", out createdNew))
            {
                if (!createdNew)
                {
                    MessageBox.Show("Screen Awake is already running in the system tray (press Ctrl+Alt+U to toggle).",
                        "Screen Awake", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var app = new Application
                {
                    ShutdownMode = ShutdownMode.OnMainWindowClose
                };
                var window = new MainOverlayWindow(startInBackground);
                if (startInBackground)
                {
                    app.MainWindow = window;
                    window.Show();
                    window.Hide();
                    window.Opacity = 1.0;
                    app.Run();
                }
                else
                {
                    app.Run(window);
                }
            }
        }
    }
}
