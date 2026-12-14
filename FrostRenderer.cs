using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace AwakeGlass
{
    /// <summary>
    /// Generates realistic corner frost matching the Antigravity chat-box aesthetic:
    /// soft radial icy mist, fine pixel-level snow/ice stipple grain, and ultra-thin
    /// crisscrossing crystalline frost needles concentrated in the corners.
    /// </summary>
    internal static class FrostRenderer
    {
        internal static UIElement CreateScreenFrostOverlay(double width, double height)
        {
            int w = Math.Max(1, (int)Math.Ceiling(width));
            int h = Math.Max(1, (int)Math.Ceiling(height));

            // Render stipple at half-res for ultra-fast startup while keeping crisp 1-2px ice grains
            int sw = Math.Max(1, w / 2);
            int sh = Math.Max(1, h / 2);
            double cornerRadius = Math.Min(sw, sh) * 0.34;

            var stipple = CreateCornerStippleBitmap(sw, sh, cornerRadius, 9000, 2026);
            var needles = CreateCornerNeedles(w, h, Math.Min(w, h) * 0.24, 48, 2027);

            var host = new Grid { IsHitTestVisible = false };
            host.Children.Add(CreateCornerMistGrid(Math.Min(w, h) * 0.28));
            host.Children.Add(CreateSubtleEdgeMist());
            host.Children.Add(new Image
            {
                Source = stipple,
                Stretch = Stretch.Fill,
                Opacity = 0.85
            });
            host.Children.Add(new Image
            {
                Source = needles,
                Stretch = Stretch.None,
                Opacity = 0.72
            });
            return host;
        }

        private static UIElement CreateSubtleEdgeMist()
        {
            var grid = new Grid { IsHitTestVisible = false };
            Color edgePeak = Color.FromArgb(0x12, 0xDF, 0xEC, 0xF8);
            Color edgeZero = Color.FromArgb(0x00, 0xDF, 0xEC, 0xF8);

            grid.Children.Add(new Border
            {
                Height = 22,
                VerticalAlignment = VerticalAlignment.Top,
                Background = new LinearGradientBrush(edgePeak, edgeZero, new Point(0.5, 0), new Point(0.5, 1))
            });
            grid.Children.Add(new Border
            {
                Height = 22,
                VerticalAlignment = VerticalAlignment.Bottom,
                Background = new LinearGradientBrush(edgePeak, edgeZero, new Point(0.5, 1), new Point(0.5, 0))
            });
            grid.Children.Add(new Border
            {
                Width = 22,
                HorizontalAlignment = HorizontalAlignment.Left,
                Background = new LinearGradientBrush(edgePeak, edgeZero, new Point(0, 0.5), new Point(1, 0.5))
            });
            grid.Children.Add(new Border
            {
                Width = 22,
                HorizontalAlignment = HorizontalAlignment.Right,
                Background = new LinearGradientBrush(edgePeak, edgeZero, new Point(1, 0.5), new Point(0, 0.5))
            });

            return grid;
        }

        internal static UIElement CreateCardFrostRim(double width, double height, int seed)
        {
            int w = Math.Max(1, (int)Math.Ceiling(width));
            int h = Math.Max(1, (int)Math.Ceiling(height));
            double cornerRadius = Math.Min(w, h) * 0.42;

            var stipple = CreateCornerStippleBitmap(w, h, cornerRadius, 2800, seed);
            var needles = CreateCornerNeedles(w, h, Math.Min(w, h) * 0.38, 22, seed + 7);

            var host = new Grid { IsHitTestVisible = false };
            host.Children.Add(CreateCornerMistGrid(Math.Min(w, h) * 0.40));
            host.Children.Add(new Image
            {
                Source = stipple,
                Stretch = Stretch.None,
                Opacity = 0.90
            });
            host.Children.Add(new Image
            {
                Source = needles,
                Stretch = Stretch.None,
                Opacity = 0.78
            });
            return host;
        }

        private static UIElement CreateCornerMistGrid(double size)
        {
            var grid = new Grid { IsHitTestVisible = false };
            Color mistPeak = Color.FromArgb(0x24, 0xDF, 0xEC, 0xF8);
            Color mistMid = Color.FromArgb(0x0C, 0xD0, 0xE2, 0xF2);
            Color mistZero = Color.FromArgb(0x00, 0xD0, 0xE2, 0xF2);

            AddCornerMist(grid, size, HorizontalAlignment.Left, VerticalAlignment.Top, new Point(0, 0), mistPeak, mistMid, mistZero);
            AddCornerMist(grid, size, HorizontalAlignment.Right, VerticalAlignment.Top, new Point(1, 0), mistPeak, mistMid, mistZero);
            AddCornerMist(grid, size, HorizontalAlignment.Left, VerticalAlignment.Bottom, new Point(0, 1), mistPeak, mistMid, mistZero);
            AddCornerMist(grid, size, HorizontalAlignment.Right, VerticalAlignment.Bottom, new Point(1, 1), mistPeak, mistMid, mistZero);

            return grid;
        }

        private static void AddCornerMist(Grid grid, double size, HorizontalAlignment ha, VerticalAlignment va, Point origin, Color peak, Color mid, Color zero)
        {
            var brush = new RadialGradientBrush
            {
                GradientOrigin = origin,
                Center = origin,
                RadiusX = 1.0,
                RadiusY = 1.0
            };
            brush.GradientStops.Add(new GradientStop(peak, 0.0));
            brush.GradientStops.Add(new GradientStop(mid, 0.42));
            brush.GradientStops.Add(new GradientStop(zero, 1.0));
            brush.Freeze();

            grid.Children.Add(new Border
            {
                Width = size,
                Height = size,
                HorizontalAlignment = ha,
                VerticalAlignment = va,
                Background = brush
            });
        }

        private static WriteableBitmap CreateCornerStippleBitmap(int w, int h, double radius, int countPerCorner, int seed)
        {
            var wb = new WriteableBitmap(w, h, 96, 96, PixelFormats.Pbgra32, null);
            byte[] pixels = new byte[w * h * 4];
            var rng = new Random(seed);

            // Populate all 4 corners with dense fine icy dust tapering smoothly inward
            int[,] corners = { { 0, 0, 1, 1 }, { w - 1, 0, -1, 1 }, { 0, h - 1, 1, -1 }, { w - 1, h - 1, -1, -1 } };
            for (int c = 0; c < 4; c++)
            {
                int cx = corners[c, 0];
                int cy = corners[c, 1];
                int sx = corners[c, 2];
                int sy = corners[c, 3];

                for (int i = 0; i < countPerCorner; i++)
                {
                    // Bias strongly toward the corner edge (power distribution)
                    double r = Math.Pow(rng.NextDouble(), 1.9) * radius;
                    double theta = rng.NextDouble() * (Math.PI / 2.0);

                    int px = cx + sx * (int)(Math.Cos(theta) * r);
                    int py = cy + sy * (int)(Math.Sin(theta) * r);

                    // Also scatter a thin band along the horizontal/vertical edges near the corner
                    if (rng.NextDouble() < 0.25)
                    {
                        px = cx + sx * (int)(Math.Pow(rng.NextDouble(), 1.6) * radius * 1.45);
                        py = cy + sy * (int)(Math.Pow(rng.NextDouble(), 2.8) * (radius * 0.35));
                    }

                    if (px < 0 || px >= w || py < 0 || py >= h) continue;

                    double dist = Math.Sqrt((px - cx) * (px - cx) + (py - cy) * (py - cy));
                    double falloff = Math.Max(0.0, 1.0 - dist / (radius * 1.35));
                    byte alpha = (byte)(falloff * (30 + rng.Next(135)));

                    // Cool ice-white / pale silver-blue tint
                    byte b = alpha;
                    byte g = (byte)(alpha * 246 / 255);
                    byte rCol = (byte)(alpha * 234 / 255);

                    int idx = (py * w + px) * 4;
                    if (alpha > pixels[idx + 3])
                    {
                        pixels[idx] = b;
                        pixels[idx + 1] = g;
                        pixels[idx + 2] = rCol;
                        pixels[idx + 3] = alpha;
                    }
                }
            }

            // Subtle edge stipple band extending gently along all 4 edges
            int horizEdgeCount = Math.Max(400, w * 2);
            double edgeDepthH = Math.Max(10.0, h * 0.045);
            for (int i = 0; i < horizEdgeCount; i++)
            {
                int px = rng.Next(w);
                bool top = (i % 2 == 0);
                double d = Math.Pow(rng.NextDouble(), 2.8) * edgeDepthH;
                int py = top ? (int)d : (h - 1 - (int)d);
                if (py < 0 || py >= h) continue;

                double falloff = 1.0 - d / edgeDepthH;
                byte alpha = (byte)(falloff * (14 + rng.Next(52)));
                int idx = (py * w + px) * 4;
                if (alpha > pixels[idx + 3])
                {
                    pixels[idx] = alpha;
                    pixels[idx + 1] = (byte)(alpha * 246 / 255);
                    pixels[idx + 2] = (byte)(alpha * 234 / 255);
                    pixels[idx + 3] = alpha;
                }
            }

            int vertEdgeCount = Math.Max(300, h * 2);
            double edgeDepthW = Math.Max(10.0, w * 0.03);
            for (int i = 0; i < vertEdgeCount; i++)
            {
                int py = rng.Next(h);
                bool left = (i % 2 == 0);
                double d = Math.Pow(rng.NextDouble(), 2.8) * edgeDepthW;
                int px = left ? (int)d : (w - 1 - (int)d);
                if (px < 0 || px >= w) continue;

                double falloff = 1.0 - d / edgeDepthW;
                byte alpha = (byte)(falloff * (14 + rng.Next(52)));
                int idx = (py * w + px) * 4;
                if (alpha > pixels[idx + 3])
                {
                    pixels[idx] = alpha;
                    pixels[idx + 1] = (byte)(alpha * 246 / 255);
                    pixels[idx + 2] = (byte)(alpha * 234 / 255);
                    pixels[idx + 3] = alpha;
                }
            }

            wb.WritePixels(new Int32Rect(0, 0, w, h), pixels, w * 4, 0);
            wb.Freeze();
            return wb;
        }

        private static DrawingImage CreateCornerNeedles(double w, double h, double maxReach, int needlesPerCorner, int seed)
        {
            var group = new DrawingGroup();
            var rng = new Random(seed);

            DrawCornerNeedles(group, rng, 0, 0, 1, 1, maxReach, needlesPerCorner);
            DrawCornerNeedles(group, rng, w, 0, -1, 1, maxReach, needlesPerCorner);
            DrawCornerNeedles(group, rng, w, h, -1, -1, maxReach, needlesPerCorner);
            DrawCornerNeedles(group, rng, 0, h, 1, -1, maxReach, needlesPerCorner);

            // Subtle short frost needles along the straight edges
            int edgeNeedlesH = Math.Max(12, (int)(w / 90));
            for (int i = 0; i < edgeNeedlesH; i++)
            {
                double x = rng.NextDouble() * w;
                bool top = (i % 2 == 0);
                double y = top ? 0 : h;
                double sy = top ? 1 : -1;
                double ang = (rng.NextDouble() - 0.5) * 1.1;
                double len = 10 + rng.NextDouble() * 24;
                byte alpha = (byte)(18 + rng.Next(36));
                var brush = new SolidColorBrush(Color.FromArgb(alpha, 0xEA, 0xF4, 0xFF));
                brush.Freeze();
                var pen = new Pen(brush, 0.5);
                pen.Freeze();
                group.Children.Add(new GeometryDrawing(null, pen,
                    new LineGeometry(new Point(x, y), new Point(x + Math.Sin(ang) * len, y + sy * Math.Cos(ang) * len))));
            }

            int edgeNeedlesV = Math.Max(8, (int)(h / 90));
            for (int i = 0; i < edgeNeedlesV; i++)
            {
                double y = rng.NextDouble() * h;
                bool left = (i % 2 == 0);
                double x = left ? 0 : w;
                double sx = left ? 1 : -1;
                double ang = (rng.NextDouble() - 0.5) * 1.1;
                double len = 10 + rng.NextDouble() * 24;
                byte alpha = (byte)(18 + rng.Next(36));
                var brush = new SolidColorBrush(Color.FromArgb(alpha, 0xEA, 0xF4, 0xFF));
                brush.Freeze();
                var pen = new Pen(brush, 0.5);
                pen.Freeze();
                group.Children.Add(new GeometryDrawing(null, pen,
                    new LineGeometry(new Point(x, y), new Point(x + sx * Math.Cos(ang) * len, y + Math.Sin(ang) * len))));
            }

            group.Freeze();
            return new DrawingImage(group);
        }

        private static void DrawCornerNeedles(DrawingGroup group, Random rng, double cx, double cy, int sx, int sy, double maxReach, int count)
        {
            for (int i = 0; i < count; i++)
            {
                // Anchor near the corner or along the immediate edge
                double offset1 = Math.Pow(rng.NextDouble(), 2.0) * maxReach * 0.85;
                double offset2 = Math.Pow(rng.NextDouble(), 3.2) * maxReach * 0.22;
                double startX = (i % 2 == 0) ? cx + sx * offset1 : cx + sx * offset2;
                double startY = (i % 2 == 0) ? cy + sy * offset2 : cy + sy * offset1;

                // Crisscrossing needle angle
                double angle = rng.NextDouble() * Math.PI * 0.5;
                if (rng.NextDouble() < 0.35) angle += (rng.NextDouble() - 0.5) * 0.9;

                double len = (0.18 + rng.NextDouble() * 0.55) * maxReach;
                double endX = startX + sx * Math.Cos(angle) * len;
                double endY = startY + sy * Math.Sin(angle) * len;

                byte alpha = (byte)(28 + rng.Next(68));
                var brush = new SolidColorBrush(Color.FromArgb(alpha, 0xEA, 0xF4, 0xFF));
                brush.Freeze();

                var pen = new Pen(brush, 0.55 + rng.NextDouble() * 0.35)
                {
                    StartLineCap = PenLineCap.Round,
                    EndLineCap = PenLineCap.Round
                };
                pen.Freeze();

                group.Children.Add(new GeometryDrawing(null, pen,
                    new LineGeometry(new Point(startX, startY), new Point(endX, endY))));

                // Occasional delicate feather-tick branching off the needle
                if (rng.NextDouble() < 0.55)
                {
                    double t = 0.25 + rng.NextDouble() * 0.5;
                    double mx = startX + (endX - startX) * t;
                    double my = startY + (endY - startY) * t;
                    double tickAngle = angle + (rng.NextDouble() < 0.5 ? 0.55 : -0.55);
                    double tickLen = len * (0.22 + rng.NextDouble() * 0.25);

                    var tickPen = new Pen(brush, 0.45);
                    tickPen.Freeze();

                    group.Children.Add(new GeometryDrawing(null, tickPen,
                        new LineGeometry(new Point(mx, my),
                            new Point(mx + sx * Math.Cos(tickAngle) * tickLen, my + sy * Math.Sin(tickAngle) * tickLen))));
                }
            }
        }
    }
}
