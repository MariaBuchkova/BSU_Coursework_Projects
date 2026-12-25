using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Windows;

namespace RasterDemo
{
    public partial class MainWindow : Window
    {
        const int Runs = 1000;
        const long MaxSpan = 20000;

        bool[] pts = new bool[1];
        int pw = 1, ph = 1, pminX, pminY;
        Func<int> runner;
        public MainWindow()
        {
            InitializeComponent();
            cbAlg.SelectedIndex = 0;
            Loaded += delegate { Build(); };
            cv.MouseMove += delegate (object s, System.Windows.Input.MouseEventArgs e)
            {
                int x, y;
                cv.ToCell(e.GetPosition(cv), out x, out y);
                tbStatus.Text = "Курсор: (" + x + ", " + y + ")\n" +
                                "Клетка: " + (Cell(x, y) ? "закрашена" : "пуста") + "\n" +
                                "Масштаб: " + cv.Scale.ToString("0.#") + " px/пиксель\n";
            };
        }

        bool Cell(int x, int y)
        {
            int ix = x - pminX, iy = y - pminY;
            return ix >= 0 && iy >= 0 && ix < pw && iy < ph && pts[iy * pw + ix];
        }

        static double TimeUs(Action a)
        {
            a(); a();
            long t = Stopwatch.GetTimestamp();
            for (int i = 0; i < Runs; i++) a();
            return (Stopwatch.GetTimestamp() - t) * 1e6 / Stopwatch.Frequency / Runs;
        }

        void FitView() { cv.Fit(pminX, pminX + pw - 1, pminY, pminY + ph - 1); }

        void Build()
        {
            int x1, y1, x2, y2, r;
            if (!int.TryParse(tbX1.Text, out x1) || !int.TryParse(tbY1.Text, out y1) ||
                !int.TryParse(tbX2.Text, out x2) || !int.TryParse(tbY2.Text, out y2) ||
                !int.TryParse(tbR.Text, out r) || r < 0)
            {
                MessageBox.Show("Введите корректные целые числа (R >= 0).");
                return;
            }

            int a = cbAlg.SelectedIndex;
            long spanX = a < 3 ? Math.Abs((long)x2 - x1) + 1 : 2L * r + 1;
            long spanY = a < 3 ? Math.Abs((long)y2 - y1) + 1 : 2L * r + 1;
            if (spanX > MaxSpan || spanY > MaxSpan)
            {
                MessageBox.Show("Максимальный размер области - " + MaxSpan + " клеток по каждой оси (для окружности 2R+1 <= " + MaxSpan + ").");
                return;
            }

            //отсекаем квадрат
            int nx, ny, nw, nh;
            if (a < 3) { nx = Math.Min(x1, x2); ny = Math.Min(y1, y2); nw = Math.Abs(x2 - x1) + 1; nh = Math.Abs(y2 - y1) + 1; }
            else { nx = x1 - r; ny = y1 - r; nw = nh = 2 * r + 1; }

            bool[] arr;
            try { arr = new bool[nw * nh]; }
            catch (OutOfMemoryException)
            {
                MessageBox.Show("Не хватает памяти для массива " + nw + "x" + nh + " (bool = 1 байт на клетку). Уменьшите размер или соберите проект как x64.");
                return;
            }
            pts = arr; pw = nw; ph = nh; pminX = nx; pminY = ny;

            if (a == 0) runner = () => Raster.StepByStep(arr, x1, y1, x2, y2);
            else if (a == 1) runner = () => Raster.DDA(arr, x1, y1, x2, y2);
            else if (a == 2) runner = () => Raster.Bresenham(arr, x1, y1, x2, y2);
            else runner = () => Raster.BresenhamCircle(arr, x1, y1, r);

            // первый прогон
            int done = runner();
            int filled = 0;
            for (int i = 0; i < arr.Length; i++) if (arr[i]) filled++;

            cv.Pts = pts; cv.PW = pw; cv.PH = ph; cv.PMinX = pminX; cv.PMinY = pminY;
            cv.HasLine = a < 3;
            cv.LX1 = x1; cv.LY1 = y1; cv.LX2 = x2; cv.LY2 = y2;
            cv.HasCircle = a == 3;
            cv.CCx = x1; cv.CCy = y1; cv.CR = r;
            FitView();

            // замер
            var run = runner;
            double us = TimeUs(() => run());
            tbInfo.Text = "Итераций: " + done + "\n" +
                          "Закрашено клеток: " + filled + "\n" +
                          "Время (среднее из " + Runs + "): " + us.ToString("0.###") + " мкс";

            cv.InvalidateVisual();
        }

        void Build_Click(object s, RoutedEventArgs e) { Build(); }
        void ZoomIn_Click(object s, RoutedEventArgs e) { cv.ZoomAt(new Point(cv.ActualWidth / 2, cv.ActualHeight / 2), 1.3); }
        void ZoomOut_Click(object s, RoutedEventArgs e) { cv.ZoomAt(new Point(cv.ActualWidth / 2, cv.ActualHeight / 2), 1 / 1.3); }
        void Fit_Click(object s, RoutedEventArgs e) { FitView(); }



        void BaseTest_Click(object s, RoutedEventArgs e)
        {
            RunTests("Базовое тестирование", progress =>
            {
                var list = new List<TestReport>();
                string dir = TestRunner.DefaultDir();
                list.Add(GenerateAndRun(dir, "test_1_len100.txt", "Тест 1", 100, 100000, progress));
                list.Add(GenerateAndRun(dir, "test_2_len1000.txt", "Тест 2", 1000, 100000, progress));
                list.Add(GenerateAndRun(dir, "test_3_len10000.txt", "Тест 3", 10000, 100000, progress));
                return list;
            });
        }

        static TestReport GenerateAndRun(string dir, string fileName, string name, int limit, int count, Action<string> progress)
        {
            string path = Path.Combine(dir, fileName);
            int seed = Environment.TickCount ^ (limit * 7919);
            progress(name + ": генерация файла...");
            TestRunner.Generate(path, limit, count, new Random(seed), seed);
            var inp = TestRunner.Load(path);
            inp.Title = name + ": макс. длина " + limit + ", " + count + " отрезков";
            inp.Label = name + ": длина до " + limit;
            return TestRunner.Run(inp, progress);
        }

        async void RunTests(string title, Func<Action<string>, List<TestReport>> job)
        {
            btnBase.IsEnabled = false;
            tbTest.Text = "Выполняется...";
            Action<string> progress = msg => Dispatcher.BeginInvoke(new Action(() => tbTest.Text = msg));
            try
            {
                List<TestReport> reports = await Task.Run(() => job(progress));
                tbTest.Text = "Готово. Входные файлы: " + Path.GetDirectoryName(reports[0].Input.Path);
                var w = new ResultsWindow(title, reports);
                w.Owner = this;
                w.Show();
            }
            catch (Exception ex)
            {
                tbTest.Text = "";
                MessageBox.Show(ex.Message, "Ошибка теста");
            }
            finally
            {
                btnBase.IsEnabled = true;
            }
        }
    }
}
