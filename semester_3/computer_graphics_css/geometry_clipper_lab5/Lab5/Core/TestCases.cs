using System;
using System.Collections.Generic;

namespace Lab5.Geo
{
    // окно для всех тестов отрезков: (0,0)-(10,10)
    public sealed class SegTest
    {
        public string Name, Marker;      // Marker - вырожденный случай, который проверяет тест
        public Segment Seg;
        public bool Visible;
        public Segment Expected;         // ожидаемая видимая часть (если Visible)
    }

    public sealed class PolyTest
    {
        public string Name, Marker;
        public List<List<Pt>> Subject;
        public List<Pt> Clipper;
        public int Contours;             // ожидаемое число контуров результата
    }

    public static class TestCases
    {
        public static Box TestWindow() { return new Box(0, 0, 10, 10); }

        public static bool SameSegment(Segment a, Segment b)
        {
            const double tol = 1e-6;
            Func<Pt, Pt, bool> near = (p, q) => Math.Abs(p.X - q.X) < tol && Math.Abs(p.Y - q.Y) < tol;
            return near(a.A, b.A) && near(a.B, b.B);
        }

        public static List<SegTest> SegmentTests()
        {
            var t = new List<SegTest>();
            Action<string, string, Segment, bool, Segment> add = (name, marker, s, vis, e) =>
                t.Add(new SegTest { Name = name, Marker = marker, Seg = s, Visible = vis, Expected = e });
            Segment none = new Segment();
            add("целиком внутри", "", new Segment(2, 2, 8, 8), true, new Segment(2, 2, 8, 8));
            add("целиком снаружи", "", new Segment(-5, 2, -1, 8), false, none);
            add("пересекает две стороны", "", new Segment(-5, 5, 15, 5), true, new Segment(0, 5, 10, 5));
            add("диагональ через две вершины окна", "вершины", new Segment(-5, -5, 15, 15), true, new Segment(0, 0, 10, 10));
            add("вертикаль через окно", "", new Segment(5, -5, 5, 15), true, new Segment(5, 0, 5, 10));
            add("на левой границе", "граница", new Segment(0, 2, 0, 8), true, new Segment(0, 2, 0, 8));
            add("на границе, выходит за окно", "граница", new Segment(0, -3, 0, 13), true, new Segment(0, 0, 0, 10));
            add("вдоль верхней границы", "граница", new Segment(2, 10, 8, 10), true, new Segment(2, 10, 8, 10));
            add("вдоль верхней границы с выходом", "граница", new Segment(-4, 10, 14, 10), true, new Segment(0, 10, 10, 10));
            add("точка в вершине (0,0)", "нулевая длина", new Segment(0, 0, 0, 0), true, new Segment(0, 0, 0, 0));
            add("точка в вершине (10,0)", "нулевая длина", new Segment(10, 0, 10, 0), true, new Segment(10, 0, 10, 0));
            add("точка в вершине (10,10)", "нулевая длина", new Segment(10, 10, 10, 10), true, new Segment(10, 10, 10, 10));
            add("точка в вершине (0,10)", "нулевая длина", new Segment(0, 10, 0, 10), true, new Segment(0, 10, 0, 10));
            add("точка на стороне", "нулевая длина", new Segment(5, 0, 5, 0), true, new Segment(5, 0, 5, 0));
            add("точка снаружи", "нулевая длина", new Segment(11, 5, 11, 5), false, none);
            add("касание вершины (0,0) снаружи", "вершины", new Segment(-5, 5, 5, -5), true, new Segment(0, 0, 0, 0));
            add("касание вершины (0,10) снаружи", "вершины", new Segment(-5, 5, 5, 15), true, new Segment(0, 10, 0, 10));
            add("параллельно границе снаружи", "", new Segment(-1, 0, -1, 10), false, none);
            add("в пределах eps от границы", "граница", new Segment(-1e-9, 2, -1e-9, 8), true, new Segment(-1e-9, 2, -1e-9, 8));
            add("наклонный, один конец внутри", "", new Segment(5, 5, 15, 10), true, new Segment(5, 5, 10, 7.5));
            return t;
        }

        static List<Pt> Sq(double x1, double y1, double x2, double y2)
        {
            return new List<Pt> { new Pt(x1, y1), new Pt(x2, y1), new Pt(x2, y2), new Pt(x1, y2) };
        }

        static List<Pt> SqCW(double x1, double y1, double x2, double y2)
        {
            return new List<Pt> { new Pt(x1, y1), new Pt(x1, y2), new Pt(x2, y2), new Pt(x2, y1) };
        }

        static List<Pt> Poly(params double[] xy)
        {
            var r = new List<Pt>();
            for (int i = 0; i + 1 < xy.Length; i += 2) r.Add(new Pt(xy[i], xy[i + 1]));
            return r;
        }

        static List<List<Pt>> One(List<Pt> r) { return new List<List<Pt>> { r }; }

        public static List<PolyTest> PolygonTests()
        {
            var t = new List<PolyTest>();
            List<Pt> win = Sq(0, 0, 10, 10);
            Action<string, string, List<List<Pt>>, List<Pt>, int> add = (name, marker, s, c, n) =>
                t.Add(new PolyTest { Name = name, Marker = marker, Subject = s, Clipper = c, Contours = n });

            add("внутри окна", "", One(Sq(2, 2, 8, 8)), win, 1);
            add("окно целиком внутри многоугольника", "", One(Sq(-5, -5, 15, 15)), win, 1);
            add("вне окна", "", One(Sq(20, 20, 30, 30)), win, 0);
            add("перекрытие углом", "", One(Sq(5, 5, 15, 15)), win, 1);
            add("касание стороной снаружи", "граница", One(Sq(10, 0, 20, 10)), win, 0);
            add("ребро лежит на границе окна", "граница", One(Sq(0, -5, 10, 5)), win, 1);
            add("вершины на сторонах окна", "граница", One(Poly(5, 0, 10, 5, 5, 10, 0, 5)), win, 1);
            add("ромб: рёбра через вершины окна", "вершины", One(Poly(5, -5, 15, 5, 5, 15, -5, 5)), win, 1);
            add("вогнутая буква П распадается на 2 части", "вогнутый",
                One(Poly(1, 1, 9, 1, 9, 9, 7, 9, 7, 3, 3, 3, 3, 9, 1, 9)), Sq(0, 5, 10, 10), 2);
            add("вогнутая: окно режет перемычку", "вогнутый",
                One(Poly(1, 1, 9, 1, 9, 9, 7, 9, 7, 3, 3, 3, 3, 9, 1, 9)), Sq(0, 2, 10, 10), 1);
            add("дыра целиком в окне", "дыра",
                new List<List<Pt>> { Sq(0, 0, 8, 8), SqCW(2, 2, 6, 6) }, Sq(-1, -1, 9, 9), 2);
            add("окно задевает дыру", "дыра",
                new List<List<Pt>> { Sq(0, 0, 8, 8), SqCW(2, 2, 6, 6) }, Sq(3, 3, 12, 12), 1);
            add("окно внутри дыры", "дыра",
                new List<List<Pt>> { Sq(-10, -10, 20, 20), SqCW(-5, -5, 15, 15) }, win, 0);
            add("самопересекающийся бантик", "самопересечение",
                One(Poly(0, 0, 8, 8, 8, 0, 0, 8)), Sq(0, 0, 6, 10), 1);
            add("звезда (самопересечение)", "самопересечение",
                One(Poly(5, 0, 8, 10, 0, 4, 10, 4, 2, 10)), Sq(1, 1, 9, 7), 1);
            add("вогнутый отсекатель (Г-образный)", "вогнутый отсекатель",
                One(Sq(-5, -5, 15, 15)), Poly(0, 0, 10, 0, 10, 4, 4, 4, 4, 10, 0, 10), 1);
            return t;
        }

        // сравнение по сетке пробных точек: область результата должна совпасть
        // с пересечением subject (чётно-нечётное правило) и отсекателя
        public static int PolygonMismatches(List<List<Pt>> subject, List<Pt> clipper, List<List<Pt>> result)
        {
            var c = new List<Pt>(clipper);
            if (G.SignedArea(c) < 0) c.Reverse();
            double xmin = 1e18, ymin = 1e18, xmax = -1e18, ymax = -1e18;
            Action<Pt> grow = p =>
            {
                xmin = Math.Min(xmin, p.X); xmax = Math.Max(xmax, p.X);
                ymin = Math.Min(ymin, p.Y); ymax = Math.Max(ymax, p.Y);
            };
            foreach (List<Pt> r in subject) foreach (Pt p in r) grow(p);
            foreach (Pt p in c) grow(p);

            int bad = 0;
            const int N = 80;
            var cc = One(c);
            for (int i = 0; i < N; i++)
                for (int j = 0; j < N; j++)
                {
                    // дробные сдвиги, чтобы пробные точки не попадали на границы
                    Pt p = new Pt(xmin + (xmax - xmin) * (i + 0.4137) / N, ymin + (ymax - ymin) * (j + 0.5731) / N);
                    bool expect = PolygonClip.ClassifyEvenOdd(subject, p) == 1 && PolygonClip.ClassifyEvenOdd(cc, p) == 1;
                    bool actual = PolygonClip.ClassifyEvenOdd(result, p) == 1;
                    if (expect != actual) bad++;
                }
            return bad;
        }
    }
}
