using System.Collections.Generic;
using UnityEngine;

namespace TinyKingdom.Core
{
    /// <summary>
    /// Barracks — recruits military units.
    /// Level 1: Militia, Level 2: Archer, Level 3: Knight, Level 4: Mage, Level 5: Elite Guard
    /// </summary>
    public class Barracks : Building
    {
        public static readonly Dictionary<int, string> UnitUnlocks = new()
        {
            { 1, "Militia" },
            { 2, "Archer" },
            { 3, "Knight" },
            { 4, "Mage" },
            { 5, "EliteGuard" }
            
        };

        protected override void Start()
        {
            _buildingName = "Barracks";
            _maxLevel = 5;
            base.Start();
        }

        public override Dictionary<ResourceType, float> GetUpgradeCost(int toLevel)
        {
            return toLevel switch
            {
                1 => new Dictionary<ResourceType, float> { { ResourceType.Wood, 200f }, { ResourceType.Stone, 100f } },
                2 => new Dictionary<ResourceType, float> { { ResourceType.Wood, 300f }, { ResourceType.Stone, 150f } },
                3 => new Dictionary<ResourceType, float> { { ResourceType.Wood, 800f }, { ResourceType.Stone, 400f }, { ResourceType.Gold, 200f } },
                4 => new Dictionary<ResourceType, float> { { ResourceType.Wood, 2000f }, { ResourceType.Stone, 1000f }, { ResourceType.Gold, 600f } },
                5 => new Dictionary<ResourceType, float> { { ResourceType.Wood, 5000f }, { ResourceType.Stone, 2500f }, { ResourceType.Gold, 1500f } },
                _ => new Dictionary<ResourceType, float>()
            };
        }

        public override Dictionary<ResourceType, float> GetProductionPerMinute()
        {
            return new Dictionary<ResourceType, float>(); // Barracks doesn't produce resources
        }

        protected override void OnUpgradeComplete()
        {
            if (UnitUnlocks.ContainsKey(_level))
            {
                string unit = UnitUnlocks[_level];
                GameEvents.Notification("New Unit!", $"{unit} is now available to recruit.");
                Debug.Log($"[Barracks] Level {_level} — {unit} unlocked!");
            }
        }

        public List<string> GetAvailableUnits()
        {
            var units = new List<string>();
            for (int i = 1; i <= _level; i++)
            {
                if (UnitUnlocks.ContainsKey(i)) units.Add(UnitUnlocks[i]);
            }
            return units;
        }

        public override string GetDescription()
        {
            var units = GetAvailableUnits();
            return $"Barracks (Level {_level}/{_maxLevel})\nUnits: {string.Join(", ", units)}";
        }
    }

    /// <summary>
    /// Tower — auto-attacks enemies during night combat.
    /// Damage and range scale with level. Level 5 has specialization paths.
    /// </summary>
    public class Tower : Building
    {
        public enum TowerSpecialization { None, Arcane, Frost, Sniper }

        private static readonly float[] DamagePerSec = { 10f, 20f, 40f, 80f, 150f };
        private static readonly int[] RangeTiles = { 3, 4, 5, 6, 8 };

        [SerializeField] private TowerSpecialization _specialization = TowerSpecialization.None;

        public float DamagePerSecond => DamagePerSec[Mathf.Clamp(_level - 1, 0, DamagePerSec.Length - 1)];
        public int Range => RangeTiles[Mathf.Clamp(_level - 1, 0, RangeTiles.Length - 1)];
        public TowerSpecialization Specialization => _specialization;

        protected override void Start()
        {
            _buildingName = "Tower";
            _maxLevel = 5;
            base.Start();
        }

        public override Dictionary<ResourceType, float> GetUpgradeCost(int toLevel)
        {
            return toLevel switch
            {
                1 => new Dictionary<ResourceType, float> { { ResourceType.Stone, 200f } },
                2 => new Dictionary<ResourceType, float> { { ResourceType.Stone, 500f }, { ResourceType.Gold, 100f } },
                3 => new Dictionary<ResourceType, float> { { ResourceType.Stone, 1200f }, { ResourceType.Gold, 300f } },
                4 => new Dictionary<ResourceType, float> { { ResourceType.Stone, 3000f }, { ResourceType.Gold, 800f } },
                5 => new Dictionary<ResourceType, float> { { ResourceType.Stone, 6000f }, { ResourceType.Gold, 2000f } },
                _ => new Dictionary<ResourceType, float>()
            };
        }

        public override Dictionary<ResourceType, float> GetProductionPerMinute()
        {
            return new Dictionary<ResourceType, float>();
        }

        protected override void OnUpgradeComplete()
        {
            Debug.Log($"[Tower] Level {_level}. Damage: {DamagePerSecond}/s, Range: {Range} tiles");
        }

        /// <summary>Choose a tower specialization at level 5.</summary>
        public void SetSpecialization(TowerSpecialization spec)
        {
            if (_level < 5) return;
            _specialization = spec;
            Debug.Log($"[Tower] Specialized as {spec}");
        }

        /// <summary>Get combat power contribution for CombatManager.</summary>
        public float GetCombatPower()
        {
            float power = DamagePerSecond * 0.5f;

            // Specialization bonuses
            switch (_specialization)
            {
                case TowerSpecialization.Arcane:
                    power *= 1.5f; // Area damage bonus
                    break;
                case TowerSpecialization.Frost:
                    power *= 1.2f; // Slow bonus
                    break;
                case TowerSpecialization.Sniper:
                    power *= 1.8f; // Single-target max damage
                    break;
            }

            return power;
        }

        public override string GetDescription()
        {
            string specStr = _specialization != TowerSpecialization.None ? $"\nSpec: {_specialization}" : "";
            return $"Tower (Level {_level}/{_maxLevel})\n{DamagePerSecond:F0} dmg/s, Range {Range}{specStr}";
        }
    }

    /// <summary>
    /// Market — enables resource conversion trading.
    /// Higher levels offer better conversion rates.
    /// </summary>
    public class Market : Building
    {
        private static readonly float[] ConversionRates = { 0.5f, 0.65f, 0.8f }; // % of value retained

        public float ConversionRate => ConversionRates[Mathf.Clamp(_level - 1, 0, ConversionRates.Length - 1)];

        protected override void Start()
        {
            _buildingName = "Market";
            _maxLevel = 3;
            base.Start();
        }

        public override Dictionary<ResourceType, float> GetUpgradeCost(int toLevel)
        {
            return toLevel switch
            {
                1 => new Dictionary<ResourceType, float> { { ResourceType.Wood, 300f }, { ResourceType.Stone, 200f } },
                2 => new Dictionary<ResourceType, float> { { ResourceType.Wood, 800f }, { ResourceType.Stone, 500f }, { ResourceType.Gold, 200f } },
                3 => new Dictionary<ResourceType, float> { { ResourceType.Wood, 2000f }, { ResourceType.Stone, 1200f }, { ResourceType.Gold, 600f } },
                _ => new Dictionary<ResourceType, float>()
            };
        }

        public override Dictionary<ResourceType, float> GetProductionPerMinute()
        {
            return new Dictionary<ResourceType, float>();
        }

        protected override void OnUpgradeComplete()
        {
            Debug.Log($"[Market] Level {_level}. Conversion rate: {ConversionRate * 100}%");
        }

        /// <summary>Trade one resource for another at the current conversion rate.</summary>
        public bool Trade(ResourceType from, float amount, ResourceType to)
        {
            var rm = GameManager.Instance?.Resources;
            if (rm == null || from == to) return false;

            if (!rm.SpendResource(from, amount)) return false;

            float received = amount * ConversionRate;
            rm.AddResource(to, received);
            Debug.Log($"[Market] Traded {amount} {from} → {received} {to}");
            return true;
        }
    }

    /// <summary>
    /// Academy — enables research tree access.
    /// Higher levels unlock more research branches.
    /// </summary>
    public class Academy : Building
    {
        protected override void Start()
        {
            _buildingName = "Academy";
            _maxLevel = 3;
            base.Start();
        }

        public override Dictionary<ResourceType, float> GetUpgradeCost(int toLevel)
        {
            return toLevel switch
            {
                1 => new Dictionary<ResourceType, float> { { ResourceType.Wood, 400f }, { ResourceType.Stone, 300f }, { ResourceType.Gold, 200f } },
                2 => new Dictionary<ResourceType, float> { { ResourceType.Wood, 1200f }, { ResourceType.Stone, 800f }, { ResourceType.Gold, 600f } },
                3 => new Dictionary<ResourceType, float> { { ResourceType.Wood, 3000f }, { ResourceType.Stone, 2000f }, { ResourceType.Gold, 1500f } },
                _ => new Dictionary<ResourceType, float>()
            };
        }

        public override Dictionary<ResourceType, float> GetProductionPerMinute()
        {
            return new Dictionary<ResourceType, float>();
        }

        protected override void OnUpgradeComplete()
        {
            Debug.Log($"[Academy] Level {_level}. New research branches may be available!");
        }
    }

    /// <summary>
    /// Castle — late-game building. Unlocks Elite Guard, legendary content.
    /// </summary>
    public class Castle : Building
    {
        protected override void Start()
        {
            _buildingName = "Castle";
            _maxLevel = 3;
            base.Start();
        }

        public override Dictionary<ResourceType, float> GetUpgradeCost(int toLevel)
        {
            return toLevel switch
            {
                1 => new Dictionary<ResourceType, float> { { ResourceType.Wood, 5000f }, { ResourceType.Stone, 3000f }, { ResourceType.Gold, 2000f } },
                2 => new Dictionary<ResourceType, float> { { ResourceType.Wood, 12000f }, { ResourceType.Stone, 8000f }, { ResourceType.Gold, 5000f } },
                3 => new Dictionary<ResourceType, float> { { ResourceType.Wood, 30000f }, { ResourceType.Stone, 20000f }, { ResourceType.Gold, 15000f } },
                _ => new Dictionary<ResourceType, float>()
            };
        }

        public override Dictionary<ResourceType, float> GetProductionPerMinute()
        {
            return new Dictionary<ResourceType, float>();
        }

        protected override void OnUpgradeComplete()
        {
            Debug.Log($"[Castle] Level {_level}. Legendary content unlocked!");
            if (_level == 2)
            {
                GameEvents.Notification("Elite Guard!", "Elite Guard units are now available in the Barracks.");
            }
        }
    }
}
