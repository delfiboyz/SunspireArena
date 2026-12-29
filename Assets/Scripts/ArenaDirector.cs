using System.Collections.Generic;
using Unity.Cinemachine;
using UnityEngine;

namespace SunspireArena
{
    /// <summary>
    /// Orchestrates Solar Shard spawns, escalating Ember Golem waves, telegraphed Meteor Strikes,
    /// and switches between the orbiting Title Cinemachine camera and the Gameplay follow camera.
    /// </summary>
    public class ArenaDirector : MonoBehaviour
    {
        public static ArenaDirector Instance { get; private set; }

        [Header("Materials")]
        [SerializeField] private Material shardMaterial;
        [SerializeField] private Material enemyBodyMaterial;
        [SerializeField] private Material enemyCoreMaterial;
        [SerializeField] private Material dangerRingMaterial;
        [SerializeField] private Material dangerFillMaterial;

        [Header("Camera Rigs")]
        [SerializeField] private CinemachineCamera gameplayCamera;
        [SerializeField] private CinemachineCamera titleCamera;
        [SerializeField] private Transform titleOrbitPivot;

        [Header("Arena Settings")]
        [SerializeField] private float spawnRadius = 11.2f;
        [SerializeField] private int targetActiveShards = 3;

        private readonly List<SolarShard> activeShards = new List<SolarShard>();
        private readonly List<EmberGolem> activeGolems = new List<EmberGolem>();
        private readonly List<MeteorHazard> activeMeteors = new List<MeteorHazard>();

        private float golemTimer;
        private float meteorTimer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        public void Configure(
            Material shardMat,
            Material golemMat,
            Material coreMat,
            Material ringMat,
            Material fillMat,
            CinemachineCamera gameCam,
            CinemachineCamera menuCam,
            Transform orbitPivot)
        {
            shardMaterial = shardMat;
            enemyBodyMaterial = golemMat;
            enemyCoreMaterial = coreMat;
            dangerRingMaterial = ringMat;
            dangerFillMaterial = fillMat;
            gameplayCamera = gameCam;
            titleCamera = menuCam;
            titleOrbitPivot = orbitPivot;
        }

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (GameLoop.Instance != null)
            {
                GameLoop.Instance.StateChanged += OnStateChanged;
                OnStateChanged(GameLoop.Instance.State);
            }

            if (PlayerController.Instance != null)
            {
                PlayerController.Instance.PulseReleased += OnPulseReleased;
            }

            // Spawn initial decorative/ready shards so the arena reads inviting even on Title backdrop
            EnsureShards();
        }

        private void OnDestroy()
        {
            if (GameLoop.Instance != null)
                GameLoop.Instance.StateChanged -= OnStateChanged;
            if (PlayerController.Instance != null)
                PlayerController.Instance.PulseReleased -= OnPulseReleased;
            if (Instance == this)
                Instance = null;
        }

        private void OnStateChanged(RunState state)
        {
            bool onTitle = state == RunState.Ready;
            if (titleCamera != null)
                titleCamera.Priority = onTitle ? 20 : 5;
            if (gameplayCamera != null)
                gameplayCamera.Priority = onTitle ? 10 : 20;

            if (state == RunState.Running)
            {
                golemTimer = 1.6f;
                meteorTimer = 3.2f;
                EnsureShards();
            }
            else if (state == RunState.Won || state == RunState.Lost)
            {
                ClearHazards();
            }
        }

        private void OnPulseReleased(Vector3 origin, float radius)
        {
            PruneLists();
            for (int i = activeGolems.Count - 1; i >= 0; i--)
            {
                var g = activeGolems[i];
                if (g == null) continue;
                Vector3 d = g.transform.position - origin;
                d.y = 0f;
                if (d.magnitude <= radius)
                {
                    g.Shatter(awardPoints: true);
                }
            }
            GameFeelManager.Instance?.TriggerCameraImpulse(0.7f);
            GameFeelManager.Instance?.TriggerHitStop(0.06f);
        }

        private void Update()
        {
            if (titleOrbitPivot != null && GameLoop.Instance != null && GameLoop.Instance.State == RunState.Ready)
            {
                titleOrbitPivot.Rotate(0f, 5.2f * Time.unscaledDeltaTime, 0f, Space.World);
            }

            if (GameLoop.Instance == null || GameLoop.Instance.State != RunState.Running)
                return;

            PruneLists();
            EnsureShards();

            int wave = GameLoop.Instance.WaveIndex;

            golemTimer -= Time.deltaTime;
            if (golemTimer <= 0f && activeGolems.Count < 4 + wave * 2)
            {
                SpawnGolem(wave);
                golemTimer = Mathf.Max(1.1f, 2.7f - wave * 0.45f);
            }

            meteorTimer -= Time.deltaTime;
            if (meteorTimer <= 0f)
            {
                SpawnMeteor(wave);
                meteorTimer = Mathf.Max(1.6f, 3.8f - wave * 0.5f);
            }
        }

        public SolarShard SpawnShardAt(Vector3 pos)
        {
            var root = new GameObject("SolarShard");
            root.transform.position = new Vector3(pos.x, 0.78f, pos.z);

            var col = root.AddComponent<SphereCollider>();
            col.isTrigger = true;
            col.radius = 0.95f;

            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);

            var crystal = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(crystal.GetComponent<Collider>());
            crystal.name = "Crystal";
            crystal.transform.SetParent(visual.transform, false);
            crystal.transform.localScale = new Vector3(0.46f, 0.76f, 0.46f);
            crystal.transform.localRotation = Quaternion.Euler(35f, 45f, 25f);
            ApplyMaterial(crystal, shardMaterial);

            var halo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(halo.GetComponent<Collider>());
            halo.name = "HaloRing";
            halo.transform.SetParent(visual.transform, false);
            halo.transform.localPosition = new Vector3(0f, -0.58f, 0f);
            halo.transform.localScale = new Vector3(0.85f, 0.03f, 0.85f);
            ApplyMaterial(halo, shardMaterial);

            var shard = root.AddComponent<SolarShard>();
            activeShards.Add(shard);
            return shard;
        }

        private void EnsureShards()
        {
            PruneLists();
            while (activeShards.Count < targetActiveShards)
            {
                Vector3 pos = PickArenaPosition(minDistFromPlayer: 3.5f, maxRadius: spawnRadius - 1.4f);
                SpawnShardAt(pos);
            }
        }

        private void SpawnGolem(int wave)
        {
            float angle = Random.Range(0f, Mathf.PI * 2f);
            Vector3 pos = new Vector3(Mathf.Cos(angle) * spawnRadius, 0f, Mathf.Sin(angle) * spawnRadius);

            var root = new GameObject("EmberGolem");
            root.transform.position = pos;

            var visual = new GameObject("Visual");
            visual.transform.SetParent(root.transform, false);

            var torso = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(torso.GetComponent<Collider>());
            torso.transform.SetParent(visual.transform, false);
            torso.transform.localPosition = new Vector3(0f, 0.72f, 0f);
            torso.transform.localScale = new Vector3(0.82f, 0.88f, 0.74f);
            torso.transform.localRotation = Quaternion.Euler(6f, 0f, 0f);
            ApplyMaterial(torso, enemyBodyMaterial);

            var core = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(core.GetComponent<Collider>());
            core.transform.SetParent(visual.transform, false);
            core.transform.localPosition = new Vector3(0f, 0.82f, 0.34f);
            core.transform.localScale = new Vector3(0.36f, 0.26f, 0.24f);
            ApplyMaterial(core, enemyCoreMaterial);

            var leftArm = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(leftArm.GetComponent<Collider>());
            leftArm.transform.SetParent(visual.transform, false);
            leftArm.transform.localPosition = new Vector3(-0.56f, 0.62f, 0.12f);
            leftArm.transform.localScale = new Vector3(0.28f, 0.62f, 0.32f);
            leftArm.transform.localRotation = Quaternion.Euler(-18f, 0f, 12f);
            ApplyMaterial(leftArm, enemyBodyMaterial);

            var rightArm = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(rightArm.GetComponent<Collider>());
            rightArm.transform.SetParent(visual.transform, false);
            rightArm.transform.localPosition = new Vector3(0.56f, 0.62f, 0.12f);
            rightArm.transform.localScale = new Vector3(0.28f, 0.62f, 0.32f);
            rightArm.transform.localRotation = Quaternion.Euler(-18f, 0f, -12f);
            ApplyMaterial(rightArm, enemyBodyMaterial);

            var golem = root.AddComponent<EmberGolem>();
            golem.Initialize(2.9f + wave * 0.55f, visual.transform);
            activeGolems.Add(golem);
        }

        private void SpawnMeteor(int wave)
        {
            Vector3 target = PlayerController.Instance != null
                ? PlayerController.Instance.transform.position + new Vector3(Random.Range(-2.4f, 2.4f), 0f, Random.Range(-2.4f, 2.4f))
                : PickArenaPosition(0f, spawnRadius - 2f);
            Vector2 planar = new Vector2(target.x, target.z);
            if (planar.magnitude > spawnRadius - 1.5f)
                planar = planar.normalized * (spawnRadius - 1.5f);
            target = new Vector3(planar.x, 0.04f, planar.y);

            var root = new GameObject("MeteorStrike");
            root.transform.position = target;

            var ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(root.transform, false);
            ApplyMaterial(ring, dangerRingMaterial);

            var fill = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(fill.GetComponent<Collider>());
            fill.transform.SetParent(root.transform, false);
            fill.transform.localPosition = new Vector3(0f, 0.02f, 0f);
            ApplyMaterial(fill, dangerFillMaterial);

            var rock = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(rock.GetComponent<Collider>());
            rock.transform.SetParent(root.transform, false);
            rock.transform.localScale = new Vector3(0.9f, 0.9f, 0.9f);
            ApplyMaterial(rock, enemyCoreMaterial);

            var hazard = root.AddComponent<MeteorHazard>();
            hazard.Configure(ring.transform, fill.transform, rock.transform, Mathf.Max(0.95f, 1.45f - wave * 0.1f), 2.15f);
            activeMeteors.Add(hazard);
        }

        private void ClearHazards()
        {
            for (int i = activeGolems.Count - 1; i >= 0; i--)
                if (activeGolems[i] != null) Destroy(activeGolems[i].gameObject);
            activeGolems.Clear();

            for (int i = activeMeteors.Count - 1; i >= 0; i--)
                if (activeMeteors[i] != null) Destroy(activeMeteors[i].gameObject);
            activeMeteors.Clear();
        }

        private void PruneLists()
        {
            activeShards.RemoveAll(s => s == null);
            activeGolems.RemoveAll(g => g == null);
            activeMeteors.RemoveAll(m => m == null);
        }

        private Vector3 PickArenaPosition(float minDistFromPlayer, float maxRadius)
        {
            Vector3 playerPos = PlayerController.Instance != null ? PlayerController.Instance.transform.position : Vector3.zero;
            for (int attempt = 0; attempt < 16; attempt++)
            {
                float r = Mathf.Sqrt(Random.Range(0.12f, 1f)) * maxRadius;
                float a = Random.Range(0f, Mathf.PI * 2f);
                Vector3 candidate = new Vector3(Mathf.Cos(a) * r, 0f, Mathf.Sin(a) * r);
                if (Vector3.Distance(candidate, playerPos) >= minDistFromPlayer)
                    return candidate;
            }
            return new Vector3(maxRadius * 0.5f, 0f, 0f);
        }

        private static void ApplyMaterial(GameObject go, Material mat)
        {
            if (mat == null) return;
            var r = go.GetComponent<Renderer>();
            if (r != null) r.sharedMaterial = mat;
        }
    }
}
