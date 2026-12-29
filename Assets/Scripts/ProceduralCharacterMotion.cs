using UnityEngine;

namespace SunspireArena
{
    /// <summary>
    /// Procedural character animation layers (gait bob, half-frequency sway roll,
    /// opposite limb swing, acceleration lean & turn bank, dash stretch / settle squash,
    /// lagging secondary cloak/scarf motion, head look, and smooth settle to idle breathing).
    /// </summary>
    public class ProceduralCharacterMotion : MonoBehaviour
    {
        [Header("Rig References")]
        [SerializeField] private Transform visualRoot;
        [SerializeField] private Transform bodyPivot;
        [SerializeField] private Transform headPivot;
        [SerializeField] private Transform leftLeg;
        [SerializeField] private Transform rightLeg;
        [SerializeField] private Transform cloakUpper;
        [SerializeField] private Transform cloakLower;
        [SerializeField] private Transform lanternOrb;

        [Header("Tunables")]
        [SerializeField] private float stepFreq = 2.6f;
        [SerializeField] private float bobAmp = 0.085f;
        [SerializeField] private float legSwingAngle = 32f;
        [SerializeField] private float leanAngle = 9f;
        [SerializeField] private float bankAngle = 6f;

        public Transform VisualRoot => visualRoot;
        public Transform BodyPivot => bodyPivot;
        public Transform LeftLeg => leftLeg;

        private Vector3 baseBodyLocalPos;
        private Vector3 baseVisualScale = Vector3.one;
        private Vector3 prevVelocity;
        private float gaitBlend;
        private float gaitPhase;
        private float idlePhase;
        private float currentPitch;
        private float currentBank;
        private float cloakUpperLag;
        private float cloakLowerLag;
        private Vector3 squashOffset = Vector3.one;
        private float squashTimer;
        private float popBoost;
        private float popElapsed;
        private bool popActive;

        public void ConfigureParts(
            Transform visual,
            Transform body,
            Transform head,
            Transform legL,
            Transform legR,
            Transform capeA,
            Transform capeB,
            Transform lantern)
        {
            visualRoot = visual;
            bodyPivot = body;
            headPivot = head;
            leftLeg = legL;
            rightLeg = legR;
            cloakUpper = capeA;
            cloakLower = capeB;
            lanternOrb = lantern;
            CacheBaselines();
        }

        private void Awake()
        {
            CacheBaselines();
        }

        private void CacheBaselines()
        {
            if (bodyPivot != null)
                baseBodyLocalPos = bodyPivot.localPosition;
            if (visualRoot != null)
                baseVisualScale = visualRoot.localScale;
        }

        public void TriggerDashStretch()
        {
            squashOffset = new Vector3(0.86f, 1.12f, 1.14f);
            squashTimer = 0.16f;
        }

        public void TriggerLandSquash()
        {
            squashOffset = new Vector3(1.12f, 0.85f, 1.12f);
            squashTimer = 0.12f;
        }

        public void TriggerPickupPop()
        {
            popActive = true;
            popElapsed = 0f;
            popBoost = 0.25f;
        }

        public void TickMotion(Vector3 worldVelocity, float maxSpeed, float dt)
        {
            if (bodyPivot == null || dt <= 0f)
                return;

            float speed = new Vector3(worldVelocity.x, 0f, worldVelocity.z).magnitude;
            float speedN = Mathf.Clamp01(speed / Mathf.Max(0.1f, maxSpeed));

            // Settle smoothly over ~0.3s instead of hard-freezing
            float blendRate = speedN > 0.05f ? 8f : 3.4f;
            gaitBlend = Mathf.MoveTowards(gaitBlend, speedN, blendRate * dt);

            gaitPhase += dt * stepFreq * Mathf.PI * 2f * Mathf.Max(0.4f, speedN);
            idlePhase += dt * 0.65f * Mathf.PI * 2f;

            // Gait bob + idle breathing handoff
            float runBob = Mathf.Abs(Mathf.Sin(gaitPhase)) * bobAmp * gaitBlend;
            float idleBob = Mathf.Sin(idlePhase) * 0.025f * (1f - gaitBlend * 0.7f);
            bodyPivot.localPosition = baseBodyLocalPos + new Vector3(0f, runBob + idleBob, 0f);

            // Acceleration lean & turn bank
            Vector3 accel = (worldVelocity - prevVelocity) / Mathf.Max(0.001f, dt);
            prevVelocity = worldVelocity;
            Vector3 localVel = transform.InverseTransformDirection(worldVelocity);
            Vector3 localAccel = transform.InverseTransformDirection(accel);

            float targetPitch = Mathf.Clamp(localVel.z / Mathf.Max(0.1f, maxSpeed) * leanAngle + localAccel.z * 0.35f, -12f, 14f) * gaitBlend;
            float targetBank = Mathf.Clamp(-localAccel.x * 0.45f, -bankAngle, bankAngle) * gaitBlend;
            float swayRoll = Mathf.Sin(gaitPhase * 0.5f) * 2.6f * gaitBlend;

            currentPitch = Mathf.Lerp(currentPitch, targetPitch, 1f - Mathf.Exp(-10f * dt));
            currentBank = Mathf.Lerp(currentBank, targetBank, 1f - Mathf.Exp(-9f * dt));
            bodyPivot.localRotation = Quaternion.Euler(currentPitch, 0f, currentBank + swayRoll);

            // Opposite leg swing
            float legSin = Mathf.Sin(gaitPhase) * legSwingAngle * gaitBlend;
            if (leftLeg != null)
                leftLeg.localRotation = Quaternion.Euler(legSin, 0f, 3f);
            if (rightLeg != null)
                rightLeg.localRotation = Quaternion.Euler(-legSin, 0f, -3f);

            // Head look damped toward velocity direction
            if (headPivot != null)
            {
                float headYaw = Mathf.Clamp(localVel.x * 6f, -45f, 45f);
                float headPitch = -5f + Mathf.Sin(idlePhase * 0.9f) * 2f;
                headPivot.localRotation = Quaternion.Slerp(
                    headPivot.localRotation,
                    Quaternion.Euler(headPitch, headYaw, 0f),
                    1f - Mathf.Exp(-8f * dt));
            }

            // Secondary lagging cloak / scarf motion (0.06s - 0.1s delay feel)
            float targetCloakA = 26f + gaitBlend * 28f + Mathf.Sin(idlePhase * 0.55f) * 7f;
            cloakUpperLag = Mathf.Lerp(cloakUpperLag, targetCloakA, 1f - Mathf.Exp(-11f * dt));
            cloakLowerLag = Mathf.Lerp(cloakLowerLag, cloakUpperLag + 10f + Mathf.Sin(gaitPhase - 0.8f) * 8f * gaitBlend, 1f - Mathf.Exp(-8f * dt));

            if (cloakUpper != null)
                cloakUpper.localRotation = Quaternion.Euler(cloakUpperLag, 0f, Mathf.Sin(idlePhase * 0.5f) * 4f);
            if (cloakLower != null)
                cloakLower.localRotation = Quaternion.Euler(cloakLowerLag * 0.45f, 0f, Mathf.Sin(idlePhase * 0.5f - 0.6f) * 6f);

            // Floating solar lantern orb orbit
            if (lanternOrb != null)
            {
                float orbBob = Mathf.Sin(idlePhase * 1.4f) * 0.11f;
                lanternOrb.localPosition = new Vector3(0.56f, 1.15f + orbBob, -0.18f);
                lanternOrb.Rotate(0f, 65f * dt, 0f, Space.Self);
            }

            // Squash/stretch + pickup OutBack scale pop on visualRoot
            Vector3 scaleMult = Vector3.one;
            if (squashTimer > 0f)
            {
                squashTimer = Mathf.Max(0f, squashTimer - dt);
                float u = 1f - (squashTimer / 0.16f);
                scaleMult = Vector3.Lerp(squashOffset, Vector3.one, Ease.OutCubic(u));
            }

            if (popActive)
            {
                popElapsed += dt;
                const float popDur = 0.16f;
                if (popElapsed >= popDur)
                {
                    popActive = false;
                }
                else
                {
                    float u = popElapsed / popDur;
                    float arc = u < 0.45f
                        ? Ease.OutBack(u / 0.45f)
                        : 1f - Ease.OutCubic((u - 0.45f) / 0.55f);
                    float s = 1f + popBoost * Mathf.Clamp(arc, 0f, 1.2f);
                    scaleMult *= s;
                }
            }

            if (visualRoot != null)
                visualRoot.localScale = Vector3.Scale(baseVisualScale, scaleMult);
        }
    }
}
