using UnityEngine;

namespace SunspireArena
{
    /// <summary>
    /// Telegraphed Meteor Strike hazard: shrinking crimson ground ring warns the player,
    /// followed by a glowing ember meteor impact that damages players inside the radius.
    /// </summary>
    public class MeteorHazard : MonoBehaviour
    {
        private float warningDuration = 1.35f;
        private float impactRadius = 2.15f;
        private float elapsed;
        private bool impacted;

        private Transform ringTransform;
        private Transform innerFillTransform;
        private Transform rockTransform;

        public void Configure(Transform ring, Transform fill, Transform rock, float duration, float radius)
        {
            ringTransform = ring;
            innerFillTransform = fill;
            rockTransform = rock;
            warningDuration = duration;
            impactRadius = radius;
            if (ringTransform != null)
                ringTransform.localScale = new Vector3(radius * 2f, 0.04f, radius * 2f);
            if (innerFillTransform != null)
                innerFillTransform.localScale = new Vector3(0.2f, 0.05f, 0.2f);
            if (rockTransform != null)
                rockTransform.localPosition = new Vector3(0f, 14f, 0f);
        }

        private void Update()
        {
            if (impacted) return;
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Running)
                return;

            elapsed += Time.deltaTime;
            float u = Mathf.Clamp01(elapsed / Mathf.Max(0.1f, warningDuration));

            if (innerFillTransform != null)
            {
                float d = Mathf.Lerp(0.2f, impactRadius * 1.95f, u);
                innerFillTransform.localScale = new Vector3(d, 0.05f, d);
            }

            if (rockTransform != null)
            {
                float fallU = Mathf.Clamp01((u - 0.55f) / 0.45f);
                float y = Mathf.Lerp(14f, 0.4f, fallU * fallU);
                rockTransform.localPosition = new Vector3(0f, y, 0f);
                rockTransform.Rotate(180f * Time.deltaTime, 220f * Time.deltaTime, 0f);
            }

            if (u >= 1f)
            {
                Impact();
            }
        }

        private void Impact()
        {
            impacted = true;
            VfxPool.Instance?.EmitMeteorImpact(transform.position + Vector3.up * 0.35f);
            GameFeelManager.Instance?.TriggerCameraImpulse(0.45f);

            var player = PlayerController.Instance;
            if (player != null)
            {
                Vector3 delta = player.transform.position - transform.position;
                delta.y = 0f;
                if (delta.magnitude <= impactRadius)
                {
                    player.ApplyHit(1);
                }
            }

            Destroy(gameObject);
        }
    }
}
