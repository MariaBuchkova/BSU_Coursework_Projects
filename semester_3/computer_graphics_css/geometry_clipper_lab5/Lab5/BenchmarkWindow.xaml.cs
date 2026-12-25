using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Lab5.Geo;
using Microsoft.Win32;

namespace Lab5
{
    /// Измерения для отчёта: время отсечения от глубины дерева и от плотности данных.
    public partial class BenchmarkWindow : Window
    {
        sealed class Measure
        {
            public double BuildMs, TreeMs, BruteMs, Visible;
            public int Nodes;
        }

        sealed class BenchResult
        {
            public PlotSeries Tree1, Brute1, Tree2, Brute2;
            public int BestDepth;
            public string Csv;
        }

        public BenchmarkWindow()
        {
            InitializeComponent();
            BtnRun.Click += async (s, e) => await Run();
            BtnCsv.Click += (s, e) => SaveCsv();
            BtnPng.Click += (s, e) => SavePng();
        }

        static int ReadInt(System.Windows.Controls.TextBox tb, int def, int min, int max)
        {
            int v;
            if (!int.TryParse(tb.Text.Trim(), out v)) v = def;
            return Math.Max(min, Math.Min(max, v));
        }

        // усреднённое время запроса окном 100x80 в случайных местах области 1000x1000
        static Measure DoMeasure(Segment[] data, Box area, int depth, int cap, int windows)
        {
            var m = new Measure();
            var tree = new Quadtree();
            var sw = Stopwatch.StartNew();
            tree.Build(data, area, depth, cap);
            m.BuildMs = sw.Elapsed.TotalMilliseconds;
            m.Nodes = tree.NodeCount;

            var rng = new Random(77);
            var ws = new List<Box>();
            for (int i = 0; i < windows; i++)
            {
                double x = rng.NextDouble() * 900, y = rng.NextDouble() * 900 * 0.92;
                ws.Add(new Box(x, y, x + 100, y + 80));
            }

            var output = new List<Segment>();
            var st = new QueryStats();
            double vis = 0;
            sw.Restart();
            foreach (Box w in ws)
            {
                tree.ClipWindow(w, output, null, st);
                vis += st.Visible;
            }
            m.TreeMs = sw.Elapsed.TotalMilliseconds / windows;
            m.Visible = vis / windows;

            int brute = Math.Min(windows, 20);
            sw.Restart();
            for (int i = 0; i < brute; i++) Quadtree.ClipBruteForce(data, ws[i], output, st);
            m.BruteMs = sw.Elapsed.TotalMilliseconds / brute;
            return m;
        }

        static string F(double v, int d) { return v.ToString("F" + d, CultureInfo.InvariantCulture); }

        static BenchResult RunBenchmark(int N, int windows, int cap, int maxDepth, IProgress<int> progress)
        {
            var area = new Box(0, 0, 1000, 1000);
            var res = new BenchResult();
            var csv = new StringBuilder("experiment,depth,N,density_per_10k_units2,nodes,build_ms,query_tree_ms,query_brute_ms,avg_visible\n");
            Action<string, int, int, Measure> line = (name, depth, n, m) =>
                csv.Append(name).Append(',').Append(depth).Append(',').Append(n).Append(',')
                   .Append(F(n / 100.0, 1)).Append(',').Append(m.Nodes).Append(',').Append(F(m.BuildMs, 1)).Append(',')
                   .Append(F(m.TreeMs, 4)).Append(',').Append(F(m.BruteMs, 4)).Append(',').Append(F(m.Visible, 1)).Append('\n');
            int done = 0;

            // 1. зависимость от глубины при фиксированном N
            Segment[] data = SceneIO.RandomSegments(N, area, 20.0, 1);
            Quadtree.SortSpatially(data, area);
            var tree1 = new PlotSeries { Name = "квадродерево", Color = Color.FromRgb(30, 110, 200) };
            var brute1 = new PlotSeries { Name = "полный перебор", Color = Color.FromRgb(210, 70, 50) };
            int bestDepth = 1;
            double bestMs = 1e300;
            for (int d = 1; d <= maxDepth; d++)
            {
                Measure m = DoMeasure(data, area, d, cap, windows);
                tree1.X.Add(d); tree1.Y.Add(m.TreeMs);
                brute1.X.Add(d); brute1.Y.Add(m.BruteMs);
                line("depth", d, N, m);
                if (m.TreeMs < bestMs) { bestMs = m.TreeMs; bestDepth = d; }
                progress.Report(++done);
            }

            // 2. зависимость от плотности при лучшей глубине
            var tree2 = new PlotSeries { Name = tree1.Name, Color = tree1.Color };
            var brute2 = new PlotSeries { Name = brute1.Name, Color = brute1.Color };
            double[] fractions = { 0.1, 0.25, 0.5, 1.0 };
            foreach (double f in fractions)
            {
                int n = Math.Max(1000, (int)(N * f));
                Segment[] d2 = SceneIO.RandomSegments(n, area, 20.0, 2);
                Quadtree.SortSpatially(d2, area);
                Measure m = DoMeasure(d2, area, bestDepth, cap, windows);
                double density = n / 100.0;
                tree2.X.Add(density); tree2.Y.Add(m.TreeMs);
                brute2.X.Add(density); brute2.Y.Add(m.BruteMs);
                line("density", bestDepth, n, m);
                progress.Report(++done);
            }

            res.Tree1 = tree1; res.Brute1 = brute1; res.Tree2 = tree2; res.Brute2 = brute2;
            res.BestDepth = bestDepth;
            res.Csv = csv.ToString();
            return res;
        }

        async Task Run()
        {
            BtnRun.IsEnabled = false;
            int N = ReadInt(TbN, 500000, 10000, 2000000);
            int windows = ReadInt(TbWindows, 200, 10, 2000);
            int cap = ReadInt(TbCap, 32, 1, 512);
            const int maxDepth = 12;
            Bar.Maximum = maxDepth + 4;
            Bar.Value = 0;
            var progress = new Progress<int>(v => Bar.Value = v);
            try
            {
                BenchResult res = await Task.Run(() => RunBenchmark(N, windows, cap, maxDepth, progress));
                DepthPlot.SetData("Время отсечения окном 100x80, N = " + N,
                                  "максимальная глубина дерева", "среднее время запроса, мс",
                                  new List<PlotSeries> { res.Tree1, res.Brute1 });
                DensityPlot.SetData("Время отсечения от плотности данных, глубина " + res.BestDepth,
                                    "плотность, отрезков на 10^4 ед.^2", "среднее время запроса, мс",
                                    new List<PlotSeries> { res.Tree2, res.Brute2 });
                CsvText.Text = res.Csv;
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Ошибка бенчмарка: " + ex.Message, Title);
            }
            finally
            {
                BtnRun.IsEnabled = true;
            }
        }

        void SaveCsv()
        {
            var dlg = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = "benchmark.csv" };
            if (dlg.ShowDialog() != true) return;
            try { File.WriteAllText(dlg.FileName, CsvText.Text, new UTF8Encoding(false)); }
            catch { MessageBox.Show(this, "Не удалось записать файл", Title); }
        }

        void SavePng()
        {
            PlotControl plot = Tabs.SelectedIndex == 0 ? DepthPlot : (Tabs.SelectedIndex == 1 ? DensityPlot : null);
            if (plot == null)
            {
                MessageBox.Show(this, "Выберите вкладку с графиком", Title);
                return;
            }
            var dlg = new SaveFileDialog { Filter = "PNG (*.png)|*.png", FileName = "plot.png" };
            if (dlg.ShowDialog() != true) return;
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(plot.Snapshot()));
            using (var fs = File.Create(dlg.FileName)) enc.Save(fs);
        }
    }
}
