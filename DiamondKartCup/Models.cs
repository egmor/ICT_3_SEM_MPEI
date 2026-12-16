using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System;

namespace DiamondKartCup.Core
{
    // Болид, двигатели и пилоты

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

        public CombustionSpec() { }

        public CombustionSpec(EngineStroke stroke, int displacementCc, int maxRpm, double compressionRatio, double tankLiters)
        {
            Stroke = stroke;
            DisplacementCc = displacementCc;
            MaxRpm = maxRpm;
            CompressionRatio = compressionRatio;
            TankLiters = tankLiters;
        }

        public CombustionSpec(CombustionSpec other)
            : this(other.Stroke, other.DisplacementCc, other.MaxRpm, other.CompressionRatio, other.TankLiters) { }

        public virtual CombustionSpec Copy() => new CombustionSpec(this);

        public static HybridPowertrain operator +(CombustionSpec engine, ElectricSpec motor) =>
            new HybridPowertrain(engine, motor);
    }

    public sealed class TurboCombustionSpec : CombustionSpec
    {
        public double BoostBar { get; set; } = 1.0;
        public int TurbineRpm { get; set; } = 120000;

        public TurboCombustionSpec() { }

        public TurboCombustionSpec(TurboCombustionSpec other) : base(other)
        {
            BoostBar = other.BoostBar;
            TurbineRpm = other.TurbineRpm;
        }

        public override CombustionSpec Copy() => new TurboCombustionSpec(this);
    }

    public sealed class ElectricSpec
    {
        public double PowerKw { get; set; } = 12.0;
        public double CapacityKwh { get; set; } = 1.2;
        public BatteryChemistry Chemistry { get; set; } = BatteryChemistry.LiFePO4;

        public ElectricSpec() { }

        public ElectricSpec(ElectricSpec other)
        {
            PowerKw = other.PowerKw;
            CapacityKwh = other.CapacityKwh;
            Chemistry = other.Chemistry;
        }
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

        public Pilot(Pilot other)
            : this(other.Name, other.Skill, other.WeightKg, other.LaunchSkill, other.BrakingSkill) { }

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

        public static double MaxPowerFor(BatteryChemistry chemistry, double capacity) =>
            Math.Min(MaxMotorKw, Math.Floor((capacity * MaxCRate(chemistry) + 1e-9) * 100) / 100);

        internal static double Clamp(double value, double min, double max) => Math.Min(max, Math.Max(min, value));
    }

    internal sealed class AdjustableParameter
    {
        private readonly double min;
        private readonly double max;
        private readonly double step;
        public double Value { get; }

        public AdjustableParameter(double value, double min, double max, double step)
        {
            Value = value;
            this.min = min;
            this.max = max;
            this.step = step;
        }

        public static AdjustableParameter operator ++(AdjustableParameter parameter) => parameter.Move(1);
        public static AdjustableParameter operator --(AdjustableParameter parameter) => parameter.Move(-1);

        private AdjustableParameter Move(int direction) =>
            new AdjustableParameter(Limits.Clamp(Math.Round(Value + direction * step, 2), min, max), min, max, step);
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
            if (Ice != null && Motor != null) return Ice + Motor;
            if (Ice is TurboCombustionSpec turbo) return new TurboCombustionEngine(turbo);
            if (Ice != null) return new CombustionEngine(Ice);
            if (Motor != null) return new ElectricMotor(Motor);
            throw new InvalidOperationException("Выберите двигатель.");
        }

        public double TotalMassKg => ChassisMassKg + (Pilot == null ? 70.0 : Pilot.WeightKg) + CreatePowertrain().MassKg;
    }

    public static class DifficultyInfo
    {
        public static IReadOnlyList<Difficulty> StandardLevels { get; } = Array.AsReadOnly(new[]
        {
            Difficulty.Rookie, Difficulty.Amateur, Difficulty.Pro, Difficulty.Champion
        });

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

    public static class SimConst
    {
        public const double G = 9.81;
        public const double TopSpeed = 42.0;            // ограничитель скорости (передаточное число), м/с
        public const double DrivelineEff = 0.92;
        public const double MotorBaseSpeed = 7.0;       // скорость, до которой электромотор тянет с постоянным моментом
        public const double GripMu = 1.15;
        public const double TractionAccel = 1.3 * G;    // максимум продольного ускорения по сцеплению
        public const double BrakeDecel = 9.0;
        public const double Cda = 0.55;
        public const double AirDensity = 1.2;
        public const double Rolling = 0.02;
        public const double FuelBurnScale = 2.5;        // гоночный режим: ДВС почти всё время под нагрузкой
        public const double EnergyUseScale = 1.5;
    }

    public sealed class PowertrainState
    {
        public double FuelL;
        public double EnergyKwh;

        public void Reset(KartConfig cfg)
        {
            FuelL = cfg.Ice?.TankLiters ?? 0;
            EnergyKwh = cfg.Motor == null ? 0 : MotorModel.UsableKwh(cfg.Motor);
        }
    }

    // IHybridPowertrain наследует IPowertrain через обе ветви.
    // В .NET Framework интерфейсы объявляют контракт, а реализацию задаёт класс гибрида.
    public interface IPowertrain
    {
        string Name { get; }
        double MassKg { get; }
        int CostRub { get; }

        double DriveForce(double speed, PowertrainState st);
        void Consume(double wheelForce, double speed, double dt, PowertrainState st);
    }

    public interface ICombustionEngine : IPowertrain
    {
        CombustionSpec Engine { get; }
        double CombustionForce(double speed, PowertrainState st);
        void BurnFuel(double wheelForce, double speed, double dt, PowertrainState st);
    }

    public interface IElectricMotor : IPowertrain
    {
        ElectricSpec Motor { get; }
        double ElectricForce(double speed, PowertrainState st);
        void DrainBattery(double wheelForce, double speed, double dt, PowertrainState st);
    }

    public interface IHybridPowertrain : ICombustionEngine, IElectricMotor { }

    public abstract class Powertrain
    {
        public abstract string Name { get; }
        public abstract double MassKg { get; }
        public abstract int CostRub { get; }
    }

    public class CombustionEngine : Powertrain, ICombustionEngine
    {
        public CombustionSpec Engine { get; }
        public CombustionEngine(CombustionSpec spec) { Engine = spec; }
        public override string Name => "ДВС";
        public override double MassKg => EngineModel.MassKg(Engine) + EngineModel.FuelMassKg(Engine);
        public override int CostRub => EngineModel.Cost(Engine);

        public double DriveForce(double speed, PowertrainState st) => CombustionForce(speed, st);

        public void Consume(double wheelForce, double speed, double dt, PowertrainState st) =>
            BurnFuel(wheelForce, speed, dt, st);

        public double CombustionForce(double speed, PowertrainState st)
        {
            if (st.FuelL <= 0.0) return 0.0;
            double x = Math.Min(speed / SimConst.TopSpeed, 1.0);
            // 2-тактный: «пиковая» характеристика; 4-тактный: ровная тяга с низов.
            double curve = Engine.Stroke == EngineStroke.TwoStroke
                ? Math.Max(0.18, x * (1.45 - 0.45 * x * x))
                : 0.45 + 0.55 * x * (1.2 - 0.2 * x * x);
            double power = EngineModel.PeakPowerKw(Engine) * 1000.0 * curve;
            return power / Math.Max(speed, 4.0);
        }

        public void BurnFuel(double wheelForce, double speed, double dt, PowertrainState st)
        {
            double shaftKw = wheelForce * speed / SimConst.DrivelineEff / 1000.0;
            st.FuelL -= shaftKw * dt / 3600.0 * EngineModel.FuelPerKwh(Engine) * SimConst.FuelBurnScale;
            if (st.FuelL < 0.0) st.FuelL = 0.0;
        }
    }

    public sealed class TurboCombustionEngine : CombustionEngine
    {
        public TurboCombustionEngine(TurboCombustionSpec spec) : base(spec) { }

        public override string Name => "ДВС с турбонаддувом";
    }

    public sealed class ElectricMotor : Powertrain, IElectricMotor
    {
        public ElectricSpec Motor { get; }
        public ElectricMotor(ElectricSpec spec) { Motor = spec; }
        public override string Name => "Электромотор";
        public override double MassKg => MotorModel.MassKg(Motor);
        public override int CostRub => MotorModel.Cost(Motor);

        public double DriveForce(double speed, PowertrainState st) => ElectricForce(speed, st);

        public void Consume(double wheelForce, double speed, double dt, PowertrainState st) =>
            DrainBattery(wheelForce, speed, dt, st);

        public double ElectricForce(double speed, PowertrainState st)
        {
            if (st.EnergyKwh <= 0.0) return 0.0;
            return Motor.PowerKw * 1000.0 / Math.Max(speed, SimConst.MotorBaseSpeed);
        }

        public void DrainBattery(double wheelForce, double speed, double dt, PowertrainState st)
        {
            double shaftKw = wheelForce * speed / SimConst.DrivelineEff / 1000.0;
            st.EnergyKwh -= shaftKw * dt / 3600.0 * SimConst.EnergyUseScale;
            if (st.EnergyKwh < 0.0) st.EnergyKwh = 0.0;
        }
    }

    public sealed class HybridPowertrain : Powertrain, IHybridPowertrain
    {
        private readonly CombustionEngine combustion;
        private readonly ElectricMotor electric;

        public CombustionSpec Engine => combustion.Engine;
        public ElectricSpec Motor => electric.Motor;

        public HybridPowertrain(CombustionSpec engine, ElectricSpec motor)
        {
            combustion = new CombustionEngine(engine);
            electric = new ElectricMotor(motor);
        }

        public override string Name => "Гибрид ДВС + электро";
        public override double MassKg => combustion.MassKg + electric.MassKg;
        public override int CostRub => combustion.CostRub + electric.CostRub;

        public double CombustionForce(double speed, PowertrainState st) => combustion.CombustionForce(speed, st);
        public double ElectricForce(double speed, PowertrainState st) => electric.ElectricForce(speed, st);

        public void BurnFuel(double wheelForce, double speed, double dt, PowertrainState st) =>
            combustion.BurnFuel(wheelForce, speed, dt, st);

        public void DrainBattery(double wheelForce, double speed, double dt, PowertrainState st) =>
            electric.DrainBattery(wheelForce, speed, dt, st);

        public double DriveForce(double speed, PowertrainState st)
        {
            return CombustionForce(speed, st) + ElectricForce(speed, st);
        }

        public void Consume(double wheelForce, double speed, double dt, PowertrainState st)
        {
            double fi = CombustionForce(speed, st);
            double fe = ElectricForce(speed, st);
            double total = fi + fe;
            if (total <= 0.0) return;
            BurnFuel(wheelForce * fi / total, speed, dt, st);
            DrainBattery(wheelForce * fe / total, speed, dt, st);
        }
    }

    // Трасса и проведение гонки

    public sealed class Track
    {
        public const string Name = "Сочи Автодром";

        // Осевая линия Сочи в игровом масштабе. Точки идут от стартовой прямой по ходу гонки.
        private static readonly double[,] Centerline =
        {
            { 301.9, 60.7 }, { 282.3, 90.9 }, { 277.9, 95.4 }, { 271.9, 100.0 },
            { 265.3, 103.6 }, { 255.8, 106.5 }, { 230.8, 113.2 }, { 193.6, 123.2 },
            { 153.8, 133.8 }, { 151.2, 133.5 }, { 150.3, 132.8 }, { 149.7, 130.3 },
            { 148.6, 126.8 }, { 147.0, 124.3 }, { 129.0, 106.7 }, { 122.6, 102.0 },
            { 114.6, 98.8 }, { 104.9, 97.9 }, { 95.5, 99.8 }, { 87.6, 104.0 },
            { 81.4, 109.7 }, { 77.6, 115.4 }, { 74.6, 122.3 }, { 73.5, 129.7 },
            { 74.0, 138.0 }, { 76.2, 145.1 }, { 87.4, 168.3 }, { 87.6, 171.0 },
            { 86.6, 173.0 }, { 84.0, 174.9 }, { 24.5, 210.3 }, { 22.7, 211.1 },
            { 19.9, 211.2 }, { 17.8, 209.9 }, { 16.4, 208.1 }, { 1.7, 175.2 },
            { 0.3, 169.6 }, { 0.0, 165.1 }, { 0.4, 160.1 }, { 4.2, 141.0 },
            { 4.9, 139.4 }, { 6.4, 138.6 }, { 8.3, 138.0 }, { 56.7, 130.8 },
            { 57.9, 130.3 }, { 59.0, 129.4 }, { 59.9, 128.1 }, { 62.9, 116.1 },
            { 63.2, 114.4 }, { 63.3, 112.1 }, { 63.1, 110.1 }, { 48.0, 67.7 },
            { 48.0, 66.0 }, { 48.6, 64.5 }, { 49.7, 63.0 }, { 51.4, 61.9 },
            { 66.5, 55.8 }, { 73.5, 54.1 }, { 80.0, 52.9 }, { 89.0, 52.3 },
            { 96.9, 52.4 }, { 106.0, 53.3 }, { 114.5, 54.9 }, { 129.5, 57.4 },
            { 137.5, 59.4 }, { 145.6, 62.4 }, { 154.5, 66.0 }, { 185.0, 79.8 },
            { 193.3, 82.8 }, { 200.9, 84.4 }, { 209.3, 85.1 }, { 218.0, 84.7 },
            { 226.1, 83.2 }, { 238.5, 79.6 }, { 240.8, 80.2 }, { 241.8, 81.7 },
            { 245.6, 94.9 }, { 247.5, 96.8 }, { 250.6, 97.9 }, { 253.9, 97.7 },
            { 258.7, 96.6 }, { 264.2, 93.9 }, { 269.0, 89.5 }, { 272.9, 84.0 },
            { 281.7, 71.3 }, { 282.1, 69.8 }, { 282.0, 68.6 }, { 280.3, 67.3 },
            { 272.3, 61.3 }, { 270.9, 59.3 }, { 270.4, 56.3 }, { 271.3, 53.7 },
            { 284.0, 34.0 }, { 295.4, 15.4 }, { 304.5, 1.3 }, { 306.6, 0.0 },
            { 309.2, 0.7 }, { 329.6, 9.8 }, { 331.5, 10.9 }, { 332.2, 12.6 },
            { 331.6, 14.5 }
        };

        public double[] X { get; private set; }
        public double[] Y { get; private set; }
        public double[] Curvature { get; private set; }
        public double[] CornerSpeed { get; private set; }
        public double Spacing { get; private set; }
        public int Count { get; private set; }
        public double Length { get; private set; }

        public static Track Create(double spacing)
        {
            int m = Centerline.GetLength(0);
            var cum = new double[m + 1];
            for (int i = 0; i < m; i++)
            {
                int j = (i + 1) % m;
                cum[i + 1] = cum[i] + Math.Sqrt((Centerline[j, 0] - Centerline[i, 0]) * (Centerline[j, 0] - Centerline[i, 0]) + (Centerline[j, 1] - Centerline[i, 1]) * (Centerline[j, 1] - Centerline[i, 1]));
            }
            double total = cum[m];
            int n = Math.Max(16, (int)Math.Round(total / spacing));
            double step = total / n;

            var tr = new Track { Count = n, Spacing = step, Length = total, X = new double[n], Y = new double[n] };
            int seg = 0;
            for (int i = 0; i < n; i++)
            {
                double s = i * step;
                while (seg < m - 1 && cum[seg + 1] < s) seg++;
                double span = cum[seg + 1] - cum[seg];
                double f = span > 0 ? (s - cum[seg]) / span : 0;
                int j = (seg + 1) % m;
                tr.X[i] = Centerline[seg, 0] + (Centerline[j, 0] - Centerline[seg, 0]) * f;
                tr.Y[i] = Centerline[seg, 1] + (Centerline[j, 1] - Centerline[seg, 1]) * f;
            }

            var raw = new double[n];
            for (int i = 0; i < n; i++)
            {
                int a = (i + n - 1) % n, b = (i + 1) % n;
                double h1 = Math.Atan2(tr.Y[i] - tr.Y[a], tr.X[i] - tr.X[a]);
                double h2 = Math.Atan2(tr.Y[b] - tr.Y[i], tr.X[b] - tr.X[i]);
                double d = h2 - h1;
                while (d > Math.PI) d -= 2 * Math.PI;
                while (d < -Math.PI) d += 2 * Math.PI;
                raw[i] = Math.Abs(d) / step;
            }
            tr.Curvature = new double[n];
            tr.CornerSpeed = new double[n];
            for (int i = 0; i < n; i++)
            {
                double sum = 0;
                for (int k = -2; k <= 2; k++) sum += raw[(i + k + n) % n];
                tr.Curvature[i] = sum / 5.0;
                tr.CornerSpeed[i] = Math.Sqrt(SimConst.GripMu * SimConst.G / Math.Max(tr.Curvature[i], 1.0 / 400.0));
            }
            return tr;
        }

        // Общая осевая линия трассы для обоих болидов.
        public void PositionAt(double distance, out double x, out double y)
        {
            double position = (distance % Length + Length) % Length / Spacing;
            int i = Math.Min((int)position, Count - 1);
            int j = (i + 1) % Count;
            double fraction = position - i;
            x = X[i] + (X[j] - X[i]) * fraction;
            y = Y[i] + (Y[j] - Y[i]) * fraction;
        }
    }

    public sealed class CompetitorRun
    {
        private readonly double spacing;
        private readonly double[] times;
        private readonly double startDelay;
        public double TotalTime => startDelay + times[times.Length - 1];
        private double TrackLength => spacing * (times.Length - 1);

        internal CompetitorRun(double spacing, double[] times, double startDelay = 0)
        {
            this.spacing = spacing;
            this.times = times;
            this.startDelay = startDelay;
        }

        internal CompetitorRun WithStartDelay(double seconds) => new CompetitorRun(spacing, times, seconds);

        // Отставание по времени прохождения одной и той же точки круга.
        public double GapToLeader(double time, CompetitorRun leader)
        {
            double elapsed = Limits.Clamp(time, 0.0, TotalTime);
            double distance = DistanceAt(elapsed);
            return Math.Max(0.0, elapsed - leader.TimeAtDistance(distance));
        }

        public bool Leads(CompetitorRun other, double time)
        {
            if (time >= TotalTime && time >= other.TotalTime) return TotalTime <= other.TotalTime;
            return DistanceAt(time) >= other.DistanceAt(time);
        }

        public double DistanceAt(double time)
        {
            double elapsed = time >= TotalTime ? times[times.Length - 1] : time - startDelay;
            if (elapsed <= 0) return 0;
            if (elapsed >= times[times.Length - 1]) return TrackLength;

            int index = Array.BinarySearch(times, elapsed);
            if (index >= 0) return index * spacing;
            int next = ~index;
            double fraction = (elapsed - times[next - 1]) / (times[next] - times[next - 1]);
            return (next - 1 + fraction) * spacing;
        }

        private double TimeAtDistance(double distance)
        {
            if (distance <= 0) return startDelay;
            if (distance >= TrackLength) return TotalTime;
            double sample = distance / spacing;
            int previous = Math.Min((int)sample, times.Length - 2);
            return startDelay + times[previous] + (sample - previous) * (times[previous + 1] - times[previous]);
        }
    }

    public static class RaceSimulator
    {
        public static CompetitorRun Run(KartConfig cfg, Track track)
        {
            IPowertrain pt = cfg.CreatePowertrain();
            var st = new PowertrainState();
            st.Reset(cfg);

            double m = cfg.TotalMassKg;
            int n = track.Count;
            double ds = track.Spacing;
            double fTrac = SimConst.TractionAccel * m;
            double rolling = SimConst.Rolling * m * SimConst.G;
            double dragK = 0.5 * SimConst.AirDensity * SimConst.Cda;

            // На игровой трассе торможение начинается ближе к повороту.
            double brakeDecel = SimConst.BrakeDecel * (1.45 + (cfg.Pilot.BrakingSkill - 75) * 0.014);
            var vlim = new double[n];
            for (int i = 0; i < n; i++)
                vlim[i] = Math.Min(SimConst.TopSpeed, track.CornerSpeed[i] * cfg.Pilot.CornerSpeedFactor);
            for (int pass = 0; pass < 2; pass++)
                for (int i = n - 1; i >= 0; i--)
                {
                    int nx = (i + 1) % n;
                    double lim = Math.Sqrt(vlim[nx] * vlim[nx] + 2.0 * brakeDecel * ds);
                    if (lim < vlim[i]) vlim[i] = lim;
                }

            double v = 0.5;
            var times = new double[n + 1];

            for (int i = 0; i < n; i++)
            {
                double vNext = vlim[(i + 1) % n];
                double resist = dragK * v * v + rolling;
                double fAvail = pt.DriveForce(v, st) * SimConst.DrivelineEff;
                double launch = 1.0 + (cfg.Pilot.LaunchSkill - 75) * 0.014 * Math.Max(0.0, 1.0 - i * ds / 55.0);
                double force = Math.Min(fAvail, fTrac) * launch;
                double a = (force - resist) / m;
                double v2 = v * v + 2.0 * a * ds;
                double v1 = v2 > 0.25 ? Math.Sqrt(v2) : 0.5;
                double used = force;
                if (v1 > vNext)
                {
                    v1 = vNext;
                    double need = m * (v1 * v1 - v * v) / (2.0 * ds) + resist;
                    used = Math.Max(0.0, Math.Min(need, force));
                }
                double vavg = 0.5 * (v + v1);
                double dt = ds / vavg;
                pt.Consume(used, vavg, dt, st);
                times[i + 1] = times[i] + dt;
                v = v1;
            }

            return new CompetitorRun(ds, times);
        }
    }

    internal enum RacePenalty { None, FalseStart, MissedStart, Retired }

    internal sealed class RaceStart
    {
        public const int LightCount = 5;
        public const double ReactionLimitSeconds = 1;
        private const double LightInterval = 0.55;
        private readonly double lightsOutAt;

        public double? SignalTime { get; private set; }
        public double? ReactionTime { get; private set; }
        public RacePenalty Penalty { get; private set; }

        public RaceStart(double holdSeconds) => lightsOutAt = LightCount * LightInterval + holdSeconds;

        public static double PickOpponentReaction(Random random) => random.Next(20, 36) / 100.0;

        public int LitLightsAt(double elapsed) => SignalTime.HasValue ? 0
            : Math.Min(LightCount, Math.Max(0, (int)(elapsed / LightInterval)));

        public void Update(double elapsed, Func<double> showSignal = null)
        {
            if (Penalty != RacePenalty.None || ReactionTime.HasValue) return;

            if (!SignalTime.HasValue && elapsed >= lightsOutAt)
                SignalTime = showSignal?.Invoke() ?? elapsed;
            if (SignalTime.HasValue && elapsed > SignalTime.Value + ReactionLimitSeconds)
                Penalty = RacePenalty.MissedStart;
        }

        public void Press(double elapsed)
        {
            if (Penalty != RacePenalty.None || ReactionTime.HasValue) return;

            if (!SignalTime.HasValue || elapsed < SignalTime.Value)
                Penalty = RacePenalty.FalseStart;
            else if (elapsed > SignalTime.Value + ReactionLimitSeconds)
                Penalty = RacePenalty.MissedStart;
            else
                ReactionTime = elapsed - SignalTime.Value;
        }
    }

    internal sealed class RaceResult
    {
        public double? PlayerTime { get; }
        public double? OpponentTime { get; }
        public double? PlayerReaction { get; }
        public double? OpponentReaction { get; }
        public RacePenalty Penalty { get; }
        public bool Completed => Penalty == RacePenalty.None && PlayerTime.HasValue;
        public bool Won => Completed && PlayerTime <= OpponentTime;

        public RaceResult(double? playerTime, double? opponentTime, double? playerReaction,
            double? opponentReaction, RacePenalty penalty = RacePenalty.None)
        {
            PlayerTime = playerTime;
            OpponentTime = opponentTime;
            PlayerReaction = playerReaction;
            OpponentReaction = opponentReaction;
            Penalty = penalty;
        }
    }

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

    internal static class RaceRating
    {
        public const int TopGradeSavingPercent = 10;

        public static string Describe(char grade) => grade switch
        {
            'A' => $"победа со сборкой как минимум на {TopGradeSavingPercent}% дешевле соперника",
            'B' => $"победа при равной стоимости или с экономией менее {TopGradeSavingPercent}%",
            'C' => "победа с более дорогой сборкой",
            'F' => "поражение",
            _ => throw new System.ArgumentOutOfRangeException(nameof(grade))
        };

        public static char For(bool won, int playerCost, int opponentCost)
        {
            if (!won) return 'F';
            if (playerCost > opponentCost) return 'C';

            long saving = (long)opponentCost - playerCost;
            return 100 * saving >= (long)TopGradeSavingPercent * opponentCost ? 'A' : 'B';
        }
    }

    // Соперник и настройки сложности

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
                Ice = new CombustionSpec(EngineStroke.TwoStroke, displacement, rpm, compression, 1),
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

    internal sealed class CustomRaceSettings
    {
        public const int MinimumBudget = 200000;
        public const int MaximumBudget = 600000;
        public const int BudgetDigits = 6;
        public int PlayerBudget { get; }
        public int OpponentBudget { get; }

        public CustomRaceSettings(int playerBudget, int opponentBudget)
        {
            PlayerBudget = playerBudget;
            OpponentBudget = opponentBudget;
        }

        public static bool HasValidBudgetDigits(string text)
        {
            if (text.Length > BudgetDigits) return false;
            foreach (char digit in text)
                if (digit < '0' || digit > '9') return false;
            return true;
        }

        public static bool TryReadBudget(string text, out int budget)
        {
            budget = 0;
            return HasValidBudgetDigits(text) &&
                int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out budget) &&
                budget >= MinimumBudget && budget <= MaximumBudget;
        }
    }

    // Подсказки и достижения

    internal readonly struct SetupEstimate
    {
        public int PartCost { get; }
        public double PowerKw { get; }
        public double LapSeconds { get; }

        public SetupEstimate(int partCost, double powerKw, double lapSeconds)
        {
            PartCost = partCost;
            PowerKw = powerKw;
            LapSeconds = lapSeconds;
        }

        public static SetupEstimate For(KartConfig kart, Track track, int partCost)
        {
            double icePower = kart.Ice == null ? 0 : EngineModel.PeakPowerKw(kart.Ice);
            double electricPower = kart.Motor?.PowerKw ?? 0;
            return new SetupEstimate(partCost, icePower + electricPower, RaceSimulator.Run(kart, track).TotalTime);
        }
    }

    internal enum ImpactMagnitude { None, Slight, Moderate, Significant }

    internal readonly struct ParameterImpact
    {
        public const int SignificantPercent = 10;
        public const int ModeratePercent = 3;
        public string Description { get; }
        public ImpactMagnitude Magnitude { get; }
        public bool Increased { get; }

        public ParameterImpact(string description, ImpactMagnitude magnitude, bool increased)
        {
            Description = description;
            Magnitude = magnitude;
            Increased = increased;
        }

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

    internal enum PartParameter
    {
        Stroke, Displacement, EngineRpm, Compression, FuelTank, Turbo, BoostPressure, TurbineRpm,
        MotorPower, BatteryCapacity, BatteryType, Cornering, Launch, Braking, Weight
    }

    internal static class ParameterExamples
    {
        public sealed class Comparison
        {
            public string Heading { get; }
            public SetupEstimate Before { get; }
            public SetupEstimate After { get; }

            public Comparison(string heading, SetupEstimate before, SetupEstimate after)
            {
                Heading = heading;
                Before = before;
                After = after;
            }
        }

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

    internal enum AchievementId
    {
        FirstRace, FirstWin, Pro, Champion, Robot, ThreeElements, Hammertime, Schumacher, Economy, Goat
    }

    internal sealed class Achievement
    {
        public AchievementId Id { get; }
        public string Name { get; }
        public string Condition { get; }

        public Achievement(AchievementId id, string name, string condition)
        {
            Id = id;
            Name = name;
            Condition = condition;
        }
    }

    internal sealed class AchievementProgress
    {
        private enum PowertrainKind { Combustion, Electric, Hybrid }
        private const string SaveVersion = "DiamondKartCup progress 1";

        public static IReadOnlyList<Achievement> Catalog { get; } = Array.AsReadOnly(new[]
        {
            new Achievement(AchievementId.FirstRace, "Первый заезд", "Впервые финишировать без дисквалификации."),
            new Achievement(AchievementId.FirstWin, "Первая победа", "Одержать первую победу."),
            new Achievement(AchievementId.Pro, "Ты стал профи", "Победить на сложности «Профи»."),
            new Achievement(AchievementId.Champion, "Champion", "Победить на сложности «Чемпион»."),
            new Achievement(AchievementId.Robot, "Робот", "Стартовать без штрафа с реакцией быстрее 0,20 с."),
            new Achievement(AchievementId.ThreeElements, "Мастер 3х стихий", "Победить на ДВС, электродвигателе и гибриде."),
            new Achievement(AchievementId.Hammertime, "Hammertime", "Победить, уступив сопернику на старте с реакцией дольше 0,30 с."),
            new Achievement(AchievementId.Schumacher, "Schumacher", "Получить A на всех четырёх стандартных сложностях."),
            new Achievement(AchievementId.Economy, "Мастер экономии", "Выиграть заезд с оценкой A."),
            new Achievement(AchievementId.Goat, "G.O.A.T.", "Открыть остальные девять достижений.")
        });

        private readonly HashSet<AchievementId> unlocked = new();
        private readonly HashSet<Difficulty> topGrades = new();
        private readonly HashSet<PowertrainKind> powertrainWins = new();

        public int UnlockedCount => unlocked.Count;
        public double? BestReaction { get; private set; }
        public bool IsUnlocked(AchievementId id) => unlocked.Contains(id);
        public bool HasTopGrade(Difficulty level) => topGrades.Contains(level);

        public static AchievementProgress Load(string path)
        {
            var progress = new AchievementProgress();
            try
            {
                progress.MergeSave(path);
                progress.UnlockMilestones(id => progress.unlocked.Add(id));
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            return progress;
        }

        public bool TrySave(string path)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using (File.Open(path + ".lock", FileMode.OpenOrCreate, FileAccess.ReadWrite, FileShare.None))
                {
                    MergeSave(path);
                    UnlockMilestones(id => unlocked.Add(id));
                    string temporary = path + ".tmp";
                    File.WriteAllLines(temporary, new[]
                    {
                        SaveVersion,
                        string.Join(",", unlocked),
                        string.Join(",", topGrades),
                        string.Join(",", powertrainWins),
                        BestReaction?.ToString("R", CultureInfo.InvariantCulture) ?? ""
                    });

                    if (File.Exists(path)) File.Replace(temporary, path, null);
                    else File.Move(temporary, path);
                }
                return true;
            }
            catch (IOException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }

        private void MergeSave(string path)
        {
            if (!File.Exists(path)) return;

            string[] lines = File.ReadAllLines(path);
            if (lines.Length != 5 || lines[0] != SaveVersion) return;

            ReadSet(lines[1], unlocked);
            ReadSet(lines[2], topGrades);
            ReadSet(lines[3], powertrainWins);
            if (double.TryParse(lines[4], NumberStyles.Float, CultureInfo.InvariantCulture, out double reaction))
                RecordReaction(reaction);
        }

        private static void ReadSet<T>(string line, HashSet<T> values) where T : struct, Enum
        {
            foreach (string name in line.Split(','))
                if (Enum.TryParse(name, out T value) && Enum.IsDefined(typeof(T), value))
                    values.Add(value);
        }

        private void RecordReaction(double reaction)
        {
            if (reaction is >= 0 and <= RaceStart.ReactionLimitSeconds &&
                (!BestReaction.HasValue || reaction < BestReaction.Value))
                BestReaction = reaction;
        }

        public IReadOnlyList<Achievement> RecordRace(Difficulty? difficulty, RaceResult race, KartConfig player, KartConfig opponent)
        {
            if (!race.Completed)
                return Array.Empty<Achievement>();

            var earned = new List<Achievement>();
            Unlock(AchievementId.FirstRace);

            if (race.PlayerReaction is double reaction)
            {
                RecordReaction(reaction);
                if (reaction >= 0 && Math.Round(reaction, 9) < 0.20) Unlock(AchievementId.Robot);
            }

            if (race.Won)
            {
                Unlock(AchievementId.FirstWin);
                if (difficulty == Difficulty.Pro) Unlock(AchievementId.Pro);
                if (difficulty == Difficulty.Champion) Unlock(AchievementId.Champion);

                var powertrain = player.Ice == null ? PowertrainKind.Electric
                    : player.Motor == null ? PowertrainKind.Combustion : PowertrainKind.Hybrid;
                powertrainWins.Add(powertrain);

                if (race.PlayerReaction is > 0.30 && race.PlayerReaction > race.OpponentReaction)
                    Unlock(AchievementId.Hammertime);

                if (RaceRating.For(true, player.TotalCost, opponent.TotalCost) == 'A')
                {
                    if (difficulty is Difficulty level) topGrades.Add(level);
                    Unlock(AchievementId.Economy);
                }
            }

            UnlockMilestones(Unlock);
            return earned;

            void Unlock(AchievementId id)
            {
                if (unlocked.Add(id))
                    earned.Add(Catalog[(int)id]);
            }
        }

        private void UnlockMilestones(Action<AchievementId> unlock)
        {
            if (powertrainWins.Count == 3) unlock(AchievementId.ThreeElements);
            if (topGrades.IsSupersetOf(DifficultyInfo.StandardLevels)) unlock(AchievementId.Schumacher);
            if (UnlockedCount == Catalog.Count - 1) unlock(AchievementId.Goat);
        }
    }

    public static class ColorUtil
    {
        public static readonly Color[] Palette =
        {
            Color.FromArgb(232, 56, 56), Color.FromArgb(255, 140, 26), Color.FromArgb(250, 215, 40), Color.FromArgb(60, 200, 90),
            Color.FromArgb(40, 200, 220), Color.FromArgb(60, 110, 240), Color.FromArgb(150, 90, 230), Color.FromArgb(240, 90, 170)
        };

        public static string[] PaletteNames =
            { "Красный", "Оранжевый", "Жёлтый", "Зелёный", "Голубой", "Синий", "Фиолетовый", "Розовый" };

        private static double Lin(double c)
        {
            c /= 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        public static double Luminance(Color c) => 0.2126 * Lin(c.R) + 0.7152 * Lin(c.G) + 0.0722 * Lin(c.B);

        public static double Contrast(Color a, Color b)
        {
            double l1 = Luminance(a), l2 = Luminance(b);
            if (l1 < l2) { double t = l1; l1 = l2; l2 = t; }
            return (l1 + 0.05) / (l2 + 0.05);
        }

        public static Color FromHsv(double h, double s, double v)
        {
            h = ((h % 360.0) + 360.0) % 360.0;
            double c = v * s, x = c * (1 - Math.Abs((h / 60.0) % 2 - 1)), m = v - c;
            double r, g, b;
            if (h < 60) { r = c; g = x; b = 0; }
            else if (h < 120) { r = x; g = c; b = 0; }
            else if (h < 180) { r = 0; g = c; b = x; }
            else if (h < 240) { r = 0; g = x; b = c; }
            else if (h < 300) { r = x; g = 0; b = c; }
            else { r = c; g = 0; b = x; }
            return Color.FromArgb((int)Math.Round((r + m) * 255), (int)Math.Round((g + m) * 255), (int)Math.Round((b + m) * 255));
        }

        // Цвет соперника: противоположный оттенок; насыщенность и яркость подбираются так, чтобы
        // контраст с цветом игрока был не меньше 3.2 (сначала пробуем самые яркие, «живые» варианты).
        public static Color Opposite(Color c)
        {
            double h = c.GetHue() + 180.0;
            Color best = FromHsv(h, 0.95, 1.0);
            double bestContrast = Contrast(c, best);
            for (double s = 0.95; s >= 0.40; s -= 0.10)
                for (double v = 1.0; v >= 0.30; v -= 0.10)
                {
                    var cand = FromHsv(h, s, v);
                    double k = Contrast(c, cand);
                    if (k >= 3.2) return cand;
                    if (k > bestContrast) { bestContrast = k; best = cand; }
                }
            return best;
        }
    }
}
