using FleshToFuel.Core;
using FleshToFuel.Player;

namespace FleshToFuel.Interactables
{
    /// <summary>
    /// Starts the next WavePhase when the player holds on this pad.
    /// </summary>
    public class WaveStartZone : InteractableZoneBase
    {
        protected override float GetRequiredHoldTime(PlayerController player)
        {
            return GameManager.Instance != null && GameManager.Instance.Config != null
                ? GameManager.Instance.Config.waveStartHoldTime
                : 1.5f;
        }

        protected override bool CanInteract(PlayerController player)
        {
            return GameManager.Instance != null && GameManager.Instance.CurrentState == GameState.PrepPhase;
        }

        protected override void OnInteractComplete(PlayerController player)
        {
            GameManager.Instance?.StartWave();
        }

        protected override void RefreshLabel()
        {
            if (zoneLabel == null) return;
            int wave = GameManager.Instance != null ? GameManager.Instance.CurrentWave : 1;
            zoneLabel.text = $"START WAVE {wave}";
        }
    }
}
