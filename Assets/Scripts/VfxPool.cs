using UnityEngine;

namespace SunspireArena
{
    /// <summary>
    /// Pooled palette-tinted particle systems (zero Instantiate/Destroy per event).
    /// Covers pickup bursts, dash puffs, solar pulse shockwave, meteor impacts,
    /// milestone confetti, and sunlit ambient dust motes.
    /// </summary>
    public class VfxPool : MonoBehaviour
    {
        public static VfxPool Instance { get; private set; }

        private Material particleMaterial;
        private ParticleSystem pickupBurst;
        private ParticleSystem dashPuff;
        private ParticleSystem pulseBurst;
        private ParticleSystem meteorBurst;
        private ParticleSystem milestoneConfetti;
        private ParticleSystem ambientMotes;

        public ParticleSystem PickupBurstSystem => pickupBurst;
        public ParticleSystem MilestoneConfettiSystem => milestoneConfetti;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Instance = null;
        }

        private void Awake()
        {
            Instance = this;
            var shader = Shader.Find("Sprites/Default");
            particleMaterial = new Material(shader)
            {
                name = "SunspireParticleMat"
            };

            pickupBurst = CreateBurstSystem("Vfx_PickupBurst", SunspirePalette.AccentSolar, SunspirePalette.CharacterSecondary, 0.65f, 0.44f, 3.6f, 0.2f);
            dashPuff = CreateBurstSystem("Vfx_DashPuff", SunspirePalette.WallSandstone, SunspirePalette.FloorTrim, 0.42f, 0.38f, 2.0f, 0.1f);
            pulseBurst = CreateBurstSystem("Vfx_PulseBurst", SunspirePalette.AccentSolar, SunspirePalette.CharacterPrimary, 0.72f, 0.56f, 8.2f, 0.0f);
            meteorBurst = CreateBurstSystem("Vfx_MeteorBurst", SunspirePalette.DangerCrimson, SunspirePalette.EnemyCore, 0.55f, 0.45f, 5.2f, 0.45f);
            milestoneConfetti = CreateConfettiSystem("Vfx_MilestoneConfetti");
            ambientMotes = CreateAmbientMotes("Vfx_AmbientMotes");
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void EmitPickup(Vector3 pos)
        {
            if (pickupBurst == null) return;
            pickupBurst.transform.position = pos;
            pickupBurst.Emit(12);
        }

        public void EmitDashPuff(Vector3 pos)
        {
            if (dashPuff == null) return;
            dashPuff.transform.position = pos;
            dashPuff.Emit(6);
        }

        public void EmitPulse(Vector3 pos)
        {
            if (pulseBurst == null) return;
            pulseBurst.transform.position = pos;
            pulseBurst.Emit(28);
        }

        public void EmitMeteorImpact(Vector3 pos)
        {
            if (meteorBurst == null) return;
            meteorBurst.transform.position = pos;
            meteorBurst.Emit(22);
        }

        public void EmitMilestoneConfetti(Vector3 pos)
        {
            if (milestoneConfetti == null) return;
            milestoneConfetti.transform.position = pos + Vector3.up * 1.2f;
            milestoneConfetti.Emit(42);
        }

        private ParticleSystem CreateBurstSystem(string name, Color startA, Color startB, float lifetime, float size, float speed, float gravity)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = lifetime;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.7f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.65f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.7f, size);
            main.startColor = new ParticleSystem.MinMaxGradient(startA, startB);
            main.gravityModifier = gravity;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 128;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

            ApplyFadeAndShrink(ps, startA);
            ConfigureRenderer(ps);
            return ps;
        }

        private ParticleSystem CreateConfettiSystem(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1.2f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.85f, 1.2f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(4.5f, 7.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.22f, 0.36f);
            main.gravityModifier = 0.65f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 128;

            var startGrad = new Gradient();
            startGrad.SetKeys(
                new[]
                {
                    new GradientColorKey(SunspirePalette.AccentSolar, 0f),
                    new GradientColorKey(SunspirePalette.CharacterPrimary, 0.5f),
                    new GradientColorKey(SunspirePalette.PropsJade, 1f)
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) }
            );
            var minMax = new ParticleSystem.MinMaxGradient(startGrad)
            {
                mode = ParticleSystemGradientMode.RandomColor
            };
            main.startColor = minMax;

            var emission = ps.emission;
            emission.enabled = false;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 38f;
            shape.radius = 0.5f;
            go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);

            ApplyFadeAndShrink(ps, SunspirePalette.AccentSolar);
            ConfigureRenderer(ps);
            return ps;
        }

        private ParticleSystem CreateAmbientMotes(string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(0f, 3.5f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = true;
            main.loop = true;
            main.duration = 6f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(4f, 6.5f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.14f, 0.24f);
            main.startColor = SunspirePalette.WithAlpha(SunspirePalette.KeyLightWarm, 0.55f);
            main.gravityModifier = -0.02f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 24;
            main.prewarm = true;

            var emission = ps.emission;
            emission.enabled = true;
            emission.rateOverTime = 4f;

            var shape = ps.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(24f, 4f, 24f);

            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(SunspirePalette.KeyLightWarm, 0f),
                    new GradientColorKey(SunspirePalette.AccentSolar, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(0.6f, 0.25f),
                    new GradientAlphaKey(0.55f, 0.75f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
            col.color = grad;

            ConfigureRenderer(ps);
            ps.Play();
            return ps;
        }

        private static void ApplyFadeAndShrink(ParticleSystem ps, Color baseColor)
        {
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(baseColor, 0f),
                    new GradientColorKey(baseColor, 1f)
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(0.85f, 0.5f),
                    new GradientAlphaKey(0f, 1f)
                }
            );
            col.color = grad;

            var sol = ps.sizeOverLifetime;
            sol.enabled = true;
            sol.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0f));
        }

        private void ConfigureRenderer(ParticleSystem ps)
        {
            var renderer = ps.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = particleMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
        }
    }
}
