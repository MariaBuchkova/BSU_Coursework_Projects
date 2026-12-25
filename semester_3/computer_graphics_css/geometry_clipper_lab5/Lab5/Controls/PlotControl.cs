using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Lab5
{
    public sealed class PlotSeries
    {
        public string Name = "";
        public List<double> X = new List<double>(), Y = new List<double>();
        public Color Color;
    }

    public sealed class PlotControl : FrameworkElement
    {
        string title = "", xLabel = "", yLabel = "";
        List<PlotSeries> series = new List<PlotSeries>();

        public PlotControl() { MinWidth = 520; MinHeight = 320; }

        public void SetData(string t, string x, string y, List<PlotSeries> s)
        {
            title = t; xLabel = x; yLabel = y; series = s;
            InvalidateVisual();
        }

        FormattedText Make(string s, bool bold, Brush br)
        {
            return new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface(new FontFamily("Segoe UI"), FontStyles.Normal, bold ? FontWeights.Bold : FontWeights.Normal, FontStretches.Normal),
                12, br, VisualTreeHelper.GetDpi(this).PixelsPerDip);
        }

        static string Num(double v, int digits) { return v.ToString("G" + digits, CultureInfo.InvariantCulture); }

        protected override void OnRender(DrawingContext dc)
        {
            double W = ActualWidth, H = ActualHeight;
            dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, W, H));

            var t = Make(title, true, Brushes.Black);
            dc.DrawText(t, new Point((W - t.Width) / 2, 6));

            double xmin = 1e300, xmax = -1e300, ymax = 0;
            foreach (PlotSeries s in series)
            {
                foreach (double v in s.X) { xmin = Math.Min(xmin, v); xmax = Math.Max(xmax, v); }
                foreach (double v in s.Y) ymax = Math.Max(ymax, v);
            }
            if (xmin > xmax || ymax <= 0) return;
            if (xmax - xmin < 1e-12) xmax = xmin + 1;

            const double left = 64, right = 20, top = 36, bottom = 52;
            Rect area = new Rect(left, top, Math.Max(10, W - left - right), Math.Max(10, H - top - bottom));
            double ystep = ViewUtil.NiceStep(ymax / 5);
            double ytop = Math.Ceiling(ymax / ystep) * ystep;

            Func<double, double> sx = v => area.Left + (v - xmin) / (xmax - xmin) * area.Width;
            Func<double, double> sy = v => area.Bottom - v / ytop * area.Height;

            Pen grid = new Pen(new SolidColorBrush(Color.FromRgb(225, 225, 225)), 1);

            for (double v = 0; v <= ytop + ystep / 2; v += ystep)
            {
                dc.DrawLine(grid, new Point(area.Left, sy(v)), new Point(area.Right, sy(v)));
                var ft = Make(Num(v, 5), false, Brushes.Black);
                dc.DrawText(ft, new Point(left - 6 - ft.Width, sy(v) - ft.Height / 2));
            }
            if (series.Count > 0)
            {
                List<double> xs = series[0].X;
                int every = Math.Max(1, xs.Count / 10);
                for (int i = 0; i < xs.Count; i += every)
                {
                    dc.DrawLine(grid, new Point(sx(xs[i]), area.Top), new Point(sx(xs[i]), area.Bottom));
                    var ft = Make(Num(xs[i], 6), false, Brushes.Black);
                    dc.DrawText(ft, new Point(sx(xs[i]) - ft.Width / 2, area.Bottom + 4));
                }
            }
            dc.DrawRectangle(null, new Pen(Brushes.Black, 1.4), area);

            var xl = Make(xLabel, false, Brushes.Black);
            dc.DrawText(xl, new Point(area.Left + (area.Width - xl.Width) / 2, H - 22));
            var yl = Make(yLabel, false, Brushes.Black);
            double midY = area.Top + area.Height / 2;
            dc.PushTransform(new RotateTransform(-90, 14, midY));
            dc.DrawText(yl, new Point(14 - yl.Width / 2, midY - yl.Height / 2));
            dc.Pop();

            double ly = area.Top + 8;
            foreach (PlotSeries s in series)
            {
                var brush = new SolidColorBrush(s.Color);
                var pen = new Pen(brush, 2.2);
                var pts = new List<Point>();
                for (int i = 0; i < s.X.Count; i++) pts.Add(new Point(sx(s.X[i]), sy(s.Y[i])));
                for (int i = 1; i < pts.Count; i++) dc.DrawLine(pen, pts[i - 1], pts[i]);
                foreach (Point p in pts) dc.DrawEllipse(brush, null, p, 3.2, 3.2);

                dc.DrawLine(new Pen(brush, 3), new Point(area.Right - 190, ly), new Point(area.Right - 168, ly));
                var nm = Make(s.Name, false, Brushes.Black);
                dc.DrawText(nm, new Point(area.Right - 162, ly - nm.Height / 2));
                ly += 16;
            }
        }

        public BitmapSource Snapshot()
        {
            int w = Math.Max(1, (int)ActualWidth), h = Math.Max(1, (int)ActualHeight);
            var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(this);
            return rtb;
        }
    }
}
