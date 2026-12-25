using System;
using System.Runtime.CompilerServices;

namespace RasterDemo
{
    public static class Raster
    {
        static int Round(double v) { return (int)Math.Floor(v + 0.5); }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        static void Put(bool[] pts, int w, int minX, int minY, int x, int y)
        {
            pts[(y - minY) * w + (x - minX)] = true;
        }

        public static int StepByStep(bool[] pts, int x1, int y1, int x2, int y2)
        {
            int minX = Math.Min(x1, x2), minY = Math.Min(y1, y2), w = Math.Abs(x2 - x1) + 1;
            int dx = x2 - x1, dy = y2 - y1, it = 0;
            if (dx == 0 && dy == 0)
            {
                Put(pts, w, minX, minY, x1, y1);
                return 1;
            }

            if (Math.Abs(dx) >= Math.Abs(dy))
            {
                if (x1 > x2) { int t = x1; x1 = x2; x2 = t; t = y1; y1 = y2; y2 = t; dx = -dx; dy = -dy; }
                double k = (double)dy / dx, b = y1 - k * x1;
                for (int x = x1; x <= x2; x++)
                {
                    double y = k * x + b; int yr = Round(y);
                    Put(pts, w, minX, minY, x, yr); it++;
                }
            }
            else
            {
                if (y1 > y2) { int t = x1; x1 = x2; x2 = t; t = y1; y1 = y2; y2 = t; dx = -dx; dy = -dy; }
                double k = (double)dx / dy, b = x1 - k * y1;
                for (int y = y1; y <= y2; y++)
                {
                    double x = k * y + b; int xr = Round(x);
                    Put(pts, w, minX, minY, xr, y); it++;
                }
            }
            return it;
        }

        public static int DDA(bool[] pts, int x1, int y1, int x2, int y2)
        {
            int minX = Math.Min(x1, x2), minY = Math.Min(y1, y2), w = Math.Abs(x2 - x1) + 1;
            int dx = x2 - x1, dy = y2 - y1;
            int len = Math.Max(Math.Abs(dx), Math.Abs(dy));
            if (len == 0)
            {
                Put(pts, w, minX, minY, x1, y1);
                return 1;
            }
            double sx = (double)dx / len, sy = (double)dy / len, x = x1, y = y1;
            int i = 0;
            for (; i <= len; i++)
            {
                int xr = Round(x), yr = Round(y);
                Put(pts, w, minX, minY, xr, yr);
                x += sx; y += sy;
            }
            return i;
        }

        public static int Bresenham(bool[] pts, int x1, int y1, int x2, int y2)
        {
            int minX = Math.Min(x1, x2), minY = Math.Min(y1, y2), w = Math.Abs(x2 - x1) + 1;
            int dx = Math.Abs(x2 - x1), dy = Math.Abs(y2 - y1);
            int sx = x1 < x2 ? 1 : -1, sy = y1 < y2 ? 1 : -1;
            int err = dx - dy, x = x1, y = y1, i = 0;
            while (true)
            {
                Put(pts, w, minX, minY, x, y);
                if (x == x2 && y == y2) { i++; break; }
                int e2 = 2 * err;
                if (e2 > -dy) { err -= dy; x += sx; }
                if (e2 < dx) { err += dx; y += sy; }
                i++;
            }
            return i;
        }

        public static int BresenhamCircle(bool[] pts, int cx, int cy, int r)
        {
            int minX = cx - r, minY = cy - r, w = 2 * r + 1;
            if (r <= 0)
            {
                Put(pts, w, minX, minY, cx, cy);
                return 1;
            }
            int x = 0, y = r, d = 3 - 2 * r, it = 0;
            while (x <= y)
            {
                Put(pts, w, minX, minY, cx + x, cy + y); Put(pts, w, minX, minY, cx - x, cy + y);
                Put(pts, w, minX, minY, cx + x, cy - y); Put(pts, w, minX, minY, cx - x, cy - y);
                Put(pts, w, minX, minY, cx + y, cy + x); Put(pts, w, minX, minY, cx - y, cy + x);
                Put(pts, w, minX, minY, cx + y, cy - x); Put(pts, w, minX, minY, cx - y, cy - x);
                if (d < 0)
                {
                    d = d + 4 * x + 6;
                }
                else
                {
                    d = d + 4 * (x - y) + 10; y--;
                }
                x++; it++;
            }
            return it;
        }
    }
}
