using System;
using System.Text;

namespace Lab6.Core
{
    public class Matrix4
    {
        private readonly double[,] m = new double[4, 4];

        public static Matrix4 Identity()
        {
            var r = new Matrix4();
            for (int i = 0; i < 4; i++) r.m[i, i] = 1;
            return r;
        }

        public static Matrix4 operator *(Matrix4 a, Matrix4 b)
        {
            var r = new Matrix4();
            for (int i = 0; i < 4; i++)
                for (int j = 0; j < 4; j++)
                    for (int k = 0; k < 4; k++)
                        r.m[i, j] += a.m[i, k] * b.m[k, j];
            return r;
        }

        public double[] Transform(double x, double y, double z)
        {
            var r = new double[3];
            for (int i = 0; i < 3; i++)
                r[i] = m[i, 0] * x + m[i, 1] * y + m[i, 2] * z + m[i, 3];
            return r;
        }

        public static Matrix4 Translation(double dx, double dy, double dz)
        {
            var r = Identity();
            r.m[0, 3] = dx; r.m[1, 3] = dy; r.m[2, 3] = dz;
            return r;
        }

        public static Matrix4 Scale(double sx, double sy, double sz)
        {
            var r = Identity();
            r.m[0, 0] = sx; r.m[1, 1] = sy; r.m[2, 2] = sz;
            return r;
        }

        public static Matrix4 RotationX(double cos, double sin)
        {
            var r = Identity();
            r.m[1, 1] = cos; r.m[1, 2] = -sin;
            r.m[2, 1] = sin; r.m[2, 2] = cos;
            return r;
        }

        public static Matrix4 RotationY(double cos, double sin)
        {
            var r = Identity();
            r.m[0, 0] = cos; r.m[0, 2] = sin;
            r.m[2, 0] = -sin; r.m[2, 2] = cos;
            return r;
        }

        public static Matrix4 RotationZ(double cos, double sin)
        {
            var r = Identity();
            r.m[0, 0] = cos; r.m[0, 1] = -sin;
            r.m[1, 0] = sin; r.m[1, 1] = cos;
            return r;
        }

        public static Matrix4 RotationAroundAxis(double x1, double y1, double z1,
                                                 double x2, double y2, double z2, double angle)
        {
            double a = x2 - x1, b = y2 - y1, c = z2 - z1;
            double len = Math.Sqrt(a * a + b * b + c * c);
            if (len < 1e-9) throw new ArgumentException("Точки оси вращения совпадают.");
            a /= len; b /= len; c /= len;

            double d = Math.Sqrt(b * b + c * c);
            double cosA = d < 1e-9 ? 1 : c / d;
            double sinA = d < 1e-9 ? 0 : b / d;
            double t = angle * Math.PI / 180;

            return Translation(x1, y1, z1)
                 * RotationX(cosA, -sinA)
                 * RotationY(d, a)
                 * RotationZ(Math.Cos(t), Math.Sin(t))
                 * RotationY(d, -a)
                 * RotationX(cosA, sinA)
                 * Translation(-x1, -y1, -z1);
        }

        public override string ToString()
        {
            var s = new StringBuilder();
            for (int i = 0; i < 4; i++)
            {
                for (int j = 0; j < 4; j++)
                    s.AppendFormat("{0,8:0.###}", Math.Abs(m[i, j]) < 1e-9 ? 0 : m[i, j]);
                s.AppendLine();
            }
            return s.ToString();
        }
    }
}
