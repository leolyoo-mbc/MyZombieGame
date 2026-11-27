using FleshToFuel.Core;
using FleshToFuel.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace FleshToFuel.Interactables
{
    /// <summary>
    /// Base class for all hold-to-interact floor zones.
    /// Uses XZ distance check against PlayerController during PrepPhase and drives a radial progress ring.
    /// </summary>
    public abstract class InteractableZoneBase : MonoBehaviour
    {
        [Header("Zone Settings")]
        [SerializeField] protected float interactRadius = 1.6f;
        [SerializeField] protected float requiredHoldTime = 0.8f;

        [Header("Visuals")]
        [SerializeField] protected Image progressRing;
        [SerializeField] protected TMP_Text zoneLabel;

        private float _holdTimer;
        private bool _completedWhileInside;

        public void ConfigureVisuals(Image ring, TMP_Text label, float radius = 1.6f)
        {
            progressRing = ring;
            zoneLabel = label;
            interactRadius = radius;
            if (progressRing != null) progressRing.fillAmount = 0f;
            RefreshLabel();
        }

        protected virtual void Start()
        {
            if (progressRing != null) progressRing.fillAmount = 0f;
            RefreshLabel();
        }

        protected virtual void Update()
        {
            RefreshLabel();

            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.PrepPhase)
            {
                ResetProgress();
                return;
            }

            var player = PlayerController.Instance;
            if (player == null)
            {
                ResetProgress();
                return;
            }

            Vector3 diff = player.transform.position - transform.position;
            diff.y = 0f;
            bool isInside = diff.sqrMagnitude <= interactRadius * interactRadius;

            if (!isInside)
            {
                _completedWhileInside = false;
                ResetProgress();
                return;
            }

            if (_completedWhileInside || !CanInteract(player))
            {
                ResetProgress();
                return;
            }

            float holdTime = Mathf.Max(0.05f, GetRequiredHoldTime(player));
            _holdTimer += Time.deltaTime;
            float progress = Mathf.Clamp01(_holdTimer / holdTime);
            OnHoldProgress(progress);

            if (_holdTimer >= holdTime)
            {
                _completedWhileInside = true;
                ResetProgress();
                OnInteractComplete(player);
                RefreshLabel();
            }
        }

        protected virtual float GetRequiredHoldTime(PlayerController player) => requiredHoldTime;

        protected virtual void OnHoldProgress(float normalizedProgress)
        {
            if (progressRing != null)
            {
                progressRing.fillAmount = normalizedProgress;
            }
        }

        private void ResetProgress()
        {
            _holdTimer = 0f;
            if (progressRing != null)
            {
                progressRing.fillAmount = 0f;
            }
        }

        protected abstract bool CanInteract(PlayerController player);
        protected abstract void OnInteractComplete(PlayerController player);
        protected virtual void RefreshLabel() { }
    }
}
