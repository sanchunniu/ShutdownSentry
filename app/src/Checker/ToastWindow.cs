using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Shapes;

namespace ShutdownSentry
{
    internal sealed class ToastWindow
    {
        private readonly Window _window;
        private readonly AppConfig _config;
        private readonly bool _preview;
        private Border _card;
        private Border _topBand;
        private Border _countPill;
        private Border _kickerPill;
        private Ellipse _accentDot;
        private TextBlock _txtHeaderSub;
        private TextBlock _txtKicker;
        private TextBlock _txtTitle;
        private TextBlock _txtMessage;
        private TextBlock _txtCount;
        private TextBlock _txtFooterNote;
        private TextBlock _txtTime;
        private Button _btnOk;
        private Button _btnClose;

        internal ToastWindow(AppConfig config, int count, DateTime? newest, bool preview)
        {
            _config = config;
            _preview = preview;
            _window = (Window)XamlReader.Parse(ResourceLoader.LoadText("ToastView.xaml"));
            _window.Title = preview ? "预览 · 关机守夜人" : "关机守夜人";
            _window.MaxHeight = Math.Max(360, SystemParameters.WorkArea.Height - 40);
            _window.Topmost = true;

            BindElements();
            ApplyContent(count, newest);
            ApplyStyle();

            _window.Loaded += OnLoaded;
            _window.KeyDown += OnKeyDown;
            _btnOk.Click += delegate { _window.Close(); };
            _btnClose.Click += delegate { _window.Close(); };
        }

        internal Window Window
        {
            get { return _window; }
        }

        private void BindElements()
        {
            _card = Find<Border>("Card");
            _topBand = Find<Border>("TopBand");
            _countPill = Find<Border>("CountPill");
            _kickerPill = Find<Border>("KickerPill");
            _accentDot = Find<Ellipse>("AccentDot");
            _txtHeaderSub = Find<TextBlock>("TxtHeaderSub");
            _txtKicker = Find<TextBlock>("TxtKicker");
            _txtTitle = Find<TextBlock>("TxtTitle");
            _txtMessage = Find<TextBlock>("TxtMessage");
            _txtCount = Find<TextBlock>("TxtCount");
            _txtFooterNote = Find<TextBlock>("TxtFooterNote");
            _txtTime = Find<TextBlock>("TxtTime");
            _btnOk = Find<Button>("BtnOk");
            _btnClose = Find<Button>("BtnClose");
        }

        private void ApplyContent(int count, DateTime? newest)
        {
            StyleInfo info = ReminderCatalog.Get(_config.Style);
            _txtKicker.Text = info.Kicker;
            _txtHeaderSub.Text = "需要关注 · 检测到连续异常关机";
            _txtTitle.Text = info.Title;
            _txtMessage.Text = ReminderCatalog.GetMessage(_config.Style, _config.MessageIndex, count);
            _txtCount.Text = "连续 " + count.ToString() + " 次";
            _txtTime.Text = newest.HasValue
                ? "最近一次异常关机 · " + newest.Value.ToString("yyyy/MM/dd HH:mm")
                : "本次检测 · 系统启动检查";
            _txtFooterNote.Text = _preview
                ? "预览模式 · 不会记录本次提醒"
                : "同一次异常关机只会提醒一次";
        }

        private void ApplyStyle()
        {
            StyleInfo info = ReminderCatalog.Get(_config.Style);
            Color accent = UiTheme.AccentOrDefault(_config.ThemeColor);
            _topBand.Background = UiTheme.Gradient(accent, UiTheme.Darken(accent, 0.25), 45.0);
            _countPill.BorderBrush = UiTheme.Brush(UiTheme.WithAlpha(Colors.White, 0x33));
            _kickerPill.Background = UiTheme.Brush(UiTheme.WithAlpha(accent, 0x14));
            _kickerPill.BorderBrush = UiTheme.Brush(UiTheme.WithAlpha(accent, 0x55));
            _accentDot.Fill = UiTheme.Brush(accent);
            _txtKicker.Foreground = UiTheme.Brush(accent);
            _btnOk.Background = UiTheme.AccentGradient(_config.ThemeColor);
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            _window.Opacity = 0;
            DoubleAnimation fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220));
            _window.BeginAnimation(Window.OpacityProperty, fade);

            _card.RenderTransformOrigin = new Point(0.5, 0.4);
            ScaleTransform scale = new ScaleTransform(0.965, 0.965);
            _card.RenderTransform = scale;
            DoubleAnimation growX = new DoubleAnimation(0.965, 1, TimeSpan.FromMilliseconds(320));
            growX.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
            DoubleAnimation growY = new DoubleAnimation(0.965, 1, TimeSpan.FromMilliseconds(320));
            growY.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
            scale.BeginAnimation(ScaleTransform.ScaleXProperty, growX);
            scale.BeginAnimation(ScaleTransform.ScaleYProperty, growY);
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
    }
}
