using System;

namespace DiamondKartCup.Core
{
    internal enum PartParameter
    {
        Stroke, Displacement, EngineRpm, Compression, FuelTank, Turbo, BoostPressure, TurbineRpm,
        MotorPower, BatteryCapacity, BatteryType, Cornering, Launch, Braking, Weight
    }

    internal static class ParameterExamples
    {
        public sealed record Comparison(string Heading, SetupEstimate Before, SetupEstimate After);

        private static readonly Track Track = Track.Create(2.0);
        private static readonly Pilot Driver = new Pilot("", 85, 70);

        public static Comparison[] For(PartParameter parameter) => parameter switch
        {
            PartParameter.Stroke => OppositeDirections(
                "При переходе на 2 такта", "При переходе на 4 такта",
                Engine(_ => { }), Engine(engine => engine.Stroke = EngineStroke.TwoStroke)),
            PartParameter.Displacement => BothDirections(delta => Engine(engine => engine.DisplacementCc += 25 * delta)),
            PartParameter.EngineRpm => BothDirections(delta => Engine(engine => engine.MaxRpm += 500 * delta)),
            PartParameter.Compression => BothDirections(delta => Engine(engine => engine.CompressionRatio += 0.5 * delta)),
            PartParameter.FuelTank => BothDirections(delta => Engine(engine => engine.TankLiters += 0.5 * delta)),
            PartParameter.Turbo => OppositeDirections("При включении", "При выключении", Engine(_ => { }), Turbo(_ => { })),
            PartParameter.BoostPressure => BothDirections(delta => Turbo(engine => engine.BoostBar += 0.1 * delta)),
            PartParameter.TurbineRpm => BothDirections(delta => Turbo(engine => engine.TurbineRpm += 10000 * delta)),
            PartParameter.MotorPower => BothDirections(delta => Electric(motor => motor.PowerKw += delta)),
            PartParameter.BatteryCapacity => BothDirections(delta => Electric(motor => motor.CapacityKwh += 0.1 * delta)),
            PartParameter.BatteryType => BatteryTypes(),
            PartParameter.Cornering => BothDirections(delta => WithPilot(new Pilot("", Driver.Skill + delta, Driver.WeightKg))),
            PartParameter.Launch => BothDirections(delta => WithPilot(new Pilot("", Driver.Skill, Driver.WeightKg, Driver.LaunchSkill + 5 * delta))),
            PartParameter.Braking => BothDirections(delta => WithPilot(new Pilot("", Driver.Skill, Driver.WeightKg, Driver.LaunchSkill, Driver.BrakingSkill + 5 * delta))),
            PartParameter.Weight => BothDirections(delta => WithPilot(new Pilot("", Driver.Skill, Driver.WeightKg + 5 * delta))),
            _ => throw new ArgumentOutOfRangeException(nameof(parameter))
        };

        private static Comparison[] BothDirections(Func<int, SetupEstimate> estimate)
        {
            var baseline = estimate(0);
            return new[]
            {
                new Comparison("При уменьшении", baseline, estimate(-1)),
                new Comparison("При увеличении", baseline, estimate(1))
            };
        }

        private static Comparison[] OppositeDirections(string first, string second, SetupEstimate before, SetupEstimate after)
            => new[] { new Comparison(first, before, after), new Comparison(second, after, before) };

        private static Comparison[] BatteryTypes()
        {
            var baseline = Electric(_ => { });
            return new[]
            {
                new Comparison("При переходе с LiFePO₄ на свинцово-кислотную", baseline,
                    Electric(motor => motor.Chemistry = BatteryChemistry.LeadAcid)),
                new Comparison("При переходе с LiFePO₄ на NMC", baseline,
                    Electric(motor => motor.Chemistry = BatteryChemistry.LiIonNmc))
            };
        }

        private static CombustionSpec ReferenceEngine(CombustionSpec engine)
        {
            engine.Stroke = EngineStroke.FourStroke;
            engine.DisplacementCc = 225;
            engine.MaxRpm = 9500;
            engine.CompressionRatio = 10;
            engine.TankLiters = 2;
            return engine;
        }

        private static SetupEstimate Engine(Action<CombustionSpec> change)
        {
            var engine = ReferenceEngine(new CombustionSpec());
            change(engine);
            return WithEngine(engine);
        }

        private static SetupEstimate Turbo(Action<TurboCombustionSpec> change)
        {
            var engine = new TurboCombustionSpec();
            ReferenceEngine(engine);
            change(engine);
            return WithEngine(engine);
        }

        private static SetupEstimate WithEngine(CombustionSpec engine)
        {
            var kart = new KartConfig { Ice = engine, Motor = null, Pilot = Driver };
            return SetupEstimate.For(kart, Track, kart.IceCost);
        }

        private static SetupEstimate Electric(Action<ElectricSpec> change)
        {
            var motor = new ElectricSpec { PowerKw = 12, CapacityKwh = 2.5, Chemistry = BatteryChemistry.LiFePO4 };
            change(motor);
            var kart = new KartConfig { Ice = null, Motor = motor, Pilot = Driver };
            return SetupEstimate.For(kart, Track, kart.MotorCost);
        }

        private static SetupEstimate WithPilot(Pilot pilot)
        {
            var kart = new KartConfig { Ice = ReferenceEngine(new CombustionSpec()), Motor = null, Pilot = pilot };
            return SetupEstimate.For(kart, Track, kart.PilotCost);
        }
    }
}
