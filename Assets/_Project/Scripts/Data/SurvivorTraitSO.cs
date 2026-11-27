using UnityEngine;

namespace FleshToFuel.Data
{
    /// <summary>
    /// Defines a survivor's specialization when manning a facility or being ground into biomass.
    /// </summary>
    [CreateAssetMenu(fileName = "SurvivorTrait", menuName = "FleshToFuel/SurvivorTrait")]
    public class SurvivorTraitSO : ScriptableObject
    {
        public string traitId = "Normal";
        public string displayName = "Normal";
        [Tooltip("Multiplier applied to turret fire rate (>1 = faster).")]
        public float fireRateMultiplier = 1f;
        [Tooltip("Biomass gained when ground in the Biomass Grinder.")]
        public float grindBiomassAmount = 15f;
        public Color bodyColor = new Color(0.25f, 0.72f, 0.92f, 1f);
    }
}
