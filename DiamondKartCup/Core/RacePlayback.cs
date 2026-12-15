using System;

namespace DiamondKartCup.Core
{
    internal sealed class RacePlayback
    {
        private double realAnchor;
        private double raceAnchor;
        public int Speed { get; private set; } = 1;

        // Реальное время отсчитывается от конца стартового отсчёта.
        public double TimeAt(double elapsed) => raceAnchor + Math.Max(0, elapsed - realAnchor) * Speed;

        public void SetSpeed(int speed, double elapsed)
        {
            raceAnchor = TimeAt(elapsed);
            realAnchor = Math.Max(0, elapsed);
            Speed = speed;
        }
    }
}
