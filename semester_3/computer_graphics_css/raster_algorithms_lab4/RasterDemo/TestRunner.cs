using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;

namespace RasterDemo
{
    public class TestInput
    {
        public string Title;
        public string Label;
        public string Path;
        public int[] Seg;
        public int Count;
    }

    public class AlgoResult
    {
        public string Name;
        public double TimeMs;
        public double UsPerSeg;
        public long Iterations;
    }

    public class TestReport
    {
        public TestInput Input;
        public List<AlgoResult> Results = new List<AlgoResult>();
    }

    public static class TestRunner
    {
        public const int MaxLimit = 10000;
        const int StartRange = 500;
        public const int MaxCount = 1000000;
        const long MaxArea = 64L * 1000 * 1000;
        const int Rounds = 1;
        public const string NameStep = "Пошаговый";
        public const string NameDda = "ЦДА (DDA)";
        public const string NameBres = "Брезенхем";

        delegate int LineFn(bool[] pts, int x1, int y1, int x2, int y2);

        class Algo
        {
            public string Name; public LineFn Fn;
            public Algo(string n, LineFn f) { Name = n; Fn = f; }
        }

        static readonly Algo[] Algos =
        {
            new Algo(NameStep, Raster.StepByStep),
            new Algo(NameDda, Raster.DDA),
            new Algo(NameBres, Raster.Bresenham)
        };

        public static string DefaultDir()
        {
            string dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "tests");
            try { Directory.CreateDirectory(dir); return dir; }
            catch
            {
                dir = Path.Combine(Path.GetTempPath(), "RasterDemoTests");
                Directory.CreateDirectory(dir);
                return dir;
            }
        }

        public static void Generate(string path, int limit, int count, Random rnd, int seed)
        {
            using (var sw = new StreamWriter(path, false, new UTF8Encoding(false)))
            {
                sw.WriteLine(count);
                for (int i = 0; i < count; i++)
                {
                    int x1 = rnd.Next(-StartRange, StartRange + 1);
                    int y1 = rnd.Next(-StartRange, StartRange + 1);
                    double len = rnd.NextDouble() * limit, ang = rnd.NextDouble() * 2 * Math.PI;
                    int x2 = x1 + (int)(len * Math.Cos(ang));
                    int y2 = y1 + (int)(len * Math.Sin(ang));
                    sw.WriteLine(x1 + " " + y1 + " " + x2 + " " + y2);
                }
            }
        }

        public static TestInput Load(string path)
        {
            var inp = new TestInput { Path = path };
            var nums = new List<int>();
            int lineNo = 0;
            foreach (string raw in File.ReadLines(path))
            {
                lineNo++;
                string line = raw.Trim();
                if (line.Length == 0) continue;
                foreach (string tok in line.Split(new[] { ' ', '\t', ',', ';' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    int v;
                    int.TryParse(tok, NumberStyles.Integer, CultureInfo.InvariantCulture, out v);
                    nums.Add(v);
                }
            }
            int n = nums[0];

            var seg = new int[4 * n];
            int cnt = 0;
            for (int i = 0; i < n; i++)
            {
                int x1 = nums[1 + 4 * i], y1 = nums[2 + 4 * i], x2 = nums[3 + 4 * i], y2 = nums[4 + 4 * i];
                long w = Math.Abs((long)x2 - x1) + 1, h = Math.Abs((long)y2 - y1) + 1;
                seg[4 * cnt] = x1; seg[4 * cnt + 1] = y1; seg[4 * cnt + 2] = x2; seg[4 * cnt + 3] = y2;
                cnt++;
            }
            inp.Seg = seg; inp.Count = cnt;
            return inp;
        }

        public static TestReport Run(TestInput inp, Action<string> progress)
        {
            int n = inp.Count;
            int[] s = inp.Seg;
            var rep = new TestReport { Input = inp };

            long maxArea = 1;
            for (int i = 0; i < n; i++)
            {
                long a = (Math.Abs((long)s[4 * i + 2] - s[4 * i]) + 1) * (Math.Abs((long)s[4 * i + 3] - s[4 * i + 1]) + 1);
                if (a > maxArea) maxArea = a;
            }
            bool[] buf = new bool[maxArea];

            double[] best = new double[Algos.Length];
            long[] iters = new long[Algos.Length];
            for (int a = 0; a < best.Length; a++) best[a] = double.MaxValue;

            int warm = Math.Min(n, 1000);


            for (int round = -1; round < Rounds; round++)
            {
                if (progress != null)
                    progress(inp.Title + ": замер времени, " + (round < 0 ? "прогрев" : "круг " + (round + 1) + " из " + Rounds) + "...");
                int cnt = round < 0 ? warm : n;
                for (int k = 0; k < Algos.Length; k++)
                {
                    int a = (k + round + 1) % Algos.Length;
                    LineFn f = Algos[a].Fn;
                    long it = 0;
                    long t0 = Stopwatch.GetTimestamp();
                    for (int i = 0; i < cnt; i++)
                        it += f(buf, s[4 * i], s[4 * i + 1], s[4 * i + 2], s[4 * i + 3]);
                    long dt = Stopwatch.GetTimestamp() - t0;
                    if (round >= 0)
                    {
                        iters[a] = it;
                        double ms = dt * 1000.0 / Stopwatch.Frequency;
                        if (ms < best[a]) best[a] = ms;
                    }
                }
            }

            for (int a = 0; a < Algos.Length; a++)
            {
                rep.Results.Add(new AlgoResult
                {
                    Name = Algos[a].Name,
                    TimeMs = best[a],
                    UsPerSeg = best[a] * 1000.0 / n,
                    Iterations = iters[a]
                });
            }
            return rep;
        }
    }
}
