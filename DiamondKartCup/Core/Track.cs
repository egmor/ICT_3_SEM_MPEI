using System;
using System.Collections.Generic;

namespace DiamondKartCup.Core
{
    public sealed class Track
    {
        // Опорные точки трассы в метрах (замкнутый сплайн Катмулла-Рома).
        private static readonly double[,] Control =
        {
            { 20, 30 }, { 90, 28 }, { 170, 28 }, { 225, 40 }, { 255, 80 }, { 245, 125 }, { 205, 150 },
            { 160, 140 }, { 130, 115 }, { 100, 135 }, { 80, 175 }, { 40, 190 }, { 12, 150 }, { 15, 95 }
        };

        public double[] X { get; private set; }
        public double[] Y { get; private set; }
        public double[] Curvature { get; private set; }
        public double[] CornerSpeed { get; private set; }
        public double Spacing { get; private set; }
        public int Count { get; private set; }
        public double Length { get; private set; }

        public static Track Create(double spacing)
        {
            int cn = Control.GetLength(0);
            var dx = new List<double>();
            var dy = new List<double>();
            const int perSeg = 80;
            for (int s = 0; s < cn; s++)
            {
                double[] p0 = P(s - 1), p1 = P(s), p2 = P(s + 1), p3 = P(s + 2);
                for (int k = 0; k < perSeg; k++)
                {
                    double t = k / (double)perSeg, t2 = t * t, t3 = t2 * t;
                    dx.Add(0.5 * ((2 * p1[0]) + (-p0[0] + p2[0]) * t + (2 * p0[0] - 5 * p1[0] + 4 * p2[0] - p3[0]) * t2 + (-p0[0] + 3 * p1[0] - 3 * p2[0] + p3[0]) * t3));
                    dy.Add(0.5 * ((2 * p1[1]) + (-p0[1] + p2[1]) * t + (2 * p0[1] - 5 * p1[1] + 4 * p2[1] - p3[1]) * t2 + (-p0[1] + 3 * p1[1] - 3 * p2[1] + p3[1]) * t3));
                }
            }

            int m = dx.Count;
            var cum = new double[m + 1];
            for (int i = 0; i < m; i++)
            {
                int j = (i + 1) % m;
                cum[i + 1] = cum[i] + Math.Sqrt((dx[j] - dx[i]) * (dx[j] - dx[i]) + (dy[j] - dy[i]) * (dy[j] - dy[i]));
            }
            double total = cum[m];
            int n = Math.Max(16, (int)Math.Round(total / spacing));
            double step = total / n;

            var tr = new Track { Count = n, Spacing = step, Length = total, X = new double[n], Y = new double[n] };
            int seg = 0;
            for (int i = 0; i < n; i++)
            {
                double s = i * step;
                while (seg < m - 1 && cum[seg + 1] < s) seg++;
                double span = cum[seg + 1] - cum[seg];
                double f = span > 0 ? (s - cum[seg]) / span : 0;
                int j = (seg + 1) % m;
                tr.X[i] = dx[seg] + (dx[j] - dx[seg]) * f;
                tr.Y[i] = dy[seg] + (dy[j] - dy[seg]) * f;
            }

            var raw = new double[n];
            for (int i = 0; i < n; i++)
            {
                int a = (i + n - 1) % n, b = (i + 1) % n;
                double h1 = Math.Atan2(tr.Y[i] - tr.Y[a], tr.X[i] - tr.X[a]);
                double h2 = Math.Atan2(tr.Y[b] - tr.Y[i], tr.X[b] - tr.X[i]);
                double d = h2 - h1;
                while (d > Math.PI) d -= 2 * Math.PI;
                while (d < -Math.PI) d += 2 * Math.PI;
                raw[i] = Math.Abs(d) / step;
            }
            tr.Curvature = new double[n];
            tr.CornerSpeed = new double[n];
            for (int i = 0; i < n; i++)
            {
                double sum = 0;
                for (int k = -2; k <= 2; k++) sum += raw[(i + k + n) % n];
                tr.Curvature[i] = sum / 5.0;
                tr.CornerSpeed[i] = Math.Sqrt(SimConst.GripMu * SimConst.G / Math.Max(tr.Curvature[i], 1.0 / 400.0));
            }
            return tr;
        }

        private static double[] P(int i)
        {
            int n = Control.GetLength(0);
            int k = ((i % n) + n) % n;
            return new[] { Control[k, 0], Control[k, 1] };
        }

        // Общая осевая линия трассы для обоих болидов.
        public void PositionAt(double distance, out double x, out double y)
        {
            double position = (distance % Length + Length) % Length / Spacing;
            int i = Math.Min((int)position, Count - 1);
            int j = (i + 1) % Count;
            double fraction = position - i;
            x = X[i] + (X[j] - X[i]) * fraction;
            y = Y[i] + (Y[j] - Y[i]) * fraction;
        }
    }
}
