using System;
using System.IO;
using UnityEngine;
using Newtonsoft.Json;

namespace TinyKingdom.Core
{
    /// <summary>
    /// Handles saving and loading game data to/from a JSON file.
    /// Uses Newtonsoft.Json for full serialization support.
    /// Auto-saves every 60 seconds and on app pause/quit.
    /// </summary>
    public class SaveManager : MonoBehaviour
    {
        #region Configuration

        private const string SAVE_FILENAME = "save.json";
        private const string BACKUP_PREFS_KEY = "SaveBackup";

        /// <summary>Full path to the save file.</summary>
        private string SaveFilePath => Path.Combine(Application.persistentDataPath, SAVE_FILENAME);

        [Header("Settings")]
        [SerializeField] private bool _debugMode = true;

        #endregion

        #region State

        /// <summary>The currently loaded save data.</summary>
        private GameSaveData _currentData;

        /// <summary>Whether save data has been loaded.</summary>
        public bool IsLoaded => _currentData != null;

        #endregion

        #region Events

        /// <summary>Fired after a successful save.</summary>
        public event Action OnGameSaved;

        /// <summary>Fired after a successful load.</summary>
        public event Action<GameSaveData> OnGameLoaded;

        #endregion

        #region Save

        /// <summary>
        /// Saves the current game state to a JSON file.
        /// Also creates a backup in PlayerPrefs.
        /// </summary>
        public void SaveGame()
        {
            try
            {
                // Gather data from all managers
                _currentData = GatherSaveData();
                _currentData.lastSaved = DateTime.UtcNow.ToString("o");

                // Serialize to JSON
                string json = JsonConvert.SerializeObject(_currentData, Formatting.Indented, new JsonSerializerSettings
                {
                    NullValueHandling = NullValueHandling.Include,
                    DefaultValueHandling = DefaultValueHandling.Include
                });

                // Write to file
                File.WriteAllText(SaveFilePath, json);

                // Backup to PlayerPrefs
                PlayerPrefs.SetString(BACKUP_PREFS_KEY, json);
                PlayerPrefs.Save();

                Log($"Game saved to {SaveFilePath}");
                OnGameSaved?.Invoke();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Save failed: {ex.Message}\n{ex.StackTrace}");
            }
        }

        #endregion

        #region Load

        /// <summary>
        /// Loads game data from JSON file. Returns new game data if no save exists.
        /// Falls back to PlayerPrefs backup if file is corrupted.
        /// </summary>
        public GameSaveData LoadGame()
        {
            try
            {
                // Try loading from file first
                if (File.Exists(SaveFilePath))
                {
                    string json = File.ReadAllText(SaveFilePath);
                    _currentData = JsonConvert.DeserializeObject<GameSaveData>(json);

                    if (_currentData != null)
                    {
                        Log($"Game loaded from file. Day {_currentData.timeData?.currentDay ?? 1}");
                        OnGameLoaded?.Invoke(_currentData);
                        return _currentData;
                    }
                }

                // Try backup from PlayerPrefs
                string backupJson = PlayerPrefs.GetString(BACKUP_PREFS_KEY, string.Empty);
                if (!string.IsNullOrEmpty(backupJson))
                {
                    _currentData = JsonConvert.DeserializeObject<GameSaveData>(backupJson);

                    if (_currentData != null)
                    {
                        Log("Game loaded from PlayerPrefs backup.");
                        OnGameLoaded?.Invoke(_currentData);
                        return _currentData;
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Load failed: {ex.Message}");
            }

            // No save found — return new game data
            Log("No save found. Starting new game.");
            _currentData = new GameSaveData();
            return _currentData;
        }

        #endregion

        #region Delete

        /// <summary>
        /// Deletes the save file and backup. Requires confirmed=true as safety check.
        /// </summary>
        public void DeleteSave(bool confirmed)
        {
            if (!confirmed)
            {
                Debug.LogWarning("[SaveManager] Delete rejected — confirmation required.");
                return;
            }

            try
            {
                if (File.Exists(SaveFilePath))
                {
                    File.Delete(SaveFilePath);
                }

                PlayerPrefs.DeleteKey(BACKUP_PREFS_KEY);
                PlayerPrefs.Save();

                _currentData = null;
                Log("Save data deleted.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SaveManager] Delete failed: {ex.Message}");
            }
        }

        #endregion

        #region Cloud Save (Stub)

        /// <summary>
        /// Placeholder for Firebase cloud save upload.
        /// Will be implemented in Phase 8.
        /// </summary>
        public void UploadToCloud(GameSaveData saveData)
        {
            Log("Cloud save stub — Firebase integration pending (Phase 8).");
            // TODO: Implement Firebase Firestore upload
        }

        /// <summary>
        /// Placeholder for Firebase cloud save download.
        /// </summary>
        public GameSaveData DownloadFromCloud()
        {
            Log("Cloud load stub — Firebase integration pending (Phase 8).");
            // TODO: Implement Firebase Firestore download
            return null;
        }

        #endregion

        #region Data Gathering

        /// <summary>
        /// Collects save data from all active managers.
        /// </summary>
        private GameSaveData GatherSaveData()
        {
            var data = _currentData ?? new GameSaveData();
            var gm = GameManager.Instance;

            if (gm != null)
            {
                // Resources
                if (gm.Resources != null)
                {
                    data.resources = gm.Resources.ToSaveData();
                    data.productionRates = gm.Resources.ToProductionSaveData();
                }

                // Time
                if (gm.Time != null)
                {
                    data.timeData = gm.Time.ToSaveData();
                }

                // Future managers will be added here as they're built:
                // Population, Combat, Heroes, Research, Map, Quests
            }

            return data;
        }

        #endregion

        #region Utility

        /// <summary>Check if a save file exists.</summary>
        public bool SaveExists()
        {
            return File.Exists(SaveFilePath) || PlayerPrefs.HasKey(BACKUP_PREFS_KEY);
        }

        /// <summary>Get the last save timestamp as a formatted string.</summary>
        public string GetLastSaveTimeFormatted()
        {
            if (_currentData?.lastSaved == null) return "Never";

            if (DateTime.TryParse(_currentData.lastSaved, null,
                System.Globalization.DateTimeStyles.RoundtripKind, out DateTime lastSave))
            {
                TimeSpan ago = DateTime.UtcNow - lastSave;
                if (ago.TotalMinutes < 1) return "Just now";
                if (ago.TotalHours < 1) return $"{(int)ago.TotalMinutes} min ago";
                if (ago.TotalDays < 1) return $"{(int)ago.TotalHours} hours ago";
                return $"{(int)ago.TotalDays} days ago";
            }

            return "Unknown";
        }

        private void Log(string message)
        {
            if (_debugMode) Debug.Log($"[SaveManager] {message}");
        }

        #endregion
    }
}
