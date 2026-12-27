using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Emberwatch
{
    /// <summary>
    /// Runtime placement for the high-detail Meshy environment props used by v3:
    /// hand-painted rooted trees, the celestial gateway, the crystal nexus and the carved
    /// tower pedestals. Unlike the animated characters these are static meshes, so their
    /// bounds are reliable and may be used to fit each prop into its gameplay footprint.
    /// </summary>
    public static class EnvironmentProps
    {
        private static readonly Dictionary<string, GameObject> Prefabs = new Dictionary<string, GameObject>();
        private static readonly Dictionary<string, Material> Materials = new Dictionary<string, Material>();
        private static readonly HashSet<string> Warned = new HashSet<string>();

        public static Material GetMaterial(string name, float smoothness = 0.24f)
        {
            if (Materials.TryGetValue(name, out Material cached))
            {
                return cached;
            }

            Texture2D albedo = Resources.Load<Texture2D>("Props/" + name + "/albedo");
            // Meshy base-colour maps bake soft shading; lift them a little so the hero props
            // read as brightly lit hand-painted pieces beside the white-gold architecture.
            Material material = VisualPalette.CreateLit(new Color(1.1f, 1.08f, 1.02f, 1f), smoothness, false, null);
            material.name = "Prop_" + name;
            material.mainTexture = albedo;
            material.mainTextureScale = Vector2.one;
            if (name == "TuffAshPortal")
            {
                // User-supplied portal kit includes a real tangent-space normal map and a
                // metallic/smoothness pair. Use them in URP/Lit rather than a flat tint.
                Texture2D normal = Resources.Load<Texture2D>("Props/" + name + "/normal");
                if (normal != null)
                {
                    material.SetTexture("_BumpMap", normal);
                    material.SetFloat("_BumpScale", 0.9f);
                    material.EnableKeyword("_NORMALMAP");
                }

                Texture2D metallicSmoothness = Resources.Load<Texture2D>("Props/" + name + "/metallic_smoothness");
                if (metallicSmoothness != null)
                {
                    material.SetTexture("_MetallicGlossMap", metallicSmoothness);
                    // Keep the smoothness channel from the combined map, but scale the
                    // metallic contribution down: without a reflection probe/environment
                    // (WebGL uses a solid-colour camera) fully metallic stone renders black.
                    material.SetFloat("_Metallic", 0.12f);
                    material.SetFloat("_Smoothness", 1f);
                    material.SetFloat("_SmoothnessTextureChannel", 0f);
                    material.EnableKeyword("_METALLICSPECGLOSSMAP");
                }
            }
            Materials[name] = material;
            return material;
        }

        /// <summary>
        /// Instances a prop, normalises it by height (or, when targetSizeIsWidth is true, by its
        /// larger horizontal extent), grounds its lowest point at the wrapper origin and puts
        /// it under parent at localPosition / yaw. Returns the wrapper, or null when the FBX
        /// was not built into Resources.
        /// </summary>
        public static GameObject Place(string name, Transform parent, Vector3 localPosition, float yaw,
            float targetSize, bool targetSizeIsWidth = false, float sink = 0f, float smoothness = 0.24f)
        {
            if (!Prefabs.TryGetValue(name, out GameObject prefab) || prefab == null)
            {
                prefab = Resources.Load<GameObject>("Props/" + name + "/model");
                Prefabs[name] = prefab;
            }

            if (prefab == null)
            {
                if (Warned.Add(name))
                {
                    Debug.LogWarning("[Emberwatch] Environment prop missing at Resources/Props/" + name + "/model");
                }

                return null;
            }

            GameObject wrapper = new GameObject("Prop_" + name);
            wrapper.transform.position = Vector3.zero;
            wrapper.transform.rotation = Quaternion.identity;
            wrapper.transform.localScale = Vector3.one;

            GameObject model = Object.Instantiate(prefab);
            model.name = "Model";
            model.transform.SetParent(wrapper.transform, false);

            Collider[] colliders = model.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != null) Object.Destroy(colliders[i]);
            }

            Material material = GetMaterial(name, smoothness);
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer is ParticleSystemRenderer || renderer is LineRenderer || renderer is TrailRenderer)
                {
                    continue;
                }

                Material[] slots = new Material[renderer.sharedMaterials.Length];
                for (int k = 0; k < slots.Length; k++) slots[k] = material;
                renderer.sharedMaterials = slots;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }

            Bounds bounds = CombinedBounds(model, out bool hasBounds);
            if (!hasBounds || bounds.size.y <= 0.0001f)
            {
                Object.Destroy(wrapper);
                return null;
            }

            float size = targetSizeIsWidth ? Mathf.Max(bounds.size.x, bounds.size.z) : bounds.size.y;
            float scale = targetSize / Mathf.Max(0.0001f, size);
            model.transform.localScale *= scale;
            Physics.SyncTransforms();
            bounds = CombinedBounds(model, out _);
            // Ground and centre the static prop in wrapper space while the wrapper sits at
            // the world origin. The wrapper then receives its final pose.
            model.transform.position += new Vector3(-bounds.center.x, -bounds.min.y - sink, -bounds.center.z);

            wrapper.transform.SetParent(parent, false);
            wrapper.transform.localPosition = localPosition;
            wrapper.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            wrapper.transform.localScale = Vector3.one;
            return wrapper;
        }

        public static Bounds CombinedBounds(GameObject root, out bool hasBounds)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            Bounds bounds = new Bounds(root.transform.position, Vector3.zero);
            hasBounds = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer is ParticleSystemRenderer || renderer is LineRenderer || renderer is TrailRenderer)
                {
                    continue;
                }

                if (!hasBounds)
                {
                    bounds = renderer.bounds;
                    hasBounds = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            return bounds;
        }
    }
}
