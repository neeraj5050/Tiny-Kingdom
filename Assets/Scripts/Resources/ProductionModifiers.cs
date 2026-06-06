using System.Collections.Generic;
using UnityEngine;

namespace TinyKingdom.Core
{
    /// <summary>
    /// Manages all production modifier sources: happiness, research, weather, events.
    /// Acts as a central registry that ResourceManager queries for final multipliers.
    /// </summary>
    public class ProductionModifiers : MonoBehaviour
    {
        #region Modifier Sources

        /// <summary>Happiness-based production multiplier (0.4x to 1.2x).</summary>
        private float _happinessModifier = 1.0f;

        /// <summary>Per-resource modifiers from research tree.</summary>
        private Dictionary<ResourceType, float> _researchModifiers = new();

        /// <summary>Per-resource modifiers from weather.</summary>
        private Dictionary<ResourceType, float> _weatherModifiers = new();

        /// <summary>Per-resource modifiers from random events.</summary>
        private Dictionary<ResourceType, float> _eventModifiers = new();

        /// <summary>Per-resource modifiers from territory bonuses.</summary>
        private Dictionary<ResourceType, float> _territoryModifiers = new();

        #endregion

        #region Initialization

        private void Awake()
        {
            foreach (ResourceType type in System.Enum.GetValues(typeof(ResourceType)))
            {
                _researchModifiers[type] = 1.0f;
                _weatherModifiers[type] = 1.0f;
                _eventModifiers[type] = 1.0f;
                _territoryModifiers[type] = 1.0f;
            }
        }

        private void OnEnable()
        {
            // Subscribe to happiness changes
            GameEvents.OnHappinessChanged += OnHappinessChanged;
            GameEvents.OnWeatherChanged += OnWeatherChanged;
            GameEvents.OnResearchCompleted += OnResearchCompleted;
            GameEvents.OnRegionUnlocked += OnRegionUnlocked;
        }

        private void OnDisable()
        {
            GameEvents.OnHappinessChanged -= OnHappinessChanged;
            GameEvents.OnWeatherChanged -= OnWeatherChanged;
            GameEvents.OnResearchCompleted -= OnResearchCompleted;
            GameEvents.OnRegionUnlocked -= OnRegionUnlocked;
        }

        #endregion

        #region Combined Modifier

        /// <summary>
        /// Returns the combined production multiplier for a resource type.
        /// Multiplies all modifier sources together.
        /// </summary>
        public float GetCombinedModifier(ResourceType type)
        {
            float research = _researchModifiers.ContainsKey(type) ? _researchModifiers[type] : 1f;
            float weather = _weatherModifiers.ContainsKey(type) ? _weatherModifiers[type] : 1f;
            float events = _eventModifiers.ContainsKey(type) ? _eventModifiers[type] : 1f;
            float territory = _territoryModifiers.ContainsKey(type) ? _territoryModifiers[type] : 1f;

            return _happinessModifier * research * weather * events * territory;
        }

        #endregion

        #region Happiness

        /// <summary>
        /// Updates the happiness modifier based on the happiness formula.
        /// ≥80 = 1.20x, ≥50 = 1.0x, &lt;50 = 0.70x, &lt;20 = 0.40x
        /// </summary>
        private void OnHappinessChanged(float happiness)
        {
            if (happiness >= 80f)
                _happinessModifier = 1.20f;
            else if (happiness >= 50f)
                _happinessModifier = 1.00f;
            else if (happiness >= 20f)
                _happinessModifier = 0.70f;
            else
                _happinessModifier = 0.40f;

            ApplyToResourceManager();
        }

        #endregion

        #region Weather

        /// <summary>
        /// Applies weather-based modifiers per the weather system spec.
        /// </summary>
        private void OnWeatherChanged(string previous, string current)
        {
            // Reset
            foreach (ResourceType type in System.Enum.GetValues(typeof(ResourceType)))
            {
                _weatherModifiers[type] = 1.0f;
            }

            switch (current.ToLower())
            {
                case "sunny":
                    _weatherModifiers[ResourceType.Food] = 1.10f;
                    break;
                case "rain":
                    _weatherModifiers[ResourceType.Food] = 1.30f;
                    _weatherModifiers[ResourceType.Wood] = 0.80f;
                    _weatherModifiers[ResourceType.Stone] = 0.90f;
                    break;
                case "storm":
                    _weatherModifiers[ResourceType.Food] = 1.50f;
                    _weatherModifiers[ResourceType.Wood] = 0.50f;
                    _weatherModifiers[ResourceType.Stone] = 0.70f;
                    break;
                case "fog":
                    // No production effect
                    break;
                case "snow":
                    _weatherModifiers[ResourceType.Food] = 0.80f;
                    _weatherModifiers[ResourceType.Stone] = 0.80f;
                    break;
                case "heatwave":
                    _weatherModifiers[ResourceType.Food] = 0.70f;
                    _weatherModifiers[ResourceType.Wood] = 1.20f;
                    _weatherModifiers[ResourceType.Stone] = 1.20f;
                    break;
                // cloudy = all 1.0, no changes needed
            }

            ApplyToResourceManager();
        }

        #endregion

        #region Research

        private void OnResearchCompleted(string nodeId)
        {
            // Apply research bonuses based on node ID
            switch (nodeId)
            {
                case "basic_farming":
                    _researchModifiers[ResourceType.Food] += 0.10f;
                    break;
                case "advanced_farming":
                    _researchModifiers[ResourceType.Food] += 0.15f; // +25% total
                    break;
                case "taxation":
                    _researchModifiers[ResourceType.Gold] += 0.25f;
                    break;
                case "trade_routes":
                    _researchModifiers[ResourceType.Gold] += 0.10f;
                    break;
                case "kingdom_treasury":
                    _researchModifiers[ResourceType.Gold] += 0.40f;
                    break;
            }

            ApplyToResourceManager();
        }

        #endregion

        #region Territory

        private void OnRegionUnlocked(string regionId)
        {
            switch (regionId)
            {
                case "forest_glade":
                    _territoryModifiers[ResourceType.Wood] += 0.30f;
                    break;
                case "iron_mine":
                    _territoryModifiers[ResourceType.Stone] += 0.40f;
                    break;
                case "river_crossing":
                    _territoryModifiers[ResourceType.Food] += 0.30f;
                    _territoryModifiers[ResourceType.Gold] += 0.20f;
                    break;
                case "mountain_pass":
                    _territoryModifiers[ResourceType.Stone] += 0.50f;
                    break;
            }

            ApplyToResourceManager();
        }

        #endregion

        #region Event Modifiers (set externally by RandomEventManager)

        /// <summary>Set a temporary event modifier for a resource.</summary>
        public void SetEventModifier(ResourceType type, float modifier)
        {
            _eventModifiers[type] = modifier;
            ApplyToResourceManager();
        }

        /// <summary>Reset all event modifiers to 1.0.</summary>
        public void ClearEventModifiers()
        {
            foreach (ResourceType type in System.Enum.GetValues(typeof(ResourceType)))
            {
                _eventModifiers[type] = 1.0f;
            }
            ApplyToResourceManager();
        }

        #endregion

        #region Apply

        /// <summary>
        /// Pushes the combined modifiers to the ResourceManager.
        /// </summary>
        private void ApplyToResourceManager()
        {
            var rm = GameManager.Instance?.Resources;
            if (rm == null) return;

            rm.SetHappinessMultiplier(_happinessModifier);

            foreach (ResourceType type in System.Enum.GetValues(typeof(ResourceType)))
            {
                float combined = GetCombinedModifier(type) / _happinessModifier;
                // Divide out happiness since ResourceManager applies it separately
                rm.SetBonusMultiplier(type, combined);
            }
        }

        #endregion
    }
}
