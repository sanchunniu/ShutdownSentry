using System;
using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace ShutdownSentry
{
    internal static class UiTheme
    {
        internal static bool TryParseColor(string text, out Color color)
        {
            color = Colors.Transparent;
            if (string.IsNullOrEmpty(text))
            {
                return false;
            }

            string value = text.Trim();
            if (value.StartsWith("#"))
            {
                value = value.Substring(1);
            }
            if (value.Length == 3)
            {
                value = new string(new char[]
                {
                    value[0], value[0],
                    value[1], value[1],
                    value[2], value[2]
                });
            }
            if (value.Length != 6 && value.Length != 8)
            {
                return false;
            }

            uint number;
            if (!uint.TryParse(value, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out number))
            {
                return false;
            }

            if (value.Length == 6)
            {
                color = Color.FromRgb(
                    (byte)((number >> 16) & 0xFF),
                    (byte)((number >> 8) & 0xFF),
                    (byte)(number & 0xFF));
            }
            else
            {
                color = Color.FromArgb(
                    (byte)((number >> 24) & 0xFF),
                    (byte)((number >> 16) & 0xFF),
                    (byte)((number >> 8) & 0xFF),
                    (byte)(number & 0xFF));
            }
            return true;
        }

        internal static Color ParseColor(string text, Color fallback)
        {
            Color color;
            if (TryParseColor(text, out color))
            {
                return color;
            }
            return fallback;
        }

        internal static string ToHex(Color color)
        {
            return string.Format(
                CultureInfo.InvariantCulture,
                "#{0:X2}{1:X2}{2:X2}",
                color.R,
                color.G,
                color.B);
        }

        internal static Color WithAlpha(Color color, byte alpha)
        {
            return Color.FromArgb(alpha, color.R, color.G, color.B);
        }

        internal static Color Blend(Color from, Color to, double amount)
        {
            if (amount < 0)
            {
                amount = 0;
            }
            if (amount > 1)
            {
                amount = 1;
            }
            return Color.FromArgb(
                (byte)(from.A + (to.A - from.A) * amount),
                (byte)(from.R + (to.R - from.R) * amount),
                (byte)(from.G + (to.G - from.G) * amount),
                (byte)(from.B + (to.B - from.B) * amount));
        }

        internal static Color Lighten(Color color, double amount)
        {
            return Blend(color, Colors.White, amount);
        }

        internal static Color Darken(Color color, double amount)
        {
            return Blend(color, Colors.Black, amount);
        }

        internal static double Luminance(Color color)
        {
            double r = color.R / 255.0;
            double g = color.G / 255.0;
            double b = color.B / 255.0;
            r = r <= 0.03928 ? r / 12.92 : Math.Pow((r + 0.055) / 1.055, 2.4);
            g = g <= 0.03928 ? g / 12.92 : Math.Pow((g + 0.055) / 1.055, 2.4);
            b = b <= 0.03928 ? b / 12.92 : Math.Pow((b + 0.055) / 1.055, 2.4);
            return 0.2126 * r + 0.7152 * g + 0.0722 * b;
        }

        internal static SolidColorBrush Brush(Color color)
        {
            SolidColorBrush brush = new SolidColorBrush(color);
            brush.Freeze();
            return brush;
        }

        internal static SolidColorBrush Brush(string hex, Color fallback)
        {
            return Brush(ParseColor(hex, fallback));
        }

        internal static LinearGradientBrush Gradient(Color start, Color end)
        {
            return Gradient(start, end, 45.0);
        }

        internal static LinearGradientBrush Gradient(Color start, Color end, double angle)
        {
            double radians = angle * Math.PI / 180.0;
            double x = Math.Cos(radians) * 0.5;
            double y = Math.Sin(radians) * 0.5;
            LinearGradientBrush brush = new LinearGradientBrush();
            brush.StartPoint = new Point(0.5 - x, 0.5 - y);
            brush.EndPoint = new Point(0.5 + x, 0.5 + y);
            brush.GradientStops.Add(new GradientStop(start, 0.0));
            brush.GradientStops.Add(new GradientStop(end, 1.0));
            brush.Freeze();
            return brush;
        }

        internal static LinearGradientBrush AccentGradient(string accentHex)
        {
            Color accent = ParseColor(accentHex, Color.FromRgb(0x25, 0x63, 0xEB));
            return Gradient(Lighten(accent, 0.06), Darken(accent, 0.18), 90.0);
        }

        internal static Color AccentOrDefault(string accentHex)
        {
            return ParseColor(accentHex, Color.FromRgb(0x25, 0x63, 0xEB));
        }
    }
}
