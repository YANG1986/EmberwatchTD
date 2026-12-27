using UnityEngine;
using UnityEngine.Rendering;

namespace Emberwatch
{
    /// <summary>Lightweight runtime particle bursts and expanding ground rings.</summary>
    public static class VfxManager
    {
        private static Material _particleMaterial;

        private static Material ParticleMaterial
        {
            get
            {
                if (_particleMaterial != null)
                {
                    return _particleMaterial;
                }

                Shader shader = Shader.Find("Sprites/Default");
                if (shader == null)
                {
                    shader = Shader.Find("Universal Render Pipeline/Unlit");
                }

                _particleMaterial = new Material(shader) { name = "EW_Particles" };
                _particleMaterial.mainTexture = MakeSoftDot();
                return _particleMaterial;
            }
        }

        private static Texture2D MakeSoftDot()
        {
            const int size = 32;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            Color32[] pixels = new Color32[size * size];
            Vector2 centre = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), centre) / (size * 0.5f);
                    float a = Mathf.Clamp01(1f - distance);
                    a = a * a;
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply();
            return texture;
        }

        public static void Burst(Transform parent, Vector3 worldPosition, Color color, int count, float speed,
            float size, float lifetime = 0.45f)
        {
            if (parent == null)
            {
                return;
            }

            GameObject gameObject = new GameObject("Vfx_Burst");
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.position = worldPosition;

            ParticleSystem particles = gameObject.AddComponent<ParticleSystem>();
            // A newly added ParticleSystem starts playing immediately; stop it before
            // configuring the duration so Unity does not log the "still playing" warning.
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            ParticleSystem.MainModule main = particles.main;
            main.loop = false;
            main.playOnAwake = false;
            main.duration = 0.18f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.55f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.35f, speed);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.55f, size * 1.2f);
            main.startColor = color;
            main.gravityModifier = 0.55f;
            main.maxParticles = Mathf.Max(8, count);
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = true;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Max(1, count)) });

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.12f;

            ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = particles.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f,
                new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.65f, 0.8f), new Keyframe(1f, 0f)));

            ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particles.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0.85f, 0.5f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

            ParticleSystemRenderer renderer = gameObject.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = ParticleMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            particles.Play();
            Object.Destroy(gameObject, lifetime + 1.1f);
        }

        public static void RingWave(Transform parent, Vector3 worldPosition, Color color, float startRadius,
            float endRadius, float duration = 0.34f, float width = 0.07f)
        {
            if (parent == null)
            {
                return;
            }

            RingWaveFx.Spawn(parent, worldPosition, color, startRadius, endRadius, duration, width);
        }

        /// <summary>
        /// A persistent, low-rate particle aura for the gate, nexus and drifting motes.
        /// These are the only long-lived particle systems in the scene.
        /// </summary>
        public static void AmbientAura(Transform parent, Vector3 worldPosition, Color color, float radius,
            float ratePerSecond, float size, float lifetime, float riseSpeed)
        {
            if (parent == null)
            {
                return;
            }

            GameObject gameObject = new GameObject("AmbientAura");
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.position = worldPosition;
            ParticleSystem particles = gameObject.AddComponent<ParticleSystem>();
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = particles.main;
            main.loop = true;
            main.playOnAwake = false;
            main.duration = 5f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(lifetime * 0.55f, lifetime);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.03f, 0.18f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size * 1.25f);
            main.startColor = color;
            main.maxParticles = Mathf.CeilToInt(ratePerSecond * lifetime * 2.2f) + 12;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.enabled = true;
            emission.rateOverTime = ratePerSecond;

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.enabled = true;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = radius;

            ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
            velocity.enabled = true;
            velocity.space = ParticleSystemSimulationSpace.World;
            velocity.x = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);
            velocity.y = new ParticleSystem.MinMaxCurve(riseSpeed * 0.55f, riseSpeed);
            velocity.z = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f);

            ParticleSystem.SizeOverLifetimeModule sizeOverLifetime = particles.sizeOverLifetime;
            sizeOverLifetime.enabled = true;
            sizeOverLifetime.size = new ParticleSystem.MinMaxCurve(1f,
                new AnimationCurve(new Keyframe(0f, 0.25f), new Keyframe(0.3f, 1f), new Keyframe(1f, 0.1f)));

            ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particles.colorOverLifetime;
            colorOverLifetime.enabled = true;
            Gradient gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.22f), new GradientAlphaKey(0f, 1f) });
            colorOverLifetime.color = new ParticleSystem.MinMaxGradient(gradient);

            ParticleSystemRenderer renderer = gameObject.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = ParticleMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            particles.Play();
        }
    }

    public sealed class RingWaveFx : MonoBehaviour
    {
        private const int Segments = 48;
        private LineRenderer _line;
        private float _age;
        private float _duration;
        private float _startRadius;
        private float _endRadius;
        private float _width;
        private Color _color;

        public static void Spawn(Transform parent, Vector3 position, Color color, float startRadius, float endRadius,
            float duration, float width)
        {
            GameObject gameObject = new GameObject("RingWave");
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.position = position;
            RingWaveFx fx = gameObject.AddComponent<RingWaveFx>();
            fx._duration = Mathf.Max(0.05f, duration);
            fx._startRadius = startRadius;
            fx._endRadius = endRadius;
            fx._color = color;
            fx._width = width;

            LineRenderer line = gameObject.AddComponent<LineRenderer>();
            fx._line = line;
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = Segments;
            line.numCornerVertices = 2;
            line.numCapVertices = 2;
            line.material = VisualPalette.CreateLineMaterial(color);
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.startWidth = width;
            line.endWidth = width;
            for (int i = 0; i < Segments; i++)
            {
                float a = (i / (float)Segments) * Mathf.PI * 2f;
                line.SetPosition(i, new Vector3(Mathf.Cos(a) * startRadius, 0f, Mathf.Sin(a) * startRadius));
            }
        }

        private void Update()
        {
            _age += Mathf.Max(Time.deltaTime, Time.unscaledDeltaTime * 0.5f);
            float t = Mathf.Clamp01(_age / _duration);
            float radius = Mathf.Lerp(_startRadius, _endRadius, 1f - (1f - t) * (1f - t));
            for (int i = 0; i < Segments; i++)
            {
                float a = (i / (float)Segments) * Mathf.PI * 2f;
                _line.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
            }

            Color faded = _color;
            faded.a = _color.a * (1f - t);
            _line.startColor = faded;
            _line.endColor = faded;
            if (t >= 1f)
            {
                Destroy(gameObject);
            }
        }
    }
}
