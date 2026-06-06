using System.Collections.Generic;
using UnityEngine;

namespace TinyKingdom.Core
{
    /// <summary>
    /// The Town Hall — central building of the kingdom.
    /// Leveling up unlocks new building types and game features.
    /// 
    /// Level 1 (Village)  → Unlocks: Houses, Farms, Lumber Camp
    /// Level 2 (Town)     → Unlocks: Mine, Barracks, Tower
    /// Level 3 (City)     → Unlocks: Market, Academy
    /// Level 4 (Kingdom)  → Unlocks: Castle, Elite Units
    /// Level 5 (Empire)   → Unlocks: Legendary Items
    /// </summary>
    public class TownHall : Building
    {
        #region Town Hall Names

        private static readonly string[] TownHallNames =
        {
            "Village",    // Level 1
            "Town",       // Level 2
            "City",       // Level 3
            "Kingdom",    // Level 4
            "Empire"      // Level 5
        };

        /// <summary>The title of the town hall at its current level.</summary>
        public string TownTitle => TownHallNames[Mathf.Clamp(_level - 1, 0, TownHallNames.Length - 1)];

        #endregion

        #region Building Unlock Tiers

        /// <summary>
        /// Which building types are unlocked at each Town Hall level.
        /// </summary>
        public static readonly Dictionary<int, string[]> UnlockTiers = new()
        {
            { 1, new[] { "House", "Farm", "LumberCamp" } },
            { 2, new[] { "Mine", "Barracks", "Tower" } },
            { 3, new[] { "Market", "Academy" } },
            { 4, new[] { "Castle" } },
            { 5, new[] { "RelicChamber" } }
        };

        /// <summary>Check if a building type is unlocked at the current Town Hall level.</summary>
        public bool IsBuildingUnlocked(string buildingType)
        {
            for (int level = 1; level <= _level; level++)
            {
                if (UnlockTiers.ContainsKey(level))
                {
                    foreach (string t in UnlockTiers[level])
                    {
                        if (t == buildingType) return true;
                    }
                }
            }
            return false;
        }

        /// <summary>Get all currently unlocked building types.</summary>
        public List<string> GetUnlockedBuildingTypes()
        {
            var result = new List<string>();
            for (int level = 1; level <= _level; level++)
            {
                if (UnlockTiers.ContainsKey(level))
                {
                    result.AddRange(UnlockTiers[level]);
                }
            }
            return result;
        }

        #endregion

        #region Override — Upgrade Cost

        public override Dictionary<ResourceType, float> GetUpgradeCost(int toLevel)
        {
            return toLevel switch
            {
                2 => new Dictionary<ResourceType, float>
                {
                    { ResourceType.Wood, 500f },
                    { ResourceType.Stone, 300f }
                },
                3 => new Dictionary<ResourceType, float>
                {
                    { ResourceType.Wood, 1500f },
                    { ResourceType.Stone, 1000f },
                    { ResourceType.Gold, 500f }
                },
                4 => new Dictionary<ResourceType, float>
                {
                    { ResourceType.Wood, 5000f },
                    { ResourceType.Stone, 3000f },
                    { ResourceType.Gold, 2000f }
                },
                5 => new Dictionary<ResourceType, float>
                {
                    { ResourceType.Wood, 20000f },
                    { ResourceType.Stone, 10000f },
                    { ResourceType.Gold, 8000f }
                },
                _ => new Dictionary<ResourceType, float>()
            };
        }

        #endregion

        #region Override — Production

        /// <summary>Town Hall doesn't produce resources directly.</summary>
        public override Dictionary<ResourceType, float> GetProductionPerMinute()
        {
            return new Dictionary<ResourceType, float>();
        }

        #endregion

        #region Override — Upgrade Complete

        protected override void OnUpgradeComplete()
        {
            Debug.Log($"[TownHall] Upgraded to {TownTitle} (Level {_level})!");

            // Notify the game about new unlocks
            if (UnlockTiers.ContainsKey(_level))
            {
                foreach (string buildingType in UnlockTiers[_level])
                {
                    Debug.Log($"[TownHall] New building unlocked: {buildingType}");
                    GameEvents.Notification("New Building!", $"{buildingType} is now available to build.");
                }
            }
        }

        #endregion

        #region Override — Description

        public override string GetDescription()
        {
            string title = TownTitle;
            string nextInfo = "";

            if (!IsMaxLevel)
            {
                int nextLevel = _level + 1;
                string nextTitle = TownHallNames[Mathf.Clamp(nextLevel - 1, 0, TownHallNames.Length - 1)];

                if (UnlockTiers.ContainsKey(nextLevel))
                {
                    string unlocks = string.Join(", ", UnlockTiers[nextLevel]);
                    nextInfo = $"\nUpgrade to {nextTitle}: Unlocks {unlocks}";
                }
            }

            return $"{title} (Level {_level}/{_maxLevel}){nextInfo}";
        }

        #endregion

        #region Initialization

        protected override void Start()
        {
            _buildingName = "TownHall";
            _maxLevel = 5;
            base.Start();
        }

        #endregion
    }
}
