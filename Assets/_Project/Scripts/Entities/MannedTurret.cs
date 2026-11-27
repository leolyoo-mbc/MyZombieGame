using FleshToFuel.Core;
using FleshToFuel.Data;
using UnityEngine;

namespace FleshToFuel.Entities
{
    /// <summary>
    /// Auto-firing defense turret that requires a manned survivor and base battery power.
    /// </summary>
    public class MannedTurret : MonoBehaviour
    {
        [SerializeField] private FacilityDataSO data;
        [SerializeField] private Transform turretHead;
        [SerializeField] private Transform muzzlePoint;
        [SerializeField] private Transform seatAnchor;
        [SerializeField] private LineRenderer tracerLine;

        private SurvivorAgent _assignedSurvivor;
        private float _fireCooldown;
        private float _tracerTimer;

        public bool HasSurvivor => _assignedSurvivor != null;
        public string AssignedTraitName => _assignedSurvivor != null ? _assignedSurvivor.TraitDisplayName : "None";

        public void Initialize(FacilityDataSO facilityData)
        {
            data = facilityData;
            if (tracerLine != null) tracerLine.enabled = false;
        }

        public void ConfigureAnchors(Transform head, Transform muzzle, Transform seat, LineRenderer line)
        {
            turretHead = head;
            muzzlePoint = muzzle;
            seatAnchor = seat;
            tracerLine = line;
            if (tracerLine != null) tracerLine.enabled = false;
        }

        public void AssignSurvivor(SurvivorAgent survivor)
        {
            if (survivor == null || _assignedSurvivor != null) return;
            _assignedSurvivor = survivor;
            survivor.AssignToTurret(seatAnchor != null ? seatAnchor : transform);
        }

        private void Update()
        {
            if (_tracerTimer > 0f)
            {
                _tracerTimer -= Time.deltaTime;
                if (_tracerTimer <= 0f && tracerLine != null)
                {
                    tracerLine.enabled = false;
                }
            }

            if (GameManager.Instance == null || GameManager.Instance.CurrentState != GameState.WavePhase)
                return;

            if (!HasSurvivor || GameManager.Instance.Resources == null || GameManager.Instance.Resources.IsBlackout)
                return;

            float drainPerSec = data != null ? data.batteryDrainPerSec : 0.5f;
            if (!GameManager.Instance.Resources.ConsumeBattery(drainPerSec * Time.deltaTime))
                return;

            float range = data != null ? data.range : 11f;
            ZombieAgent target = FindNearestZombie(range);
            if (target == null) return;

            if (turretHead != null)
            {
                Vector3 lookDir = target.transform.position - turretHead.position;
                lookDir.y = 0f;
                if (lookDir.sqrMagnitude > 0.001f)
                {
                    turretHead.rotation = Quaternion.LookRotation(lookDir, Vector3.up);
                }
            }

            _fireCooldown -= Time.deltaTime;
            if (_fireCooldown <= 0f)
            {
                float baseInterval = data != null ? data.fireInterval : 0.5f;
                float mult = Mathf.Max(0.2f, _assignedSurvivor.FireRateMultiplier);
                _fireCooldown = baseInterval / mult;
                FireAt(target);
            }
        }

        private ZombieAgent FindNearestZombie(float maxRange)
        {
            ZombieAgent best = null;
            float bestSqr = maxRange * maxRange;
            Vector3 myPos = transform.position;

            for (int i = ZombieAgent.AllZombies.Count - 1; i >= 0; i--)
            {
                var z = ZombieAgent.AllZombies[i];
                if (z == null || z.IsDead) continue;

                Vector3 diff = z.transform.position - myPos;
                diff.y = 0f;
                float sqr = diff.sqrMagnitude;
                if (sqr <= bestSqr)
                {
                    bestSqr = sqr;
                    best = z;
                }
            }
            return best;
        }

        private void FireAt(ZombieAgent target)
        {
            float dmg = data != null ? data.damage : 10f;
            target.TakeDamage(dmg);

            if (tracerLine != null && muzzlePoint != null)
            {
                tracerLine.enabled = true;
                tracerLine.SetPosition(0, muzzlePoint.position);
                tracerLine.SetPosition(1, target.transform.position + Vector3.up * 0.8f);
                _tracerTimer = 0.06f;
            }
        }
    }
}
