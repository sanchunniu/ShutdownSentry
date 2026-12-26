using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace ShutdownSentry
{
    internal sealed class ReminderWindow
    {
        private readonly Window _window;
        private readonly AppConfig _config;
        private readonly bool _preview;
        private Rectangle _bgColor;
        private Image _bgImage;
        private Rectangle _scrim;
        private Rectangle _topGlow;
        private TranslateTransform _stageTranslate;
        private StackPanel _heroPanel;
        private Grid _cardsGrid;
        private Ellipse _accentDot;
        private Ellipse _countDot;
        private Border _countPill;
        private TextBlock _txtHeaderSub;
        private TextBlock _txtKicker;
        private TextBlock _txtTitle;
        private TextBlock _txtMessage;
        private TextBlock _txtCount;
        private TextBlock _txtFooterNote;
        private TextBlock _txtTime;
        private Button _btnOk;

        internal ReminderWindow(AppConfig config, int count, DateTime? newest, bool preview)
        {
            _config = config;
            _preview = preview;
            _window = (Window)XamlReader.Parse(ResourceLoader.LoadText("ReminderView.xaml"));
            _window.Title = preview ? "预览 · 关机守夜人" : "关机守夜人";
            _window.WindowStartupLocation = WindowStartupLocation.Manual;
            _window.Left = 0;
            _window.Top = 0;
            _window.Width = SystemParameters.PrimaryScreenWidth;
            _window.Height = SystemParameters.PrimaryScreenHeight;
            _window.Topmost = true;
            _window.ShowInTaskbar = true;

            BindElements();
            ApplyContent(count, newest);
            ApplyStyle();
            ApplyBackground();

            _window.Loaded += OnLoaded;
            _window.KeyDown += OnKeyDown;
            _btnOk.Click += delegate { _window.Close(); };
        }

        internal Window Window
        {
            get { return _window; }
        }

        private void BindElements()
        {
            _bgColor = Find<Rectangle>("BgColor");
            _bgImage = Find<Image>("BgImage");
            _scrim = Find<Rectangle>("Scrim");
            _topGlow = Find<Rectangle>("TopGlow");
            _stageTranslate = Find<TranslateTransform>("StageTranslate");
            _heroPanel = Find<StackPanel>("HeroPanel");
            _cardsGrid = Find<Grid>("CardsGrid");
            _accentDot = Find<Ellipse>("AccentDot");
            _countDot = Find<Ellipse>("CountDot");
            _countPill = Find<Border>("CountPill");
            _txtHeaderSub = Find<TextBlock>("TxtHeaderSub");
            _txtKicker = Find<TextBlock>("TxtKicker");
            _txtTitle = Find<TextBlock>("TxtTitle");
            _txtMessage = Find<TextBlock>("TxtMessage");
            _txtCount = Find<TextBlock>("TxtCount");
            _txtFooterNote = Find<TextBlock>("TxtFooterNote");
            _txtTime = Find<TextBlock>("TxtTime");
            _btnOk = Find<Button>("BtnOk");

            ItemsControl wrong = Find<ItemsControl>("WrongList");
            ItemsControl right = Find<ItemsControl>("RightList");
            wrong.ItemsSource = ReminderCatalog.WrongHabits;
            right.ItemsSource = ReminderCatalog.RightHabits;
        }

        private void ApplyContent(int count, DateTime? newest)
        {
            StyleInfo info = ReminderCatalog.Get(_config.Style);
            _txtKicker.Text = info.Kicker;
            _txtHeaderSub.Text = "需要关注 · 检测到连续异常关机";
            _txtTitle.Text = info.Title;
            _txtMessage.Text = ReminderCatalog.GetMessage(_config.Style, _config.MessageIndex, count);
            _txtCount.Text = "连续 " + count.ToString() + " 次异常关机";
            _txtTime.Text = newest.HasValue
                ? "最近一次异常关机 · " + newest.Value.ToString("yyyy/MM/dd HH:mm")
                : "本次检测 · 系统启动检查";
            _txtFooterNote.Text = _preview
                ? "预览模式 · 不会记录本次提醒"
                : "同一次异常关机只会提醒一次 · 已记录本次提醒";
        }

        private void ApplyStyle()
        {
            StyleInfo info = ReminderCatalog.Get(_config.Style);
            Color accent = UiTheme.AccentOrDefault(_config.ThemeColor);
            _txtKicker.Foreground = UiTheme.Brush(accent);
            _accentDot.Fill = UiTheme.Brush(accent);
            _countDot.Fill = UiTheme.Brush(accent);
            _countPill.BorderBrush = UiTheme.Brush(UiTheme.WithAlpha(accent, 0x55));
            _btnOk.Background = UiTheme.AccentGradient(_config.ThemeColor);
            _topGlow.Fill = CreateGlow(accent);
        }

        private void ApplyBackground()
        {
            Color color = UiTheme.ParseColor(_config.BackgroundColor, Color.FromRgb(0x0B, 0x10, 0x20));
            _bgColor.Fill = UiTheme.Brush(color);
            _scrim.Opacity = _config.OverlayOpacity;

            if (_config.BackgroundMode == BackgroundMode.Image &&
                !string.IsNullOrEmpty(_config.BackgroundImage) &&
                File.Exists(_config.BackgroundImage))
            {
                try
                {
                    BitmapImage bitmap = new BitmapImage();
                    bitmap.BeginInit();
                    bitmap.CacheOption = BitmapCacheOption.OnLoad;
                    bitmap.UriSource = new Uri(_config.BackgroundImage, UriKind.Absolute);
                    bitmap.EndInit();
                    bitmap.Freeze();
                    _bgImage.Source = bitmap;
                    _bgImage.Visibility = Visibility.Visible;
                }
                catch (Exception ex)
                {
                    Logger.WriteException("加载背景图片失败", ex);
                    _bgImage.Visibility = Visibility.Collapsed;
                }
            }
            else
            {
                _bgImage.Visibility = Visibility.Collapsed;
            }
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            FitToPrimaryScreen();
            AnimateIn();
        }

        private void FitToPrimaryScreen()
        {
            try
            {
                System.Windows.Forms.Screen screen = System.Windows.Forms.Screen.PrimaryScreen;
                if (screen == null)
                {
                    return;
                }
                PresentationSource source = PresentationSource.FromVisual(_window);
                if (source != null && source.CompositionTarget != null)
                {
                    Matrix fromDevice = source.CompositionTarget.TransformFromDevice;
                    Point size = fromDevice.Transform(new Point(screen.Bounds.Width, screen.Bounds.Height));
                    _window.Width = size.X;
                    _window.Height = size.Y;
                }
                _window.Left = 0;
                _window.Top = 0;

                IntPtr handle = new WindowInteropHelper(_window).Handle;
                if (handle != IntPtr.Zero)
                {
                    SetWindowPos(handle, HwndTopmost, 0, 0, screen.Bounds.Width, screen.Bounds.Height, SwpShowWindow);
                }
            }
            catch
            {
            }
        }

        private void AnimateIn()
        {
            _window.Opacity = 0;
            DoubleAnimation fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(240));
            _window.BeginAnimation(Window.OpacityProperty, fade);

            _stageTranslate.Y = 18;
            DoubleAnimation slide = new DoubleAnimation(18, 0, TimeSpan.FromMilliseconds(440));
            slide.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
            _stageTranslate.BeginAnimation(TranslateTransform.YProperty, slide);

            _heroPanel.Opacity = 0;
            DoubleAnimation heroFade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(420));
            heroFade.BeginTime = TimeSpan.FromMilliseconds(80);
            heroFade.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
            _heroPanel.BeginAnimation(UIElement.OpacityProperty, heroFade);

            _cardsGrid.Opacity = 0;
            DoubleAnimation cardsFade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(460));
            cardsFade.BeginTime = TimeSpan.FromMilliseconds(180);
            cardsFade.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
            _cardsGrid.BeginAnimation(UIElement.OpacityProperty, cardsFade);
        }

        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Escape || e.Key == Key.Enter)
            {
                _window.Close();
                e.Handled = true;
            }
        }

        private T Find<T>(string name) where T : class
        {
            object value = _window.FindName(name);
            T typed = value as T;
            if (typed == null)
            {
                throw new InvalidOperationException("界面元素缺失: " + name);
            }
            return typed;
        }

        private static Brush CreateGlow(Color accent)
        {
            RadialGradientBrush brush = new RadialGradientBrush();
            brush.Center = new Point(0.12, 0.04);
            brush.GradientOrigin = new Point(0.12, 0.04);
            brush.RadiusX = 0.85;
            brush.RadiusY = 0.9;
            brush.GradientStops.Add(new GradientStop(UiTheme.WithAlpha(accent, 0x50), 0.0));
            brush.GradientStops.Add(new GradientStop(UiTheme.WithAlpha(accent, 0x00), 1.0));
            brush.Freeze();
            return brush;
        }

        private static readonly IntPtr HwndTopmost = new IntPtr(-1);
        private const uint SwpShowWindow = 0x0040;

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int x, int y, int cx, int cy, uint flags);
    }
}
