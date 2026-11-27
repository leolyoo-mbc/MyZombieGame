using FleshToFuel.Core;
using FleshToFuel.Player;

namespace FleshToFuel.Interactables
{
    /// <summary>
    /// Grinds a carried Survivor into a large burst of Biomass after a longer warning hold.
    /// </summary>
    public class GrinderZone : InteractableZoneBase
    {
        protected override float GetRequiredHoldTime(PlayerController player)
        {
            return GameManager.Instance != null && GameManager.Instance.Config != null
                ? GameManager.Instance.Config.grindHoldTime
                : 1.5f;
        }

        protected override bool CanInteract(PlayerController player)
        {
            return player.CarriedSurvivor != null;
        }

        protected override void OnInteractComplete(PlayerController player)
        {
            var survivor = player.ReleaseCarriedSurvivor();
            if (survivor == null) return;

            float biomass = survivor.GrindBiomassAmount;
            survivor.Grind();
            GameManager.Instance?.Resources?.AddCarriedBiomass(biomass);
        }

        protected override void RefreshLabel()
        {
            if (zoneLabel == null) return;
            var player = PlayerController.Instance;
            if (player != null && player.CarriedSurvivor != null)
            {
                zoneLabel.text = $"GRIND CREW!\n(+{player.CarriedSurvivor.GrindBiomassAmount:F0} BIO)";
            }
            else
            {
                zoneLabel.text = "GRINDER\n(SACRIFICE)";
            }
        }
    }
}
