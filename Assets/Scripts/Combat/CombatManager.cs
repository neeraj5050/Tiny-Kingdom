using System;
using System.Collections.Generic;
using UnityEngine;

namespace TinyKingdom.Core
{
    /// <summary>Unit types the player can recruit.</summary>
    public enum UnitType { Militia, Archer, Knight, Mage, EliteGuard }

    /// <summary>Unit stat definition.</summary>
    [Serializable]
    public class UnitStats
    {
        public UnitType type;
        public int hp;
        public int damage;
        public float speed;
        public int goldCost;
        public int foodCost;
    }

    /// <summary>Result of a combat encounter.</summary>
    [Serializable]
    public class CombatResult
    {
        public bool victory;
        public int nightNumber;
        public int enemiesDefeated;
        public int unitsLost;
        public float goldReward;
        public string victoryMessage;
    }

    /// <summary>
    /// Manages night combat: generates monster waves, resolves auto-combat,
    /// tracks the player army, and produces battle reports.
    /// </summary>
    public class CombatManager : MonoBehaviour
    {
        #region Unit Definitions

        public static readonly Dictionary<UnitType, UnitStats> UnitDefs = new()
        {
            { UnitType.Militia,    new UnitStats { type = UnitType.Militia,    hp = 30,  damage = 5,  speed = 1f, goldCost = 10,  foodCost = 5 } },
            { UnitType.Archer,     new UnitStats { type = UnitType.Archer,     hp = 20,  damage = 12, speed = 2f, goldCost = 25,  foodCost = 10 } },
            { UnitType.Knight,     new UnitStats { type = UnitType.Knight,     hp = 100, damage = 20, speed = 1f, goldCost = 60,  foodCost = 20 } },
            { UnitType.Mage,       new UnitStats { type = UnitType.Mage,       hp = 40,  damage = 35, speed = 2f, goldCost = 100, foodCost = 30 } },
            { UnitType.EliteGuard, new UnitStats { type = UnitType.EliteGuard, hp = 200, damage = 50, speed = 2f, goldCost = 300, foodCost = 80 } },
        };

        #endregion

        #region Army State

        private Dictionary<UnitType, int> _army = new();
        private float _heroBonusPower = 0f;

        public int GetUnitCount(UnitType type) => _army.ContainsKey(type) ? _army[type] : 0;
        public int TotalArmySize
        {
            get
            {
                int total = 0;
                foreach (var kvp in _army) total += kvp.Value;
                return total;
            }
        }

        #endregion

        #region Events

        public event Action<int> OnCombatStarted;    // nightNumber
        public event Action<CombatResult> OnCombatEnded;
        public event Action<UnitType, int> OnUnitLost; // type, count

        #endregion

        #region Initialization

        public void Initialize(GameSaveData saveData)
        {
            _army.Clear();
            foreach (UnitType type in Enum.GetValues(typeof(UnitType)))
                _army[type] = 0;

            if (saveData?.army != null)
            {
                _army[UnitType.Militia] = saveData.army.militia;
                _army[UnitType.Archer] = saveData.army.archer;
                _army[UnitType.Knight] = saveData.army.knight;
                _army[UnitType.Mage] = saveData.army.mage;
                _army[UnitType.EliteGuard] = saveData.army.eliteGuard;
            }

            Debug.Log($"[CombatManager] Initialized. Army size: {TotalArmySize}");
        }

        #endregion

        #region Recruitment

        /// <summary>Recruit a unit if player can afford it.</summary>
        public bool RecruitUnit(UnitType type)
        {
            if (!UnitDefs.ContainsKey(type)) return false;
            var stats = UnitDefs[type];

            var rm = GameManager.Instance?.Resources;
            if (rm == null) return false;

            var cost = new Dictionary<ResourceType, float>
            {
                { ResourceType.Gold, stats.goldCost },
                { ResourceType.Food, stats.foodCost }
            };

            if (!rm.SpendResources(cost)) return false;

            _army[type]++;
            Debug.Log($"[CombatManager] Recruited {type}. Count: {_army[type]}");
            return true;
        }

        #endregion

        #region Combat Resolution

        /// <summary>Calculate total player army power.</summary>
        public float CalculatePlayerPower(float towerPower = 0f)
        {
            float power = 0f;
            foreach (var kvp in _army)
            {
                if (kvp.Value <= 0) continue;
                var stats = UnitDefs[kvp.Key];
                power += (stats.hp * stats.damage * 0.01f) * kvp.Value;
            }
            power += towerPower * 0.5f;
            power += _heroBonusPower;
            return power;
        }

        /// <summary>Generate enemy wave power for a given night.</summary>
        public float GenerateEnemyPower(int nightNumber, float difficultyMultiplier = 1f)
        {
            // Boss nights
            if (nightNumber % 10 == 0)
            {
                return nightNumber switch
                {
                    10 => 500f,
                    20 => 1200f,
                    30 => 3000f,
                    50 => 8000f,
                    100 => 100000f,
                    _ => nightNumber * 100f * difficultyMultiplier
                };
            }

            return nightNumber * 50f * difficultyMultiplier;
        }

        /// <summary>
        /// Resolve combat for a given night. Returns the battle result.
        /// Victory if: PlayerPower >= EnemyPower * 0.8
        /// Losses = (EnemyPower / PlayerPower) * totalUnits * 0.3
        /// </summary>
        public CombatResult ResolveCombat(int nightNumber, float towerPower = 0f)
        {
            float playerPower = CalculatePlayerPower(towerPower);
            float difficultyMult = GameManager.Instance?.Time?.GetCurrentNightDifficulty() ?? 1f;
            float enemyPower = GenerateEnemyPower(nightNumber, difficultyMult);

            bool victory = playerPower >= enemyPower * 0.8f;

            // Calculate losses
            int totalUnits = TotalArmySize;
            int unitsLost = 0;
            if (totalUnits > 0 && playerPower > 0)
            {
                float lossRatio = (enemyPower / playerPower) * 0.3f;
                unitsLost = Mathf.Clamp(Mathf.CeilToInt(totalUnits * lossRatio), 0, totalUnits);
            }

            // Apply losses (weakest units die first)
            ApplyLosses(unitsLost);

            // Calculate rewards
            float goldReward = victory ? nightNumber * 10f + 50f : nightNumber * 2f;
            if (nightNumber % 10 == 0 && victory) goldReward *= 5f; // Boss bonus

            // Apply rewards
            GameManager.Instance?.Resources?.AddResource(ResourceType.Gold, goldReward);

            var result = new CombatResult
            {
                victory = victory,
                nightNumber = nightNumber,
                enemiesDefeated = victory ? Mathf.CeilToInt(enemyPower / 50f) : Mathf.FloorToInt(playerPower / 50f),
                unitsLost = unitsLost,
                goldReward = goldReward,
                victoryMessage = victory ? "Victory! Your kingdom stands strong!" : "Defeat... Rebuild and try again."
            };

            OnCombatEnded?.Invoke(result);
            GameEvents.CombatEnded(victory, nightNumber);

            if (victory)
            {
                GameEvents.NightSurvived(nightNumber);
                if (nightNumber % 10 == 0)
                {
                    string bossName = GetBossName(nightNumber);
                    GameEvents.BossDefeated(bossName, nightNumber);
                }
            }

            if (!victory)
            {
                // Happiness penalty for defeat
                // PopulationManager will handle this via event subscription
            }

            Debug.Log($"[Combat] Night {nightNumber}: Player={playerPower:F0} vs Enemy={enemyPower:F0}. {(victory ? "WIN" : "LOSE")}. Lost {unitsLost} units. Gold: +{goldReward}");
            return result;
        }

        /// <summary>Remove units starting from weakest type.</summary>
        private void ApplyLosses(int totalLosses)
        {
            UnitType[] lossOrder = { UnitType.Militia, UnitType.Archer, UnitType.Knight, UnitType.Mage, UnitType.EliteGuard };
            int remaining = totalLosses;

            foreach (var type in lossOrder)
            {
                if (remaining <= 0) break;
                int available = _army[type];
                int lost = Mathf.Min(available, remaining);
                _army[type] -= lost;
                remaining -= lost;

                if (lost > 0)
                {
                    OnUnitLost?.Invoke(type, lost);
                    for (int i = 0; i < lost; i++)
                        GameEvents.UnitDied(type.ToString());
                }
            }
        }

        private string GetBossName(int nightNumber)
        {
            return nightNumber switch
            {
                10 => "Goblin King",
                20 => "Orc Warlord",
                30 => "Dragon",
                50 => "Demon Lord",
                100 => "The Dark King",
                _ => $"Boss (Night {nightNumber})"
            };
        }

        #endregion

        #region Hero Bonus

        public void SetHeroBonusPower(float bonus)
        {
            _heroBonusPower = bonus;
        }

        #endregion

        #region Serialization

        public ArmySaveData ToSaveData()
        {
            return new ArmySaveData
            {
                militia = GetUnitCount(UnitType.Militia),
                archer = GetUnitCount(UnitType.Archer),
                knight = GetUnitCount(UnitType.Knight),
                mage = GetUnitCount(UnitType.Mage),
                eliteGuard = GetUnitCount(UnitType.EliteGuard)
            };
        }

        #endregion
    }
}
