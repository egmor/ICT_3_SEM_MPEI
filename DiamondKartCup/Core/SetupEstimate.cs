namespace DiamondKartCup.Core
{
    internal readonly record struct SetupEstimate(int PartCost, double PowerKw, double LapSeconds)
    {
        public static SetupEstimate For(KartConfig kart, Track track, int partCost)
        {
            double icePower = kart.Ice == null ? 0 : EngineModel.PeakPowerKw(kart.Ice);
            double electricPower = kart.Motor?.PowerKw ?? 0;
            return new SetupEstimate(partCost, icePower + electricPower, RaceSimulator.Run(kart, track).TotalTime);
        }
    }
}
