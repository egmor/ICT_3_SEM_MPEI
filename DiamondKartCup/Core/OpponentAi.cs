namespace DiamondKartCup.Core
{
    public static class OpponentAi
    {
        public static KartConfig Build(Difficulty difficulty, bool alternate)
        {
            switch (difficulty)
            {
                case Difficulty.Rookie:
                    return alternate ? Kart(110, 7500, 9, 5, PilotPool.All[5])
                        : Kart(100, 7000, 9, 5, PilotPool.All[4]);
                case Difficulty.Amateur:
                    return alternate ? Kart(170, 11000, 11, 14, PilotPool.All[3])
                        : Kart(145, 10500, 11, 12, PilotPool.All[2]);
                case Difficulty.Pro:
                    return alternate ? Kart(200, 11000, 11, 18, PilotPool.All[3])
                        : Kart(180, 11000, 11, 18, PilotPool.All[2]);
                default:
                    return alternate ? Kart(230, 12000, 11, 15, PilotPool.All[2])
                        : Kart(220, 12000, 11, 7, PilotPool.All[1]);
            }
        }

        internal static KartConfig BuildCustom(int budget, Track track)
        {
            KartConfig best = null;
            double bestTime = double.PositiveInfinity;
            foreach (var pilot in PilotPool.All)
            foreach (int displacement in new[] { 0, 100, 145, 180, 220, 250 })
            foreach (int power in new[] { 0, 6, 10, 14, 18, 24, 30 })
            {
                if (displacement == 0 && power == 0) continue;
                int rpm = Limits.MaxRpmFor(EngineStroke.TwoStroke, displacement);
                var kart = Kart(displacement, rpm, 10, power, pilot);
                if (displacement == 0) kart.Ice = null;
                if (power == 0) kart.Motor = null;
                if (kart.TotalCost > budget) continue;
                double time = RaceSimulator.Run(kart, track).TotalTime;
                if (time >= bestTime) continue;
                bestTime = time;
                best = kart;
            }
            return best ?? throw new System.ArgumentOutOfRangeException(nameof(budget));
        }

        private static KartConfig Kart(int displacement, int rpm, double compression, double electricKw, Pilot pilot)
        {
            return new KartConfig
            {
                Ice = new CombustionSpec
                {
                    DisplacementCc = displacement, MaxRpm = rpm, CompressionRatio = compression, TankLiters = 1
                },
                Motor = new ElectricSpec
                {
                    PowerKw = electricKw,
                    Chemistry = BatteryChemistry.LiIonNmc,
                    CapacityKwh = System.Math.Max(0.5, electricKw / 20)
                },
                Pilot = pilot,
                EngineName = $"Серия {displacement}",
                MotorName = $"Импульс {electricKw}"
            };
        }
    }
}
