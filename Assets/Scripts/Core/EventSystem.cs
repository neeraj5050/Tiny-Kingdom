using System;
using UnityEngine;

namespace TinyKingdom.Core
{
    /// <summary>
    /// Central event bus for decoupled communication between game systems.
    /// </summary>
    public static class GameEvents
    {
        // === Resource Events ===
        public static event Action<ResourceType, float> OnResourceChanged;
        public static event Action<ResourceType> OnResourceCapReached;
        public static event Action<ResourceType, float> OnResourceSpent;

        public static void ResourceChanged(ResourceType type, float amount) => OnResourceChanged?.Invoke(type, amount);
        public static void ResourceCapReached(ResourceType type) => OnResourceCapReached?.Invoke(type);
        public static void ResourceSpent(ResourceType type, float amount) => OnResourceSpent?.Invoke(type, amount);

        // === Building Events ===
        public static event Action<string, Vector2Int> OnBuildingPlaced;
        public static event Action<string, int> OnBuildingUpgradeStarted;
        public static event Action<string, int> OnBuildingUpgraded;
        public static event Action<object> OnBuildingTapped;

        public static void BuildingPlaced(string type, Vector2Int pos) => OnBuildingPlaced?.Invoke(type, pos);
        public static void BuildingUpgradeStarted(string type, int lvl) => OnBuildingUpgradeStarted?.Invoke(type, lvl);
        public static void BuildingUpgraded(string type, int lvl) => OnBuildingUpgraded?.Invoke(type, lvl);
        public static void BuildingTapped(object building) => OnBuildingTapped?.Invoke(building);

        // === Population Events ===
        public static event Action<int> OnPopulationChanged;
        public static event Action<float> OnHappinessChanged;
        public static event Action OnVillagersLeaving;

        public static void PopulationChanged(int pop) => OnPopulationChanged?.Invoke(pop);
        public static void HappinessChanged(float h) => OnHappinessChanged?.Invoke(h);
        public static void VillagersLeaving() => OnVillagersLeaving?.Invoke();

        // === Combat Events ===
        public static event Action<int> OnCombatStarted;
        public static event Action<bool, int> OnCombatEnded;
        public static event Action<string> OnUnitDied;
        public static event Action<int> OnNightSurvived;
        public static event Action<string, int> OnBossDefeated;

        public static void CombatStarted(int night) => OnCombatStarted?.Invoke(night);
        public static void CombatEnded(bool win, int night) => OnCombatEnded?.Invoke(win, night);
        public static void UnitDied(string unit) => OnUnitDied?.Invoke(unit);
        public static void NightSurvived(int night) => OnNightSurvived?.Invoke(night);
        public static void BossDefeated(string boss, int night) => OnBossDefeated?.Invoke(boss, night);

        // === Hero Events ===
        public static event Action<string> OnHeroRecruited;
        public static event Action<string, int> OnHeroLevelUp;
        public static event Action<string> OnHeroAbilityUsed;

        public static void HeroRecruited(string id) => OnHeroRecruited?.Invoke(id);
        public static void HeroLevelUp(string id, int lvl) => OnHeroLevelUp?.Invoke(id, lvl);
        public static void HeroAbilityUsed(string id) => OnHeroAbilityUsed?.Invoke(id);

        // === Research Events ===
        public static event Action<string> OnResearchCompleted;
        public static event Action<string> OnResearchStarted;

        public static void ResearchCompleted(string id) => OnResearchCompleted?.Invoke(id);
        public static void ResearchStarted(string id) => OnResearchStarted?.Invoke(id);

        // === Map Events ===
        public static event Action<string> OnRegionUnlocked;
        public static void RegionUnlocked(string id) => OnRegionUnlocked?.Invoke(id);

        // === Quest Events ===
        public static event Action<string> OnQuestCompleted;
        public static event Action<string, int, int> OnQuestProgressUpdated;

        public static void QuestCompleted(string id) => OnQuestCompleted?.Invoke(id);
        public static void QuestProgressUpdated(string id, int obj, int progress) => OnQuestProgressUpdated?.Invoke(id, obj, progress);

        // === Random Event Events ===
        public static event Action<string> OnRandomEventTriggered;
        public static void RandomEventTriggered(string eventId) => OnRandomEventTriggered?.Invoke(eventId);

        // === Weather Events ===
        public static event Action<string, string> OnWeatherChanged;
        public static void WeatherChanged(string prev, string next) => OnWeatherChanged?.Invoke(prev, next);

        // === UI Events ===
        public static event Action<string> OnShowPanel;
        public static event Action<string> OnHidePanel;
        public static event Action<string, string> OnNotification;

        public static void ShowPanel(string name) => OnShowPanel?.Invoke(name);
        public static void HidePanel(string name) => OnHidePanel?.Invoke(name);
        public static void Notification(string title, string msg) => OnNotification?.Invoke(title, msg);
    }
}
