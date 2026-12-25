using System;
using System.Collections.Generic;
using System.Linq;

namespace Lab5.Geo
{
    public sealed class WAResult
    {
        public List<List<Pt>> Contours = new List<List<Pt>>();
        public List<Pt> EntryPoints = new List<Pt>();
        public List<Pt> ExitPoints = new List<Pt>();
        public int Intersections;
    }

    public static class PolygonClip
    {
        const double PROBE = 1e-4;

        sealed class Node
        {
            public Pt P;
            public bool Inter;
            public int Id = -1;
        }

        struct PieceEdge
        {
            public int A, B;
            public int Type;
        }

        static double ParamOnEdge(Pt c, Pt a, Pt b)
        {
            Pt d = b - a;
            return G.Dot(c - a, d) / G.Dot(d, d);
        }

        static void EdgeIntersections(Pt a, Pt b, Pt p, Pt q, List<Pt> output)
        {
            Pt d1 = b - a, d2 = q - p;
            double len1 = G.Length(d1), len2 = G.Length(d2);
            if (len1 <= G.EPS || len2 <= G.EPS) return;

            double cr = G.Cross(d1, d2);
            if (Math.Abs(cr) / (len1 * len2) > 1e-9)
            {
                Pt ap = p - a;
                double t = G.Cross(ap, d2) / cr;
                double u = G.Cross(ap, d1) / cr;
                double et = G.EPS / len1, eu = G.EPS / len2;
                if (t >= -et && t <= 1 + et && u >= -eu && u <= 1 + eu)
                {
                    t = Math.Max(0.0, Math.Min(1.0, t));
                    output.Add(a + d1 * t);
                }
                return;
            }
            if (G.DistToSegment(a, p, q) > G.EPS && G.DistToSegment(b, p, q) > G.EPS &&
                G.DistToSegment(p, a, b) > G.EPS && G.DistToSegment(q, a, b) > G.EPS)
                return;
            Pt[] cand = { a, b, p, q };
            foreach (Pt c in cand)
                if (G.DistToSegment(c, a, b) <= G.EPS && G.DistToSegment(c, p, q) <= G.EPS) output.Add(c);
        }

        static List<Node> BuildList(List<Pt> ring, List<Pt>[] cuts, bool[] marks)
        {
            var list = new List<Node>();
            int n = ring.Count;
            for (int i = 0; i < n; i++)
            {
                list.Add(new Node { P = ring[i], Inter = marks[i] });

                Pt a = ring[i], b = ring[(i + 1) % n];
                var ts = new List<KeyValuePair<double, Pt>>();
                foreach (Pt c in cuts[i]) ts.Add(new KeyValuePair<double, Pt>(ParamOnEdge(c, a, b), c));
                ts.Sort((l, r) => l.Key.CompareTo(r.Key));
                foreach (var tp in ts)
                {
                    if (G.SamePoint(tp.Value, list[list.Count - 1].P)) continue;
                    list.Add(new Node { P = tp.Value, Inter = true });
                }
            }
            while (list.Count > 1 && G.SamePoint(list[0].P, list[list.Count - 1].P))
            {
                if (list[list.Count - 1].Inter) list[0].Inter = true;
                list.RemoveAt(list.Count - 1);
            }
            return list;
        }

        public static int ClassifyEvenOdd(List<List<Pt>> rings, Pt p)
        {
            int ri, ei;
            return ClassifyEvenOdd(rings, p, out ri, out ei);
        }

        public static int ClassifyEvenOdd(List<List<Pt>> rings, Pt p, out int ringIdx, out int edgeIdx)
        {
            ringIdx = 0; edgeIdx = 0;
            for (int r = 0; r < rings.Count; r++)
            {
                int n = rings[r].Count;
                for (int i = 0; i < n; i++)
                {
                    if (G.DistToSegment(p, rings[r][i], rings[r][(i + 1) % n]) <= G.EPS)
                    {
                        ringIdx = r; edgeIdx = i;
                        return 0;
                    }
                }
            }
            bool inside = false;
            foreach (List<Pt> ring in rings)
            {
                int n = ring.Count;
                for (int i = 0, j = n - 1; i < n; j = i++)
                {
                    Pt a = ring[i], b = ring[j];
                    if ((a.Y > p.Y) != (b.Y > p.Y))
                    {
                        double x = (b.X - a.X) * (p.Y - a.Y) / (b.Y - a.Y) + a.X;
                        if (p.X < x) inside = !inside;
                    }
                }
            }
            return inside ? 1 : -1;
        }

        static void AddCut(List<Pt> ring, List<Pt>[] cuts, bool[] marks, int edge, Pt c)
        {
            int n = ring.Count;
            if (G.SamePoint(c, ring[edge])) { marks[edge] = true; return; }
            if (G.SamePoint(c, ring[(edge + 1) % n])) { marks[(edge + 1) % n] = true; return; }
            foreach (Pt o in cuts[edge])
                if (G.SamePoint(o, c)) return;
            cuts[edge].Add(c);
        }


        public static WAResult WeilerAtherton(List<List<Pt>> subjectIn, List<Pt> clipperIn)
        {
            var res = new WAResult();

            var subject = new List<List<Pt>>();
            foreach (List<Pt> r in subjectIn)
            {
                List<Pt> c = G.CleanRing(r);
                if (c.Count >= 3) subject.Add(c);
            }
            List<Pt> clipper = G.CleanRing(clipperIn);
            if (subject.Count == 0 || clipper.Count < 3) return res;
            if (G.SignedArea(clipper) < 0) clipper.Reverse();
            var clipperRings = new List<List<Pt>> { clipper };

            var cutsS = new List<Pt>[subject.Count][];
            var marksS = new bool[subject.Count][];
            for (int r = 0; r < subject.Count; r++)
            {
                cutsS[r] = new List<Pt>[subject[r].Count];
                for (int i = 0; i < cutsS[r].Length; i++) cutsS[r][i] = new List<Pt>();
                marksS[r] = new bool[subject[r].Count];
            }
            var cutsC = new List<Pt>[clipper.Count];
            for (int i = 0; i < cutsC.Length; i++) cutsC[i] = new List<Pt>();
            var marksC = new bool[clipper.Count];

            var found = new List<Pt>();
            for (int r = 0; r < subject.Count; r++)
            {
                int n = subject[r].Count;
                for (int i = 0; i < n; i++)
                {
                    Pt a = subject[r][i], b = subject[r][(i + 1) % n];
                    for (int j = 0; j < clipper.Count; j++)
                    {
                        found.Clear();
                        EdgeIntersections(a, b, clipper[j], clipper[(j + 1) % clipper.Count], found);
                        foreach (Pt c in found)
                        {
                            AddCut(subject[r], cutsS[r], marksS[r], i, c);
                            AddCut(clipper, cutsC, marksC, j, c);
                        }
                    }
                }
            }

            var listS = new List<List<Node>>();
            for (int r = 0; r < subject.Count; r++) listS.Add(BuildList(subject[r], cutsS[r], marksS[r]));
            List<Node> listC = BuildList(clipper, cutsC, marksC);

            var idPoints = new List<Pt>();
            var interIds = new List<int>();
            Action<Node> assignId = nd =>
            {
                if (nd.Inter)
                {
                    foreach (int id in interIds)
                        if (G.SamePoint(idPoints[id], nd.P)) { nd.Id = id; return; }
                    idPoints.Add(nd.P);
                    nd.Id = idPoints.Count - 1;
                    interIds.Add(nd.Id);
                }
                else
                {
                    idPoints.Add(nd.P);
                    nd.Id = idPoints.Count - 1;
                }
            };
            foreach (var lst in listS) foreach (Node nd in lst) assignId(nd);
            foreach (Node nd in listC) assignId(nd);
            res.Intersections = interIds.Count;

            var edges = new List<PieceEdge>();

            Func<Pt, Pt, bool> subjectKept = (a, b) =>
            {
                Pt mid = new Pt((a.X + b.X) / 2, (a.Y + b.Y) / 2);
                int ri, ei;
                int c = ClassifyEvenOdd(clipperRings, mid, out ri, out ei);
                if (c != 0) return c == 1;
                Pt p = clipper[ei], q = clipper[(ei + 1) % clipper.Count];
                Pt d = q - p;
                double len = G.Length(d);
                Pt inward = new Pt(-d.Y / len, d.X / len);
                Pt probe = mid + inward * PROBE;
                return ClassifyEvenOdd(subject, probe) == 1;
            };

            var keptS = new bool[listS.Count][];
            for (int r = 0; r < listS.Count; r++)
            {
                int n = listS[r].Count;
                keptS[r] = new bool[n];
                for (int i = 0; i < n; i++)
                {
                    Node a = listS[r][i], b = listS[r][(i + 1) % n];
                    if (a.Id == b.Id) continue;
                    if (subjectKept(a.P, b.P))
                    {
                        keptS[r][i] = true;
                        edges.Add(new PieceEdge { A = a.Id, B = b.Id, Type = 0 });
                    }
                }
            }
            for (int i = 0; i < listC.Count; i++)
            {
                Node a = listC[i], b = listC[(i + 1) % listC.Count];
                if (a.Id == b.Id) continue;
                Pt mid = new Pt((a.P.X + b.P.X) / 2, (a.P.Y + b.P.Y) / 2);
                if (ClassifyEvenOdd(subject, mid) == 1) edges.Add(new PieceEdge { A = a.Id, B = b.Id, Type = 1 });
            }

            for (int r = 0; r < listS.Count; r++)
            {
                int n = listS[r].Count;
                for (int i = 0; i < n; i++)
                {
                    if (!listS[r][i].Inter) continue;
                    bool prevIn = keptS[r][(i + n - 1) % n], nextIn = keptS[r][i];
                    if (!prevIn && nextIn) res.EntryPoints.Add(listS[r][i].P);
                    else if (prevIn && !nextIn) res.ExitPoints.Add(listS[r][i].P);
                }
            }

            var adj = new List<int>[idPoints.Count];
            for (int i = 0; i < adj.Length; i++) adj[i] = new List<int>();
            for (int e = 0; e < edges.Count; e++)
            {
                adj[edges[e].A].Add(e);
                adj[edges[e].B].Add(e);
            }
            var used = new bool[edges.Count];
            for (int e0 = 0; e0 < edges.Count; e0++)
            {
                if (used[e0]) continue;
                used[e0] = true;
                var loop = new List<Pt>();
                int start = edges[e0].A, cur = edges[e0].B, lastType = edges[e0].Type;
                loop.Add(idPoints[start]);
                bool closed = false;
                while (true)
                {
                    if (cur == start) { closed = true; break; }
                    loop.Add(idPoints[cur]);
                    int pick = -1;
                    foreach (int e in adj[cur])
                    {
                        if (used[e]) continue;
                        if (pick < 0) pick = e;
                        if (edges[e].Type != lastType) { pick = e; break; }
                    }
                    if (pick < 0) break;
                    used[pick] = true;
                    cur = (edges[pick].A == cur) ? edges[pick].B : edges[pick].A;
                    lastType = edges[pick].Type;
                }
                if (closed && loop.Count >= 3) res.Contours.Add(loop);
            }
            return res;
        }


        public static double EvenOddArea(List<List<Pt>> contours)
        {
            double total = 0;
            for (int i = 0; i < contours.Count; i++)
            {
                List<Pt> c = contours[i];
                Pt m = new Pt((c[0].X + c[1].X) / 2, (c[0].Y + c[1].Y) / 2);
                Pt d = c[1] - c[0];
                double len = G.Length(d);
                double side = G.SignedArea(c) > 0 ? 1 : -1;
                Pt probe = m + new Pt(-d.Y / len, d.X / len) * (side * 1e-4);
                int depth = 0;
                for (int j = 0; j < contours.Count; j++)
                {
                    if (j == i) continue;
                    if (ClassifyEvenOdd(new List<List<Pt>> { contours[j] }, probe) == 1) depth++;
                }
                total += (depth % 2 == 0 ? 1 : -1) * Math.Abs(G.SignedArea(c));
            }
            return total;
        }
    }
}