using System;

namespace DiamondKartCup.Core
{
    public sealed class Track
    {
        public const string Name = "Сочи Автодром";

        // Осевая линия Сочи в игровом масштабе. Точки идут от стартовой прямой по ходу гонки.
        private static readonly double[,] Centerline =
        {
            { 301.9, 60.7 }, { 282.3, 90.9 }, { 277.9, 95.4 }, { 271.9, 100.0 },
            { 265.3, 103.6 }, { 255.8, 106.5 }, { 230.8, 113.2 }, { 193.6, 123.2 },
            { 153.8, 133.8 }, { 151.2, 133.5 }, { 150.3, 132.8 }, { 149.7, 130.3 },
            { 148.6, 126.8 }, { 147.0, 124.3 }, { 129.0, 106.7 }, { 122.6, 102.0 },
            { 114.6, 98.8 }, { 104.9, 97.9 }, { 95.5, 99.8 }, { 87.6, 104.0 },
            { 81.4, 109.7 }, { 77.6, 115.4 }, { 74.6, 122.3 }, { 73.5, 129.7 },
            { 74.0, 138.0 }, { 76.2, 145.1 }, { 87.4, 168.3 }, { 87.6, 171.0 },
            { 86.6, 173.0 }, { 84.0, 174.9 }, { 24.5, 210.3 }, { 22.7, 211.1 },
            { 19.9, 211.2 }, { 17.8, 209.9 }, { 16.4, 208.1 }, { 1.7, 175.2 },
            { 0.3, 169.6 }, { 0.0, 165.1 }, { 0.4, 160.1 }, { 4.2, 141.0 },
            { 4.9, 139.4 }, { 6.4, 138.6 }, { 8.3, 138.0 }, { 56.7, 130.8 },
            { 57.9, 130.3 }, { 59.0, 129.4 }, { 59.9, 128.1 }, { 62.9, 116.1 },
            { 63.2, 114.4 }, { 63.3, 112.1 }, { 63.1, 110.1 }, { 48.0, 67.7 },
            { 48.0, 66.0 }, { 48.6, 64.5 }, { 49.7, 63.0 }, { 51.4, 61.9 },
            { 66.5, 55.8 }, { 73.5, 54.1 }, { 80.0, 52.9 }, { 89.0, 52.3 },
            { 96.9, 52.4 }, { 106.0, 53.3 }, { 114.5, 54.9 }, { 129.5, 57.4 },
            { 137.5, 59.4 }, { 145.6, 62.4 }, { 154.5, 66.0 }, { 185.0, 79.8 },
            { 193.3, 82.8 }, { 200.9, 84.4 }, { 209.3, 85.1 }, { 218.0, 84.7 },
            { 226.1, 83.2 }, { 238.5, 79.6 }, { 240.8, 80.2 }, { 241.8, 81.7 },
            { 245.6, 94.9 }, { 247.5, 96.8 }, { 250.6, 97.9 }, { 253.9, 97.7 },
            { 258.7, 96.6 }, { 264.2, 93.9 }, { 269.0, 89.5 }, { 272.9, 84.0 },
            { 281.7, 71.3 }, { 282.1, 69.8 }, { 282.0, 68.6 }, { 280.3, 67.3 },
            { 272.3, 61.3 }, { 270.9, 59.3 }, { 270.4, 56.3 }, { 271.3, 53.7 },
            { 284.0, 34.0 }, { 295.4, 15.4 }, { 304.5, 1.3 }, { 306.6, 0.0 },
            { 309.2, 0.7 }, { 329.6, 9.8 }, { 331.5, 10.9 }, { 332.2, 12.6 },
            { 331.6, 14.5 }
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
            int m = Centerline.GetLength(0);
            var cum = new double[m + 1];
            for (int i = 0; i < m; i++)
            {
                int j = (i + 1) % m;
                cum[i + 1] = cum[i] + Math.Sqrt((Centerline[j, 0] - Centerline[i, 0]) * (Centerline[j, 0] - Centerline[i, 0]) + (Centerline[j, 1] - Centerline[i, 1]) * (Centerline[j, 1] - Centerline[i, 1]));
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
                tr.X[i] = Centerline[seg, 0] + (Centerline[j, 0] - Centerline[seg, 0]) * f;
                tr.Y[i] = Centerline[seg, 1] + (Centerline[j, 1] - Centerline[seg, 1]) * f;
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
