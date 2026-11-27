using System.Collections;
using FleshToFuel.Core;
using FleshToFuel.Data;
using TMPro;
using UnityEngine;

namespace FleshToFuel.Entities
{
    /// <summary>
    /// Spawns zombies from 4 cardinal directions during WavePhase and rewards survivors after waves.
    /// </summary>
    public class WaveSpawner : MonoBehaviour
    {
        [SerializeField] private GameConfigSO config;
        [SerializeField] private WaveDataSO waveData;
        [SerializeField] private SurvivorTraitSO[] availableTraits;
        [SerializeField] private float spawnDistance = 17f;
        [SerializeField] private float wallHalfExtent = 8.3f;

        public void Configure(GameConfigSO gameConfig, WaveDataSO wData, SurvivorTraitSO[] traits)
        {
            config = gameConfig;
            waveData = wData;
            availableTraits = traits;
        }

        private void OnEnable()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnStateChanged += HandleStateChanged;
        }

        private void OnDisable()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
        }

        private void Start()
        {
            int initial = config != null ? config.initialSurvivors : 1;
            for (int i = 0; i < initial; i++)
            {
                SpawnSurvivor(new Vector3(-2.5f + i * 2f, 0f, -2.5f));
            }
        }

        private void HandleStateChanged(GameState state)
        {
            if (state == GameState.WavePhase)
            {
                StartCoroutine(RunWaveRoutine());
            }
            else if (state != GameState.PrepPhase)
            {
                StopAllCoroutines();
            }
        }

        private IEnumerator RunWaveRoutine()
        {
            int wave = GameManager.Instance.CurrentWave;
            int baseCount = config != null ? config.baseWaveZombies : 5;
            int perWave = config != null ? config.zombiesPerWave : 4;
            float interval = config != null ? config.spawnInterval : 0.45f;

            int totalToSpawn = baseCount + wave * perWave;
            for (int i = 0; i < totalToSpawn; i++)
            {
                if (GameManager.Instance.CurrentState != GameState.WavePhase) yield break;
                SpawnZombie(i % 4);
                yield return new WaitForSeconds(interval);
            }

            while (GameManager.Instance.CurrentState == GameState.WavePhase && ZombieAgent.AllZombies.Count > 0)
            {
                yield return null;
            }

            if (GameManager.Instance.CurrentState == GameState.WavePhase)
            {
                TrySpawnPostWaveSurvivor();
                GameManager.Instance.CompleteWave();
            }
        }

        private void SpawnZombie(int dirIndex)
        {
            float jitter = Random.Range(-3.5f, 3.5f);
            Vector3 spawnPos = dirIndex switch
            {
                0 => new Vector3(jitter, 0f, spawnDistance),
                1 => new Vector3(jitter, 0f, -spawnDistance),
                2 => new Vector3(spawnDistance, 0f, jitter),
                _ => new Vector3(-spawnDistance, 0f, jitter)
            };

            var root = new GameObject("Zombie");
            root.transform.position = spawnPos;

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            body.transform.localScale = new Vector3(0.75f, 0.9f, 0.75f);

            var agent = root.AddComponent<ZombieAgent>();
            agent.Initialize(waveData, wallHalfExtent);
        }

        private void TrySpawnPostWaveSurvivor()
        {
            int max = config != null ? config.maxSurvivors : 4;
            if (SurvivorAgent.AllSurvivors.Count >= max) return;

            Vector3 pos = new Vector3(Random.Range(-3.5f, 3.5f), 0f, Random.Range(-3.5f, 3.5f));
            SpawnSurvivor(pos);
        }

        private void SpawnSurvivor(Vector3 pos)
        {
            var root = new GameObject("Survivor");
            root.transform.position = pos;

            var body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(root.transform, false);
            body.transform.localPosition = new Vector3(0f, 0.75f, 0f);
            body.transform.localScale = new Vector3(0.6f, 0.75f, 0.6f);

            var canvasGo = new GameObject("LabelCanvas");
            canvasGo.transform.SetParent(root.transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, 1.9f, 0f);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvasGo.transform.localScale = Vector3.one * 0.015f;
            canvasGo.transform.rotation = Quaternion.Euler(50f, 0f, 0f);

            var textGo = new GameObject("TraitText");
            textGo.transform.SetParent(canvasGo.transform, false);
            var tmp = textGo.AddComponent<TextMeshProUGUI>();
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.fontSize = 26f;
            tmp.color = Color.white;
            var rect = tmp.rectTransform;
            rect.sizeDelta = new Vector2(220f, 50f);

            var agent = root.AddComponent<SurvivorAgent>();
            var field = typeof(SurvivorAgent).GetField("traitLabel", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
            field?.SetValue(agent, tmp);

            SurvivorTraitSO picked = (availableTraits != null && availableTraits.Length > 0)
                ? availableTraits[Random.Range(0, availableTraits.Length)]
                : null;
            agent.Initialize(picked);
        }
    }
}
