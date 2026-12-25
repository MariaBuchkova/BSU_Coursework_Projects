using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Lab6.Core;

namespace Lab6
{
    public partial class MainWindow : Window
    {
        private Matrix4 total = Matrix4.Identity();
        private double yaw = -35, pitch = 25, zoom = 1;
        private double[] axis;
        private Point mouse;

        public MainWindow()
        {
            InitializeComponent();
            foreach (var c in new[] { View3D, ViewXY, ViewXZ, ViewYZ })
            {
                c.SizeChanged += (s, e) => Redraw();
                c.MouseWheel += (s, e) => { zoom *= e.Delta > 0 ? 1.1 : 1 / 1.1; Redraw(); };
            }
            View3D.MouseLeftButtonDown += (s, e) => { mouse = e.GetPosition(View3D); View3D.CaptureMouse(); };
            View3D.MouseLeftButtonUp += (s, e) => View3D.ReleaseMouseCapture();
            View3D.MouseMove += View3D_MouseMove;
            ShowMatrices(Matrix4.Identity());
        }

        private void View3D_MouseMove(object sender, MouseEventArgs e)
        {
            if (!View3D.IsMouseCaptured) return;
            Point p = e.GetPosition(View3D);
            yaw += (p.X - mouse.X) * 0.5;
            pitch += (p.Y - mouse.Y) * 0.5;
            mouse = p;
            Redraw();
        }

        private static double Read(TextBox box)
        {
            double v;
            if (double.TryParse(box.Text.Trim().Replace(',', '.'), NumberStyles.Float,
                                CultureInfo.InvariantCulture, out v)) return v;
            throw new ArgumentException("Неверное число: \"" + box.Text + "\"");
        }
        private void Apply(Func<Matrix4> create)
        {
            try
            {
                Matrix4 m = create();
                total = m * total;
                ShowMatrices(m);
                Redraw();
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(ex.Message, "Ошибка ввода");
            }
        }

        private void ShowMatrices(Matrix4 last)
        {
            LastMatrix.Text = last.ToString();
            TotalMatrix.Text = total.ToString();
        }

        private void Scale_Click(object sender, RoutedEventArgs e)
        {
            Apply(() =>
            {
                double x = Read(Sx), y = Read(Sy), z = Read(Sz);
                if (x == 0 || y == 0 || z == 0) throw new ArgumentException("Коэффициент масштаба не может быть 0.");
                return Matrix4.Scale(x, y, z);
            });
        }

        private void Move_Click(object sender, RoutedEventArgs e)
        {
            Apply(() => Matrix4.Translation(Read(Dx), Read(Dy), Read(Dz)));
        }

        private void Rotate_Click(object sender, RoutedEventArgs e)
        {
            Apply(() =>
            {
                double[] a = { Read(X1), Read(Y1), Read(Z1), Read(X2), Read(Y2), Read(Z2) };
                Matrix4 m = Matrix4.RotationAroundAxis(a[0], a[1], a[2], a[3], a[4], a[5], Read(Angle));
                axis = a;
                return m;
            });
        }

        private void Reset_Click(object sender, RoutedEventArgs e)
        {
            total = Matrix4.Identity();
            axis = null;
            yaw = -35; pitch = 25; zoom = 1;
            ShowMatrices(Matrix4.Identity());
            Redraw();
        }

        private void Redraw()
        {
            double a = yaw * Math.PI / 180, b = pitch * Math.PI / 180;
            Matrix4 camera = Matrix4.RotationX(Math.Cos(b), Math.Sin(b)) * Matrix4.RotationY(Math.Cos(a), Math.Sin(a));

            View3D.Render("3D-вид", new[] { "X", "Y", "Z" }, p =>
            {
                double[] q = camera.Transform(p[0], p[1], p[2]);
                return new Point(q[0], q[1]);
            }, total, axis, zoom);
            ViewXY.Render("Проекция на Oxy (z = 0)", new[] { "X", "Y", null }, p => new Point(p[0], p[1]), total, axis, zoom);
            ViewXZ.Render("Проекция на Oxz (y = 0)", new[] { "X", null, "Z" }, p => new Point(p[0], p[2]), total, axis, zoom);
            ViewYZ.Render("Проекция на Oyz (x = 0)", new[] { null, "Y", "Z" }, p => new Point(p[1], p[2]), total, axis, zoom);
        }
    }
}
