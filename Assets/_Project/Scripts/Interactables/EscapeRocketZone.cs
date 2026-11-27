using FleshToFuel.Core;
using FleshToFuel.Player;

namespace FleshToFuel.Interactables
{
    /// <summary>
    /// Deposits carried Biomass into the Escape Rocket toward the 100% victory goal.
    /// </summary>
    public class EscapeRocketZone : InteractableZoneBase
    {
        protected override float GetRequiredHoldTime(PlayerController player)
        {
            return GameManager.Instance != null && GameManager.Instance.Config != null
                ? GameManager.Instance.Config.depositHoldTime
                : 0.4f;
        }

        protected override bool CanInteract(PlayerController player)
        {
            var res = GameManager.Instance != null ? GameManager.Instance.Resources : null;
            return res != null && res.CarriedBiomass > 0f && res.EscapeEnergy < res.EscapeTarget;
        }

        protected override void OnInteractComplete(PlayerController player)
        {
            GameManager.Instance?.Resources?.DepositBiomassToEscape();
        }

        protected override void RefreshLabel()
        {
            if (zoneLabel == null) return;
            var res = GameManager.Instance != null ? GameManager.Instance.Resources : null;
            if (res == null)
            {
                zoneLabel.text = "ROCKET";
                return;
            }
            zoneLabel.text = $"ESCAPE\n{res.EscapeEnergy:F0}%";
        }
    }
}
