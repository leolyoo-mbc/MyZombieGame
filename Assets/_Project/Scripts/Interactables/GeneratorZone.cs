using FleshToFuel.Core;
using FleshToFuel.Player;

namespace FleshToFuel.Interactables
{
    /// <summary>
    /// Deposits carried Biomass into the base defense battery.
    /// </summary>
    public class GeneratorZone : InteractableZoneBase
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
            return res != null && res.CarriedBiomass > 0f && res.BaseBattery < res.MaxBattery;
        }

        protected override void OnInteractComplete(PlayerController player)
        {
            GameManager.Instance?.Resources?.DepositBiomassToBattery();
        }

        protected override void RefreshLabel()
        {
            if (zoneLabel == null) return;
            var res = GameManager.Instance != null ? GameManager.Instance.Resources : null;
            if (res == null)
            {
                zoneLabel.text = "BATTERY";
                return;
            }
            zoneLabel.text = $"BATTERY\n{res.BaseBattery:F0}/{res.MaxBattery:F0}";
        }
    }
}
