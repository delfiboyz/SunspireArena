using UnityEngine;

namespace SunspireArena
{
    /// <summary>
    /// Stylized Ember Golem hazard that stalks the player with procedural waddle/bob.
    /// Shattered by the player's Solar Pulse for bonus score.
    /// </summary>
    public class EmberGolem : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 3.2f;
        [SerializeField] private float contactRadius = 1.05f;

        private Transform visualRoot;
        private float waddlePhase;
        private bool shattered;

        public void Initialize(float speed, Transform visual)
        {
            moveSpeed = speed;
            visualRoot = visual;
            waddlePhase = Random.Range(0f, Mathf.PI * 2f);
        }

        private void Update()
        {
            if (shattered) return;
            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Running)
                return;

            var player = PlayerController.Instance;
            if (player == null) return;

            Vector3 toPlayer = player.transform.position - transform.position;
            toPlayer.y = 0f;
            float dist = toPlayer.magnitude;

            if (dist > 0.05f)
            {
                Vector3 dir = toPlayer / dist;
                transform.position += dir * (moveSpeed * Time.deltaTime);
                Quaternion targetRot = Quaternion.LookRotation(dir, Vector3.up);
                transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, 1f - Mathf.Exp(-8f * Time.deltaTime));
            }

            waddlePhase += Time.deltaTime * 6.5f;
            if (visualRoot != null)
            {
                float hop = Mathf.Abs(Mathf.Sin(waddlePhase)) * 0.12f;
                float tilt = Mathf.Sin(waddlePhase) * 8f;
                visualRoot.localPosition = new Vector3(0f, hop, 0f);
                visualRoot.localRotation = Quaternion.Euler(4f, 0f, tilt);
            }

            if (dist <= contactRadius)
            {
                player.ApplyHit(1);
                Shatter(awardPoints: false);
            }
        }

        public void Shatter(bool awardPoints)
        {
            if (shattered) return;
            shattered = true;
            VfxPool.Instance?.EmitMeteorImpact(transform.position + Vector3.up * 0.5f);
            if (awardPoints)
                GameLoop.Instance?.AddBonusScore(75);
            Destroy(gameObject);
        }
    }
}
