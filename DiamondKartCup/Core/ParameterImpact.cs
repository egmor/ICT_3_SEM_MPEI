using System;

namespace DiamondKartCup.Core
{
    internal enum ImpactMagnitude { None, Slight, Moderate, Significant }

    internal readonly record struct ParameterImpact(string Description, ImpactMagnitude Magnitude, bool Increased)
    {
        public const int SignificantPercent = 10;
        public const int ModeratePercent = 3;

        public static ParameterImpact Compare(double current, double candidate)
        {
            double delta = candidate - current;
            const double tolerance = 1e-9;
            if (Math.Abs(delta) < tolerance)
                return new ParameterImpact("Без изменений", ImpactMagnitude.None, false);

            double percent = Math.Abs(delta) / Math.Abs(current) * 100;
            ImpactMagnitude magnitude = percent >= SignificantPercent - tolerance ? ImpactMagnitude.Significant
                : percent >= ModeratePercent - tolerance ? ImpactMagnitude.Moderate : ImpactMagnitude.Slight;
            string adjective = magnitude switch
            {
                ImpactMagnitude.Significant => "Значительное",
                ImpactMagnitude.Moderate => "Среднее",
                _ => "Незначительное"
            };
            bool increased = delta > 0;
            string direction = increased ? "повышение" : "уменьшение";
            return new ParameterImpact(adjective + " " + direction, magnitude, increased);
        }
    }
}
