using System;
using System.Threading;
using System.Windows;

namespace AwakeGlass
{
    internal static class Program
    {
        [STAThread]
        internal static void Main()
        {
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
                var window = new MainOverlayWindow();
                app.Run(window);
            }
        }
    }
}
