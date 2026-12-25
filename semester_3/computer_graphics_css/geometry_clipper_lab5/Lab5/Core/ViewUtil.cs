using System;

namespace Lab5
{
    public static class ViewUtil
    {
        public static double NiceStep(double raw)
        {
            double e = Math.Pow(10.0, Math.Floor(Math.Log10(raw)));
            double f = raw / e;
            double n = f <= 1 ? 1 : (f <= 2 ? 2 : (f <= 5 ? 5 : 10));
            return n * e;
        }
    }
}
