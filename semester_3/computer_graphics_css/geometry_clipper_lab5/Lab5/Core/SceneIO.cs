using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace Lab5.Geo
{
    public sealed class SceneData
    {
        public List<Segment> Segments = new List<Segment>();
        public Box Window = new Box(-5, -5, 5, 5);
        public List<Pt> ClipperPoly = new List<Pt>();    
        public List<List<Pt>> Polygons = new List<List<Pt>>();        

        public SceneData Clone()
        {
            var s = new SceneData();
            s.Segments = new List<Segment>(Segments);
            s.Window = Window;
            s.ClipperPoly = new List<Pt>(ClipperPoly);
            s.Polygons = Polygons.Select(r => new List<Pt>(r)).ToList();
            return s;
        }
    }

    public static class SceneIO
    {
        static string StripComments(string text)
        {
            var o = new StringBuilder();
            bool star = false, hash = false;
            foreach (char ch in text)
            {
                if (hash)
                {
                    if (ch == '\n') hash = false;
                    continue;
                }
                if (ch == '#' && !star) { hash = true; continue; }
                if (ch == '*') { star = !star; o.Append(' '); continue; }
                if (!star) o.Append(ch);
            }
            return o.ToString();
        }

        static bool ToDouble(string s, out double v)
        {
            return double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out v);
        }


        public static bool ParseScene(string text, out SceneData result, out string error)
        {
            result = null; error = "";
            string[] tok = StripComments(text).Split(new[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            if (tok.Length == 0) { error = "файл пуст"; return false; }

            var sc = new SceneData();
            int pos = 0;

            Func<Tuple<bool, double>> num = () =>
            {
                double v;
                if (pos >= tok.Length || !ToDouble(tok[pos], out v)) return Tuple.Create(false, 0.0);
                pos++;
                return Tuple.Create(true, v);
            };
            Func<int, List<Pt>, bool> readPoints = (count, dst) =>
            {
                for (int i = 0; i < count; i++)
                {
                    var x = num(); if (!x.Item1) return false;
                    var y = num(); if (!y.Item1) return false;
                    dst.Add(new Pt(x.Item2, y.Item2));
                }
                return true;
            };
            Func<int, bool> readSegments = n =>
            {
                for (int i = 0; i < n; i++)
                {
                    var a = num(); if (!a.Item1) return false;
                    var b = num(); if (!b.Item1) return false;
                    var c = num(); if (!c.Item1) return false;
                    var d = num(); if (!d.Item1) return false;
                    sc.Segments.Add(new Segment(a.Item2, b.Item2, c.Item2, d.Item2));
                }
                return true;
            };
            Func<bool> readWindow = () =>
            {
                var a = num(); if (!a.Item1) return false;
                var b = num(); if (!b.Item1) return false;
                var c = num(); if (!c.Item1) return false;
                var d = num(); if (!d.Item1) return false;
                sc.Window = new Box(a.Item2, b.Item2, c.Item2, d.Item2);
                return true;
            };

            double first;
            if (ToDouble(tok[0], out first))
            {
                int n = (int)first;
                if (n < 0 || first != n) { error = "неверное число отрезков"; return false; }
                pos = 1;
                if (!readSegments(n)) { error = "не хватает координат отрезков"; return false; }
                if (!readWindow()) { error = "не хватает координат окна"; return false; }
            }
            else
            {
                while (pos < tok.Length)
                {
                    string key = tok[pos++];
                    if (key == "segments")
                    {
                        var cnt = num();
                        if (!cnt.Item1 || cnt.Item2 < 0 || !readSegments((int)cnt.Item2)) { error = "ошибка в блоке segments"; return false; }
                    }
                    else if (key == "window")
                    {
                        if (!readWindow()) { error = "ошибка в блоке window"; return false; }
                    }
                    else if (key == "clipper")
                    {
                        var cnt = num();
                        if (!cnt.Item1 || cnt.Item2 < 0 || !readPoints((int)cnt.Item2, sc.ClipperPoly)) { error = "ошибка в блоке clipper"; return false; }
                    }
                    else if (key == "polygon")
                    {
                        var r = new List<Pt>();
                        var cnt = num();
                        if (!cnt.Item1 || cnt.Item2 < 0 || !readPoints((int)cnt.Item2, r)) { error = "ошибка в блоке polygon"; return false; }
                        sc.Polygons.Add(r);
                    }
                    else
                    {
                        error = "неизвестное слово: " + key;
                        return false;
                    }
                }
            }
            result = sc;
            return true;
        }

        static string F(double v) { return v.ToString("G10", CultureInfo.InvariantCulture); }

        public static string SerializeScene(SceneData s)
        {
            var o = new StringBuilder();
            o.Append("segments ").Append(s.Segments.Count).Append("\n");
            foreach (Segment g in s.Segments)
                o.Append(F(g.A.X)).Append(' ').Append(F(g.A.Y)).Append(' ').Append(F(g.B.X)).Append(' ').Append(F(g.B.Y)).Append('\n');
            o.Append("window ").Append(F(s.Window.Xmin)).Append(' ').Append(F(s.Window.Ymin)).Append(' ')
             .Append(F(s.Window.Xmax)).Append(' ').Append(F(s.Window.Ymax)).Append('\n');
            if (s.ClipperPoly.Count > 0)
            {
                o.Append("clipper ").Append(s.ClipperPoly.Count).Append('\n');
                foreach (Pt p in s.ClipperPoly) o.Append(F(p.X)).Append(' ').Append(F(p.Y)).Append('\n');
            }
            foreach (List<Pt> r in s.Polygons)
            {
                o.Append("polygon ").Append(r.Count).Append('\n');
                foreach (Pt p in r) o.Append(F(p.X)).Append(' ').Append(F(p.Y)).Append('\n');
            }
            return o.ToString();
        }

        public static Segment[] RandomSegments(int n, Box area, double maxLen, int seed)
        {
            var rng = new Random(seed);
            var v = new Segment[n];
            for (int i = 0; i < n; i++)
            {
                double x = area.Xmin + rng.NextDouble() * (area.Xmax - area.Xmin);
                double y = area.Ymin + rng.NextDouble() * (area.Ymax - area.Ymin);
                double a = rng.NextDouble() * 2 * Math.PI, l = maxLen * rng.NextDouble();
                v[i] = new Segment(x, y, x + l * Math.Cos(a), y + l * Math.Sin(a));
            }
            return v;
        }
    }
}
