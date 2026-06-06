using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

namespace TinyKingdom.Core
{
    /// <summary>
    /// Main HUD controller for the game screen.
    /// Displays resource counts, production rates, day/night indicator, and bottom nav.
    /// All text uses TextMeshPro for crisp mobile rendering.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        #region Resource Display

        [Header("Resource Displays")]
        [SerializeField] private TextMeshProUGUI _woodText;
        [SerializeField] private TextMeshProUGUI _stoneText;
        [SerializeField] private TextMeshProUGUI _foodText;
        [SerializeField] private TextMeshProUGUI _goldText;
        [SerializeField] private TextMeshProUGUI _gemText;

        [Header("Production Rate Displays")]
        [SerializeField] private TextMeshProUGUI _woodRateText;
        [SerializeField] private TextMeshProUGUI _stoneRateText;
        [SerializeField] private TextMeshProUGUI _foodRateText;
        [SerializeField] private TextMeshProUGUI _goldRateText;

        [Header("Resource Icons (for flash effects)")]
        [SerializeField] private Image _woodIcon;
        [SerializeField] private Image _stoneIcon;
        [SerializeField] private Image _foodIcon;
        [SerializeField] private Image _goldIcon;
        [SerializeField] private Image _gemIcon;

        #endregion

        #region Day/Night Display

        [Header("Day/Night Indicator")]
        [SerializeField] private TextMeshProUGUI _dayNightText;
        [SerializeField] private TextMeshProUGUI _timerText;
        [SerializeField] private Image _dayNightIcon;
        [SerializeField] private Sprite _sunSprite;
        [SerializeField] private Sprite _moonSprite;

        [Header("Night Warning")]
        [SerializeField] private GameObject _nightWarningPanel;
        [SerializeField] private TextMeshProUGUI _nightWarningText;

        #endregion

        #region Bottom Nav

        [Header("Bottom Navigation")]
        [SerializeField] private Button _buildButton;
        [SerializeField] private Button _armyButton;
        [SerializeField] private Button _researchButton;
        [SerializeField] private Button _heroesButton;
        [SerializeField] private Button _mapButton;
        [SerializeField] private Button _shopButton;

        [Header("Notification Badges")]
        [SerializeField] private GameObject _buildBadge;
        [SerializeField] private GameObject _armyBadge;
        [SerializeField] private GameObject _researchBadge;
        [SerializeField] private GameObject _heroesBadge;

        #endregion

        #region Building Info Panel

        [Header("Building Info Panel")]
        [SerializeField] private GameObject _buildingInfoPanel;
        [SerializeField] private TextMeshProUGUI _buildingNameText;
        [SerializeField] private TextMeshProUGUI _buildingLevelText;
        [SerializeField] private TextMeshProUGUI _buildingProductionText;
        [SerializeField] private TextMeshProUGUI _upgradeCostText;
        [SerializeField] private Button _upgradeButton;
        [SerializeField] private TextMeshProUGUI _upgradeButtonText;
        [SerializeField] private Button _closePanelButton;
        [SerializeField] private Slider _constructionProgressBar;

        #endregion

        #region Population Display

        [Header("Population")]
        [SerializeField] private TextMeshProUGUI _populationText;
        [SerializeField] private TextMeshProUGUI _happinessText;
        [SerializeField] private Image _happinessIcon;

        #endregion

        #region State

        private Building _selectedBuilding;
        private Dictionary<ResourceType, TextMeshProUGUI> _resourceTexts = new();
        private Dictionary<ResourceType, TextMeshProUGUI> _rateTexts = new();

        #endregion

        #region Unity Lifecycle

        private void Start()
        {
            // Map resource types to text components
            if (_woodText != null) _resourceTexts[ResourceType.Wood] = _woodText;
            if (_stoneText != null) _resourceTexts[ResourceType.Stone] = _stoneText;
            if (_foodText != null) _resourceTexts[ResourceType.Food] = _foodText;
            if (_goldText != null) _resourceTexts[ResourceType.Gold] = _goldText;
            if (_gemText != null) _resourceTexts[ResourceType.Gems] = _gemText;

            if (_woodRateText != null) _rateTexts[ResourceType.Wood] = _woodRateText;
            if (_stoneRateText != null) _rateTexts[ResourceType.Stone] = _stoneRateText;
            if (_foodRateText != null) _rateTexts[ResourceType.Food] = _foodRateText;
            if (_goldRateText != null) _rateTexts[ResourceType.Gold] = _goldRateText;

            // Subscribe to events
            GameEvents.OnResourceChanged += OnResourceChanged;
            GameEvents.OnBuildingTapped += OnBuildingTapped;
            GameEvents.OnHappinessChanged += OnHappinessUpdated;
            GameEvents.OnPopulationChanged += OnPopulationUpdated;

            // Hide panels initially
            if (_buildingInfoPanel != null) _buildingInfoPanel.SetActive(false);
            if (_nightWarningPanel != null) _nightWarningPanel.SetActive(false);

            // Setup button listeners
            SetupButtons();

            // Initial refresh
            RefreshAllResources();
        }

        private void Update()
        {
            UpdateTimeDisplay();
            UpdateConstructionProgress();
        }

        private void OnDestroy()
        {
            GameEvents.OnResourceChanged -= OnResourceChanged;
            GameEvents.OnBuildingTapped -= OnBuildingTapped;
            GameEvents.OnHappinessChanged -= OnHappinessUpdated;
            GameEvents.OnPopulationChanged -= OnPopulationUpdated;
        }

        #endregion

        #region Resource Display

        private void OnResourceChanged(ResourceType type, float amount)
        {
            UpdateResourceDisplay(type, amount);
        }

        private void UpdateResourceDisplay(ResourceType type, float amount)
        {
            if (_resourceTexts.ContainsKey(type) && _resourceTexts[type] != null)
            {
                _resourceTexts[type].text = FormatNumber(amount);

                // Change color if near cap
                var rm = GameManager.Instance?.Resources;
                if (rm != null)
                {
                    float cap = rm.GetStorageCap(type);
                    float ratio = cap > 0 ? amount / cap : 0f;

                    if (ratio >= 0.95f)
                        _resourceTexts[type].color = Color.red;
                    else if (ratio >= 0.8f)
                        _resourceTexts[type].color = new Color(1f, 0.6f, 0f); // Orange
                    else
                        _resourceTexts[type].color = Color.white;
                }
            }

            // Update production rate
            if (_rateTexts.ContainsKey(type) && _rateTexts[type] != null)
            {
                var rm = GameManager.Instance?.Resources;
                if (rm != null)
                {
                    float rate = rm.GetEffectiveProductionRate(type);
                    _rateTexts[type].text = rate > 0 ? $"+{rate:F0}/min" : "";
                }
            }
        }

        private void RefreshAllResources()
        {
            var rm = GameManager.Instance?.Resources;
            if (rm == null) return;

            foreach (ResourceType type in System.Enum.GetValues(typeof(ResourceType)))
            {
                UpdateResourceDisplay(type, rm.GetResource(type));
            }
        }

        #endregion

        #region Time Display

        private void UpdateTimeDisplay()
        {
            var tm = GameManager.Instance?.Time;
            if (tm == null) return;

            if (_dayNightText != null)
            {
                _dayNightText.text = tm.IsDay ? $"Day {tm.CurrentDay}" : $"Night {tm.CurrentDay}";
            }

            if (_timerText != null)
            {
                int remaining = Mathf.CeilToInt(tm.TimeRemainingInPhase);
                _timerText.text = $"{remaining / 60}:{remaining % 60:D2}";
            }

            if (_dayNightIcon != null)
            {
                _dayNightIcon.sprite = tm.IsDay ? _sunSprite : _moonSprite;
            }

            // Night warning (30 seconds before night)
            if (_nightWarningPanel != null && tm.IsDay)
            {
                bool showWarning = tm.TimeRemainingInPhase <= 30f;
                _nightWarningPanel.SetActive(showWarning);
                if (showWarning && _nightWarningText != null)
                {
                    _nightWarningText.text = $"Night in {Mathf.CeilToInt(tm.TimeRemainingInPhase)}s!";
                }
            }
            else if (_nightWarningPanel != null)
            {
                _nightWarningPanel.SetActive(false);
            }
        }

        #endregion

        #region Building Info Panel

        private void OnBuildingTapped(object buildingObj)
        {
            if (buildingObj is Building building)
            {
                ShowBuildingInfo(building);
            }
        }

        public void ShowBuildingInfo(Building building)
        {
            _selectedBuilding = building;

            if (_buildingInfoPanel != null) _buildingInfoPanel.SetActive(true);
            if (_buildingNameText != null) _buildingNameText.text = building.BuildingName;
            if (_buildingLevelText != null) _buildingLevelText.text = $"Level {building.Level}/{building.MaxLevel}";
            if (_buildingProductionText != null) _buildingProductionText.text = building.GetProductionDescription();

            // Upgrade cost
            if (!building.IsMaxLevel)
            {
                var cost = building.GetUpgradeCost(building.Level + 1);
                if (_upgradeCostText != null)
                {
                    var parts = new List<string>();
                    foreach (var kvp in cost) parts.Add($"{FormatNumber(kvp.Value)} {kvp.Key}");
                    _upgradeCostText.text = string.Join(", ", parts);
                }

                if (_upgradeButton != null)
                {
                    bool canAfford = building.CheckCanUpgrade();
                    _upgradeButton.interactable = canAfford;
                    if (_upgradeButtonText != null)
                    {
                        _upgradeButtonText.text = building.IsConstructing ? "Building..." : "Upgrade";
                        _upgradeButtonText.color = canAfford ? Color.white : Color.gray;
                    }
                }
            }
            else
            {
                if (_upgradeCostText != null) _upgradeCostText.text = "Max Level";
                if (_upgradeButton != null) _upgradeButton.interactable = false;
                if (_upgradeButtonText != null) _upgradeButtonText.text = "MAX";
            }

            // Construction progress
            if (_constructionProgressBar != null)
            {
                _constructionProgressBar.gameObject.SetActive(building.IsConstructing);
                _constructionProgressBar.value = building.ConstructionProgress;
            }
        }

        private void UpdateConstructionProgress()
        {
            if (_selectedBuilding != null && _selectedBuilding.IsConstructing && _constructionProgressBar != null)
            {
                _constructionProgressBar.value = _selectedBuilding.ConstructionProgress;
            }
        }

        public void OnUpgradeButtonPressed()
        {
            if (_selectedBuilding != null && _selectedBuilding.StartUpgrade())
            {
                ShowBuildingInfo(_selectedBuilding); // Refresh panel
            }
        }

        public void OnCloseBuildingPanel()
        {
            if (_buildingInfoPanel != null) _buildingInfoPanel.SetActive(false);
            _selectedBuilding = null;
        }

        #endregion

        #region Population Display

        private void OnPopulationUpdated(int pop)
        {
            if (_populationText != null)
            {
                // var pm = GameManager.Instance?.Population; // Will be available when PopulationManager is integrated
                _populationText.text = $"Pop: {pop}";
            }
        }

        private void OnHappinessUpdated(float happiness)
        {
            if (_happinessText != null)
            {
                _happinessText.text = $"{happiness:F0}%";

                if (happiness >= 80f) _happinessText.color = Color.green;
                else if (happiness >= 50f) _happinessText.color = Color.white;
                else if (happiness >= 20f) _happinessText.color = new Color(1f, 0.6f, 0f);
                else _happinessText.color = Color.red;
            }
        }

        #endregion

        #region Bottom Nav

        private void SetupButtons()
        {
            _buildButton?.onClick.AddListener(() => GameEvents.ShowPanel("Build"));
            _armyButton?.onClick.AddListener(() => GameEvents.ShowPanel("Army"));
            _researchButton?.onClick.AddListener(() => GameEvents.ShowPanel("Research"));
            _heroesButton?.onClick.AddListener(() => GameEvents.ShowPanel("Heroes"));
            _mapButton?.onClick.AddListener(() => GameEvents.ShowPanel("Map"));
            _shopButton?.onClick.AddListener(() => GameEvents.ShowPanel("Shop"));
            _upgradeButton?.onClick.AddListener(OnUpgradeButtonPressed);
            _closePanelButton?.onClick.AddListener(OnCloseBuildingPanel);
        }

        /// <summary>Show or hide a notification badge on a nav tab.</summary>
        public void SetBadge(string tab, bool show)
        {
            switch (tab.ToLower())
            {
                case "build": if (_buildBadge != null) _buildBadge.SetActive(show); break;
                case "army": if (_armyBadge != null) _armyBadge.SetActive(show); break;
                case "research": if (_researchBadge != null) _researchBadge.SetActive(show); break;
                case "heroes": if (_heroesBadge != null) _heroesBadge.SetActive(show); break;
            }
        }

        #endregion

        #region Utility

        /// <summary>Format large numbers with K/M suffixes for mobile readability.</summary>
        private string FormatNumber(float value)
        {
            if (value >= 1_000_000f) return $"{value / 1_000_000f:F1}M";
            if (value >= 10_000f) return $"{value / 1_000f:F1}K";
            if (value >= 1_000f) return $"{value / 1_000f:F1}K";
            return $"{value:F0}";
        }

        #endregion
    }
}
