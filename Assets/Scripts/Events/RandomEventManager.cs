using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace TinyKingdom.Core
{
    /// <summary>Random event category.</summary>
    public enum EventCategory { Positive, Negative, Special, Warning }

    /// <summary>
    /// Definition of a random event.
    /// </summary>
    [Serializable]
    public class RandomEventData
    {
        public string id;
        public string eventName;
        public string description;
        public EventCategory category;
        public float durationSeconds;
        public float cooldownSeconds;

        // Effects
        public Dictionary<ResourceType, float> productionModifiers; // Multipliers during event
        public Dictionary<ResourceType, float> flatResourceChanges; // Immediate adds/subtracts
        public float happinessChange;

        // Player choices (optional)
        public string choiceAText;
        public string choiceBText;

        public RandomEventData()
        {
            productionModifiers = new Dictionary<ResourceType, float>();
            flatResourceChanges = new Dictionary<ResourceType, float>();
        }
    }

    /// <summary>
    /// Triggers random events every 8-20 minutes.
    /// Only 1 active event at a time. Events have individual cooldowns.
    /// Weighted: Positive 40%, Negative 35%, Special 15%, Warning 10%.
    /// </summary>
    public class RandomEventManager : MonoBehaviour
    {
        #region State

        private Dictionary<string, RandomEventData> _allEvents = new();
        private Dictionary<string, float> _cooldowns = new(); // eventId -> seconds remaining
        private RandomEventData _activeEvent;
        private float _nextEventTimer;
        private bool _isActive = false;

        public RandomEventData ActiveEvent => _activeEvent;
        public bool HasActiveEvent => _activeEvent != null;

        #endregion

        #region Events

        public event Action<RandomEventData> OnEventTriggered;
        public event Action<RandomEventData> OnEventEnded;

        #endregion

        #region Initialization

        public void Initialize()
        {
            DefineEvents();
            _nextEventTimer = Random.Range(480f, 1200f); // 8-20 min
            Debug.Log("[RandomEventManager] Initialized.");
        }

        private void DefineEvents()
        {
            _allEvents.Clear();

            // === POSITIVE (40% weight) ===
            _allEvents["merchant_caravan"] = new RandomEventData
            {
                id = "merchant_caravan", eventName = "Merchant Caravan",
                description = "Traveling merchants offer resources at half price!",
                category = EventCategory.Positive, durationSeconds = 120f, cooldownSeconds = 600f,
                flatResourceChanges = new() { { ResourceType.Wood, 200f }, { ResourceType.Stone, 100f }, { ResourceType.Food, 150f } }
            };

            _allEvents["harvest_festival"] = new RandomEventData
            {
                id = "harvest_festival", eventName = "Harvest Festival",
                description = "+30 happiness and +50% food for 10 minutes!",
                category = EventCategory.Positive, durationSeconds = 600f, cooldownSeconds = 1200f,
                productionModifiers = new() { { ResourceType.Food, 1.5f } },
                happinessChange = 30f
            };

            _allEvents["ancient_chest"] = new RandomEventData
            {
                id = "ancient_chest", eventName = "Ancient Chest Found",
                description = "Workers discovered a buried treasure!",
                category = EventCategory.Positive, durationSeconds = 0f, cooldownSeconds = 900f,
                flatResourceChanges = new() { { ResourceType.Gold, 300f }, { ResourceType.Gems, 3f } }
            };

            _allEvents["lost_adventurer"] = new RandomEventData
            {
                id = "lost_adventurer", eventName = "Lost Adventurer",
                description = "A wandering warrior offers to join your cause.",
                category = EventCategory.Positive, durationSeconds = 0f, cooldownSeconds = 1800f
            };

            // === NEGATIVE (35% weight) ===
            _allEvents["goblin_scout"] = new RandomEventData
            {
                id = "goblin_scout", eventName = "Goblin Scout",
                description = "A goblin scout was spotted! Mini-raid incoming in 5 minutes!",
                category = EventCategory.Negative, durationSeconds = 300f, cooldownSeconds = 600f,
                happinessChange = -5f
            };

            _allEvents["wildfire"] = new RandomEventData
            {
                id = "wildfire", eventName = "Wildfire!",
                description = "A fire damages the lumber camp! Wood production -50% for 20 minutes.",
                category = EventCategory.Negative, durationSeconds = 1200f, cooldownSeconds = 1800f,
                productionModifiers = new() { { ResourceType.Wood, 0.5f } }
            };

            _allEvents["drought"] = new RandomEventData
            {
                id = "drought", eventName = "Drought",
                description = "Crops are withering! All farms -40% for 15 minutes.",
                category = EventCategory.Negative, durationSeconds = 900f, cooldownSeconds = 1200f,
                productionModifiers = new() { { ResourceType.Food, 0.6f } }
            };

            _allEvents["tax_rebellion"] = new RandomEventData
            {
                id = "tax_rebellion", eventName = "Tax Rebellion!",
                description = "Villagers refuse to pay taxes! Happiness -20, no gold for 10 min.",
                category = EventCategory.Negative, durationSeconds = 600f, cooldownSeconds = 1500f,
                productionModifiers = new() { { ResourceType.Gold, 0f } },
                happinessChange = -20f
            };

            // === SPECIAL (15% weight) ===
            _allEvents["black_market"] = new RandomEventData
            {
                id = "black_market", eventName = "Black Market",
                description = "A shady trader appears with rare items for gems...",
                category = EventCategory.Special, durationSeconds = 120f, cooldownSeconds = 2400f
            };

            // === WARNING (10% weight) ===
            _allEvents["dragon_sighting"] = new RandomEventData
            {
                id = "dragon_sighting", eventName = "Dragon Sighting!",
                description = "A dragon was seen flying overhead. Tonight will be dangerous...",
                category = EventCategory.Warning, durationSeconds = 0f, cooldownSeconds = 3600f,
                happinessChange = -10f
            };

            _allEvents["solar_eclipse"] = new RandomEventData
            {
                id = "solar_eclipse", eventName = "Solar Eclipse",
                description = "Monsters are stronger tonight, but drop double rewards.",
                category = EventCategory.Warning, durationSeconds = 0f, cooldownSeconds = 3600f
            };
        }

        #endregion

        #region Update Loop

        public void Tick(float deltaTime)
        {
            // Update cooldowns
            var keys = new List<string>(_cooldowns.Keys);
            foreach (string key in keys)
            {
                _cooldowns[key] -= deltaTime;
                if (_cooldowns[key] <= 0) _cooldowns.Remove(key);
            }

            // Check for next event
            if (!HasActiveEvent)
            {
                _nextEventTimer -= deltaTime;
                if (_nextEventTimer <= 0)
                {
                    TriggerRandomEvent();
                    _nextEventTimer = Random.Range(480f, 1200f);
                }
            }
        }

        #endregion

        #region Event Triggering

        private void TriggerRandomEvent()
        {
            var available = GetAvailableEvents();
            if (available.Count == 0) return;

            // Weighted selection
            var selected = WeightedSelect(available);
            if (selected == null) return;

            _activeEvent = selected;
            _cooldowns[selected.id] = selected.cooldownSeconds;

            // Apply immediate effects
            ApplyEventEffects(selected);

            OnEventTriggered?.Invoke(selected);
            GameEvents.RandomEventTriggered(selected.id);

            Debug.Log($"[RandomEvent] {selected.eventName}: {selected.description}");

            // Schedule end if event has duration
            if (selected.durationSeconds > 0)
            {
                StartCoroutine(EventDurationCoroutine(selected));
            }
            else
            {
                _activeEvent = null;
            }
        }

        private IEnumerator EventDurationCoroutine(RandomEventData eventData)
        {
            yield return new WaitForSeconds(eventData.durationSeconds);

            // Remove production modifiers
            var modifiers = GameManager.Instance?.GetComponent<ProductionModifiers>();
            if (modifiers != null)
            {
                modifiers.ClearEventModifiers();
            }

            _activeEvent = null;
            OnEventEnded?.Invoke(eventData);
            Debug.Log($"[RandomEvent] {eventData.eventName} ended.");
        }

        private void ApplyEventEffects(RandomEventData eventData)
        {
            var rm = GameManager.Instance?.Resources;

            // Flat resource changes
            if (rm != null)
            {
                foreach (var kvp in eventData.flatResourceChanges)
                {
                    if (kvp.Value > 0) rm.AddResource(kvp.Key, kvp.Value);
                    else rm.SpendResource(kvp.Key, -kvp.Value);
                }
            }

            // Production modifiers
            if (eventData.productionModifiers.Count > 0)
            {
                var modifiers = GameManager.Instance?.GetComponent<ProductionModifiers>();
                if (modifiers != null)
                {
                    foreach (var kvp in eventData.productionModifiers)
                    {
                        modifiers.SetEventModifier(kvp.Key, kvp.Value);
                    }
                }
            }

            // Happiness
            if (eventData.happinessChange != 0)
            {
                // Will be connected to PopulationManager
                GameEvents.HappinessChanged(eventData.happinessChange);
            }
        }

        #endregion

        #region Selection

        private List<RandomEventData> GetAvailableEvents()
        {
            var available = new List<RandomEventData>();
            foreach (var evt in _allEvents.Values)
            {
                if (!_cooldowns.ContainsKey(evt.id))
                    available.Add(evt);
            }
            return available;
        }

        private RandomEventData WeightedSelect(List<RandomEventData> events)
        {
            // Weight by category
            float totalWeight = 0f;
            var weights = new List<float>();

            foreach (var evt in events)
            {
                float w = evt.category switch
                {
                    EventCategory.Positive => 40f,
                    EventCategory.Negative => 35f,
                    EventCategory.Special => 15f,
                    EventCategory.Warning => 10f,
                    _ => 25f
                };
                weights.Add(w);
                totalWeight += w;
            }

            float roll = Random.Range(0f, totalWeight);
            float cumulative = 0f;

            for (int i = 0; i < events.Count; i++)
            {
                cumulative += weights[i];
                if (roll <= cumulative) return events[i];
            }

            return events[events.Count - 1];
        }

        #endregion
    }
}
