using UnityEngine;

namespace FleshToFuel.Data
{
    /// <summary>
    /// Configuration for zombie stats and drops.
    /// </summary>
    [CreateAssetMenu(fileName = "WaveData", menuName = "FleshToFuel/WaveData")]
    public class WaveDataSO : ScriptableObject
    {
        public float zombieMaxHP = 30f;
        public float zombieMoveSpeed = 2.5f;
        public float wallDamagePerSec = 5f;
        public int dropBiomass = 2;
        public int dropScrap = 1;
    }
}
