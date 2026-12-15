using System;
using System.Diagnostics;
using System.Drawing;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;
using Brushes = System.Windows.Media.Brushes;
using Color = System.Windows.Media.Color;
using Cursors = System.Windows.Input.Cursors;
using Forms = System.Windows.Forms;
using HorizontalAlignment = System.Windows.HorizontalAlignment;
using Orientation = System.Windows.Controls.Orientation;
using Point = System.Windows.Point;
using VerticalAlignment = System.Windows.VerticalAlignment;

namespace AwakeGlass
{
    public class MainOverlayWindow : Window
    {
        private static readonly Color NeonGreen = Color.FromRgb(0x39, 0xFF, 0x14);
        private static readonly SolidColorBrush NeonGreenBrush = new SolidColorBrush(NeonGreen);
        private static readonly SolidColorBrush DimGreenBrush = new SolidColorBrush(Color.FromRgb(0x1E, 0x6E, 0x24));
        private static readonly SolidColorBrush CardBgBrush = new SolidColorBrush(Color.FromArgb(0xCC, 0x0A, 0x10, 0x0C));
        private static readonly SolidColorBrush DarkTextBrush = new SolidColorBrush(Color.FromRgb(0x05, 0x12, 0x07));
        private static readonly SolidColorBrush MutedTextBrush = new SolidColorBrush(Color.FromRgb(0xA6, 0xC8, 0xAC));
        private static readonly SolidColorBrush PillInactiveBg = new SolidColorBrush(Color.FromArgb(0x55, 0x1A, 0x2A, 0x1E));

        private const int HOTKEY_ID = 9001;

        private readonly DispatcherTimer _tickTimer;
        private readonly DispatcherTimer _escHoldTimer;
        private readonly DateTime _startTime;
        private TimeSpan? _targetDuration = TimeSpan.FromHours(4); // Default 4h like mockup

        private bool _isAwakeActive = true;
        private bool _shieldMode = true;
        private bool _allowDisplaySleep = false;
        private bool _batteryFailSafe = true;

        private DateTime? _escPressStart;
        private PerformanceCounter _cpuCounter;
        private float _lastCpu = 0f;

        // UI Elements
        private SevenSegmentDisplay _mainClock;
        private SevenSegmentDisplay _remClock;
        private TextBlock _remLabel;
        private TextBlock _statusText;
        private FrameworkElement _statusEye;
        private TextBlock _powerText;
        private TextBlock _cpuText;
        private TextBlock _modeText;
        private Border _escProgressFill;
        private TextBlock _escButtonText;

        private Button[] _durationButtons;
        private readonly TimeSpan?[] _durationValues = { null, TimeSpan.FromHours(2), TimeSpan.FromHours(4), TimeSpan.FromHours(8) };
        private readonly string[] _durationLabels = { "Indefinite", "2h", "4h", "8h" };

        private Forms.NotifyIcon _trayIcon;
        private IntPtr _hwnd;
        private HwndSource _hwndSource;

        static MainOverlayWindow()
        {
            NeonGreenBrush.Freeze();
            DimGreenBrush.Freeze();
            CardBgBrush.Freeze();
            DarkTextBrush.Freeze();
            MutedTextBrush.Freeze();
            PillInactiveBg.Freeze();
        }

        public MainOverlayWindow(bool startInBackground = false)
        {
            _startTime = DateTime.Now;
            if (startInBackground)
            {
                Opacity = 0;
                ShowActivated = false;
            }

            Title = "Screen Awake";
            WindowStyle = WindowStyle.None;
            ResizeMode = ResizeMode.NoResize;
            AllowsTransparency = true;
            ShowInTaskbar = false;
            Topmost = true;
            Background = new SolidColorBrush(Color.FromArgb(0x99, 0x06, 0x0C, 0x08)); // 60% opaque = 40% transparent smoked glass

            // Span all monitors
            Left = SystemParameters.VirtualScreenLeft;
            Top = SystemParameters.VirtualScreenTop;
            Width = SystemParameters.VirtualScreenWidth;
            Height = SystemParameters.VirtualScreenHeight;

            try
            {
                _cpuCounter = new PerformanceCounter("Processor", "% Processor Time", "_Total");
                _cpuCounter.NextValue();
            }
            catch
            {
                _cpuCounter = null;
            }

            BuildUI();
            SetupTrayIcon();

            _tickTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _tickTimer.Tick += OnTick;
            _tickTimer.Start();

            _escHoldTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(30) };
            _escHoldTimer.Tick += OnEscHoldTick;

            SourceInitialized += OnSourceInitialized;
            KeyDown += OnWindowKeyDown;
            KeyUp += OnWindowKeyUp;
            Closing += OnWindowClosing;

            ApplyExecutionState();
            UpdateDurationButtons();
            UpdateTelemetry();
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            _hwnd = new WindowInteropHelper(this).Handle;

            _hwndSource = HwndSource.FromHwnd(_hwnd);
            if (_hwndSource != null)
            {
                _hwndSource.AddHook(WndProc);
            }

            // Global Ctrl+Alt+U hotkey to toggle overlay / unlock
            NativeMethods.RegisterHotKey(_hwnd, HOTKEY_ID, NativeMethods.MOD_CONTROL | NativeMethods.MOD_ALT, NativeMethods.VK_U);
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == NativeMethods.WM_HOTKEY && wParam.ToInt32() == HOTKEY_ID)
            {
                ToggleOverlayVisibility();
                handled = true;
            }
            return IntPtr.Zero;
        }

        private void BuildUI()
        {
            var root = new Grid();

            // Subtle frosted-edge vignette around the screen perimeter
            root.Children.Add(CreateScreenEdgeFrost());

            // Center HUD Card
            var hudCard = BuildCenterHudCard();
            hudCard.HorizontalAlignment = HorizontalAlignment.Center;
            hudCard.VerticalAlignment = VerticalAlignment.Center;
            root.Children.Add(hudCard);

            // Bottom-Right Quick Settings Card
            var controlsCard = BuildControlsCard();
            controlsCard.HorizontalAlignment = HorizontalAlignment.Right;
            controlsCard.VerticalAlignment = VerticalAlignment.Bottom;
            controlsCard.Margin = new Thickness(0, 0, 32, 56);
            root.Children.Add(controlsCard);

            Content = root;
        }

        private UIElement CreateScreenEdgeFrost()
        {
            return FrostRenderer.CreateScreenFrostOverlay(Width, Height);
        }

        private static Border CreateFrostedGlassCard(UIElement content, double cornerRadius, Thickness padding, double minWidth = 0, double width = double.NaN)
        {
            var specBrush = new LinearGradientBrush
            {
                StartPoint = new Point(0, 0),
                EndPoint = new Point(1, 1)
            };
            specBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0x66, 0xE8, 0xF2, 0xFC), 0.0));
            specBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0x28, 0xFF, 0xFF, 0xFF), 0.5));
            specBrush.GradientStops.Add(new GradientStop(Color.FromArgb(0x55, 0xD8, 0xE8, 0xF8), 1.0));

            var outer = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0xD8, 0x10, 0x12, 0x14)),
                BorderBrush = specBrush,
                BorderThickness = new Thickness(1.1),
                CornerRadius = new CornerRadius(cornerRadius),
                ClipToBounds = true,
                Effect = new DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 26,
                    ShadowDepth = 6,
                    Opacity = 0.55
                }
            };
            if (minWidth > 0) outer.MinWidth = minWidth;
            if (!double.IsNaN(width)) outer.Width = width;

            var innerGrid = new Grid();

            var frostCrystalLayer = new Grid { IsHitTestVisible = false };
            var contentHost = new Border
            {
                Padding = padding,
                Child = content
            };

            innerGrid.Children.Add(contentHost);
            outer.Child = innerGrid;
            return outer;
        }

        private Border BuildCenterHudCard()
        {
            var stack = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center
            };

            // Status row
            var statusRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 18)
            };

            _statusEye = CreateGreenEyeLogo(24, 15, true);
            _statusEye.Margin = new Thickness(0, 0, 10, 0);

            _statusText = new TextBlock
            {
                Text = "AWAKE  •  SYSTEM & DISPLAY ACTIVE",
                Foreground = NeonGreenBrush,
                FontFamily = new System.Windows.Media.FontFamily("Consolas"),
                FontSize = 14,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            };

            statusRow.Children.Add(_statusEye);
            statusRow.Children.Add(_statusText);
            stack.Children.Add(statusRow);

            // Main 7-segment LCD elapsed timer
            _mainClock = new SevenSegmentDisplay(58, 6.5, 8)
            {
                Text = "00:00:00",
                Margin = new Thickness(0, 4, 0, 14)
            };
            stack.Children.Add(_mainClock);

            // Remaining countdown row
            var remRow = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 0, 0, 18)
            };

            _remLabel = new TextBlock
            {
                Text = "REM ",
                Foreground = NeonGreenBrush,
                FontFamily = new System.Windows.Media.FontFamily("Consolas"),
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 0)
            };

            _remClock = new SevenSegmentDisplay(20, 2.5, 3.5)
            {
                Text = "04:00:00",
                VerticalAlignment = VerticalAlignment.Center
            };

            remRow.Children.Add(_remLabel);
            remRow.Children.Add(_remClock);
            stack.Children.Add(remRow);

            // Telemetry bar
            var telemetryGrid = new Border
            {
                BorderBrush = new SolidColorBrush(Color.FromArgb(0x44, 0x39, 0xFF, 0x14)),
                BorderThickness = new Thickness(0, 1, 0, 1),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 0, 0, 20)
            };

            var telStack = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center
            };

            _powerText = CreateTelemetryText("AC 100%");
            _cpuText = CreateTelemetryText("CPU 0%");
            _modeText = CreateTelemetryText("SHIELD ON");

            telStack.Children.Add(_powerText);
            telStack.Children.Add(CreateTelemetryDivider());
            telStack.Children.Add(_cpuText);
            telStack.Children.Add(CreateTelemetryDivider());
            telStack.Children.Add(_modeText);

            telemetryGrid.Child = telStack;
            stack.Children.Add(telemetryGrid);

            // Hold ESC / Click to Unlock pill
            var escContainer = new Grid
            {
                Width = 260,
                Height = 40,
                Cursor = Cursors.Hand
            };

            var escBg = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0x33, 0x39, 0xFF, 0x14)),
                BorderBrush = NeonGreenBrush,
                BorderThickness = new Thickness(1.2),
                CornerRadius = new CornerRadius(20)
            };

            _escProgressFill = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(0x77, 0x39, 0xFF, 0x14)),
                CornerRadius = new CornerRadius(20),
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = 0
            };

            _escButtonText = new TextBlock
            {
                Text = "HOLD ESC OR CLICK TO UNLOCK",
                Foreground = NeonGreenBrush,
                FontFamily = new System.Windows.Media.FontFamily("Consolas"),
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            escContainer.Children.Add(escBg);
            escContainer.Children.Add(_escProgressFill);
            escContainer.Children.Add(_escButtonText);
            escContainer.MouseLeftButtonUp += (s, e) => UnlockToTray();

            stack.Children.Add(escContainer);

            return CreateFrostedGlassCard(stack, 20, new Thickness(38, 28, 38, 28), minWidth: 460);
        }

        private Border BuildControlsCard()
        {
            var stack = new StackPanel();

            // Header
            var header = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Margin = new Thickness(0, 0, 0, 12)
            };
            var headerEye = CreateGreenEyeLogo(18, 12, false);
            headerEye.Margin = new Thickness(0, 0, 8, 0);
            header.Children.Add(headerEye);
            header.Children.Add(new TextBlock
            {
                Text = "Screen Awake  •  ",
                Foreground = Brushes.White,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI"),
                FontSize = 13,
                FontWeight = FontWeights.SemiBold
            });
            header.Children.Add(new TextBlock
            {
                Text = "Active",
                Foreground = NeonGreenBrush,
                FontFamily = new System.Windows.Media.FontFamily("Segoe UI"),
                FontSize = 13,
                FontWeight = FontWeights.Bold
            });
            stack.Children.Add(header);

            // Duration pills
            var durPanel = new UniformGrid
            {
                Columns = 4,
                Margin = new Thickness(0, 0, 0, 14)
            };

            _durationButtons = new Button[_durationLabels.Length];
            for (int i = 0; i < _durationLabels.Length; i++)
            {
                int idx = i;
                var btn = new Button
                {
                    Content = _durationLabels[i],
                    Margin = new Thickness(i == 0 ? 0 : 4, 0, 0, 0),
                    Height = 28,
                    FontSize = 11.5,
                    FontWeight = FontWeights.SemiBold,
                    Cursor = Cursors.Hand,
                    BorderThickness = new Thickness(0)
                };
                btn.Template = CreatePillButtonTemplate();
                btn.Click += (s, e) =>
                {
                    _targetDuration = _durationValues[idx];
                    UpdateDurationButtons();
                    UpdateTelemetry();
                };
                _durationButtons[i] = btn;
                durPanel.Children.Add(btn);
            }
            stack.Children.Add(durPanel);

            // Toggles
            stack.Children.Add(CreateToggleRow("Shield Mode (Block Clicks)", _shieldMode, val =>
            {
                _shieldMode = val;
                if (_hwnd != IntPtr.Zero)
                {
                    NativeMethods.SetClickThrough(_hwnd, !val);
                }
                UpdateTelemetry();
            }));

            stack.Children.Add(CreateToggleRow("Allow Display Sleep (OLED)", _allowDisplaySleep, val =>
            {
                _allowDisplaySleep = val;
                ApplyExecutionState();
                UpdateTelemetry();
            }));

            stack.Children.Add(CreateToggleRow("Battery Fail-Safe (15%)", _batteryFailSafe, val =>
            {
                _batteryFailSafe = val;
            }));

            // Transparency slider (10% to 90%, default 40% transparent)
            stack.Children.Add(CreateTransparencySliderRow());

            // Bottom action buttons
            var btnRow = new UniformGrid
            {
                Columns = 2,
                Margin = new Thickness(0, 10, 0, 0)
            };

            var unlockBtn = new Button
            {
                Content = "Run in Background",
                ToolTip = "Hide overlay to system tray while keeping PC awake (Ctrl+Alt+U)",
                Height = 30,
                Margin = new Thickness(0, 0, 4, 0),
                Background = PillInactiveBg,
                Foreground = Brushes.White,
                FontSize = 11.5,
                Cursor = Cursors.Hand,
                Template = CreatePillButtonTemplate()
            };
            unlockBtn.Click += (s, e) => UnlockToTray();

            var exitBtn = new Button
            {
                Content = "Exit App",
                Height = 30,
                Margin = new Thickness(4, 0, 0, 0),
                Background = new SolidColorBrush(Color.FromArgb(0x55, 0x60, 0x18, 0x18)),
                Foreground = Brushes.White,
                FontSize = 11.5,
                Cursor = Cursors.Hand,
                Template = CreatePillButtonTemplate()
            };
            exitBtn.Click += (s, e) => Close();

            btnRow.Children.Add(unlockBtn);
            btnRow.Children.Add(exitBtn);
            stack.Children.Add(btnRow);

            return CreateFrostedGlassCard(stack, 14, new Thickness(18, 16, 18, 16), width: 310);
        }

        private static ControlTemplate CreatePillButtonTemplate()
        {
            var template = new ControlTemplate(typeof(Button));
            var border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(Button.BackgroundProperty));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
            var content = new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            content.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(content);
            template.VisualTree = border;
            return template;
        }

        private UIElement CreateToggleRow(string label, bool initialState, Action<bool> onChanged)
        {
            var row = new Grid
            {
                Margin = new Thickness(0, 4, 0, 6)
            };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var text = new TextBlock
            {
                Text = label,
                Foreground = MutedTextBrush,
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(text, 0);

            bool state = initialState;
            var track = new Border
            {
                Width = 38,
                Height = 20,
                CornerRadius = new CornerRadius(10),
                Background = state ? NeonGreenBrush : PillInactiveBg,
                Cursor = Cursors.Hand,
                Padding = new Thickness(2)
            };

            var knob = new Ellipse
            {
                Width = 16,
                Height = 16,
                Fill = state ? DarkTextBrush : Brushes.White,
                HorizontalAlignment = state ? HorizontalAlignment.Right : HorizontalAlignment.Left
            };
            track.Child = knob;

            track.MouseLeftButtonUp += (s, e) =>
            {
                state = !state;
                track.Background = state ? NeonGreenBrush : PillInactiveBg;
                knob.Fill = state ? DarkTextBrush : Brushes.White;
                knob.HorizontalAlignment = state ? HorizontalAlignment.Right : HorizontalAlignment.Left;
                onChanged(state);
            };
            Grid.SetColumn(track, 1);

            row.Children.Add(text);
            row.Children.Add(track);
            return row;
        }

        private UIElement CreateTransparencySliderRow()
        {
            var container = new StackPanel
            {
                Margin = new Thickness(0, 6, 0, 4)
            };

            var topRow = new Grid { Margin = new Thickness(0, 0, 0, 4) };
            topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            topRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var label = new TextBlock
            {
                Text = "Transparency",
                Foreground = MutedTextBrush,
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(label, 0);

            var pctLabel = new TextBlock
            {
                Text = "40%",
                Foreground = NeonGreenBrush,
                FontFamily = new System.Windows.Media.FontFamily("Consolas"),
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(pctLabel, 1);

            topRow.Children.Add(label);
            topRow.Children.Add(pctLabel);

            var slider = new Slider
            {
                Minimum = 10,
                Maximum = 90,
                Value = 40,
                TickFrequency = 1,
                IsSnapToTickEnabled = true,
                Foreground = NeonGreenBrush,
                Cursor = Cursors.Hand
            };
            slider.ValueChanged += (s, e) =>
            {
                int transparencyPct = (int)Math.Round(e.NewValue);
                pctLabel.Text = transparencyPct + "%";
                byte alpha = (byte)Math.Round((100.0 - transparencyPct) / 100.0 * 255.0);
                Background = new SolidColorBrush(Color.FromArgb(alpha, 0x06, 0x0C, 0x08));
            };

            container.Children.Add(topRow);
            container.Children.Add(slider);
            return container;
        }

        private void UpdateDurationButtons()
        {
            for (int i = 0; i < _durationButtons.Length; i++)
            {
                bool selected = _durationValues[i] == _targetDuration;
                _durationButtons[i].Background = selected ? NeonGreenBrush : PillInactiveBg;
                _durationButtons[i].Foreground = selected ? DarkTextBrush : Brushes.White;
            }
        }

        private static TextBlock CreateTelemetryText(string initial)
        {
            return new TextBlock
            {
                Text = initial,
                Foreground = NeonGreenBrush,
                FontFamily = new System.Windows.Media.FontFamily("Consolas"),
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        private static TextBlock CreateTelemetryDivider()
        {
            return new TextBlock
            {
                Text = "  |  ",
                Foreground = DimGreenBrush,
                FontFamily = new System.Windows.Media.FontFamily("Consolas"),
                FontSize = 13,
                VerticalAlignment = VerticalAlignment.Center
            };
        }

        private void OnTick(object sender, EventArgs e)
        {
            UpdateTelemetry();
        }

        private void UpdateTelemetry()
        {
            TimeSpan elapsed = DateTime.Now - _startTime;
            _mainClock.Text = string.Format("{0:00}:{1:00}:{2:00}",
                (int)elapsed.TotalHours, elapsed.Minutes, elapsed.Seconds);

            if (_targetDuration.HasValue)
            {
                TimeSpan rem = _targetDuration.Value - elapsed;
                if (rem <= TimeSpan.Zero)
                {
                    _remLabel.Text = "DONE ";
                    _remClock.Text = "00:00:00";
                    if (_isAwakeActive)
                    {
                        _isAwakeActive = false;
                        ReleaseExecutionState();
                        _statusText.Text = "TIMER COMPLETE  •  SLEEP ALLOWED";
                    }
                }
                else
                {
                    _remLabel.Text = "REM ";
                    _remClock.Text = string.Format("{0:00}:{1:00}:{2:00}",
                        (int)rem.TotalHours, rem.Minutes, rem.Seconds);
                }
            }
            else
            {
                _remLabel.Text = "MODE: INDEFINITE";
                _remClock.Text = "";
            }

            // Pulse status eye gently
            _statusEye.Opacity = (DateTime.Now.Second % 2 == 0) ? 1.0 : 0.55;

            // Power status & Battery fail-safe
            var pwr = Forms.SystemInformation.PowerStatus;
            int pct = (int)Math.Round(pwr.BatteryLifePercent * 100);
            bool onAc = pwr.PowerLineStatus == Forms.PowerLineStatus.Online;
            _powerText.Text = onAc ? string.Format("AC {0}%", pct) : string.Format("BAT {0}%", pct);

            if (_batteryFailSafe && !onAc && pct <= 15 && _isAwakeActive)
            {
                _isAwakeActive = false;
                ReleaseExecutionState();
                _statusText.Text = "BATTERY LOW (<15%)  •  SLEEP ALLOWED";
            }

            // CPU
            if (_cpuCounter != null)
            {
                try { _lastCpu = _cpuCounter.NextValue(); } catch { }
            }
            _cpuText.Text = string.Format("CPU {0:0}%", _lastCpu);

            _modeText.Text = _shieldMode ? "SHIELD ON" : "CLICK-THROUGH";
            if (_isAwakeActive)
            {
                _statusText.Text = _allowDisplaySleep
                    ? "AWAKE  •  SYSTEM ACTIVE (OLED SAFE)"
                    : "AWAKE  •  SYSTEM & DISPLAY ACTIVE";
            }
        }

        private void ApplyExecutionState()
        {
            if (!_isAwakeActive) return;

            var flags = NativeMethods.EXECUTION_STATE.ES_CONTINUOUS |
                        NativeMethods.EXECUTION_STATE.ES_SYSTEM_REQUIRED;

            if (!_allowDisplaySleep)
            {
                flags |= NativeMethods.EXECUTION_STATE.ES_DISPLAY_REQUIRED;
            }

            NativeMethods.SetThreadExecutionState(flags);
        }

        private static void ReleaseExecutionState()
        {
            NativeMethods.SetThreadExecutionState(NativeMethods.EXECUTION_STATE.ES_CONTINUOUS);
        }

        private void OnWindowKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == Key.Escape && !_escPressStart.HasValue)
            {
                _escPressStart = DateTime.Now;
                _escHoldTimer.Start();
            }
        }

        private void OnWindowKeyUp(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                _escPressStart = null;
                _escHoldTimer.Stop();
                _escProgressFill.Width = 0;
            }
        }

        private void OnEscHoldTick(object sender, EventArgs e)
        {
            if (!_escPressStart.HasValue) return;
            double progress = (DateTime.Now - _escPressStart.Value).TotalMilliseconds / 1000.0;
            _escProgressFill.Width = Math.Min(260, progress * 260);
            if (progress >= 1.0)
            {
                _escPressStart = null;
                _escHoldTimer.Stop();
                _escProgressFill.Width = 0;
                UnlockToTray();
            }
        }

        private void UnlockToTray()
        {
            Hide();
            if (_trayIcon != null)
            {
                _trayIcon.ShowBalloonTip(2000, "Screen Awake",
                    "Overlay hidden. PC stays awake in background. Press Ctrl+Alt+U or click tray icon to restore.",
                    Forms.ToolTipIcon.Info);
            }
        }

        private void ToggleOverlayVisibility()
        {
            if (IsVisible)
            {
                UnlockToTray();
            }
            else
            {
                Show();
                Activate();
            }
        }

        private static FrameworkElement CreateGreenEyeLogo(double width, double height, bool withGlow)
        {
            // Scale slightly taller box so the sweeping upper eyelid & deep lower lid fit cleanly
            double boxH = Math.Max(height, width * 0.72);
            var canvas = new Canvas
            {
                Width = width,
                Height = boxH,
                VerticalAlignment = VerticalAlignment.Center
            };
            if (withGlow)
            {
                canvas.Effect = new DropShadowEffect { Color = NeonGreen, BlurRadius = 10, ShadowDepth = 0, Opacity = 0.85 };
            }

            // Clipped interior of the eye so the iris & pupil are half-covered by the upper eyelid
            var eyeClip = new PathGeometry();
            var clipFig = new PathFigure { StartPoint = new Point(width * 0.06, boxH * 0.44), IsClosed = true };
            clipFig.Segments.Add(new BezierSegment(
                new Point(width * 0.28, boxH * 0.18),
                new Point(width * 0.56, boxH * 0.34),
                new Point(width * 0.88, boxH * 0.58), true));
            clipFig.Segments.Add(new BezierSegment(
                new Point(width * 0.64, boxH * 0.94),
                new Point(width * 0.24, boxH * 0.90),
                new Point(width * 0.06, boxH * 0.44), true));
            eyeClip.Figures.Add(clipFig);

            var clippedInner = new Canvas
            {
                Width = width,
                Height = boxH,
                Clip = eyeClip
            };

            double cx = width * 0.50;
            double cy = boxH * 0.44;
            double irisD = width * 0.42;
            var iris = new Ellipse { Width = irisD, Height = irisD, Fill = NeonGreenBrush };
            Canvas.SetLeft(iris, cx - irisD / 2.0);
            Canvas.SetTop(iris, cy - irisD / 2.0);
            clippedInner.Children.Add(iris);

            double pupilD = width * 0.20;
            var pupil = new Ellipse { Width = pupilD, Height = pupilD, Fill = DarkTextBrush };
            Canvas.SetLeft(pupil, cx - pupilD / 2.0);
            Canvas.SetTop(pupil, cy - pupilD / 2.0);
            clippedInner.Children.Add(pupil);

            canvas.Children.Add(clippedInner);

            double stroke = Math.Max(1.6, width * 0.085);

            // Lower eyelid curve
            var lowerGeo = new PathGeometry();
            var lowerFig = new PathFigure { StartPoint = new Point(width * 0.06, boxH * 0.44), IsClosed = false };
            lowerFig.Segments.Add(new BezierSegment(
                new Point(width * 0.24, boxH * 0.90),
                new Point(width * 0.64, boxH * 0.94),
                new Point(width * 0.88, boxH * 0.58), true));
            lowerGeo.Figures.Add(lowerFig);

            canvas.Children.Add(new Path
            {
                Data = lowerGeo,
                Stroke = NeonGreenBrush,
                StrokeThickness = stroke,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            });

            // Bold sweeping upper hooded eyelid extending past both corners
            var upperGeo = new PathGeometry();
            var upperFig = new PathFigure { StartPoint = new Point(width * 0.04, boxH * 0.26), IsClosed = false };
            upperFig.Segments.Add(new BezierSegment(
                new Point(width * 0.35, boxH * 0.12),
                new Point(width * 0.66, boxH * 0.56),
                new Point(width * 0.95, boxH * 0.53), true));
            upperGeo.Figures.Add(upperFig);

            canvas.Children.Add(new Path
            {
                Data = upperGeo,
                Stroke = NeonGreenBrush,
                StrokeThickness = stroke,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round
            });

            return canvas;
        }

        private void SetupTrayIcon()
        {
            System.Drawing.Icon trayIco = null;
            try
            {
                trayIco = System.Drawing.Icon.ExtractAssociatedIcon(System.Reflection.Assembly.GetExecutingAssembly().Location);
            }
            catch { }

            if (trayIco == null)
            {
                var bmp = new Bitmap(16, 16);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    g.Clear(System.Drawing.Color.FromArgb(10, 18, 12));
                    using (var pen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(57, 255, 20), 1.6f))
                    {
                        g.DrawEllipse(pen, 1, 3, 13, 9);
                    }
                    using (var brush = new System.Drawing.SolidBrush(System.Drawing.Color.FromArgb(57, 255, 20)))
                    {
                        g.FillEllipse(brush, 5, 5, 5, 5);
                    }
                }
                trayIco = System.Drawing.Icon.FromHandle(bmp.GetHicon());
            }

            _trayIcon = new Forms.NotifyIcon
            {
                Icon = trayIco,
                Text = "Screen Awake (Ctrl+Alt+U to toggle)",
                Visible = true
            };

            var menu = new Forms.ContextMenuStrip();
            menu.Items.Add("Show Glass Overlay (Ctrl+Alt+U)", null, (s, e) => { Show(); Activate(); });
            menu.Items.Add("Run in Background (Hide Overlay)", null, (s, e) => Hide());
            menu.Items.Add(new Forms.ToolStripSeparator());
            var pauseItem = new Forms.ToolStripMenuItem("Pause Keep-Awake");
            pauseItem.Click += (s, e) =>
            {
                _isAwakeActive = !_isAwakeActive;
                if (_isAwakeActive)
                {
                    ApplyExecutionState();
                    pauseItem.Text = "Pause Keep-Awake";
                }
                else
                {
                    ReleaseExecutionState();
                    _statusText.Text = "PAUSED  •  SLEEP ALLOWED";
                    pauseItem.Text = "Resume Keep-Awake";
                }
                UpdateTelemetry();
            };
            menu.Items.Add(pauseItem);
            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add("Exit Screen Awake", null, (s, e) => Close());
            _trayIcon.ContextMenuStrip = menu;
            _trayIcon.MouseClick += (s, e) =>
            {
                if (e.Button == Forms.MouseButtons.Left)
                {
                    ToggleOverlayVisibility();
                }
            };
        }

        private void OnWindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            _tickTimer.Stop();
            _escHoldTimer.Stop();
            ReleaseExecutionState();

            if (_hwnd != IntPtr.Zero)
            {
                NativeMethods.UnregisterHotKey(_hwnd, HOTKEY_ID);
            }

            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
            }

            if (_cpuCounter != null)
            {
                _cpuCounter.Dispose();
            }
        }
    }
}
