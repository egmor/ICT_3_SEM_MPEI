namespace DiamondKartCup.Core
{
    public static class OpponentAi
    {
        public static KartConfig Build(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Rookie:
                    return Kart(100, 7000, 9, 5, PilotPool.All[5]);
                case Difficulty.Amateur:
                    return Kart(120, 9000, 10, 8, PilotPool.All[4]);
                case Difficulty.Pro:
                    return Kart(180, 11000, 11, 18, PilotPool.All[2]);
                default:
                    var kart = Kart(220, 12000, 11, 14, PilotPool.All[1]);
                    kart.Policy = BoostPolicy.Combined;
                    return kart;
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
                Policy = BoostPolicy.ElectricFirst
            };
        }
    }
}
