using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Lab5.Geo;

namespace Lab5
{
    public enum ClipMode { MidPoint, SutherlandCohen, CyrusBeck, PolyWindow, PolyConvex, BigData }

    /// Холст: сетка, окно, фигуры, результаты, мышь. Аналог Canvas из Qt-версии.
    public sealed class ClipCanvas : FrameworkElement
    {
        static readonly Color kWindowColor = Color.FromRgb(230, 126, 34);
        static readonly Color kSourceColor = Color.FromRgb(60, 105, 210);
        static readonly Color kResultColor = Color.FromRgb(22, 160, 80);

        public event Action<string> StatsChanged;
        public event Action<string> CursorMoved;
        public event Action<string> Notice;

        // ---- состояние ----
        ClipMode mode = ClipMode.MidPoint;
        SceneData scene = new SceneData();

        // результаты для режимов с малым числом объектов
        readonly List<Segment> visible = new List<Segment>();
        readonly OpStats stMP = new OpStats(), stSC = new OpStats(), stCB = new OpStats();
        int mismatches, rejected;
        bool prefilter;
        bool convexOk = true;
        readonly ConvexClipper convex = new ConvexClipper();
        WAResult wa = new WAResult();

        // вид
        double scale = 40;
        Point origin;
        bool needFit = true;

        // перетаскивание
        enum HitKind { None, WinCorner, WinBody, ClipVertex, ClipBody, SegPoint, RingPoint }
        struct Hit { public HitKind Kind; public int I, J; }
        enum DragKind { NoDrag, Pan, MoveObject }
        DragKind drag = DragKind.NoDrag;
        Hit hit;
        Point lastPos;
        Pt pressWorld;
        Box savedWindow;
        List<Pt> savedClipper = new List<Pt>();
        Pt fixedCorner;

        // большие данные
        Segment[] big = new Segment[0];
        readonly Quadtree tree = new Quadtree();
        Box bigArea = new Box(0, 0, 1000, 1000);
        Box bigWindow = new Box(440, 460, 560, 540);
        readonly List<Segment> bigVisible = new List<Segment>();
        readonly QueryStats qs = new QueryStats();
        bool useTree = true, animate, showAll;
        int dynPerFrame, treeDepth = 8, treeCap = 32;
        double queryMs, updateMs, buildMs, drawMs, fps, animT;
        Pt animBase = new Pt(500, 500);
        readonly Stopwatch clock = new Stopwatch(), paintClock = new Stopwatch(), statClock = new Stopwatch();
        readonly Random rng = new Random(2024);
        bool hooked;

        // растр для режима больших данных
        WriteableBitmap bmp;
        int[] pix;
        int bw, bh;

        public ClipCanvas()
        {
            Focusable = true;
            ClipToBounds = true;
            MinWidth = 480; MinHeight = 360;

            scene.Window = new Box(-4, -3, 5, 4);
            scene.Segments = new List<Segment>
            {
                new Segment(-6, -1, 7, 2),   new Segment(-2, -2, 3, 3),  new Segment(-7, 5, -1, 6),
                new Segment(-5, -4, 6, 5),   new Segment(0, -6, 0, 6),   new Segment(6, -2, 8, 3),
                new Segment(-4, -3, 5, -3),  new Segment(-3, 6, 2, 1),   new Segment(1, 1, 1, 1),
            };
            FillDefaultClipper();
            Recompute();
        }

        void FillDefaultClipper()
        {
            scene.ClipperPoly = new List<Pt>();
            for (int i = 0; i < 6; i++)
                scene.ClipperPoly.Add(new Pt(4 * Math.Cos(i * Math.PI / 3), 0.5 + 4 * Math.Sin(i * Math.PI / 3)));
        }

        // ---------------------------------------------------------------- свойства

        public ClipMode Mode { get { return mode; } }
        public SceneData Scene { get { return scene; } }
        public int BigCount { get { return big.Length; } }

        public void SetMode(ClipMode m)
        {
            mode = m;
            drag = DragKind.NoDrag;
            Recompute();
            RefreshTimer();
            FitView();
            InvalidateVisual();
        }

        public void SetScene(SceneData s)
        {
            scene = s;
            if (scene.ClipperPoly.Count == 0) FillDefaultClipper();
            Recompute();
            FitView();
            InvalidateVisual();
        }

        public bool UseTree { get { return useTree; } set { useTree = value; InvalidateVisual(); } }
        public bool ShowAll { get { return showAll; } set { showAll = value; InvalidateVisual(); } }
        public bool Prefilter { get { return prefilter; } set { prefilter = value; Recompute(); } }

        public void SetAnimate(bool on)
        {
            animate = on;
            fps = 0;
            RefreshTimer();
            InvalidateVisual();
        }

        public void SetDynamicPerFrame(int k)
        {
            dynPerFrame = k;
            RefreshTimer();
        }

        protected override void OnRenderSizeChanged(SizeChangedInfo sizeInfo)
        {
            base.OnRenderSizeChanged(sizeInfo);
            if (needFit && ActualWidth > 0) FitView();
        }

        bool UsesWindow { get { return mode != ClipMode.CyrusBeck && mode != ClipMode.PolyConvex; } }
        bool SegmentMode { get { return mode == ClipMode.MidPoint || mode == ClipMode.SutherlandCohen || mode == ClipMode.CyrusBeck; } }

        Box Win
        {
            get { return mode == ClipMode.BigData ? bigWindow : scene.Window; }
            set { if (mode == ClipMode.BigData) bigWindow = value; else scene.Window = value; }
        }

        Point ToScreen(Pt p) { return new Point(origin.X + p.X * scale, origin.Y - p.Y * scale); }
        Pt ToWorld(Point s) { return new Pt((s.X - origin.X) / scale, (origin.Y - s.Y) / scale); }

        public void FitView()
        {
            if (ActualWidth < 2 || ActualHeight < 2) { needFit = true; return; }
            needFit = false;

            double xmin = 1e300, ymin = 1e300, xmax = -1e300, ymax = -1e300;
            Action<Pt> add = p =>
            {
                xmin = Math.Min(xmin, p.X); xmax = Math.Max(xmax, p.X);
                ymin = Math.Min(ymin, p.Y); ymax = Math.Max(ymax, p.Y);
            };
            if (mode == ClipMode.BigData)
            {
                add(new Pt(bigArea.Xmin, bigArea.Ymin));
                add(new Pt(bigArea.Xmax, bigArea.Ymax));
            }
            else
            {
                if (UsesWindow)
                {
                    add(new Pt(Win.Xmin, Win.Ymin));
                    add(new Pt(Win.Xmax, Win.Ymax));
                }
                else foreach (Pt p in scene.ClipperPoly) add(p);
                if (SegmentMode)
                {
                    foreach (Segment s in scene.Segments) { add(s.A); add(s.B); }
                }
                else
                {
                    foreach (List<Pt> r in scene.Polygons) foreach (Pt p in r) add(p);
                }
            }
            if (xmin > xmax) { xmin = ymin = -10; xmax = ymax = 10; }
            double bw2 = Math.Max(xmax - xmin, 1e-3), bh2 = Math.Max(ymax - ymin, 1e-3);
            bw2 *= 1.16; bh2 *= 1.16;
            scale = Math.Min(ActualWidth / bw2, ActualHeight / bh2);
            double cx = (xmin + xmax) / 2, cy = (ymin + ymax) / 2;
            origin = new Point(ActualWidth / 2.0 - cx * scale, ActualHeight / 2.0 + cy * scale);
            InvalidateVisual();
        }

        // ---------------------------------------------------------------- вычисления

        static string F(double v, int d) { return v.ToString("F" + d, CultureInfo.InvariantCulture); }

        // средняя точка находит границу с точностью до minLen и допуска ε, поэтому сравниваем с запасом
        static bool SameSeg(Segment a, Segment b)
        {
            const double tol = 1e-4;
            return Math.Abs(a.A.X - b.A.X) < tol && Math.Abs(a.A.Y - b.A.Y) < tol &&
                   Math.Abs(a.B.X - b.B.X) < tol && Math.Abs(a.B.Y - b.B.Y) < tol;
        }

        void Recompute()
        {
            visible.Clear();
            stMP.Reset(); stSC.Reset(); stCB.Reset();
            mismatches = 0; rejected = 0;
            wa = new WAResult();
            convexOk = true;

            switch (mode)
            {
                case ClipMode.MidPoint:
                case ClipMode.SutherlandCohen:
                    foreach (Segment s in scene.Segments)
                    {
                        if (prefilter && SegmentClip.AabbOutside(s, scene.Window)) { rejected++; continue; }
                        Segment a, b;
                        bool v1 = SegmentClip.ClipMidPoint(s, scene.Window, out a, stMP);
                        bool v2 = SegmentClip.ClipSutherlandCohen(s, scene.Window, out b, stSC);
                        if (v1 != v2 || (v1 && !SameSeg(a, b))) mismatches++;
                        if (mode == ClipMode.MidPoint && v1) visible.Add(a);
                        if (mode == ClipMode.SutherlandCohen && v2) visible.Add(b);
                    }
                    break;
                case ClipMode.CyrusBeck:
                    convexOk = convex.Set(scene.ClipperPoly);
                    if (convexOk)
                    {
                        Pt v0 = convex.Vertices[0];
                        Box box = new Box(v0.X, v0.Y, v0.X, v0.Y);
                        foreach (Pt pt in convex.Vertices)
                            box = new Box(Math.Min(box.Xmin, pt.X), Math.Min(box.Ymin, pt.Y),
                                          Math.Max(box.Xmax, pt.X), Math.Max(box.Ymax, pt.Y));
                        foreach (Segment s in scene.Segments)
                        {
                            if (prefilter && SegmentClip.AabbOutside(s, box)) { rejected++; continue; }
                            Segment a;
                            if (convex.Clip(s, out a, stCB)) visible.Add(a);
                        }
                    }
                    break;
                case ClipMode.PolyWindow:
                    {
                        Box w = scene.Window;
                        var r = new List<Pt> { new Pt(w.Xmin, w.Ymin), new Pt(w.Xmax, w.Ymin), new Pt(w.Xmax, w.Ymax), new Pt(w.Xmin, w.Ymax) };
                        wa = PolygonClip.WeilerAtherton(scene.Polygons, r);
                        break;
                    }
                case ClipMode.PolyConvex:
                    convexOk = convex.Set(scene.ClipperPoly);
                    if (convexOk) wa = PolygonClip.WeilerAtherton(scene.Polygons, scene.ClipperPoly);
                    break;
                case ClipMode.BigData:
                    break;
            }

            if (mode == ClipMode.BigData) { InvalidateVisual(); return; }
            if (!convexOk && Notice != null) Notice("Отсекатель должен быть выпуклым многоугольником");

            string text;
            if (SegmentMode) text = SegmentStatsText();
            else
            {
                text = "Контуров в subject: " + scene.Polygons.Count + "\n";
                text += "Точек пересечения: " + wa.Intersections + "\n";
                text += "Точек входа: " + wa.EntryPoints.Count + ", точек выхода: " + wa.ExitPoints.Count + "\n";
                text += "Контуров результата: " + wa.Contours.Count + "\n";
                text += "Площадь результата: " + F(PolygonClip.EvenOddArea(wa.Contours), 4) + "\n";
                text += "(зелёные точки - вход, красные - выход)";
            }
            if (StatsChanged != null) StatsChanged(text);
            InvalidateVisual();
        }

        string SegmentStatsText()
        {
            string t = "Отрезков: " + scene.Segments.Count + ", видимых: " + visible.Count + "\n";
            t += "Точность сравнений ε = 1e-7\n";
            if (prefilter) t += "Отброшено габаритом (AABB) до отсечения: " + rejected + "\n";
            t += "\n";
            t += "Арифметические операции на всех отрезках:\n";
            if (mode == ClipMode.CyrusBeck)
            {
                t += "Сайрус-Бек (" + convex.Vertices.Count + " рёбер): умн. " + stCB.Mul + ", дел. " + stCB.Div + ", всего " + stCB.Heavy + "\n";
                return t;
            }
            t += "Средняя точка: делений " + stMP.Splits + ", сложений " + stMP.Add + ", умн. " + stMP.Mul + ", дел. " + stMP.Div +
                 " (деление на 2 - сдвиг)\n";
            t += "Сазерленд-Коэн (контроль): умн. " + stSC.Mul + ", дел. " + stSC.Div + ", всего " + stSC.Heavy + "\n";
            t += "Средняя точка обходится без умножений и делений вещественных чисел\n";
            t += "Расхождений результатов СТ и СК: " + mismatches;
            return t;
        }

        // ---------------------------------------------------------------- рисование

        static Pen MakePen(Color c, double w)
        {
            var p = new Pen(new SolidColorBrush(c), w);
            return p;
        }

        void Txt(DrawingContext dc, string s, double x, double yBaseline, Color c)
        {
            var ft = new FormattedText(s, CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                new Typeface("Segoe UI"), 12, new SolidColorBrush(c), VisualTreeHelper.GetDpi(this).PixelsPerDip);
            dc.DrawText(ft, new Point(x, yBaseline - ft.Baseline));
        }

        void DrawGrid(DrawingContext dc)
        {
            double W = ActualWidth, H = ActualHeight;
            double step = ViewUtil.NiceStep(80.0 / scale);
            Pt lo = ToWorld(new Point(0, H)), hi = ToWorld(new Point(W, 0));
            long i0 = (long)Math.Floor(lo.X / step), i1 = (long)Math.Ceiling(hi.X / step);
            long j0 = (long)Math.Floor(lo.Y / step), j1 = (long)Math.Ceiling(hi.Y / step);
            if (i1 - i0 > 400 || j1 - j0 > 400) return;

            Pen grid = MakePen(Color.FromRgb(228, 228, 228), 1);
            for (long i = i0; i <= i1; i++)
            {
                double sx = ToScreen(new Pt(i * step, 0)).X;
                dc.DrawLine(grid, new Point(sx, 0), new Point(sx, H));
            }
            for (long j = j0; j <= j1; j++)
            {
                double sy = ToScreen(new Pt(0, j * step)).Y;
                dc.DrawLine(grid, new Point(0, sy), new Point(W, sy));
            }

            Pen axis = MakePen(Color.FromRgb(60, 60, 60), 1.6);
            double ax = origin.X, ay = origin.Y;
            if (ay >= 0 && ay <= H)
            {
                dc.DrawLine(axis, new Point(0, ay), new Point(W, ay));
                dc.DrawLine(axis, new Point(W - 9, ay - 4), new Point(W, ay));
                dc.DrawLine(axis, new Point(W - 9, ay + 4), new Point(W, ay));
                Txt(dc, "x", W - 14, ay - 8, Color.FromRgb(60, 60, 60));
            }
            if (ax >= 0 && ax <= W)
            {
                dc.DrawLine(axis, new Point(ax, 0), new Point(ax, H));
                dc.DrawLine(axis, new Point(ax - 4, 9), new Point(ax, 0));
                dc.DrawLine(axis, new Point(ax + 4, 9), new Point(ax, 0));
                Txt(dc, "y", ax + 8, 12, Color.FromRgb(60, 60, 60));
            }

            // подписи делений прижимаем к оси или к краю окна
            Color tc = Color.FromRgb(70, 70, 70);
            Pen tick = MakePen(tc, 1);
            double labelY = Math.Max(14.0, Math.Min(ay + 14, H - 6));
            double labelX = Math.Max(4.0, Math.Min(ax + 5, W - 56));
            for (long i = i0; i <= i1; i++)
            {
                double sx = ToScreen(new Pt(i * step, 0)).X;
                dc.DrawLine(tick, new Point(sx, labelY - 12), new Point(sx, labelY - 8));
                Txt(dc, (i * step).ToString("G8", CultureInfo.InvariantCulture), sx + 3, labelY, tc);
            }
            for (long j = j0; j <= j1; j++)
            {
                if (j == 0) continue;
                double sy = ToScreen(new Pt(0, j * step)).Y;
                Txt(dc, (j * step).ToString("G8", CultureInfo.InvariantCulture), labelX, sy - 3, tc);
            }
            Txt(dc, "1 клетка = " + step.ToString("G6", CultureInfo.InvariantCulture), 8, H - 8, tc);
        }

        void DrawLegend(DrawingContext dc)
        {
            var items = new List<Tuple<Color, string>>
            {
                Tuple.Create(kWindowColor, UsesWindow ? "отсекающее окно" : "выпуклый отсекатель"),
                Tuple.Create(kSourceColor, "исходные"),
                Tuple.Create(kResultColor, "видимые части"),
            };
            double y = 16;
            foreach (var it in items)
            {
                dc.DrawLine(MakePen(it.Item1, 3), new Point(10, y - 4), new Point(30, y - 4));
                Txt(dc, it.Item2, 36, y, Color.FromRgb(40, 40, 40));
                y += 16;
            }
        }

        void DrawWindowOrClipper(DrawingContext dc)
        {
            Brush fill = new SolidColorBrush(Color.FromArgb(28, kWindowColor.R, kWindowColor.G, kWindowColor.B));
            if (UsesWindow)
            {
                Point tl = ToScreen(new Pt(Win.Xmin, Win.Ymax));
                Point br = ToScreen(new Pt(Win.Xmax, Win.Ymin));
                dc.DrawRectangle(fill, MakePen(kWindowColor, 2.5), new Rect(tl, br));
            }
            else
            {
                dc.DrawGeometry(fill, MakePen(convexOk ? kWindowColor : Color.FromRgb(200, 30, 30), 2.5),
                                PolyGeometry(scene.ClipperPoly));
            }
        }

        Geometry PolyGeometry(List<Pt> pts)
        {
            var g = new StreamGeometry();
            if (pts.Count < 2) return g;
            using (var c = g.Open())
            {
                c.BeginFigure(ToScreen(pts[0]), true, true);
                var list = new List<Point>();
                for (int i = 1; i < pts.Count; i++) list.Add(ToScreen(pts[i]));
                c.PolyLineTo(list, true, false);
            }
            return g;
        }

        void DrawHandles(DrawingContext dc)
        {
            Pen wp = MakePen(kWindowColor, 2);
            if (UsesWindow)
            {
                Box w = Win;
                Pt[] c = { new Pt(w.Xmin, w.Ymin), new Pt(w.Xmax, w.Ymin), new Pt(w.Xmax, w.Ymax), new Pt(w.Xmin, w.Ymax) };
                foreach (Pt pt in c)
                {
                    Point s = ToScreen(pt);
                    dc.DrawRectangle(Brushes.White, wp, new Rect(s.X - 4, s.Y - 4, 8, 8));
                }
            }
            else
            {
                foreach (Pt pt in scene.ClipperPoly) dc.DrawEllipse(Brushes.White, wp, ToScreen(pt), 5, 5);
            }
            if (mode == ClipMode.BigData) return;

            Pen sp = MakePen(kSourceColor, 1.5);
            if (SegmentMode)
            {
                if (scene.Segments.Count > 300) return;
                foreach (Segment s in scene.Segments)
                {
                    dc.DrawEllipse(Brushes.White, sp, ToScreen(s.A), 3.5, 3.5);
                    dc.DrawEllipse(Brushes.White, sp, ToScreen(s.B), 3.5, 3.5);
                }
            }
            else
            {
                foreach (List<Pt> r in scene.Polygons)
                    foreach (Pt pt in r) dc.DrawEllipse(Brushes.White, sp, ToScreen(pt), 3.5, 3.5);
            }
        }

        static bool IsPoint(Segment s) { return G.SamePoint(s.A, s.B); }

        void DrawSegmentsScene(DrawingContext dc)
        {
            Pen dashed = MakePen(kSourceColor, 1.3);
            dashed.DashStyle = DashStyles.Dash;
            foreach (Segment s in scene.Segments)
            {
                if (IsPoint(s)) dc.DrawEllipse(null, dashed, ToScreen(s.A), 2.5, 2.5);
                else dc.DrawLine(dashed, ToScreen(s.A), ToScreen(s.B));
            }
            DrawWindowOrClipper(dc);

            Pen res = MakePen(kResultColor, 3.4);
            res.StartLineCap = PenLineCap.Round; res.EndLineCap = PenLineCap.Round;
            Brush resBrush = new SolidColorBrush(kResultColor);
            foreach (Segment s in visible)
            {
                if (IsPoint(s)) dc.DrawEllipse(resBrush, null, ToScreen(s.A), 4.5, 4.5);
                else dc.DrawLine(res, ToScreen(s.A), ToScreen(s.B));
            }
            DrawHandles(dc);
        }

        void DrawRings(DrawingContext dc, List<List<Pt>> rings, Pen pen, Brush brush)
        {
            var g = new StreamGeometry { FillRule = FillRule.EvenOdd };
            using (var c = g.Open())
            {
                foreach (List<Pt> r in rings)
                {
                    if (r.Count < 2) continue;
                    c.BeginFigure(ToScreen(r[0]), true, true);
                    var list = new List<Point>();
                    for (int i = 1; i < r.Count; i++) list.Add(ToScreen(r[i]));
                    c.PolyLineTo(list, true, false);
                }
            }
            dc.DrawGeometry(brush, pen, g);
        }

        void DrawPolygonsScene(DrawingContext dc)
        {
            DrawRings(dc, scene.Polygons, MakePen(kSourceColor, 1.6),
                      new SolidColorBrush(Color.FromArgb(40, kSourceColor.R, kSourceColor.G, kSourceColor.B)));
            DrawWindowOrClipper(dc);
            DrawRings(dc, wa.Contours, MakePen(kResultColor, 3.2),
                      new SolidColorBrush(Color.FromArgb(110, kResultColor.R, kResultColor.G, kResultColor.B)));

            Pen white = MakePen(Colors.White, 1);
            Brush green = new SolidColorBrush(Color.FromRgb(30, 150, 60)), red = new SolidColorBrush(Color.FromRgb(210, 40, 40));
            foreach (Pt pt in wa.EntryPoints) dc.DrawEllipse(green, white, ToScreen(pt), 5, 5);
            foreach (Pt pt in wa.ExitPoints) dc.DrawEllipse(red, white, ToScreen(pt), 5, 5);
            DrawHandles(dc);
        }

        static int Argb(byte r, byte g, byte b) { return unchecked((int)(0xFF000000u | ((uint)r << 16) | ((uint)g << 8) | b)); }

        // отрезок мира -> растр (с отсечением по экрану, чтобы не рисовать за пределами)
        void RasterSegment(Segment s, Box screen, int color, int dx)
        {
            Point a = ToScreen(s.A), b = ToScreen(s.B);
            Segment sc, o;
            sc = new Segment(a.X, a.Y, b.X, b.Y);
            if (!SegmentClip.ClipMidPoint(sc, screen, out o, null, 0.25)) return;
            Raster.Line(pix, bw, bh, o.A.X, o.A.Y, o.B.X, o.B.Y, color);
            if (dx != 0) Raster.Line(pix, bw, bh, o.A.X + dx, o.A.Y, o.B.X + dx, o.B.Y, color);
        }

        void DrawBig(DrawingContext dc)
        {
            // запрос к базе: дерево или перебор
            var sw = Stopwatch.StartNew();
            if (useTree) tree.ClipWindow(bigWindow, bigVisible, null, qs);
            else Quadtree.ClipBruteForce(big, bigWindow, bigVisible, qs);
            queryMs = sw.Elapsed.TotalMilliseconds;

            int w = (int)ActualWidth, h = (int)ActualHeight;
            if (w >= 2 && h >= 2)
            {
                if (bmp == null || bw != w || bh != h)
                {
                    bw = w; bh = h;
                    pix = new int[w * h];
                    bmp = new WriteableBitmap(w, h, 96, 96, PixelFormats.Pbgra32, null);
                }
                else Array.Clear(pix, 0, pix.Length);

                Box screen = new Box(0, 0, w - 1, h - 1);
                if (showAll)
                {
                    int c = Argb(185, 200, 235);
                    for (int i = 0; i < big.Length; i++) RasterSegment(big[i], screen, c, 0);
                }
                int green = Argb(kResultColor.R, kResultColor.G, kResultColor.B);
                for (int i = 0; i < bigVisible.Count; i++) RasterSegment(bigVisible[i], screen, green, 1);

                bmp.WritePixels(new Int32Rect(0, 0, w, h), pix, w * 4, 0);
                dc.DrawImage(bmp, new Rect(0, 0, w, h));
            }
            DrawWindowOrClipper(dc);

            // граница области данных
            Pen dot = MakePen(Color.FromRgb(120, 120, 120), 1);
            dot.DashStyle = DashStyles.Dot;
            dc.DrawRectangle(null, dot, new Rect(ToScreen(new Pt(bigArea.Xmin, bigArea.Ymax)), ToScreen(new Pt(bigArea.Xmax, bigArea.Ymin))));
            DrawHandles(dc);
        }

        protected override void OnRender(DrawingContext dc)
        {
            var total = Stopwatch.StartNew();
            dc.DrawRectangle(Brushes.White, null, new Rect(0, 0, ActualWidth, ActualHeight));
            DrawGrid(dc);
            if (mode == ClipMode.BigData) DrawBig(dc);
            else if (SegmentMode) DrawSegmentsScene(dc);
            else DrawPolygonsScene(dc);
            DrawLegend(dc);

            drawMs = total.Elapsed.TotalMilliseconds;
            if (mode != ClipMode.BigData) return;

            if (paintClock.IsRunning)
            {
                double dt = paintClock.Elapsed.TotalMilliseconds;
                if (animate && dt > 0) fps = fps <= 0 ? 1000.0 / dt : 0.9 * fps + 0.1 * (1000.0 / dt);
            }
            paintClock.Restart();

            if (!statClock.IsRunning || statClock.ElapsedMilliseconds > 150)
            {
                statClock.Restart();
                string t = "Отрезков в базе: " + big.Length + "\n";
                if (useTree)
                    t += "Метод: квадродерево (глубина " + treeDepth + ", лист " + treeCap + ", узлов " + tree.NodeCount +
                         ", реально " + tree.MaxDepthReached + ")\n";
                else t += "Метод: полный перебор O(N)\n";
                t += "Построение дерева: " + F(buildMs, 0) + " мс\n";
                t += "Запрос (отсечение): " + F(queryMs, 3) + " мс\n";
                t += "Посещено узлов: " + qs.NodesVisited + "\n";
                t += "Отброшено по габариту (AABB): " + qs.AabbRejected + "\n";
                t += "Дошло до отсечения: " + qs.Candidates + ", видимых: " + qs.Visible + "\n";
                t += "Отрисовка: " + F(drawMs - queryMs, 2) + " мс\n";
                double frame = drawMs;
                if (dynPerFrame > 0) t += "Обновление " + dynPerFrame + " отрезков/кадр: " + F(updateMs, 2) + " мс\n";
                t += "Кадр: " + F(frame, 2) + " мс, запас до " + F(frame > 0 ? 1000.0 / frame : 0, 0) + " FPS\n";
                if (animate) t += "Измеренный FPS: " + F(fps, 1);
                string text = t;
                Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() =>
                {
                    if (StatsChanged != null) StatsChanged(text);
                }));
            }
        }

        // ---------------------------------------------------------------- мышь

        Hit HitTest(Point pos)
        {
            const double R = 9;
            Func<Pt, bool> near = pt =>
            {
                Point s = ToScreen(pt);
                return Math.Sqrt((s.X - pos.X) * (s.X - pos.X) + (s.Y - pos.Y) * (s.Y - pos.Y)) <= R;
            };
            var h = new Hit { Kind = HitKind.None };
            if (UsesWindow)
            {
                Box w = Win;
                Pt[] c = { new Pt(w.Xmin, w.Ymin), new Pt(w.Xmax, w.Ymin), new Pt(w.Xmax, w.Ymax), new Pt(w.Xmin, w.Ymax) };
                for (int i = 0; i < 4; i++)
                    if (near(c[i])) { h.Kind = HitKind.WinCorner; h.I = i; return h; }
            }
            else
            {
                for (int i = 0; i < scene.ClipperPoly.Count; i++)
                    if (near(scene.ClipperPoly[i])) { h.Kind = HitKind.ClipVertex; h.I = i; return h; }
            }
            if (mode != ClipMode.BigData)
            {
                if (SegmentMode)
                {
                    for (int i = 0; i < scene.Segments.Count; i++)
                    {
                        if (near(scene.Segments[i].A)) { h.Kind = HitKind.SegPoint; h.I = i; h.J = 0; return h; }
                        if (near(scene.Segments[i].B)) { h.Kind = HitKind.SegPoint; h.I = i; h.J = 1; return h; }
                    }
                }
                else
                {
                    for (int r = 0; r < scene.Polygons.Count; r++)
                        for (int k = 0; k < scene.Polygons[r].Count; k++)
                            if (near(scene.Polygons[r][k])) { h.Kind = HitKind.RingPoint; h.I = r; h.J = k; return h; }
                }
            }
            Pt wp = ToWorld(pos);
            if (UsesWindow)
            {
                Box w = Win;
                if (wp.X >= w.Xmin && wp.X <= w.Xmax && wp.Y >= w.Ymin && wp.Y <= w.Ymax) h.Kind = HitKind.WinBody;
            }
            else if (scene.ClipperPoly.Count >= 3 &&
                     PolygonClip.ClassifyEvenOdd(new List<List<Pt>> { scene.ClipperPoly }, wp) >= 0)
            {
                h.Kind = HitKind.ClipBody;
            }
            return h;
        }

        protected override void OnMouseDown(MouseButtonEventArgs e)
        {
            Focus();
            Point pos = e.GetPosition(this);
            lastPos = pos;
            if (e.ChangedButton == MouseButton.Middle || e.ChangedButton == MouseButton.Right)
            {
                drag = DragKind.Pan;
                Cursor = Cursors.ScrollAll;
                CaptureMouse();
                return;
            }
            if (e.ChangedButton != MouseButton.Left) return;

            if (e.ClickCount == 2 && DoubleClick(pos)) return;

            Pt wp = ToWorld(pos);
            Hit h = HitTest(pos);

            if (h.Kind == HitKind.None && mode != ClipMode.BigData)
            {
                bool shift = (Keyboard.Modifiers & ModifierKeys.Shift) != 0;
                bool ctrl = (Keyboard.Modifiers & ModifierKeys.Control) != 0;
                if (SegmentMode && shift)
                {
                    scene.Segments.Add(new Segment(wp, wp));
                    h.Kind = HitKind.SegPoint;
                    h.I = scene.Segments.Count - 1;
                    h.J = 1;
                }
                else if (!SegmentMode && (shift || ctrl))
                {
                    // Shift: ещё одна вершина в последний контур, Ctrl: новый контур
                    if (scene.Polygons.Count == 0 || ctrl) scene.Polygons.Add(new List<Pt>());
                    scene.Polygons[scene.Polygons.Count - 1].Add(wp);
                    h.Kind = HitKind.RingPoint;
                    h.I = scene.Polygons.Count - 1;
                    h.J = scene.Polygons[scene.Polygons.Count - 1].Count - 1;
                }
            }

            CaptureMouse();
            if (h.Kind == HitKind.None)
            {
                drag = DragKind.Pan;
                Cursor = Cursors.ScrollAll;
                return;
            }
            drag = DragKind.MoveObject;
            hit = h;
            pressWorld = wp;
            savedWindow = Win;
            savedClipper = new List<Pt>(scene.ClipperPoly);
            if (h.Kind == HitKind.WinCorner)
            {
                Box w = Win;
                Pt[] c = { new Pt(w.Xmin, w.Ymin), new Pt(w.Xmax, w.Ymin), new Pt(w.Xmax, w.Ymax), new Pt(w.Xmin, w.Ymax) };
                fixedCorner = c[(h.I + 2) % 4];
            }
            Cursor = (h.Kind == HitKind.WinBody || h.Kind == HitKind.ClipBody) ? Cursors.SizeAll : Cursors.Hand;
            ApplyDrag(wp);
        }

        void ApplyDrag(Pt wp)
        {
            double dx = wp.X - pressWorld.X, dy = wp.Y - pressWorld.Y;
            switch (hit.Kind)
            {
                case HitKind.WinCorner:
                    Win = new Box(fixedCorner.X, fixedCorner.Y, wp.X, wp.Y);
                    break;
                case HitKind.WinBody:
                    Win = new Box(savedWindow.Xmin + dx, savedWindow.Ymin + dy, savedWindow.Xmax + dx, savedWindow.Ymax + dy);
                    break;
                case HitKind.ClipVertex:
                    {
                        var r = new List<Pt>(scene.ClipperPoly);
                        r[hit.I] = wp;
                        var test = new ConvexClipper();
                        if (test.Set(r)) scene.ClipperPoly = r;
                        else if (Notice != null) Notice("Отсекатель должен оставаться выпуклым");
                        break;
                    }
                case HitKind.ClipBody:
                    for (int i = 0; i < savedClipper.Count; i++)
                        scene.ClipperPoly[i] = new Pt(savedClipper[i].X + dx, savedClipper[i].Y + dy);
                    break;
                case HitKind.SegPoint:
                    {
                        Segment s = scene.Segments[hit.I];
                        if (hit.J == 0) s.A = wp; else s.B = wp;
                        scene.Segments[hit.I] = s;
                        break;
                    }
                case HitKind.RingPoint:
                    scene.Polygons[hit.I][hit.J] = wp;
                    break;
            }
            Recompute();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            Point pos = e.GetPosition(this);
            Pt wp = ToWorld(pos);
            if (CursorMoved != null)
                CursorMoved("x = " + F(wp.X, 3) + ",  y = " + F(wp.Y, 3));

            if (drag == DragKind.Pan)
            {
                origin = new Point(origin.X + pos.X - lastPos.X, origin.Y + pos.Y - lastPos.Y);
                lastPos = pos;
                InvalidateVisual();
            }
            else if (drag == DragKind.MoveObject)
            {
                ApplyDrag(wp);
            }
            else
            {
                Hit h = HitTest(pos);
                if (h.Kind == HitKind.None) Cursor = Cursors.Arrow;
                else if (h.Kind == HitKind.WinBody || h.Kind == HitKind.ClipBody) Cursor = Cursors.SizeAll;
                else Cursor = Cursors.Hand;
            }
        }

        protected override void OnMouseUp(MouseButtonEventArgs e)
        {
            if (drag == DragKind.MoveObject && mode == ClipMode.BigData)
            {
                // после ручного перемещения анимация продолжается от новой позиции
                double t = animT;
                Pt c = new Pt((bigWindow.Xmin + bigWindow.Xmax) / 2, (bigWindow.Ymin + bigWindow.Ymax) / 2);
                animBase = new Pt(c.X - 260 * Math.Sin(0.6 * t), c.Y - 200 * Math.Sin(0.9 * t));
            }
            drag = DragKind.NoDrag;
            ReleaseMouseCapture();
            Cursor = Cursors.Arrow;
        }

        // двойной щелчок по точке удаляет её; true - событие обработано
        bool DoubleClick(Point pos)
        {
            if (mode == ClipMode.BigData) return false;
            Hit h = HitTest(pos);
            if (h.Kind == HitKind.SegPoint)
            {
                scene.Segments.RemoveAt(h.I);
            }
            else if (h.Kind == HitKind.RingPoint)
            {
                List<Pt> r = scene.Polygons[h.I];
                r.RemoveAt(h.J);
                if (r.Count < 3) scene.Polygons.RemoveAt(h.I);
            }
            else return false;
            drag = DragKind.NoDrag;
            Recompute();
            return true;
        }

        static Pt Centroid(List<Pt> pts)
        {
            Pt c = new Pt();
            if (pts.Count == 0) return c;
            foreach (Pt p in pts) { c.X += p.X; c.Y += p.Y; }
            c.X /= pts.Count; c.Y /= pts.Count;
            return c;
        }

        void ScaleClipper(double f)
        {
            if (UsesWindow)
            {
                Box w = Win;
                double cx = (w.Xmin + w.Xmax) / 2, cy = (w.Ymin + w.Ymax) / 2;
                double hw = (w.Xmax - w.Xmin) / 2 * f, hh = (w.Ymax - w.Ymin) / 2 * f;
                Win = new Box(cx - hw, cy - hh, cx + hw, cy + hh);
            }
            else
            {
                Pt c = Centroid(scene.ClipperPoly);
                for (int i = 0; i < scene.ClipperPoly.Count; i++)
                {
                    Pt pt = scene.ClipperPoly[i];
                    scene.ClipperPoly[i] = new Pt(c.X + (pt.X - c.X) * f, c.Y + (pt.Y - c.Y) * f);
                }
            }
        }

        void ScaleSubject(double f)
        {
            var all = new List<Pt>();
            foreach (Segment s in scene.Segments) { all.Add(s.A); all.Add(s.B); }
            foreach (List<Pt> r in scene.Polygons) all.AddRange(r);
            Pt c = Centroid(all);
            Func<Pt, Pt> sc = pt => new Pt(c.X + (pt.X - c.X) * f, c.Y + (pt.Y - c.Y) * f);
            for (int i = 0; i < scene.Segments.Count; i++)
            {
                Segment s = scene.Segments[i];
                scene.Segments[i] = new Segment(sc(s.A), sc(s.B));
            }
            foreach (List<Pt> r in scene.Polygons)
                for (int i = 0; i < r.Count; i++) r[i] = sc(r[i]);
        }

        protected override void OnMouseWheel(MouseWheelEventArgs e)
        {
            double f = Math.Pow(1.1, e.Delta / 120.0);
            ModifierKeys m = Keyboard.Modifiers;
            if ((m & ModifierKeys.Control) != 0)
            {
                ScaleClipper(f);
                Recompute();
            }
            else if ((m & ModifierKeys.Shift) != 0 && mode != ClipMode.BigData)
            {
                ScaleSubject(f);
                Recompute();
            }
            else
            {
                Point pos = e.GetPosition(this);
                Pt wp = ToWorld(pos);
                scale = Math.Max(1e-4, Math.Min(1e7, scale * f));
                origin = new Point(pos.X - wp.X * scale, pos.Y + wp.Y * scale);
                InvalidateVisual();
            }
            e.Handled = true;
        }

        // ---------------------------------------------------------------- большие данные

        public void GenerateBigData(int n, int depth, int capacity)
        {
            big = SceneIO.RandomSegments(n, bigArea, 20.0, 12345);
            Quadtree.SortSpatially(big, bigArea);
            RebuildTree(depth, capacity);
            if (Notice != null)
                Notice("База из " + n + " отрезков создана, дерево построено за " + F(buildMs, 0) + " мс");
        }

        public void RebuildTree(int depth, int capacity)
        {
            treeDepth = depth;
            treeCap = capacity;
            var sw = Stopwatch.StartNew();
            tree.Build(big, bigArea, depth, capacity);
            buildMs = sw.Elapsed.TotalMilliseconds;
            InvalidateVisual();
        }

        void RefreshTimer()
        {
            bool need = mode == ClipMode.BigData && (animate || dynPerFrame > 0);
            if (need && !hooked)
            {
                clock.Restart();
                CompositionTarget.Rendering += Tick;
                hooked = true;
            }
            else if (!need && hooked)
            {
                CompositionTarget.Rendering -= Tick;
                hooked = false;
            }
        }

        void AnimatePlace()
        {
            double w = bigWindow.Width, h = bigWindow.Height;
            double cx = animBase.X + 260 * Math.Sin(0.6 * animT);
            double cy = animBase.Y + 200 * Math.Sin(0.9 * animT);
            bigWindow = new Box(cx - w / 2, cy - h / 2, cx + w / 2, cy + h / 2);
        }

        static double ClampCoord(double v, double lo, double hi) { return Math.Max(lo, Math.Min(hi, v)); }

        void Tick(object sender, EventArgs e)
        {
            if (mode != ClipMode.BigData) return;
            double dt = clock.Elapsed.TotalSeconds;
            clock.Restart();
            if (animate && drag != DragKind.MoveObject)
            {
                animT += dt;
                AnimatePlace();
            }
            if (dynPerFrame > 0 && big.Length > 0)
            {
                var sw = Stopwatch.StartNew();
                for (int i = 0; i < dynPerFrame; i++)
                {
                    int id = rng.Next(big.Length);
                    Segment old = big[id], ns = old;
                    double dx = rng.NextDouble() * 12 - 6, dy = rng.NextDouble() * 12 - 6;
                    ns.A = new Pt(ClampCoord(old.A.X + dx, bigArea.Xmin, bigArea.Xmax),
                                  ClampCoord(old.A.Y + dy, bigArea.Ymin, bigArea.Ymax));
                    ns.B = new Pt(ClampCoord(old.B.X + dx, bigArea.Xmin, bigArea.Xmax),
                                  ClampCoord(old.B.Y + dy, bigArea.Ymin, bigArea.Ymax));
                    big[id] = ns;
                    tree.Update(id, old, ns);
                }
                updateMs = sw.Elapsed.TotalMilliseconds;
            }
            InvalidateVisual();
        }

        /// Снимок холста для «Сохранить картинку».
        public BitmapSource Snapshot()
        {
            int w = Math.Max(1, (int)ActualWidth), h = Math.Max(1, (int)ActualHeight);
            var rtb = new RenderTargetBitmap(w, h, 96, 96, PixelFormats.Pbgra32);
            rtb.Render(this);
            return rtb;
        }
    }

    public static class Raster
    {
        // Брезенхем в буфере пикселей (координаты уже в пикселях)
        public static void Line(int[] buf, int w, int h, double fx0, double fy0, double fx1, double fy1, int color)
        {
            int x0 = (int)Math.Round(fx0), y0 = (int)Math.Round(fy0);
            int x1 = (int)Math.Round(fx1), y1 = (int)Math.Round(fy1);
            int dx = Math.Abs(x1 - x0), sx = x0 < x1 ? 1 : -1;
            int dy = -Math.Abs(y1 - y0), sy = y0 < y1 ? 1 : -1;
            int err = dx + dy;
            while (true)
            {
                if ((uint)x0 < (uint)w && (uint)y0 < (uint)h) buf[y0 * w + x0] = color;
                if (x0 == x1 && y0 == y1) break;
                int e2 = 2 * err;
                if (e2 >= dy) { err += dy; x0 += sx; }
                if (e2 <= dx) { err += dx; y0 += sy; }
            }
        }
    }
}
