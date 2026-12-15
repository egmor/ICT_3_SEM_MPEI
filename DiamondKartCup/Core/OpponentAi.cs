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
                    return alternate ? Kart(230, 12000, 11, 14, PilotPool.All[2])
                        : Kart(220, 12000, 11, 13, PilotPool.All[1]);
            }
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
