using System;
using FleshToFuel.Data;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace FleshToFuel.Core
{
    /// <summary>
    /// Coordinates the PrepPhase <-> WavePhase loop, timeScale speed controls, and Victory/Defeat transitions.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("References")]
        [SerializeField] private GameConfigSO config;
        [SerializeField] private ResourceManager resourceManager;
        [SerializeField] private BaseHealth baseHealth;

        public GameConfigSO Config => config;
        public ResourceManager Resources => resourceManager;
        public BaseHealth BaseHealth => baseHealth;

        public GameState CurrentState { get; private set; } = GameState.PrepPhase;
        public int CurrentWave { get; private set; } = 1;
        public float WaveSpeedMultiplier { get; private set; } = 1f;

        public event Action<GameState> OnStateChanged;
        public event Action<int> OnWaveChanged;
        public event Action<float> OnSpeedChanged;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void Start()
        {
            Time.timeScale = 1f;

            if (resourceManager != null)
            {
                resourceManager.Initialize(config);
                resourceManager.OnEscapeFullyCharged += HandleEscapeCharged;
            }

            if (baseHealth != null)
            {
                baseHealth.Initialize(config);
                baseHealth.OnBaseDestroyed += HandleBaseDestroyed;
            }

            SetState(GameState.PrepPhase);
            OnWaveChanged?.Invoke(CurrentWave);
            OnSpeedChanged?.Invoke(WaveSpeedMultiplier);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            if (resourceManager != null)
                resourceManager.OnEscapeFullyCharged -= HandleEscapeCharged;
            if (baseHealth != null)
                baseHealth.OnBaseDestroyed -= HandleBaseDestroyed;
        }

        public void Configure(GameConfigSO gameConfig, ResourceManager resMgr, BaseHealth health)
        {
            config = gameConfig;
            resourceManager = resMgr;
            baseHealth = health;
        }

        public void StartWave()
        {
            if (CurrentState != GameState.PrepPhase) return;
            SetState(GameState.WavePhase);
            Time.timeScale = WaveSpeedMultiplier;
        }

        public void CompleteWave()
        {
            if (CurrentState != GameState.WavePhase) return;
            CurrentWave++;
            Time.timeScale = 1f;
            OnWaveChanged?.Invoke(CurrentWave);
            SetState(GameState.PrepPhase);
        }

        public void SetWaveSpeed(float multiplier)
        {
            WaveSpeedMultiplier = Mathf.Clamp(multiplier, 1f, 3f);
            if (CurrentState == GameState.WavePhase)
            {
                Time.timeScale = WaveSpeedMultiplier;
            }
            OnSpeedChanged?.Invoke(WaveSpeedMultiplier);
        }

        public void RestartGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void HandleEscapeCharged()
        {
            if (CurrentState == GameState.Victory || CurrentState == GameState.Defeat) return;
            Time.timeScale = 1f;
            SetState(GameState.Victory);
        }

        private void HandleBaseDestroyed()
        {
            if (CurrentState == GameState.Victory || CurrentState == GameState.Defeat) return;
            Time.timeScale = 1f;
            SetState(GameState.Defeat);
        }

        private void SetState(GameState next)
        {
            if (CurrentState == next && next != GameState.PrepPhase) return;
            CurrentState = next;
            OnStateChanged?.Invoke(CurrentState);
        }
    }
}
