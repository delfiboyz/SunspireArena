using UnityEngine;

namespace SunspireArena
{
    /// <summary>
    /// Glowing Solar Shard collectible. Fires OnTriggerEnter when the player
    /// (with kinematic Rigidbody + trigger collider) runs through it.
    /// </summary>
    [RequireComponent(typeof(SphereCollider))]
    public class SolarShard : MonoBehaviour
    {
        private bool collected;
        private float baseY;
        private float phaseOffset;
        private Transform visualTransform;

        private void Awake()
        {
            var col = GetComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.95f;
            baseY = transform.position.y;
            phaseOffset = Random.Range(0f, Mathf.PI * 2f);
            visualTransform = transform.childCount > 0 ? transform.GetChild(0) : transform;
        }

        private void Update()
        {
            if (collected) return;
            float bob = Mathf.Sin(Time.time * 3.1f + phaseOffset) * 0.16f;
            transform.position = new Vector3(transform.position.x, baseY + bob, transform.position.z);
            if (visualTransform != null)
                visualTransform.Rotate(0f, 115f * Time.deltaTime, 0f, Space.World);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (collected) return;
            if (other.GetComponentInParent<PlayerController>() == null)
                return;

            Collect();
        }

        public void Collect()
        {
            if (collected) return;
            collected = true;
            GameLoop.Instance?.AddShard(1, transform.position);
            Destroy(gameObject);
        }
    }
}
