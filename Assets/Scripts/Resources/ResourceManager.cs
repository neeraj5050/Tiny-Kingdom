using System;
using System.Collections.Generic;
using UnityEngine;

namespace TinyKingdom.Core
{
    /// <summary>
    /// All resource types in the game.
    /// </summary>
    public enum ResourceType
    {
        Wood,
        Stone,
        Food,
        Gold,
        Gems
    }

    /// <summary>
    /// Manages all resource production, storage, and consumption.
    /// Handles offline reward calculations and happiness-based modifiers.
    /// </summary>
    public class ResourceManager : MonoBehaviour
    {
        #region Configuration

        /// <summary>Default storage caps per resource type.</summary>
        private readonly Dictionary<ResourceType, float> _defaultCaps = new()
        {
            { ResourceType.Wood,  5000f },
            { ResourceType.Stone, 3000f },
            { ResourceType.Food,  4000f },
            { ResourceType.Gold,  10000f },
            { ResourceType.Gems,  float.MaxValue }
        };

        /// <summary>Maximum offline time in hours for reward calculation.</summary>
        private const float MAX_OFFLINE_HOURS = 12f;

        /// <summary>Offline production efficiency multiplier (50%).</summary>
        private const float OFFLINE_EFFICIENCY = 0.5f;

        #endregion

        #region State

        private Dictionary<ResourceType, float> _resources = new();
        private Dictionary<ResourceType, float> _productionRates = new();
        private Dictionary<ResourceType, float> _storageCaps = new();

        /// <summary>Global production multiplier from happiness system.</summary>
        private float _happinessMultiplier = 1.0f;

        /// <summary>Additional multipliers from research, weather, etc.</summary>
        private Dictionary<ResourceType, float> _bonusMultipliers = new();

        #endregion

        #region Events

        /// <summary>Fired when any resource amount changes.</summary>
        public event Action<ResourceType, float> OnResourceChanged;

        /// <summary>Fired when a resource hits its cap.</summary>
        public event Action<ResourceType> OnResourceCapReached;

        #endregion

        #region Initialization

        /// <summary>
        /// Initialize resources from save data, or use defaults for a new game.
        /// </summary>
        public void Initialize(GameSaveData saveData)
        {
            _resources.Clear();
            _productionRates.Clear();
            _storageCaps.Clear();
            _bonusMultipliers.Clear();

            foreach (ResourceType type in Enum.GetValues(typeof(ResourceType)))
            {
                _resources[type] = 0f;
                _productionRates[type] = 0f;
                _storageCaps[type] = _defaultCaps.ContainsKey(type) ? _defaultCaps[type] : 1000f;
                _bonusMultipliers[type] = 1.0f;
            }

            if (saveData?.resources != null)
            {
                if (saveData.resources.wood > 0) _resources[ResourceType.Wood] = saveData.resources.wood;
                if (saveData.resources.stone > 0) _resources[ResourceType.Stone] = saveData.resources.stone;
                if (saveData.resources.food > 0) _resources[ResourceType.Food] = saveData.resources.food;
                if (saveData.resources.gold > 0) _resources[ResourceType.Gold] = saveData.resources.gold;
                if (saveData.resources.gems > 0) _resources[ResourceType.Gems] = saveData.resources.gems;
            }

            if (saveData?.productionRates != null)
            {
                if (saveData.productionRates.wood > 0) _productionRates[ResourceType.Wood] = saveData.productionRates.wood;
                if (saveData.productionRates.stone > 0) _productionRates[ResourceType.Stone] = saveData.productionRates.stone;
                if (saveData.productionRates.food > 0) _productionRates[ResourceType.Food] = saveData.productionRates.food;
                if (saveData.productionRates.gold > 0) _productionRates[ResourceType.Gold] = saveData.productionRates.gold;
            }

            // New game starts with some initial resources
            if (saveData == null || saveData.resources == null)
            {
                _resources[ResourceType.Wood] = 100f;
                _resources[ResourceType.Food] = 50f;
                _resources[ResourceType.Stone] = 30f;
                _resources[ResourceType.Gold] = 50f;
                _resources[ResourceType.Gems] = 5f;
            }

            Debug.Log("[ResourceManager] Initialized.");
        }

        #endregion

        #region Tick (Production)

        /// <summary>
        /// Called every second by GameManager. Adds production to resources.
        /// </summary>
        public void Tick(float deltaTime)
        {
            foreach (ResourceType type in Enum.GetValues(typeof(ResourceType)))
            {
                if (type == ResourceType.Gems) continue; // Gems are not produced per tick

                float rate = GetEffectiveProductionRate(type);
                if (rate > 0)
                {
                    float produced = rate * (deltaTime / 60f); // Rate is per minute
                    AddResource(type, produced, silent: true);
                }
            }
        }

        #endregion

        #region Resource Access

        /// <summary>Get the current amount of a resource.</summary>
        public float GetResource(ResourceType type)
        {
            return _resources.ContainsKey(type) ? _resources[type] : 0f;
        }

        /// <summary>Get the storage cap for a resource.</summary>
        public float GetStorageCap(ResourceType type)
        {
            return _storageCaps.ContainsKey(type) ? _storageCaps[type] : 0f;
        }

        /// <summary>Get the base production rate per minute for a resource.</summary>
        public float GetProductionRate(ResourceType type)
        {
            return _productionRates.ContainsKey(type) ? _productionRates[type] : 0f;
        }

        /// <summary>Get the effective production rate including all multipliers.</summary>
        public float GetEffectiveProductionRate(ResourceType type)
        {
            float baseRate = GetProductionRate(type);
            float bonus = _bonusMultipliers.ContainsKey(type) ? _bonusMultipliers[type] : 1.0f;
            return baseRate * _happinessMultiplier * bonus;
        }

        #endregion

        #region Resource Modification

        /// <summary>
        /// Add a resource amount, clamped to the storage cap.
        /// </summary>
        public void AddResource(ResourceType type, float amount, bool silent = false)
        {
            if (amount <= 0) return;

            float cap = GetStorageCap(type);
            float current = GetResource(type);
            float newAmount = Mathf.Min(current + amount, cap);

            _resources[type] = newAmount;

            if (!silent)
            {
                OnResourceChanged?.Invoke(type, newAmount);
                GameEvents.ResourceChanged(type, newAmount);
            }

            if (Mathf.Approximately(newAmount, cap))
            {
                OnResourceCapReached?.Invoke(type);
                GameEvents.ResourceCapReached(type);
            }
        }

        /// <summary>
        /// Spend a resource amount. Returns false if insufficient.
        /// </summary>
        public bool SpendResource(ResourceType type, float amount)
        {
            if (amount <= 0) return true;

            float current = GetResource(type);
            if (current < amount) return false;

            _resources[type] = current - amount;
            OnResourceChanged?.Invoke(type, _resources[type]);
            GameEvents.ResourceChanged(type, _resources[type]);
            GameEvents.ResourceSpent(type, amount);
            return true;
        }

        /// <summary>
        /// Check if the player can afford a set of costs.
        /// </summary>
        public bool CanAfford(Dictionary<ResourceType, float> costs)
        {
            if (costs == null) return true;

            foreach (var cost in costs)
            {
                if (GetResource(cost.Key) < cost.Value)
                    return false;
            }
            return true;
        }

        /// <summary>
        /// Spend multiple resources at once. Returns false if any is insufficient (no partial spend).
        /// </summary>
        public bool SpendResources(Dictionary<ResourceType, float> costs)
        {
            if (!CanAfford(costs)) return false;

            foreach (var cost in costs)
            {
                SpendResource(cost.Key, cost.Value);
            }
            return true;
        }

        #endregion

        #region Production Rate Management

        /// <summary>Set the base production rate per minute for a resource.</summary>
        public void SetProductionRate(ResourceType type, float ratePerMinute)
        {
            _productionRates[type] = ratePerMinute;
        }

        /// <summary>Add to the base production rate.</summary>
        public void AddProductionRate(ResourceType type, float additionalRate)
        {
            if (!_productionRates.ContainsKey(type))
                _productionRates[type] = 0f;
            _productionRates[type] += additionalRate;
        }

        /// <summary>Set the storage cap for a resource.</summary>
        public void SetStorageCap(ResourceType type, float newCap)
        {
            _storageCaps[type] = newCap;
        }

        /// <summary>Set the happiness multiplier (from PopulationManager).</summary>
        public void SetHappinessMultiplier(float multiplier)
        {
            _happinessMultiplier = Mathf.Clamp(multiplier, 0.1f, 2.0f);
        }

        /// <summary>Set a bonus multiplier for a specific resource (research, weather, etc.).</summary>
        public void SetBonusMultiplier(ResourceType type, float multiplier)
        {
            _bonusMultipliers[type] = multiplier;
        }

        #endregion

        #region Offline Rewards

        /// <summary>
        /// Calculate offline rewards based on time away.
        /// Returns a dictionary of resources earned at 50% efficiency, capped at 12 hours.
        /// </summary>
        public Dictionary<ResourceType, float> GetOfflineRewards(TimeSpan offlineDuration)
        {
            var rewards = new Dictionary<ResourceType, float>();

            // Cap at max offline hours
            float offlineMinutes = (float)Math.Min(offlineDuration.TotalMinutes, MAX_OFFLINE_HOURS * 60);

            if (offlineMinutes < 1) return rewards;

            foreach (ResourceType type in Enum.GetValues(typeof(ResourceType)))
            {
                if (type == ResourceType.Gems) continue;

                float rate = GetEffectiveProductionRate(type);
                if (rate > 0)
                {
                    float offlineEfficiency = (type == ResourceType.Gold) ? 0.4f : OFFLINE_EFFICIENCY;
                    float reward = rate * offlineMinutes * offlineEfficiency;
                    float cap = GetStorageCap(type);
                    reward = Mathf.Min(reward, cap - GetResource(type));
                    reward = Mathf.Max(reward, 0f);

                    if (reward > 0)
                    {
                        rewards[type] = reward;
                    }
                }
            }

            return rewards;
        }

        #endregion

        #region Serialization

        /// <summary>Create save data from current state.</summary>
        public ResourceSaveData ToSaveData()
        {
            return new ResourceSaveData
            {
                wood = GetResource(ResourceType.Wood),
                stone = GetResource(ResourceType.Stone),
                food = GetResource(ResourceType.Food),
                gold = GetResource(ResourceType.Gold),
                gems = GetResource(ResourceType.Gems)
            };
        }

        /// <summary>Create production rate save data.</summary>
        public ProductionRateSaveData ToProductionSaveData()
        {
            return new ProductionRateSaveData
            {
                wood = GetProductionRate(ResourceType.Wood),
                stone = GetProductionRate(ResourceType.Stone),
                food = GetProductionRate(ResourceType.Food),
                gold = GetProductionRate(ResourceType.Gold)
            };
        }

        #endregion
    }
}
