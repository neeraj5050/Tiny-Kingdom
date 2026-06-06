using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace TinyKingdom.Core
{
    /// <summary>Quest objective types.</summary>
    public enum QuestObjectiveType
    {
        BuildBuilding,
        ReachPopulation,
        CollectResource,
        SurviveNights,
        DefeatBoss,
        RecruitHero,
        UnlockRegion,
        UpgradeBuilding,
        ReachHappiness
    }

    /// <summary>Quest category.</summary>
    public enum QuestType { Story, Daily, Achievement }

    [Serializable]
    public class QuestObjective
    {
        public QuestObjectiveType type;
        public string description;
        public string targetId; // E.g., building type, resource type, boss name
        public int targetValue;
        public int currentProgress;

        public bool IsComplete => currentProgress >= targetValue;
    }

    [Serializable]
    public class QuestDefinition
    {
        public string questId;
        public string title;
        public string description;
        public QuestType questType;
        public List<QuestObjective> objectives;
        public Dictionary<ResourceType, float> resourceRewards;
        public int gemReward;
        public string heroUnlock; // Hero ID (optional)
        public string nextQuestId; // Chain quest (optional)

        public QuestDefinition()
        {
            objectives = new List<QuestObjective>();
            resourceRewards = new Dictionary<ResourceType, float>();
        }
    }

    /// <summary>
    /// Manages quests: story chains, daily quests, and quest tracking.
    /// Subscribes to game events to update progress automatically.
    /// </summary>
    public class QuestManager : MonoBehaviour
    {
        #region State

        private Dictionary<string, QuestDefinition> _allQuests = new();
        private List<string> _activeQuests = new();
        private HashSet<string> _completedQuests = new();
        private DateTime _lastDailyRefresh;

        #endregion

        #region Events

        public event Action<QuestDefinition> OnQuestStarted;
        public event Action<QuestDefinition> OnQuestCompleted;
        public event Action<string, int, int> OnQuestProgressUpdated; // questId, objectiveIndex, progress

        #endregion

        #region Initialization

        public void Initialize(GameSaveData saveData)
        {
            DefineQuests();

            _completedQuests.Clear();
            _activeQuests.Clear();

            if (saveData?.completedQuests != null)
            {
                foreach (string id in saveData.completedQuests)
                    _completedQuests.Add(id);
            }

            // Auto-start first story quest if nothing active
            if (_activeQuests.Count == 0 && !_completedQuests.Contains("story_01_first_house"))
            {
                StartQuest("story_01_first_house");
            }

            // Subscribe to game events for auto-tracking
            SubscribeToEvents();

            Debug.Log($"[QuestManager] Initialized. {_completedQuests.Count} completed, {_activeQuests.Count} active.");
        }

        #endregion

        #region Quest Definitions

        private void DefineQuests()
        {
            _allQuests.Clear();

            // === STORY QUESTS (chained) ===
            AddStoryQuest("story_01_first_house", "A Roof Overhead",
                "Build your first House to shelter your people.",
                new() { new() { type = QuestObjectiveType.BuildBuilding, targetId = "House", targetValue = 1, description = "Build a House" } },
                new() { { ResourceType.Wood, 50f }, { ResourceType.Food, 30f } }, 5,
                nextQuest: "story_02_first_farm");

            AddStoryQuest("story_02_first_farm", "Feeding the People",
                "Build a Farm to produce food for your village.",
                new() { new() { type = QuestObjectiveType.BuildBuilding, targetId = "Farm", targetValue = 1, description = "Build a Farm" } },
                new() { { ResourceType.Wood, 100f } }, 5,
                nextQuest: "story_03_first_army");

            AddStoryQuest("story_03_first_army", "Defenders of the Realm",
                "Build a Barracks and recruit your first soldiers.",
                new() {
                    new() { type = QuestObjectiveType.BuildBuilding, targetId = "Barracks", targetValue = 1, description = "Build a Barracks" },
                    new() { type = QuestObjectiveType.CollectResource, targetId = "Gold", targetValue = 50, description = "Gather 50 Gold" }
                },
                new() { { ResourceType.Gold, 100f } }, 10,
                nextQuest: "story_04_first_night");

            AddStoryQuest("story_04_first_night", "The First Night",
                "Survive your first monster attack!",
                new() { new() { type = QuestObjectiveType.SurviveNights, targetValue = 1, description = "Survive 1 night" } },
                new() { { ResourceType.Gold, 200f }, { ResourceType.Wood, 200f } }, 15,
                nextQuest: "story_05_growing_kingdom");

            AddStoryQuest("story_05_growing_kingdom", "A Growing Kingdom",
                "Expand your population and build a mine.",
                new() {
                    new() { type = QuestObjectiveType.ReachPopulation, targetValue = 15, description = "Reach 15 population" },
                    new() { type = QuestObjectiveType.BuildBuilding, targetId = "Mine", targetValue = 1, description = "Build a Mine" }
                },
                new() { { ResourceType.Gold, 500f } }, 20,
                nextQuest: "story_06_defeat_goblin_king");

            AddStoryQuest("story_06_defeat_goblin_king", "The Goblin Menace",
                "Defeat the Goblin King on Night 10!",
                new() { new() { type = QuestObjectiveType.DefeatBoss, targetId = "Goblin King", targetValue = 1, description = "Defeat the Goblin King" } },
                new() { { ResourceType.Gold, 1000f }, { ResourceType.Gems, 50f } }, 50,
                heroUnlock: "sir_roland");

            // Additional story quests...
            AddStoryQuest("story_07_explore", "Beyond the Borders",
                "Unlock a new region on the map.",
                new() { new() { type = QuestObjectiveType.UnlockRegion, targetValue = 1, description = "Unlock any region" } },
                new() { { ResourceType.Gold, 800f } }, 25);

            AddStoryQuest("story_08_hero", "A Champion Rises",
                "Recruit your first hero.",
                new() { new() { type = QuestObjectiveType.RecruitHero, targetValue = 1, description = "Recruit a hero" } },
                new() { { ResourceType.Gems, 30f } }, 20);
        }

        private void AddStoryQuest(string id, string title, string desc, List<QuestObjective> objectives,
            Dictionary<ResourceType, float> rewards, int gems, string nextQuest = null, string heroUnlock = null)
        {
            _allQuests[id] = new QuestDefinition
            {
                questId = id,
                title = title,
                description = desc,
                questType = QuestType.Story,
                objectives = objectives,
                resourceRewards = rewards,
                gemReward = gems,
                nextQuestId = nextQuest,
                heroUnlock = heroUnlock
            };
        }

        #endregion

        #region Quest Control

        public bool StartQuest(string questId)
        {
            if (!_allQuests.ContainsKey(questId)) return false;
            if (_activeQuests.Contains(questId)) return false;
            if (_completedQuests.Contains(questId)) return false;

            _activeQuests.Add(questId);
            OnQuestStarted?.Invoke(_allQuests[questId]);
            Debug.Log($"[Quest] Started: {_allQuests[questId].title}");
            return true;
        }

        private void CompleteQuest(string questId)
        {
            if (!_allQuests.ContainsKey(questId)) return;

            var quest = _allQuests[questId];
            _activeQuests.Remove(questId);
            _completedQuests.Add(questId);

            // Give rewards
            var rm = GameManager.Instance?.Resources;
            if (rm != null)
            {
                foreach (var reward in quest.resourceRewards)
                    rm.AddResource(reward.Key, reward.Value);

                if (quest.gemReward > 0)
                    rm.AddResource(ResourceType.Gems, quest.gemReward);
            }

            OnQuestCompleted?.Invoke(quest);
            GameEvents.QuestCompleted(questId);
            Debug.Log($"[Quest] Completed: {quest.title}!");

            // Start next in chain
            if (!string.IsNullOrEmpty(quest.nextQuestId))
            {
                StartQuest(quest.nextQuestId);
            }
        }

        #endregion

        #region Progress Tracking

        public void UpdateProgress(QuestObjectiveType type, string targetId = null, int amount = 1)
        {
            foreach (string questId in _activeQuests.ToList())
            {
                var quest = _allQuests[questId];
                bool anyUpdated = false;

                for (int i = 0; i < quest.objectives.Count; i++)
                {
                    var obj = quest.objectives[i];
                    if (obj.type != type) continue;
                    if (targetId != null && obj.targetId != null && obj.targetId != targetId) continue;
                    if (obj.IsComplete) continue;

                    obj.currentProgress += amount;
                    anyUpdated = true;
                    OnQuestProgressUpdated?.Invoke(questId, i, obj.currentProgress);
                    GameEvents.QuestProgressUpdated(questId, i, obj.currentProgress);
                }

                if (anyUpdated && quest.objectives.All(o => o.IsComplete))
                {
                    CompleteQuest(questId);
                }
            }
        }

        #endregion

        #region Event Subscriptions

        private void SubscribeToEvents()
        {
            GameEvents.OnBuildingPlaced += (type, _) => UpdateProgress(QuestObjectiveType.BuildBuilding, type);
            GameEvents.OnBuildingUpgraded += (type, _) => UpdateProgress(QuestObjectiveType.UpgradeBuilding, type);
            GameEvents.OnNightSurvived += _ => UpdateProgress(QuestObjectiveType.SurviveNights);
            GameEvents.OnBossDefeated += (name, _) => UpdateProgress(QuestObjectiveType.DefeatBoss, name);
            GameEvents.OnHeroRecruited += _ => UpdateProgress(QuestObjectiveType.RecruitHero);
            GameEvents.OnRegionUnlocked += _ => UpdateProgress(QuestObjectiveType.UnlockRegion);
            GameEvents.OnPopulationChanged += pop => UpdateProgress(QuestObjectiveType.ReachPopulation, amount: pop);
        }

        #endregion

        #region Queries

        public List<QuestDefinition> GetActiveQuests() => _activeQuests.Select(id => _allQuests[id]).ToList();
        public bool IsCompleted(string questId) => _completedQuests.Contains(questId);
        public HashSet<string> GetCompletedQuestIds() => new HashSet<string>(_completedQuests);

        #endregion
    }
}
