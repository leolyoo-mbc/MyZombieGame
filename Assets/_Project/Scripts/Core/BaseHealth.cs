using System;
using FleshToFuel.Data;
using UnityEngine;

namespace FleshToFuel.Core
{
    /// <summary>
    /// Tracks base wall integrity and fires events on damage, heal, or destruction.
    /// </summary>
    public class BaseHealth : MonoBehaviour
    {
        [SerializeField] private GameConfigSO config;

        public float CurrentHP { get; private set; }
        public float MaxHP => config != null ? config.wallMaxHP : 100f;

        public event Action<float, float> OnHealthChanged;
        public event Action OnBaseDestroyed;

        private bool _isDestroyed;

        public void Initialize(GameConfigSO gameConfig)
        {
            config = gameConfig;
            ResetHealth();
        }

        public void ResetHealth()
        {
            _isDestroyed = false;
            CurrentHP = MaxHP;
            OnHealthChanged?.Invoke(CurrentHP, MaxHP);
        }

        public void TakeDamage(float amount)
        {
            if (_isDestroyed || amount <= 0f) return;

            CurrentHP = Mathf.Max(0f, CurrentHP - amount);
            OnHealthChanged?.Invoke(CurrentHP, MaxHP);

            if (CurrentHP <= 0f)
            {
                _isDestroyed = true;
                OnBaseDestroyed?.Invoke();
            }
        }

        public void Heal(float amount)
        {
            if (_isDestroyed || amount <= 0f) return;

            CurrentHP = Mathf.Min(MaxHP, CurrentHP + amount);
            OnHealthChanged?.Invoke(CurrentHP, MaxHP);
        }
    }
}
