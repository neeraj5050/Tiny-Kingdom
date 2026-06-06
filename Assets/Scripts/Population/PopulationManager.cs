using System;
using System.Collections.Generic;
using UnityEngine;

namespace TinyKingdom.Core
{
    /// <summary>Worker roles that villagers can be assigned to.</summary>
    public enum WorkerRole { Farmer, Lumberjack, Miner, Soldier, Idle }

    /// <summary>
    /// Manages population count, worker assignments, and the happiness system.
    /// Population grows when food is positive and under cap.
    /// Happiness affects all production via ProductionModifiers.
    /// </summary>
    public class PopulationManager : MonoBehaviour
    {
        #region State

        private int _totalPopulation = 5;
        private int _populationCap = 10;
        private float _happiness = 70f;
        private Dictionary<WorkerRole, int> _assignedWorkers = new();
        private float _lowHappinessTimer = 0f;

        public int TotalPopulation => _totalPopulation;
        public int PopulationCap => _populationCap;
        public float Happiness => _happiness;
        public int IdleWorkers => GetWorkerCount(WorkerRole.Idle);

        #endregion

        #region Events

        public event Action<int> OnPopulationChanged;
        public event Action<float> OnHappinessChanged;
        public event Action OnVillagersLeaving;

        #endregion

        #region Initialization

        public void Initialize(GameSaveData saveData)
        {
            foreach (WorkerRole role in Enum.GetValues(typeof(WorkerRole)))
            {
                _assignedWorkers[role] = 0;
            }

            if (saveData?.population != null)
            {
                _totalPopulation = saveData.population.total;
                _populationCap = saveData.population.cap;
                _happiness = saveData.population.happiness;

                if (saveData.population.workers != null)
                {
                    _assignedWorkers[WorkerRole.Farmer] = saveData.population.workers.farmer;
                    _assignedWorkers[WorkerRole.Lumberjack] = saveData.population.workers.lumberjack;
                    _assignedWorkers[WorkerRole.Miner] = saveData.population.workers.miner;
                    _assignedWorkers[WorkerRole.Soldier] = saveData.population.workers.soldier;
                    _assignedWorkers[WorkerRole.Idle] = saveData.population.workers.idle;
                }
            }
            else
            {
                _assignedWorkers[WorkerRole.Idle] = _totalPopulation;
            }

            Debug.Log($"[PopulationManager] Initialized. Pop: {_totalPopulation}/{_populationCap}, Happy: {_happiness}");
        }

        #endregion

        #region Worker Assignment

        public int GetWorkerCount(WorkerRole role)
        {
            return _assignedWorkers.ContainsKey(role) ? _assignedWorkers[role] : 0;
        }

        public bool AssignWorker(WorkerRole role)
        {
            if (role == WorkerRole.Idle) return false;
            if (GetWorkerCount(WorkerRole.Idle) <= 0) return false;

            _assignedWorkers[WorkerRole.Idle]--;
            _assignedWorkers[role]++;
            return true;
        }

        public bool UnassignWorker(WorkerRole role)
        {
            if (role == WorkerRole.Idle) return false;
            if (GetWorkerCount(role) <= 0) return false;

            _assignedWorkers[role]--;
            _assignedWorkers[WorkerRole.Idle]++;
            return true;
        }

        #endregion

        #region Population Growth

        /// <summary>Called every tick. Grows population if food > 0 and under cap.</summary>
        public void Tick(float deltaTime)
        {
            // Population growth: 1 new villager every 2 minutes if conditions met
            var rm = GameManager.Instance?.Resources;
            if (rm != null && _totalPopulation < _populationCap && rm.GetResource(ResourceType.Food) > 10f)
            {
                // Slow growth check (simplified — accumulate over ticks)
                // In full game, use a timer. For now, small random chance per tick.
                if (UnityEngine.Random.value < 0.008f * deltaTime) // ~1 per 2 min
                {
                    _totalPopulation++;
                    _assignedWorkers[WorkerRole.Idle]++;
                    OnPopulationChanged?.Invoke(_totalPopulation);
                    GameEvents.PopulationChanged(_totalPopulation);
                }
            }

            // Happiness decay/recovery
            UpdateHappiness(deltaTime);
        }

        #endregion

        #region Happiness System

        private void UpdateHappiness(float deltaTime)
        {
            var rm = GameManager.Instance?.Resources;
            if (rm == null) return;

            float targetHappiness = 50f; // Base

            // Food surplus boosts happiness
            float food = rm.GetResource(ResourceType.Food);
            if (food > 100f) targetHappiness += 15f;
            else if (food > 50f) targetHappiness += 5f;
            else if (food < 10f) targetHappiness -= 20f;

            // Housing ratio
            float housingRatio = _populationCap > 0 ? (float)_totalPopulation / _populationCap : 1f;
            if (housingRatio < 0.8f) targetHappiness += 10f; // Good housing
            else if (housingRatio > 0.95f) targetHappiness -= 10f; // Overcrowded

            // Idle workers are unhappy
            float idleRatio = _totalPopulation > 0 ? (float)GetWorkerCount(WorkerRole.Idle) / _totalPopulation : 0f;
            if (idleRatio > 0.5f) targetHappiness -= 10f;

            // Lerp happiness toward target
            _happiness = Mathf.Lerp(_happiness, targetHappiness, deltaTime * 0.05f);
            _happiness = Mathf.Clamp(_happiness, 0f, 100f);

            OnHappinessChanged?.Invoke(_happiness);
            GameEvents.HappinessChanged(_happiness);

            // Villagers flee if happiness stays below 10 for 5+ minutes
            if (_happiness < 10f)
            {
                _lowHappinessTimer += deltaTime;
                if (_lowHappinessTimer >= 300f && _totalPopulation > 1) // 5 minutes
                {
                    _totalPopulation--;
                    if (_assignedWorkers[WorkerRole.Idle] > 0)
                        _assignedWorkers[WorkerRole.Idle]--;
                    _lowHappinessTimer = 240f; // Next flee in 1 minute
                    OnVillagersLeaving?.Invoke();
                    GameEvents.VillagersLeaving();
                }
            }
            else
            {
                _lowHappinessTimer = 0f;
            }
        }

        /// <summary>Apply a temporary happiness change (e.g., from combat defeat).</summary>
        public void ModifyHappiness(float amount)
        {
            _happiness = Mathf.Clamp(_happiness + amount, 0f, 100f);
            OnHappinessChanged?.Invoke(_happiness);
            GameEvents.HappinessChanged(_happiness);
        }

        /// <summary>Get the production multiplier based on current happiness.</summary>
        public float GetHappinessMultiplier()
        {
            if (_happiness >= 80f) return 1.20f;
            if (_happiness >= 50f) return 1.00f;
            if (_happiness >= 20f) return 0.70f;
            return 0.40f;
        }

        /// <summary>Human-readable happiness status.</summary>
        public string GetStatusText()
        {
            if (_happiness >= 80f) return "Thriving! Your people are overjoyed.";
            if (_happiness >= 60f) return "Content. Life is good in the kingdom.";
            if (_happiness >= 40f) return "Uneasy. Your people have concerns.";
            if (_happiness >= 20f) return "Unhappy. Production is suffering.";
            return "Miserable! Villagers are fleeing!";
        }

        #endregion

        #region Serialization

        public PopulationSaveData ToSaveData()
        {
            return new PopulationSaveData
            {
                total = _totalPopulation,
                cap = _populationCap,
                happiness = _happiness,
                workers = new WorkersSaveData
                {
                    farmer = GetWorkerCount(WorkerRole.Farmer),
                    lumberjack = GetWorkerCount(WorkerRole.Lumberjack),
                    miner = GetWorkerCount(WorkerRole.Miner),
                    soldier = GetWorkerCount(WorkerRole.Soldier),
                    idle = GetWorkerCount(WorkerRole.Idle)
                }
            };
        }

        #endregion

        #region Public API

        public void SetPopulationCap(int cap) => _populationCap = cap;
        public void AddPopulationCap(int amount) => _populationCap += amount;

        #endregion
    }
}
