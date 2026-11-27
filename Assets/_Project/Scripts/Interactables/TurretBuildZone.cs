using FleshToFuel.Core;
using FleshToFuel.Data;
using FleshToFuel.Entities;
using FleshToFuel.Player;
using UnityEngine;

namespace FleshToFuel.Interactables
{
    /// <summary>
    /// Builds a MannedTurret for Scrap, or assigns a carried Survivor into an empty built turret.
    /// </summary>
    public class TurretBuildZone : InteractableZoneBase
    {
        [SerializeField] private FacilityDataSO turretData;
        [SerializeField] private MannedTurret turretInstance;

        public void ConfigureTurret(FacilityDataSO data, MannedTurret turret)
        {
            turretData = data;
            turretInstance = turret;
            if (turretInstance != null)
            {
                turretInstance.Initialize(turretData);
                turretInstance.gameObject.SetActive(false);
            }
            RefreshLabel();
        }

        private bool IsBuilt => turretInstance != null && turretInstance.gameObject.activeSelf;

        protected override float GetRequiredHoldTime(PlayerController player)
        {
            if (IsBuilt && player.CarriedSurvivor != null)
                return 0.25f;

            return GameManager.Instance != null && GameManager.Instance.Config != null
                ? GameManager.Instance.Config.buildHoldTime
                : 0.8f;
        }

        protected override bool CanInteract(PlayerController player)
        {
            if (!IsBuilt)
            {
                int cost = turretData != null ? turretData.scrapCost : 5;
                return GameManager.Instance != null
                    && GameManager.Instance.Resources != null
                    && GameManager.Instance.Resources.Scrap >= cost;
            }

            return !turretInstance.HasSurvivor && player.CarriedSurvivor != null;
        }

        protected override void OnInteractComplete(PlayerController player)
        {
            if (!IsBuilt)
            {
                int cost = turretData != null ? turretData.scrapCost : 5;
                if (GameManager.Instance.Resources.TrySpendScrap(cost))
                {
                    turretInstance.gameObject.SetActive(true);
                    if (player.CarriedSurvivor != null)
                    {
                        var survivor = player.ReleaseCarriedSurvivor();
                        turretInstance.AssignSurvivor(survivor);
                    }
                }
            }
            else if (!turretInstance.HasSurvivor && player.CarriedSurvivor != null)
            {
                var survivor = player.ReleaseCarriedSurvivor();
                turretInstance.AssignSurvivor(survivor);
            }
        }

        protected override void RefreshLabel()
        {
            if (zoneLabel == null) return;
            if (!IsBuilt)
            {
                int cost = turretData != null ? turretData.scrapCost : 5;
                zoneLabel.text = $"BUILD TURRET\n({cost} SCRAP)";
            }
            else if (!turretInstance.HasSurvivor)
            {
                zoneLabel.text = "TURRET\n(NEEDS CREW)";
            }
            else
            {
                zoneLabel.text = $"MANNED\n[{turretInstance.AssignedTraitName}]";
            }
        }
    }
}
