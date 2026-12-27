using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Ellipse = System.Windows.Shapes.Ellipse;
using Rectangle = System.Windows.Shapes.Rectangle;
using WinForms = System.Windows.Forms;

namespace ShutdownSentry
{
    internal sealed class SettingsWindow
    {
        private readonly Window _window;
        private readonly string _configPath;
        private AppConfig _config;
        private AppConfig _saved;
        private bool _loading;
        private bool _dirty;
        private bool _closeConfirmed;
        private int _section;
        private readonly List<RadioButton> _swatches = new List<RadioButton>();
        private readonly List<RadioButton> _themeSwatches = new List<RadioButton>();

        private Grid _headerBar;
        private StackPanel _brandPanel;
        private TextBlock _txtPageTitle;
        private TextBlock _txtPageSub;
        private TextBlock _txtStatus;
        private Ellipse _statusDot;
        private Button _btnSave;
        private Button _btnReset;
        private Button _btnClose;
        private Button _btnCancel;
        private Button _btnPreviewBottom;
        private Button _btnPickColor;
        private Button _btnBrowseImage;
        private Button _btnClearImage;
        private Button _btnOpenData;
        private Button _btnOpenTask;
        private Button _btnUnsavedSave;
        private Button _btnUnsavedDiscard;
        private Button _btnUnsavedCancel;

        private RadioButton _navReminder;
        private RadioButton _navStyle;
        private RadioButton _navLook;
        private RadioButton _navOther;
        private Grid _pageReminder;
        private Grid _pageStyle;
        private Grid _pageLook;
        private Grid _pageOther;

        private RadioButton _modeFullscreen;
        private RadioButton _modePopup;
        private RadioButton _styleGentle;
        private RadioButton _styleNormal;
        private RadioButton _styleStrict;
        private RadioButton _bgColorMode;
        private RadioButton _bgImageMode;

        private StackPanel _messagesPanel;
        private WrapPanel _swatchesPanel;
        private TextBlock _txtMessageHint;
        private TextBlock _txtHexHint;
        private TextBlock _txtOpacityValue;
        private TextBlock _txtPreviewMode;
        private TextBlock _txtSummaryMode;
        private TextBlock _txtSummaryStyle;
        private TextBlock _txtSummaryBg;
        private TextBlock _txtSummaryOpacity;
        private TextBlock _txtStartupStatus;
        private TextBlock _txtDataPath;
        private TextBlock _txtAboutVersion;
        private TextBlock _txtAboutAuthor;
        private TextBlock _txtSideVersion;
        private TextBox _txtHex;
        private TextBox _txtImagePath;
        private Slider _sliderOpacity;
        private Border _colorPanel;
        private Border _imagePanel;
        private Border _imageThumbCard;
        private Image _imgThumb;
        private CheckBox _chkSound;
        private CheckBox _chkLog;
        private CheckBox _chkAutoStart;
        private Slider _sliderDelay;
        private TextBlock _txtDelayValue;
        private TextBlock _txtThemeHint;
        private WrapPanel _themeSwatchesPanel;
        private Button _btnPickThemeColor;
        private Button _btnOpenGitHub;
        private Border _customMessageCard;
        private TextBox _txtCustomMessage;
        private TextBlock _txtCustomMessageTitle;
        private TextBlock _txtCustomMessageCount;

        private Viewbox _previewFullscreen;
        private Viewbox _previewPopup;
        private Grid _miniStage;
        private Image _miniBgImage;
        private Rectangle _miniScrim;
        private Ellipse _miniGlow;
        private Border _miniCountPill;
        private TextBlock _miniCountText;
        private Border _miniAccentPill;
        private Ellipse _miniAccentDot;
        private TextBlock _miniKicker;
        private TextBlock _miniTitle;
        private TextBlock _miniMessage;
        private Border _miniPopupBand;
        private TextBlock _miniPopupKicker;
        private TextBlock _miniPopupTitle;
        private TextBlock _miniPopupMessage;
        private Border _miniPopupButton;

        private Grid _unsavedOverlay;

        internal SettingsWindow(string configPath)
        {
            _configPath = string.IsNullOrEmpty(configPath)
                ? ConfigPaths.ConfigFile
                : Path.GetFullPath(configPath);
            _config = AppConfig.Load(_configPath);
            _config.Normalize();
            _saved = _config.Clone();

            _window = (Window)XamlReader.Parse(ResourceLoader.LoadText("SettingsUI.xaml"));
            _window.Title = "关机守夜人 · 设置";
            _window.WindowStartupLocation = WindowStartupLocation.CenterScreen;
            FitToWorkArea();

            BindElements();
            BuildSwatches();
            BuildThemeSwatches();
            WireEvents();

            _loading = true;
            try
            {
                ApplyConfig();
                ShowSection(0);
            }
            finally
            {
                _loading = false;
            }

            UpdateBackgroundPanels();
            UpdatePreview();
            UpdateDirtyState();
            _window.Loaded += delegate
            {
                ThemeManager.Apply(_window, _config.ThemeColor);
                _window.Dispatcher.BeginInvoke(new Action(delegate
                {
                    ThemeManager.Apply(_window, _config.ThemeColor);
                }), DispatcherPriority.ApplicationIdle);
            };
        }

        internal Window Window
        {
            get { return _window; }
        }

        private void FitToWorkArea()
        {
            double width = Math.Min(1080.0, SystemParameters.WorkArea.Width - 48.0);
            double height = Math.Min(640.0, SystemParameters.WorkArea.Height - 72.0);
            if (width < 900.0)
            {
                width = Math.Max(820.0, SystemParameters.WorkArea.Width - 24.0);
            }
            if (height < 560.0)
            {
                height = Math.Max(520.0, SystemParameters.WorkArea.Height - 24.0);
            }
            _window.Width = width;
            _window.Height = height;
        }

        private T Find<T>(string name) where T : class
        {
            object value = _window.FindName(name);
            if (value == null)
            {
                throw new InvalidOperationException("界面元素缺失: " + name);
            }
            T typed = value as T;
            if (typed == null)
            {
                throw new InvalidOperationException("界面元素类型不匹配: " + name);
            }
            return typed;
        }

        private void BindElements()
        {
            _headerBar = Find<Grid>("HeaderBar");
            _brandPanel = Find<StackPanel>("BrandPanel");
            _txtPageTitle = Find<TextBlock>("TxtPageTitle");
            _txtPageSub = Find<TextBlock>("TxtPageSub");
            _txtStatus = Find<TextBlock>("TxtStatus");
            _statusDot = Find<Ellipse>("StatusDot");
            _btnSave = Find<Button>("BtnSave");
            _btnReset = Find<Button>("BtnReset");
            _btnClose = Find<Button>("BtnClose");
            _btnCancel = Find<Button>("BtnCancel");
            _btnPreviewBottom = Find<Button>("BtnPreviewBottom");
            _btnPickColor = Find<Button>("BtnPickColor");
            _btnBrowseImage = Find<Button>("BtnBrowseImage");
            _btnClearImage = Find<Button>("BtnClearImage");
            _btnOpenData = Find<Button>("BtnOpenData");
            _btnPickThemeColor = Find<Button>("BtnPickThemeColor");
            _btnUnsavedSave = Find<Button>("BtnUnsavedSave");
            _btnUnsavedDiscard = Find<Button>("BtnUnsavedDiscard");
            _btnUnsavedCancel = Find<Button>("BtnUnsavedCancel");

            _navReminder = Find<RadioButton>("NavReminder");
            _navStyle = Find<RadioButton>("NavStyle");
            _navLook = Find<RadioButton>("NavLook");
            _navOther = Find<RadioButton>("NavOther");
            _pageReminder = Find<Grid>("PageReminder");
            _pageStyle = Find<Grid>("PageStyle");
            _pageLook = Find<Grid>("PageLook");
            _pageOther = Find<Grid>("PageOther");

            _modeFullscreen = Find<RadioButton>("ModeFullscreen");
            _modePopup = Find<RadioButton>("ModePopup");
            _styleGentle = Find<RadioButton>("StyleGentle");
            _styleNormal = Find<RadioButton>("StyleNormal");
            _styleStrict = Find<RadioButton>("StyleStrict");
            _bgColorMode = Find<RadioButton>("BgColorMode");
            _bgImageMode = Find<RadioButton>("BgImageMode");

            _messagesPanel = Find<StackPanel>("MessagesPanel");
            _swatchesPanel = Find<WrapPanel>("SwatchesPanel");
            _txtMessageHint = Find<TextBlock>("TxtMessageHint");
            _txtHexHint = Find<TextBlock>("TxtHexHint");
            _txtOpacityValue = Find<TextBlock>("TxtOpacityValue");
            _txtPreviewMode = Find<TextBlock>("TxtPreviewMode");
            _txtSummaryMode = Find<TextBlock>("TxtSummaryMode");
            _txtSummaryStyle = Find<TextBlock>("TxtSummaryStyle");
            _txtSummaryBg = Find<TextBlock>("TxtSummaryBg");
            _txtSummaryOpacity = Find<TextBlock>("TxtSummaryOpacity");
            _txtStartupStatus = Find<TextBlock>("TxtStartupStatus");
            _txtDataPath = Find<TextBlock>("TxtDataPath");
            _txtAboutVersion = Find<TextBlock>("TxtAboutVersion");
            _txtAboutAuthor = Find<TextBlock>("TxtAboutAuthor");
            _txtSideVersion = Find<TextBlock>("TxtSideVersion");
            _txtHex = Find<TextBox>("TxtHex");
            _txtImagePath = Find<TextBox>("TxtImagePath");
            _sliderOpacity = Find<Slider>("SliderOpacity");
            _colorPanel = Find<Border>("ColorPanel");
            _imagePanel = Find<Border>("ImagePanel");
            _imageThumbCard = Find<Border>("ImageThumbCard");
            _imgThumb = Find<Image>("ImgBgThumb");
            _chkSound = Find<CheckBox>("ChkSound");
            _chkLog = Find<CheckBox>("ChkLog");
            _chkAutoStart = Find<CheckBox>("ChkAutoStart");
            _sliderDelay = Find<Slider>("SliderDelay");
            _txtDelayValue = Find<TextBlock>("TxtDelayValue");
            _txtThemeHint = Find<TextBlock>("TxtThemeHint");
            _themeSwatchesPanel = Find<WrapPanel>("ThemeSwatchesPanel");
            _btnOpenGitHub = Find<Button>("BtnOpenGitHub");
            _customMessageCard = Find<Border>("CustomMessageCard");
            _txtCustomMessage = Find<TextBox>("TxtCustomMessage");
            _txtCustomMessageTitle = Find<TextBlock>("TxtCustomMessageTitle");
            _txtCustomMessageCount = Find<TextBlock>("TxtCustomMessageCount");

            _previewFullscreen = Find<Viewbox>("PreviewFullscreen");
            _previewPopup = Find<Viewbox>("PreviewPopup");
            _miniStage = Find<Grid>("MiniStage");
            _miniBgImage = Find<Image>("MiniBgImage");
            _miniScrim = Find<Rectangle>("MiniScrim");
            _miniGlow = Find<Ellipse>("MiniGlow");
            _miniCountPill = Find<Border>("MiniCountPill");
            _miniCountText = Find<TextBlock>("MiniCountText");
            _miniAccentPill = Find<Border>("MiniAccentPill");
            _miniAccentDot = Find<Ellipse>("MiniAccentDot");
            _miniKicker = Find<TextBlock>("MiniKicker");
            _miniTitle = Find<TextBlock>("MiniTitle");
            _miniMessage = Find<TextBlock>("MiniMessage");
            _miniPopupBand = Find<Border>("MiniPopupBand");
            _miniPopupKicker = Find<TextBlock>("MiniPopupKicker");
            _miniPopupTitle = Find<TextBlock>("MiniPopupTitle");
            _miniPopupMessage = Find<TextBlock>("MiniPopupMessage");
            _miniPopupButton = Find<Border>("MiniPopupButton");

            _unsavedOverlay = Find<Grid>("UnsavedOverlay");

            _txtAboutVersion.Text = "版本 " + AppInfo.ProductVersion + " · 发布日期 " + AppInfo.ReleaseDate;
            _txtAboutAuthor.Text = "作者：" + AppInfo.Author;
            _txtSideVersion.Text = "v" + AppInfo.ProductVersion + " · 独立设置程序";
            _txtDataPath.Text = ConfigPaths.Root;
            _txtDataPath.ToolTip = ConfigPaths.Root;
        }

        private void BuildSwatches()
        {
            string[] colors = new string[]
            {
                "#0B1020", "#111827", "#1E1B4B", "#0F172A",
                "#052E2B", "#2A1215", "#1C1917", "#0C4A6E"
            };
            Style swatchStyle = (Style)_window.FindResource("ColorSwatch");
            for (int i = 0; i < colors.Length; i++)
            {
                RadioButton swatch = new RadioButton();
                swatch.Style = swatchStyle;
                swatch.GroupName = "BackgroundColor";
                swatch.Tag = colors[i];
                swatch.Background = UiTheme.Brush(colors[i], Colors.Black);
                swatch.ToolTip = colors[i];
                swatch.Checked += OnSwatchChecked;
                _swatches.Add(swatch);
                _swatchesPanel.Children.Add(swatch);
            }
        }

        private void BuildThemeSwatches()
        {
            string[] colors = new string[]
            {
                "#2563EB", "#3B82F6", "#0EA5E9", "#0D9488",
                "#4F46E5", "#7C3AED", "#DB2777", "#059669"
            };
            Style swatchStyle = (Style)_window.FindResource("ColorSwatch");
            for (int i = 0; i < colors.Length; i++)
            {
                RadioButton swatch = new RadioButton();
                swatch.Style = swatchStyle;
                swatch.GroupName = "ThemeColor";
                swatch.Tag = colors[i];
                swatch.Background = UiTheme.Brush(colors[i], Colors.Blue);
                swatch.ToolTip = colors[i];
                swatch.Checked += OnThemeSwatchChecked;
                _themeSwatches.Add(swatch);
                _themeSwatchesPanel.Children.Add(swatch);
            }
        }

        private void OnThemeSwatchChecked(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            RadioButton rb = sender as RadioButton;
            if (rb == null) return;
            string hex = rb.Tag as string;
            if (string.IsNullOrEmpty(hex)) return;
            ApplyThemeChoice(hex);
        }

        private void ApplyThemeChoice(string hex)
        {
            _config.ThemeColor = hex;
            UpdateThemeUi();
            ThemeManager.Apply(_window, _config.ThemeColor);
            UpdatePreview();
            MarkDirty();
        }

        private void UpdateThemeUi()
        {
            string hex = string.IsNullOrEmpty(_config.ThemeColor) ? "#2563EB" : _config.ThemeColor.ToUpperInvariant();
            _txtThemeHint.Text = hex + " · 点击色块即时预览";
            bool previous = _loading;
            _loading = true;
            try
            {
                for (int i = 0; i < _themeSwatches.Count; i++)
                {
                    _themeSwatches[i].IsChecked = string.Equals((string)_themeSwatches[i].Tag, hex, StringComparison.OrdinalIgnoreCase);
                }
            }
            finally
            {
                _loading = previous;
            }
            UpdateCustomMessageUi();
        }

        private void PickThemeColor()
        {
            using (WinForms.ColorDialog dialog = new WinForms.ColorDialog())
            {
                dialog.FullOpen = true;
                Color current = UiTheme.ParseColor(_config.ThemeColor, Color.FromRgb(0x25, 0x63, 0xEB));
                dialog.Color = System.Drawing.Color.FromArgb(current.R, current.G, current.B);
                if (dialog.ShowDialog() == WinForms.DialogResult.OK)
                {
                    Color picked = Color.FromRgb(dialog.Color.R, dialog.Color.G, dialog.Color.B);
                    ApplyThemeChoice(UiTheme.ToHex(picked));
                }
            }
        }

        private void OnAutoStartChanged(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            _config.AutoStartEnabled = _chkAutoStart.IsChecked == true;
            UpdateStartupStatus();
            MarkDirty();
        }

        private void OnDelayChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_loading) return;
            int seconds = (int)Math.Round(_sliderDelay.Value);
            _config.StartupDelaySeconds = seconds;
            _txtDelayValue.Text = seconds == 0 ? "0 秒（立即）" : seconds.ToString(CultureInfo.InvariantCulture) + " 秒";
            MarkDirty();
        }

        private void WireEvents()
        {
            _headerBar.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    _window.DragMove();
                }
            };
            _brandPanel.MouseLeftButtonDown += delegate(object sender, MouseButtonEventArgs e)
            {
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    _window.DragMove();
                }
            };

            _btnClose.Click += delegate { TryClose(); };
            _btnCancel.Click += delegate { TryClose(); };
            _btnSave.Click += delegate { SaveConfig(); };
            _btnReset.Click += delegate { ResetToDefaults(); };
            _btnPreviewBottom.Click += delegate { PreviewReminder(); };
            _btnPickColor.Click += delegate { PickColor(); };
            _btnBrowseImage.Click += delegate { BrowseImage(); };
            _btnClearImage.Click += delegate { ClearImage(); };
            _btnOpenData.Click += delegate { OpenDataFolder(); };
            _btnPickThemeColor.Click += delegate { PickThemeColor(); };
            if (!string.IsNullOrEmpty(AppInfo.GitHubUrl))
            {
                _btnOpenGitHub.Visibility = Visibility.Visible;
                _btnOpenGitHub.Click += delegate { OpenGitHubRepository(); };
            }

            _navReminder.Checked += delegate { ShowSection(0); };
            _navStyle.Checked += delegate { ShowSection(1); };
            _navLook.Checked += delegate { ShowSection(2); };
            _navOther.Checked += delegate { ShowSection(3); };

            _modeFullscreen.Checked += OnModeChecked;
            _modePopup.Checked += OnModeChecked;
            _styleGentle.Checked += OnStyleChecked;
            _styleNormal.Checked += OnStyleChecked;
            _styleStrict.Checked += OnStyleChecked;
            _bgColorMode.Checked += OnBackgroundModeChecked;
            _bgImageMode.Checked += OnBackgroundModeChecked;

            _txtHex.LostFocus += delegate { CommitHex(); };
            _txtHex.KeyDown += delegate(object sender, KeyEventArgs e)
            {
                if (e.Key == Key.Enter)
                {
                    CommitHex();
                    e.Handled = true;
                }
            };
            _sliderOpacity.ValueChanged += OnOpacityChanged;
            _sliderDelay.ValueChanged += OnDelayChanged;
            _chkAutoStart.Checked += OnAutoStartChanged;
            _chkAutoStart.Unchecked += OnAutoStartChanged;
            _chkSound.Checked += OnSoundChanged;
            _chkSound.Unchecked += OnSoundChanged;
            _chkLog.Checked += OnLogChanged;
            _chkLog.Unchecked += OnLogChanged;
            _txtCustomMessage.TextChanged += OnCustomMessageTextChanged;

            _btnUnsavedSave.Click += delegate { SaveAndClose(); };
            _btnUnsavedDiscard.Click += delegate
            {
                _closeConfirmed = true;
                _window.Close();
            };
            _btnUnsavedCancel.Click += delegate { _unsavedOverlay.Visibility = Visibility.Collapsed; };

            _window.KeyDown += OnKeyDown;
            _window.Closing += OnClosing;
        }

        private void ApplyConfig()
        {
            _config.Normalize();
            _modeFullscreen.IsChecked = _config.Mode == ReminderMode.Fullscreen;
            _modePopup.IsChecked = _config.Mode == ReminderMode.Popup;
            _styleGentle.IsChecked = _config.Style == ReminderStyle.Gentle;
            _styleNormal.IsChecked = _config.Style == ReminderStyle.Normal;
            _styleStrict.IsChecked = _config.Style == ReminderStyle.Strict;
            _bgColorMode.IsChecked = _config.BackgroundMode == BackgroundMode.Color;
            _bgImageMode.IsChecked = _config.BackgroundMode == BackgroundMode.Image;

            RebuildMessages();
            _txtCustomMessage.Text = _config.CustomMessage;
            UpdateCustomMessageUi();

            _txtHex.Text = _config.BackgroundColor;
            _txtHexHint.Text = _config.BackgroundColor;
            _txtHex.BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0));
            _txtImagePath.Text = _config.BackgroundImage;
            _txtImagePath.ToolTip = _config.BackgroundImage;
            _sliderOpacity.Value = Math.Round(_config.OverlayOpacity * 100.0);
            _txtOpacityValue.Text = ((int)Math.Round(_config.OverlayOpacity * 100.0)).ToString(CultureInfo.InvariantCulture) + "%";
            _chkSound.IsChecked = _config.SoundEnabled;
            _chkLog.IsChecked = _config.LogEnabled;
            bool autoRunning = TaskHelper.Exists();
            _config.AutoStartEnabled = autoRunning;
            _chkAutoStart.IsChecked = autoRunning;
            _sliderDelay.Value = Math.Max(0, Math.Min(60, _config.StartupDelaySeconds));
            _txtDelayValue.Text = _config.StartupDelaySeconds == 0
                ? "0 秒（立即）"
                : _config.StartupDelaySeconds.ToString(CultureInfo.InvariantCulture) + " 秒";
            UpdateThemeUi();

            SelectSwatch(_config.BackgroundColor);
            UpdateStartupStatus();
        }

        private void UpdateStartupStatus()
        {
            if (_chkAutoStart.IsChecked == true)
            {
                _txtStartupStatus.Text = "已开启 · 保存后登录即自动检测";
                _txtStartupStatus.Foreground = new SolidColorBrush(Color.FromRgb(0x16, 0xA3, 0x4A));
            }
            else
            {
                _txtStartupStatus.Text = "已关闭 · 不会自动检测，仍可手动预览提醒";
                _txtStartupStatus.Foreground = new SolidColorBrush(Color.FromRgb(0xD9, 0x77, 0x06));
            }
        }

        private void RebuildMessages()
        {
            _messagesPanel.Children.Clear();
            StyleInfo info = ReminderCatalog.Get(_config.Style);
            Color accent = UiTheme.ParseColor(_config.ThemeColor, Color.FromRgb(0x25, 0x63, 0xEB));
            Style messageStyle = (Style)_window.FindResource("MessageRadio");
            int selected = _config.MessageIndex;
            if (selected < 0 || selected >= info.Messages.Length)
            {
                selected = 0;
                _config.MessageIndex = 0;
            }

            for (int i = 0; i < info.Messages.Length; i++)
            {
                RadioButton item = new RadioButton();
                item.Style = messageStyle;
                item.GroupName = "Messages";
                item.Tag = i;
                item.BorderBrush = UiTheme.Brush(accent);
                item.Background = UiTheme.Brush(Color.FromArgb(0x08, accent.R, accent.G, accent.B));
                item.Margin = new Thickness(0, 0, 0, 10);
                item.Content = BuildMessageContent(i, ReminderCatalog.FormatMessage(info.Messages[i], 2), accent);
                item.Checked += OnMessageChecked;
                _messagesPanel.Children.Add(item);
                if (!_config.UseCustomMessage && i == selected)
                {
                    bool previous = _loading;
                    _loading = true;
                    item.IsChecked = true;
                    _loading = previous;
                }
            }
            _txtMessageHint.Text = _config.UseCustomMessage
                ? "自定义已启用"
                : "共 " + info.Messages.Length.ToString(CultureInfo.InvariantCulture) + " 条";
        }

        private FrameworkElement BuildMessageContent(int index, string message, Color accent)
        {
            Grid grid = new Grid();
            ColumnDefinition badgeColumn = new ColumnDefinition();
            badgeColumn.Width = new GridLength(30);
            grid.ColumnDefinitions.Add(badgeColumn);
            ColumnDefinition textColumn = new ColumnDefinition();
            textColumn.Width = new GridLength(1, GridUnitType.Star);
            grid.ColumnDefinitions.Add(textColumn);

            Border badge = new Border();
            badge.Width = 26;
            badge.Height = 26;
            badge.CornerRadius = new CornerRadius(8);
            badge.Background = UiTheme.Brush(Color.FromArgb(0x18, accent.R, accent.G, accent.B));
            badge.VerticalAlignment = VerticalAlignment.Top;
            TextBlock number = new TextBlock();
            number.Text = (index + 1).ToString("00", CultureInfo.InvariantCulture);
            number.FontSize = 10;
            number.FontWeight = FontWeights.SemiBold;
            number.Foreground = UiTheme.Brush(accent);
            number.HorizontalAlignment = HorizontalAlignment.Center;
            number.VerticalAlignment = VerticalAlignment.Center;
            badge.Child = number;
            Grid.SetColumn(badge, 0);
            grid.Children.Add(badge);

            StackPanel texts = new StackPanel();
            texts.Margin = new Thickness(10, 0, 0, 0);
            TextBlock caption = new TextBlock();
            caption.Text = "文案 " + (index + 1).ToString(CultureInfo.InvariantCulture);
            caption.FontSize = 10;
            caption.Foreground = new SolidColorBrush(Color.FromRgb(0x94, 0xA3, 0xB8));
            caption.Margin = new Thickness(0, 0, 0, 4);
            texts.Children.Add(caption);

            TextBlock body = new TextBlock();
            body.Text = message;
            body.FontSize = 12;
            body.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55));
            body.TextWrapping = TextWrapping.Wrap;
            body.LineHeight = 20;
            texts.Children.Add(body);

            Grid.SetColumn(texts, 1);
            grid.Children.Add(texts);
            return grid;
        }

        internal void SelectSection(int index)
        {
            ShowSection(index);
            if (index == 3 || (index == 1 && _config.UseCustomMessage))
            {
                _window.UpdateLayout();
                ScrollViewer scroll = _window.FindName("ContentScroll") as ScrollViewer;
                if (scroll != null)
                {
                    scroll.ScrollToEnd();
                }
            }
        }

        internal void SaveScreenshot(string path)
        {
            _window.UpdateLayout();
            int width = (int)Math.Ceiling(_window.ActualWidth);
            int height = (int)Math.Ceiling(_window.ActualHeight);
            if (width <= 0 || height <= 0)
            {
                throw new InvalidOperationException("窗口尚未完成布局，无法截图");
            }
            RenderTargetBitmap bitmap = new RenderTargetBitmap(width, height, 96.0, 96.0, PixelFormats.Pbgra32);
            bitmap.Render(_window);
            PngBitmapEncoder encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (FileStream stream = File.Create(path))
            {
                encoder.Save(stream);
            }
        }

        private void ShowSection(int index)
        {            if (_loading && index != 0)
            {
                return;
            }
            _section = index;
            _pageReminder.Visibility = index == 0 ? Visibility.Visible : Visibility.Collapsed;
            _pageStyle.Visibility = index == 1 ? Visibility.Visible : Visibility.Collapsed;
            _pageLook.Visibility = index == 2 ? Visibility.Visible : Visibility.Collapsed;
            _pageOther.Visibility = index == 3 ? Visibility.Visible : Visibility.Collapsed;

            string[] titles = { "提醒方式", "风格与文案", "全屏外观", "其他与关于" };
            string[] subs =
            {
                "选择全屏沉浸提醒，或轻量弹窗提醒。",
                "挑选提醒的语气，并选择要显示的文案。",
                "设置全屏提醒的背景、遮罩与氛围。",
                "声音、日志、启动状态与版本信息。"
            };
            if (index < 0 || index >= titles.Length)
            {
                index = 0;
            }
            _txtPageTitle.Text = titles[index];
            _txtPageSub.Text = subs[index];

            RadioButton[] navs = { _navReminder, _navStyle, _navLook, _navOther };
            bool previous = _loading;
            _loading = true;
            for (int i = 0; i < navs.Length; i++)
            {
                navs[i].IsChecked = i == index;
            }
            _loading = previous;
        }

        private void OnModeChecked(object sender, RoutedEventArgs e)
        {
            if (_loading)
            {
                return;
            }
            RadioButton radio = sender as RadioButton;
            if (radio == null)
            {
                return;
            }
            string tag = radio.Tag as string;
            _config.Mode = string.Equals(tag, "Popup", StringComparison.OrdinalIgnoreCase)
                ? ReminderMode.Popup
                : ReminderMode.Fullscreen;
            MarkDirty();
            UpdatePreview();
        }

        private void OnStyleChecked(object sender, RoutedEventArgs e)
        {
            if (_loading)
            {
                return;
            }
            RadioButton radio = sender as RadioButton;
            if (radio == null)
            {
                return;
            }
            string tag = radio.Tag as string;
            if (string.Equals(tag, "Gentle", StringComparison.OrdinalIgnoreCase))
            {
                _config.Style = ReminderStyle.Gentle;
            }
            else if (string.Equals(tag, "Strict", StringComparison.OrdinalIgnoreCase))
            {
                _config.Style = ReminderStyle.Strict;
            }
            else
            {
                _config.Style = ReminderStyle.Normal;
            }
            _config.MessageIndex = 0;
            bool previous = _loading;
            _loading = true;
            RebuildMessages();
            UpdateCustomMessageUi();
            _loading = previous;
            MarkDirty();
            UpdatePreview();
        }

        private void OnMessageChecked(object sender, RoutedEventArgs e)
        {
            if (_loading)
            {
                return;
            }
            RadioButton radio = sender as RadioButton;
            if (radio == null || !(radio.Tag is int))
            {
                return;
            }
            _config.MessageIndex = (int)radio.Tag;
            _config.UseCustomMessage = false;
            UpdateCustomMessageUi();
            MarkDirty();
            UpdatePreview();
        }

        private void OnCustomMessageTextChanged(object sender, TextChangedEventArgs e)
        {
            if (_txtCustomMessage == null || _config == null)
            {
                return;
            }
            string text = _txtCustomMessage.Text ?? "";
            _config.CustomMessage = text;
            if (_loading)
            {
                UpdateCustomMessageUi();
                return;
            }

            bool useCustom = !string.IsNullOrWhiteSpace(text);
            _config.UseCustomMessage = useCustom;
            bool previous = _loading;
            _loading = true;
            try
            {
                foreach (RadioButton item in _messagesPanel.Children)
                {
                    item.IsChecked = !useCustom && item.Tag is int && (int)item.Tag == _config.MessageIndex;
                }
            }
            finally
            {
                _loading = previous;
            }
            UpdateCustomMessageUi();
            MarkDirty();
            UpdatePreview();
        }

        private void UpdateCustomMessageUi()
        {
            if (_customMessageCard == null || _txtCustomMessageTitle == null)
            {
                return;
            }
            bool active = _config.UseCustomMessage && !string.IsNullOrWhiteSpace(_config.CustomMessage);
            Color accent = UiTheme.ParseColor(_config.ThemeColor, Color.FromRgb(0x25, 0x63, 0xEB));
            string text = _txtCustomMessage == null ? "" : (_txtCustomMessage.Text ?? "");
            _txtCustomMessageCount.Text = text.Length.ToString(CultureInfo.InvariantCulture) + " / " +
                AppConfig.MaxCustomMessageLength.ToString(CultureInfo.InvariantCulture);
            if (active)
            {
                _customMessageCard.BorderBrush = new SolidColorBrush(accent);
                _customMessageCard.Background = new SolidColorBrush(Color.FromArgb(0x0D, accent.R, accent.G, accent.B));
                _txtCustomMessageTitle.Foreground = new SolidColorBrush(accent);
                _txtCustomMessageCount.Foreground = new SolidColorBrush(accent);
                _txtMessageHint.Text = "自定义已启用";
            }
            else
            {
                _customMessageCard.BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0));
                _customMessageCard.Background = Brushes.White;
                _txtCustomMessageTitle.Foreground = new SolidColorBrush(Color.FromRgb(0x33, 0x41, 0x55));
                _txtCustomMessageCount.Foreground = new SolidColorBrush(Color.FromRgb(0x94, 0xA3, 0xB8));
                int count = ReminderCatalog.Get(_config.Style).Messages.Length;
                _txtMessageHint.Text = "共 " + count.ToString(CultureInfo.InvariantCulture) + " 条";
            }
        }

        private void OnBackgroundModeChecked(object sender, RoutedEventArgs e)
        {
            if (_loading)
            {
                return;
            }
            RadioButton radio = sender as RadioButton;
            if (radio == null)
            {
                return;
            }
            string tag = radio.Tag as string;
            _config.BackgroundMode = string.Equals(tag, "Image", StringComparison.OrdinalIgnoreCase)
                ? BackgroundMode.Image
                : BackgroundMode.Color;
            UpdateBackgroundPanels();
            MarkDirty();
            UpdatePreview();
        }

        private void OnSwatchChecked(object sender, RoutedEventArgs e)
        {
            if (_loading)
            {
                return;
            }
            RadioButton radio = sender as RadioButton;
            if (radio == null)
            {
                return;
            }
            string hex = radio.Tag as string;
            if (string.IsNullOrEmpty(hex))
            {
                return;
            }
            _config.BackgroundColor = hex;
            _config.BackgroundMode = BackgroundMode.Color;
            _txtHex.Text = hex;
            _txtHexHint.Text = hex;
            _txtHex.BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0));
            bool previous = _loading;
            _loading = true;
            _bgColorMode.IsChecked = true;
            _loading = previous;
            UpdateBackgroundPanels();
            MarkDirty();
            UpdatePreview();
        }

        private void OnOpacityChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
        {
            if (_loading)
            {
                return;
            }
            _config.OverlayOpacity = _sliderOpacity.Value / 100.0;
            _txtOpacityValue.Text = ((int)Math.Round(_sliderOpacity.Value)).ToString(CultureInfo.InvariantCulture) + "%";
            MarkDirty();
            UpdatePreview();
        }

        private void OnSoundChanged(object sender, RoutedEventArgs e)
        {
            if (_loading)
            {
                return;
            }
            _config.SoundEnabled = _chkSound.IsChecked == true;
            MarkDirty();
        }

        private void OnLogChanged(object sender, RoutedEventArgs e)
        {
            if (_loading)
            {
                return;
            }
            _config.LogEnabled = _chkLog.IsChecked == true;
            MarkDirty();
        }

        private void SelectSwatch(string hex)
        {
            bool previous = _loading;
            _loading = true;
            for (int i = 0; i < _swatches.Count; i++)
            {
                string tag = _swatches[i].Tag as string;
                _swatches[i].IsChecked = tag != null &&
                    string.Equals(tag, hex, StringComparison.OrdinalIgnoreCase);
            }
            _loading = previous;
        }

        private void CommitHex()
        {
            Color color;
            if (UiTheme.TryParseColor(_txtHex.Text, out color))
            {
                string hex = UiTheme.ToHex(color);
                _config.BackgroundColor = hex;
                _config.BackgroundMode = BackgroundMode.Color;
                _txtHex.Text = hex;
                _txtHexHint.Text = hex;
                _txtHex.BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0));
                bool previous = _loading;
                _loading = true;
                _bgColorMode.IsChecked = true;
                _loading = previous;
                SelectSwatch(hex);
                UpdateBackgroundPanels();
                MarkDirty();
                UpdatePreview();
            }
            else
            {
                _txtHex.Text = _config.BackgroundColor;
                _txtHex.BorderBrush = new SolidColorBrush(Color.FromRgb(0xF8, 0x71, 0x71));
                SetStatus("颜色格式应为 #RRGGBB", Color.FromRgb(0xEF, 0x44, 0x44));
            }
        }

        private void PickColor()
        {
            using (WinForms.ColorDialog dialog = new WinForms.ColorDialog())
            {
                dialog.FullOpen = true;
                Color current = UiTheme.ParseColor(_config.BackgroundColor, Color.FromRgb(0x0B, 0x10, 0x20));
                dialog.Color = System.Drawing.Color.FromArgb(current.R, current.G, current.B);
                if (dialog.ShowDialog() != WinForms.DialogResult.OK)
                {
                    return;
                }
                Color picked = Color.FromRgb(dialog.Color.R, dialog.Color.G, dialog.Color.B);
                string hex = UiTheme.ToHex(picked);
                _config.BackgroundColor = hex;
                _config.BackgroundMode = BackgroundMode.Color;
                _txtHex.Text = hex;
                _txtHexHint.Text = hex;
                _txtHex.BorderBrush = new SolidColorBrush(Color.FromRgb(0xE2, 0xE8, 0xF0));
                bool previous = _loading;
                _loading = true;
                _bgColorMode.IsChecked = true;
                _loading = previous;
                SelectSwatch(hex);
                UpdateBackgroundPanels();
                MarkDirty();
                UpdatePreview();
            }
        }

        private void BrowseImage()
        {
            Microsoft.Win32.OpenFileDialog dialog = new Microsoft.Win32.OpenFileDialog();
            dialog.Title = "选择全屏提醒背景图片";
            dialog.Filter = "图片文件|*.png;*.jpg;*.jpeg;*.bmp;*.gif|所有文件|*.*";
            if (dialog.ShowDialog(_window) != true)
            {
                return;
            }
            _config.BackgroundImage = dialog.FileName;
            _config.BackgroundMode = BackgroundMode.Image;
            _txtImagePath.Text = _config.BackgroundImage;
            _txtImagePath.ToolTip = _config.BackgroundImage;
            bool previous = _loading;
            _loading = true;
            _bgImageMode.IsChecked = true;
            _loading = previous;
            UpdateBackgroundPanels();
            MarkDirty();
            UpdatePreview();
        }

        private void ClearImage()
        {
            _config.BackgroundImage = "";
            _config.BackgroundMode = BackgroundMode.Color;
            _txtImagePath.Text = "";
            bool previous = _loading;
            _loading = true;
            _bgColorMode.IsChecked = true;
            _loading = previous;
            UpdateBackgroundPanels();
            SelectSwatch(_config.BackgroundColor);
            MarkDirty();
            UpdatePreview();
        }

        private void UpdateBackgroundPanels()
        {
            bool colorMode = _config.BackgroundMode == BackgroundMode.Color;
            _colorPanel.Visibility = colorMode ? Visibility.Visible : Visibility.Collapsed;
            _imagePanel.Visibility = colorMode ? Visibility.Collapsed : Visibility.Visible;
            _txtHexHint.Text = _config.BackgroundColor;
            _txtImagePath.Text = _config.BackgroundImage;
            _txtImagePath.ToolTip = _config.BackgroundImage;

            if (!colorMode && !string.IsNullOrEmpty(_config.BackgroundImage))
            {
                ImageSource image = LoadImage(_config.BackgroundImage);
                _imgThumb.Source = image;
                _imageThumbCard.Visibility = image == null ? Visibility.Collapsed : Visibility.Visible;
            }
            else
            {
                _imgThumb.Source = null;
                _imageThumbCard.Visibility = Visibility.Collapsed;
            }
        }

        private void UpdatePreview()
        {
            StyleInfo info = ReminderCatalog.Get(_config.Style);
            Color accent = UiTheme.ParseColor(_config.ThemeColor, Color.FromRgb(0x25, 0x63, 0xEB));
            int count = 2;
            string message = ReminderCatalog.ResolveMessage(_config, count);

            Color background = UiTheme.ParseColor(_config.BackgroundColor, Color.FromRgb(0x0B, 0x10, 0x20));
            _miniStage.Background = UiTheme.Brush(background);
            ImageSource image = null;
            if (_config.BackgroundMode == BackgroundMode.Image)
            {
                image = LoadImage(_config.BackgroundImage);
            }
            _miniBgImage.Source = image;
            _miniBgImage.Visibility = image == null ? Visibility.Collapsed : Visibility.Visible;

            byte scrimAlpha = (byte)Math.Round(Math.Max(0.0, Math.Min(1.0, _config.OverlayOpacity)) * 255.0);
            _miniScrim.Fill = new SolidColorBrush(Color.FromArgb(scrimAlpha, 0, 0, 0));
            _miniGlow.Fill = new SolidColorBrush(Color.FromArgb(0x28, accent.R, accent.G, accent.B));
            _miniAccentPill.Background = new SolidColorBrush(Color.FromArgb(0x22, accent.R, accent.G, accent.B));
            _miniAccentDot.Fill = UiTheme.Brush(accent);
            _miniKicker.Text = info.Kicker;
            _miniKicker.Foreground = UiTheme.Brush(accent);
            _miniTitle.Text = info.Title;
            _miniMessage.Text = message;
            _miniCountText.Text = "连续 " + count.ToString(CultureInfo.InvariantCulture) + " 次异常关机";
            _miniCountPill.BorderBrush = new SolidColorBrush(Color.FromArgb(0x55, accent.R, accent.G, accent.B));

            _miniPopupBand.Background = UiTheme.Gradient(accent, UiTheme.Darken(accent, 0.18), 90.0);
            _miniPopupButton.Background = UiTheme.Brush(accent);
            _miniPopupKicker.Text = info.Kicker;
            _miniPopupKicker.Foreground = new SolidColorBrush(Color.FromArgb(0xE6, 0xFF, 0xFF, 0xFF));
            _miniPopupTitle.Text = info.Title;
            _miniPopupMessage.Text = message;

            bool fullscreen = _config.Mode == ReminderMode.Fullscreen;
            _previewFullscreen.Visibility = fullscreen ? Visibility.Visible : Visibility.Collapsed;
            _previewPopup.Visibility = fullscreen ? Visibility.Collapsed : Visibility.Visible;
            _txtPreviewMode.Text = ReminderCatalog.ModeName(_config.Mode) + " · " + info.Name;
            _txtSummaryMode.Text = ReminderCatalog.ModeName(_config.Mode);
            _txtSummaryStyle.Text = _config.UseCustomMessage
                ? info.Name + " · 自定义文案"
                : info.Name + " · 第 " + (_config.MessageIndex + 1).ToString(CultureInfo.InvariantCulture) + " 条";
            _btnPreviewBottom.Content = "预览" + ReminderCatalog.ModeName(_config.Mode) + "效果";
            _txtSummaryOpacity.Text = ((int)Math.Round(_config.OverlayOpacity * 100.0)).ToString(CultureInfo.InvariantCulture) + "%";

            if (_config.BackgroundMode == BackgroundMode.Image)
            {
                string name = string.IsNullOrEmpty(_config.BackgroundImage)
                    ? "图片（未选择）"
                    : Path.GetFileName(_config.BackgroundImage);
                _txtSummaryBg.Text = "图片 · " + name;
            }
            else
            {
                _txtSummaryBg.Text = "纯色 · " + _config.BackgroundColor;
            }
        }

        private ImageSource LoadImage(string path)
        {
            if (string.IsNullOrEmpty(path))
            {
                return null;
            }
            try
            {
                if (!File.Exists(path))
                {
                    return null;
                }
                BitmapImage image = new BitmapImage();
                image.BeginInit();
                image.CacheOption = BitmapCacheOption.OnLoad;
                image.UriSource = new Uri(path, UriKind.Absolute);
                image.DecodePixelWidth = 900;
                image.EndInit();
                image.Freeze();
                return image;
            }
            catch
            {
                return null;
            }
        }

        private void MarkDirty()
        {
            if (_loading)
            {
                return;
            }
            _dirty = true;
            _btnSave.IsEnabled = true;
            SetStatus("有未保存的修改", Color.FromRgb(0xF5, 0x9E, 0x0B));
        }

        private void UpdateDirtyState()
        {
            _btnSave.IsEnabled = _dirty;
            if (_dirty)
            {
                SetStatus("有未保存的修改", Color.FromRgb(0xF5, 0x9E, 0x0B));
            }
            else
            {
                SetStatus("所有设置已保存", Color.FromRgb(0x16, 0xA3, 0x4A));
            }
        }

        private void SetStatus(string text, Color color)
        {
            _txtStatus.Text = text;
            _statusDot.Fill = UiTheme.Brush(color);
        }

        private void SaveConfig()
        {
            try
            {
                bool taskRunning = TaskHelper.Exists();
                if (_config.AutoStartEnabled != taskRunning)
                {
                    string taskError;
                    if (!TaskHelper.SetEnabled(_config.AutoStartEnabled, out taskError))
                    {
                        SetStatus("开机自动检测设置失败", Color.FromRgb(0xEF, 0x44, 0x44));
                        MessageBox.Show("无法更新开机自动检测：\n" + taskError, "关机守夜人",
                            MessageBoxButton.OK, MessageBoxImage.Warning);
                        return;
                    }
                }
                if (_config.BackgroundMode == BackgroundMode.Image &&
                    !string.IsNullOrEmpty(_config.BackgroundImage))
                {
                    _config.BackgroundImage = StoreBackgroundImage(_config.BackgroundImage);
                }
                if (string.Equals(_configPath, ConfigPaths.ConfigFile, StringComparison.OrdinalIgnoreCase))
                {
                    ConfigPaths.EnsureRoot();
                }
                _config.Save(_configPath);
                _saved = _config.Clone();
                _dirty = false;
                _txtImagePath.Text = _config.BackgroundImage;
                _txtImagePath.ToolTip = _config.BackgroundImage;
                UpdateBackgroundPanels();
                UpdateDirtyState();
                SetStatus("设置已保存，下次提醒生效", Color.FromRgb(0x16, 0xA3, 0x4A));
            }
            catch (Exception ex)
            {
                SetStatus("保存失败：" + ex.Message, Color.FromRgb(0xEF, 0x44, 0x44));
                MessageBox.Show("无法保存设置：\n" + ex.Message, "关机守夜人",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private string StoreBackgroundImage(string source)
        {
            string full = Path.GetFullPath(source);
            string folder = Path.GetFullPath(ConfigPaths.BackgroundsDir);
            string parent = Path.GetDirectoryName(full);
            if (string.Equals(parent, folder, StringComparison.OrdinalIgnoreCase))
            {
                return full;
            }
            if (!File.Exists(full))
            {
                throw new FileNotFoundException("背景图片不存在", full);
            }

            Directory.CreateDirectory(folder);
            string extension = Path.GetExtension(full);
            if (string.IsNullOrEmpty(extension))
            {
                extension = ".jpg";
            }
            string name = "background_" + DateTime.Now.ToString("yyyyMMdd_HHmmss_fff", CultureInfo.InvariantCulture) + extension;
            string destination = Path.Combine(folder, name);
            File.Copy(full, destination, true);
            return destination;
        }

        private void PreviewReminder()
        {
            string exe = Path.Combine(ConfigPaths.InstallDir, AppInfo.AppExeName);
            if (!File.Exists(exe))
            {
                MessageBox.Show("未找到提醒程序：\n" + exe, "关机守夜人",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                string temp = Path.Combine(Path.GetTempPath(), "ShutdownSentry-preview.ini");
                _config.Save(temp);
                ProcessStartInfo info = new ProcessStartInfo();
                info.FileName = exe;
                info.Arguments = "--preview --config \"" + temp + "\" --count 2";
                info.WorkingDirectory = ConfigPaths.InstallDir;
                info.UseShellExecute = false;
                Process.Start(info);
                SetStatus("已打开预览窗口，按 Esc 关闭", Color.FromRgb(0x63, 0x66, 0xF1));
            }
            catch (Exception ex)
            {
                MessageBox.Show("无法打开预览：\n" + ex.Message, "关机守夜人",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void OpenDataFolder()
        {
            try
            {
                ConfigPaths.EnsureRoot();
                Process.Start("explorer.exe", "\"" + ConfigPaths.Root + "\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show("无法打开目录：\n" + ex.Message, "关机守夜人",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void OpenTaskScheduler()
        {
            try
            {
                Process.Start("taskschd.msc");
            }
            catch (Exception ex)
            {
                MessageBox.Show("无法打开任务计划程序：\n" + ex.Message, "关机守夜人",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void OpenGitHubRepository()
        {
            try
            {
                Process.Start(AppInfo.GitHubUrl);
            }
            catch (Exception ex)
            {
                MessageBox.Show("无法打开 GitHub 仓库：\n" + ex.Message, AppInfo.ProductName,
                    MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void ResetToDefaults()
        {
            _config = new AppConfig();
            _config.Normalize();
            _dirty = true;
            _btnSave.IsEnabled = true;
            bool previous = _loading;
            _loading = true;
            try
            {
                ApplyConfig();
            }
            finally
            {
                _loading = previous;
            }
            UpdateBackgroundPanels();
            UpdatePreview();
            ThemeManager.Apply(_window, _config.ThemeColor);
            SetStatus("已恢复默认值，点击保存生效", Color.FromRgb(0xF5, 0x9E, 0x0B));
        }

        private void TryClose()
        {
            if (_dirty)
            {
                _unsavedOverlay.Visibility = Visibility.Visible;
                return;
            }
            _closeConfirmed = true;
            _window.Close();
        }

        private void SaveAndClose()
        {
            SaveConfig();
            if (!_dirty)
            {
                _closeConfirmed = true;
                _window.Close();
            }
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                if (_unsavedOverlay.Visibility == Visibility.Visible)
                {
                    _unsavedOverlay.Visibility = Visibility.Collapsed;
                }
                else
                {
                    TryClose();
                }
                e.Handled = true;
            }
            else if (e.Key == Key.S && (Keyboard.Modifiers & ModifierKeys.Control) == ModifierKeys.Control)
            {
                SaveConfig();
                e.Handled = true;
            }
        }

        private void OnClosing(object sender, System.ComponentModel.CancelEventArgs e)
        {
            if (!_closeConfirmed && _dirty)
            {
                e.Cancel = true;
                _unsavedOverlay.Visibility = Visibility.Visible;
            }
        }
    }
}
