using System.Collections.Generic;
using DiamondKartCup.Core;

namespace DiamondKartCup.UI
{
    internal sealed class CatalogEntry<T>
    {
        public T Value { get; }
        public string Name { get; }
        public bool CreatedByPlayer { get; }

        public CatalogEntry(string name, T value, bool createdByPlayer = false)
        {
            Name = name;
            Value = value;
            CreatedByPlayer = createdByPlayer;
        }

        public override string ToString() => Name;
    }

    internal sealed class Workshop
    {
        public List<CatalogEntry<CombustionSpec>> Engines { get; } = new List<CatalogEntry<CombustionSpec>>
        {
            new CatalogEntry<CombustionSpec>("Старт 120", new CombustionSpec()),
            new CatalogEntry<CombustionSpec>("Город 100", new CombustionSpec
            {
                DisplacementCc = 100, MaxRpm = 8500, CompressionRatio = 9, TankLiters = 1
            }),
            new CatalogEntry<CombustionSpec>("Трек 160", new CombustionSpec
            {
                Stroke = EngineStroke.FourStroke, DisplacementCc = 160,
                MaxRpm = 11000, CompressionRatio = 11, TankLiters = 1
            }),
            new CatalogEntry<CombustionSpec>("Кубок 240", new CombustionSpec
            {
                DisplacementCc = 240, MaxRpm = 12000, CompressionRatio = 12, TankLiters = 1
            }),
            new CatalogEntry<CombustionSpec>("Спринт 200", new CombustionSpec
            {
                DisplacementCc = 200, MaxRpm = 12000, CompressionRatio = 11, TankLiters = 1
            }),
            new CatalogEntry<CombustionSpec>("Турбо 320", new TurboCombustionSpec
            {
                Stroke = EngineStroke.FourStroke, DisplacementCc = 320, MaxRpm = 9000,
                CompressionRatio = 10, TankLiters = 1, BoostBar = 1.2, TurbineRpm = 140000
            })
        };

        public List<CatalogEntry<ElectricSpec>> Motors { get; } = new List<CatalogEntry<ElectricSpec>>
        {
            new CatalogEntry<ElectricSpec>("Импульс 12", new ElectricSpec()),
            new CatalogEntry<ElectricSpec>("Эконом 5", new ElectricSpec
            {
                PowerKw = 5, CapacityKwh = 1, Chemistry = BatteryChemistry.LeadAcid
            }),
            new CatalogEntry<ElectricSpec>("Вектор 10", new ElectricSpec
            {
                PowerKw = 10, CapacityKwh = 0.5, Chemistry = BatteryChemistry.LiIonNmc
            }),
            new CatalogEntry<ElectricSpec>("Темп 16", new ElectricSpec
            {
                PowerKw = 16, CapacityKwh = 1.4, Chemistry = BatteryChemistry.LiFePO4
            }),
            new CatalogEntry<ElectricSpec>("Разгон 20", new ElectricSpec
            {
                PowerKw = 20, CapacityKwh = 1, Chemistry = BatteryChemistry.LiIonNmc
            }),
            new CatalogEntry<ElectricSpec>("Пик 30", new ElectricSpec
            {
                PowerKw = 30, CapacityKwh = 1.5, Chemistry = BatteryChemistry.LiIonNmc
            })
        };

        public List<CatalogEntry<Pilot>> Pilots { get; } = new List<CatalogEntry<Pilot>>();

        public Workshop()
        {
            foreach (var pilot in PilotPool.All)
                Pilots.Add(new CatalogEntry<Pilot>(pilot.Name, pilot));
        }
    }
}
