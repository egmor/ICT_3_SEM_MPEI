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
                    return alternate ? Kart(230, 12000, 11, 17, PilotPool.All[2])
                        : Kart(220, 12000, 11, 9, PilotPool.All[1]);
            }
        }

        internal static KartConfig[] Grid(Difficulty level, bool alternate)
        {
            var grid = level switch
            {
                Difficulty.Rookie => new[] { Build(Difficulty.Pro, true), Build(Difficulty.Amateur, false),
                    Kart(142, 9500, 10, 8, PilotPool.All[4]), Build(Difficulty.Rookie, alternate) },
                Difficulty.Amateur => new[] { Build(Difficulty.Pro, true), Build(Difficulty.Amateur, alternate),
                    Kart(150, 10000, 10, 10, PilotPool.All[4]), Kart(120, 8500, 10, 8, PilotPool.All[5]) },
                Difficulty.Pro => new[] { Build(Difficulty.Pro, alternate), Kart(180, 10500, 11, 15, PilotPool.All[3]),
                    Kart(150, 10500, 11, 14, PilotPool.All[4]), Kart(140, 10000, 10, 13, PilotPool.All[5]) },
                _ => new[] { Build(Difficulty.Champion, alternate), Build(Difficulty.Champion, !alternate),
                    Kart(185, 11000, 11, 17, PilotPool.All[3]), Kart(160, 10500, 11, 14, PilotPool.All[4]) }
            };

            // Один пилот из гаража и три постоянных пилота команд соперников.
            var names = new[] { "Антон Белов", "Мария Соколова", "Иван Орлов", "Дарья Волкова" };
            int sharedSlot = level == Difficulty.Amateur ? 1 : 0;
            for (int i = 0; i < grid.Length; i++)
            {
                if (i == sharedSlot) continue;
                var driver = grid[i].Pilot;
                grid[i].Pilot = new Pilot(names[i], driver.Skill, driver.WeightKg);
            }
            return grid;
        }

        internal static KartConfig Custom(int budget, Track track, int slot)
        {
            var names = new[] { "Антон Белов", "Мария Соколова", "Иван Орлов", "Дарья Волкова", "Павел Лебедев" };
            KartConfig best = null;
            double bestTime = double.PositiveInfinity;
            foreach (int skill in new[] { 50, 75, 80, 85, 88, 92, 98 })
            foreach (int cc in new[] { 0, 100, 145, 180, 220, 250 })
            foreach (int power in new[] { 0, 3, 6, 10, 14, 18, 24, 30 })
            {
                if (cc == 0 && power == 0) continue;
                var pilot = new Pilot(names[slot], skill, skill == 50 ? 90 : 62 + slot * 3);
                var kart = Kart(cc, cc == 0 ? 5000 : Limits.MaxRpmFor(EngineStroke.TwoStroke, cc), 10, power, pilot);
                if (cc == 0) kart.Ice = null;
                if (power == 0) kart.Motor = null;
                if (power == 3)
                {
                    kart.Motor.Chemistry = BatteryChemistry.LeadAcid;
                    kart.Motor.CapacityKwh = 0.6;
                }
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
