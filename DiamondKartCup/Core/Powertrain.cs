using System;

namespace DiamondKartCup.Core
{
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

    // ============================================================================================
    //  АЛМАЗ СМЕРТИ
    //
    //                   IPowertrain               <- общая база: DriveForce(), Consume()
    //                  /           \
    //     ICombustionEngine     IElectricMotor    <- оба по-своему реализуют методы базы
    //                  \           /
    //               IHybridPowertrain             <- наследует ОБА: возникает конфликт
    //
    //  В C# нельзя наследовать несколько классов, но интерфейсы с реализацией по умолчанию это
    //  позволяют. Если IHybridPowertrain не разрешит конфликт, компилятор выдаст ошибку CS8705:
    //  у члена базы нет «самой специфичной» реализации. Разрешение - явная реализация в наследнике.
    // ============================================================================================
    public interface IPowertrain
    {
        string Name { get; }
        double MassKg { get; }
        int CostRub { get; }

        double DriveForce(double speed, PowertrainState st) => 0.0;
        void Consume(double wheelForce, double speed, double dt, PowertrainState st) { }
    }

    public interface ICombustionEngine : IPowertrain
    {
        CombustionSpec Engine { get; }

        double CombustionForce(double speed, PowertrainState st)
        {
            if (st.FuelL <= 0.0) return 0.0;
            double x = Math.Min(speed / SimConst.TopSpeed, 1.0);
            // 2-тактный: «пиковая» характеристика; 4-тактный: ровная тяга с низов.
            double curve = Engine.Stroke == EngineStroke.TwoStroke
                ? Math.Max(0.18, x * (1.45 - 0.45 * x * x))
                : 0.45 + 0.55 * x * (1.2 - 0.2 * x * x);
            double power = EngineModel.PeakPowerKw(Engine) * 1000.0 * curve;
            double force = power / Math.Max(speed, 4.0);
            return force;
        }

        void BurnFuel(double wheelForce, double speed, double dt, PowertrainState st)
        {
            double shaftKw = wheelForce * speed / SimConst.DrivelineEff / 1000.0;
            st.FuelL -= shaftKw * dt / 3600.0 * EngineModel.FuelPerKwh(Engine) * SimConst.FuelBurnScale;
            if (st.FuelL < 0.0) st.FuelL = 0.0;
        }

        double IPowertrain.DriveForce(double speed, PowertrainState st) =>
            CombustionForce(speed, st);

        void IPowertrain.Consume(double wheelForce, double speed, double dt, PowertrainState st) =>
            BurnFuel(wheelForce, speed, dt, st);

    }

    public interface IElectricMotor : IPowertrain
    {
        ElectricSpec Motor { get; }

        double ElectricForce(double speed, PowertrainState st)
        {
            if (st.EnergyKwh <= 0.0) return 0.0;
            double force = Motor.PowerKw * 1000.0 / Math.Max(speed, SimConst.MotorBaseSpeed);
            return force;
        }

        void DrainBattery(double wheelForce, double speed, double dt, PowertrainState st)
        {
            double shaftKw = wheelForce * speed / SimConst.DrivelineEff / 1000.0;
            st.EnergyKwh -= shaftKw * dt / 3600.0 * SimConst.EnergyUseScale;
            if (st.EnergyKwh < 0.0) st.EnergyKwh = 0.0;
        }

        double IPowertrain.DriveForce(double speed, PowertrainState st) =>
            ElectricForce(speed, st);

        void IPowertrain.Consume(double wheelForce, double speed, double dt, PowertrainState st) =>
            DrainBattery(wheelForce, speed, dt, st);

    }

    public interface IHybridPowertrain : ICombustionEngine, IElectricMotor
    {
        // Разрешение конфликта: оба родителя реализуют IPowertrain.DriveForce, и «побеждает» только явная
        // реализация здесь. Родителей напрямую вызвать нельзя, поэтому их логика вынесена в методы
        // CombustionForce() и ElectricForce() с разными именами.
        double IPowertrain.DriveForce(double speed, PowertrainState st)
        {
            return CombustionForce(speed, st) + ElectricForce(speed, st);
        }

        void IPowertrain.Consume(double wheelForce, double speed, double dt, PowertrainState st)
        {
            double fi = CombustionForce(speed, st);
            double fe = ElectricForce(speed, st);
            double total = fi + fe;
            if (total <= 0.0) return;
            BurnFuel(wheelForce * fi / total, speed, dt, st);
            DrainBattery(wheelForce * fe / total, speed, dt, st);
        }

    }

    public class CombustionEngine : ICombustionEngine
    {
        public CombustionSpec Engine { get; }
        public CombustionEngine(CombustionSpec spec) { Engine = spec; }
        public virtual string Name => "ДВС";
        public double MassKg => EngineModel.MassKg(Engine) + EngineModel.FuelMassKg(Engine);
        public int CostRub => EngineModel.Cost(Engine);
    }

    public sealed class TurboCombustionEngine : CombustionEngine
    {
        public TurboCombustionEngine(TurboCombustionSpec spec) : base(spec) { }

        public override string Name => "ДВС с турбонаддувом";
    }

    public sealed class ElectricMotor : IElectricMotor
    {
        public ElectricSpec Motor { get; }
        public ElectricMotor(ElectricSpec spec) { Motor = spec; }
        public string Name => "Электромотор";
        public double MassKg => MotorModel.MassKg(Motor);
        public int CostRub => MotorModel.Cost(Motor);
    }

    public sealed class HybridPowertrain : IHybridPowertrain
    {
        public CombustionSpec Engine { get; }
        public ElectricSpec Motor { get; }

        public HybridPowertrain(CombustionSpec engine, ElectricSpec motor)
        {
            Engine = engine; Motor = motor;
        }

        public string Name => "Гибрид ДВС + электро";
        public double MassKg => EngineModel.MassKg(Engine) + EngineModel.FuelMassKg(Engine) + MotorModel.MassKg(Motor);
        public int CostRub => EngineModel.Cost(Engine) + MotorModel.Cost(Motor);
    }
}
