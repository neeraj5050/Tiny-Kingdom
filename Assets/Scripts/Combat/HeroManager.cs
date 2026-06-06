using System;
using System.Collections.Generic;
using UnityEngine;

namespace TinyKingdom.Core
{
    /// <summary>Hero rarity tiers.</summary>
    public enum HeroRarity { Common, Uncommon, Rare, Epic, Legendary }

    /// <summary>Equipment slot types.</summary>
    public enum EquipmentSlot { Weapon, Armor, Helmet, Ring, Artifact }

    /// <summary>
    /// Data definition for a hero character.
    /// </summary>
    [Serializable]
    public class HeroData
    {
        public string id;
        public string heroName;
        public HeroRarity rarity;
        public string lore;

        // Base stats (Level 1)
        public int baseHP;
        public int baseAttack;
        public int baseDefense;

        // Passive ability
        public string passiveName;
        public string passiveDescription;
        public float passiveValue; // E.g., 0.15 for +15%

        // Active ability
        public string activeName;
        public string activeDescription;
        public float activeCooldown; // Seconds

        // Unlock condition description
        public string unlockCondition;
    }

    /// <summary>
    /// Runtime instance of a recruited hero with XP, level, and equipment.
    /// </summary>
    [Serializable]
    public class HeroInstance
    {
        public string dataId;
        public int level = 1;
        public int xp = 0;
        public bool isDeployed = false;
        public Dictionary<EquipmentSlot, string> equipment = new();

        /// <summary>XP required for next level. Scaling curve.</summary>
        public int XPToNextLevel => 100 + (level * level * 25);

        /// <summary>Get HP at current level (base + 10% per level).</summary>
        public int GetHP(HeroData data) => Mathf.RoundToInt(data.baseHP * (1f + (level - 1) * 0.10f));
        public int GetAttack(HeroData data) => Mathf.RoundToInt(data.baseAttack * (1f + (level - 1) * 0.08f));
        public int GetDefense(HeroData data) => Mathf.RoundToInt(data.baseDefense * (1f + (level - 1) * 0.06f));
    }

    /// <summary>
    /// Manages hero definitions, recruitment, leveling, and deployment.
    /// Maximum 5 active heroes deployed at once.
    /// </summary>
    public class HeroManager : MonoBehaviour
    {
        public const int MAX_DEPLOYED = 5;

        #region State

        private Dictionary<string, HeroData> _allHeroes = new();
        private List<HeroInstance> _recruitedHeroes = new();

        public IReadOnlyList<HeroInstance> RecruitedHeroes => _recruitedHeroes;
        public int DeployedCount => _recruitedHeroes.FindAll(h => h.isDeployed).Count;

        #endregion

        #region Events

        public event Action<string> OnHeroRecruited;
        public event Action<string, int> OnHeroLevelUp;

        #endregion

        #region Initialization

        public void Initialize(GameSaveData saveData)
        {
            DefineHeroes();

            _recruitedHeroes.Clear();
            if (saveData?.heroes != null)
            {
                foreach (var heroSave in saveData.heroes)
                {
                    var instance = new HeroInstance
                    {
                        dataId = heroSave.id,
                        level = heroSave.level,
                        xp = heroSave.xp
                    };

                    if (heroSave.equipment != null)
                    {
                        if (heroSave.equipment.weapon != null) instance.equipment[EquipmentSlot.Weapon] = heroSave.equipment.weapon;
                        if (heroSave.equipment.armor != null) instance.equipment[EquipmentSlot.Armor] = heroSave.equipment.armor;
                        if (heroSave.equipment.helmet != null) instance.equipment[EquipmentSlot.Helmet] = heroSave.equipment.helmet;
                        if (heroSave.equipment.ring != null) instance.equipment[EquipmentSlot.Ring] = heroSave.equipment.ring;
                        if (heroSave.equipment.artifact != null) instance.equipment[EquipmentSlot.Artifact] = heroSave.equipment.artifact;
                    }

                    _recruitedHeroes.Add(instance);
                }
            }

            Debug.Log($"[HeroManager] Initialized. {_recruitedHeroes.Count} heroes recruited.");
        }

        private void DefineHeroes()
        {
            _allHeroes.Clear();

            _allHeroes["sir_roland"] = new HeroData
            {
                id = "sir_roland", heroName = "Sir Roland", rarity = HeroRarity.Rare,
                baseHP = 500, baseAttack = 80, baseDefense = 60,
                passiveName = "Commander's Aura", passiveDescription = "+15% Army Attack Damage",
                passiveValue = 0.15f,
                activeName = "Rally", activeDescription = "Doubles army speed for 10s",
                activeCooldown = 60f,
                unlockCondition = "Survive Night 5",
                lore = "Last surviving knight of the Old Kingdom. Swore to rebuild it."
            };

            _allHeroes["lady_elara"] = new HeroData
            {
                id = "lady_elara", heroName = "Lady Elara", rarity = HeroRarity.Uncommon,
                baseHP = 200, baseAttack = 20, baseDefense = 30,
                passiveName = "Harvest Queen", passiveDescription = "+25% Food Production",
                passiveValue = 0.25f,
                activeName = "Festival of Plenty", activeDescription = "+50% all production for 2 min",
                activeCooldown = 14400f, // 4 hours
                unlockCondition = "Complete 'Feed 50 Villagers' quest",
                lore = "She kept people fed when all others gave up hope."
            };

            _allHeroes["magnus_ironfist"] = new HeroData
            {
                id = "magnus_ironfist", heroName = "Magnus Ironfist", rarity = HeroRarity.Uncommon,
                baseHP = 300, baseAttack = 40, baseDefense = 50,
                passiveName = "Master Miner", passiveDescription = "+30% Stone & Gold Production",
                passiveValue = 0.30f,
                activeName = "Deep Dig", activeDescription = "Find hidden gem cache (1-5 gems)",
                activeCooldown = 86400f, // 24 hours
                unlockCondition = "Unlock Mountain Region",
                lore = "Built half the Old Kingdom's walls with his bare hands."
            };

            _allHeroes["zara_swift"] = new HeroData
            {
                id = "zara_swift", heroName = "Zara the Swift", rarity = HeroRarity.Rare,
                baseHP = 250, baseAttack = 90, baseDefense = 20,
                passiveName = "Eagle Eye", passiveDescription = "+20% Tower Range",
                passiveValue = 0.20f,
                activeName = "Scout", activeDescription = "Reveals all enemies for 30s next night",
                activeCooldown = 300f,
                unlockCondition = "Fully explore Forest Region",
                lore = "She mapped every inch of this land before the Dark King came."
            };

            _allHeroes["theron_ashborn"] = new HeroData
            {
                id = "theron_ashborn", heroName = "Theron Ashborn", rarity = HeroRarity.Epic,
                baseHP = 180, baseAttack = 150, baseDefense = 10,
                passiveName = "Dark Pact", passiveDescription = "Every 5 nights, a random monster joins you",
                passiveValue = 5f,
                activeName = "Soul Drain", activeDescription = "Steals HP from strongest enemy",
                activeCooldown = 120f,
                unlockCondition = "Defeat 3 bosses (hidden)",
                lore = "They said he studied the Dark King's magic. They were right."
            };
        }

        #endregion

        #region Recruitment

        public bool RecruitHero(string heroId)
        {
            if (!_allHeroes.ContainsKey(heroId)) return false;
            if (_recruitedHeroes.Exists(h => h.dataId == heroId)) return false; // Already recruited

            var instance = new HeroInstance { dataId = heroId };
            _recruitedHeroes.Add(instance);

            OnHeroRecruited?.Invoke(heroId);
            GameEvents.HeroRecruited(heroId);
            Debug.Log($"[Hero] Recruited: {_allHeroes[heroId].heroName}!");
            return true;
        }

        public bool IsRecruited(string heroId) => _recruitedHeroes.Exists(h => h.dataId == heroId);

        #endregion

        #region Leveling

        /// <summary>Add XP to a hero. Auto-levels up when threshold is reached.</summary>
        public void AddHeroXP(string heroId, int xp)
        {
            var hero = _recruitedHeroes.Find(h => h.dataId == heroId);
            if (hero == null || hero.level >= 50) return;

            hero.xp += xp;

            while (hero.xp >= hero.XPToNextLevel && hero.level < 50)
            {
                hero.xp -= hero.XPToNextLevel;
                hero.level++;

                OnHeroLevelUp?.Invoke(heroId, hero.level);
                GameEvents.HeroLevelUp(heroId, hero.level);
                Debug.Log($"[Hero] {heroId} leveled up to {hero.level}!");
            }
        }

        /// <summary>Award XP to all recruited heroes (e.g., after surviving a night).</summary>
        public void AwardXPToAll(int xp)
        {
            foreach (var hero in _recruitedHeroes)
            {
                AddHeroXP(hero.dataId, xp);
            }
        }

        #endregion

        #region Deployment

        public bool DeployHero(string heroId)
        {
            var hero = _recruitedHeroes.Find(h => h.dataId == heroId);
            if (hero == null || hero.isDeployed) return false;
            if (DeployedCount >= MAX_DEPLOYED) return false;

            hero.isDeployed = true;
            return true;
        }

        public void UndeployHero(string heroId)
        {
            var hero = _recruitedHeroes.Find(h => h.dataId == heroId);
            if (hero != null) hero.isDeployed = false;
        }

        #endregion

        #region Combat Power

        /// <summary>Calculate total hero bonus power for combat.</summary>
        public float GetTotalHeroCombatPower()
        {
            float power = 0f;
            foreach (var hero in _recruitedHeroes)
            {
                if (!hero.isDeployed) continue;
                if (!_allHeroes.ContainsKey(hero.dataId)) continue;

                var data = _allHeroes[hero.dataId];
                power += hero.GetAttack(data) + hero.GetDefense(data) * 0.5f;
            }
            return power;
        }

        #endregion

        #region Data Access

        public HeroData GetHeroData(string id) => _allHeroes.ContainsKey(id) ? _allHeroes[id] : null;
        public HeroInstance GetHeroInstance(string id) => _recruitedHeroes.Find(h => h.dataId == id);
        public List<HeroData> GetAllHeroData() => new List<HeroData>(_allHeroes.Values);

        #endregion

        #region Serialization

        public List<HeroSaveData> ToSaveData()
        {
            var result = new List<HeroSaveData>();
            foreach (var hero in _recruitedHeroes)
            {
                var save = new HeroSaveData
                {
                    id = hero.dataId,
                    level = hero.level,
                    xp = hero.xp,
                    equipment = new EquipmentSaveData
                    {
                        weapon = hero.equipment.ContainsKey(EquipmentSlot.Weapon) ? hero.equipment[EquipmentSlot.Weapon] : null,
                        armor = hero.equipment.ContainsKey(EquipmentSlot.Armor) ? hero.equipment[EquipmentSlot.Armor] : null,
                        helmet = hero.equipment.ContainsKey(EquipmentSlot.Helmet) ? hero.equipment[EquipmentSlot.Helmet] : null,
                        ring = hero.equipment.ContainsKey(EquipmentSlot.Ring) ? hero.equipment[EquipmentSlot.Ring] : null,
                        artifact = hero.equipment.ContainsKey(EquipmentSlot.Artifact) ? hero.equipment[EquipmentSlot.Artifact] : null,
                    }
                };
                result.Add(save);
            }
            return result;
        }

        #endregion
    }
}
