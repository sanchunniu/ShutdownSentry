using System;
using System.Windows;
using System.Windows.Documents;
using System.Windows.Media;

namespace ShutdownSentry
{
    /// <summary>
    /// 内置矢量图标：不依赖任何系统图标字体，Windows 7 / 10 / 11 表现一致。
    /// 画布为 24 x 24，自动缩放到控件大小。
    /// </summary>
    public enum IconKind
    {
        Close,
        Check,
        Warning,
        Trash,
        Download,
        Settings,
        Style,
        Fullscreen,
        Info,
        Popup
    }

    public sealed class Icon : FrameworkElement
    {
        public static readonly DependencyProperty KindProperty = DependencyProperty.Register(
            "Kind", typeof(IconKind), typeof(Icon),
            new FrameworkPropertyMetadata(IconKind.Warning, FrameworkPropertyMetadataOptions.AffectsRender));

        public static readonly DependencyProperty ForegroundProperty = TextElement.ForegroundProperty.AddOwner(
            typeof(Icon), new FrameworkPropertyMetadata(Brushes.Black,
                FrameworkPropertyMetadataOptions.Inherits | FrameworkPropertyMetadataOptions.AffectsRender));

        public IconKind Kind
        {
            get { return (IconKind)GetValue(KindProperty); }
            set { SetValue(KindProperty, value); }
        }

        public Brush Foreground
        {
            get { return (Brush)GetValue(ForegroundProperty); }
            set { SetValue(ForegroundProperty, value); }
        }

        private static Geometry G(string data)
        {
            Geometry g = Geometry.Parse(data);
            if (g.CanFreeze) g.Freeze();
            return g;
        }

        private static readonly Geometry CloseG = G("M5,5 L19,19 M19,5 L5,19");
        private static readonly Geometry CheckG = G("M4.5,12.5 L10,18 L19.5,6.5");
        private static readonly Geometry WarnG = G("M12,3.2 L21.3,20 L2.7,20 Z");
        private static readonly Geometry WarnLineG = G("M12,9 L12,14.3");
        private static readonly Geometry TrashLidG = G("M4,7 H20 M9,7 V4.4 H15 V7");
        private static readonly Geometry TrashBodyG = G("M6.2,7 L7.2,20 H16.8 L17.8,7 M10,10.8 V16.5 M14,10.8 V16.5");
        private static readonly Geometry DownloadG = G("M12,4 V15 M7.5,10.5 L12,15 L16.5,10.5 M4.5,17.2 V20 H19.5 V17.2");
        private static readonly Geometry SliderLinesG = G("M4,6 H20 M4,12 H20 M4,18 H20");
        private static readonly Geometry BrushG = G("M4.5,20 L6.2,14.2 L16,4.4 L19.6,8 L9.8,17.8 Z M13.2,7.2 L16.8,10.8");
        private static readonly Geometry ScreenG = G("M3,4.5 H21 V17 H3 Z M12,17 V20.6 M8,20.6 H16");
        private static readonly Geometry PopupG = G("M4,5 H20 V19 H4 Z M4,9.6 H20");
        private static readonly Geometry InfoLineG = G("M12,10.8 V17");

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth;
            double h = ActualHeight;
            if (w <= 0 || h <= 0) return;
            double s = Math.Min(w, h) / 24.0;
            Brush fg = Foreground ?? Brushes.Black;

            dc.PushTransform(new TranslateTransform((w - 24.0 * s) / 2.0, (h - 24.0 * s) / 2.0));
            dc.PushTransform(new ScaleTransform(s, s));

            Pen thin = MakePen(fg, 1.8);
            Pen medium = MakePen(fg, 2.1);
            Pen bold = MakePen(fg, 2.5);
            switch (Kind)
            {
                case IconKind.Close:
                    dc.DrawGeometry(null, MakePen(fg, 2.2), CloseG);
                    break;

                case IconKind.Check:
                    dc.DrawGeometry(null, bold, CheckG);
                    break;

                case IconKind.Warning:
                    dc.DrawGeometry(null, MakePen(fg, 1.9), WarnG);
                    dc.DrawGeometry(null, MakePen(fg, 2.3), WarnLineG);
                    dc.DrawEllipse(fg, null, new Point(12, 17.2), 1.35, 1.35);
                    break;

                case IconKind.Trash:
                    dc.DrawGeometry(null, thin, TrashLidG);
                    dc.DrawGeometry(null, thin, TrashBodyG);
                    break;

                case IconKind.Download:
                    dc.DrawGeometry(null, medium, DownloadG);
                    break;

                case IconKind.Settings:
                    dc.DrawGeometry(null, thin, SliderLinesG);
                    DrawKnob(dc, fg, 8.6, 6);
                    DrawKnob(dc, fg, 15.4, 12);
                    DrawKnob(dc, fg, 8.6, 18);
                    break;

                case IconKind.Style:
                    dc.DrawGeometry(null, thin, BrushG);
                    break;

                case IconKind.Fullscreen:
                    dc.DrawGeometry(null, thin, ScreenG);
                    break;

                case IconKind.Info:
                    dc.DrawEllipse(null, thin, new Point(12, 12), 9, 9);
                    dc.DrawGeometry(null, MakePen(fg, 2.2), InfoLineG);
                    dc.DrawEllipse(fg, null, new Point(12, 7.6), 1.3, 1.3);
                    break;

                case IconKind.Popup:
                    dc.DrawGeometry(null, thin, PopupG);
                    dc.DrawEllipse(fg, null, new Point(7.3, 7.3), 1.05, 1.05);
                    dc.DrawEllipse(fg, null, new Point(11, 7.3), 1.05, 1.05);
                    dc.DrawEllipse(fg, null, new Point(14.7, 7.3), 1.05, 1.05);
                    break;
            }

            dc.Pop();
            dc.Pop();
        }

        private static void DrawKnob(DrawingContext dc, Brush fg, double cx, double cy)
        {
            dc.DrawEllipse(Brushes.White, MakePen(fg, 1.9), new Point(cx, cy), 2.5, 2.5);
            dc.DrawEllipse(fg, null, new Point(cx, cy), 1.25, 1.25);
        }

        private static Pen MakePen(Brush brush, double thickness)
        {
            Pen p = new Pen(brush, thickness);
            p.StartLineCap = PenLineCap.Round;
            p.EndLineCap = PenLineCap.Round;
            p.LineJoin = PenLineJoin.Round;
            return p;
        }
    }
}
