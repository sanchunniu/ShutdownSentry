using System;
using System.Collections;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shapes;

namespace ShutdownSentry
{
    /// <summary>
    /// Recolors the settings window from the built-in blue palette to the color picked by the user.
    /// Only the palette tokens used by the XAML theme are touched (neutral grays, greens and reds stay intact).
    /// </summary>
    internal static class ThemeManager
    {
        private static readonly string[] Tokens = new string[]
        {
            "#2563EB", "#3B82F6", "#60A5FA", "#93C5FD", "#BFDBFE",
            "#DBEAFE", "#EFF6FF", "#1D4ED8", "#1E40AF", "#1E3A8A", "#F8FAFF"
        };

        internal static Color[] BuildMap(string accentHex)
        {
            Color accent = UiTheme.ParseColor(accentHex, Color.FromRgb(0x25, 0x63, 0xEB));
            Color[] palette = new Color[Tokens.Length];
            palette[0] = accent;
            if (accent.R == 0x25 && accent.G == 0x63 && accent.B == 0xEB)
            {
                palette[1] = Color.FromRgb(0x3B, 0x82, 0xF6);
                palette[2] = Color.FromRgb(0x60, 0xA5, 0xFA);
                palette[3] = Color.FromRgb(0x93, 0xC5, 0xFD);
                palette[4] = Color.FromRgb(0xBF, 0xDB, 0xFE);
                palette[5] = Color.FromRgb(0xDB, 0xEA, 0xFE);
                palette[6] = Color.FromRgb(0xEF, 0xF6, 0xFF);
                palette[7] = Color.FromRgb(0x1D, 0x4E, 0xD8);
                palette[8] = Color.FromRgb(0x1E, 0x40, 0xAF);
                palette[9] = Color.FromRgb(0x1E, 0x3A, 0x8A);
                palette[10] = Color.FromRgb(0xF8, 0xFA, 0xFF);
                return palette;
            }
            palette[1] = Blend(accent, 0, 0, 255, 0.18);
            palette[2] = Blend(accent, 255, 255, 255, 0.36);
            palette[3] = Blend(accent, 255, 255, 255, 0.56);
            palette[4] = Blend(accent, 255, 255, 255, 0.72);
            palette[5] = Blend(accent, 255, 255, 255, 0.86);
            palette[6] = Blend(accent, 255, 255, 255, 0.93);
            palette[7] = Blend(accent, 0, 0, 0, 0.18);
            palette[8] = Blend(accent, 0, 0, 0, 0.34);
            palette[9] = Blend(accent, 0, 0, 0, 0.48);
            palette[10] = Blend(accent, 255, 255, 255, 0.97);
            return palette;
        }

        private static Color Blend(Color c, int r, int g, int b, double t)
        {
            return Color.FromRgb(
                (byte)Math.Round(c.R + (r - c.R) * t),
                (byte)Math.Round(c.G + (g - c.G) * t),
                (byte)Math.Round(c.B + (b - c.B) * t));
        }

        private static Dictionary<uint, Color> TokenMap(Color[] palette)
        {
            Dictionary<uint, Color> map = new Dictionary<uint, Color>();
            for (int i = 0; i < Tokens.Length; i++)
            {
                Color src = UiTheme.ParseColor(Tokens[i], Colors.Transparent);
                map[Key(src)] = palette[i];
            }
            return map;
        }

        private static uint Key(Color c)
        {
            return ((uint)c.R << 16) | ((uint)c.G << 8) | c.B;
        }

        internal static void Apply(DependencyObject root, string accentHex)
        {
            if (root == null) return;
            Dictionary<uint, Color> map = TokenMap(BuildMap(accentHex));
            FrameworkElement fe = root as FrameworkElement;
            if (fe != null)
            {
                RecolorDictionary(fe.Resources, map);
            }
            RecolorTree(root, map);
        }

        private static void RecolorDictionary(ResourceDictionary dict, Dictionary<uint, Color> map)
        {
            if (dict == null) return;
            List<object> keys = new List<object>();
            foreach (object k in dict.Keys) keys.Add(k);
            foreach (object k in keys)
            {
                object v = dict[k];
                Brush b = v as Brush;
                if (b != null)
                {
                    Brush nb = RecolorBrush(b, map);
                    if (nb != null) { try { dict[k] = nb; } catch { } }
                }
                else
                {
                    Style s = v as Style;
                    if (s != null) RecolorStyle(s, map);
                    ResourceDictionary sub = v as ResourceDictionary;
                    if (sub != null) RecolorDictionary(sub, map);
                }
            }
        }

        private static void RecolorStyle(Style style, Dictionary<uint, Color> map)
        {
            if (style == null) return;
            if (style.IsSealed) return;
            foreach (SetterBase sb in style.Setters)
            {
                Setter st = sb as Setter;
                if (st == null) continue;
                Brush b = st.Value as Brush;
                if (b != null)
                {
                    Brush nb = RecolorBrush(b, map);
                    if (nb != null) { try { st.Value = nb; } catch { } }
                }
                else
                {
                    ControlTemplate tpl = st.Value as ControlTemplate;
                    if (tpl != null) RecolorTemplate(tpl, map);
                }
            }
            RecolorTriggers(style.Triggers, map);
        }

        private static void RecolorTemplate(ControlTemplate tpl, Dictionary<uint, Color> map)
        {
            if (tpl == null) return;
            RecolorDictionary(tpl.Resources, map);
            RecolorTriggers(tpl.Triggers, map);
        }

        private static void RecolorTriggers(TriggerCollection triggers, Dictionary<uint, Color> map)
        {
            foreach (TriggerBase tb in triggers)
            {
                Trigger t = tb as Trigger;
                if (t != null)
                {
                    foreach (SetterBase sb in t.Setters)
                    {
                        Setter st = sb as Setter;
                        if (st == null) continue;
                        Brush b = st.Value as Brush;
                        if (b != null)
                        {
                            Brush nb = RecolorBrush(b, map);
                            if (nb != null) { try { st.Value = nb; } catch { } }
                        }
                    }
                }
            }
        }

        private static Brush RecolorBrush(Brush brush, Dictionary<uint, Color> map)
        {
            SolidColorBrush scb = brush as SolidColorBrush;
            if (scb != null)
            {
                Color mapped;
                Color c = scb.Color;
                if (!map.TryGetValue(Key(c), out mapped)) return null;
                if (mapped.R == c.R && mapped.G == c.G && mapped.B == c.B) return null;
                return new SolidColorBrush(Color.FromArgb(c.A, mapped.R, mapped.G, mapped.B));
            }
            LinearGradientBrush lgb = brush as LinearGradientBrush;
            if (lgb != null)
            {
                bool changed = false;
                GradientStopCollection stops = new GradientStopCollection();
                foreach (GradientStop gs in lgb.GradientStops)
                {
                    Color mapped;
                    Color c = gs.Color;
                    if (map.TryGetValue(Key(c), out mapped) && (mapped.R != c.R || mapped.G != c.G || mapped.B != c.B))
                    {
                        stops.Add(new GradientStop(Color.FromArgb(c.A, mapped.R, mapped.G, mapped.B), gs.Offset));
                        changed = true;
                    }
                    else
                    {
                        stops.Add(new GradientStop(c, gs.Offset));
                    }
                }
                if (!changed) return null;
                LinearGradientBrush nb = new LinearGradientBrush(stops, lgb.StartPoint, lgb.EndPoint);
                nb.MappingMode = lgb.MappingMode;
                return nb;
            }
            return null;
        }

        private static void RecolorTree(DependencyObject node, Dictionary<uint, Color> map)
        {
            if (node == null) return;
            Control ctrl = node as Control;
            if (ctrl != null)
            {
                RecolorProperty(node, Control.BackgroundProperty, map);
                RecolorProperty(node, Control.BorderBrushProperty, map);
                RecolorProperty(node, Control.ForegroundProperty, map);
            }
            TextBlock tb = node as TextBlock;
            if (tb != null)
            {
                RecolorProperty(node, TextBlock.BackgroundProperty, map);
                RecolorProperty(node, TextBlock.ForegroundProperty, map);
            }
            Border bd = node as Border;
            if (bd != null)
            {
                RecolorProperty(node, Border.BackgroundProperty, map);
                RecolorProperty(node, Border.BorderBrushProperty, map);
            }
            Panel pn = node as Panel;
            if (pn != null)
            {
                RecolorProperty(node, Panel.BackgroundProperty, map);
            }
            Shape sh = node as Shape;
            if (sh != null)
            {
                RecolorProperty(node, Shape.FillProperty, map);
                RecolorProperty(node, Shape.StrokeProperty, map);
            }
            TextElement te = node as TextElement;
            if (te != null)
            {
                RecolorProperty(node, TextElement.BackgroundProperty, map);
                RecolorProperty(node, TextElement.ForegroundProperty, map);
            }
            int count = 0;
            try { count = VisualTreeHelper.GetChildrenCount(node); } catch { count = 0; }
            for (int i = 0; i < count; i++)
            {
                RecolorTree(VisualTreeHelper.GetChild(node, i), map);
            }
        }

        private static void RecolorProperty(DependencyObject node, DependencyProperty prop, Dictionary<uint, Color> map)
        {
            try
            {
                Brush b = node.GetValue(prop) as Brush;
                if (b == null) return;
                Brush nb = RecolorBrush(b, map);
                if (nb != null) node.SetValue(prop, nb);
            }
            catch
            {
            }
        }
    }
}
