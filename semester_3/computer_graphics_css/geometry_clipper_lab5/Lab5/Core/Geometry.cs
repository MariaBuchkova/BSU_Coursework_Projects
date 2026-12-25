using System;
using System.Collections.Generic;

namespace Lab5.Geo
{
    public static class G
    {
        public const double EPS = 1e-7;

        public static bool Eq(double a, double b) { return Math.Abs(a - b) <= EPS; }
        public static bool Lt(double a, double b) { return a < b - EPS; }
        public static bool Gt(double a, double b) { return a > b + EPS; }
        public static bool Le(double a, double b) { return a <= b + EPS; }
        public static bool Ge(double a, double b) { return a >= b - EPS; }
        public static bool IsZero(double a) { return Math.Abs(a) <= EPS; }

        public static bool SamePoint(Pt a, Pt b) { return Eq(a.X, b.X) && Eq(a.Y, b.Y); }

        public static double Cross(Pt a, Pt b) { return a.X * b.Y - a.Y * b.X; } //vec
        public static double Dot(Pt a, Pt b) { return a.X * b.X + a.Y * b.Y; } // sk
        public static double Length(Pt a) { return Math.Sqrt(a.X * a.X + a.Y * a.Y); }

        public static double SignedArea(List<Pt> r)
        {
            double s = 0;
            int n = r.Count;
            for (int i = 0; i < n; i++) s += Cross(r[i], r[(i + 1) % n]);
            return s / 2;
        }

        public static double DistToSegment(Pt p, Pt a, Pt b)
        {
            Pt ab = b - a, ap = p - a;
            double len2 = Dot(ab, ab);
            if (len2 <= EPS * EPS) return Length(ap);
            double t = Math.Max(0.0, Math.Min(1.0, Dot(ap, ab) / len2));
            return Length(p - (a + ab * t));
        }

        public static List<Pt> CleanRing(IList<Pt> r)
        {
            var o = new List<Pt>();
            foreach (Pt p in r)
                if (o.Count == 0 || !SamePoint(o[o.Count - 1], p)) o.Add(p);
            while (o.Count > 1 && SamePoint(o[0], o[o.Count - 1])) o.RemoveAt(o.Count - 1);
            return o;
        }
    }

    public struct Pt
    {
        public double X, Y;
        public Pt(double x, double y) { X = x; Y = y; }
        public static Pt operator -(Pt a, Pt b) { return new Pt(a.X - b.X, a.Y - b.Y); }
        public static Pt operator +(Pt a, Pt b) { return new Pt(a.X + b.X, a.Y + b.Y); }
        public static Pt operator *(Pt a, double k) { return new Pt(a.X * k, a.Y * k); }
    }

    public struct Segment
    {
        public Pt A, B;
        public Segment(Pt a, Pt b) { A = a; B = b; }
        public Segment(double x1, double y1, double x2, double y2) { A = new Pt(x1, y1); B = new Pt(x2, y2); }
    }

    public struct Box
    {
        public double Xmin, Ymin, Xmax, Ymax;
        public Box(double x1, double y1, double x2, double y2)
        {
            Xmin = Math.Min(x1, x2); Ymin = Math.Min(y1, y2);
            Xmax = Math.Max(x1, x2); Ymax = Math.Max(y1, y2);
        }
        public double Width { get { return Xmax - Xmin; } }
        public double Height { get { return Ymax - Ymin; } }
    }
    public sealed class OpStats
    {
        public long Mul, Div, Add, Cmp, Splits;
        public void Reset() { Mul = Div = Add = Cmp = Splits = 0; }
        public long Heavy { get { return Mul + Div; } }
    }
}
