using FleshToFuel.Core;
using FleshToFuel.Player;
using UnityEngine;

namespace FleshToFuel.Entities
{
    public enum PickupType
    {
        Biomass,
        Scrap
    }

    /// <summary>
    /// Dropped resource on the ground that magnetizes to the player during PrepPhase.
    /// </summary>
    public class PickupItem : MonoBehaviour
    {
        [SerializeField] private PickupType itemType = PickupType.Biomass;
        [SerializeField] private float amount = 2f;
        [SerializeField] private float magnetSpeed = 12f;

        private bool _collected;

        public void Initialize(PickupType type, float value)
        {
            itemType = type;
            amount = value;
            var rend = GetComponent<Renderer>();
            if (rend != null)
            {
                rend.material.color = type == PickupType.Biomass
                    ? new Color(0.25f, 0.9f, 0.4f, 1f)
                    : new Color(0.95f, 0.72f, 0.2f, 1f);
            }
        }

        private void Update()
        {
            if (_collected) return;
            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.PrepPhase) return;

            var player = PlayerController.Instance;
            if (player == null) return;

            float radius = GameManager.Instance.Config != null ? GameManager.Instance.Config.pickupRadius : 2.5f;
            Vector3 toPlayer = player.transform.position + Vector3.up * 0.6f - transform.position;
            float dist = toPlayer.magnitude;

            if (dist <= radius)
            {
                transform.position = Vector3.MoveTowards(transform.position, player.transform.position + Vector3.up * 0.6f, magnetSpeed * Time.deltaTime);
                if (dist <= 0.6f)
                {
                    Collect();
                }
            }
            else
            {
                transform.Rotate(0f, 60f * Time.deltaTime, 0f);
            }
        }

        private void Collect()
        {
            _collected = true;
            var res = GameManager.Instance != null ? GameManager.Instance.Resources : null;
            if (res != null)
            {
                if (itemType == PickupType.Biomass)
                    res.AddCarriedBiomass(amount);
                else
                    res.AddScrap(Mathf.RoundToInt(amount));
            }
            Destroy(gameObject);
        }
    }
}
