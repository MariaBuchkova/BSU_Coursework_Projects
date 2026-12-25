using System;
using System.Collections.Generic;

namespace Lab5.Geo
{
    public static class SegmentClip
    {
        public const int INSIDE = 0, LEFT = 1, RIGHT = 2, BOTTOM = 4, TOP = 8;

        public static int Outcode(Pt p, Box w)
        {
            int c = INSIDE;
            if (G.Lt(p.X, w.Xmin)) c |= LEFT;
            else if (G.Gt(p.X, w.Xmax)) c |= RIGHT;
            if (G.Lt(p.Y, w.Ymin)) c |= BOTTOM;
            else if (G.Gt(p.Y, w.Ymax)) c |= TOP;
            return c;
        }

        public static bool AabbOutside(Segment s, Box w)
        {
            Pt lo = new Pt(Math.Min(s.A.X, s.B.X), Math.Min(s.A.Y, s.B.Y));
            Pt hi = new Pt(Math.Max(s.A.X, s.B.X), Math.Max(s.A.Y, s.B.Y));
            return (Outcode(lo, w) & Outcode(hi, w)) != 0;
        }

        public static bool ClipSutherlandCohen(Segment s, Box w, out Segment o, OpStats st)
        {
            o = new Segment();
            Pt p1 = s.A, p2 = s.B;

            bool lineReady = false, vertical = false;
            double k = 0, b = 0;

            for (int iter = 0; iter < 10; iter++)
            {
                int c1 = Outcode(p1, w), c2 = Outcode(p2, w);
                if (st != null) st.Cmp += 8;
                if ((c1 | c2) == 0)
                {
                    o = new Segment(p1, p2);
                    return true;
                }
                if ((c1 & c2) != 0) return false;

                bool first = c1 != 0;
                int c = first ? c1 : c2;

                if (!lineReady)
                {
                    lineReady = true;
                    double dx = s.B.X - s.A.X, dy = s.B.Y - s.A.Y;
                    if (st != null) st.Add += 2;
                    if (G.IsZero(dx)) vertical = true;
                    else
                    {
                        k = dy / dx;
                        b = s.A.Y - k * s.A.X;
                        if (st != null) { st.Div += 1; st.Mul += 1; st.Add += 1; }
                    }
                }

                Pt np;
                if ((c & (LEFT | RIGHT)) != 0)
                {
                    if (vertical) return false;
                    double X = (c & LEFT) != 0 ? w.Xmin : w.Xmax;
                    np = new Pt(X, k * X + b);
                    if (st != null) { st.Mul += 1; st.Add += 1; }
                }
                else
                {
                    if (!vertical && G.IsZero(k)) return false;
                    double Y = (c & BOTTOM) != 0 ? w.Ymin : w.Ymax;
                    if (vertical) np = new Pt(s.A.X, Y);
                    else
                    {
                        np = new Pt((Y - b) / k, Y);
                        if (st != null) { st.Div += 1; st.Add += 1; }
                    }
                }
                if (first) p1 = np; else p2 = np;
            }
            return false;
        }

        struct MidState
        {
            public bool Has;
            public double Fx, Fy, Lx, Ly, Min2;
            public Box W;
            public OpStats St;
        }

        public static bool ClipMidPoint(Segment s, Box w, out Segment o, OpStats st, double minLen)
        {
            o = new Segment();
            int ca = Outcode(s.A, w), cb = Outcode(s.B, w);
            if (st != null) st.Cmp += 8;
            if ((ca | cb) == 0) { o = s; return true; }
            if ((ca & cb) != 0) return false;                  

            var m = new MidState { W = w, Min2 = minLen * minLen, St = st };
            MidRec(s.A.X, s.A.Y, s.B.X, s.B.Y, ref m, 0);
            if (!m.Has) return false;
            o = new Segment(m.Fx, m.Fy, m.Lx, m.Ly);
            return true;
        }

        public static bool ClipMidPoint(Segment s, Box w, out Segment o, OpStats st)
        {
            return ClipMidPoint(s, w, out o, st, 1e-9);
        }

        static void MidRec(double ax, double ay, double bx, double by, ref MidState m, int depth)
        {
            int ca = Outcode(new Pt(ax, ay), m.W), cb = Outcode(new Pt(bx, by), m.W);
            if (m.St != null) m.St.Cmp += 8;
            if ((ca | cb) == 0)                               
            {
                if (!m.Has) { m.Has = true; m.Fx = ax; m.Fy = ay; }
                m.Lx = bx; m.Ly = by;
                return;
            }
            if ((ca & cb) != 0) return;                      

            double mx = (ax + bx) * 0.5, my = (ay + by) * 0.5; 
            if (m.St != null) { m.St.Add += 2; m.St.Splits++; }
            double dx = bx - ax, dy = by - ay;
            if (dx * dx + dy * dy < m.Min2 || depth > 64)   
            {
                if (Outcode(new Pt(mx, my), m.W) == 0)
                {
                    if (!m.Has) { m.Has = true; m.Fx = mx; m.Fy = my; }
                    m.Lx = mx; m.Ly = my;
                }
                return;
            }
            MidRec(ax, ay, mx, my, ref m, depth + 1);          
            MidRec(mx, my, bx, by, ref m, depth + 1);       
        }

        public static bool IsConvex(IList<Pt> pts)
        {
            List<Pt> r = G.CleanRing(pts);
            int n = r.Count;
            if (n < 3) return false;

            int sign = 0;
            double turning = 0;
            for (int i = 0; i < n; i++)
            {
                Pt e1 = r[(i + 1) % n] - r[i];
                Pt e2 = r[(i + 2) % n] - r[(i + 1) % n];
                double cr = G.Cross(e1, e2);
                double cn = cr / (G.Length(e1) * G.Length(e2));
                if (Math.Abs(cn) > 1e-9)
                {
                    int sg = cr > 0 ? 1 : -1;
                    if (sign == 0) sign = sg;
                    else if (sign != sg) return false;
                }
                turning += Math.Atan2(cr, G.Dot(e1, e2));
            }
            return sign != 0 && Math.Abs(Math.Abs(turning) - 2 * Math.PI) < 1e-6;
        }
    }

    // выпуклый отсекатель; алгоритм Сайруса-Бека
    public sealed class ConvexClipper
    {
        List<Pt> v = new List<Pt>();
        List<Pt> n = new List<Pt>();

        public bool Valid { get { return v.Count >= 3; } }
        public List<Pt> Vertices { get { return v; } }

        public bool Set(IList<Pt> pts)
        {
            List<Pt> r = G.CleanRing(pts);
            if (!SegmentClip.IsConvex(r)) return false;
            if (G.SignedArea(r) < 0) r.Reverse();

            var clean = new List<Pt>();
            int cnt = r.Count;
            for (int i = 0; i < cnt; i++)
            {
                Pt prev = r[(i + cnt - 1) % cnt], cur = r[i], next = r[(i + 1) % cnt];
                Pt e1 = cur - prev, e2 = next - cur;
                if (Math.Abs(G.Cross(e1, e2)) / (G.Length(e1) * G.Length(e2)) > 1e-9) clean.Add(cur);
            }
            if (clean.Count < 3) return false;

            v = clean;
            n = new List<Pt>();
            for (int i = 0; i < v.Count; i++)
            {
                Pt e = v[(i + 1) % v.Count] - v[i];
                double len = G.Length(e);
                n.Add(new Pt(-e.Y / len, e.X / len));
            }
            return true;
        }

        public static ConvexClipper FromRect(Box r)
        {
            var c = new ConvexClipper();
            c.Set(new List<Pt> { new Pt(r.Xmin, r.Ymin), new Pt(r.Xmax, r.Ymin), new Pt(r.Xmax, r.Ymax), new Pt(r.Xmin, r.Ymax) });
            return c;
        }

        public bool Clip(Segment s, out Segment o, OpStats st)
        {
            o = new Segment();
            double dx = s.B.X - s.A.X, dy = s.B.Y - s.A.Y;
            if (st != null) st.Add += 2;

            double tIn = 0, tOut = 1;
            for (int i = 0; i < v.Count; i++)
            {
                double num = n[i].X * (s.A.X - v[i].X) + n[i].Y * (s.A.Y - v[i].Y);
                double den = n[i].X * dx + n[i].Y * dy;
                if (st != null) { st.Mul += 4; st.Add += 4; st.Cmp += 1; }
                if (G.IsZero(den))
                {
                    if (num < -G.EPS) return false;
                    continue;
                }
                double t = -num / den;
                if (st != null) { st.Div += 1; st.Cmp += 2; }
                if (den > 0)
                {
                    if (G.Gt(t, tIn)) tIn = t;
                }
                else
                {
                    if (G.Lt(t, tOut)) tOut = t;
                }
                if (tIn > tOut + G.EPS) return false;
            }

            o = s;
            if (G.Gt(tIn, 0))
            {
                o.A = new Pt(s.A.X + tIn * dx, s.A.Y + tIn * dy);
                if (st != null) { st.Mul += 2; st.Add += 2; }
            }
            if (G.Lt(tOut, 1))
            {
                o.B = new Pt(s.A.X + tOut * dx, s.A.Y + tOut * dy);
                if (st != null) { st.Mul += 2; st.Add += 2; }
            }
            return true;
        }
    }
}
