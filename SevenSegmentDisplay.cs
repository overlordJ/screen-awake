using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Shapes;

namespace AwakeGlass
{
    /// <summary>
    /// Renders classic 7-segment digital LCD watch characters in bright neon green.
    /// </summary>
    public class SevenSegmentDisplay : StackPanel
    {
        private static readonly Brush LitBrush = new SolidColorBrush(Color.FromRgb(0x39, 0xFF, 0x14));
        private static readonly Brush UnlitBrush = new SolidColorBrush(Color.FromArgb(0x28, 0x39, 0xFF, 0x14));
        private static readonly DropShadowEffect NeonGlow = new DropShadowEffect
        {
            Color = Color.FromRgb(0x39, 0xFF, 0x14),
            BlurRadius = 10,
            ShadowDepth = 0,
            Opacity = 0.65
        };

        // Bitmask for segments: a(0), b(1), c(2), d(3), e(4), f(5), g(6)
        private static readonly Dictionary<char, int> SegmentMap = new Dictionary<char, int>
        {
            { '0', 0x3F },
            { '1', 0x06 },
            { '2', 0x5B },
            { '3', 0x4F },
            { '4', 0x66 },
            { '5', 0x6D },
            { '6', 0x7D },
            { '7', 0x07 },
            { '8', 0x7F },
            { '9', 0x6F },
            { '-', 0x40 },
            { ' ', 0x00 }
        };

        private string _text = "00:00:00";
        private readonly double _digitHeight;
        private readonly double _digitWidth;
        private readonly double _thickness;
        private readonly double _spacing;

        static SevenSegmentDisplay()
        {
            LitBrush.Freeze();
            UnlitBrush.Freeze();
            NeonGlow.Freeze();
        }

        public SevenSegmentDisplay(double digitHeight = 58, double thickness = 6.5, double spacing = 8)
        {
            Orientation = Orientation.Horizontal;
            HorizontalAlignment = HorizontalAlignment.Center;
            VerticalAlignment = VerticalAlignment.Center;
            _digitHeight = digitHeight;
            _digitWidth = digitHeight * 0.56;
            _thickness = thickness;
            _spacing = spacing;
            Rebuild();
        }

        public string Text
        {
            get { return _text; }
            set
            {
                if (_text != value)
                {
                    _text = value ?? string.Empty;
                    Rebuild();
                }
            }
        }

        private void Rebuild()
        {
            Children.Clear();
            foreach (char ch in _text)
            {
                if (ch == ':')
                {
                    Children.Add(CreateColon());
                }
                else
                {
                    int mask = SegmentMap.ContainsKey(ch) ? SegmentMap[ch] : 0;
                    Children.Add(CreateDigit(mask));
                }
            }
        }

        private UIElement CreateColon()
        {
            double w = _thickness * 1.9;
            var canvas = new Canvas
            {
                Width = w,
                Height = _digitHeight,
                Margin = new Thickness(0, 0, _spacing * 0.5, 0)
            };

            double r = _thickness * 0.9;
            var topDot = new Rectangle
            {
                Width = r,
                Height = r,
                RadiusX = 1.5,
                RadiusY = 1.5,
                Fill = LitBrush,
                Effect = NeonGlow
            };
            Canvas.SetLeft(topDot, (w - r) / 2);
            Canvas.SetTop(topDot, _digitHeight * 0.28);

            var botDot = new Rectangle
            {
                Width = r,
                Height = r,
                RadiusX = 1.5,
                RadiusY = 1.5,
                Fill = LitBrush,
                Effect = NeonGlow
            };
            Canvas.SetLeft(botDot, (w - r) / 2);
            Canvas.SetTop(botDot, _digitHeight * 0.64);

            canvas.Children.Add(topDot);
            canvas.Children.Add(botDot);
            return canvas;
        }

        private UIElement CreateDigit(int mask)
        {
            double w = _digitWidth;
            double h = _digitHeight;
            double t = _thickness;
            double halfH = h / 2.0;
            double gap = Math.Max(1.2, t * 0.22);

            var canvas = new Canvas
            {
                Width = w,
                Height = h,
                Margin = new Thickness(0, 0, _spacing, 0)
            };

            // Slight italic slant like classic Casio LCD watches
            canvas.RenderTransform = new SkewTransform(-6, 0);

            // Segment polygons: a (top), b (top-right), c (bot-right), d (bottom), e (bot-left), f (top-left), g (middle)
            AddSegment(canvas, (mask & 1) != 0, HorizontalSeg(gap, 0, w - 2 * gap, t)); // a
            AddSegment(canvas, (mask & 2) != 0, VerticalSeg(w - t, gap, halfH - 1.5 * gap, t)); // b
            AddSegment(canvas, (mask & 4) != 0, VerticalSeg(w - t, halfH + gap * 0.5, halfH - 1.5 * gap, t)); // c
            AddSegment(canvas, (mask & 8) != 0, HorizontalSeg(gap, h - t, w - 2 * gap, t)); // d
            AddSegment(canvas, (mask & 16) != 0, VerticalSeg(0, halfH + gap * 0.5, halfH - 1.5 * gap, t)); // e
            AddSegment(canvas, (mask & 32) != 0, VerticalSeg(0, gap, halfH - 1.5 * gap, t)); // f
            AddSegment(canvas, (mask & 64) != 0, HorizontalSeg(gap, halfH - t / 2.0, w - 2 * gap, t)); // g

            return canvas;
        }

        private static void AddSegment(Canvas canvas, bool lit, PointCollection points)
        {
            var poly = new Polygon
            {
                Points = points,
                Fill = lit ? LitBrush : UnlitBrush
            };
            if (lit)
            {
                poly.Effect = NeonGlow;
            }
            canvas.Children.Add(poly);
        }

        private static PointCollection HorizontalSeg(double x, double y, double len, double t)
        {
            double bevel = t / 2.0;
            return new PointCollection
            {
                new Point(x + bevel, y),
                new Point(x + len - bevel, y),
                new Point(x + len, y + bevel),
                new Point(x + len - bevel, y + t),
                new Point(x + bevel, y + t),
                new Point(x, y + bevel)
            };
        }

        private static PointCollection VerticalSeg(double x, double y, double len, double t)
        {
            double bevel = t / 2.0;
            return new PointCollection
            {
                new Point(x + bevel, y),
                new Point(x + t, y + bevel),
                new Point(x + t, y + len - bevel),
                new Point(x + bevel, y + len),
                new Point(x, y + len - bevel),
                new Point(x, y + bevel)
            };
        }
    }
}
