using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TinyKingdom.Core
{
    /// <summary>State of a map region.</summary>
    public enum RegionState { Locked, Explored, Unlocked }

    /// <summary>
    /// Data for a map region.
    /// </summary>
    [Serializable]
    public class RegionData
    {
        public string id;
        public string regionName;
        public string description;
        public RectInt gridBounds;
        public Dictionary<ResourceType, float> unlockCost;
        public Dictionary<ResourceType, float> resourceBonuses; // Multiplier bonuses
        public List<string> unlockRequirements; // Region IDs that must be unlocked first
        public int requiredNight; // Minimum night to unlock (0 = no requirement)
        public float monsterDifficulty; // Multiplier for region monsters
        public string heroUnlock; // Hero ID unlocked by this region (optional)
        public string buildingUnlock; // Building type unlocked (optional)

        public RegionData()
        {
            unlockCost = new Dictionary<ResourceType, float>();
            resourceBonuses = new Dictionary<ResourceType, float>();
            unlockRequirements = new List<string>();
        }
    }

    /// <summary>
    /// Manages the world map: regions, fog of war, territory expansion.
    /// 20x20 grid map with regions that provide resource bonuses when unlocked.
    /// </summary>
    public class MapManager : MonoBehaviour
    {
        #region State

        private Dictionary<string, RegionData> _allRegions = new();
        private Dictionary<string, RegionState> _regionStates = new();

        #endregion

        #region Events

        public event Action<RegionData> OnRegionUnlocked;
        public event Action<RegionData> OnRegionExplored;

        #endregion

        #region Initialization

        public void Initialize(GameSaveData saveData)
        {
            DefineRegions();

            // Default: only starting area unlocked
            foreach (var region in _allRegions.Values)
            {
                _regionStates[region.id] = RegionState.Locked;
            }
            _regionStates["starting_area"] = RegionState.Unlocked;

            // Load saved unlocked regions
            if (saveData?.unlockedRegions != null)
            {
                foreach (string id in saveData.unlockedRegions)
                {
                    if (_regionStates.ContainsKey(id))
                        _regionStates[id] = RegionState.Unlocked;
                }
            }

            Debug.Log($"[MapManager] Initialized. {_regionStates.Count(r => r.Value == RegionState.Unlocked)} regions unlocked.");
        }

        private void DefineRegions()
        {
            _allRegions.Clear();

            _allRegions["starting_area"] = new RegionData
            {
                id = "starting_area", regionName = "The Ruins",
                description = "Your starting village. The journey begins here.",
                gridBounds = new RectInt(8, 8, 4, 4)
            };

            _allRegions["forest_glade"] = new RegionData
            {
                id = "forest_glade", regionName = "Forest Glade",
                description = "+30% Wood production. Home to Forest Wolves.",
                gridBounds = new RectInt(4, 8, 4, 4),
                unlockCost = new() { { ResourceType.Wood, 500f }, { ResourceType.Gold, 300f } },
                resourceBonuses = new() { { ResourceType.Wood, 0.30f } },
                unlockRequirements = new() { "starting_area" },
                monsterDifficulty = 1.5f,
                buildingUnlock = "HuntingLodge"
            };

            _allRegions["iron_mine"] = new RegionData
            {
                id = "iron_mine", regionName = "Iron Mine",
                description = "+40% Stone production. Cave Trolls lurk within.",
                gridBounds = new RectInt(8, 12, 4, 4),
                unlockCost = new() { { ResourceType.Stone, 400f }, { ResourceType.Gold, 500f } },
                resourceBonuses = new() { { ResourceType.Stone, 0.40f } },
                unlockRequirements = new() { "starting_area" },
                monsterDifficulty = 1.8f,
                buildingUnlock = "Forge"
            };

            _allRegions["river_crossing"] = new RegionData
            {
                id = "river_crossing", regionName = "River Crossing",
                description = "+30% Food, +20% Gold. Trade flows freely.",
                gridBounds = new RectInt(12, 8, 4, 4),
                unlockCost = new() { { ResourceType.Wood, 800f }, { ResourceType.Stone, 400f } },
                resourceBonuses = new() { { ResourceType.Food, 0.30f }, { ResourceType.Gold, 0.20f } },
                unlockRequirements = new() { "starting_area" },
                monsterDifficulty = 1.3f,
                buildingUnlock = "FishingDock"
            };

            _allRegions["mountain_pass"] = new RegionData
            {
                id = "mountain_pass", regionName = "Mountain Pass",
                description = "+50% Stone, occasional Gems. Frost Giants guard it.",
                gridBounds = new RectInt(12, 12, 4, 4),
                unlockCost = new() { { ResourceType.Gold, 2000f } },
                resourceBonuses = new() { { ResourceType.Stone, 0.50f } },
                unlockRequirements = new() { "iron_mine" },
                monsterDifficulty = 2.5f,
                heroUnlock = "magnus_ironfist"
            };

            _allRegions["ancient_ruins"] = new RegionData
            {
                id = "ancient_ruins", regionName = "Ancient Ruins",
                description = "Gems and Ancient Artifacts await. Undead Knights guard them.",
                gridBounds = new RectInt(8, 4, 4, 4),
                unlockCost = new() { { ResourceType.Gold, 5000f } },
                unlockRequirements = new() { "river_crossing" },
                monsterDifficulty = 3.0f,
                buildingUnlock = "RelicChamber"
            };

            _allRegions["dark_swamp"] = new RegionData
            {
                id = "dark_swamp", regionName = "Dark Swamp",
                description = "Rare herbs for crafting. Poisonous Bog Creatures.",
                gridBounds = new RectInt(0, 8, 4, 4),
                unlockCost = new() { { ResourceType.Wood, 3000f }, { ResourceType.Gold, 1500f } },
                unlockRequirements = new() { "forest_glade" },
                requiredNight = 20,
                monsterDifficulty = 3.5f
            };

            _allRegions["volcanic_desert"] = new RegionData
            {
                id = "volcanic_desert", regionName = "Volcanic Desert",
                description = "Fire Demons and Dragons roam. A boss lair awaits.",
                gridBounds = new RectInt(16, 8, 4, 4),
                unlockCost = new() { { ResourceType.Gold, 10000f }, { ResourceType.Stone, 5000f } },
                unlockRequirements = new() { "mountain_pass" },
                requiredNight = 40,
                monsterDifficulty = 5.0f
            };

            _allRegions["dark_citadel"] = new RegionData
            {
                id = "dark_citadel", regionName = "Dark Citadel",
                description = "The Dark King's fortress. Final confrontation.",
                gridBounds = new RectInt(8, 16, 4, 4),
                unlockCost = new() { { ResourceType.Gold, 50000f } },
                unlockRequirements = new() { "volcanic_desert", "dark_swamp", "ancient_ruins" },
                monsterDifficulty = 10.0f
            };
        }

        #endregion

        #region Region Actions

        public bool CanUnlockRegion(string regionId)
        {
            if (!_allRegions.ContainsKey(regionId)) return false;
            if (_regionStates[regionId] == RegionState.Unlocked) return false;

            var region = _allRegions[regionId];

            // Check prerequisites
            foreach (string req in region.unlockRequirements)
            {
                if (_regionStates.ContainsKey(req) && _regionStates[req] != RegionState.Unlocked)
                    return false;
            }

            // Check night requirement
            if (region.requiredNight > 0)
            {
                int currentDay = GameManager.Instance?.Time?.CurrentDay ?? 0;
                if (currentDay < region.requiredNight) return false;
            }

            // Check cost
            var rm = GameManager.Instance?.Resources;
            return rm != null && rm.CanAfford(region.unlockCost);
        }

        public bool UnlockRegion(string regionId)
        {
            if (!CanUnlockRegion(regionId)) return false;

            var region = _allRegions[regionId];
            var rm = GameManager.Instance?.Resources;

            if (!rm.SpendResources(region.unlockCost)) return false;

            _regionStates[regionId] = RegionState.Unlocked;

            // Apply resource bonuses
            GameEvents.RegionUnlocked(regionId);
            OnRegionUnlocked?.Invoke(region);

            // Unlock hero if applicable
            if (!string.IsNullOrEmpty(region.heroUnlock))
            {
                GameEvents.Notification("Hero Found!", $"A hero was discovered in {region.regionName}!");
            }

            Debug.Log($"[Map] Region unlocked: {region.regionName}");
            return true;
        }

        #endregion

        #region Queries

        public RegionState GetRegionState(string id) => _regionStates.ContainsKey(id) ? _regionStates[id] : RegionState.Locked;
        public RegionData GetRegion(string id) => _allRegions.ContainsKey(id) ? _allRegions[id] : null;
        public List<RegionData> GetAllRegions() => new List<RegionData>(_allRegions.Values);
        public List<string> GetUnlockedRegionIds() => _regionStates.Where(r => r.Value == RegionState.Unlocked).Select(r => r.Key).ToList();

        public List<RegionData> GetAdjacentRegions(string regionId)
        {
            if (!_allRegions.ContainsKey(regionId)) return new List<RegionData>();
            return _allRegions.Values.Where(r => r.unlockRequirements.Contains(regionId)).ToList();
        }

        #endregion
    }
}
