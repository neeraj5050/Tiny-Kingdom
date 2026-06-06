using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TinyKingdom.Core
{
    /// <summary>Research tree branches.</summary>
    public enum ResearchBranch { Agriculture, Military, Economy, Exploration, Magic }

    /// <summary>What effect a research node applies.</summary>
    public enum ResearchEffect
    {
        FoodProductionBoost,
        WoodProductionBoost,
        StoneProductionBoost,
        GoldProductionBoost,
        ArmyDamageBoost,
        ArmyDodgeChance,
        UnitUnlock,
        MarketBoost,
        OfflineBoost,
        ExpansionCostReduce,
        RuinsBonus,
        FogReveal,
        Alchemy,
        Enchanting,
        Summoning,
        DarkKingWeaken,
        BlackMarketFrequency
    }

    /// <summary>
    /// Data for a single research node in the tech tree.
    /// </summary>
    [Serializable]
    public class ResearchNodeData
    {
        public string id;
        public string name;
        public string description;
        public ResearchBranch branch;
        public int goldCost;
        public float researchTimeSeconds;
        public List<string> prerequisites;  // IDs of nodes that must be unlocked first
        public ResearchEffect effect;
        public float effectValue;           // E.g., 0.10 for +10%
        public bool isSecret;

        public ResearchNodeData()
        {
            prerequisites = new List<string>();
        }
    }

    /// <summary>Current state of a research node.</summary>
    public enum ResearchState { Locked, Available, Researching, Unlocked }

    /// <summary>
    /// Manages the full research tree with 5 branches.
    /// Tracks unlocked nodes, handles research timers, and fires events.
    /// </summary>
    public class ResearchManager : MonoBehaviour
    {
        #region State

        private Dictionary<string, ResearchNodeData> _allNodes = new();
        private HashSet<string> _unlockedNodes = new();
        private string _currentlyResearching;
        private float _researchTimeRemaining;

        #endregion

        #region Events

        public event Action<ResearchNodeData> OnResearchStarted;
        public event Action<ResearchNodeData> OnResearchCompleted;
        public event Action<float> OnResearchProgressUpdated; // 0-1

        #endregion

        #region Initialization

        public void Initialize(GameSaveData saveData)
        {
            BuildResearchTree();

            _unlockedNodes.Clear();
            if (saveData?.unlockedResearch != null)
            {
                foreach (string id in saveData.unlockedResearch)
                    _unlockedNodes.Add(id);
            }

            Debug.Log($"[ResearchManager] Initialized. {_unlockedNodes.Count} nodes unlocked.");
        }

        /// <summary>Defines all research nodes across all branches.</summary>
        private void BuildResearchTree()
        {
            _allNodes.Clear();

            // === AGRICULTURE ===
            AddNode("basic_farming", "Basic Farming", "Increase food production by 10%", ResearchBranch.Agriculture, 0, 10, ResearchEffect.FoodProductionBoost, 0.10f);
            AddNode("advanced_farming", "Advanced Farming", "+25% food production", ResearchBranch.Agriculture, 500, 60, ResearchEffect.FoodProductionBoost, 0.25f, "basic_farming");
            AddNode("irrigation", "Irrigation", "Farms work during rain", ResearchBranch.Agriculture, 1500, 180, ResearchEffect.FoodProductionBoost, 0.15f, "advanced_farming");
            AddNode("golden_harvest", "Golden Harvest", "20% chance farms double produce", ResearchBranch.Agriculture, 4000, 360, ResearchEffect.FoodProductionBoost, 0.20f, "irrigation");
            AddNode("ancient_seeds", "Ancient Seeds", "Mythic crop: produces all resources", ResearchBranch.Agriculture, 10000, 600, ResearchEffect.FoodProductionBoost, 0.50f, "golden_harvest", true);

            // === MILITARY ===
            AddNode("weapons_training", "Weapons Training", "+10% army damage", ResearchBranch.Military, 0, 10, ResearchEffect.ArmyDamageBoost, 0.10f);
            AddNode("steel_weapons", "Steel Weapons", "+25% army damage", ResearchBranch.Military, 600, 90, ResearchEffect.ArmyDamageBoost, 0.25f, "weapons_training");
            AddNode("elite_training", "Elite Training", "15% dodge chance for units", ResearchBranch.Military, 2000, 240, ResearchEffect.ArmyDodgeChance, 0.15f, "steel_weapons");
            AddNode("royal_army", "Royal Army", "Unlock Elite Guard unit", ResearchBranch.Military, 6000, 420, ResearchEffect.UnitUnlock, 1f, "elite_training");
            AddNode("dark_arts", "Dark Arts", "Unlock Dark Knight (requires Theron)", ResearchBranch.Military, 20000, 600, ResearchEffect.UnitUnlock, 2f, "royal_army", true);

            // === ECONOMY ===
            AddNode("taxation", "Taxation", "+25% gold from houses", ResearchBranch.Economy, 0, 10, ResearchEffect.GoldProductionBoost, 0.25f);
            AddNode("trade_routes", "Trade Routes", "Market rates improve 30%", ResearchBranch.Economy, 400, 60, ResearchEffect.MarketBoost, 0.30f, "taxation");
            AddNode("banking_system", "Banking System", "Offline cap: 24 hours", ResearchBranch.Economy, 1500, 180, ResearchEffect.OfflineBoost, 24f, "trade_routes");
            AddNode("kingdom_treasury", "Kingdom Treasury", "+40% gold from all sources", ResearchBranch.Economy, 5000, 360, ResearchEffect.GoldProductionBoost, 0.40f, "banking_system");
            AddNode("black_market_research", "Black Market", "Double Black Market event frequency", ResearchBranch.Economy, 15000, 600, ResearchEffect.BlackMarketFrequency, 2f, "kingdom_treasury", true);

            // === EXPLORATION ===
            AddNode("cartography", "Cartography", "Reveal adjacent regions", ResearchBranch.Exploration, 300, 60, ResearchEffect.FogReveal, 1f);
            AddNode("pathfinding", "Pathfinding", "Expansion cost -20%", ResearchBranch.Exploration, 800, 120, ResearchEffect.ExpansionCostReduce, 0.20f, "cartography");
            AddNode("archaeology", "Archaeology", "Ruins give extra rewards", ResearchBranch.Exploration, 2500, 240, ResearchEffect.RuinsBonus, 1.5f, "pathfinding");
            AddNode("world_mapping", "World Mapping", "Full fog reveal every 7 days", ResearchBranch.Exploration, 8000, 420, ResearchEffect.FogReveal, 7f, "archaeology");

            // === MAGIC ===
            AddNode("alchemy", "Alchemy", "Convert any resource to another", ResearchBranch.Magic, 1000, 120, ResearchEffect.Alchemy, 1f);
            AddNode("enchanting", "Enchanting", "Equipment gains random bonus stat", ResearchBranch.Magic, 3000, 240, ResearchEffect.Enchanting, 1f, "alchemy");
            AddNode("summoning", "Summoning", "Summon creature for combat", ResearchBranch.Magic, 8000, 420, ResearchEffect.Summoning, 1f, "enchanting");
            AddNode("ancient_magic", "Ancient Magic", "Reduce Dark King power by 20%", ResearchBranch.Magic, 25000, 600, ResearchEffect.DarkKingWeaken, 0.20f, "summoning");
        }

        private void AddNode(string id, string name, string desc, ResearchBranch branch, int cost, float time, ResearchEffect effect, float value, string prereq = null, bool secret = false)
        {
            var node = new ResearchNodeData
            {
                id = id,
                name = name,
                description = desc,
                branch = branch,
                goldCost = cost,
                researchTimeSeconds = time,
                effect = effect,
                effectValue = value,
                isSecret = secret
            };

            if (prereq != null) node.prerequisites.Add(prereq);

            _allNodes[id] = node;
        }

        #endregion

        #region State Query

        public ResearchState GetNodeState(string nodeId)
        {
            if (!_allNodes.ContainsKey(nodeId)) return ResearchState.Locked;
            if (_unlockedNodes.Contains(nodeId)) return ResearchState.Unlocked;
            if (_currentlyResearching == nodeId) return ResearchState.Researching;

            // Check prerequisites
            var node = _allNodes[nodeId];
            bool allPrereqsMet = node.prerequisites.All(p => _unlockedNodes.Contains(p));
            return allPrereqsMet ? ResearchState.Available : ResearchState.Locked;
        }

        public bool CanResearch(string nodeId)
        {
            if (GetNodeState(nodeId) != ResearchState.Available) return false;
            if (_currentlyResearching != null) return false;

            var node = _allNodes[nodeId];
            var rm = GameManager.Instance?.Resources;
            return rm != null && rm.GetResource(ResourceType.Gold) >= node.goldCost;
        }

        public float GetResearchProgress()
        {
            if (_currentlyResearching == null || !_allNodes.ContainsKey(_currentlyResearching)) return 0f;
            var node = _allNodes[_currentlyResearching];
            return 1f - (_researchTimeRemaining / node.researchTimeSeconds);
        }

        #endregion

        #region Research Actions

        public bool StartResearch(string nodeId)
        {
            if (!CanResearch(nodeId)) return false;

            var node = _allNodes[nodeId];
            var rm = GameManager.Instance?.Resources;

            if (!rm.SpendResource(ResourceType.Gold, node.goldCost)) return false;

            _currentlyResearching = nodeId;
            _researchTimeRemaining = node.researchTimeSeconds;

            OnResearchStarted?.Invoke(node);
            GameEvents.ResearchStarted(nodeId);
            StartCoroutine(ResearchCoroutine());

            Debug.Log($"[Research] Started: {node.name} ({node.researchTimeSeconds}s)");
            return true;
        }

        private IEnumerator ResearchCoroutine()
        {
            while (_researchTimeRemaining > 0)
            {
                yield return new WaitForSeconds(1f);
                _researchTimeRemaining -= 1f;
                OnResearchProgressUpdated?.Invoke(GetResearchProgress());
            }

            CompleteResearch();
        }

        private void CompleteResearch()
        {
            if (_currentlyResearching == null) return;

            string nodeId = _currentlyResearching;
            _unlockedNodes.Add(nodeId);
            _currentlyResearching = null;
            _researchTimeRemaining = 0f;

            var node = _allNodes[nodeId];
            OnResearchCompleted?.Invoke(node);
            GameEvents.ResearchCompleted(nodeId);

            Debug.Log($"[Research] Completed: {node.name}! Effect: {node.effect} = {node.effectValue}");
        }

        #endregion

        #region UI Helpers

        public List<ResearchNodeData> GetBranchNodes(ResearchBranch branch)
        {
            return _allNodes.Values.Where(n => n.branch == branch).ToList();
        }

        public List<ResearchNodeData> GetAvailableResearch()
        {
            return _allNodes.Values.Where(n => GetNodeState(n.id) == ResearchState.Available).ToList();
        }

        public ResearchNodeData GetNode(string id) => _allNodes.ContainsKey(id) ? _allNodes[id] : null;

        #endregion

        #region Serialization

        public List<string> GetUnlockedNodeIds() => _unlockedNodes.ToList();

        #endregion
    }
}
