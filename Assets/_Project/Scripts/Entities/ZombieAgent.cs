using System.Collections.Generic;
using FleshToFuel.Core;
using FleshToFuel.Data;
using UnityEngine;

namespace FleshToFuel.Entities
{
    /// <summary>
    /// Enemy zombie that marches toward the square base perimeter, damages BaseHealth, and drops Biomass + Scrap.
    /// </summary>
    public class ZombieAgent : MonoBehaviour
    {
        public static readonly List<ZombieAgent> AllZombies = new List<ZombieAgent>();

        [SerializeField] private WaveDataSO waveData;
        [SerializeField] private float baseHalfExtent = 6.3f;

        private float _currentHP;
        private Renderer _renderer;
        private Color _baseColor = new Color(0.55f, 0.22f, 0.24f, 1f);
        private float _flashTimer;

        public bool IsDead { get; private set; }

        private void OnEnable()
        {
            if (!AllZombies.Contains(this))
                AllZombies.Add(this);
        }

        private void OnDisable()
        {
            AllZombies.Remove(this);
        }

        public void Initialize(WaveDataSO data, float wallHalfExtent)
        {
            waveData = data;
            baseHalfExtent = wallHalfExtent;
            _currentHP = waveData != null ? waveData.zombieMaxHP : 30f;
            IsDead = false;
            _renderer = GetComponentInChildren<Renderer>();
            if (_renderer != null)
            {
                _renderer.material.color = _baseColor;
            }
        }

        private void Update()
        {
            if (IsDead) return;
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.WavePhase) return;

            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.deltaTime;
                if (_flashTimer <= 0f && _renderer != null)
                {
                    _renderer.material.color = _baseColor;
                }
            }

            Vector3 pos = transform.position;
            Vector3 clampedTarget = new Vector3(
                Mathf.Clamp(pos.x, -baseHalfExtent, baseHalfExtent),
                0f,
                Mathf.Clamp(pos.z, -baseHalfExtent, baseHalfExtent)
            );

            Vector3 toWall = clampedTarget - pos;
            toWall.y = 0f;
            float dist = toWall.magnitude;

            if (dist > 0.35f)
            {
                float speed = waveData != null ? waveData.zombieMoveSpeed : 2.5f;
                Vector3 dir = toWall / dist;
                transform.position += dir * (speed * Time.deltaTime);
                transform.rotation = Quaternion.LookRotation(dir, Vector3.up);
            }
            else
            {
                float dps = waveData != null ? waveData.wallDamagePerSec : 5f;
                GameManager.Instance.BaseHealth?.TakeDamage(dps * Time.deltaTime);
            }
        }

        public void TakeDamage(float amount)
        {
            if (IsDead) return;
            _currentHP -= amount;

            if (_renderer != null)
            {
                _renderer.material.color = Color.white;
                _flashTimer = 0.08f;
            }

            if (_currentHP <= 0f)
            {
                Die();
            }
        }

        private void Die()
        {
            IsDead = true;
            AllZombies.Remove(this);
            SpawnDrops();
            Destroy(gameObject);
        }

        private void SpawnDrops()
        {
            int bio = waveData != null ? waveData.dropBiomass : 2;
            int scrap = waveData != null ? waveData.dropScrap : 1;

            CreatePickup(PickupType.Biomass, bio, transform.position + new Vector3(-0.35f, 0.35f, 0f));
            CreatePickup(PickupType.Scrap, scrap, transform.position + new Vector3(0.35f, 0.35f, 0f));
        }

        private void CreatePickup(PickupType type, float value, Vector3 pos)
        {
            var go = GameObject.CreatePrimitive(type == PickupType.Biomass ? PrimitiveType.Sphere : PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.name = type == PickupType.Biomass ? "Pickup_Biomass" : "Pickup_Scrap";
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.45f;
            var item = go.AddComponent<PickupItem>();
            item.Initialize(type, value);
        }
    }
}
