using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Shapes;

namespace RasterDemo
{
    /// <summary>Окно с результатами: два линейных графика (время и цена итерации) и таблицы (по одной на входной файл).</summary>
    public class ResultsWindow : Window
    {
        public class Row
        {
            public string Alg { get; set; }
            public string Time { get; set; }
            public string PerSeg { get; set; }
            public string Iters { get; set; }
        }

        static readonly Brush[] Colors =
        {
            new SolidColorBrush(Color.FromRgb(0, 122, 204)),
            new SolidColorBrush(Color.FromRgb(242, 140, 40)),
            new SolidColorBrush(Color.FromRgb(46, 139, 87))
        };

        public ResultsWindow(string title, List<TestReport> reports)
        {
            Title = title;
            Width = 900; Height = 760;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;

            var panel = new StackPanel { Margin = new Thickness(14) };
            panel.Children.Add(MakeLineChart("Время работы алгоритмов", "Время, мс ",
                                             reports, r => r.TimeMs, true));
            panel.Children.Add(MakeLineChart("Время одной итерации", "нс на итерацию",
                                             reports, r => r.Iterations > 0 ? r.TimeMs * 1e6 / r.Iterations : 0, false));
            panel.Children.Add(new TextBlock
            {
                Foreground = Brushes.Gray,
                FontSize = 11.5,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 0, 16),
                Text = "Верхний график: время одного прохода по всем отрезкам файла. Шкала логарифмическая - каждое деление в 10 раз " +
                       "больше предыдущего, поэтому одновременно видны и короткие, и длинные отрезки. " +
                       "Нижний график: то же время, делённое на число итераций, то есть цена одного шага алгоритма."
            });
            foreach (TestReport rep in reports) panel.Children.Add(MakeBlock(rep));

            Content = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Content = panel };
        }

        static UIElement MakeLineChart(string title, string yTitle, List<TestReport> reports,
                                       Func<AlgoResult, double> value, bool log)
        {
            const double W = 820, H = 340, L = 78, R = 24, T = 56, B = 62;
            double plotW = W - L - R, plotH = H - T - B;
            int n = reports.Count, m = reports[0].Results.Count;
            var c = new Canvas { Width = W, Height = H, HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 0, 0, 10) };

            double[][] vals = new double[m][];
            double mn = double.MaxValue, mx = 0;
            for (int k = 0; k < m; k++)
            {
                vals[k] = new double[n];
                for (int i = 0; i < n; i++)
                {
                    double v = value(reports[i].Results[k]);
                    vals[k][i] = v;
                    if (v > 0) mn = Math.Min(mn, v);
                    mx = Math.Max(mx, v);
                }
            }
            if (mx <= 0) { mn = 1; mx = 10; }

            var major = new List<double>();
            var minor = new List<double>();
            Func<double, double> pos;
            if (log)
            {
                int dlo = (int)Math.Floor(Math.Log10(mn)), dhi = (int)Math.Ceiling(Math.Log10(mx));
                if (dhi == dlo) dhi = dlo + 1;
                for (int d = dlo; d <= dhi; d++)
                {
                    major.Add(Math.Pow(10, d));
                    if (d < dhi)
                        for (int q = 2; q <= 9; q++) minor.Add(q * Math.Pow(10, d));
                }
                pos = val => (Math.Log10(Math.Max(val, 1e-12)) - dlo) / (dhi - dlo);
            }
            else
            {
                double step = NiceStep(mx / 5);
                double top = Math.Ceiling(mx / step - 1e-9) * step;
                for (double t = 0; t <= top + step / 1000; t += step) major.Add(t);
                pos = val => val / top;
            }
            Func<double, double> Y = val => T + plotH - pos(val) * plotH;
            Func<int, double> X = idx => L + plotW * (idx + 0.5) / n;

            Brush gridBrush = new SolidColorBrush(Color.FromRgb(200, 200, 200));
            Brush minorBrush = new SolidColorBrush(Color.FromRgb(236, 236, 236));
            var dots = new DoubleCollection(new double[] { 2, 3 });

            AddText(c, title, 0, 4, W, TextAlignment.Center, 14, true, Brushes.Black);

            foreach (double q in minor)
            {
                double y = Y(q);
                c.Children.Add(new Line { X1 = L, X2 = W - R, Y1 = y, Y2 = y, Stroke = minorBrush, StrokeThickness = 1 });
            }
            foreach (double t in major)
            {
                double y = Y(t);
                c.Children.Add(new Line { X1 = L, X2 = W - R, Y1 = y, Y2 = y, Stroke = gridBrush, StrokeThickness = 1, StrokeDashArray = dots });
                AddText(c, t.ToString(log ? "0.###" : "0.##"), 0, y - 9, L - 6, TextAlignment.Right, 11, false, Brushes.Gray);
            }
            for (int i = 0; i < n; i++)
            {
                double x = X(i);
                c.Children.Add(new Line { X1 = x, X2 = x, Y1 = T, Y2 = T + plotH, Stroke = gridBrush, StrokeThickness = 1, StrokeDashArray = dots });
                AddText(c, reports[i].Input.Label, x - plotW / n / 2, T + plotH + 6, plotW / n, TextAlignment.Center, 12, false, Brushes.Black);
            }
            c.Children.Add(new Line { X1 = L, X2 = L, Y1 = T, Y2 = T + plotH, Stroke = Brushes.Gray, StrokeThickness = 1 });
            c.Children.Add(new Line { X1 = L, X2 = W - R, Y1 = T + plotH, Y2 = T + plotH, Stroke = Brushes.Gray, StrokeThickness = 1 });

            for (int k = 0; k < m; k++)
            {
                var line = new Polyline { Stroke = Colors[k % Colors.Length], StrokeThickness = 2, Points = new PointCollection() };
                for (int i = 0; i < n; i++) line.Points.Add(new Point(X(i), Y(vals[k][i])));
                c.Children.Add(line);
            }
            for (int k = 0; k < m; k++)
            {
                Brush col = Colors[k % Colors.Length];
                for (int i = 0; i < n; i++)
                {
                    double x = X(i), y = Y(vals[k][i]);
                    var dot = new Ellipse { Width = 9, Height = 9, Fill = col };
                    Canvas.SetLeft(dot, x - 4.5); Canvas.SetTop(dot, y - 4.5);
                    c.Children.Add(dot);

                    int rank = 0;
                    for (int j = 0; j < m; j++) if (vals[j][i] > vals[k][i]) rank++;
                    string txt = vals[k][i].ToString("0.#");
                    if (rank == 0) AddText(c, txt, x - 35, y - 22, 70, TextAlignment.Center, 11.5, true, col);
                    else if (rank == m - 1) AddText(c, txt, x - 35, y + 7, 70, TextAlignment.Center, 11.5, true, col);
                    else AddText(c, txt, x + 9, y - 9, 70, TextAlignment.Left, 11.5, true, col);
                }
            }

            for (int k = 0; k < m; k++)
                AddLegend(c, 12 + k * 190, 38, Colors[k % Colors.Length], reports[0].Results[k].Name);

            AddText(c, "Выборка (макс. длина отрезка)", L, H - 24, plotW, TextAlignment.Center, 12, false, Brushes.Black);
            var yl = new TextBlock
            {
                Text = yTitle,
                Width = plotH,
                TextAlignment = TextAlignment.Center,
                FontSize = 12,
                Foreground = Brushes.Black,
                RenderTransform = new RotateTransform(-90)
            };
            Canvas.SetLeft(yl, 4); Canvas.SetTop(yl, T + plotH);
            c.Children.Add(yl);

            return c;
        }

        static double NiceStep(double raw)
        {
            double pow = Math.Pow(10, Math.Floor(Math.Log10(raw)));
            double f = raw / pow;
            double nice = f <= 1 ? 1 : f <= 2 ? 2 : f <= 5 ? 5 : 10;
            return nice * pow;
        }

        static void AddLegend(Canvas c, double x, double y, Brush col, string text)
        {
            c.Children.Add(new Line { X1 = x, X2 = x + 22, Y1 = y, Y2 = y, Stroke = col, StrokeThickness = 2 });
            var dot = new Ellipse { Width = 8, Height = 8, Fill = col };
            Canvas.SetLeft(dot, x + 7); Canvas.SetTop(dot, y - 4);
            c.Children.Add(dot);
            AddText(c, text, x + 28, y - 9, 150, TextAlignment.Left, 12, false, Brushes.Black);
        }

        static void AddText(Canvas c, string text, double x, double y, double width, TextAlignment align, double size, bool bold, Brush fg)
        {
            var tb = new TextBlock
            {
                Text = text,
                Width = width,
                TextAlignment = align,
                FontSize = size,
                Foreground = fg,
                FontWeight = bold ? FontWeights.Bold : FontWeights.Normal
            };
            Canvas.SetLeft(tb, x); Canvas.SetTop(tb, y);
            c.Children.Add(tb);
        }

        static UIElement MakeBlock(TestReport rep)
        {
            var box = new StackPanel { Margin = new Thickness(0, 0, 0, 18) };

            box.Children.Add(new TextBlock { Text = rep.Input.Title, FontSize = 16, FontWeight = FontWeights.Bold });

            string info = "Отрезков: " + rep.Input.Count;
            if (rep.Input.Skipped > 0) info += " (пропущено слишком больших: " + rep.Input.Skipped + ")";
            box.Children.Add(new TextBlock { Text = info, Margin = new Thickness(0, 3, 0, 0) });

            box.Children.Add(new TextBox
            {
                Text = "Файл: " + rep.Input.Path,
                IsReadOnly = true,
                BorderThickness = new Thickness(0),
                Background = Brushes.Transparent,
                Foreground = Brushes.Gray,
                FontSize = 11.5,
                TextWrapping = TextWrapping.Wrap
            });

            var rows = new List<Row>();
            foreach (AlgoResult r in rep.Results)
            {
                rows.Add(new Row
                {
                    Alg = r.Name,
                    Time = r.TimeMs.ToString("0.###"),
                    PerSeg = r.UsPerSeg.ToString("0.####"),
                    Iters = r.Iterations.ToString("N0")
                });
            }

            var grid = new DataGrid
            {
                ItemsSource = rows,
                AutoGenerateColumns = false,
                IsReadOnly = true,
                CanUserAddRows = false,
                CanUserDeleteRows = false,
                HeadersVisibility = DataGridHeadersVisibility.Column,
                GridLinesVisibility = DataGridGridLinesVisibility.All,
                Margin = new Thickness(0, 6, 0, 0)
            };
            AddCol(grid, "Алгоритм", "Alg", 1.4);
            AddCol(grid, "Время, мс", "Time", 1);
            AddCol(grid, "мкс / отрезок", "PerSeg", 1.1);
            AddCol(grid, "Итераций", "Iters", 1.2);
            box.Children.Add(grid);

            AlgoResult fast = rep.Results[0], slow = rep.Results[0];
            foreach (AlgoResult r in rep.Results)
            {
                if (r.TimeMs < fast.TimeMs) fast = r;
                if (r.TimeMs > slow.TimeMs) slow = r;
            }
            string sum = "Быстрее: " + fast.Name;
            if (fast.TimeMs > 0 && fast != slow)
                sum += " (в " + (slow.TimeMs / fast.TimeMs).ToString("0.##") + " раза быстрее, чем " + slow.Name + ")";
            box.Children.Add(new TextBlock { Text = sum, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 6, 0, 0) });

            return box;
        }

        static void AddCol(DataGrid g, string header, string prop, double weight)
        {
            g.Columns.Add(new DataGridTextColumn
            {
                Header = header,
                Binding = new Binding(prop),
                Width = new DataGridLength(weight, DataGridLengthUnitType.Star)
            });
        }
    }
}