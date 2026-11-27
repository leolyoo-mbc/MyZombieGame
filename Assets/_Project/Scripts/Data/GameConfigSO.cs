using UnityEngine;

namespace FleshToFuel.Data
{
    /// <summary>
    /// Global balance and timing configuration for the FleshToFuel MVP.
    /// </summary>
    [CreateAssetMenu(fileName = "GameConfig", menuName = "FleshToFuel/GameConfig")]
    public class GameConfigSO : ScriptableObject
    {
        [Header("Base & Resources")]
        public float wallMaxHP = 100f;
        public int initialScrap = 10;
        public float initialBattery = 20f;
        public float maxBattery = 50f;
        public float escapeTargetEnergy = 100f;

        [Header("Survivors")]
        public int maxSurvivors = 4;
        public int initialSurvivors = 1;

        [Header("Player & Interaction")]
        public float playerMoveSpeed = 7.5f;
        public float pickupRadius = 2.5f;
        public float carryHoldTime = 0.5f;
        public float buildHoldTime = 0.8f;
        public float depositHoldTime = 0.4f;
        public float grindHoldTime = 1.5f;
        public float waveStartHoldTime = 1.5f;

        [Header("Wave Scaling")]
        public int baseWaveZombies = 5;
        public int zombiesPerWave = 4;
        public float spawnInterval = 0.45f;
    }
}
