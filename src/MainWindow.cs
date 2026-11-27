using System;
using System.Diagnostics;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;
using Microsoft.Win32;
using DrawingColor = System.Drawing.Color;
using Forms = System.Windows.Forms;
using MediaColor = System.Windows.Media.Color;
using MediaBrushes = System.Windows.Media.Brushes;
using MediaFontFamily = System.Windows.Media.FontFamily;
using MediaPoint = System.Windows.Point;

namespace NetPet
{
    public class MainWindow : Window
    {
        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const string AutoStartRegKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AutoStartAppName = "NetPet";

        [DllImport("user32.dll", EntryPoint = "GetWindowLong")]
        private static extern int GetWindowLong32(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "GetWindowLongPtr")]
        private static extern IntPtr GetWindowLongPtr64(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll", EntryPoint = "SetWindowLong")]
        private static extern int SetWindowLong32(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll", EntryPoint = "SetWindowLongPtr")]
        private static extern IntPtr SetWindowLongPtr64(IntPtr hWnd, int nIndex, IntPtr dwNewLong);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        private static long GetWindowExStyle(IntPtr hwnd)
        {
            if (IntPtr.Size == 8)
            {
                return GetWindowLongPtr64(hwnd, GWL_EXSTYLE).ToInt64();
            }
            return GetWindowLong32(hwnd, GWL_EXSTYLE);
        }

        private static void SetWindowExStyle(IntPtr hwnd, long exStyle)
        {
            if (IntPtr.Size == 8)
            {
                SetWindowLongPtr64(hwnd, GWL_EXSTYLE, new IntPtr(exStyle));
            }
            else
            {
                SetWindowLong32(hwnd, GWL_EXSTYLE, (int)exStyle);
            }
        }

        private enum VisualTheme
        {
            Normal,
            GeoAlert,
            Error
        }

        private class RouteDetailDrawer
        {
            public Border RootBorder { get; private set; }
            public bool IsExpanded { get; private set; }

            private readonly Border _typePillBorder;
            private readonly SolidColorBrush _typePillBg;
            private readonly TextBlock _typePillText;

            private readonly Border _riskPillBorder;
            private readonly SolidColorBrush _riskPillBg;
            private readonly TextBlock _riskPillText;
            private readonly Ellipse[] _riskDots = new Ellipse[5];
            private readonly SolidColorBrush[] _riskDotBrushes = new SolidColorBrush[5];

            private readonly Border _nativePillBorder;
            private readonly SolidColorBrush _nativePillBg;
            private readonly TextBlock _nativePillText;

            private readonly TextBlock _agCheckActionText;
            private readonly TextBlock _numericText;
            private readonly Path _eyeIconPath;
            private readonly Border _eyeButton;

            private readonly Border _sharedPillBorder;
            private readonly SolidColorBrush _sharedPillBg;
            private readonly TextBlock _sharedPillText;

            private bool _numericVisible;
            private string _currentNumericValue = "--";
            private bool _checkRunning;

            private static readonly MediaColor[] DotColors = new MediaColor[]
            {
                MediaColor.FromRgb(34, 139, 34),
                MediaColor.FromRgb(110, 200, 60),
                MediaColor.FromRgb(210, 210, 40),
                MediaColor.FromRgb(235, 150, 35),
                MediaColor.FromRgb(220, 50, 45)
            };

            public RouteDetailDrawer(Action onAgCheckClick, Action<string> onCopyNumeric)
            {
                RootBorder = new Border
                {
                    Visibility = Visibility.Collapsed,
                    Margin = new Thickness(0, 6, 0, 0),
                    Padding = new Thickness(9, 6, 9, 6),
                    CornerRadius = new CornerRadius(8),
                    Background = new SolidColorBrush(MediaColor.FromArgb(46, 8, 12, 22)),
                    BorderBrush = new SolidColorBrush(MediaColor.FromArgb(35, 255, 255, 255)),
                    BorderThickness = new Thickness(0.7)
                };

                var rowsStack = new StackPanel();

                // Row 1: IP 类型
                _typePillBg = new SolidColorBrush(MediaColor.FromArgb(75, 148, 163, 184));
                _typePillText = MakePillText("检测中...");
                _typePillBorder = MakePillBorder(_typePillBg, _typePillText);
                rowsStack.Children.Add(MakeRow("IP 类型", _typePillBorder, true));

                // Row 2: 风控值
                var riskContainer = new Border
                {
                    CornerRadius = new CornerRadius(11),
                    Background = new SolidColorBrush(MediaColor.FromArgb(36, 255, 255, 255)),
                    BorderBrush = new SolidColorBrush(MediaColor.FromArgb(50, 255, 255, 255)),
                    BorderThickness = new Thickness(0.7),
                    Padding = new Thickness(5, 2, 5, 2)
                };
                var riskStack = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    VerticalAlignment = VerticalAlignment.Center
                };
                for (int i = 0; i < 2; i++)
                {
                    _riskDotBrushes[i] = new SolidColorBrush(DotColors[i]);
                    _riskDots[i] = MakeRiskDot(_riskDotBrushes[i]);
                    riskStack.Children.Add(_riskDots[i]);
                }
                _riskPillBg = new SolidColorBrush(MediaColor.FromArgb(180, 150, 195, 75));
                _riskPillText = MakePillText("--%");
                _riskPillBorder = new Border
                {
                    CornerRadius = new CornerRadius(9),
                    Background = _riskPillBg,
                    Padding = new Thickness(8, 1, 8, 1),
                    Margin = new Thickness(3, 0, 3, 0),
                    Child = _riskPillText
                };
                riskStack.Children.Add(_riskPillBorder);
                for (int i = 2; i < 5; i++)
                {
                    _riskDotBrushes[i] = new SolidColorBrush(DotColors[i]);
                    _riskDots[i] = MakeRiskDot(_riskDotBrushes[i]);
                    riskStack.Children.Add(_riskDots[i]);
                }
                riskContainer.Child = riskStack;
                rowsStack.Children.Add(MakeRow("风控值", riskContainer, true));

                // Row 3: 原生 IP
                _nativePillBg = new SolidColorBrush(MediaColor.FromArgb(80, 217, 155, 38));
                _nativePillText = MakePillText("检测中...");
                _nativePillBorder = MakePillBorder(_nativePillBg, _nativePillText);
                rowsStack.Children.Add(MakeRow("原生 IP", _nativePillBorder, true));

                // Row 4: 端点专项检测
                _agCheckActionText = new TextBlock
                {
                    Text = "点击检测",
                    FontFamily = new MediaFontFamily("Microsoft YaHei UI"),
                    FontSize = 10.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = new SolidColorBrush(MediaColor.FromRgb(96, 165, 250)),
                    TextDecorations = TextDecorations.Underline,
                    Cursor = Cursors.Hand,
                    TextTrimming = TextTrimming.CharacterEllipsis,
                    ToolTip = "点击检测自定义目标站点 / 204 API / 账号与区域"
                };
                _agCheckActionText.MouseLeftButtonUp += (s, e) =>
                {
                    e.Handled = true;
                    if (!_checkRunning && onAgCheckClick != null)
                    {
                        onAgCheckClick();
                    }
                };
                rowsStack.Children.Add(MakeRow("端点检测", _agCheckActionText, true));

                // Row 5: IP 地址(数字)
                var numStack = new StackPanel
                {
                    Orientation = Orientation.Horizontal,
                    VerticalAlignment = VerticalAlignment.Center
                };
                _numericText = new TextBlock
                {
                    Text = "********",
                    FontFamily = new MediaFontFamily("Cascadia Mono, Consolas"),
                    FontSize = 10.8,
                    Foreground = new SolidColorBrush(MediaColor.FromArgb(230, 226, 232, 240)),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(0, 0, 6, 0),
                    Cursor = Cursors.Hand,
                    ToolTip = "显示后点击可复制数字 IP"
                };
                _numericText.MouseLeftButtonUp += (s, e) =>
                {
                    e.Handled = true;
                    if (_numericVisible && !string.IsNullOrEmpty(_currentNumericValue) && _currentNumericValue != "--" && onCopyNumeric != null)
                    {
                        onCopyNumeric(_currentNumericValue);
                    }
                };

                _eyeIconPath = new Path
                {
                    Width = 13,
                    Height = 9,
                    Stretch = Stretch.Uniform,
                    Stroke = new SolidColorBrush(MediaColor.FromArgb(210, 203, 213, 225)),
                    StrokeThickness = 1.4,
                    Data = Geometry.Parse("M1,5 C4,1 10,1 13,5 C10,9 4,9 1,5 Z M7,3.3 A1.7,1.7 0 1 0 7,6.7 A1.7,1.7 0 1 0 7,3.3")
                };
                _eyeButton = new Border
                {
                    Background = new SolidColorBrush(MediaColor.FromArgb(25, 255, 255, 255)),
                    CornerRadius = new CornerRadius(5),
                    Padding = new Thickness(4, 2, 4, 2),
                    Cursor = Cursors.Hand,
                    ToolTip = "显示 / 隐藏数字 IP",
                    Child = _eyeIconPath
                };
                _eyeButton.MouseLeftButtonUp += (s, e) =>
                {
                    e.Handled = true;
                    _numericVisible = !_numericVisible;
                    RefreshNumericText();
                };

                numStack.Children.Add(_numericText);
                numStack.Children.Add(_eyeButton);
                rowsStack.Children.Add(MakeRow("IP 地址(数字)", numStack, true));

                // Row 6: 共享人数
                _sharedPillBg = new SolidColorBrush(MediaColor.FromArgb(80, 217, 155, 38));
                _sharedPillText = MakePillText("检测中...");
                _sharedPillBorder = MakePillBorder(_sharedPillBg, _sharedPillText);
                rowsStack.Children.Add(MakeRow("共享人数", _sharedPillBorder, false));

                RootBorder.Child = rowsStack;
            }

            private static TextBlock MakePillText(string initial)
            {
                return new TextBlock
                {
                    Text = initial,
                    FontFamily = new MediaFontFamily("Microsoft YaHei UI"),
                    FontSize = 10,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = MediaBrushes.White
                };
            }

            private static Border MakePillBorder(SolidColorBrush bg, TextBlock child)
            {
                return new Border
                {
                    CornerRadius = new CornerRadius(9),
                    Background = bg,
                    BorderBrush = new SolidColorBrush(MediaColor.FromArgb(55, 255, 255, 255)),
                    BorderThickness = new Thickness(0.6),
                    Padding = new Thickness(8, 1.5, 8, 1.5),
                    Child = child
                };
            }

            private static Ellipse MakeRiskDot(SolidColorBrush brush)
            {
                return new Ellipse
                {
                    Width = 7,
                    Height = 7,
                    Fill = brush,
                    Margin = new Thickness(1.5, 0, 1.5, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
            }

            private static UIElement MakeRow(string label, UIElement rightContent, bool withDivider)
            {
                var stack = new StackPanel();
                var grid = new Grid { Margin = new Thickness(0, 2.5, 0, 2.5) };
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(86) });
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                var lbl = new TextBlock
                {
                    Text = label,
                    FontFamily = new MediaFontFamily("Microsoft YaHei UI"),
                    FontSize = 10.5,
                    Foreground = new SolidColorBrush(MediaColor.FromArgb(190, 203, 213, 225)),
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(lbl, 0);

                var rightHost = new ContentControl
                {
                    Content = rightContent,
                    HorizontalAlignment = HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Grid.SetColumn(rightHost, 1);

                grid.Children.Add(lbl);
                grid.Children.Add(rightHost);
                stack.Children.Add(grid);

                if (withDivider)
                {
                    stack.Children.Add(new System.Windows.Shapes.Rectangle
                    {
                        Height = 0.7,
                        Fill = new SolidColorBrush(MediaColor.FromArgb(20, 255, 255, 255))
                    });
                }

                return stack;
            }

            public void Toggle()
            {
                IsExpanded = !IsExpanded;
                RootBorder.Visibility = IsExpanded ? Visibility.Visible : Visibility.Collapsed;
            }

            public void SetCheckRunning()
            {
                _checkRunning = true;
                _agCheckActionText.Text = "检测中...";
                _agCheckActionText.Foreground = new SolidColorBrush(MediaColor.FromRgb(253, 230, 138));
                _agCheckActionText.TextDecorations = null;
            }

            public void SetCheckResult(EndpointCheckResult res)
            {
                _checkRunning = false;
                if (res == null)
                {
                    _agCheckActionText.Text = "点击检测";
                    _agCheckActionText.Foreground = new SolidColorBrush(MediaColor.FromRgb(96, 165, 250));
                    _agCheckActionText.TextDecorations = TextDecorations.Underline;
                    return;
                }

                _agCheckActionText.Text = res.SummaryText;
                bool allGood = res.SiteOk && res.ApiOk && res.AccountsOk && res.RegionOk;
                _agCheckActionText.Foreground = allGood
                    ? new SolidColorBrush(MediaColor.FromRgb(110, 231, 183))
                    : new SolidColorBrush(MediaColor.FromRgb(253, 224, 71));
                _agCheckActionText.TextDecorations = null;
            }

            public void UpdateProfile(IpRiskProfile risk, string unavailableHint)
            {
                if (risk == null)
                {
                    string hint = string.IsNullOrEmpty(unavailableHint) ? "暂无 IP 数据" : unavailableHint;
                    _typePillText.Text = hint;
                    _typePillBg.Color = MediaColor.FromArgb(75, 100, 116, 139);
                    _riskPillText.Text = "--";
                    _riskPillBg.Color = MediaColor.FromArgb(75, 100, 116, 139);
                    _nativePillText.Text = "--";
                    _nativePillBg.Color = MediaColor.FromArgb(75, 100, 116, 139);
                    _sharedPillText.Text = "--";
                    _sharedPillBg.Color = MediaColor.FromArgb(75, 100, 116, 139);
                    _currentNumericValue = "--";
                    RefreshNumericText();
                    return;
                }

                // 1. IP 类型
                _typePillText.Text = risk.IpTypeLabel;
                if (risk.IsProxyOrVpn)
                {
                    _typePillBg.Color = MediaColor.FromArgb(190, 220, 38, 38);
                }
                else if (risk.IsDatacenter)
                {
                    _typePillBg.Color = MediaColor.FromArgb(185, 205, 118, 112);
                }
                else if (risk.IsMobile)
                {
                    _typePillBg.Color = MediaColor.FromArgb(175, 56, 189, 248);
                }
                else
                {
                    _typePillBg.Color = MediaColor.FromArgb(180, 16, 185, 129);
                }

                // 2. 风控值
                _riskPillText.Text = risk.RiskScore + "% " + risk.RiskLevelLabel;
                int activeBucket;
                if (risk.RiskScore <= 15)
                {
                    _riskPillBg.Color = MediaColor.FromArgb(205, 34, 150, 75);
                    activeBucket = 0;
                }
                else if (risk.RiskScore <= 30)
                {
                    _riskPillBg.Color = MediaColor.FromArgb(205, 115, 185, 65);
                    activeBucket = 1;
                }
                else if (risk.RiskScore <= 55)
                {
                    _riskPillBg.Color = MediaColor.FromArgb(205, 165, 195, 70);
                    activeBucket = 2;
                }
                else if (risk.RiskScore <= 75)
                {
                    _riskPillBg.Color = MediaColor.FromArgb(205, 225, 145, 35);
                    activeBucket = 3;
                }
                else
                {
                    _riskPillBg.Color = MediaColor.FromArgb(215, 220, 45, 45);
                    activeBucket = 4;
                }
                for (int i = 0; i < 5; i++)
                {
                    byte alpha = (i == activeBucket) ? (byte)255 : (byte)135;
                    _riskDotBrushes[i].Color = MediaColor.FromArgb(alpha, DotColors[i].R, DotColors[i].G, DotColors[i].B);
                }

                // 3. 原生 IP
                string rirSuffix = !string.IsNullOrEmpty(risk.RirName) ? (" (" + risk.RirName + ")") : string.Empty;
                _nativePillText.Text = risk.NativeLabel + rirSuffix;
                _nativePillBg.Color = risk.IsNativeIp
                    ? MediaColor.FromArgb(185, 16, 185, 129)
                    : MediaColor.FromArgb(195, 217, 155, 38);

                // 5. 数字 IP
                _currentNumericValue = string.IsNullOrEmpty(risk.IpNumeric) ? "--" : risk.IpNumeric;
                RefreshNumericText();

                // 6. 共享人数
                _sharedPillText.Text = risk.SharedUsersLabel;
                if (risk.SharedUsersTier == 0)
                {
                    _sharedPillBg.Color = MediaColor.FromArgb(185, 16, 185, 129);
                }
                else if (risk.SharedUsersTier == 1)
                {
                    _sharedPillBg.Color = MediaColor.FromArgb(185, 101, 163, 13);
                }
                else if (risk.SharedUsersTier == 2)
                {
                    _sharedPillBg.Color = MediaColor.FromArgb(195, 217, 155, 38);
                }
                else
                {
                    _sharedPillBg.Color = MediaColor.FromArgb(200, 220, 38, 38);
                }
            }

            private void RefreshNumericText()
            {
                if (_numericVisible)
                {
                    _numericText.Text = _currentNumericValue;
                }
                else
                {
                    _numericText.Text = "********";
                }
            }
        }

        private readonly WidgetConfig _config;
        private readonly IpGeoService _geoService = new IpGeoService();
        private readonly CancellationTokenSource _cts = new CancellationTokenSource();
        private readonly bool _isAutoStart;

        private IpInfo _lastInfo;
        private EndpointRouteInfo _lastAgInfo;
        private ProxyGuardStatus _lastGuardStatus;
        private bool _wasPausedNoProxy;
        private string _lastNormalIp;
        private string _lastProxyKey;
        private DateTime _lastAgFetchUtc = DateTime.MinValue;
        private bool _agInFlight;
        private bool _forceGeoNext;
        private bool _forceAgNext;
        private bool _clickThrough;
        private bool _isPreviewingChina;
        private DateTime _previewUntilUtc = DateTime.MinValue;
        private VisualTheme _currentTheme = VisualTheme.Normal;
        private bool _themeInitialized;
        private double _lastAppliedOpacity = -1.0;
        private int _lastTrayIconState = -1; // 0=normal, 1=china, 2=warn

        // Real-time alert state tracking
        private bool _alertInitDone;
        private bool _prevNormalChina;
        private bool _prevAgChina;
        private string _prevNormalCode = string.Empty;
        private string _prevAgCode = string.Empty;
        private bool _prevAgIssue;
        private bool _prevCrossCountry;
        private bool _prevAgWasResidential;
        private string _prevHighRiskAlertKey = string.Empty;

        // UI Elements
        private Grid _windowRoot;
        private Grid _cardRoot;
        private PetView _petView;
        private Border _cardBorder;
        private SolidColorBrush _shadowOuterBrush;
        private SolidColorBrush _shadowInnerBrush;
        private GradientStop _bgStopTop;
        private GradientStop _bgStopBottom;
        private SolidColorBrush _borderBrush;
        private SolidColorBrush _statusDotBrush;
        private Ellipse _statusDot;
        private bool _dotBeat;
        private TextBlock _statusTitleText;
        private Border _headerBadgeBorder;
        private SolidColorBrush _headerBadgeBgBrush;
        private SolidColorBrush _headerBadgeFgBrush;
        private TextBlock _headerBadgeText;
        private StackPanel _hoverActionsPanel;
        private Button _petModeBtn;
        private Button _pinBtn;
        private Path _pinPath;

        // Normal Route Section
        private Border _normalHeaderBox;
        private TextBlock _normalChevronText;
        private Border _normalBadgeBorder;
        private SolidColorBrush _normalBadgeBgBrush;
        private SolidColorBrush _normalBadgeFgBrush;
        private TextBlock _normalBadgeText;
        private TextBlock _normalLatencyText;
        private TextBlock _publicIpText;
        private TextBlock _copyToastText;
        private TextBlock _locationText;
        private RouteDetailDrawer _normalDrawer;

        // Antigravity Route Section
        private Border _agPanel;
        private Border _agSummaryBox;
        private TextBlock _agChevronText;
        private SolidColorBrush _agDotBrush;
        private Border _agBadgeBorder;
        private SolidColorBrush _agBadgeBgBrush;
        private SolidColorBrush _agBadgeFgBrush;
        private TextBlock _agBadgeText;
        private TextBlock _agLatencyText;
        private TextBlock _agDetailText;
        private RouteDetailDrawer _agDrawer;

        // Footer
        private TextBlock _localIpText;
        private TextBlock _metaText;
        private SolidColorBrush _guardDotBrush;
        private SolidColorBrush _guardPillBgBrush;
        private SolidColorBrush _guardPillFgBrush;
        private TextBlock _guardPillText;

        // Tray & Menu
        private Forms.NotifyIcon _trayIcon;
        private ContextMenu _wpfContextMenu;
        private MenuItem _wpfPetModeItem;
        private MenuItem[] _wpfPetPresetItems;
        private MenuItem _wpfTopmostItem;
        private MenuItem _wpfLockItem;
        private MenuItem _wpfClickThroughItem;
        private MenuItem _wpfAutoStartItem;
        private MenuItem _wpfAlertsItem;
        private MenuItem _wpfNoProxyGuardItem;
        private MenuItem[] _wpfOpacityItems;
        private MenuItem[] _wpfAgIntervalItems;

        private Forms.ToolStripMenuItem _trayPetModeItem;
        private Forms.ToolStripMenuItem[] _trayPetPresetItems;
        private Forms.ToolStripMenuItem _trayTopmostItem;
        private Forms.ToolStripMenuItem _trayLockItem;
        private Forms.ToolStripMenuItem _trayClickThroughItem;
        private Forms.ToolStripMenuItem _trayAutoStartItem;
        private Forms.ToolStripMenuItem _trayAlertsItem;
        private Forms.ToolStripMenuItem _trayNoProxyGuardItem;
        private Forms.ToolStripMenuItem[] _trayOpacityItems;
        private Forms.ToolStripMenuItem[] _trayAgIntervalItems;

        // Dragging
        private bool _pendingDrag;
        private MediaPoint _dragStartCursorScreen;

        private static readonly int[] AgIntervals = new int[] { 15, 60, 300, 0 };
        private static readonly string[] AgIntervalLabels = new string[] { "15 秒", "60 秒 (防封推荐)", "5 分钟", "仅切换/手动" };
        private static readonly string[] PetPresetKeys = new string[] { "cat", "corgi", "bunny", "hamster", "panda", "capybara", "custom" };
        private static readonly string[] PetPresetLabels = new string[] { "🐱 灰白小奶猫", "🐕 蓝领巾柯基", "🐰 胡萝卜小兔", "🐹 嗑瓜子仓鼠", "🐼 啃竹子熊猫", "🍊 顶橘子卡皮巴拉", "📷 我的宠物照片" };

        public MainWindow(bool isAutoStart = false)
        {
            _isAutoStart = isAutoStart;
            _config = WidgetConfig.Load();
            if (string.Equals(_config.PetPreset, "shiba", StringComparison.OrdinalIgnoreCase))
            {
                _config.PetPreset = "corgi";
                _config.Save();
            }

            Title = "NetPet · 双路 IP & 桌面宠物";
            Width = 376;
            SizeToContent = SizeToContent.Height;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = MediaBrushes.Transparent;
            ResizeMode = ResizeMode.NoResize;
            ShowInTaskbar = false;
            WindowStartupLocation = WindowStartupLocation.Manual;
            ShowActivated = true;
            Topmost = _config.Topmost;

            RestoreOrDefaultPosition();
            BuildVisualTree();
            BuildContextMenus();
            InitializeTrayIcon();

            _petView.SetPreset(_config.PetPreset, _config.CustomPetImagePath);
            if (_config.PetMode)
            {
                ApplyDisplayMode(true, false);
            }

            SourceInitialized += OnSourceInitialized;
            Loaded += OnLoaded;
            Closing += OnWindowClosing;
        }

        private void RestoreOrDefaultPosition()
        {
            Rect workArea = SystemParameters.WorkArea;
            const double estHeight = 250.0;
            if (_config.HasPosition)
            {
                double maxLeft = Math.Max(workArea.Left, workArea.Right - Width);
                double maxTop = Math.Max(workArea.Top, workArea.Bottom - estHeight);
                Left = Math.Max(workArea.Left - 20, Math.Min(_config.Left, maxLeft + 20));
                Top = Math.Max(workArea.Top - 20, Math.Min(_config.Top, maxTop + 20));
            }
            else
            {
                Left = workArea.Right - Width - 24;
                Top = workArea.Top + 24;
            }
        }

        private void BuildVisualTree()
        {
            _windowRoot = new Grid();
            _cardRoot = new Grid();
            _cardRoot.Margin = new Thickness(10);

            _shadowOuterBrush = new SolidColorBrush(MediaColor.FromArgb(40, 0, 0, 0));
            _shadowInnerBrush = new SolidColorBrush(MediaColor.FromArgb(66, 0, 0, 0));

            var shadowOuterBorder = new Border
            {
                Margin = new Thickness(0),
                CornerRadius = new CornerRadius(21),
                Background = _shadowOuterBrush,
                IsHitTestVisible = false
            };
            var shadowInnerBorder = new Border
            {
                Margin = new Thickness(2),
                CornerRadius = new CornerRadius(19.5),
                Background = _shadowInnerBrush,
                IsHitTestVisible = false
            };

            _bgStopTop = new GradientStop(MediaColor.FromArgb(148, 18, 25, 39), 0.0);
            _bgStopBottom = new GradientStop(MediaColor.FromArgb(172, 11, 16, 28), 1.0);
            var bgBrush = new LinearGradientBrush();
            bgBrush.StartPoint = new MediaPoint(0, 0);
            bgBrush.EndPoint = new MediaPoint(1, 1);
            bgBrush.GradientStops.Add(_bgStopTop);
            bgBrush.GradientStops.Add(_bgStopBottom);

            _borderBrush = new SolidColorBrush(MediaColor.FromArgb(80, 255, 255, 255));

            _cardBorder = new Border
            {
                Margin = new Thickness(4),
                CornerRadius = new CornerRadius(18),
                BorderThickness = new Thickness(1.2),
                Background = bgBrush,
                BorderBrush = _borderBrush,
                SnapsToDevicePixels = true
            };

            _cardBorder.MouseEnter += (s, e) => AnimateHoverActions(1.0);
            _cardBorder.MouseLeave += (s, e) => AnimateHoverActions(0.0);
            _cardBorder.PreviewMouseLeftButtonDown += OnCardPreviewMouseLeftButtonDown;
            _cardBorder.MouseLeftButtonDown += OnCardMouseLeftButtonDown;
            _cardBorder.MouseMove += OnCardMouseMove;
            _cardBorder.MouseLeftButtonUp += OnCardMouseLeftButtonUp;

            var cardContainer = new Grid();

            var sheenBorder = new Border
            {
                CornerRadius = new CornerRadius(17, 17, 8, 8),
                Height = 96,
                VerticalAlignment = VerticalAlignment.Top,
                Margin = new Thickness(1, 1, 1, 0),
                IsHitTestVisible = false,
                Background = new LinearGradientBrush(
                    MediaColor.FromArgb(46, 255, 255, 255),
                    MediaColor.FromArgb(0, 255, 255, 255),
                    new MediaPoint(0, 0),
                    new MediaPoint(0, 1))
            };
            cardContainer.Children.Add(sheenBorder);

            var mainStack = new StackPanel
            {
                Margin = new Thickness(15, 11, 15, 10)
            };

            // Header
            var headerGrid = new Grid { Margin = new Thickness(0, 0, 0, 7) };
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            headerGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var statusPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            _statusDotBrush = new SolidColorBrush(MediaColor.FromRgb(52, 211, 153));
            _statusDot = new Ellipse
            {
                Width = 8,
                Height = 8,
                Fill = _statusDotBrush,
                Margin = new Thickness(0, 0, 7, 0),
                VerticalAlignment = VerticalAlignment.Center
            };

            _statusTitleText = new TextBlock
            {
                Text = "NetPet · 双路防封监控",
                FontFamily = new MediaFontFamily("Microsoft YaHei UI"),
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(MediaColor.FromArgb(230, 235, 242, 252)),
                VerticalAlignment = VerticalAlignment.Center
            };

            statusPanel.Children.Add(_statusDot);
            statusPanel.Children.Add(_statusTitleText);
            Grid.SetColumn(statusPanel, 0);
            headerGrid.Children.Add(statusPanel);

            var rightHeaderPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            _hoverActionsPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Opacity = 0.0,
                Margin = new Thickness(0, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center
            };

            _pinPath = new Path
            {
                Width = 10,
                Height = 10,
                Stretch = Stretch.Uniform,
                Data = Geometry.Parse("M6,1 L10,1 L9,5 L12,7 L12,8 L7,8 L7,13 L6,14 L5,13 L5,8 L0,8 L0,7 L3,5 L2,1 Z"),
                Fill = _config.Topmost
                    ? new SolidColorBrush(MediaColor.FromRgb(110, 231, 183))
                    : new SolidColorBrush(MediaColor.FromArgb(190, 255, 255, 255))
            };

            _pinBtn = CreateMiniButton(_pinPath, "切换窗口置顶");
            _pinBtn.Click += (s, e) => ToggleTopmost();

            var closePath = new Path
            {
                Width = 8,
                Height = 8,
                Stretch = Stretch.Uniform,
                Stroke = new SolidColorBrush(MediaColor.FromArgb(220, 255, 255, 255)),
                StrokeThickness = 1.7,
                StrokeStartLineCap = PenLineCap.Round,
                StrokeEndLineCap = PenLineCap.Round,
                Data = Geometry.Parse("M1,1 L9,9 M9,1 L1,9")
            };
            var closeBtn = CreateMiniButton(closePath, "退出小组件");
            closeBtn.Margin = new Thickness(4, 0, 0, 0);
            closeBtn.Click += (s, e) => ExitApplication();

            _hoverActionsPanel.Children.Add(_pinBtn);
            _hoverActionsPanel.Children.Add(closeBtn);

            var pawPath = new Path
            {
                Width = 11,
                Height = 10,
                Stretch = Stretch.Uniform,
                Fill = new SolidColorBrush(MediaColor.FromRgb(253, 186, 116)),
                Data = Geometry.Parse("M3,4.2 A1.4,1.8 0 1 1 3,0.6 A1.4,1.8 0 1 1 3,4.2 Z M6,3.2 A1.4,1.8 0 1 1 6,0 A1.4,1.8 0 1 1 6,3.2 Z M9,4.2 A1.4,1.8 0 1 1 9,0.6 A1.4,1.8 0 1 1 9,4.2 Z M11,7.5 A1.3,1.7 0 1 1 11,4.3 A1.3,1.7 0 1 1 11,7.5 Z M3.2,8.5 C2.8,6.5 4.5,5 6.2,5 C7.9,5 9.5,6.5 9.2,8.5 C9.0,9.8 7.5,10.2 6.2,10.2 C4.9,10.2 3.4,9.8 3.2,8.5 Z")
            };
            _petModeBtn = CreateMiniButton(pawPath, "一键变成桌面小宠物");
            _petModeBtn.Margin = new Thickness(0, 0, 5, 0);
            _petModeBtn.Click += (s, e) => TogglePetMode();

            _headerBadgeBgBrush = new SolidColorBrush(MediaColor.FromArgb(48, 52, 211, 153));
            _headerBadgeFgBrush = new SolidColorBrush(MediaColor.FromRgb(167, 243, 208));
            _headerBadgeBorder = new Border
            {
                CornerRadius = new CornerRadius(9),
                Background = _headerBadgeBgBrush,
                BorderBrush = new SolidColorBrush(MediaColor.FromArgb(65, 255, 255, 255)),
                BorderThickness = new Thickness(0.8),
                Padding = new Thickness(8, 2, 8, 2),
                VerticalAlignment = VerticalAlignment.Center
            };
            _headerBadgeText = new TextBlock
            {
                Text = "检测中",
                FontFamily = new MediaFontFamily("Microsoft YaHei UI"),
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = _headerBadgeFgBrush
            };
            _headerBadgeBorder.Child = _headerBadgeText;

            rightHeaderPanel.Children.Add(_hoverActionsPanel);
            rightHeaderPanel.Children.Add(_petModeBtn);
            rightHeaderPanel.Children.Add(_headerBadgeBorder);
            Grid.SetColumn(rightHeaderPanel, 1);
            headerGrid.Children.Add(rightHeaderPanel);

            mainStack.Children.Add(headerGrid);

            // Section 1: Normal Overseas Exit + Dropdown
            var normalSectionBorder = new Border
            {
                Background = new SolidColorBrush(MediaColor.FromArgb(14, 255, 255, 255)),
                BorderBrush = new SolidColorBrush(MediaColor.FromArgb(26, 255, 255, 255)),
                BorderThickness = new Thickness(0.7),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(9, 6, 9, 6),
                Margin = new Thickness(0, 0, 0, 6)
            };

            var normalContainer = new StackPanel();
            _normalHeaderBox = new Border
            {
                Background = MediaBrushes.Transparent,
                Cursor = Cursors.Hand,
                ToolTip = "点击展开 / 收起普通访问风控详情"
            };
            var normalHeaderStack = new StackPanel();

            var normalSubHeader = new Grid();
            normalSubHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            normalSubHeader.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var normalLabelPanel = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            var normalLabel = new TextBlock
            {
                Text = "普通访问",
                FontFamily = new MediaFontFamily("Microsoft YaHei UI"),
                FontSize = 10.8,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(MediaColor.FromArgb(215, 203, 213, 225)),
                VerticalAlignment = VerticalAlignment.Center
            };
            _normalChevronText = new TextBlock
            {
                Text = " ▾",
                FontFamily = new MediaFontFamily("Microsoft YaHei UI"),
                FontSize = 10.5,
                Foreground = new SolidColorBrush(MediaColor.FromArgb(180, 148, 163, 184)),
                VerticalAlignment = VerticalAlignment.Center
            };
            normalLabelPanel.Children.Add(normalLabel);
            normalLabelPanel.Children.Add(_normalChevronText);
            Grid.SetColumn(normalLabelPanel, 0);

            var normalRightMeta = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            _normalBadgeBgBrush = new SolidColorBrush(MediaColor.FromArgb(42, 52, 211, 153));
            _normalBadgeFgBrush = new SolidColorBrush(MediaColor.FromRgb(167, 243, 208));
            _normalBadgeBorder = new Border
            {
                CornerRadius = new CornerRadius(7),
                Background = _normalBadgeBgBrush,
                BorderBrush = new SolidColorBrush(MediaColor.FromArgb(55, 255, 255, 255)),
                BorderThickness = new Thickness(0.7),
                Padding = new Thickness(6, 1, 6, 1),
                Margin = new Thickness(0, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            _normalBadgeText = new TextBlock
            {
                Text = "--",
                FontFamily = new MediaFontFamily("Microsoft YaHei UI"),
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = _normalBadgeFgBrush
            };
            _normalBadgeBorder.Child = _normalBadgeText;

            _normalLatencyText = new TextBlock
            {
                Text = "--ms",
                FontFamily = new MediaFontFamily("Cascadia Mono, Consolas"),
                FontSize = 10,
                Foreground = new SolidColorBrush(MediaColor.FromArgb(175, 203, 213, 225)),
                VerticalAlignment = VerticalAlignment.Center
            };

            normalRightMeta.Children.Add(_normalBadgeBorder);
            normalRightMeta.Children.Add(_normalLatencyText);
            Grid.SetColumn(normalRightMeta, 1);

            normalSubHeader.Children.Add(normalLabelPanel);
            normalSubHeader.Children.Add(normalRightMeta);
            normalHeaderStack.Children.Add(normalSubHeader);

            var ipRowPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 1, 0, 1)
            };

            _publicIpText = new TextBlock
            {
                Text = "0.0.0.0",
                FontFamily = new MediaFontFamily("Cascadia Mono, Consolas, Courier New"),
                FontSize = 19,
                FontWeight = FontWeights.SemiBold,
                Foreground = MediaBrushes.White,
                Cursor = Cursors.Hand,
                ToolTip = "点击复制普通访问出口 IP"
            };
            _publicIpText.MouseLeftButtonUp += OnPublicIpClicked;

            _copyToastText = new TextBlock
            {
                Text = "已复制",
                FontFamily = new MediaFontFamily("Microsoft YaHei UI"),
                FontSize = 10,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(MediaColor.FromRgb(167, 243, 208)),
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(8, 2, 0, 0),
                Opacity = 0.0
            };

            ipRowPanel.Children.Add(_publicIpText);
            ipRowPanel.Children.Add(_copyToastText);
            normalHeaderStack.Children.Add(ipRowPanel);

            _locationText = new TextBlock
            {
                Text = "正在获取普通访问归属地...",
                FontFamily = new MediaFontFamily("Microsoft YaHei UI"),
                FontSize = 11.2,
                Foreground = new SolidColorBrush(MediaColor.FromArgb(220, 226, 232, 240)),
                TextTrimming = TextTrimming.CharacterEllipsis
            };
            normalHeaderStack.Children.Add(_locationText);

            _normalHeaderBox.Child = normalHeaderStack;
            normalContainer.Children.Add(_normalHeaderBox);

            _normalDrawer = new RouteDetailDrawer(TriggerOnDemandAgCheck, numIp => CopyTextWithToast(numIp, "已复制数字 IP"));
            normalContainer.Children.Add(_normalDrawer.RootBorder);

            normalSectionBorder.Child = normalContainer;
            mainStack.Children.Add(normalSectionBorder);

            // Section 2: Antigravity Dedicated Route + Dropdown
            _agPanel = new Border
            {
                Background = new SolidColorBrush(MediaColor.FromArgb(20, 255, 255, 255)),
                BorderBrush = new SolidColorBrush(MediaColor.FromArgb(30, 255, 255, 255)),
                BorderThickness = new Thickness(0.7),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(9, 6, 9, 6)
            };

            var agContainer = new StackPanel();
            _agSummaryBox = new Border
            {
                Background = MediaBrushes.Transparent,
                Cursor = Cursors.Hand,
                ToolTip = "点击展开 / 收起 Antigravity 专线风控详情"
            };
            var agSummaryStack = new StackPanel();

            var agHeaderGrid = new Grid();
            agHeaderGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            agHeaderGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var agLeftPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            _agDotBrush = new SolidColorBrush(MediaColor.FromRgb(56, 189, 248));
            var agDot = new Ellipse
            {
                Width = 6,
                Height = 6,
                Fill = _agDotBrush,
                Margin = new Thickness(0, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center
            };

            var agLabel = new TextBlock
            {
                Text = string.Format("✦ {0} 专线", _config.ProbeName),
                FontFamily = new MediaFontFamily("Microsoft YaHei UI"),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(MediaColor.FromArgb(235, 224, 242, 254)),
                VerticalAlignment = VerticalAlignment.Center
            };

            _agChevronText = new TextBlock
            {
                Text = " ▾",
                FontFamily = new MediaFontFamily("Microsoft YaHei UI"),
                FontSize = 10.5,
                Foreground = new SolidColorBrush(MediaColor.FromArgb(180, 148, 163, 184)),
                VerticalAlignment = VerticalAlignment.Center
            };

            agLeftPanel.Children.Add(agDot);
            agLeftPanel.Children.Add(agLabel);
            agLeftPanel.Children.Add(_agChevronText);
            Grid.SetColumn(agLeftPanel, 0);

            var agRightMeta = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                VerticalAlignment = VerticalAlignment.Center
            };

            _agBadgeBgBrush = new SolidColorBrush(MediaColor.FromArgb(52, 56, 189, 248));
            _agBadgeFgBrush = new SolidColorBrush(MediaColor.FromRgb(186, 230, 253));
            _agBadgeBorder = new Border
            {
                CornerRadius = new CornerRadius(7),
                Background = _agBadgeBgBrush,
                BorderBrush = new SolidColorBrush(MediaColor.FromArgb(65, 255, 255, 255)),
                BorderThickness = new Thickness(0.7),
                Padding = new Thickness(6, 1, 6, 1),
                Margin = new Thickness(0, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center
            };
            _agBadgeText = new TextBlock
            {
                Text = "检测中",
                FontFamily = new MediaFontFamily("Microsoft YaHei UI"),
                FontSize = 10,
                FontWeight = FontWeights.Bold,
                Foreground = _agBadgeFgBrush
            };
            _agBadgeBorder.Child = _agBadgeText;

            _agLatencyText = new TextBlock
            {
                Text = "--ms",
                FontFamily = new MediaFontFamily("Cascadia Mono, Consolas"),
                FontSize = 10,
                Foreground = new SolidColorBrush(MediaColor.FromArgb(175, 203, 213, 225)),
                VerticalAlignment = VerticalAlignment.Center
            };

            agRightMeta.Children.Add(_agBadgeBorder);
            agRightMeta.Children.Add(_agLatencyText);
            Grid.SetColumn(agRightMeta, 1);

            agHeaderGrid.Children.Add(agLeftPanel);
            agHeaderGrid.Children.Add(agRightMeta);
            agSummaryStack.Children.Add(agHeaderGrid);

            _agDetailText = new TextBlock
            {
                Text = string.Format("{0} · 正在探测专线与出口区域...", _config.ProbeName),
                FontFamily = new MediaFontFamily("Microsoft YaHei UI"),
                FontSize = 10.8,
                Foreground = new SolidColorBrush(MediaColor.FromArgb(205, 203, 213, 225)),
                TextTrimming = TextTrimming.CharacterEllipsis,
                Margin = new Thickness(0, 2, 0, 0)
            };
            agSummaryStack.Children.Add(_agDetailText);

            _agSummaryBox.Child = agSummaryStack;
            agContainer.Children.Add(_agSummaryBox);

            _agDrawer = new RouteDetailDrawer(TriggerOnDemandAgCheck, numIp => CopyTextWithToast(numIp, "已复制数字 IP"));
            agContainer.Children.Add(_agDrawer.RootBorder);

            _agPanel.Child = agContainer;
            mainStack.Children.Add(_agPanel);

            // Footer
            var footerStack = new StackPanel { Margin = new Thickness(0, 6, 0, 0) };
            var divider = new System.Windows.Shapes.Rectangle
            {
                Height = 1,
                Fill = new SolidColorBrush(MediaColor.FromArgb(26, 255, 255, 255)),
                Margin = new Thickness(0, 0, 0, 5)
            };
            footerStack.Children.Add(divider);

            var footerRow1 = new Grid();
            footerRow1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footerRow1.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            _localIpText = new TextBlock
            {
                Text = "内网 获取中...",
                FontFamily = new MediaFontFamily("Cascadia Mono, Consolas, Microsoft YaHei UI"),
                FontSize = 10.6,
                Foreground = new SolidColorBrush(MediaColor.FromArgb(200, 203, 213, 225)),
                Cursor = Cursors.Hand,
                ToolTip = "点击复制内网 IP"
            };
            _localIpText.MouseLeftButtonUp += OnLocalIpClicked;
            Grid.SetColumn(_localIpText, 0);

            _metaText = new TextBlock
            {
                Text = "--:--:-- · " + FormatAgIntervalTag(),
                FontFamily = new MediaFontFamily("Cascadia Mono, Consolas, Microsoft YaHei UI"),
                FontSize = 10.2,
                Foreground = new SolidColorBrush(MediaColor.FromArgb(185, 203, 213, 225)),
                HorizontalAlignment = HorizontalAlignment.Right
            };
            Grid.SetColumn(_metaText, 1);

            footerRow1.Children.Add(_localIpText);
            footerRow1.Children.Add(_metaText);
            footerStack.Children.Add(footerRow1);

            // Footer Row 2: Local 0-traffic TUN / Anti-leak guard indicator
            var footerRow2 = new Grid { Margin = new Thickness(0, 4, 0, 0) };
            footerRow2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footerRow2.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var guardLabel = new TextBlock
            {
                Text = "防漏保护 (本地检测)",
                FontFamily = new MediaFontFamily("Microsoft YaHei UI"),
                FontSize = 10,
                Foreground = new SolidColorBrush(MediaColor.FromArgb(165, 148, 163, 184)),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(guardLabel, 0);

            _guardDotBrush = new SolidColorBrush(MediaColor.FromRgb(251, 191, 36));
            _guardPillBgBrush = new SolidColorBrush(MediaColor.FromArgb(45, 251, 191, 36));
            _guardPillFgBrush = new SolidColorBrush(MediaColor.FromRgb(253, 230, 138));
            var guardPill = new Border
            {
                CornerRadius = new CornerRadius(7),
                Background = _guardPillBgBrush,
                BorderBrush = new SolidColorBrush(MediaColor.FromArgb(45, 255, 255, 255)),
                BorderThickness = new Thickness(0.6),
                Padding = new Thickness(6, 1, 6, 1)
            };
            var guardStack = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            guardStack.Children.Add(new Ellipse
            {
                Width = 5.5,
                Height = 5.5,
                Fill = _guardDotBrush,
                Margin = new Thickness(0, 0, 5, 0),
                VerticalAlignment = VerticalAlignment.Center
            });
            _guardPillText = new TextBlock
            {
                Text = "检测中...",
                FontFamily = new MediaFontFamily("Microsoft YaHei UI"),
                FontSize = 9.8,
                FontWeight = FontWeights.SemiBold,
                Foreground = _guardPillFgBrush
            };
            guardStack.Children.Add(_guardPillText);
            guardPill.Child = guardStack;
            Grid.SetColumn(guardPill, 1);

            footerRow2.Children.Add(guardLabel);
            footerRow2.Children.Add(guardPill);
            footerStack.Children.Add(footerRow2);

            mainStack.Children.Add(footerStack);

            cardContainer.Children.Add(mainStack);
            _cardBorder.Child = cardContainer;
            _cardRoot.Children.Add(shadowOuterBorder);
            _cardRoot.Children.Add(shadowInnerBorder);
            _cardRoot.Children.Add(_cardBorder);

            _petView = new PetView();
            _petView.OnSwitchToCardRequested = () => ApplyDisplayMode(false, true);
            _petView.OnDragRequested = DragPetWindow;

            _windowRoot.Children.Add(_cardRoot);
            _windowRoot.Children.Add(_petView.RootElement);
            Content = _windowRoot;

            ApplyThemeColors(VisualTheme.Normal, false);
        }

        private string FormatAgIntervalTag()
        {
            if (_config.ProbeIntervalSeconds <= 0)
            {
                return "探测:仅切换";
            }
            if (_config.ProbeIntervalSeconds >= 60)
            {
                return "探测:" + (_config.ProbeIntervalSeconds / 60) + "m";
            }
            return "探测:" + _config.ProbeIntervalSeconds + "s";
        }

        private static Button CreateMiniButton(UIElement iconContent, string toolTip)
        {
            var btn = new Button
            {
                Width = 20,
                Height = 20,
                Padding = new Thickness(0),
                Background = new SolidColorBrush(MediaColor.FromArgb(40, 255, 255, 255)),
                BorderBrush = new SolidColorBrush(MediaColor.FromArgb(55, 255, 255, 255)),
                BorderThickness = new Thickness(0.8),
                Cursor = Cursors.Hand,
                ToolTip = toolTip,
                Content = iconContent
            };

            var template = new ControlTemplate(typeof(Button));
            var borderFactory = new FrameworkElementFactory(typeof(Border));
            borderFactory.SetValue(Border.CornerRadiusProperty, new CornerRadius(10));
            borderFactory.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            borderFactory.SetBinding(Border.BorderBrushProperty, new System.Windows.Data.Binding("BorderBrush") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });
            borderFactory.SetBinding(Border.BorderThicknessProperty, new System.Windows.Data.Binding("BorderThickness") { RelativeSource = new System.Windows.Data.RelativeSource(System.Windows.Data.RelativeSourceMode.TemplatedParent) });

            var cpFactory = new FrameworkElementFactory(typeof(ContentPresenter));
            cpFactory.SetValue(ContentPresenter.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cpFactory.SetValue(ContentPresenter.VerticalAlignmentProperty, VerticalAlignment.Center);
            borderFactory.AppendChild(cpFactory);
            template.VisualTree = borderFactory;

            btn.Template = template;
            return btn;
        }

        private void AnimateHoverActions(double targetOpacity)
        {
            var anim = new DoubleAnimation
            {
                To = targetOpacity,
                Duration = TimeSpan.FromMilliseconds(160)
            };
            _hoverActionsPanel.BeginAnimation(UIElement.OpacityProperty, anim);
        }

        private void BuildContextMenus()
        {
            _wpfContextMenu = new ContextMenu();

            var copyPubItem = new MenuItem { Header = "复制公网 IP" };
            copyPubItem.Click += (s, e) => CopyPublicIp();

            var copyLocItem = new MenuItem { Header = "复制内网 IP" };
            copyLocItem.Click += (s, e) => CopyLocalIp();

            var refreshItem = new MenuItem { Header = "立即刷新 (双路)" };
            refreshItem.Click += (s, e) => TriggerImmediateRefresh();

            var previewChinaItem = new MenuItem { Header = "模拟地理围栏红警 (3秒)" };
            previewChinaItem.Click += (s, e) => TriggerChinaPreview();

            _wpfPetModeItem = new MenuItem { Header = "一键切换: 桌面小宠物", IsCheckable = true, IsChecked = _config.PetMode };
            _wpfPetModeItem.Click += (s, e) => TogglePetMode();

            var petPresetMenu = new MenuItem { Header = "选择小宠物形象" };
            _wpfPetPresetItems = new MenuItem[PetPresetKeys.Length];
            for (int i = 0; i < PetPresetKeys.Length; i++)
            {
                string key = PetPresetKeys[i];
                var pItem = new MenuItem
                {
                    Header = PetPresetLabels[i],
                    IsCheckable = true,
                    IsChecked = string.Equals(_config.PetPreset, key, StringComparison.OrdinalIgnoreCase)
                };
                pItem.Click += (s, e) => SelectPetPreset(key);
                _wpfPetPresetItems[i] = pItem;
                petPresetMenu.Items.Add(pItem);
            }
            petPresetMenu.Items.Add(new Separator());
            var uploadPetItem = new MenuItem { Header = "📤 上传自家宠物照片..." };
            uploadPetItem.Click += (s, e) => UploadCustomPetPhoto();
            petPresetMenu.Items.Add(uploadPetItem);

            var agIntervalMenu = new MenuItem { Header = string.Format("{0} 刷新频率", _config.ProbeName) };
            _wpfAgIntervalItems = new MenuItem[AgIntervals.Length];
            for (int i = 0; i < AgIntervals.Length; i++)
            {
                int sec = AgIntervals[i];
                var item = new MenuItem
                {
                    Header = AgIntervalLabels[i],
                    IsCheckable = true,
                    IsChecked = _config.ProbeIntervalSeconds == sec
                };
                item.Click += (s, e) => SetAgInterval(sec);
                _wpfAgIntervalItems[i] = item;
                agIntervalMenu.Items.Add(item);
            }

            _wpfAlertsItem = new MenuItem { Header = "实时提醒通知", IsCheckable = true, IsChecked = _config.AlertsEnabled };
            _wpfAlertsItem.Click += (s, e) => ToggleAlerts();

            _wpfNoProxyGuardItem = new MenuItem { Header = string.Format("无代理暂停 {0} 探测 (防封)", _config.ProbeName), IsCheckable = true, IsChecked = _config.BlockProbeWithoutProxy };
            _wpfNoProxyGuardItem.Click += (s, e) => ToggleNoProxyGuard();

            _wpfTopmostItem = new MenuItem { Header = "窗口置顶", IsCheckable = true, IsChecked = _config.Topmost };
            _wpfTopmostItem.Click += (s, e) => ToggleTopmost();

            var opacityMenu = new MenuItem { Header = "玻璃透明度" };
            double[] opacityVals = new double[] { 0.30, 0.58, 0.76, 0.90 };
            string[] opacityLabels = new string[] { "极透 (30%)", "透明 (58%)", "半透 (76%)", "深色 (90%)" };
            _wpfOpacityItems = new MenuItem[opacityVals.Length];
            for (int i = 0; i < opacityVals.Length; i++)
            {
                double val = opacityVals[i];
                var item = new MenuItem
                {
                    Header = opacityLabels[i],
                    IsCheckable = true,
                    IsChecked = Math.Abs(_config.OpacityLevel - val) < 0.06
                };
                item.Click += (s, e) => SetOpacityLevel(val);
                _wpfOpacityItems[i] = item;
                opacityMenu.Items.Add(item);
            }

            _wpfLockItem = new MenuItem { Header = "锁定位置", IsCheckable = true, IsChecked = _config.Locked };
            _wpfLockItem.Click += (s, e) => ToggleLocked();

            _wpfClickThroughItem = new MenuItem { Header = "鼠标穿透", IsCheckable = true, IsChecked = _clickThrough };
            _wpfClickThroughItem.Click += (s, e) => ToggleClickThrough();

            _wpfAutoStartItem = new MenuItem { Header = "开机自启动", IsCheckable = true, IsChecked = IsAutoStartEnabled() };
            _wpfAutoStartItem.Click += (s, e) => ToggleAutoStart();

            var exitItem = new MenuItem { Header = "退出" };
            exitItem.Click += (s, e) => ExitApplication();

            _wpfContextMenu.Items.Add(copyPubItem);
            _wpfContextMenu.Items.Add(copyLocItem);
            _wpfContextMenu.Items.Add(refreshItem);
            _wpfContextMenu.Items.Add(previewChinaItem);
            _wpfContextMenu.Items.Add(new Separator());
            _wpfContextMenu.Items.Add(_wpfPetModeItem);
            _wpfContextMenu.Items.Add(petPresetMenu);
            _wpfContextMenu.Items.Add(agIntervalMenu);
            _wpfContextMenu.Items.Add(_wpfNoProxyGuardItem);
            _wpfContextMenu.Items.Add(_wpfAlertsItem);
            _wpfContextMenu.Items.Add(new Separator());
            _wpfContextMenu.Items.Add(_wpfTopmostItem);
            _wpfContextMenu.Items.Add(opacityMenu);
            _wpfContextMenu.Items.Add(_wpfLockItem);
            _wpfContextMenu.Items.Add(_wpfClickThroughItem);
            _wpfContextMenu.Items.Add(_wpfAutoStartItem);
            _wpfContextMenu.Items.Add(new Separator());
            _wpfContextMenu.Items.Add(exitItem);

            _cardBorder.ContextMenu = _wpfContextMenu;
            _petView.RootElement.ContextMenu = _wpfContextMenu;
        }

        private void InitializeTrayIcon()
        {
            _trayIcon = new Forms.NotifyIcon
            {
                Text = "NetPet · 桌面 IP 防封宠物",
                Visible = true
            };
            UpdateTrayIconBitmap(0);

            _trayIcon.DoubleClick += (s, e) => Dispatcher.Invoke(() =>
            {
                if (IsVisible)
                {
                    Hide();
                }
                else
                {
                    Show();
                    Activate();
                }
            });

            var menu = new Forms.ContextMenuStrip();
            menu.Items.Add("显示 / 隐藏窗口", null, (s, e) => Dispatcher.Invoke(() =>
            {
                if (IsVisible) Hide();
                else { Show(); Activate(); }
            }));
            menu.Items.Add("复制公网 IP", null, (s, e) => Dispatcher.Invoke(CopyPublicIp));
            menu.Items.Add("复制内网 IP", null, (s, e) => Dispatcher.Invoke(CopyLocalIp));
            menu.Items.Add("立即刷新 (双路)", null, (s, e) => Dispatcher.Invoke(TriggerImmediateRefresh));
            menu.Items.Add("模拟地理围栏红警 (3秒)", null, (s, e) => Dispatcher.Invoke(TriggerChinaPreview));
            menu.Items.Add(new Forms.ToolStripSeparator());

            _trayPetModeItem = new Forms.ToolStripMenuItem("一键切换: 桌面小宠物") { Checked = _config.PetMode };
            _trayPetModeItem.Click += (s, e) => Dispatcher.Invoke(TogglePetMode);
            menu.Items.Add(_trayPetModeItem);

            var trayPetMenu = new Forms.ToolStripMenuItem("选择小宠物形象");
            _trayPetPresetItems = new Forms.ToolStripMenuItem[PetPresetKeys.Length];
            for (int i = 0; i < PetPresetKeys.Length; i++)
            {
                string key = PetPresetKeys[i];
                var pItem = new Forms.ToolStripMenuItem(PetPresetLabels[i])
                {
                    Checked = string.Equals(_config.PetPreset, key, StringComparison.OrdinalIgnoreCase)
                };
                pItem.Click += (s, e) => Dispatcher.Invoke(() => SelectPetPreset(key));
                _trayPetPresetItems[i] = pItem;
                trayPetMenu.DropDownItems.Add(pItem);
            }
            trayPetMenu.DropDownItems.Add(new Forms.ToolStripSeparator());
            trayPetMenu.DropDownItems.Add("📤 上传自家宠物照片...", null, (s, e) => Dispatcher.Invoke(UploadCustomPetPhoto));
            menu.Items.Add(trayPetMenu);

            var trayAgMenu = new Forms.ToolStripMenuItem(string.Format("{0} 刷新频率", _config.ProbeName));
            _trayAgIntervalItems = new Forms.ToolStripMenuItem[AgIntervals.Length];
            for (int i = 0; i < AgIntervals.Length; i++)
            {
                int sec = AgIntervals[i];
                var tItem = new Forms.ToolStripMenuItem(AgIntervalLabels[i])
                {
                    Checked = _config.ProbeIntervalSeconds == sec
                };
                tItem.Click += (s, e) => Dispatcher.Invoke(() => SetAgInterval(sec));
                _trayAgIntervalItems[i] = tItem;
                trayAgMenu.DropDownItems.Add(tItem);
            }
            menu.Items.Add(trayAgMenu);

            _trayAlertsItem = new Forms.ToolStripMenuItem("实时提醒通知") { Checked = _config.AlertsEnabled };
            _trayAlertsItem.Click += (s, e) => Dispatcher.Invoke(ToggleAlerts);
            menu.Items.Add(_trayAlertsItem);

            _trayNoProxyGuardItem = new Forms.ToolStripMenuItem(string.Format("无代理暂停 {0} 探测 (防封)", _config.ProbeName)) { Checked = _config.BlockProbeWithoutProxy };
            _trayNoProxyGuardItem.Click += (s, e) => Dispatcher.Invoke(ToggleNoProxyGuard);
            menu.Items.Add(_trayNoProxyGuardItem);

            menu.Items.Add(new Forms.ToolStripSeparator());

            _trayTopmostItem = new Forms.ToolStripMenuItem("窗口置顶") { Checked = _config.Topmost };
            _trayTopmostItem.Click += (s, e) => Dispatcher.Invoke(ToggleTopmost);
            menu.Items.Add(_trayTopmostItem);

            var trayOpacityMenu = new Forms.ToolStripMenuItem("玻璃透明度");
            double[] opacityVals = new double[] { 0.30, 0.58, 0.76, 0.90 };
            string[] opacityLabels = new string[] { "极透 (30%)", "透明 (58%)", "半透 (76%)", "深色 (90%)" };
            _trayOpacityItems = new Forms.ToolStripMenuItem[opacityVals.Length];
            for (int i = 0; i < opacityVals.Length; i++)
            {
                double val = opacityVals[i];
                var tItem = new Forms.ToolStripMenuItem(opacityLabels[i])
                {
                    Checked = Math.Abs(_config.OpacityLevel - val) < 0.06
                };
                tItem.Click += (s, e) => Dispatcher.Invoke(() => SetOpacityLevel(val));
                _trayOpacityItems[i] = tItem;
                trayOpacityMenu.DropDownItems.Add(tItem);
            }
            menu.Items.Add(trayOpacityMenu);

            _trayLockItem = new Forms.ToolStripMenuItem("锁定位置") { Checked = _config.Locked };
            _trayLockItem.Click += (s, e) => Dispatcher.Invoke(ToggleLocked);
            menu.Items.Add(_trayLockItem);

            _trayClickThroughItem = new Forms.ToolStripMenuItem("鼠标穿透") { Checked = _clickThrough };
            _trayClickThroughItem.Click += (s, e) => Dispatcher.Invoke(ToggleClickThrough);
            menu.Items.Add(_trayClickThroughItem);

            _trayAutoStartItem = new Forms.ToolStripMenuItem("开机自启动") { Checked = IsAutoStartEnabled() };
            _trayAutoStartItem.Click += (s, e) => Dispatcher.Invoke(ToggleAutoStart);
            menu.Items.Add(_trayAutoStartItem);

            menu.Items.Add(new Forms.ToolStripSeparator());
            menu.Items.Add("退出", null, (s, e) => Dispatcher.Invoke(ExitApplication));

            _trayIcon.ContextMenuStrip = menu;
        }

        private void UpdateTrayIconBitmap(int state)
        {
            if (_trayIcon == null || _lastTrayIconState == state)
            {
                return;
            }
            _lastTrayIconState = state;

            DrawingColor fillColor;
            DrawingColor ringColor;
            if (state == 1)
            {
                fillColor = DrawingColor.FromArgb(255, 239, 68, 68);
                ringColor = DrawingColor.FromArgb(255, 255, 180, 180);
            }
            else if (state == 2)
            {
                fillColor = DrawingColor.FromArgb(255, 245, 158, 11);
                ringColor = DrawingColor.FromArgb(255, 253, 230, 138);
            }
            else
            {
                fillColor = DrawingColor.FromArgb(255, 16, 185, 129);
                ringColor = DrawingColor.FromArgb(255, 167, 243, 208);
            }

            IntPtr hIcon = IntPtr.Zero;
            try
            {
                using (var bmp = new Bitmap(16, 16))
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                    g.Clear(DrawingColor.Transparent);
                    using (var outerBrush = new SolidBrush(DrawingColor.FromArgb(220, 15, 23, 42)))
                    {
                        g.FillEllipse(outerBrush, 1, 1, 14, 14);
                    }
                    using (var innerBrush = new SolidBrush(fillColor))
                    {
                        g.FillEllipse(innerBrush, 3, 3, 10, 10);
                    }
                    using (var pen = new System.Drawing.Pen(ringColor, 1.2f))
                    {
                        g.DrawEllipse(pen, 2, 2, 12, 12);
                    }
                    hIcon = bmp.GetHicon();
                    using (var rawIcon = System.Drawing.Icon.FromHandle(hIcon))
                    {
                        var cloned = (System.Drawing.Icon)rawIcon.Clone();
                        var old = _trayIcon.Icon;
                        _trayIcon.Icon = cloned;
                        if (old != null)
                        {
                            old.Dispose();
                        }
                    }
                }
            }
            catch
            {
            }
            finally
            {
                if (hIcon != IntPtr.Zero)
                {
                    DestroyIcon(hIcon);
                }
            }
        }

        private void OnSourceInitialized(object sender, EventArgs e)
        {
            ApplyWindowExStyles();
        }

        private void ApplyWindowExStyles()
        {
            var helper = new WindowInteropHelper(this);
            IntPtr hwnd = helper.Handle;
            if (hwnd == IntPtr.Zero)
            {
                return;
            }
            long exStyle = GetWindowExStyle(hwnd);
            exStyle |= WS_EX_TOOLWINDOW;
            if (_clickThrough)
            {
                exStyle |= WS_EX_TRANSPARENT;
            }
            else
            {
                exStyle &= ~((long)WS_EX_TRANSPARENT);
            }
            SetWindowExStyle(hwnd, exStyle);
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            StartRefreshLoopAsync();
        }

        private async void StartRefreshLoopAsync()
        {
            CancellationToken ct = _cts.Token;
            DateTime lastGuardCheckUtc = DateTime.MinValue;

            if (_isAutoStart)
            {
                try
                {
                    await Task.Delay(5500, ct).ConfigureAwait(true);
                }
                catch (OperationCanceledException)
                {
                    return;
                }
            }

            while (!ct.IsCancellationRequested)
            {
                var sw = Stopwatch.StartNew();
                bool forceGeo = _forceGeoNext;
                _forceGeoNext = false;

                try
                {
                    string prevProxy = _lastProxyKey;
                    bool checkGuardNow = _lastGuardStatus == null || (DateTime.UtcNow - lastGuardCheckUtc).TotalSeconds >= 3.0;

                    var tickResult = await Task.Run(async () =>
                    {
                        string proxyKey = _geoService.GetCurrentProxyKey(_config.ProbeUrl);
                        ProxyGuardStatus guard = _lastGuardStatus;
                        if (checkGuardNow || (prevProxy != null && !string.Equals(prevProxy, proxyKey, StringComparison.Ordinal)))
                        {
                            guard = IpGeoService.GetProxyGuardStatus();
                        }
                        IpInfo info = await _geoService.FetchCurrentAsync(forceGeo, _config.AlertCountries, ct).ConfigureAwait(false);
                        return new System.Collections.Generic.KeyValuePair<string, System.Collections.Generic.KeyValuePair<ProxyGuardStatus, IpInfo>>(
                            proxyKey,
                            new System.Collections.Generic.KeyValuePair<ProxyGuardStatus, IpInfo>(guard, info));
                    }, ct).ConfigureAwait(true);

                    if (!ct.IsCancellationRequested)
                    {
                        string proxyKey = tickResult.Key;
                        if (tickResult.Value.Key != _lastGuardStatus)
                        {
                            _lastGuardStatus = tickResult.Value.Key;
                            lastGuardCheckUtc = DateTime.UtcNow;
                        }
                        else if (checkGuardNow)
                        {
                            lastGuardCheckUtc = DateTime.UtcNow;
                        }

                        IpInfo info = tickResult.Value.Value;
                        bool ipChanged = !info.IsError &&
                            !string.IsNullOrEmpty(info.PublicIp) &&
                            !string.Equals(_lastNormalIp, info.PublicIp, StringComparison.Ordinal);
                        bool proxyChanged = _lastProxyKey != null &&
                            !string.Equals(_lastProxyKey, proxyKey, StringComparison.Ordinal);
                        bool intervalElapsed = _config.ProbeIntervalSeconds > 0 &&
                            (_lastAgFetchUtc == DateTime.MinValue ||
                             (DateTime.UtcNow - _lastAgFetchUtc).TotalSeconds >= _config.ProbeIntervalSeconds);

                        if (!info.IsError && !string.IsNullOrEmpty(info.PublicIp))
                        {
                            _lastNormalIp = info.PublicIp;
                        }
                        _lastProxyKey = proxyKey;
                        _lastInfo = info;

                        bool noProxyDirect = _lastGuardStatus != null && _lastGuardStatus.Level == 2;
                        if (_config.BlockProbeWithoutProxy && noProxyDirect)
                        {
                            _wasPausedNoProxy = true;
                            _forceAgNext = false;
                            _lastAgInfo = new EndpointRouteInfo
                            {
                                ProbeName = _config.ProbeName,
                                SiteOk = true,
                                ApiOk = true,
                                EndpointLatencyMs = 0,
                                CountryCode = "暂停",
                                Country = "防封保护",
                                IsAlert = false,
                                IsRestricted = false,
                                IsError = false,
                                StatusText = string.Format("无代理已暂停 {0} 探测", _config.ProbeName),
                                Timestamp = DateTime.Now
                            };
                        }
                        else
                        {
                            if (_wasPausedNoProxy)
                            {
                                _wasPausedNoProxy = false;
                                _forceAgNext = true;
                                try
                                {
                                    await Task.Delay(2000, ct).ConfigureAwait(true);
                                }
                                catch (OperationCanceledException)
                                {
                                    break;
                                }
                            }

                            bool shouldProbeAg = _lastAgInfo == null || _lastAgInfo.CountryCode == "暂停" || _forceAgNext || ipChanged || proxyChanged || intervalElapsed;
                            if (shouldProbeAg && !_agInFlight)
                            {
                                _forceAgNext = false;
                                ProbeAntigravityInBackground(ct);
                            }
                        }

                        RenderAllInfo();
                        CheckAndFireAlerts();
                    }
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch
                {
                }

                sw.Stop();
                int delayMs = Math.Max(200, 1000 - (int)sw.ElapsedMilliseconds);
                try
                {
                    await Task.Delay(delayMs, ct).ConfigureAwait(true);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }

        private async void ProbeAntigravityInBackground(CancellationToken ct)
        {
            if (_agInFlight || ct.IsCancellationRequested)
            {
                return;
            }
            _agInFlight = true;
            try
            {
                EndpointRouteInfo ag = await _geoService.FetchEndpointRouteAsync(_config, ct).ConfigureAwait(true);
                if (!ct.IsCancellationRequested)
                {
                    _lastAgInfo = ag;
                    _lastAgFetchUtc = DateTime.UtcNow;
                    RenderAllInfo();
                    CheckAndFireAlerts();
                }
            }
            catch
            {
            }
            finally
            {
                _agInFlight = false;
            }
        }

        private void TriggerOnDemandAgCheck()
        {
            ProxyGuardStatus guard = _lastGuardStatus ?? IpGeoService.GetProxyGuardStatus();
            if (_config.BlockProbeWithoutProxy && guard != null && guard.Level == 2)
            {
                var blockedRes = new EndpointCheckResult
                {
                    SiteOk = true,
                    ApiOk = true,
                    AccountsOk = true,
                    RegionOk = true,
                    RegionCode = "暂停",
                    SummaryText = "无代理已拦截 (防封)",
                    CheckedAt = DateTime.Now
                };
                _normalDrawer.SetCheckResult(blockedRes);
                _agDrawer.SetCheckResult(blockedRes);
                return;
            }

            _normalDrawer.SetCheckRunning();
            _agDrawer.SetCheckRunning();
            Task.Run(async () =>
            {
                try
                {
                    EndpointCheckResult res = await _geoService.RunEndpointCheckAsync(_config, _cts.Token).ConfigureAwait(false);
                    Dispatcher.Invoke(() =>
                    {
                        _normalDrawer.SetCheckResult(res);
                        _agDrawer.SetCheckResult(res);
                    });
                }
                catch
                {
                    Dispatcher.Invoke(() =>
                    {
                        _normalDrawer.SetCheckResult(null);
                        _agDrawer.SetCheckResult(null);
                    });
                }
            });
        }

        private void CheckAndFireAlerts()
        {
            if (!_config.AlertsEnabled || _trayIcon == null || _lastInfo == null || _lastAgInfo == null)
            {
                return;
            }

            IpInfo info = _lastInfo;
            EndpointRouteInfo ag = _lastAgInfo;

            bool crossCountryNow = !info.IsError && !ag.IsError &&
                !string.IsNullOrEmpty(info.CountryCode) && info.CountryCode != "--" &&
                !string.IsNullOrEmpty(ag.CountryCode) && ag.CountryCode != "--" && ag.CountryCode != "暂停" &&
                !string.Equals(info.CountryCode, ag.CountryCode, StringComparison.OrdinalIgnoreCase);

            bool agIssueNow = ag.IsError || ag.IsRestricted || !ag.SiteOk || !ag.ApiOk;
            bool agIsResidentialNow = ag.Risk != null && ag.Risk.IsResidential;

            if (!_alertInitDone)
            {
                _alertInitDone = true;
                _prevNormalChina = info.IsAlert;
                _prevAgChina = ag.IsAlert;
                _prevNormalCode = info.IsError ? string.Empty : info.CountryCode;
                _prevAgCode = ag.IsError ? string.Empty : ag.CountryCode;
                _prevAgIssue = agIssueNow;
                _prevCrossCountry = crossCountryNow;
                _prevAgWasResidential = agIsResidentialNow;

                if (info.Risk != null && (info.Risk.RiskScore >= 60 || info.Risk.IsProxyOrVpn))
                {
                    _prevHighRiskAlertKey = info.PublicIp;
                }
                if (info.IsAlert || ag.IsAlert)
                {
                    _trayIcon.ShowBalloonTip(4500, "⚠ 地理围栏红色预警", string.Format("检测到命中告警地区 ({0}) 的出口流量，请立即检查代理！", string.Join(",", _config.AlertCountries)), Forms.ToolTipIcon.Error);
                }
                else if (crossCountryNow)
                {
                    _trayIcon.ShowBalloonTip(4000, "⚠ 跨国分流风险", string.Format("普通访问({0}) 与 {1}({2}) 不在同一国家，建议同锁一国。", info.CountryCode, _config.ProbeName, ag.CountryCode), Forms.ToolTipIcon.Warning);
                }
                return;
            }

            bool enteredAlert = (!_prevNormalChina && info.IsAlert) || (!_prevAgChina && ag.IsAlert);
            if (enteredAlert)
            {
                string msg = ag.IsAlert
                    ? string.Format("检测到 {0} 专线已落入告警地区 ({1})！", _config.ProbeName, ag.CountryCode)
                    : string.Format("检测到普通访问出口已落入告警地区 ({0})！", info.CountryCode);
                _trayIcon.ShowBalloonTip(4500, "⚠ 地理围栏红色预警", msg, Forms.ToolTipIcon.Error);
            }
            else if (!_prevCrossCountry && crossCountryNow)
            {
                _trayIcon.ShowBalloonTip(4000, "⚠ 跨国分流风险", string.Format("普通访问({0}) 与 {1}({2}) 不在同一国家，建议同锁一国。", info.CountryCode, _config.ProbeName, ag.CountryCode), Forms.ToolTipIcon.Warning);
            }
            else if (_prevAgWasResidential && ag.Risk != null && (ag.Risk.IsDatacenter || ag.Risk.IsProxyOrVpn))
            {
                _trayIcon.ShowBalloonTip(4000, string.Format("⚠ {0} 家宽退化提醒", _config.ProbeName), string.Format("出口 {0} 已变为 {1} (风控 {2}%)，注意风控！", ag.AiExitIp, ag.Risk.IpTypeLabel, ag.Risk.RiskScore), Forms.ToolTipIcon.Warning);
            }
            else if (!_prevAgIssue && agIssueNow)
            {
                _trayIcon.ShowBalloonTip(4000, string.Format("⚠ {0} 专线异常", _config.ProbeName), "当前状态: " + ag.StatusText + " (" + ag.CountryCode + ")", Forms.ToolTipIcon.Warning);
            }
            else
            {
                string normCodeNow = info.IsError ? string.Empty : info.CountryCode;
                string agCodeNow = ag.IsError ? string.Empty : ag.CountryCode;
                if (!string.IsNullOrEmpty(_prevNormalCode) && !string.IsNullOrEmpty(normCodeNow) && !string.Equals(_prevNormalCode, normCodeNow, StringComparison.OrdinalIgnoreCase))
                {
                    _trayIcon.ShowBalloonTip(3500, "出口地区变更提醒", "普通访问出口切换: " + _prevNormalCode + " → " + normCodeNow, Forms.ToolTipIcon.Warning);
                }
                else if (!string.IsNullOrEmpty(_prevAgCode) && !string.IsNullOrEmpty(agCodeNow) && !string.Equals(_prevAgCode, agCodeNow, StringComparison.OrdinalIgnoreCase))
                {
                    _trayIcon.ShowBalloonTip(3500, string.Format("{0} 地区变更提醒", _config.ProbeName), "专线出口切换: " + _prevAgCode + " → " + agCodeNow, Forms.ToolTipIcon.Warning);
                }
            }

            if (info.Risk != null && (info.Risk.RiskScore >= 60 || info.Risk.IsProxyOrVpn) && !string.Equals(_prevHighRiskAlertKey, info.PublicIp, StringComparison.Ordinal))
            {
                _prevHighRiskAlertKey = info.PublicIp;
                _trayIcon.ShowBalloonTip(3500, "高风控 IP 提醒", string.Format("普通出口 {0} 风控 {1}% ({2})", info.PublicIp, info.Risk.RiskScore, info.Risk.IpTypeLabel), Forms.ToolTipIcon.Warning);
            }
            else if (ag.Risk != null && (ag.Risk.RiskScore >= 60 || ag.Risk.IsProxyOrVpn) && !string.Equals(_prevHighRiskAlertKey, ag.AiExitIp, StringComparison.Ordinal))
            {
                _prevHighRiskAlertKey = ag.AiExitIp;
                _trayIcon.ShowBalloonTip(3500, string.Format("{0} 高风控提醒", _config.ProbeName), string.Format("专线出口 {0} 风控 {1}% ({2})", ag.AiExitIp, ag.Risk.RiskScore, ag.Risk.IpTypeLabel), Forms.ToolTipIcon.Warning);
            }

            _prevNormalChina = info.IsAlert;
            _prevAgChina = ag.IsAlert;
            if (!info.IsError) _prevNormalCode = info.CountryCode;
            if (!ag.IsError) _prevAgCode = ag.CountryCode;
            _prevAgIssue = agIssueNow;
            _prevCrossCountry = crossCountryNow;
            if (ag.Risk != null) _prevAgWasResidential = agIsResidentialNow;
        }

        private void RenderAllInfo()
        {
            if (_lastInfo == null)
            {
                return;
            }

            _dotBeat = !_dotBeat;
            _statusDot.Opacity = _dotBeat ? 1.0 : 0.65;

            if (_isPreviewingChina && DateTime.UtcNow > _previewUntilUtc)
            {
                _isPreviewingChina = false;
            }

            if (_lastGuardStatus != null)
            {
                _guardPillText.Text = _lastGuardStatus.Label;
                if (_lastGuardStatus.Level == 0)
                {
                    _guardDotBrush.Color = MediaColor.FromRgb(52, 211, 153);
                    _guardPillBgBrush.Color = MediaColor.FromArgb(48, 16, 185, 129);
                    _guardPillFgBrush.Color = MediaColor.FromRgb(167, 243, 208);
                }
                else if (_lastGuardStatus.Level == 1)
                {
                    _guardDotBrush.Color = MediaColor.FromRgb(251, 191, 36);
                    _guardPillBgBrush.Color = MediaColor.FromArgb(48, 251, 191, 36);
                    _guardPillFgBrush.Color = MediaColor.FromRgb(253, 230, 138);
                }
                else
                {
                    _guardDotBrush.Color = MediaColor.FromRgb(255, 69, 58);
                    _guardPillBgBrush.Color = MediaColor.FromArgb(145, 220, 38, 38);
                    _guardPillFgBrush.Color = MediaColor.FromRgb(255, 255, 255);
                }
            }

            if (_isPreviewingChina)
            {
                _statusTitleText.Text = "地理围栏 IP 警告 (预览)";
                _headerBadgeText.Text = "围栏 · 红色预警";
                _normalBadgeText.Text = "CN · 中国";
                _normalLatencyText.Text = "12ms";
                _publicIpText.Text = "114.114.114.114";
                _locationText.Text = "中国 · 江苏省 · 南京市 | 模拟红警预览";

                _agBadgeText.Text = "CN · 中国";
                _agLatencyText.Text = "18ms";
                _agDetailText.Text = "目标判定: 中国 (CN) · 高危预警";
                ApplyAgBadgeColors(MediaColor.FromRgb(255, 69, 58), MediaColor.FromArgb(185, 255, 59, 48), MediaColor.FromRgb(255, 255, 255));

                _localIpText.Text = "内网 " + _lastInfo.LocalIp;
                _metaText.Text = DateTime.Now.ToString("HH:mm:ss") + " · 预览中";

                ApplyNormalBadgeColors(MediaColor.FromArgb(185, 255, 59, 48), MediaColor.FromRgb(255, 255, 255));
                ApplyThemeColors(VisualTheme.GeoAlert, true);
                _petView.UpdateNetworkStatus(true, false, false, "⚠ 围栏预警", "模拟地理围栏红警预览");
                UpdateTrayIconBitmap(1);
                return;
            }

            IpInfo info = _lastInfo;
            EndpointRouteInfo ag = _lastAgInfo;

            _localIpText.Text = "内网 " + info.LocalIp;
            _metaText.Text = info.Timestamp.ToString("HH:mm:ss") + " · " + FormatAgIntervalTag();

            // Normal section
            if (info.IsError)
            {
                _publicIpText.Text = info.PublicIp;
                _locationText.Text = info.DisplayLocation;
                _normalBadgeText.Text = "ERR";
                _normalLatencyText.Text = info.LatencyMs + "ms";
                ApplyNormalBadgeColors(MediaColor.FromArgb(65, 251, 191, 36), MediaColor.FromRgb(253, 230, 138));
                _normalDrawer.UpdateProfile(null, "网络异常");
            }
            else
            {
                _publicIpText.Text = info.PublicIp;
                _locationText.Text = info.DisplayLocation;
                string coloSuffix = !string.IsNullOrEmpty(info.Colo) ? (" · " + info.Colo) : string.Empty;
                _normalBadgeText.Text = info.CountryCode + " · " + info.Country + coloSuffix;
                _normalLatencyText.Text = info.LatencyMs + "ms";
                if (info.IsAlert)
                {
                    ApplyNormalBadgeColors(MediaColor.FromArgb(180, 255, 59, 48), MediaColor.FromRgb(255, 255, 255));
                }
                else
                {
                    ApplyNormalBadgeColors(MediaColor.FromArgb(48, 52, 211, 153), MediaColor.FromRgb(167, 243, 208));
                }
                _normalDrawer.UpdateProfile(info.Risk, "分析中...");
            }

            // Endpoint section
            bool crossCountry = false;
            bool ipSplit = false;
            if (ag == null)
            {
                _agBadgeText.Text = "检测中";
                _agLatencyText.Text = "--ms";
                _agDetailText.Text = string.Format("{0} · 正在探测专线与出口区域...", _config.ProbeName);
                ApplyAgBadgeColors(MediaColor.FromRgb(56, 189, 248), MediaColor.FromArgb(52, 56, 189, 248), MediaColor.FromRgb(186, 230, 253));
                _agDrawer.UpdateProfile(null, "正在检测...");
            }
            else if (ag.IsError)
            {
                _agBadgeText.Text = "不可达";
                _agLatencyText.Text = ag.EndpointLatencyMs + "ms";
                _agDetailText.Text = string.Format("{0} · {1}", _config.ProbeName, ag.StatusText);
                ApplyAgBadgeColors(MediaColor.FromRgb(251, 191, 36), MediaColor.FromArgb(65, 251, 191, 36), MediaColor.FromRgb(253, 230, 138));
                _agDrawer.UpdateProfile(null, "不可达");
            }
            else
            {
                crossCountry = !info.IsError &&
                    !string.IsNullOrEmpty(info.CountryCode) && info.CountryCode != "--" &&
                    !string.IsNullOrEmpty(ag.CountryCode) && ag.CountryCode != "--" && ag.CountryCode != "暂停" &&
                    !string.Equals(info.CountryCode, ag.CountryCode, StringComparison.OrdinalIgnoreCase);

                ipSplit = !info.IsError && ag.AiIpMatched && !string.IsNullOrEmpty(ag.AiExitIp) &&
                    !string.Equals(info.PublicIp, ag.AiExitIp, StringComparison.Ordinal);

                _agBadgeText.Text = (ag.CountryCode != "--" && ag.CountryCode != "暂停") ? (ag.CountryCode + " · " + ag.Country) : ag.Country;
                _agLatencyText.Text = ag.EndpointLatencyMs + "ms";

                string splitTag = crossCountry ? " · 跨国分流" : (ipSplit ? " · 独立家宽" : string.Empty);
                string ipTag = (ag.AiIpMatched && !string.IsNullOrEmpty(ag.AiExitIp)) ? (ag.AiExitIp + " · ") : string.Empty;
                if (ag.CountryCode == "暂停")
                {
                    _agDetailText.Text = "未检测到代理或 TUN · 已暂停探测以防直连";
                }
                else if (ag.CountryCode != "--")
                {
                    _agDetailText.Text = string.Format("{0}区域判定: {1} ({2}) · {3}{4}", ipTag, ag.Country, ag.CountryCode, ag.StatusText, splitTag);
                }
                else
                {
                    _agDetailText.Text = string.Format("{0} · {1}{2}", _config.ProbeName, ag.StatusText, splitTag);
                }

                if (ag.IsAlert)
                {
                    ApplyAgBadgeColors(MediaColor.FromRgb(255, 69, 58), MediaColor.FromArgb(180, 255, 59, 48), MediaColor.FromRgb(255, 255, 255));
                }
                else if (ag.CountryCode == "暂停" || ag.IsRestricted || !ag.SiteOk || !ag.ApiOk)
                {
                    ApplyAgBadgeColors(MediaColor.FromRgb(251, 191, 36), MediaColor.FromArgb(72, 251, 191, 36), MediaColor.FromRgb(253, 230, 138));
                }
                else if (ipSplit)
                {
                    ApplyAgBadgeColors(MediaColor.FromRgb(167, 139, 250), MediaColor.FromArgb(65, 139, 92, 246), MediaColor.FromRgb(221, 214, 254));
                }
                else
                {
                    ApplyAgBadgeColors(MediaColor.FromRgb(56, 189, 248), MediaColor.FromArgb(52, 56, 189, 248), MediaColor.FromRgb(186, 230, 253));
                }

                if (ag.Risk != null)
                {
                    _agDrawer.UpdateProfile(ag.Risk, string.Empty);
                }
                else
                {
                    _agDrawer.UpdateProfile(null, "私有链路 (仅判地区)");
                }
            }

            // Overall header & card theme
            bool anyAlert = info.IsAlert || (ag != null && ag.IsAlert);
            if (anyAlert)
            {
                if (info.IsAlert && (ag != null && ag.IsAlert))
                {
                    _statusTitleText.Text = "双路地理围栏红色预警";
                }
                else if (ag != null && ag.IsAlert)
                {
                    _statusTitleText.Text = string.Format("{0} 专线命中地理围栏", _config.ProbeName);
                }
                else
                {
                    _statusTitleText.Text = "普通访问出口命中地理围栏";
                }
                _headerBadgeText.Text = "围栏 · 红色预警";
                ApplyThemeColors(VisualTheme.GeoAlert, true);
                UpdateTrayIconBitmap(1);
            }
            else if (info.IsError)
            {
                _statusTitleText.Text = "网络连接异常";
                _headerBadgeText.Text = "网络异常";
                ApplyThemeColors(VisualTheme.Error, true);
                UpdateTrayIconBitmap(2);
            }
            else
            {
                _statusTitleText.Text = "NetPet · 双路防封监控";
                bool agIssue = ag != null && (ag.IsError || ag.IsRestricted || !ag.SiteOk || !ag.ApiOk);

                if (ag != null && ag.IsError)
                {
                    _headerBadgeText.Text = "端点异常";
                    ApplyHeaderBadgeTone(MediaColor.FromArgb(72, 251, 191, 36), MediaColor.FromRgb(253, 230, 138));
                    UpdateTrayIconBitmap(2);
                }
                else if (ag != null && ag.IsRestricted)
                {
                    _headerBadgeText.Text = "地区受限";
                    ApplyHeaderBadgeTone(MediaColor.FromArgb(72, 251, 191, 36), MediaColor.FromRgb(253, 230, 138));
                    UpdateTrayIconBitmap(2);
                }
                else if (crossCountry)
                {
                    _headerBadgeText.Text = "⚠ 跨国分流";
                    ApplyHeaderBadgeTone(MediaColor.FromArgb(85, 245, 158, 11), MediaColor.FromRgb(254, 240, 138));
                    UpdateTrayIconBitmap(2);
                }
                else if (agIssue)
                {
                    _headerBadgeText.Text = "链路波动";
                    ApplyHeaderBadgeTone(MediaColor.FromArgb(72, 251, 191, 36), MediaColor.FromRgb(253, 230, 138));
                    UpdateTrayIconBitmap(2);
                }
                else if (ipSplit)
                {
                    _headerBadgeText.Text = "同国 · 独立家宽";
                    ApplyHeaderBadgeTone(MediaColor.FromArgb(48, 52, 211, 153), MediaColor.FromRgb(167, 243, 208));
                    UpdateTrayIconBitmap(0);
                }
                else
                {
                    _headerBadgeText.Text = "双路同区";
                    ApplyHeaderBadgeTone(MediaColor.FromArgb(48, 52, 211, 153), MediaColor.FromRgb(167, 243, 208));
                    UpdateTrayIconBitmap(0);
                }
                ApplyThemeColors(VisualTheme.Normal, true);
            }

            UpdateTrayTooltip(info, ag);

            string petPill;
            string petTip;
            bool petWarn = false;
            bool petErr = info.IsError || (ag != null && ag.IsError);
            if (anyAlert)
            {
                petPill = "⚠ 围栏警告!";
            }
            else if (info.IsError)
            {
                petPill = "网络异常";
            }
            else if (ag == null)
            {
                petPill = info.CountryCode + " · 探测中";
            }
            else if (ag.IsError)
            {
                petPill = info.CountryCode + " · 端点异常";
                petWarn = true;
            }
            else if (ag.IsRestricted)
            {
                petPill = "地区受限";
                petWarn = true;
            }
            else if (crossCountry)
            {
                petPill = "⚠ 跨国 " + info.CountryCode + "/" + ag.CountryCode;
                petWarn = true;
            }
            else if (!ag.SiteOk || !ag.ApiOk)
            {
                petPill = info.CountryCode + " · 链路波动";
                petWarn = true;
            }
            else if (ipSplit)
            {
                petPill = ag.CountryCode + " · 独立家宽";
            }
            else
            {
                petPill = info.CountryCode + " · 双路正常";
            }

            string agLine = ag != null
                ? string.Format("{0}: {1} ({2}) {3}", _config.ProbeName, ag.Country, ag.CountryCode, ag.StatusText)
                : string.Format("{0}: 检测中...", _config.ProbeName);
            petTip = string.Format("普通访问: {0} ({1})\n{2}\n内网: {3}", info.PublicIp, info.CountryCode, agLine, info.LocalIp);
            _petView.UpdateNetworkStatus(anyAlert, petWarn, petErr, petPill, petTip);
        }

        private void ApplyHeaderBadgeTone(MediaColor bg, MediaColor fg)
        {
            _headerBadgeBgBrush.Color = bg;
            _headerBadgeFgBrush.Color = fg;
        }

        private void ApplyNormalBadgeColors(MediaColor bg, MediaColor fg)
        {
            _normalBadgeBgBrush.Color = bg;
            _normalBadgeFgBrush.Color = fg;
        }

        private void ApplyAgBadgeColors(MediaColor dot, MediaColor bg, MediaColor fg)
        {
            _agDotBrush.Color = dot;
            _agBadgeBgBrush.Color = bg;
            _agBadgeFgBrush.Color = fg;
        }

        private void UpdateTrayTooltip(IpInfo info, EndpointRouteInfo ag)
        {
            if (_trayIcon == null || info == null)
            {
                return;
            }
            string agLabel = ag != null ? ag.CountryCode : "--";
            string guardTag = (_lastGuardStatus != null && _lastGuardStatus.HasTunAdapter) ? "TUN✓" : "仅系统代理";
            string tip = string.Format("普通:{0}({1}) | {2}:{3}\n内网:{4} · {5}", info.PublicIp, info.CountryCode, _config.ProbeName, agLabel, info.LocalIp, guardTag);
            if (tip.Length > 63)
            {
                tip = tip.Substring(0, 63);
            }
            _trayIcon.Text = tip;
        }

        private void ApplyThemeColors(VisualTheme theme, bool animate)
        {
            if (_themeInitialized && _currentTheme == theme && Math.Abs(_lastAppliedOpacity - _config.OpacityLevel) < 0.001)
            {
                return;
            }
            _themeInitialized = true;
            _lastAppliedOpacity = _config.OpacityLevel;
            _currentTheme = theme;
            double op = _config.OpacityLevel;
            byte alphaTop;
            byte alphaBottom;

            MediaColor topColor;
            MediaColor bottomColor;
            MediaColor borderColor;
            MediaColor shadowOuterColor;
            MediaColor shadowInnerColor;
            MediaColor dotColor;
            MediaColor badgeBgColor;
            MediaColor badgeFgColor;

            if (theme == VisualTheme.GeoAlert)
            {
                double alertOp = Math.Max(op, 0.72);
                alphaTop = (byte)Math.Round(alertOp * 255);
                alphaBottom = (byte)Math.Round(Math.Min(0.95, alertOp + 0.10) * 255);

                topColor = MediaColor.FromArgb(alphaTop, 198, 22, 38);
                bottomColor = MediaColor.FromArgb(alphaBottom, 126, 12, 26);
                borderColor = MediaColor.FromArgb(225, 255, 118, 130);
                shadowOuterColor = MediaColor.FromArgb(56, 239, 68, 68);
                shadowInnerColor = MediaColor.FromArgb(90, 239, 68, 68);
                dotColor = MediaColor.FromRgb(255, 69, 58);
                badgeBgColor = MediaColor.FromArgb(175, 255, 59, 48);
                badgeFgColor = MediaColor.FromRgb(255, 255, 255);
            }
            else if (theme == VisualTheme.Error)
            {
                alphaTop = (byte)Math.Round(op * 255);
                alphaBottom = (byte)Math.Round(Math.Min(0.95, op + 0.10) * 255);

                topColor = MediaColor.FromArgb(alphaTop, 48, 34, 22);
                bottomColor = MediaColor.FromArgb(alphaBottom, 28, 20, 16);
                borderColor = MediaColor.FromArgb(145, 251, 191, 36);
                shadowOuterColor = MediaColor.FromArgb(36, 0, 0, 0);
                shadowInnerColor = MediaColor.FromArgb(60, 0, 0, 0);
                dotColor = MediaColor.FromRgb(251, 191, 36);
                badgeBgColor = MediaColor.FromArgb(65, 251, 191, 36);
                badgeFgColor = MediaColor.FromRgb(253, 230, 138);
            }
            else
            {
                alphaTop = (byte)Math.Round(op * 255);
                alphaBottom = (byte)Math.Round(Math.Min(0.95, op + 0.10) * 255);

                topColor = MediaColor.FromArgb(alphaTop, 18, 25, 39);
                bottomColor = MediaColor.FromArgb(alphaBottom, 11, 16, 28);
                borderColor = MediaColor.FromArgb(84, 255, 255, 255);
                shadowOuterColor = MediaColor.FromArgb(38, 0, 0, 0);
                shadowInnerColor = MediaColor.FromArgb(64, 0, 0, 0);
                dotColor = MediaColor.FromRgb(52, 211, 153);
                badgeBgColor = MediaColor.FromArgb(48, 52, 211, 153);
                badgeFgColor = MediaColor.FromRgb(167, 243, 208);
            }

            if (animate)
            {
                var dur = TimeSpan.FromMilliseconds(260);
                _bgStopTop.BeginAnimation(GradientStop.ColorProperty, new ColorAnimation(topColor, dur));
                _bgStopBottom.BeginAnimation(GradientStop.ColorProperty, new ColorAnimation(bottomColor, dur));
                _borderBrush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(borderColor, dur));
                _shadowOuterBrush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(shadowOuterColor, dur));
                _shadowInnerBrush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(shadowInnerColor, dur));
                _statusDotBrush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(dotColor, dur));
                if (theme != VisualTheme.Normal)
                {
                    _headerBadgeBgBrush.BeginAnimation(SolidColorBrush.ColorProperty, new ColorAnimation(badgeBgColor, dur));
                }
            }
            else
            {
                _bgStopTop.Color = topColor;
                _bgStopBottom.Color = bottomColor;
                _borderBrush.Color = borderColor;
                _shadowOuterBrush.Color = shadowOuterColor;
                _shadowInnerBrush.Color = shadowInnerColor;
                _statusDotBrush.Color = dotColor;
                if (theme != VisualTheme.Normal)
                {
                    _headerBadgeBgBrush.Color = badgeBgColor;
                }
            }

            if (theme != VisualTheme.Normal)
            {
                _headerBadgeFgBrush.Color = badgeFgColor;
            }
        }

        private void ToggleNormalDrawer()
        {
            _normalDrawer.Toggle();
            _normalChevronText.Text = _normalDrawer.IsExpanded ? " ▴" : " ▾";
            ClampWindowInsideWorkArea();
        }

        private void ToggleAgDrawer()
        {
            _agDrawer.Toggle();
            _agChevronText.Text = _agDrawer.IsExpanded ? " ▴" : " ▾";
            ClampWindowInsideWorkArea();
        }

        private void ClampWindowInsideWorkArea()
        {
            UpdateLayout();
            Rect workArea = SystemParameters.WorkArea;
            if (ActualHeight > 0 && Top + ActualHeight > workArea.Bottom)
            {
                Top = Math.Max(workArea.Top, workArea.Bottom - ActualHeight);
            }
        }

        private static bool IsInsideButton(object source)
        {
            DependencyObject cur = source as DependencyObject;
            while (cur != null)
            {
                if (cur is Button)
                {
                    return true;
                }
                cur = VisualTreeHelper.GetParent(cur);
            }
            return false;
        }

        private void OnCardPreviewMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ClickCount == 2 && !IsInsideButton(e.OriginalSource))
            {
                _pendingDrag = false;
                e.Handled = true;
                ApplyDisplayMode(true, true);
            }
        }

        private void OnCardMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.OriginalSource == _publicIpText || e.OriginalSource == _localIpText)
            {
                return;
            }
            _pendingDrag = true;
            _dragStartCursorScreen = PointToScreen(e.GetPosition(this));
        }

        private void OnCardMouseMove(object sender, MouseEventArgs e)
        {
            if (!_pendingDrag || e.LeftButton != MouseButtonState.Pressed || _config.Locked)
            {
                return;
            }

            MediaPoint currentScreen = PointToScreen(e.GetPosition(this));
            double dx = currentScreen.X - _dragStartCursorScreen.X;
            double dy = currentScreen.Y - _dragStartCursorScreen.Y;
            if (Math.Abs(dx) < 4 && Math.Abs(dy) < 4)
            {
                return;
            }

            _pendingDrag = false;
            try
            {
                DragMove();
            }
            catch
            {
            }

            Rect workArea = SystemParameters.WorkArea;
            const double snap = 14.0;
            double curHeight = ActualHeight > 0 ? ActualHeight : 250.0;
            if (Math.Abs(Left - workArea.Left) < snap) Left = workArea.Left;
            if (Math.Abs((Left + Width) - workArea.Right) < snap) Left = workArea.Right - Width;
            if (Math.Abs(Top - workArea.Top) < snap) Top = workArea.Top;
            if (Math.Abs((Top + curHeight) - workArea.Bottom) < snap) Top = workArea.Bottom - curHeight;

            _config.Left = Left;
            _config.Top = Top;
            _config.HasPosition = true;
            _config.Save();
        }

        private void OnCardMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            if (!_pendingDrag)
            {
                return;
            }
            _pendingDrag = false;

            if (_normalHeaderBox.IsMouseOver)
            {
                ToggleNormalDrawer();
            }
            else if (_agSummaryBox.IsMouseOver)
            {
                ToggleAgDrawer();
            }
        }

        private void OnPublicIpClicked(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            CopyPublicIp();
        }

        private void OnLocalIpClicked(object sender, MouseButtonEventArgs e)
        {
            e.Handled = true;
            CopyLocalIp();
        }

        private void CopyPublicIp()
        {
            if (_lastInfo != null && !_lastInfo.IsError && !string.IsNullOrWhiteSpace(_lastInfo.PublicIp))
            {
                CopyTextWithToast(_lastInfo.PublicIp, "已复制公网 IP");
            }
        }

        private void CopyLocalIp()
        {
            string localIp = (_lastInfo != null && !string.IsNullOrWhiteSpace(_lastInfo.LocalIp))
                ? _lastInfo.LocalIp
                : IpGeoService.GetLocalLanIp();
            CopyTextWithToast(localIp, "已复制内网 IP");
        }

        private async void CopyTextWithToast(string text, string toast)
        {
            try
            {
                Clipboard.SetText(text);
                _copyToastText.Text = toast;
                _copyToastText.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(1.0, TimeSpan.FromMilliseconds(120)));
                await Task.Delay(1200);
                _copyToastText.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0.0, TimeSpan.FromMilliseconds(220)));
            }
            catch
            {
            }
        }

        private void TriggerImmediateRefresh()
        {
            _forceGeoNext = true;
            _forceAgNext = true;
            _statusTitleText.Text = "正在刷新双路...";
            ProbeAntigravityInBackground(_cts.Token);
            Task.Run(async () =>
            {
                try
                {
                    IpInfo info = await _geoService.FetchCurrentAsync(true, _cts.Token).ConfigureAwait(false);
                    Dispatcher.Invoke(() =>
                    {
                        _lastInfo = info;
                        RenderAllInfo();
                    });
                }
                catch
                {
                }
            });
        }

        private void TriggerChinaPreview()
        {
            _isPreviewingChina = true;
            _previewUntilUtc = DateTime.UtcNow.AddSeconds(3);
            if (_lastInfo != null)
            {
                RenderAllInfo();
            }
            else
            {
                ApplyThemeColors(VisualTheme.GeoAlert, true);
            }
        }

        private void SetAgInterval(int seconds)
        {
            _config.ProbeIntervalSeconds = seconds;
            _config.Save();

            for (int i = 0; i < AgIntervals.Length; i++)
            {
                bool matched = AgIntervals[i] == seconds;
                _wpfAgIntervalItems[i].IsChecked = matched;
                _trayAgIntervalItems[i].Checked = matched;
            }
            if (_lastInfo != null)
            {
                _metaText.Text = _lastInfo.Timestamp.ToString("HH:mm:ss") + " · " + FormatAgIntervalTag();
            }
        }

        private void ToggleAlerts()
        {
            _config.AlertsEnabled = !_config.AlertsEnabled;
            _config.Save();
            _wpfAlertsItem.IsChecked = _config.AlertsEnabled;
            _trayAlertsItem.Checked = _config.AlertsEnabled;
        }

        private void ToggleNoProxyGuard()
        {
            _config.BlockProbeWithoutProxy = !_config.BlockProbeWithoutProxy;
            _config.Save();
            _wpfNoProxyGuardItem.IsChecked = _config.BlockProbeWithoutProxy;
            _trayNoProxyGuardItem.Checked = _config.BlockProbeWithoutProxy;
            if (!_config.BlockProbeWithoutProxy)
            {
                _forceAgNext = true;
                ProbeAntigravityInBackground(_cts.Token);
            }
        }

        private void ToggleTopmost()
        {
            _config.Topmost = !_config.Topmost;
            Topmost = _config.Topmost;
            _config.Save();

            _wpfTopmostItem.IsChecked = _config.Topmost;
            _trayTopmostItem.Checked = _config.Topmost;
            _pinPath.Fill = _config.Topmost
                ? new SolidColorBrush(MediaColor.FromRgb(110, 231, 183))
                : new SolidColorBrush(MediaColor.FromArgb(190, 255, 255, 255));
        }

        private void SetOpacityLevel(double opacity)
        {
            _config.OpacityLevel = opacity;
            _config.Save();

            double[] opacityVals = new double[] { 0.30, 0.58, 0.76, 0.90 };
            for (int i = 0; i < opacityVals.Length; i++)
            {
                bool matched = Math.Abs(opacity - opacityVals[i]) < 0.05;
                _wpfOpacityItems[i].IsChecked = matched;
                _trayOpacityItems[i].Checked = matched;
            }

            ApplyThemeColors(_currentTheme, true);
        }

        private void ToggleLocked()
        {
            _config.Locked = !_config.Locked;
            _config.Save();
            _wpfLockItem.IsChecked = _config.Locked;
            _trayLockItem.Checked = _config.Locked;
        }

        private void ToggleClickThrough()
        {
            _clickThrough = !_clickThrough;
            ApplyWindowExStyles();
            _wpfClickThroughItem.IsChecked = _clickThrough;
            _trayClickThroughItem.Checked = _clickThrough;
        }

        private static bool IsAutoStartEnabled()
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(AutoStartRegKey, false))
                {
                    if (key == null)
                    {
                        return false;
                    }
                    object val = key.GetValue(AutoStartAppName);
                    return val != null && !string.IsNullOrWhiteSpace(val.ToString());
                }
            }
            catch
            {
                return false;
            }
        }

        private void ToggleAutoStart()
        {
            bool nextState = !IsAutoStartEnabled();
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(AutoStartRegKey, true))
                {
                    if (key != null)
                    {
                        if (nextState)
                        {
                            string exePath = Process.GetCurrentProcess().MainModule.FileName;
                            key.SetValue(AutoStartAppName, "\"" + exePath + "\" --autostart");
                        }
                        else
                        {
                            key.DeleteValue(AutoStartAppName, false);
                        }
                    }
                }
            }
            catch
            {
            }

            bool current = IsAutoStartEnabled();
            _wpfAutoStartItem.IsChecked = current;
            _trayAutoStartItem.Checked = current;
        }

        private void TogglePetMode()
        {
            ApplyDisplayMode(!_config.PetMode, true);
        }

        private void ApplyDisplayMode(bool petMode, bool saveAndAdjustPos)
        {
            double oldWidth = ActualWidth > 0 ? ActualWidth : Width;
            double rightEdge = Left + oldWidth;

            _config.PetMode = petMode;
            if (petMode)
            {
                _cardRoot.Visibility = Visibility.Collapsed;
                _petView.RootElement.Visibility = Visibility.Visible;
                Width = 186;
                _petView.StartLoop(this);
            }
            else
            {
                _petView.StopLoop();
                _petView.RootElement.Visibility = Visibility.Collapsed;
                _cardRoot.Visibility = Visibility.Visible;
                Width = 376;
            }

            if (_wpfPetModeItem != null) _wpfPetModeItem.IsChecked = petMode;
            if (_trayPetModeItem != null) _trayPetModeItem.Checked = petMode;

            if (saveAndAdjustPos)
            {
                Rect workArea = SystemParameters.WorkArea;
                double newLeft = rightEdge - Width;
                Left = Math.Max(workArea.Left, Math.Min(newLeft, workArea.Right - Width));
                UpdateLayout();
                if (ActualHeight > 0 && Top + ActualHeight > workArea.Bottom)
                {
                    Top = Math.Max(workArea.Top, workArea.Bottom - ActualHeight);
                }
                _config.Left = Left;
                _config.Top = Top;
                _config.HasPosition = true;
                _config.Save();
            }
        }

        private void DragPetWindow()
        {
            if (_config.Locked)
            {
                return;
            }
            try
            {
                DragMove();
            }
            catch
            {
            }

            Rect workArea = SystemParameters.WorkArea;
            const double snap = 14.0;
            double curHeight = ActualHeight > 0 ? ActualHeight : 204.0;
            if (Math.Abs(Left - workArea.Left) < snap) Left = workArea.Left;
            if (Math.Abs((Left + Width) - workArea.Right) < snap) Left = workArea.Right - Width;
            if (Math.Abs(Top - workArea.Top) < snap) Top = workArea.Top;
            if (Math.Abs((Top + curHeight) - workArea.Bottom) < snap) Top = workArea.Bottom - curHeight;

            _config.Left = Left;
            _config.Top = Top;
            _config.HasPosition = true;
            _config.Save();
        }

        private void SelectPetPreset(string presetKey)
        {
            if (string.Equals(presetKey, "custom", StringComparison.OrdinalIgnoreCase) &&
                (string.IsNullOrWhiteSpace(_config.CustomPetImagePath) || !System.IO.File.Exists(_config.CustomPetImagePath)))
            {
                UploadCustomPetPhoto();
                return;
            }

            _config.PetPreset = presetKey;
            _config.Save();
            SyncPetPresetChecks(presetKey);
            _petView.SetPreset(presetKey, _config.CustomPetImagePath);

            if (!_config.PetMode)
            {
                ApplyDisplayMode(true, true);
            }
        }

        private void SyncPetPresetChecks(string activeKey)
        {
            for (int i = 0; i < PetPresetKeys.Length; i++)
            {
                bool matched = string.Equals(PetPresetKeys[i], activeKey, StringComparison.OrdinalIgnoreCase);
                if (_wpfPetPresetItems != null) _wpfPetPresetItems[i].IsChecked = matched;
                if (_trayPetPresetItems != null) _trayPetPresetItems[i].Checked = matched;
            }
        }

        private void UploadCustomPetPhoto()
        {
            var dlg = new OpenFileDialog
            {
                Title = "选择你家的宠物照片（支持 PNG / JPG / BMP）",
                Filter = "图片文件|*.png;*.jpg;*.jpeg;*.bmp;*.webp|所有文件|*.*",
                CheckFileExists = true
            };

            bool? ok = dlg.ShowDialog(IsVisible ? this : null);
            if (ok != true || string.IsNullOrWhiteSpace(dlg.FileName))
            {
                return;
            }

            try
            {
                string outPng = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "custom_pet.png");
                PetAvatarGenerator.GenerateCustomPetAvatar(dlg.FileName, outPng);
                _config.CustomPetImagePath = outPng;
                _config.PetPreset = "custom";
                _config.Save();

                SyncPetPresetChecks("custom");
                _petView.SetPreset("custom", outPng);
                if (!_config.PetMode)
                {
                    ApplyDisplayMode(true, true);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("生成宠物形象失败，请换一张 PNG/JPG 图片再试。\n" + ex.Message, "上传失败", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ExitApplication()
        {
            _cts.Cancel();
            if (_petView != null)
            {
                _petView.StopLoop();
            }
            _geoService.Dispose();
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
            Application.Current.Shutdown();
        }

        private void OnWindowClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            _cts.Cancel();
            if (_petView != null)
            {
                _petView.StopLoop();
            }
            _geoService.Dispose();
            if (_trayIcon != null)
            {
                _trayIcon.Visible = false;
                _trayIcon.Dispose();
                _trayIcon = null;
            }
        }
    }
}
