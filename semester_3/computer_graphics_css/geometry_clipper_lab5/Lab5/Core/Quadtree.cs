using System;
using System.Collections.Generic;

namespace Lab5.Geo
{
    public sealed class QueryStats
    {
        public int NodesVisited;
        public int Candidates;
        public int Visible; 
        public int AabbRejected;
        public void Reset() { NodesVisited = Candidates = Visible = AabbRejected = 0; }
    }

    public sealed class Quadtree
    {
        sealed class QNode
        {
            public Box Cell;
            public int[] Child = { -1, -1, -1, -1 };
            public List<int> Ids = new List<int>();
            public bool Leaf { get { return Child[0] < 0; } }
        }

        Segment[] data;
        readonly List<QNode> nodes = new List<QNode>();
        int maxDepth = 8, capacity = 32, reachedDepth;
        uint[] stamp = new uint[0];
        uint curStamp;
        readonly int[] stack = new int[512];

        public int NodeCount { get { return nodes.Count; } }
        public int MaxDepthReached { get { return reachedDepth; } }

        public const double MidMinLen = 1e-3;

        static bool SegmentTouchesCell(Segment s, Box cell)
        {
            return !SegmentClip.AabbOutside(s, cell);
        }

        static bool ClipOne(Segment s, Box w, out Segment o, QueryStats st)
        {
            o = new Segment();
            if (SegmentClip.AabbOutside(s, w)) { st.AabbRejected++; return false; }
            st.Candidates++;
            if ((SegmentClip.Outcode(s.A, w) | SegmentClip.Outcode(s.B, w)) == 0)
            {
                o = s;
                return true;
            }
            return SegmentClip.ClipMidPoint(s, w, out o, null, MidMinLen);
        }

        int NewNode(Box cell)
        {
            nodes.Add(new QNode { Cell = cell });
            return nodes.Count - 1;
        }

        public void Build(Segment[] segments, Box bounds, int maxDepthValue, int leafCapacity)
        {
            data = segments;
            maxDepth = maxDepthValue;
            capacity = leafCapacity;
            reachedDepth = 0;
            nodes.Clear();
            NewNode(bounds);
            stamp = new uint[segments.Length];
            curStamp = 0;
            for (int i = 0; i < segments.Length; i++) Insert(0, i, 0);
        }

        void Insert(int node, int id, int depth)
        {
            Segment s = data[id];
            QNode nd = nodes[node];
            if (!SegmentTouchesCell(s, nd.Cell)) return;
            if (depth > reachedDepth) reachedDepth = depth;

            if (nd.Leaf)
            {
                if (nd.Ids.Count < capacity || depth >= maxDepth)
                {
                    nd.Ids.Add(id);
                    return;
                }
                Box c = nd.Cell;
                double mx = (c.Xmin + c.Xmax) / 2, my = (c.Ymin + c.Ymax) / 2;
                int[] ch = new int[4];
                ch[0] = NewNode(new Box(c.Xmin, c.Ymin, mx, my));
                ch[1] = NewNode(new Box(mx, c.Ymin, c.Xmax, my));
                ch[2] = NewNode(new Box(c.Xmin, my, mx, c.Ymax));
                ch[3] = NewNode(new Box(mx, my, c.Xmax, c.Ymax));
                List<int> old = nd.Ids;
                nd.Ids = new List<int>();
                for (int k = 0; k < 4; k++) nd.Child[k] = ch[k];
                foreach (int oid in old)
                    for (int k = 0; k < 4; k++) Insert(ch[k], oid, depth + 1);
            }
            for (int k = 0; k < 4; k++) Insert(nd.Child[k], id, depth + 1);
        }

        bool Remove(int node, int id, Segment seg)
        {
            QNode nd = nodes[node];
            if (!SegmentTouchesCell(seg, nd.Cell)) return false;
            if (nd.Leaf)
            {
                List<int> v = nd.Ids;
                for (int i = 0; i < v.Count; i++)
                    if (v[i] == id)
                    {
                        v[i] = v[v.Count - 1];
                        v.RemoveAt(v.Count - 1);
                        return true;
                    }
                return false;
            }
            bool any = false;
            for (int k = 0; k < 4; k++) any |= Remove(nd.Child[k], id, seg);
            return any;
        }

        public void Update(int id, Segment oldSeg, Segment newSeg)
        {
            Remove(0, id, oldSeg);
            Insert(0, id, 0);
        }

        public void ClipWindow(Box w, List<Segment> visible, List<int> candidateIds, QueryStats st)
        {
            visible.Clear();
            if (candidateIds != null) candidateIds.Clear();
            st.Reset();
            if (++curStamp == 0)
            {
                Array.Clear(stamp, 0, stamp.Length);
                curStamp = 1;
            }

            int top = 0;
            stack[top++] = 0;
            while (top > 0)
            {
                QNode n = nodes[stack[--top]];
                st.NodesVisited++;
                if (G.Gt(n.Cell.Xmin, w.Xmax) || G.Lt(n.Cell.Xmax, w.Xmin) ||
                    G.Gt(n.Cell.Ymin, w.Ymax) || G.Lt(n.Cell.Ymax, w.Ymin))
                    continue;
                if (!n.Leaf)
                {
                    for (int k = 0; k < 4; k++) stack[top++] = n.Child[k];
                    continue;
                }
                List<int> ids = n.Ids;
                for (int q = 0; q < ids.Count; q++)
                {
                    int id = ids[q];
                    if (stamp[id] == curStamp) continue;
                    stamp[id] = curStamp;
                    Segment o;
                    if (ClipOne(data[id], w, out o, st))
                    {
                        visible.Add(o);
                        st.Visible++;
                    }
                    if (candidateIds != null && !SegmentClip.AabbOutside(data[id], w)) candidateIds.Add(id);
                }
            }
        }
        public static void SortSpatially(Segment[] data, Box bounds)
        {
            Func<uint, uint> spread = v =>
            {
                v = (v | (v << 8)) & 0x00FF00FF;
                v = (v | (v << 4)) & 0x0F0F0F0F;
                v = (v | (v << 2)) & 0x33333333;
                v = (v | (v << 1)) & 0x55555555;
                return v;
            };
            Func<double, double, double, uint> cell = (v, lo, hi) =>
            {
                double t = (v - lo) / (hi - lo);
                t = Math.Max(0.0, Math.Min(1.0, t));
                return (uint)(t * 65535.0);
            };
            var keys = new ulong[data.Length];
            for (int i = 0; i < data.Length; i++)
            {
                double mx = (data[i].A.X + data[i].B.X) / 2, my = (data[i].A.Y + data[i].B.Y) / 2;
                uint z = spread(cell(mx, bounds.Xmin, bounds.Xmax)) | (spread(cell(my, bounds.Ymin, bounds.Ymax)) << 1);
                keys[i] = ((ulong)z << 32) | (uint)i;
            }
            Array.Sort(keys);
            var sorted = new Segment[data.Length];
            for (int i = 0; i < keys.Length; i++) sorted[i] = data[(int)(keys[i] & 0xFFFFFFFFUL)];
            Array.Copy(sorted, data, data.Length);
        }

        public static void ClipBruteForce(Segment[] data, Box w, List<Segment> visible, QueryStats st)
        {
            visible.Clear();
            st.Reset();
            st.NodesVisited = 1;
            for (int i = 0; i < data.Length; i++)
            {
                Segment o;
                if (ClipOne(data[i], w, out o, st))
                {
                    visible.Add(o);
                    st.Visible++;
                }
            }
        }
    }
}
