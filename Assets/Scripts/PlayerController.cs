using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SunspireArena
{
    /// <summary>
    /// Top-down arena runner driven exclusively through InputSystem.actions callbacks
    /// and public methods (no direct device polling, touch-ready, eval-drivable).
    /// Carries a kinematic Rigidbody + trigger SphereCollider on root for reliable pickup triggers.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController Instance { get; private set; }

        [Header("Movement & Verbs")]
        [SerializeField] private float moveSpeed = 7.6f;
        [SerializeField] private float dashSpeed = 18.5f;
        [SerializeField] private float dashDuration = 0.18f;
        [SerializeField] private float dashCooldown = 0.85f;
        [SerializeField] private float pulseRadius = 6.2f;
        [SerializeField] private float arenaRadius = 12.6f;
        [SerializeField] private float invulnerableAfterHit = 1.15f;

        [SerializeField] private ProceduralCharacterMotion characterMotion;

        // Public input vector & methods (driven by InputSystem callbacks, touch controls, or eval)
        public Vector2 MoveInput;
        public bool IsDashing => dashTimeLeft > 0f;
        public bool IsInvulnerable => dashTimeLeft > 0f || hitInvulnLeft > 0f;
        public float DashCooldownNormalized => dashCooldown <= 0f ? 1f : 1f - Mathf.Clamp01(dashCooldownLeft / dashCooldown);
        public ProceduralCharacterMotion Motion => characterMotion;

        public event Action Dashed;
        public event Action<Vector3, float> PulseReleased;

        private InputAction moveAction;
        private InputAction dashAction;
        private InputAction pulseAction;
        private InputAction pauseAction;

        private Vector3 currentVelocity;
        private Vector3 dashDirection;
        private float dashTimeLeft;
        private float dashCooldownLeft;
        private float hitInvulnLeft;
        private bool pendingDashFromAction;
        private bool pendingPulseFromAction;
        private bool pendingPauseFromAction;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        public void SetMotionComponent(ProceduralCharacterMotion motion)
        {
            characterMotion = motion;
        }

        private void Awake()
        {
            Instance = this;
            if (characterMotion == null)
                characterMotion = GetComponent<ProceduralCharacterMotion>();

            var rb = GetComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.useGravity = false;
        }

        private void OnEnable()
        {
            var actions = InputSystem.actions;
            if (actions == null) return;

            moveAction = actions.FindAction("Player/Move", false);
            dashAction = actions.FindAction("Player/Jump", false);
            pulseAction = actions.FindAction("Player/Sprint", false);
            pauseAction = actions.FindAction("UI/Cancel", false);

            if (moveAction != null)
            {
                moveAction.performed += OnMoveAction;
                moveAction.canceled += OnMoveAction;
            }
            if (dashAction != null)
            {
                dashAction.performed += OnDashAction;
            }
            if (pulseAction != null)
            {
                pulseAction.performed += OnPulseAction;
            }
            if (pauseAction != null)
            {
                pauseAction.performed += OnPauseAction;
            }
        }

        private void OnDisable()
        {
            if (moveAction != null)
            {
                moveAction.performed -= OnMoveAction;
                moveAction.canceled -= OnMoveAction;
            }
            if (dashAction != null)
                dashAction.performed -= OnDashAction;
            if (pulseAction != null)
                pulseAction.performed -= OnPulseAction;
            if (pauseAction != null)
                pauseAction.performed -= OnPauseAction;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void OnMoveAction(InputAction.CallbackContext ctx)
        {
            MoveInput = ctx.ReadValue<Vector2>();
        }

        private void OnDashAction(InputAction.CallbackContext ctx)
        {
            pendingDashFromAction = true;
        }

        private void OnPulseAction(InputAction.CallbackContext ctx)
        {
            pendingPulseFromAction = true;
        }

        private void OnPauseAction(InputAction.CallbackContext ctx)
        {
            pendingPauseFromAction = true;
        }

        public void TriggerDash()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Running)
                return;
            if (dashTimeLeft > 0f || dashCooldownLeft > 0f)
                return;

            Vector3 dir = new Vector3(MoveInput.x, 0f, MoveInput.y);
            dashDirection = dir.sqrMagnitude > 0.01f ? dir.normalized : transform.forward;
            dashTimeLeft = dashDuration;
            dashCooldownLeft = dashCooldown;

            characterMotion?.TriggerDashStretch();
            VfxPool.Instance?.EmitDashPuff(transform.position + Vector3.up * 0.25f);
            GameAudioManager.Instance?.PlayDash();
            Dashed?.Invoke();
        }

        public void TriggerPulse()
        {
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Running)
                return;
            if (!GameLoop.Instance.ConsumePulseCharge())
                return;

            VfxPool.Instance?.EmitPulse(transform.position + Vector3.up * 0.6f);
            GameAudioManager.Instance?.PlayPulse();
            characterMotion?.TriggerPickupPop();
            PulseReleased?.Invoke(transform.position, pulseRadius);
        }

        public void ApplyHit(int damage)
        {
            if (IsInvulnerable)
                return;

            hitInvulnLeft = invulnerableAfterHit;
            GameLoop.Instance?.TakeDamage(damage);
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (pendingPauseFromAction)
            {
                pendingPauseFromAction = false;
                if (GameLoop.Instance != null && (GameLoop.Instance.State == RunState.Running || GameLoop.Instance.State == RunState.Paused))
                {
                    GameLoop.Instance.TogglePause();
                }
            }

            if (pendingDashFromAction)
            {
                pendingDashFromAction = false;
                TriggerDash();
            }

            if (pendingPulseFromAction)
            {
                pendingPulseFromAction = false;
                TriggerPulse();
            }

            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Running)
            {
                currentVelocity = Vector3.Lerp(currentVelocity, Vector3.zero, 1f - Mathf.Exp(-10f * dt));
                characterMotion?.TickMotion(currentVelocity, moveSpeed, Time.unscaledDeltaTime);
                return;
            }

            if (dashCooldownLeft > 0f)
                dashCooldownLeft = Mathf.Max(0f, dashCooldownLeft - dt);
            if (hitInvulnLeft > 0f)
                hitInvulnLeft = Mathf.Max(0f, hitInvulnLeft - dt);

            Vector3 desiredVel;
            if (dashTimeLeft > 0f)
            {
                dashTimeLeft -= dt;
                desiredVel = dashDirection * dashSpeed;
                if (dashTimeLeft <= 0f)
                {
                    characterMotion?.TriggerLandSquash();
                }
            }
            else
            {
                Vector3 inputDir = new Vector3(MoveInput.x, 0f, MoveInput.y);
                if (inputDir.sqrMagnitude > 1f)
                    inputDir.Normalize();
                desiredVel = inputDir * moveSpeed;
            }

            currentVelocity = Vector3.Lerp(currentVelocity, desiredVel, 1f - Mathf.Exp(-16f * dt));

            Vector3 nextPos = transform.position + currentVelocity * dt;
            Vector2 planar = new Vector2(nextPos.x, nextPos.z);
            if (planar.magnitude > arenaRadius)
            {
                planar = planar.normalized * arenaRadius;
                nextPos.x = planar.x;
                nextPos.z = planar.y;
            }
            nextPos.y = 0f;
            transform.position = nextPos;

            Vector3 lookDir = new Vector3(currentVelocity.x, 0f, currentVelocity.z);
            if (lookDir.sqrMagnitude > 0.08f)
            {
                Quaternion targetRot = Quaternion.LookRotation(lookDir.normalized, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-14f * dt));
            }

            characterMotion?.TickMotion(currentVelocity, moveSpeed, dt);
        }
    }
}
