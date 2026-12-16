using System;

namespace DiamondKartCup.Core
{
    internal enum StartPenalty { None, FalseStart, MissedStart }

    internal sealed class RaceStart
    {
        public const int LightCount = 5;
        public const double ReactionLimitSeconds = 1;
        private const double LightInterval = 0.55;
        private readonly double lightsOutAt;

        public double? SignalTime { get; private set; }
        public double? ReactionTime { get; private set; }
        public StartPenalty Penalty { get; private set; }

        public RaceStart(double holdSeconds) => lightsOutAt = LightCount * LightInterval + holdSeconds;

        public static double PickOpponentReaction(Random random) => random.Next(20, 36) / 100.0;

        public int LitLightsAt(double elapsed) => SignalTime.HasValue ? 0
            : Math.Clamp((int)(elapsed / LightInterval), 0, LightCount);

        public void Update(double elapsed)
        {
            if (Penalty != StartPenalty.None || ReactionTime.HasValue) return;

            if (!SignalTime.HasValue && elapsed >= lightsOutAt)
                SignalTime = elapsed;
            if (SignalTime.HasValue && elapsed > SignalTime.Value + ReactionLimitSeconds)
                Penalty = StartPenalty.MissedStart;
        }

        public void Press(double elapsed)
        {
            if (Penalty != StartPenalty.None || ReactionTime.HasValue) return;

            if (!SignalTime.HasValue || elapsed < SignalTime.Value)
                Penalty = StartPenalty.FalseStart;
            else if (elapsed > SignalTime.Value + ReactionLimitSeconds)
                Penalty = StartPenalty.MissedStart;
            else
                ReactionTime = elapsed - SignalTime.Value;
        }
    }

    internal sealed record RaceResult(double? PlayerTime, double? OpponentTime, double? PlayerReaction,
        double? OpponentReaction, StartPenalty Penalty = StartPenalty.None)
    {
        public bool Won => Penalty == StartPenalty.None && PlayerTime <= OpponentTime;
    }
}
