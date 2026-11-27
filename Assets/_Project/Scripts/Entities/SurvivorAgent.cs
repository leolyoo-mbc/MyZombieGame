using System.Collections.Generic;
using FleshToFuel.Data;
using TMPro;
using UnityEngine;

namespace FleshToFuel.Entities
{
    public enum SurvivorState
    {
        Idle,
        Carried,
        Manned
    }

    /// <summary>
    /// Represents a survivor with a random trait who can be carried, assigned to a turret, or ground into biomass.
    /// </summary>
    public class SurvivorAgent : MonoBehaviour
    {
        public static readonly List<SurvivorAgent> AllSurvivors = new List<SurvivorAgent>();

        [SerializeField] private SurvivorTraitSO trait;
        [SerializeField] private TMP_Text traitLabel;

        public SurvivorTraitSO Trait => trait;
        public SurvivorState State { get; private set; } = SurvivorState.Idle;
        public bool IsIdleAndAvailable => State == SurvivorState.Idle;

        public float FireRateMultiplier => trait != null ? trait.fireRateMultiplier : 1f;
        public float GrindBiomassAmount => trait != null ? trait.grindBiomassAmount : 15f;
        public string TraitDisplayName => trait != null ? trait.displayName : "Normal";

        private void OnEnable()
        {
            if (!AllSurvivors.Contains(this))
                AllSurvivors.Add(this);
        }

        private void OnDisable()
        {
            AllSurvivors.Remove(this);
        }

        public void Initialize(SurvivorTraitSO survivorTrait)
        {
            trait = survivorTrait;
            State = SurvivorState.Idle;
            ApplyTraitVisuals();
        }

        public void OnPickedUp(Transform carryAnchor)
        {
            State = SurvivorState.Carried;
            transform.SetParent(carryAnchor, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        public void AssignToTurret(Transform seatAnchor)
        {
            State = SurvivorState.Manned;
            transform.SetParent(seatAnchor, false);
            transform.localPosition = Vector3.zero;
            transform.localRotation = Quaternion.identity;
        }

        public void Grind()
        {
            AllSurvivors.Remove(this);
            Destroy(gameObject);
        }

        private void ApplyTraitVisuals()
        {
            if (trait == null) return;
            var rend = GetComponentInChildren<Renderer>();
            if (rend != null)
            {
                rend.material.color = trait.bodyColor;
            }
            if (traitLabel != null)
            {
                traitLabel.text = trait.displayName;
            }
        }
    }
}
