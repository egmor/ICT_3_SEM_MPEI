using System;

namespace DiamondKartCup.Core
{
    internal static class ParameterImpact
    {
        public const int SignificantPercent = 10;
        public const int ModeratePercent = 3;

        public static string Describe(double current, double candidate)
        {
            double delta = candidate - current;
            const double tolerance = 1e-9;
            if (Math.Abs(delta) < tolerance) return "Без изменений";

            double percent = Math.Abs(delta) / Math.Abs(current) * 100;
            string magnitude = percent >= SignificantPercent - tolerance ? "Значительное"
                : percent >= ModeratePercent - tolerance ? "Среднее" : "Незначительное";
            string direction = delta > 0 ? "повышение" : "уменьшение";
            return magnitude + " " + direction;
        }
    }
}
