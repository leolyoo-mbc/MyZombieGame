using System.Collections.Generic;
using FleshToFuel.Core;
using FleshToFuel.Data;
using FleshToFuel.Entities;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace FleshToFuel.Player
{
    /// <summary>
    /// One-stick WASD/Arrow/Gamepad player controller with quarter-view camera alignment,
    /// magnet pickup stacking, and survivor carrying.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        [Header("References")]
        [SerializeField] private GameConfigSO config;
        [SerializeField] private Transform stackAnchor;
        [SerializeField] private Transform carryAnchor;
        [SerializeField] private Image carryProgressRing;

        private CharacterController _cc;
        private InputAction _moveAction;
        private Vector3 _safeSpot = Vector3.zero;

        private readonly List<GameObject> _biomassStackVisuals = new List<GameObject>();
        private SurvivorAgent _pickupCandidate;
        private float _pickupTimer;

        public SurvivorAgent CarriedSurvivor { get; private set; }

        private void Awake()
        {
            Instance = this;
            _cc = GetComponent<CharacterController>();

            _moveAction = new InputAction("Move", InputActionType.Value);
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/w")
                .With("Down", "<Keyboard>/s")
                .With("Left", "<Keyboard>/a")
                .With("Right", "<Keyboard>/d");
            _moveAction.AddCompositeBinding("2DVector")
                .With("Up", "<Keyboard>/upArrow")
                .With("Down", "<Keyboard>/downArrow")
                .With("Left", "<Keyboard>/leftArrow")
                .With("Right", "<Keyboard>/rightArrow");
            _moveAction.AddBinding("<Gamepad>/leftStick");
        }

        private void OnEnable()
        {
            _moveAction?.Enable();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged += HandleStateChanged;
            }
        }

        private void OnDisable()
        {
            _moveAction?.Disable();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnStateChanged -= HandleStateChanged;
            }
        }

        private void Start()
        {
            if (GameManager.Instance != null && GameManager.Instance.Resources != null)
            {
                GameManager.Instance.Resources.OnResourcesChanged += SyncBiomassStackVisuals;
            }
            if (carryProgressRing != null)
            {
                carryProgressRing.fillAmount = 0f;
            }
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null && GameManager.Instance.Resources != null)
            {
                GameManager.Instance.Resources.OnResourcesChanged -= SyncBiomassStackVisuals;
            }
        }

        public void Configure(GameConfigSO gameConfig, Transform stack, Transform carry, Image ring, Vector3 safeSpot)
        {
            config = gameConfig;
            stackAnchor = stack;
            carryAnchor = carry;
            carryProgressRing = ring;
            _safeSpot = safeSpot;
        }

        private void Update()
        {
            if (GameManager.Instance == null) return;

            var state = GameManager.Instance.CurrentState;
            if (state == GameState.WavePhase)
            {
                MoveTowardSafeSpot();
                ResetSurvivorPickupProgress();
                return;
            }

            if (state != GameState.PrepPhase)
            {
                ResetSurvivorPickupProgress();
                return;
            }

            HandleMovement();
            HandleSurvivorPickup();
        }

        private void HandleMovement()
        {
            Vector2 input = _moveAction.ReadValue<Vector2>();
            if (input.sqrMagnitude < 0.01f) return;

            Vector3 moveDir = GetCameraRelativeDirection(input);
            float speed = config != null ? config.playerMoveSpeed : 7.5f;

            _cc.Move(moveDir * (speed * Time.deltaTime));

            // Keep player grounded on Y = 0 plane
            if (Mathf.Abs(transform.position.y) > 0.05f)
            {
                Vector3 pos = transform.position;
                pos.y = 0f;
                transform.position = pos;
            }

            if (moveDir.sqrMagnitude > 0.001f)
            {
                Quaternion targetRot = Quaternion.LookRotation(moveDir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 14f * Time.deltaTime);
            }
        }

        private Vector3 GetCameraRelativeDirection(Vector2 input)
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                return new Vector3(input.x, 0f, input.y).normalized;
            }

            Vector3 camFwd = cam.transform.forward;
            camFwd.y = 0f;
            camFwd.Normalize();

            Vector3 camRight = cam.transform.right;
            camRight.y = 0f;
            camRight.Normalize();

            Vector3 dir = camFwd * input.y + camRight * input.x;
            return dir.sqrMagnitude > 1f ? dir.normalized : dir;
        }

        private void MoveTowardSafeSpot()
        {
            Vector3 toSafe = _safeSpot - transform.position;
            toSafe.y = 0f;
            if (toSafe.magnitude < 0.15f) return;

            float speed = config != null ? config.playerMoveSpeed : 7.5f;
            _cc.Move(toSafe.normalized * (speed * Time.unscaledDeltaTime));
            transform.rotation = Quaternion.LookRotation(toSafe.normalized, Vector3.up);
        }

        private void HandleSurvivorPickup()
        {
            if (CarriedSurvivor != null)
            {
                ResetSurvivorPickupProgress();
                return;
            }

            SurvivorAgent nearest = FindNearestIdleSurvivor(1.6f);
            if (nearest == null)
            {
                ResetSurvivorPickupProgress();
                return;
            }

            if (_pickupCandidate != nearest)
            {
                _pickupCandidate = nearest;
                _pickupTimer = 0f;
            }

            float holdTime = config != null ? config.carryHoldTime : 0.5f;
            _pickupTimer += Time.deltaTime;

            if (carryProgressRing != null)
            {
                carryProgressRing.fillAmount = Mathf.Clamp01(_pickupTimer / holdTime);
            }

            if (_pickupTimer >= holdTime)
            {
                PickUpSurvivor(nearest);
                ResetSurvivorPickupProgress();
            }
        }

        private SurvivorAgent FindNearestIdleSurvivor(float maxDist)
        {
            SurvivorAgent best = null;
            float bestSqr = maxDist * maxDist;
            Vector3 myPos = transform.position;

            foreach (var s in SurvivorAgent.AllSurvivors)
            {
                if (s == null || !s.IsIdleAndAvailable) continue;
                Vector3 diff = s.transform.position - myPos;
                diff.y = 0f;
                float sqr = diff.sqrMagnitude;
                if (sqr <= bestSqr)
                {
                    bestSqr = sqr;
                    best = s;
                }
            }
            return best;
        }

        private void ResetSurvivorPickupProgress()
        {
            _pickupCandidate = null;
            _pickupTimer = 0f;
            if (carryProgressRing != null)
            {
                carryProgressRing.fillAmount = 0f;
            }
        }

        public void PickUpSurvivor(SurvivorAgent survivor)
        {
            if (survivor == null || CarriedSurvivor != null) return;
            CarriedSurvivor = survivor;
            survivor.OnPickedUp(carryAnchor != null ? carryAnchor : transform);
        }

        public SurvivorAgent ReleaseCarriedSurvivor()
        {
            var s = CarriedSurvivor;
            CarriedSurvivor = null;
            return s;
        }

        private void HandleStateChanged(GameState state)
        {
            if (state == GameState.WavePhase)
            {
                ResetSurvivorPickupProgress();
            }
        }

        private void SyncBiomassStackVisuals()
        {
            if (stackAnchor == null || GameManager.Instance == null || GameManager.Instance.Resources == null) return;

            int desiredCount = Mathf.Min(12, Mathf.CeilToInt(GameManager.Instance.Resources.CarriedBiomass / 2f));
            while (_biomassStackVisuals.Count < desiredCount)
            {
                var cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
                Destroy(cube.GetComponent<Collider>());
                cube.name = "BiomassStackItem";
                cube.transform.SetParent(stackAnchor, false);
                cube.transform.localScale = new Vector3(0.32f, 0.16f, 0.32f);
                cube.transform.localPosition = new Vector3(0f, _biomassStackVisuals.Count * 0.19f, 0f);
                var rend = cube.GetComponent<Renderer>();
                if (rend != null)
                {
                    rend.material.color = new Color(0.28f, 0.88f, 0.42f, 1f);
                }
                _biomassStackVisuals.Add(cube);
            }

            while (_biomassStackVisuals.Count > desiredCount)
            {
                int last = _biomassStackVisuals.Count - 1;
                Destroy(_biomassStackVisuals[last]);
                _biomassStackVisuals.RemoveAt(last);
            }
        }
    }
}
