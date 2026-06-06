using System;
using UnityEngine;

namespace TinyKingdom.Core
{
    /// <summary>
    /// Manages the day/night cycle, tracks offline time, and fires time-related events.
    /// Day = 5 real-time minutes, Night = 2 real-time minutes.
    /// </summary>
    public class TimeManager : MonoBehaviour
    {
        #region Configuration

        [Header("Cycle Durations (seconds)")]
        [SerializeField] private float _dayDuration = 300f;   // 5 minutes
        [SerializeField] private float _nightDuration = 120f;  // 2 minutes

        [Header("Boss Settings")]
        [SerializeField] private int _bossInterval = 10;       // Boss every N nights

        #endregion

        #region State

        private int _currentDay = 1;
        private float _cycleTimer = 0f;
        private bool _isDay = true;
        private bool _isPaused = false;

        /// <summary>Current day number (starts at 1).</summary>
        public int CurrentDay => _currentDay;

        /// <summary>True if it's currently daytime.</summary>
        public bool IsDay => _isDay;

        /// <summary>True if it's currently nighttime.</summary>
        public bool IsNight => !_isDay;

        /// <summary>Normalized time of day (0 = start of phase, 1 = end of phase).</summary>
        public float TimeOfDayNormalized => _cycleTimer / (_isDay ? _dayDuration : _nightDuration);

        /// <summary>Seconds remaining in the current phase.</summary>
        public float TimeRemainingInPhase => (_isDay ? _dayDuration : _nightDuration) - _cycleTimer;

        /// <summary>True if current night is a boss night.</summary>
        public bool IsBossNight => !_isDay && (_currentDay % _bossInterval == 0);

        #endregion

        #region Events

        /// <summary>Fired at the start of each day.</summary>
        public event Action<int> OnDayStarted;

        /// <summary>Fired at the start of each night.</summary>
        public event Action<int> OnNightStarted;

        /// <summary>Fired on boss nights (every 10th night).</summary>
        public event Action<int> OnBossNight;

        /// <summary>Fired every tick with the normalized time value.</summary>
        public event Action<float> OnTimeOfDayChanged;

        /// <summary>Fired 30 seconds before night begins.</summary>
        public event Action OnNightApproaching;

        #endregion

        #region Offline Tracking

        private const string LAST_SAVE_TIME_KEY = "LastSaveTimeUtc";

        #endregion

        #region Initialization

        /// <summary>Initialize the time system from save data.</summary>
        public void Initialize(GameSaveData saveData)
        {
            if (saveData?.timeData != null)
            {
                _currentDay = Mathf.Max(1, saveData.timeData.currentDay);
                _isDay = saveData.timeData.isDay;
                _cycleTimer = saveData.timeData.cycleTimer;
            }
            else
            {
                _currentDay = 1;
                _isDay = true;
                _cycleTimer = 0f;
            }

            Debug.Log($"[TimeManager] Initialized. Day {_currentDay}, IsDay: {_isDay}");
        }

        #endregion

        #region Tick

        /// <summary>
        /// Called every second by GameManager. Advances the day/night cycle.
        /// </summary>
        public void Tick(float deltaTime)
        {
            if (_isPaused) return;

            _cycleTimer += deltaTime;
            float phaseDuration = _isDay ? _dayDuration : _nightDuration;

            // Fire time update
            OnTimeOfDayChanged?.Invoke(TimeOfDayNormalized);

            // Check for night approaching warning (30 seconds before night)
            if (_isDay && (_dayDuration - _cycleTimer) <= 30f && (_dayDuration - _cycleTimer) > 29f)
            {
                OnNightApproaching?.Invoke();
            }

            // Check for phase transition
            if (_cycleTimer >= phaseDuration)
            {
                _cycleTimer = 0f;

                if (_isDay)
                {
                    // Day → Night
                    _isDay = false;
                    OnNightStarted?.Invoke(_currentDay);

                    // Check for boss night
                    if (_currentDay % _bossInterval == 0)
                    {
                        OnBossNight?.Invoke(_currentDay);
                    }
                }
                else
                {
                    // Night → Day
                    _isDay = true;
                    _currentDay++;
                    OnDayStarted?.Invoke(_currentDay);
                }
            }
        }

        #endregion

        #region Difficulty

        /// <summary>
        /// Returns the difficulty multiplier for the current night.
        /// Scales with night number for progressive challenge.
        /// </summary>
        public float GetCurrentNightDifficulty()
        {
            // Base difficulty scales: 1.0 at night 1, increasing by 0.15 per night
            // Boss nights get a 2x multiplier on top
            float baseDifficulty = 1.0f + (_currentDay - 1) * 0.15f;

            if (IsBossNight)
            {
                baseDifficulty *= 2.0f;
            }

            return baseDifficulty;
        }

        /// <summary>
        /// Returns the expected monster count for a given night.
        /// </summary>
        public int GetExpectedMonsterCount(int nightNumber)
        {
            if (nightNumber % _bossInterval == 0) return 1; // Boss night = 1 boss
            return Mathf.Min(5 + nightNumber, 25); // 5 to 25, scales with night
        }

        #endregion

        #region Offline Duration

        /// <summary>
        /// Calculates how long the player was away since last save.
        /// </summary>
        public TimeSpan GetOfflineDuration()
        {
            string lastSaveStr = PlayerPrefs.GetString(LAST_SAVE_TIME_KEY, string.Empty);

            if (string.IsNullOrEmpty(lastSaveStr))
            {
                return TimeSpan.Zero;
            }

            if (DateTime.TryParse(lastSaveStr, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime lastSave))
            {
                TimeSpan duration = DateTime.UtcNow - lastSave;
                return duration.TotalSeconds > 0 ? duration : TimeSpan.Zero;
            }

            return TimeSpan.Zero;
        }

        /// <summary>
        /// Saves the current timestamp for offline tracking.
        /// </summary>
        public void SaveTimestamp()
        {
            PlayerPrefs.SetString(LAST_SAVE_TIME_KEY, DateTime.UtcNow.ToString("o"));
            PlayerPrefs.Save();
        }

        #endregion

        #region Pause

        /// <summary>Pause the time cycle.</summary>
        public void Pause() => _isPaused = true;

        /// <summary>Resume the time cycle.</summary>
        public void Resume() => _isPaused = false;

        #endregion

        #region Serialization

        /// <summary>Create save data from current time state.</summary>
        public TimeSaveData ToSaveData()
        {
            SaveTimestamp();
            return new TimeSaveData
            {
                currentDay = _currentDay,
                isDay = _isDay,
                cycleTimer = _cycleTimer,
                lastSaved = DateTime.UtcNow.ToString("o")
            };
        }

        #endregion

        #region Formatted Output

        /// <summary>Returns a human-readable string of the current time state.</summary>
        public string GetTimeDisplayText()
        {
            string phase = _isDay ? "Day" : "Night";
            int remaining = Mathf.CeilToInt(TimeRemainingInPhase);
            int mins = remaining / 60;
            int secs = remaining % 60;
            return $"{phase} {_currentDay} — {mins}:{secs:D2}";
        }

        #endregion

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus)
            {
                SaveTimestamp();
            }
        }

        private void OnApplicationQuit()
        {
            SaveTimestamp();
        }
    }
}
