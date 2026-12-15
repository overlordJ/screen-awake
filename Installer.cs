using System;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Win32;

namespace AwakeGlassSetup
{
    public class SetupWindow : Window
    {
        private static readonly SolidColorBrush BgBrush = new SolidColorBrush(Color.FromRgb(0x0B, 0x11, 0x0D));
        private static readonly SolidColorBrush CardBrush = new SolidColorBrush(Color.FromRgb(0x13, 0x1C, 0x16));
        private static readonly SolidColorBrush NeonGreenBrush = new SolidColorBrush(Color.FromRgb(0x39, 0xFF, 0x14));
        private static readonly SolidColorBrush MutedBrush = new SolidColorBrush(Color.FromRgb(0xA6, 0xC8, 0xAC));
        private static readonly SolidColorBrush DarkTextBrush = new SolidColorBrush(Color.FromRgb(0x05, 0x12, 0x07));

        private const string AppName = "Screen Awake";
        private const string AppVersion = "1.0.0";
        private const string ResourceName = "ScreenAwake.ScreenAwake.exe";
        private const string UninstallRegKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall\ScreenAwake";
        private const string RunRegKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        private TextBox _pathBox;
        private CheckBox _desktopShortcutCheck;
        private CheckBox _startMenuCheck;
        private CheckBox _startupCheck;
        private CheckBox _startupBackgroundCheck;
        private CheckBox _launchAfterCheck;
        private Button _installBtn;
        private TextBlock _statusLabel;

        static SetupWindow()
        {
            BgBrush.Freeze();
            CardBrush.Freeze();
            NeonGreenBrush.Freeze();
            MutedBrush.Freeze();
            DarkTextBrush.Freeze();
        }

        public SetupWindow()
        {
            Title = "Screen Awake Setup";
            Width = 480;
            Height = 420;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            ResizeMode = ResizeMode.NoResize;
            Background = BgBrush;

            BuildUI();
        }

        private void BuildUI()
        {
            var root = new StackPanel { Margin = new Thickness(24) };

            // Header
            var title = new TextBlock
            {
                Text = "Screen Awake  •  Setup",
                Foreground = NeonGreenBrush,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 20,
                FontWeight = FontWeights.Bold,
                Margin = new Thickness(0, 0, 0, 4)
            };
            var sub = new TextBlock
            {
                Text = "Keep-awake utility with 40% frosted glass overlay & retro LCD HUD (v" + AppVersion + ")",
                Foreground = MutedBrush,
                FontSize = 12,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 18)
            };
            root.Children.Add(title);
            root.Children.Add(sub);

            // Install path card
            var pathCard = new Border
            {
                Background = CardBrush,
                BorderBrush = new SolidColorBrush(Color.FromArgb(0x55, 0x39, 0xFF, 0x14)),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(12),
                Margin = new Thickness(0, 0, 0, 14)
            };
            var pathStack = new StackPanel();
            pathStack.Children.Add(new TextBlock
            {
                Text = "Install Location",
                Foreground = Brushes.White,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Margin = new Thickness(0, 0, 0, 6)
            });

            _pathBox = new TextBox
            {
                Text = GetDefaultInstallDir(),
                Background = BgBrush,
                Foreground = Brushes.White,
                BorderBrush = new SolidColorBrush(Color.FromArgb(0x66, 0x39, 0xFF, 0x14)),
                Padding = new Thickness(8, 5, 8, 5),
                FontSize = 12
            };
            pathStack.Children.Add(_pathBox);
            pathCard.Child = pathStack;
            root.Children.Add(pathCard);

            // Options
            _desktopShortcutCheck = CreateCheck("Create Desktop shortcut", true);
            _startMenuCheck = CreateCheck("Create Start Menu shortcuts (Normal + Background)", true);
            _startupCheck = CreateCheck("Launch automatically when Windows starts", false);
            _startupBackgroundCheck = CreateCheck("Start in background (system tray only) at startup", true);
            _startupBackgroundCheck.Margin = new Thickness(20, 2, 0, 4);
            _launchAfterCheck = CreateCheck("Launch Screen Awake after installation", true);

            root.Children.Add(_desktopShortcutCheck);
            root.Children.Add(_startMenuCheck);
            root.Children.Add(_startupCheck);
            root.Children.Add(_startupBackgroundCheck);
            root.Children.Add(_launchAfterCheck);

            _statusLabel = new TextBlock
            {
                Text = "",
                Foreground = NeonGreenBrush,
                FontSize = 12,
                Margin = new Thickness(0, 10, 0, 6)
            };
            root.Children.Add(_statusLabel);

            // Install button
            var btnRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 10, 0, 0)
            };

            var cancelBtn = new Button
            {
                Content = "Cancel",
                Width = 90,
                Height = 34,
                Margin = new Thickness(0, 0, 10, 0),
                Background = CardBrush,
                Foreground = Brushes.White,
                BorderThickness = new Thickness(0),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            cancelBtn.Click += (s, e) => Close();

            _installBtn = new Button
            {
                Content = "Install",
                Width = 120,
                Height = 34,
                Background = NeonGreenBrush,
                Foreground = DarkTextBrush,
                FontWeight = FontWeights.Bold,
                BorderThickness = new Thickness(0),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            _installBtn.Click += OnInstallClicked;

            btnRow.Children.Add(cancelBtn);
            btnRow.Children.Add(_installBtn);
            root.Children.Add(btnRow);

            Content = root;
        }

        private static CheckBox CreateCheck(string text, bool isChecked)
        {
            return new CheckBox
            {
                Content = text,
                IsChecked = isChecked,
                Foreground = Brushes.White,
                FontSize = 12.5,
                Margin = new Thickness(0, 4, 0, 4)
            };
        }

        private void OnInstallClicked(object sender, RoutedEventArgs e)
        {
            string installDir = _pathBox.Text.Trim();
            if (string.IsNullOrEmpty(installDir))
            {
                MessageBox.Show("Please enter a valid install directory.", AppName, MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            _installBtn.IsEnabled = false;
            _statusLabel.Text = "Installing Screen Awake...";

            try
            {
                PerformInstall(
                    installDir,
                    _desktopShortcutCheck.IsChecked == true,
                    _startMenuCheck.IsChecked == true,
                    _startupCheck.IsChecked == true,
                    _startupBackgroundCheck.IsChecked == true);

                _statusLabel.Text = "Installation complete!";
                if (_launchAfterCheck.IsChecked == true)
                {
                    Process.Start(Path.Combine(installDir, "ScreenAwake.exe"));
                }
                else
                {
                    MessageBox.Show("Screen Awake has been installed to:\n" + installDir,
                        AppName + " Setup", MessageBoxButton.OK, MessageBoxImage.Information);
                }
                Close();
            }
            catch (Exception ex)
            {
                _installBtn.IsEnabled = true;
                _statusLabel.Text = "Installation failed.";
                MessageBox.Show("Error during installation:\n" + ex.Message,
                    AppName + " Setup", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        internal static string GetDefaultInstallDir()
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                "Screen Awake");
        }

        internal static void PerformInstall(string installDir, bool desktopShortcut, bool startMenuShortcut, bool runAtStartup, bool startupInBackground = true)
        {
            // Stop any running instance so file overwrite succeeds
            foreach (var proc in Process.GetProcessesByName("ScreenAwake"))
            {
                try { proc.Kill(); proc.WaitForExit(3000); } catch { }
            }

            Directory.CreateDirectory(installDir);
            string exePath = Path.Combine(installDir, "ScreenAwake.exe");

            // Extract embedded AwakeGlass.exe
            using (Stream resStream = Assembly.GetExecutingAssembly().GetManifestResourceStream(ResourceName))
            {
                if (resStream == null)
                {
                    throw new InvalidOperationException("Embedded payload not found: " + ResourceName);
                }
                using (FileStream fs = new FileStream(exePath, FileMode.Create, FileAccess.Write))
                {
                    resStream.CopyTo(fs);
                }
            }

            // Copy setup executable as Uninstall.exe
            string selfPath = Assembly.GetExecutingAssembly().Location;
            string uninstallExePath = Path.Combine(installDir, "Uninstall.exe");
            if (!string.Equals(selfPath, uninstallExePath, StringComparison.OrdinalIgnoreCase))
            {
                File.Copy(selfPath, uninstallExePath, true);
            }

            // Shortcuts
            if (desktopShortcut)
            {
                string desktopLnk = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                    "Screen Awake.lnk");
                CreateShortcut(desktopLnk, exePath, installDir, "Keep PC awake with frosted glass overlay", "");
            }

            if (startMenuShortcut)
            {
                string programsDir = Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms);
                CreateShortcut(Path.Combine(programsDir, "Screen Awake.lnk"), exePath, installDir, "Keep PC awake with frosted glass overlay", "");
                CreateShortcut(Path.Combine(programsDir, "Screen Awake (Background).lnk"), exePath, installDir, "Run Screen Awake silently in system tray", "--background");
            }

            // Optional startup entry
            using (RegistryKey runKey = Registry.CurrentUser.OpenSubKey(RunRegKey, true))
            {
                if (runKey != null)
                {
                    if (runAtStartup)
                    {
                        string cmd = "\"" + exePath + "\"" + (startupInBackground ? " --background" : "");
                        runKey.SetValue("ScreenAwake", cmd);
                    }
                    else
                    {
                        runKey.DeleteValue("ScreenAwake", false);
                    }
                }
            }

            // Register in Windows Apps & Features (HKLM for system-wide Program Files install)
            long sizeKb = Math.Max(1, new FileInfo(exePath).Length / 1024);
            using (RegistryKey key = Registry.LocalMachine.CreateSubKey(UninstallRegKey))
            {
                if (key != null)
                {
                    key.SetValue("DisplayName", AppName);
                    key.SetValue("DisplayVersion", AppVersion);
                    key.SetValue("Publisher", "Screen Awake");
                    key.SetValue("InstallLocation", installDir);
                    key.SetValue("DisplayIcon", exePath);
                    key.SetValue("UninstallString", "\"" + uninstallExePath + "\" /uninstall");
                    key.SetValue("EstimatedSize", (int)sizeKb, RegistryValueKind.DWord);
                    key.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                }
            }
        }

        internal static void PerformUninstall(bool silent)
        {
            foreach (var proc in Process.GetProcessesByName("ScreenAwake"))
            {
                try { proc.Kill(); proc.WaitForExit(3000); } catch { }
            }

            string installDir = GetDefaultInstallDir();
            using (RegistryKey key = Registry.LocalMachine.OpenSubKey(UninstallRegKey))
            {
                if (key != null)
                {
                    object loc = key.GetValue("InstallLocation");
                    if (loc is string && !string.IsNullOrEmpty((string)loc))
                    {
                        installDir = (string)loc;
                    }
                }
            }

            // Remove shortcuts
            TryDeleteFile(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), "Screen Awake.lnk"));
            TryDeleteFile(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), "Screen Awake.lnk"));
            TryDeleteFile(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonPrograms), "Screen Awake (Background).lnk"));

            // Remove startup & uninstall registry keys
            using (RegistryKey runKey = Registry.CurrentUser.OpenSubKey(RunRegKey, true))
            {
                if (runKey != null) runKey.DeleteValue("ScreenAwake", false);
            }
            Registry.LocalMachine.DeleteSubKeyTree(UninstallRegKey, false);

            // Remove installed exe
            TryDeleteFile(Path.Combine(installDir, "ScreenAwake.exe"));

            // Schedule cleanup of Uninstall.exe & folder after process exits
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "cmd.exe",
                    Arguments = "/c timeout /t 2 /nobreak >nul & rmdir /s /q \"" + installDir + "\"",
                    WindowStyle = ProcessWindowStyle.Hidden,
                    CreateNoWindow = true
                });
            }
            catch { }

            if (!silent)
            {
                MessageBox.Show("Screen Awake has been uninstalled.", AppName, MessageBoxButton.OK, MessageBoxImage.Information);
            }
        }

        private static void TryDeleteFile(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }

        private static void CreateShortcut(string shortcutPath, string targetPath, string workingDir, string description, string arguments)
        {
            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null) return;

            object shell = Activator.CreateInstance(shellType);
            object shortcut = shellType.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, shell, new object[] { shortcutPath });
            Type scType = shortcut.GetType();
            scType.InvokeMember("TargetPath", BindingFlags.SetProperty, null, shortcut, new object[] { targetPath });
            if (!string.IsNullOrEmpty(arguments))
            {
                scType.InvokeMember("Arguments", BindingFlags.SetProperty, null, shortcut, new object[] { arguments });
            }
            scType.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, shortcut, new object[] { workingDir });
            scType.InvokeMember("Description", BindingFlags.SetProperty, null, shortcut, new object[] { description });
            scType.InvokeMember("IconLocation", BindingFlags.SetProperty, null, shortcut, new object[] { targetPath + ",0" });
            scType.InvokeMember("Save", BindingFlags.InvokeMethod, null, shortcut, null);
        }

        [STAThread]
        internal static void Main(string[] args)
        {
            bool silent = false;
            bool uninstall = false;

            foreach (string arg in args)
            {
                if (string.Equals(arg, "/silent", StringComparison.OrdinalIgnoreCase)) silent = true;
                if (string.Equals(arg, "/uninstall", StringComparison.OrdinalIgnoreCase)) uninstall = true;
            }

            if (uninstall)
            {
                if (!silent)
                {
                    var res = MessageBox.Show("Uninstall Screen Awake from this computer?",
                        AppName + " Uninstall", MessageBoxButton.YesNo, MessageBoxImage.Question);
                    if (res != MessageBoxResult.Yes) return;
                }
                PerformUninstall(silent);
                return;
            }

            if (silent)
            {
                PerformInstall(GetDefaultInstallDir(), true, true, false);
                return;
            }

            var app = new Application();
            app.Run(new SetupWindow());
        }
    }
}
