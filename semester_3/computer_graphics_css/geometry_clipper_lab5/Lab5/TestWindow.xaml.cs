using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Lab5.Geo;

namespace Lab5
{
    /// Таблица тест-кейсов с маркерами вырожденных случаев.
    public partial class TestWindow : Window
    {
        public event Action<int> ShowSegmentCase;
        public event Action<int> ShowPolygonCase;

        readonly List<string[]> segRows = new List<string[]>();
        readonly List<string[]> polyRows = new List<string[]>();
        string[] segHeads, polyHeads;
        int failed, total;

        public TestWindow()
        {
            InitializeComponent();
            FillSegments();
            FillPolygons();
            Summary.Text = "Пройдено " + (total - failed) + " из " + total;

            BtnClose.Click += (s, e) => Close();
            BtnCopy.Click += (s, e) => CopyCurrent();
            SegGrid.MouseDoubleClick += (s, e) =>
            {
                if (SegGrid.SelectedIndex >= 0 && ShowSegmentCase != null) ShowSegmentCase(SegGrid.SelectedIndex);
            };
            PolyGrid.MouseDoubleClick += (s, e) =>
            {
                if (PolyGrid.SelectedIndex >= 0 && ShowPolygonCase != null) ShowPolygonCase(PolyGrid.SelectedIndex);
            };
        }

        static string Num(double v) { return v.ToString("G6", CultureInfo.InvariantCulture); }

        static string SegText(Segment s)
        {
            return "(" + Num(s.A.X) + "; " + Num(s.A.Y) + ") - (" + Num(s.B.X) + "; " + Num(s.B.Y) + ")";
        }

        // колонки привязаны к элементам массива строк: [0], [1], ...; последняя - итог (OK / ОШИБКА)
        static void Setup(DataGrid grid, string[] heads, List<string[]> rows)
        {
            grid.Columns.Clear();
            for (int i = 0; i < heads.Length; i++)
            {
                var col = new DataGridTextColumn { Header = heads[i], Binding = new Binding("[" + i + "]") };
                if (i == heads.Length - 1)
                {
                    var st = new Style(typeof(TextBlock));
                    var ok = new DataTrigger { Binding = new Binding("[" + i + "]"), Value = "OK" };
                    ok.Setters.Add(new Setter(TextBlock.ForegroundProperty, new SolidColorBrush(Color.FromRgb(20, 130, 60))));
                    var bad = new DataTrigger { Binding = new Binding("[" + i + "]"), Value = "ОШИБКА" };
                    bad.Setters.Add(new Setter(TextBlock.ForegroundProperty, new SolidColorBrush(Color.FromRgb(200, 30, 30))));
                    st.Triggers.Add(ok);
                    st.Triggers.Add(bad);
                    col.ElementStyle = st;
                }
                grid.Columns.Add(col);
            }
            grid.ItemsSource = rows;
        }

        void FillSegments()
        {
            Box w = TestCases.TestWindow();
            ConvexClipper cb = ConvexClipper.FromRect(w);
            List<SegTest> tests = TestCases.SegmentTests();

            segHeads = new[] { "№", "Случай", "Маркер", "Отрезок", "Ожидается", "Средняя точка", "Сазерленд-Коэн", "Сайрус-Бек", "Итог" };
            for (int i = 0; i < tests.Count; i++)
            {
                SegTest t = tests[i];
                var r = new Segment[3];
                var vis = new bool[3];
                vis[0] = SegmentClip.ClipMidPoint(t.Seg, w, out r[0], null);
                vis[1] = SegmentClip.ClipSutherlandCohen(t.Seg, w, out r[1], null);
                vis[2] = cb.Clip(t.Seg, out r[2], null);

                bool ok = true;
                var shown = new string[3];
                for (int k = 0; k < 3; k++)
                {
                    shown[k] = vis[k] ? SegText(r[k]) : "невидим";
                    if (vis[k] != t.Visible || (t.Visible && !TestCases.SameSegment(r[k], t.Expected))) ok = false;
                }
                segRows.Add(new[]
                {
                    (i + 1).ToString(), t.Name, t.Marker, SegText(t.Seg),
                    t.Visible ? SegText(t.Expected) : "невидим",
                    shown[0], shown[1], shown[2], ok ? "OK" : "ОШИБКА"
                });
                total++;
                if (!ok) failed++;
            }
            Setup(SegGrid, segHeads, segRows);
        }

        void FillPolygons()
        {
            List<PolyTest> tests = TestCases.PolygonTests();
            polyHeads = new[] { "№", "Случай", "Маркер", "Контуров ожидается", "Контуров получено", "Расхождений в пробных точках", "Итог" };
            for (int i = 0; i < tests.Count; i++)
            {
                PolyTest t = tests[i];
                WAResult res = PolygonClip.WeilerAtherton(t.Subject, t.Clipper);
                int bad = TestCases.PolygonMismatches(t.Subject, t.Clipper, res.Contours);
                bool ok = bad == 0 && res.Contours.Count == t.Contours;
                polyRows.Add(new[]
                {
                    (i + 1).ToString(), t.Name, t.Marker, t.Contours.ToString(), res.Contours.Count.ToString(),
                    bad.ToString(), ok ? "OK" : "ОШИБКА"
                });
                total++;
                if (!ok) failed++;
            }
            Setup(PolyGrid, polyHeads, polyRows);
        }

        void CopyCurrent()
        {
            bool seg = Tabs.SelectedIndex == 0;
            string[] heads = seg ? segHeads : polyHeads;
            List<string[]> rows = seg ? segRows : polyRows;
            var sb = new StringBuilder();
            sb.AppendLine(string.Join("\t", heads));
            foreach (string[] r in rows) sb.AppendLine(string.Join("\t", r));
            Clipboard.SetText(sb.ToString());
        }
    }
}
