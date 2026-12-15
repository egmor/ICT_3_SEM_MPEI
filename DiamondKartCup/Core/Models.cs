using System;
using System.Collections.Generic;

namespace DiamondKartCup.Core
{
    public enum EngineStroke { TwoStroke, FourStroke }
    public enum BatteryChemistry { LeadAcid, LiFePO4, LiIonNmc }
    public enum Difficulty { Rookie, Amateur, Pro, Champion }

    public class CombustionSpec
    {
        public EngineStroke Stroke { get; set; } = EngineStroke.TwoStroke;
        public int DisplacementCc { get; set; } = 120;
        public int MaxRpm { get; set; } = 11000;
        public double CompressionRatio { get; set; } = 12.0;
        public double TankLiters { get; set; } = 2.0;
    }

    public sealed class TurboCombustionSpec : CombustionSpec
    {
        public double BoostBar { get; set; } = 1.0;
        public int TurbineRpm { get; set; } = 120000;
    }

    public sealed class ElectricSpec
    {
        public double PowerKw { get; set; } = 12.0;
        public double CapacityKwh { get; set; } = 1.2;
        public BatteryChemistry Chemistry { get; set; } = BatteryChemistry.LiFePO4;
    }

    public sealed class Pilot
    {
        public string Name { get; }
        public int Skill { get; }                 // мастерство по шкале 50–99
        public double WeightKg { get; }
        public int LaunchSkill { get; }
        public int BrakingSkill { get; }
        public int Salary => SalaryFor(Skill, WeightKg, LaunchSkill, BrakingSkill);
        public double CornerSpeedFactor => 1.0 - (100 - Skill) * 0.004;

        public Pilot(string name, int skill, double weightKg, int launchSkill = 75, int brakingSkill = 75)
        {
            Name = name;
            Skill = skill;
            WeightKg = weightKg;
            LaunchSkill = launchSkill;
            BrakingSkill = brakingSkill;
        }

        public const int MinSkillPercent = 50;
        public const int MaxSkillPercent = 99;
        public const int MinWeightKg = 55;
        public const int MaxWeightKg = 90;
        public static int MinimumSalary => SalaryFor(MinSkillPercent, MaxWeightKg, MinSkillPercent, MinSkillPercent);

        private static int SalaryFor(int skill, double weightKg, int launchSkill, int brakingSkill)
        {
            double baseSalary = 5000 + (skill - MinSkillPercent) * 900;
            double experience = Math.Max(0, skill - 80) * 3200 + Math.Max(0, skill - 87) * 9000;
            int elitePremium = skill >= 90 ? 30000 : 0;
            double weightPremium = (MaxWeightKg - weightKg) * 650;
            double specialty = (launchSkill - 75) * 300 + (brakingSkill - 75) * 400;
            return Math.Max(5000, (int)Math.Round((baseSalary + experience + elitePremium + weightPremium + specialty) / 1000) * 1000);
        }
    }

    public static class PilotPool
    {
        public static readonly IReadOnlyList<Pilot> All = new List<Pilot>
        {
            new Pilot("Артём Громов",   98, 72, 75, 97),
            new Pilot("Елена Вихрева",  92, 56, 86, 86),
            new Pilot("Максим Дорин",   88, 68, 70, 85),
            new Pilot("Кирилл Стрелец", 85, 74, 95, 65),
            new Pilot("Ольга Шторм",    80, 60, 65, 94),
            new Pilot("Денис Новик",    75, 80, 90, 62),
            new Pilot("Илья Соколов", Pilot.MinSkillPercent, Pilot.MaxWeightKg, 50, 50),
        };
    }

    public static class Limits
    {
        public const int MinRpm = 5000;
        public const double MinCompression = 8.0;
        public const double MinTank = 1.0;
        public const double MaxTank = 6.0;
        public const double MinMotorKw = 3.0;
        public const double MaxMotorKw = 30.0;
        public const double MinCapacityKwh = 0.5;
        public const double MaxCapacityKwh = 5.0;

        public static double Clamp(double v, double lo, double hi) => v < lo ? lo : (v > hi ? hi : v);

        public static int MinDisplacement(EngineStroke s) => s == EngineStroke.TwoStroke ? 100 : 150;
        public static int MaxDisplacement(EngineStroke s) => s == EngineStroke.TwoStroke ? 250 : 400;

        public static int MaxRpmFor(EngineStroke s, int cc)
        {
            if (s == EngineStroke.FourStroke) return 12000;
            return (15000 - (cc - 100) * 20) / 500 * 500;
        }

        public static bool TurboAllowed(EngineStroke s) => s == EngineStroke.FourStroke;

        // Высокая степень сжатия с турбонаддувом приводит к детонации.
        public static double MaxCompressionFor(EngineStroke s, bool turbo) =>
            turbo ? 10.5 : (s == EngineStroke.TwoStroke ? 14.0 : 12.5);

        // Допустимый ток разряда батареи (в «С»): мощность не может превышать ёмкость * C.
        public static double MaxCRate(BatteryChemistry c) =>
            c == BatteryChemistry.LeadAcid ? 5.0 : (c == BatteryChemistry.LiFePO4 ? 12.0 : 20.0);
    }

    public static class EngineModel
    {
        public static double PeakPowerKw(CombustionSpec s)
        {
            double litres = s.DisplacementCc / 1000.0;
            double c = s.Stroke == EngineStroke.TwoStroke ? 14.5 : 10.5;
            double p = litres * (s.MaxRpm / 1000.0) * c * Math.Pow(s.CompressionRatio / 10.0, 0.9);
            p *= 1.0 - 0.010 * (s.MaxRpm - 5000) / 1000.0;
            if (s is TurboCombustionSpec turbo) p *= 1.0 + TurboGain(turbo);
            return p;
        }

        public static double PeakTorqueNm(CombustionSpec s) => PeakPowerKw(s) * 9549.0 / (0.8 * s.MaxRpm);

        public static double MassKg(CombustionSpec s)
        {
            double m = s.Stroke == EngineStroke.TwoStroke ? 4.5 + 0.055 * s.DisplacementCc : 7.0 + 0.075 * s.DisplacementCc;
            if (s is TurboCombustionSpec) m += 4.0;
            return m;
        }

        public static double FuelMassKg(CombustionSpec s) => s.TankLiters * 0.74;

        public static double FuelPerKwh(CombustionSpec s)
        {
            double b = s.Stroke == EngineStroke.TwoStroke ? 0.52 : 0.40;
            b *= 1.0 - 0.015 * (s.CompressionRatio - 10.0);
            if (s is TurboCombustionSpec turbo) b *= 1.0 + 0.18 * TurboGain(turbo);
            return b;
        }

        private static double TurboGain(TurboCombustionSpec turbo) =>
            0.28 * turbo.BoostBar * (0.65 + 0.35 * turbo.TurbineRpm / 120000.0);

        public static int Cost(CombustionSpec s)
        {
            bool two = s.Stroke == EngineStroke.TwoStroke;
            double c = two ? 28000 : 52000;
            c += s.DisplacementCc * (two ? 240.0 : 290.0);
            double k = (s.MaxRpm - 5000) / 1000.0;
            c += 2200.0 * k * k;
            c += 7000.0 * (s.CompressionRatio - 8.0);
            if (s is TurboCombustionSpec turbo) c += 24000 + 16000 * turbo.BoostBar + turbo.TurbineRpm / 15.0;
            c += 2500.0 * s.TankLiters;
            return (int)(Math.Round(c / 100.0) * 100.0);
        }
    }

    public static class MotorModel
    {
        public static double EnergyDensityWhPerKg(BatteryChemistry c) =>
            c == BatteryChemistry.LeadAcid ? 35.0 : (c == BatteryChemistry.LiFePO4 ? 110.0 : 170.0);

        public static double CostPerKwh(BatteryChemistry c) =>
            c == BatteryChemistry.LeadAcid ? 14000.0 : (c == BatteryChemistry.LiFePO4 ? 40000.0 : 62000.0);

        public static double DepthOfDischarge(BatteryChemistry c) =>
            c == BatteryChemistry.LeadAcid ? 0.50 : (c == BatteryChemistry.LiFePO4 ? 0.90 : 0.85);

        public static double UsableKwh(ElectricSpec s) => s.CapacityKwh * DepthOfDischarge(s.Chemistry);
        public static double BatteryMassKg(ElectricSpec s) => s.CapacityKwh * 1000.0 / EnergyDensityWhPerKg(s.Chemistry) * 1.15;
        public static double MotorMassKg(ElectricSpec s) => 1.5 + 0.5 * s.PowerKw;
        public static double MassKg(ElectricSpec s) => MotorMassKg(s) + BatteryMassKg(s);

        public static int Cost(ElectricSpec s)
        {
            double c = 5200.0 * s.PowerKw + 24000.0 + s.CapacityKwh * CostPerKwh(s.Chemistry);
            return (int)(Math.Round(c / 100.0) * 100.0);
        }
    }

    public sealed class KartConfig
    {
        public const double ChassisMassKg = 80.0;

        public CombustionSpec Ice { get; set; } = new CombustionSpec();
        public ElectricSpec Motor { get; set; } = new ElectricSpec();
        public Pilot Pilot { get; set; }

        public int IceCost => Ice == null ? 0 : EngineModel.Cost(Ice);
        public int MotorCost => Motor == null ? 0 : MotorModel.Cost(Motor);
        public string EngineName { get; set; }
        public string MotorName { get; set; }
        public string PowertrainName => Ice == null ? MotorName : Motor == null ? EngineName : EngineName + " + " + MotorName;
        public int PowertrainCost => IceCost + MotorCost;
        public int PilotCost => Pilot == null ? 0 : Pilot.Salary;
        public int TotalCost => PowertrainCost + PilotCost;

        public IPowertrain CreatePowertrain()
        {
            if (Ice != null && Motor != null) return new HybridPowertrain(Ice, Motor);
            if (Ice is TurboCombustionSpec turbo) return new TurboCombustionEngine(turbo);
            if (Ice != null) return new CombustionEngine(Ice);
            if (Motor != null) return new ElectricMotor(Motor);
            throw new InvalidOperationException("Выберите двигатель.");
        }

        public double TotalMassKg => ChassisMassKg + (Pilot == null ? 70.0 : Pilot.WeightKg) + CreatePowertrain().MassKg;
    }

    public static class DifficultyInfo
    {
        public static string Title(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.Rookie: return "Новичок";
                case Difficulty.Amateur: return "Любитель";
                case Difficulty.Pro: return "Профи";
                default: return "Чемпион";
            }
        }

        public static string Description(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.Rookie: return "Спокойный соперник для первого заезда.";
                case Difficulty.Amateur: return "Улучшите стартовую сборку или смените пилота.";
                case Difficulty.Pro: return "Быстрый соперник. Подберите мотор и пилота.";
                default: return "Сильный соперник. Нужна гоночная сборка.";
            }
        }

        public static int PlayerBudget(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.Rookie: return 560000;
                case Difficulty.Amateur: return 505000;
                case Difficulty.Pro: return 475000;
                default: return 455000;
            }
        }

        public static int OpponentBudget(Difficulty d)
        {
            switch (d)
            {
                case Difficulty.Rookie: return 400000;
                case Difficulty.Amateur: return 500000;
                case Difficulty.Pro: return 560000;
                default: return 620000;
            }
        }
    }
}
