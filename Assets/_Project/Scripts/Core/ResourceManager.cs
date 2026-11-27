using System;
using FleshToFuel.Data;
using UnityEngine;

namespace FleshToFuel.Core
{
    /// <summary>
    /// Central resource store for Scrap, Carried Biomass, Base Battery, and Escape Rocket Energy.
    /// </summary>
    public class ResourceManager : MonoBehaviour
    {
        [SerializeField] private GameConfigSO config;

        public int Scrap { get; private set; }
        public float CarriedBiomass { get; private set; }
        public float BaseBattery { get; private set; }
        public float MaxBattery => config != null ? config.maxBattery : 50f;
        public float EscapeEnergy { get; private set; }
        public float EscapeTarget => config != null ? config.escapeTargetEnergy : 100f;
        public bool IsBlackout => BaseBattery <= 0.001f;

        public event Action OnResourcesChanged;
        public event Action<bool> OnBlackoutChanged;
        public event Action OnEscapeFullyCharged;

        private bool _wasBlackout;
        private bool _escapeTriggered;

        public void Initialize(GameConfigSO gameConfig)
        {
            config = gameConfig;
            Scrap = config.initialScrap;
            CarriedBiomass = 0f;
            BaseBattery = config.initialBattery;
            EscapeEnergy = 0f;
            _wasBlackout = IsBlackout;
            _escapeTriggered = false;
            NotifyAll();
        }

        public void AddScrap(int amount)
        {
            if (amount <= 0) return;
            Scrap += amount;
            OnResourcesChanged?.Invoke();
        }

        public bool TrySpendScrap(int amount)
        {
            if (amount <= 0 || Scrap < amount) return false;
            Scrap -= amount;
            OnResourcesChanged?.Invoke();
            return true;
        }

        public void AddCarriedBiomass(float amount)
        {
            if (amount <= 0f) return;
            CarriedBiomass += amount;
            OnResourcesChanged?.Invoke();
        }

        /// <summary>
        /// Transfers all carried biomass into the base defense battery.
        /// Returns the amount actually deposited.
        /// </summary>
        public float DepositBiomassToBattery()
        {
            if (CarriedBiomass <= 0f) return 0f;
            float space = MaxBattery - BaseBattery;
            if (space <= 0f) return 0f;

            float deposited = Mathf.Min(CarriedBiomass, space);
            CarriedBiomass -= deposited;
            BaseBattery += deposited;
            CheckBlackoutTransition();
            OnResourcesChanged?.Invoke();
            return deposited;
        }

        /// <summary>
        /// Transfers all carried biomass into the Escape Rocket.
        /// </summary>
        public float DepositBiomassToEscape()
        {
            if (CarriedBiomass <= 0f || _escapeTriggered) return 0f;
            float space = EscapeTarget - EscapeEnergy;
            if (space <= 0f) return 0f;

            float deposited = Mathf.Min(CarriedBiomass, space);
            CarriedBiomass -= deposited;
            EscapeEnergy += deposited;
            OnResourcesChanged?.Invoke();

            if (EscapeEnergy >= EscapeTarget - 0.001f)
            {
                EscapeEnergy = EscapeTarget;
                _escapeTriggered = true;
                OnEscapeFullyCharged?.Invoke();
            }

            return deposited;
        }

        public bool ConsumeBattery(float amount)
        {
            if (BaseBattery <= 0f)
            {
                CheckBlackoutTransition();
                return false;
            }

            BaseBattery = Mathf.Max(0f, BaseBattery - amount);
            CheckBlackoutTransition();
            OnResourcesChanged?.Invoke();
            return BaseBattery > 0f;
        }

        private void CheckBlackoutTransition()
        {
            bool nowBlackout = IsBlackout;
            if (nowBlackout != _wasBlackout)
            {
                _wasBlackout = nowBlackout;
                OnBlackoutChanged?.Invoke(nowBlackout);
            }
        }

        private void NotifyAll()
        {
            OnResourcesChanged?.Invoke();
            OnBlackoutChanged?.Invoke(IsBlackout);
        }
    }
}
