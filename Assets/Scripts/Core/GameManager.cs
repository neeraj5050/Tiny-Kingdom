using System;
using System.Collections;
using UnityEngine;

namespace TinyKingdom.Core
{
    /// <summary>
    /// Represents the current state of the game.
    /// </summary>
    public enum GameState
    {
        MainMenu,
        Playing,
        Paused,
        Night,
        Boss,
        Loading
    }

    /// <summary>
    /// Master controller singleton for Tiny Kingdom Manager.
    /// Manages game state, initializes all managers, and runs the main game loop.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        #region Singleton

        private static GameManager _instance;

        /// <summary>
        /// Global singleton instance of the GameManager.
        /// </summary>
        public static GameManager Instance
        {
            get
            {
                if (_instance == null)
                {
                    Debug.LogError("[GameManager] Instance is null! Make sure GameManager exists in the scene.");
                }
                return _instance;
            }
        }

        #endregion

        #region Events

        /// <summary>Fired whenever the game state changes.</summary>
        public event Action<GameState, GameState> OnGameStateChanged;

        /// <summary>Fired at the start of each new day.</summary>
        public event Action<int> OnDayStarted;

        /// <summary>Fired at the start of each new night.</summary>
        public event Action<int> OnNightStarted;

        /// <summary>Fired on boss nights (every 10th night).</summary>
        public event Action<int> OnBossNight;

        /// <summary>Fired every game tick (once per second).</summary>
        public event Action OnTick;

        #endregion

        #region Manager References

        [Header("Manager References")]
        [SerializeField] private ResourceManager _resourceManager;
        [SerializeField] private TimeManager _timeManager;
        [SerializeField] private SaveManager _saveManager;

        /// <summary>Access the Resource Manager.</summary>
        public ResourceManager Resources => _resourceManager;

        /// <summary>Access the Time Manager.</summary>
        public TimeManager Time => _timeManager;

        /// <summary>Access the Save Manager.</summary>
        public SaveManager Save => _saveManager;

        // These will be added in later phases
        // public PopulationManager Population { get; private set; }
        // public CombatManager Combat { get; private set; }
        // public HeroManager Heroes { get; private set; }
        // public ResearchManager Research { get; private set; }
        // public MapManager Map { get; private set; }
        // public QuestManager Quests { get; private set; }

        #endregion

        #region State

        [Header("Game State")]
        [SerializeField] private GameState _currentState = GameState.Loading;

        /// <summary>The current game state.</summary>
        public GameState CurrentState => _currentState;

        /// <summary>Whether the game is currently in an active play state.</summary>
        public bool IsPlaying => _currentState == GameState.Playing || _currentState == GameState.Night || _currentState == GameState.Boss;

        #endregion

        #region Configuration

        [Header("Configuration")]
        [Tooltip("Interval in seconds between production ticks.")]
        [SerializeField] private float _tickInterval = 1.0f;

        [Tooltip("Enable debug logging for game state changes.")]
        [SerializeField] private bool _debugMode = true;

        #endregion

        #region Unity Lifecycle

        private void Awake()
        {
            // Singleton setup
            if (_instance != null && _instance != this)
            {
                Debug.LogWarning("[GameManager] Duplicate instance found. Destroying this one.");
                Destroy(gameObject);
                return;
            }

            _instance = this;
            DontDestroyOnLoad(gameObject);

            Log("GameManager initialized.");
        }

        private void Start()
        {
            InitializeGame();
        }

        private void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && IsPlaying)
            {
                // App going to background — save immediately
                _saveManager?.SaveGame();
                Log("Game saved on app pause.");
            }
            else if (!pauseStatus && IsPlaying)
            {
                // App resuming — calculate offline rewards
                HandleOfflineRewards();
            }
        }

        private void OnApplicationQuit()
        {
            if (IsPlaying)
            {
                _saveManager?.SaveGame();
                Log("Game saved on quit.");
            }
        }

        #endregion

        #region Initialization

        /// <summary>
        /// Initialize all game systems and start the game loop.
        /// </summary>
        private void InitializeGame()
        {
            Log("Initializing game systems...");
            ChangeState(GameState.Loading);

            // Auto-find managers if not assigned in inspector
            if (_resourceManager == null) _resourceManager = FindAnyObjectByType<ResourceManager>();
            if (_timeManager == null) _timeManager = FindAnyObjectByType<TimeManager>();
            if (_saveManager == null) _saveManager = FindAnyObjectByType<SaveManager>();

            // Validate managers
            ValidateManagers();

            // Load save data
            GameSaveData saveData = _saveManager.LoadGame();

            // Initialize managers with save data
            _resourceManager.Initialize(saveData);
            _timeManager.Initialize(saveData);

            // Subscribe to time events
            _timeManager.OnDayStarted += HandleDayStarted;
            _timeManager.OnNightStarted += HandleNightStarted;
            _timeManager.OnBossNight += HandleBossNight;

            // Calculate offline rewards
            HandleOfflineRewards();

            // Start the game
            ChangeState(GameState.Playing);

            // Begin the main game loop
            StartCoroutine(GameLoopCoroutine());

            Log("Game initialization complete. Day " + _timeManager.CurrentDay);
        }

        /// <summary>
        /// Validates that all required managers are present.
        /// </summary>
        private void ValidateManagers()
        {
            if (_resourceManager == null) Debug.LogError("[GameManager] ResourceManager not found!");
            if (_timeManager == null) Debug.LogError("[GameManager] TimeManager not found!");
            if (_saveManager == null) Debug.LogError("[GameManager] SaveManager not found!");
        }

        #endregion

        #region Game Loop

        /// <summary>
        /// Main game loop coroutine. Ticks every second for production updates.
        /// </summary>
        private IEnumerator GameLoopCoroutine()
        {
            WaitForSeconds tickWait = new WaitForSeconds(_tickInterval);

            while (true)
            {
                if (IsPlaying)
                {
                    Tick();
                }

                yield return tickWait;
            }
        }

        /// <summary>
        /// Called every tick interval. Updates all production and time systems.
        /// </summary>
        private void Tick()
        {
            // Update time system
            _timeManager.Tick(_tickInterval);

            // Update resource production
            _resourceManager.Tick(_tickInterval);

            // Notify all subscribers
            OnTick?.Invoke();
        }

        #endregion

        #region State Management

        /// <summary>
        /// Changes the game state and fires the OnGameStateChanged event.
        /// </summary>
        /// <param name="newState">The new game state to transition to.</param>
        public void ChangeState(GameState newState)
        {
            if (_currentState == newState) return;

            GameState previousState = _currentState;
            _currentState = newState;

            Log($"State changed: {previousState} → {newState}");
            OnGameStateChanged?.Invoke(previousState, newState);
        }

        /// <summary>
        /// Pauses or unpauses the game.
        /// </summary>
        public void TogglePause()
        {
            if (_currentState == GameState.Paused)
            {
                ChangeState(GameState.Playing);
                UnityEngine.Time.timeScale = 1f;
            }
            else if (_currentState == GameState.Playing)
            {
                ChangeState(GameState.Paused);
                UnityEngine.Time.timeScale = 0f;
            }
        }

        #endregion

        #region Event Handlers

        private void HandleDayStarted(int dayNumber)
        {
            Log($"Day {dayNumber} started.");
            ChangeState(GameState.Playing);
            OnDayStarted?.Invoke(dayNumber);
        }

        private void HandleNightStarted(int nightNumber)
        {
            Log($"Night {nightNumber} started.");
            ChangeState(GameState.Night);
            OnNightStarted?.Invoke(nightNumber);
        }

        private void HandleBossNight(int nightNumber)
        {
            Log($"BOSS NIGHT {nightNumber}!");
            ChangeState(GameState.Boss);
            OnBossNight?.Invoke(nightNumber);
        }

        #endregion

        #region Offline Rewards

        /// <summary>
        /// Calculates and distributes offline rewards based on time away.
        /// </summary>
        private void HandleOfflineRewards()
        {
            if (_timeManager == null || _resourceManager == null) return;

            TimeSpan offlineDuration = _timeManager.GetOfflineDuration();

            if (offlineDuration.TotalMinutes < 1)
            {
                Log("Offline duration too short for rewards.");
                return;
            }

            var rewards = _resourceManager.GetOfflineRewards(offlineDuration);

            if (rewards != null && rewards.Count > 0)
            {
                Log($"Offline for {offlineDuration.TotalMinutes:F0} minutes. Distributing rewards...");

                // Apply rewards
                foreach (var reward in rewards)
                {
                    _resourceManager.AddResource(reward.Key, reward.Value);
                }

                // TODO: Show offline reward popup UI (Phase 2)
                // OfflineRewardUI.Show(rewards, offlineDuration);
            }
        }

        #endregion

        #region Auto Save

        /// <summary>
        /// Starts the auto-save coroutine. Called once during initialization.
        /// </summary>
        private IEnumerator AutoSaveCoroutine()
        {
            WaitForSeconds saveInterval = new WaitForSeconds(60f);

            while (true)
            {
                yield return saveInterval;

                if (IsPlaying)
                {
                    _saveManager?.SaveGame();
                    Log("Auto-save complete.");
                }
            }
        }

        #endregion

        #region Public API

        /// <summary>
        /// Starts a new game, resetting all progress.
        /// </summary>
        public void StartNewGame()
        {
            _saveManager.DeleteSave(confirmed: true);
            GameSaveData freshData = new GameSaveData();
            _resourceManager.Initialize(freshData);
            _timeManager.Initialize(freshData);
            ChangeState(GameState.Playing);
            Log("New game started.");
        }

        /// <summary>
        /// Returns the total play time as a formatted string.
        /// </summary>
        public string GetPlayTimeFormatted()
        {
            return $"Day {_timeManager.CurrentDay}";
        }

        #endregion

        #region Debug

        private void Log(string message)
        {
            if (_debugMode)
            {
                Debug.Log($"[GameManager] {message}");
            }
        }

        #endregion
    }
}
