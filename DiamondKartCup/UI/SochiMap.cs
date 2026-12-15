using System;
using System.Drawing;

namespace DiamondKartCup.UI
{
    internal static class SochiMap
    {
        // Осевая линия на схеме в пикселях, начиная со стартовой прямой.
        private static readonly PointF[] Centerline =
        {
            new PointF(1288.2f, 257.8f), new PointF(1171.5f, 408.5f), new PointF(1151.0f, 428.0f),
            new PointF(1126.5f, 444.5f), new PointF(1082.5f, 462.0f), new PointF(670.0f, 533.5f),
            new PointF(662.5f, 527.5f), new PointF(657.5f, 504.5f), new PointF(650.5f, 493.5f),
            new PointF(595.5f, 431.0f), new PointF(561.5f, 403.0f), new PointF(528.5f, 390.0f),
            new PointF(506.0f, 386.5f), new PointF(475.5f, 389.0f), new PointF(444.5f, 400.0f),
            new PointF(419.5f, 416.5f), new PointF(402.5f, 435.0f), new PointF(385.0f, 466.5f),
            new PointF(377.0f, 500.0f), new PointF(378.0f, 527.0f), new PointF(383.0f, 549.0f),
            new PointF(420.5f, 641.5f), new PointF(416.5f, 656.0f), new PointF(394.0f, 669.5f),
            new PointF(175.5f, 774.5f), new PointF(158.5f, 777.5f), new PointF(144.5f, 766.5f),
            new PointF(99.5f, 637.5f), new PointF(95.5f, 614.0f), new PointF(97.5f, 589.0f),
            new PointF(118.0f, 516.0f), new PointF(122.5f, 507.0f), new PointF(130.5f, 502.5f),
            new PointF(319.5f, 492.0f), new PointF(326.5f, 487.5f), new PointF(344.5f, 440.5f),
            new PointF(347.5f, 422.0f), new PointF(305.0f, 255.5f), new PointF(307.0f, 244.0f),
            new PointF(316.0f, 236.5f), new PointF(370.5f, 218.5f), new PointF(424.5f, 210.5f),
            new PointF(483.0f, 212.5f), new PointF(541.5f, 224.5f), new PointF(605.0f, 242.5f),
            new PointF(655.0f, 261.0f), new PointF(706.5f, 286.5f), new PointF(805.5f, 342.0f),
            new PointF(856.5f, 363.0f), new PointF(897.0f, 371.5f), new PointF(939.0f, 372.5f),
            new PointF(1012.0f, 360.0f), new PointF(1016.5f, 365.5f), new PointF(1029.5f, 421.5f),
            new PointF(1039.5f, 429.0f), new PointF(1059.0f, 432.5f), new PointF(1087.5f, 426.0f),
            new PointF(1109.5f, 412.5f), new PointF(1169.5f, 338.0f), new PointF(1168.0f, 330.5f),
            new PointF(1132.5f, 298.5f), new PointF(1130.5f, 286.0f), new PointF(1133.0f, 279.0f),
            new PointF(1275.5f, 91.0f), new PointF(1280.0f, 87.5f), new PointF(1289.0f, 89.0f),
            new PointF(1374.0f, 137.0f), new PointF(1375.5f, 146.5f), new PointF(1370.5f, 156.5f),
            new PointF(1308.5f, 231.5f)
        };

        private static readonly double[] Distances = Measure();

        // Сопоставление поворотов в симуляции и на схеме: масштаб рисунка местами отличается.
        private static readonly double[] TrackAnchors =
            { 0, 0.03428, 0.16465, 0.27250, 0.39027, 0.46741, 0.58342, 0.77317, 0.83467, 0.85408, 0.91812, 0.94580, 1 };
        private static readonly int[] MapAnchors =
            { 0, 1, 5, 18, 25, 32, 39, 52, 58, 62, 65, 67, Centerline.Length };

        public static PointF PositionAt(double progress)
        {
            double distance = MapDistance(Math.Clamp(progress, 0, 1));
            if (distance == Distances[^1]) return Centerline[0];

            int index = Array.BinarySearch(Distances, distance);
            if (index >= 0) return Centerline[index];

            int next = ~index;
            var a = Centerline[next - 1];
            var b = Centerline[next % Centerline.Length];
            float fraction = (float)((distance - Distances[next - 1]) / (Distances[next] - Distances[next - 1]));
            return new PointF(a.X + (b.X - a.X) * fraction, a.Y + (b.Y - a.Y) * fraction);
        }

        private static double MapDistance(double progress)
        {
            int index = Array.BinarySearch(TrackAnchors, progress);
            if (index >= 0) return Distances[MapAnchors[index]];
            int next = ~index;
            int previous = next - 1;
            double length = TrackAnchors[next] - TrackAnchors[previous];
            double t = (progress - TrackAnchors[previous]) / length;
            double first = Distances[MapAnchors[previous]];
            double last = Distances[MapAnchors[next]];

            double Slope(int segment) => (Distances[MapAnchors[segment + 1]] - Distances[MapAnchors[segment]]) /
                (TrackAnchors[segment + 1] - TrackAnchors[segment]);
            double slope = (last - first) / length;
            double firstSlope = Math.Min(slope, Slope(previous == 0 ? TrackAnchors.Length - 2 : previous - 1));
            double lastSlope = Math.Min(slope, Slope(next == TrackAnchors.Length - 1 ? 0 : next));
            // Монотонная интерполяция сохраняет скорость непрерывной на границах участков.
            return first + (last - first) * t * t * (3 - 2 * t) +
                length * t * (1 - t) * (firstSlope * (1 - t) - lastSlope * t);
        }

        private static double[] Measure()
        {
            var distances = new double[Centerline.Length + 1];
            for (int i = 0; i < Centerline.Length; i++)
            {
                var a = Centerline[i];
                var b = Centerline[(i + 1) % Centerline.Length];
                double dx = b.X - a.X, dy = b.Y - a.Y;
                distances[i + 1] = distances[i] + Math.Sqrt(dx * dx + dy * dy);
            }
            return distances;
        }
    }
}
