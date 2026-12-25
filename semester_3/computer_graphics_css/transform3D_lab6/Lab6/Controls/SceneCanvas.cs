using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using Lab6.Core;

namespace Lab6.Controls
{
    public class SceneCanvas : Canvas
    {
        public void Render(string title, string[] names, Func<double[], Point> project,
                           Matrix4 total, double[] axis, double zoom)
        {
            Children.Clear();
            double w = ActualWidth, h = ActualHeight;
            double unit = Math.Min(w, h) / 16 * zoom;
            Func<double[], Point> screen = p =>
            {
                Point q = project(p);
                return new Point(w / 2 + q.X * unit, h / 2 - q.Y * unit);
            };

            Brush[] colors = { Brushes.Red, Brushes.Green, Brushes.Blue };
            for (int i = 0; i < 3; i++)
            {
                if (names[i] == null) continue;
                Func<double, Point> at = t =>
                {
                    var p = new double[3];
                    p[i] = t;
                    return screen(p);
                };
                Line(this, at(-7), at(7), colors[i], 1);
                Text(this, names[i], at(7), colors[i]);
                for (int t = -6; t <= 6; t++)
                {
                    if (t == 0) continue;
                    Point m = at(t);
                    var dot = new Ellipse { Width = 3, Height = 3, Fill = colors[i] };
                    Canvas.SetLeft(dot, m.X - 1.5);
                    Canvas.SetTop(dot, m.Y - 1.5);
                    Children.Add(dot);
                    if (t % 2 == 0) Text(this, t.ToString(), m, Brushes.Gray);
                }
            }

            // Преобразованные вершины: всегда из исходного массива, ошибки не накапливаются
            var points = new Point[LetterModel.Vertices.GetLength(0)];
            for (int i = 0; i < points.Length; i++)
                points[i] = screen(total.Transform(LetterModel.Vertices[i, 0],
                                                   LetterModel.Vertices[i, 1],
                                                   LetterModel.Vertices[i, 2]));
            foreach (int[] edge in LetterModel.Edges)
                Line(this, points[edge[0]], points[edge[1]], Brushes.Black, 1.5);

            if (axis != null)
            {
                Func<double, Point> onAxis = t => screen(new[]
                {
                    axis[0] + (axis[3] - axis[0]) * t,
                    axis[1] + (axis[4] - axis[1]) * t,
                    axis[2] + (axis[5] - axis[2]) * t
                });
                Line(this, onAxis(-3), onAxis(4), Brushes.DarkOrange, 1).StrokeDashArray = new DoubleCollection { 5, 3 };
            }

            Text(this, title, new Point(6, 4), Brushes.Black);
        }

        private static Line Line(Canvas c, Point a, Point b, Brush brush, double thickness)
        {
            var line = new Line { X1 = a.X, Y1 = a.Y, X2 = b.X, Y2 = b.Y, Stroke = brush, StrokeThickness = thickness };
            c.Children.Add(line);
            return line;
        }

        private static void Text(Canvas c, string text, Point at, Brush brush)
        {
            var block = new TextBlock { Text = text, Foreground = brush, FontSize = 11 };
            Canvas.SetLeft(block, at.X + 2);
            Canvas.SetTop(block, at.Y);
            c.Children.Add(block);
        }
    }
}
