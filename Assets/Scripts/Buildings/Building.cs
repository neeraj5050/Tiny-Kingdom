using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TinyKingdom.Core
{
    /// <summary>
    /// Abstract base class for all buildings in Tiny Kingdom.
    /// Handles upgrade logic, construction timers, visual sprite changes,
    /// grid placement, and serialization.
    /// </summary>
    public abstract class Building : MonoBehaviour
    {
        #region Inspector Fields

        [Header("Building Info")]
        [SerializeField] protected string _buildingName = "Building";
        [SerializeField] protected int _maxLevel = 3;
        [SerializeField] protected Sprite[] _levelSprites; // One per level

        [Header("Grid Placement")]
        [SerializeField] protected Vector2Int _gridPosition;
        [SerializeField] protected Vector2Int _size = Vector2Int.one;

        #endregion

        #region State

        protected int _level = 1;
        protected bool _isUnlocked = true;
        protected bool _isConstructing = false;
        protected float _constructionTimeRemaining = 0f;

        #endregion

        #region Properties

        public string BuildingName => _buildingName;
        public int Level => _level;
        public int MaxLevel => _maxLevel;
        public bool IsUnlocked => _isUnlocked;
        public bool IsConstructing => _isConstructing;
        public float ConstructionTimeRemaining => _constructionTimeRemaining;
        public float ConstructionProgress => _isConstructing ? 1f - (_constructionTimeRemaining / GetBuildTime(_level)) : 1f;
        public Vector2Int GridPosition => _gridPosition;
        public Vector2Int Size => _size;
        public bool IsMaxLevel => _level >= _maxLevel;

        #endregion

        #region Abstract Methods

        /// <summary>Get the resource cost to upgrade to a specific level.</summary>
        public abstract Dictionary<ResourceType, float> GetUpgradeCost(int toLevel);

        /// <summary>Called when an upgrade finishes. Apply stat changes here.</summary>
        protected abstract void OnUpgradeComplete();

        /// <summary>Get what this building produces per minute at current level.</summary>
        public abstract Dictionary<ResourceType, float> GetProductionPerMinute();

        #endregion

        #region Virtual Methods

        /// <summary>Called when the player taps this building.</summary>
        public virtual void OnTap()
        {
            GameEvents.BuildingTapped(this);
        }

        /// <summary>Returns a description of this building at its current level.</summary>
        public virtual string GetDescription()
        {
            return $"{_buildingName} (Level {_level}/{_maxLevel})";
        }

        /// <summary>Returns a string describing what this building produces.</summary>
        public virtual string GetProductionDescription()
        {
            var production = GetProductionPerMinute();
            if (production == null || production.Count == 0) return "No production";

            var parts = new List<string>();
            foreach (var kvp in production)
            {
                parts.Add($"+{kvp.Value:F0} {kvp.Key}/min");
            }
            return string.Join(", ", parts);
        }

        #endregion

        #region Build Time

        /// <summary>
        /// Returns the construction time in seconds for a given level.
        /// Level 2=60s, Level 3=180s, Level 4=600s, Level 5=1800s
        /// </summary>
        protected float GetBuildTime(int level)
        {
            return level switch
            {
                2 => 60f,
                3 => 180f,
                4 => 600f,
                5 => 1800f,
                _ => 30f
            };
        }

        #endregion

        #region Upgrade Logic

        /// <summary>Check if this building can be upgraded.</summary>
        public bool CheckCanUpgrade()
        {
            if (IsMaxLevel) return false;
            if (_isConstructing) return false;

            var cost = GetUpgradeCost(_level + 1);
            return GameManager.Instance?.Resources?.CanAfford(cost) ?? false;
        }

        /// <summary>
        /// Start the upgrade process. Deducts resources and begins construction timer.
        /// </summary>
        public bool StartUpgrade()
        {
            if (!CheckCanUpgrade()) return false;

            int nextLevel = _level + 1;
            var cost = GetUpgradeCost(nextLevel);

            // Spend resources
            if (!GameManager.Instance.Resources.SpendResources(cost))
                return false;

            // Begin construction
            _isConstructing = true;
            _constructionTimeRemaining = GetBuildTime(nextLevel);

            GameEvents.BuildingUpgradeStarted(_buildingName, nextLevel);
            StartCoroutine(ConstructionCoroutine(nextLevel));

            Debug.Log($"[Building] {_buildingName} upgrade to Level {nextLevel} started. Time: {_constructionTimeRemaining}s");
            return true;
        }

        /// <summary>
        /// Construction timer coroutine.
        /// </summary>
        private IEnumerator ConstructionCoroutine(int targetLevel)
        {
            while (_constructionTimeRemaining > 0)
            {
                yield return new WaitForSeconds(1f);
                _constructionTimeRemaining -= 1f;
            }

            _constructionTimeRemaining = 0f;
            CompleteUpgrade(targetLevel);
        }

        /// <summary>
        /// Finish the upgrade. Updates level, sprite, and fires events.
        /// </summary>
        private void CompleteUpgrade(int targetLevel)
        {
            _level = targetLevel;
            _isConstructing = false;

            // Update visual
            UpdateSprite();

            // Call subclass hook
            OnUpgradeComplete();

            // Fire event
            GameEvents.BuildingUpgraded(_buildingName, _level);

            Debug.Log($"[Building] {_buildingName} upgraded to Level {_level}!");
        }

        /// <summary>
        /// Skip construction time instantly (for gems/debug).
        /// </summary>
        public void InstantComplete()
        {
            if (!_isConstructing) return;

            StopAllCoroutines();
            _constructionTimeRemaining = 0f;
            CompleteUpgrade(_level + 1);
        }

        #endregion

        #region Visuals

        /// <summary>Update the sprite based on current level.</summary>
        protected void UpdateSprite()
        {
            if (_levelSprites == null || _levelSprites.Length == 0) return;

            int index = Mathf.Clamp(_level - 1, 0, _levelSprites.Length - 1);
            var sr = GetComponent<SpriteRenderer>();
            if (sr != null && _levelSprites[index] != null)
            {
                sr.sprite = _levelSprites[index];
            }
        }

        #endregion

        #region Grid

        /// <summary>Set the grid position of this building.</summary>
        public void SetGridPosition(Vector2Int position)
        {
            _gridPosition = position;
            // Snap to world position (assuming 1 unit = 1 tile)
            transform.position = new Vector3(position.x, position.y, 0);
        }

        #endregion

        #region Serialization

        /// <summary>Create save data for this building.</summary>
        public BuildingSaveData ToSaveData()
        {
            return new BuildingSaveData
            {
                type = _buildingName,
                level = _level,
                gridX = _gridPosition.x,
                gridY = _gridPosition.y,
                isConstructing = _isConstructing,
                constructionTimeRemaining = _constructionTimeRemaining
            };
        }

        /// <summary>Load state from save data.</summary>
        public void LoadFromSaveData(BuildingSaveData data)
        {
            _level = data.level;
            _gridPosition = new Vector2Int(data.gridX, data.gridY);
            _isConstructing = data.isConstructing;
            _constructionTimeRemaining = data.constructionTimeRemaining;

            SetGridPosition(_gridPosition);
            UpdateSprite();

            if (_isConstructing && _constructionTimeRemaining > 0)
            {
                StartCoroutine(ConstructionCoroutine(_level + 1));
            }
        }

        #endregion

        #region Unity Lifecycle

        protected virtual void Start()
        {
            UpdateSprite();
        }

        private void OnMouseDown()
        {
            OnTap();
        }

        #endregion
    }
}
