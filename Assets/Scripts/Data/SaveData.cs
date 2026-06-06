using System;
using System.Collections.Generic;

namespace TinyKingdom.Core
{
    // =========================================================================
    // Master Save Data Container
    // All game state is serialized into this single object for JSON persistence.
    // Uses Newtonsoft.Json for full serialization support.
    // =========================================================================

    [Serializable]
    public class GameSaveData
    {
        public string version = "1.0";
        public string lastSaved;

        public ResourceSaveData resources;
        public ProductionRateSaveData productionRates;
        public List<BuildingSaveData> buildings;
        public PopulationSaveData population;
        public ArmySaveData army;
        public List<HeroSaveData> heroes;
        public List<string> unlockedResearch;
        public List<string> unlockedRegions;
        public TimeSaveData timeData;
        public List<string> completedQuests;
        public List<string> achievements;
        public SettingsSaveData settings;

        public GameSaveData()
        {
            version = "1.0";
            lastSaved = DateTime.UtcNow.ToString("o");
            resources = new ResourceSaveData();
            productionRates = new ProductionRateSaveData();
            buildings = new List<BuildingSaveData>();
            population = new PopulationSaveData();
            army = new ArmySaveData();
            heroes = new List<HeroSaveData>();
            unlockedResearch = new List<string>();
            unlockedRegions = new List<string> { "starting_area" };
            timeData = new TimeSaveData();
            completedQuests = new List<string>();
            achievements = new List<string>();
            settings = new SettingsSaveData();
        }
    }

    [Serializable]
    public class ResourceSaveData
    {
        public float wood = 100f;
        public float stone = 30f;
        public float food = 50f;
        public float gold = 50f;
        public float gems = 5f;
    }

    [Serializable]
    public class ProductionRateSaveData
    {
        public float wood = 0f;
        public float stone = 0f;
        public float food = 0f;
        public float gold = 0f;
    }

    [Serializable]
    public class BuildingSaveData
    {
        public string type;
        public int level = 1;
        public int gridX;
        public int gridY;
        public bool isConstructing;
        public float constructionTimeRemaining;
    }

    [Serializable]
    public class PopulationSaveData
    {
        public int total = 5;
        public int cap = 10;
        public float happiness = 70f;
        public WorkersSaveData workers = new WorkersSaveData();
    }

    [Serializable]
    public class WorkersSaveData
    {
        public int farmer = 0;
        public int lumberjack = 0;
        public int miner = 0;
        public int soldier = 0;
        public int idle = 5;
    }

    [Serializable]
    public class ArmySaveData
    {
        public int militia = 0;
        public int archer = 0;
        public int knight = 0;
        public int mage = 0;
        public int eliteGuard = 0;
    }

    [Serializable]
    public class HeroSaveData
    {
        public string id;
        public int level = 1;
        public int xp = 0;
        public EquipmentSaveData equipment = new EquipmentSaveData();
    }

    [Serializable]
    public class EquipmentSaveData
    {
        public string weapon;
        public string armor;
        public string helmet;
        public string ring;
        public string artifact;
    }

    [Serializable]
    public class TimeSaveData
    {
        public int currentDay = 1;
        public bool isDay = true;
        public float cycleTimer = 0f;
        public string lastSaved;
    }

    [Serializable]
    public class SettingsSaveData
    {
        public int musicVolume = 70;
        public int sfxVolume = 100;
        public bool vibrateEnabled = true;
        public bool notificationsEnabled = true;
        public bool removeAdsPurchased = false;
    }
}
