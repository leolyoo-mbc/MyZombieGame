using UnityEngine;

namespace FleshToFuel.Data
{
    /// <summary>
    /// Configuration for buildable manned facilities (e.g., Manned Turret).
    /// </summary>
    [CreateAssetMenu(fileName = "FacilityData", menuName = "FleshToFuel/FacilityData")]
    public class FacilityDataSO : ScriptableObject
    {
        public string facilityName = "Manned Turret";
        public int scrapCost = 5;
        public float batteryDrainPerSec = 0.5f;
        public float damage = 10f;
        public float fireInterval = 0.5f;
        public float range = 11f;
    }
}
