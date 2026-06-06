using System.Collections.Generic;
using UnityEngine;

namespace TinyKingdom.Core
{
    /// <summary>
    /// Farm building — produces Food.
    /// Level 1: 8 food/min, Level 2: 20 food/min, Level 3: 50 food/min
    /// Visual: Level 1 = dirt farm, Level 2 = crops, Level 3 = windmill
    /// </summary>
    public class Farm : Building
    {
        private static readonly float[] FoodRates = { 8f, 20f, 50f };

        protected override void Start()
        {
            _buildingName = "Farm";
            _maxLevel = 3;
            base.Start();
            RegisterProduction();
        }

        public override Dictionary<ResourceType, float> GetUpgradeCost(int toLevel)
        {
            return toLevel switch
            {
                1 => new Dictionary<ResourceType, float> { { ResourceType.Wood, 60f } },
                2 => new Dictionary<ResourceType, float> { { ResourceType.Wood, 150f }, { ResourceType.Stone, 50f } },
                3 => new Dictionary<ResourceType, float> { { ResourceType.Wood, 400f }, { ResourceType.Stone, 150f } },
                _ => new Dictionary<ResourceType, float>()
            };
        }

        public override Dictionary<ResourceType, float> GetProductionPerMinute()
        {
            float rate = FoodRates[Mathf.Clamp(_level - 1, 0, FoodRates.Length - 1)];
            return new Dictionary<ResourceType, float> { { ResourceType.Food, rate } };
        }

        protected override void OnUpgradeComplete()
        {
            RegisterProduction();
            Debug.Log($"[Farm] Upgraded to Level {_level}. Producing {GetProductionPerMinute()[ResourceType.Food]} food/min.");
        }

        private void RegisterProduction()
        {
            var gm = GameManager.Instance;
            if (gm?.Resources != null)
            {
                // This adds to the global rate — in a full system, BuildingManager would aggregate all buildings
                gm.Resources.AddProductionRate(ResourceType.Food, GetProductionPerMinute()[ResourceType.Food]);
            }
        }
    }

    /// <summary>
    /// Lumber Camp — produces Wood.
    /// Level 1: 10/min, Level 2: 25/min, Level 3: 60/min
    /// </summary>
    public class LumberCamp : Building
    {
        private static readonly float[] WoodRates = { 10f, 25f, 60f };

        protected override void Start()
        {
            _buildingName = "LumberCamp";
            _maxLevel = 3;
            base.Start();
            RegisterProduction();
        }

        public override Dictionary<ResourceType, float> GetUpgradeCost(int toLevel)
        {
            return toLevel switch
            {
                1 => new Dictionary<ResourceType, float> { { ResourceType.Wood, 40f } },
                2 => new Dictionary<ResourceType, float> { { ResourceType.Wood, 120f }, { ResourceType.Stone, 40f } },
                3 => new Dictionary<ResourceType, float> { { ResourceType.Wood, 350f }, { ResourceType.Stone, 120f } },
                _ => new Dictionary<ResourceType, float>()
            };
        }

        public override Dictionary<ResourceType, float> GetProductionPerMinute()
        {
            float rate = WoodRates[Mathf.Clamp(_level - 1, 0, WoodRates.Length - 1)];
            return new Dictionary<ResourceType, float> { { ResourceType.Wood, rate } };
        }

        protected override void OnUpgradeComplete()
        {
            RegisterProduction();
            Debug.Log($"[LumberCamp] Upgraded to Level {_level}.");
        }

        private void RegisterProduction()
        {
            var gm = GameManager.Instance;
            if (gm?.Resources != null)
            {
                gm.Resources.AddProductionRate(ResourceType.Wood, GetProductionPerMinute()[ResourceType.Wood]);
            }
        }
    }

    /// <summary>
    /// Mine — produces Stone.
    /// Level 1: 6/min, Level 2: 15/min, Level 3: 40/min
    /// </summary>
    public class Mine : Building
    {
        private static readonly float[] StoneRates = { 6f, 15f, 40f };

        protected override void Start()
        {
            _buildingName = "Mine";
            _maxLevel = 3;
            base.Start();
            RegisterProduction();
        }

        public override Dictionary<ResourceType, float> GetUpgradeCost(int toLevel)
        {
            return toLevel switch
            {
                1 => new Dictionary<ResourceType, float> { { ResourceType.Stone, 30f }, { ResourceType.Wood, 80f } },
                2 => new Dictionary<ResourceType, float> { { ResourceType.Wood, 200f }, { ResourceType.Stone, 80f } },
                3 => new Dictionary<ResourceType, float> { { ResourceType.Wood, 500f }, { ResourceType.Stone, 200f } },
                _ => new Dictionary<ResourceType, float>()
            };
        }

        public override Dictionary<ResourceType, float> GetProductionPerMinute()
        {
            float rate = StoneRates[Mathf.Clamp(_level - 1, 0, StoneRates.Length - 1)];
            return new Dictionary<ResourceType, float> { { ResourceType.Stone, rate } };
        }

        protected override void OnUpgradeComplete()
        {
            RegisterProduction();
            Debug.Log($"[Mine] Upgraded to Level {_level}.");
        }

        private void RegisterProduction()
        {
            var gm = GameManager.Instance;
            if (gm?.Resources != null)
            {
                gm.Resources.AddProductionRate(ResourceType.Stone, GetProductionPerMinute()[ResourceType.Stone]);
            }
        }
    }

    /// <summary>
    /// House — increases population cap and generates gold (tax).
    /// Level 1: +2 pop, 2g/min | Level 2: +4 pop, 4g/min | etc.
    /// </summary>
    public class House : Building
    {
        private static readonly int[] PopCaps = { 2, 4, 8, 15, 25 };
        private static readonly float[] TaxRates = { 2f, 4f, 6f, 10f, 16f };

        protected override void Start()
        {
            _buildingName = "House";
            _maxLevel = 5;
            base.Start();
            RegisterProduction();
        }

        public int GetPopulationCapBonus()
        {
            return PopCaps[Mathf.Clamp(_level - 1, 0, PopCaps.Length - 1)];
        }

        public override Dictionary<ResourceType, float> GetUpgradeCost(int toLevel)
        {
            return toLevel switch
            {
                1 => new Dictionary<ResourceType, float> { { ResourceType.Wood, 50f } },
                2 => new Dictionary<ResourceType, float> { { ResourceType.Wood, 120f }, { ResourceType.Stone, 30f } },
                3 => new Dictionary<ResourceType, float> { { ResourceType.Wood, 300f }, { ResourceType.Stone, 100f } },
                4 => new Dictionary<ResourceType, float> { { ResourceType.Wood, 800f }, { ResourceType.Stone, 300f }, { ResourceType.Gold, 100f } },
                5 => new Dictionary<ResourceType, float> { { ResourceType.Wood, 2000f }, { ResourceType.Stone, 800f }, { ResourceType.Gold, 400f } },
                _ => new Dictionary<ResourceType, float>()
            };
        }

        public override Dictionary<ResourceType, float> GetProductionPerMinute()
        {
            float tax = TaxRates[Mathf.Clamp(_level - 1, 0, TaxRates.Length - 1)];
            return new Dictionary<ResourceType, float> { { ResourceType.Gold, tax } };
        }

        protected override void OnUpgradeComplete()
        {
            RegisterProduction();
            Debug.Log($"[House] Upgraded to Level {_level}. Pop cap: +{GetPopulationCapBonus()}, Tax: {GetProductionPerMinute()[ResourceType.Gold]}/min");
        }

        private void RegisterProduction()
        {
            var gm = GameManager.Instance;
            if (gm?.Resources != null)
            {
                gm.Resources.AddProductionRate(ResourceType.Gold, GetProductionPerMinute()[ResourceType.Gold]);
            }
        }

        public override string GetDescription()
        {
            return $"House (Level {_level}/{_maxLevel})\n+{GetPopulationCapBonus()} population cap\n+{GetProductionPerMinute()[ResourceType.Gold]:F0} Gold/min (tax)";
        }
    }
}
