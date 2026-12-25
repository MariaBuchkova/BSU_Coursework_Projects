using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using Lab5.Geo;
using Microsoft.Win32;

namespace Lab5
{
    public partial class MainWindow : Window
    {
        bool bigReady;

        public MainWindow()
        {
            InitializeComponent();

            CbMode.SelectionChanged += (s, e) => OnModeChanged(CbMode.SelectedIndex);
            BtnOpen.Click += (s, e) => OpenFile();
            BtnSave.Click += (s, e) => SaveFile();
            BtnImg.Click += (s, e) => SaveImage();
            BtnPreset.Click += (s, e) => ApplyPreset();
            BtnRandom.Click += (s, e) => RandomSegments();
            BtnFit.Click += (s, e) => View.FitView();
            BtnTests.Click += (s, e) => ShowTests();
            BtnBench.Click += (s, e) => new BenchmarkWindow { Owner = this }.ShowDialog();
            BtnGen.Click += (s, e) => GenerateBig();
            CbAabb.Checked += (s, e) => View.Prefilter = true;
            CbAabb.Unchecked += (s, e) => View.Prefilter = false;
            CbTree.Checked += (s, e) => View.UseTree = true;
            CbTree.Unchecked += (s, e) => View.UseTree = false;
            CbAnim.Checked += (s, e) => View.SetAnimate(true);
            CbAnim.Unchecked += (s, e) => View.SetAnimate(false);
            CbShowAll.Checked += (s, e) => View.ShowAll = true;
            CbShowAll.Unchecked += (s, e) => View.ShowAll = false;
            TbDyn.TextChanged += (s, e) => View.SetDynamicPerFrame(ReadInt(TbDyn, 0, 0, 20000));

            View.StatsChanged += t => TbStats.Text = t;
            View.CursorMoved += t => StatusText.Text = t;
            View.Notice += t => StatusText.Text = t;

            CommandBindings.Add(new CommandBinding(ApplicationCommands.Open, (s, e) => OpenFile()));
            CommandBindings.Add(new CommandBinding(ApplicationCommands.Save, (s, e) => SaveFile()));

            OnModeChanged(0);
        }

        static int ReadInt(TextBox tb, int def, int min, int max)
        {
            int v;
            if (!int.TryParse(tb.Text.Trim(), out v)) v = def;
            return Math.Max(min, Math.Min(max, v));
        }

        void OpenFile_Click(object s, RoutedEventArgs e) { OpenFile(); }
        void SaveFile_Click(object s, RoutedEventArgs e) { SaveFile(); }
        void Exit_Click(object s, RoutedEventArgs e) { Close(); }

        // ---------------------------------------------------------------- режимы

        void EnsureDataForMode()
        {
            SceneData s = View.Scene.Clone();
            ClipMode m = View.Mode;
            bool changed = false;
            if ((m == ClipMode.PolyWindow || m == ClipMode.PolyConvex) && s.Polygons.Count == 0)
            {
                s.Polygons.Add(new List<Pt>
                {
                    new Pt(1, 1), new Pt(9, 1), new Pt(9, 9), new Pt(7, 9),
                    new Pt(7, 3), new Pt(3, 3), new Pt(3, 9), new Pt(1, 9)
                });
                if (m == ClipMode.PolyWindow) s.Window = new Box(0, 5, 10, 10);
                changed = true;
            }
            if (changed) View.SetScene(s);
        }

        void OnModeChanged(int index)
        {
            if (index < 0) return;
            ClipMode m = (ClipMode)index;
            GbBig.Visibility = m == ClipMode.BigData ? Visibility.Visible : Visibility.Collapsed;
            View.SetMode(m);
            EnsureDataForMode();
            if (m == ClipMode.BigData && !bigReady) GenerateBig();
        }

        // ---------------------------------------------------------------- файлы

        void OpenFile()
        {
            var dlg = new OpenFileDialog { Filter = "Текстовые файлы (*.txt;*.in;*.dat)|*.txt;*.in;*.dat|Все файлы (*.*)|*.*" };
            if (dlg.ShowDialog() != true) return;
            string text;
            try { text = File.ReadAllText(dlg.FileName, Encoding.UTF8); }
            catch { MessageBox.Show(this, "Не удалось открыть файл", Title); return; }

            SceneData s; string err;
            if (!SceneIO.ParseScene(text, out s, out err))
            {
                MessageBox.Show(this, "Ошибка в файле: " + err, Title);
                return;
            }
            // то, чего в файле нет, остаётся от текущей сцены
            if (s.ClipperPoly.Count == 0) s.ClipperPoly = new List<Pt>(View.Scene.ClipperPoly);
            View.SetScene(s);
            EnsureDataForMode();
            StatusText.Text = "Загружено отрезков: " + s.Segments.Count + ", многоугольников: " + s.Polygons.Count;
        }

        void SaveFile()
        {
            var dlg = new SaveFileDialog { Filter = "Текстовые файлы (*.txt)|*.txt", FileName = "scene.txt" };
            if (dlg.ShowDialog() != true) return;
            try { File.WriteAllText(dlg.FileName, SceneIO.SerializeScene(View.Scene), new UTF8Encoding(false)); }
            catch { MessageBox.Show(this, "Не удалось записать файл", Title); }
        }

        void SaveImage()
        {
            var dlg = new SaveFileDialog { Filter = "PNG (*.png)|*.png", FileName = "clip.png" };
            if (dlg.ShowDialog() != true) return;
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(View.Snapshot()));
            using (var fs = File.Create(dlg.FileName)) enc.Save(fs);
        }

        // ---------------------------------------------------------------- примеры

        void LoadPolygons(int kind)
        {
            SceneData s = View.Scene.Clone();
            s.Polygons.Clear();
            s.Window = new Box(0, 0, 10, 10);
            Func<double, double, double, double, bool, List<Pt>> sq = (x1, y1, x2, y2, ccw) =>
                ccw ? new List<Pt> { new Pt(x1, y1), new Pt(x2, y1), new Pt(x2, y2), new Pt(x1, y2) }
                    : new List<Pt> { new Pt(x1, y1), new Pt(x1, y2), new Pt(x2, y2), new Pt(x2, y1) };
            if (kind == 0)
            {
                s.Polygons.Add(new List<Pt> { new Pt(1, 1), new Pt(9, 1), new Pt(9, 9), new Pt(7, 9),
                                              new Pt(7, 3), new Pt(3, 3), new Pt(3, 9), new Pt(1, 9) });
                s.Window = new Box(0, 5, 10, 10);
            }
            else if (kind == 1)
            {
                s.Polygons.Add(sq(-2, -2, 12, 12, true));
                s.Polygons.Add(sq(3, 3, 7, 7, false));
                s.Window = new Box(1, 1, 9, 5);
            }
            else if (kind == 2)
            {
                s.Polygons.Add(new List<Pt> { new Pt(5, 0), new Pt(8, 10), new Pt(0, 4), new Pt(10, 4), new Pt(2, 10) });
                s.Window = new Box(1, 1, 9, 7);
            }
            else
            {
                s.Polygons.Add(new List<Pt> { new Pt(5, -5), new Pt(15, 5), new Pt(5, 15), new Pt(-5, 5) });
            }
            View.SetScene(s);
        }

        void ApplyPreset()
        {
            int k = CbPreset.SelectedIndex;
            SceneData s = View.Scene.Clone();
            if (k == 0)
            {
                // учебный пример: те же отрезки, что и при запуске
                var d = new SceneData();
                d.Window = new Box(-4, -3, 5, 4);
                d.Segments = new List<Segment>
                {
                    new Segment(-6, -1, 7, 2),  new Segment(-2, -2, 3, 3), new Segment(-7, 5, -1, 6),
                    new Segment(-5, -4, 6, 5),  new Segment(0, -6, 0, 6),  new Segment(6, -2, 8, 3),
                    new Segment(-4, -3, 5, -3), new Segment(-3, 6, 2, 1),  new Segment(1, 1, 1, 1)
                };
                d.ClipperPoly = s.ClipperPoly;
                d.Polygons = s.Polygons;
                View.SetScene(d);
            }
            else if (k == 1)
            {
                s.Window = TestCases.TestWindow();
                s.Segments.Clear();
                foreach (SegTest t in TestCases.SegmentTests()) s.Segments.Add(t.Seg);
                View.SetScene(s);
            }
            else if (k >= 2 && k <= 5)
            {
                LoadPolygons(k - 2);
            }
            else
            {
                int n = k == 6 ? 6 : (k == 7 ? 5 : 3);
                s.ClipperPoly.Clear();
                for (int i = 0; i < n; i++)
                    s.ClipperPoly.Add(new Pt(4.5 * Math.Cos(2 * Math.PI * i / n + Math.PI / 2),
                                             0.5 + 4.5 * Math.Sin(2 * Math.PI * i / n + Math.PI / 2)));
                View.SetScene(s);
            }
        }

        static int randomSeed = 1;

        void RandomSegments()
        {
            SceneData s = View.Scene.Clone();
            Box area = new Box(s.Window.Xmin - 6, s.Window.Ymin - 6, s.Window.Xmax + 6, s.Window.Ymax + 6);
            if (View.Mode == ClipMode.CyrusBeck && s.ClipperPoly.Count > 0)
            {
                double x0 = 1e18, y0 = 1e18, x1 = -1e18, y1 = -1e18;
                foreach (Pt p in s.ClipperPoly)
                {
                    x0 = Math.Min(x0, p.X); x1 = Math.Max(x1, p.X);
                    y0 = Math.Min(y0, p.Y); y1 = Math.Max(y1, p.Y);
                }
                area = new Box(x0 - 6, y0 - 6, x1 + 6, y1 + 6);
            }
            s.Segments = new List<Segment>(SceneIO.RandomSegments(ReadInt(TbRandom, 30, 1, 20000), area, 12.0, randomSeed++));
            View.SetScene(s);
        }

        // ---------------------------------------------------------------- большие данные

        void GenerateBig()
        {
            int n = ReadInt(TbBigN, 500000, 1000, 2000000);
            int depth = ReadInt(TbDepth, 8, 1, 14);
            int cap = ReadInt(TbCap, 32, 1, 512);
            StatusText.Text = "Создание базы из " + n + " отрезков и построение дерева…";
            Mouse.OverrideCursor = Cursors.Wait;
            try
            {
                View.GenerateBigData(n, depth, cap);
            }
            finally
            {
                Mouse.OverrideCursor = null;
            }
            bigReady = true;
            View.UseTree = CbTree.IsChecked == true;
            View.ShowAll = CbShowAll.IsChecked == true || n <= 50000;
            if (n <= 50000) CbShowAll.IsChecked = true;
            View.SetDynamicPerFrame(ReadInt(TbDyn, 0, 0, 20000));
        }

        // ---------------------------------------------------------------- окна

        void ShowTests()
        {
            var dlg = new TestWindow { Owner = this };
            dlg.ShowSegmentCase += i =>
            {
                List<SegTest> tests = TestCases.SegmentTests();
                SceneData s = View.Scene.Clone();
                s.Window = TestCases.TestWindow();
                s.Segments = new List<Segment> { tests[i].Seg };
                CbMode.SelectedIndex = (int)ClipMode.MidPoint;
                View.SetScene(s);
            };
            dlg.ShowPolygonCase += i =>
            {
                List<PolyTest> tests = TestCases.PolygonTests();
                if (!SegmentClip.IsConvex(tests[i].Clipper))
                {
                    StatusText.Text = "Вогнутый отсекатель проверяется только в таблице";
                    return;
                }
                SceneData s = View.Scene.Clone();
                s.Polygons = tests[i].Subject;
                s.ClipperPoly = tests[i].Clipper;
                CbMode.SelectedIndex = (int)ClipMode.PolyConvex;
                View.SetScene(s);
            };
            dlg.Show();
        }
    }
}
