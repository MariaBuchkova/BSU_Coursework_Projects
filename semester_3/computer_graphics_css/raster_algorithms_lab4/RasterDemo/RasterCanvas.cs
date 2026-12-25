using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace RasterDemo
{
    public class RasterCanvas : FrameworkElement
    {
        public double Scale = 30;
        public double OX = double.NaN, OY = double.NaN;
        public bool[] Pts;
        public int PW, PH, PMinX, PMinY;
        public bool HasLine;
        public double LX1, LY1, LX2, LY2;
        public bool HasCircle;
        public double CCx, CCy, CR;
        static readonly Brush PixelBrush = Frz(new SolidColorBrush(Color.FromRgb(70, 130, 180)));
        static readonly Pen GridPen = Frz(new Pen(Frz(new SolidColorBrush(Color.FromRgb(215, 215, 215))), 1));
        static readonly Pen AxisPen = Frz(new Pen(Brushes.Black, 1.5));
        static readonly Pen IdealPen = Frz(new Pen(Brushes.Red, 1.5));
        static readonly Typeface Face = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Normal, FontStretches.Normal);
        static readonly Typeface FaceBold = new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, FontWeights.Bold, FontStretches.Normal);

        static T Frz<T>(T f) where T : Freezable { f.Freeze(); return f; }
        readonly Dictionary<string, FormattedText> tickCache = new Dictionary<string, FormattedText>();
        double cachedDpi = -1;

        const double MaxScale = 300;
        const double MaxSpan = 20000;
        double MinS() { return Math.Max(0.01, (Math.Min(ActualWidth, ActualHeight) - 100) / (MaxSpan + 2)); }
        const double MinLabelPx = 25;

        Point? drag;
        static int NiceStep(double minUnits)
        {
            if (minUnits <= 1) return 1;
            double p = Math.Pow(10, Math.Floor(Math.Log10(minUnits)));
            double m = minUnits / p;
            double nice = m <= 1 ? 1 : (m <= 2 ? 2 : (m <= 5 ? 5 : 10));
            return (int)Math.Max(1, Math.Round(nice * p));
        }

        public RasterCanvas()
        {
            ClipToBounds = true;
            RenderOptions.SetEdgeMode(this, EdgeMode.Aliased);
        }

        static double Clamp(double v, double lo, double hi) { return v < lo ? lo : (v > hi ? hi : v); }

        public void ToCell(Point p, out int x, out int y)
        {
            x = (int)Math.Round((p.X - OX) / Scale);
            y = (int)Math.Round((OY - p.Y) / Scale);
        }

        public void Fit(int minX, int maxX, int minY, int maxY)
        {
            double w = ActualWidth, h = ActualHeight;
            if (w < 1 || h < 1) return;
            double s = Math.Min((w - 100) / (maxX - minX + 2), (h - 100) / (maxY - minY + 2));
            Scale = Clamp(s, MinS(), 80);
            OX = w / 2 - (minX + maxX) / 2.0 * Scale;
            OY = h / 2 + (minY + maxY) / 2.0 * Scale;
            InvalidateVisual();
        }

        public void ZoomAt(Point m, double f)
        {
            double ns = Clamp(Scale * f, MinS(), MaxScale);
            f = ns / Scale;
            OX = m.X - (m.X - OX) * f;
            OY = m.Y - (m.Y - OY) * f;
            Scale = ns;
            InvalidateVisual();
        }

        protected override void OnMouseWheel(MouseWheelEventArgs e) { ZoomAt(e.GetPosition(this), e.Delta > 0 ? 1.15 : 1 / 1.15); }
        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e) { drag = e.GetPosition(this); CaptureMouse(); }
        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e) { drag = null; ReleaseMouseCapture(); }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (drag.HasValue && IsMouseCaptured)
            {
                Point p = e.GetPosition(this);
                OX += p.X - drag.Value.X;
                OY += p.Y - drag.Value.Y;
                drag = p;
                InvalidateVisual();
            }
        }

        FormattedText MakeText(string s, double size, bool bold, Brush b)
        {
            return new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                bold ? FaceBold : Face, size, b, cachedDpi);
        }

        void Txt(DrawingContext dc, string s, double x, double y, bool center, bool right, Brush b, double size, bool bold)
        {
            var ft = MakeText(s, size, bold, b);
            if (center) x -= ft.Width / 2; else if (right) x -= ft.Width;
            dc.DrawText(ft, new Point(x, y));
        }

        void Tick(DrawingContext dc, string s, double x, double y, bool center, bool right)
        {
            FormattedText ft;
            if (!tickCache.TryGetValue(s, out ft))
            {
                ft = MakeText(s, 11, false, Brushes.DimGray);
                tickCache[s] = ft;
            }
            if (center) x -= ft.Width / 2; else if (right) x -= ft.Width;
            dc.DrawText(ft, new Point(x, y));
        }

        protected override void OnRender(DrawingContext dc)
        {
            double w = ActualWidth, h = ActualHeight;
            if (w < 1 || h < 1) return;

            double dpi = VisualTreeHelper.GetDpi(this).PixelsPerDip;
            if (dpi != cachedDpi) { cachedDpi = dpi; tickCache.Clear(); }

            dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, w, h));
            if (double.IsNaN(OX)) { OX = w / 2; OY = h / 2; }
            double S = Scale;
            int xmin = (int)Math.Floor(-OX / S) - 1, xmax = (int)Math.Ceiling((w - OX) / S) + 1;
            int ymin = (int)Math.Floor((OY - h) / S) - 1, ymax = (int)Math.Ceiling(OY / S) + 1;

            int step = NiceStep(MinLabelPx / S);
            int ix0 = (int)Math.Floor((double)xmin / step) * step;
            int iy0 = (int)Math.Floor((double)ymin / step) * step;

            var gg = new StreamGeometry();
            using (StreamGeometryContext ctx = gg.Open())
            {
                if (step == 1)
                {
                    for (int i = xmin; i <= xmax; i++)
                    {
                        double sx = OX + (i - 0.5) * S;
                        ctx.BeginFigure(new Point(sx, 0), false, false); ctx.LineTo(new Point(sx, h), true, false);
                    }
                    for (int j = ymin; j <= ymax; j++)
                    {
                        double sy = OY - (j + 0.5) * S;
                        ctx.BeginFigure(new Point(0, sy), false, false); ctx.LineTo(new Point(w, sy), true, false);
                    }
                }
                else
                {
                    for (int i = ix0; i <= xmax; i += step)
                    {
                        double sx = OX + i * S;
                        ctx.BeginFigure(new Point(sx, 0), false, false); ctx.LineTo(new Point(sx, h), true, false);
                    }
                    for (int j = iy0; j <= ymax; j += step)
                    {
                        double sy = OY - j * S;
                        ctx.BeginFigure(new Point(0, sy), false, false); ctx.LineTo(new Point(w, sy), true, false);
                    }
                }
            }
            gg.Freeze();
            dc.DrawGeometry(null, GridPen, gg);

            bool[] pts = Pts;
            if (pts != null)
            {
                int gx0 = Math.Max(xmin, PMinX), gx1 = Math.Min(xmax, PMinX + PW - 1);
                int gy0 = Math.Max(ymin, PMinY), gy1 = Math.Min(ymax, PMinY + PH - 1);
                if (gx0 <= gx1 && gy0 <= gy1)
                {
                    double ps = Math.Max(S, 2.0);
                    if (S >= 2)
                    {
                        var pg = new StreamGeometry();
                        pg.FillRule = FillRule.Nonzero;
                        using (StreamGeometryContext ctx = pg.Open())
                        {
                            for (int y = gy0; y <= gy1; y++)
                            {
                                int rowBase = (y - PMinY) * PW - PMinX;
                                double ty = OY - y * S - ps / 2, by = ty + ps;
                                for (int x = gx0; x <= gx1; x++)
                                {
                                    if (!pts[rowBase + x]) continue;
                                    double lx0 = OX + x * S - ps / 2, lx1 = lx0 + ps;
                                    ctx.BeginFigure(new Point(lx0, ty), true, true);
                                    ctx.LineTo(new Point(lx1, ty), false, false);
                                    ctx.LineTo(new Point(lx1, by), false, false);
                                    ctx.LineTo(new Point(lx0, by), false, false);
                                }
                            }
                        }
                        pg.Freeze();
                        dc.DrawGeometry(PixelBrush, null, pg);
                    }
                    else
                    {
                        int lastSx = int.MinValue, lastSy = int.MinValue;
                        for (int y = gy0; y <= gy1; y++)
                        {
                            int rowBase = (y - PMinY) * PW - PMinX;
                            double sy = OY - y * S;
                            for (int x = gx0; x <= gx1; x++)
                            {
                                if (!pts[rowBase + x]) continue;
                                double sx = OX + x * S;
                                int isx = (int)sx, isy = (int)sy;
                                if (isx == lastSx && isy == lastSy) continue;
                                lastSx = isx; lastSy = isy;
                                dc.DrawRectangle(PixelBrush, null, new Rect(sx - 1, sy - 1, 2, 2));
                            }
                        }
                    }
                }
            }

            if (HasLine)
                dc.DrawLine(IdealPen, new Point(OX + LX1 * S, OY - LY1 * S), new Point(OX + LX2 * S, OY - LY2 * S));
            if (HasCircle)
                dc.DrawEllipse(null, IdealPen, new Point(OX + CCx * S, OY - CCy * S), CR * S, CR * S);

            dc.DrawLine(AxisPen, new Point(0, OY), new Point(w, OY));
            dc.DrawLine(AxisPen, new Point(OX, 0), new Point(OX, h));
            if (OY > 0 && OY < h)
            {
                dc.DrawLine(AxisPen, new Point(w - 1, OY), new Point(w - 10, OY - 4));
                dc.DrawLine(AxisPen, new Point(w - 1, OY), new Point(w - 10, OY + 4));
                Txt(dc, "X", w - 18, OY + 6, false, false, Brushes.Black, 13, true);
            }
            if (OX > 0 && OX < w)
            {
                dc.DrawLine(AxisPen, new Point(OX, 1), new Point(OX - 4, 10));
                dc.DrawLine(AxisPen, new Point(OX, 1), new Point(OX + 4, 10));
                Txt(dc, "Y", OX + 8, 2, false, false, Brushes.Black, 13, true);
            }

            // ----- деления и подписи: 0, 5, 10, ... (шаг зависит от масштаба) -----
            double ly = Clamp(OY + 4, 0, h - 16), lx = Clamp(OX - 6, 20, w - 4);
            var tg = new StreamGeometry();
            using (StreamGeometryContext ctx = tg.Open())
            {
                for (int i = ix0; i <= xmax; i += step)
                {
                    double sx = OX + i * S;
                    ctx.BeginFigure(new Point(sx, OY - 3), false, false); ctx.LineTo(new Point(sx, OY + 3), true, false);
                }
                for (int j = iy0; j <= ymax; j += step)
                {
                    double sy = OY - j * S;
                    ctx.BeginFigure(new Point(OX - 3, sy), false, false); ctx.LineTo(new Point(OX + 3, sy), true, false);
                }
            }
            tg.Freeze();
            dc.DrawGeometry(null, AxisPen, tg);

            for (int i = ix0; i <= xmax; i += step)
                if (i != 0) Tick(dc, i.ToString(), OX + i * S, ly, true, false);
            for (int j = iy0; j <= ymax; j += step)
                if (j != 0) Tick(dc, j.ToString(), lx, OY - j * S - 8, false, true);
            Tick(dc, "0", lx, ly, false, true);
        }
    }
}