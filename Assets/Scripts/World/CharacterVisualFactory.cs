using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Emberwatch
{
    /// <summary>
    /// Loads the native FBX + base-colour texture delivered by Meshy, then wraps the model
    /// so its feet are at the wrapper origin, its height is consistent in metres and its
    /// front points along +Z. Materials are shared per character/tint.
    /// </summary>
    public sealed class CharacterVisualFactory
    {
        private readonly Dictionary<string, GameObject> _prefabs = new Dictionary<string, GameObject>();
        private readonly Dictionary<string, Material> _materials = new Dictionary<string, Material>();
        private readonly Dictionary<string, Texture2D> _textures = new Dictionary<string, Texture2D>();
        private readonly HashSet<string> _warned = new HashSet<string>();

        public int MissingAssetCount { get; private set; }
        public int CreateCount { get; private set; }

        public static float HeightFor(string id, float extraScale)
        {
            return CharacterCatalog.Get(id).TargetHeight * extraScale;
        }

        public static float HeadHeightFor(string id, float extraScale)
        {
            return CharacterCatalog.Get(id).TargetHeight * extraScale + 0.36f;
        }

        public GameObject CreateWrapper(string id, float extraScale, Color tint, Transform parent)
        {
            CharacterDef def = CharacterCatalog.Get(id);
            CreateCount++;
            // The animated prefab keeps its original transforms and Animation component.
            // A RigPivot parent applies the per-character YawOffset (front = wrapper +Z)
            // and the gameplay extraScale; Meshy rig tasks already author real metres with
            // the feet at the origin, so no bounds-derived rescaling is used.
            GameObject wrapper = new GameObject("Character_" + def.Id);
            wrapper.transform.position = Vector3.zero;
            wrapper.transform.rotation = Quaternion.identity;
            wrapper.transform.localScale = Vector3.one;
            // Put the wrapper under its final parent before the legacy animation starts.
            // Moving an already playing Meshy humanoid rig afterwards can flush its
            // skinning pose into the degenerate unscaled rest state on some Unity builds.
            AttachWrapper(wrapper.transform, parent);

            GameObject prefab = LoadPrefab(def);
            if (prefab == null)
            {
                MissingAssetCount++;
                WarnOnce("missing-model-" + def.Id, "Meshy FBX missing for character '" + def.Id + "' at Resources/" + def.ModelResource + ".fbx; using a visible placeholder.");
                CreatePlaceholder(wrapper.transform, def.TargetHeight * extraScale, new Color(0.85f, 0.3f, 0.2f, 1f));
                AttachWrapper(wrapper.transform, parent);
                return wrapper;
            }

            GameObject pivot = new GameObject("RigPivot");
            pivot.transform.SetParent(wrapper.transform, false);
            pivot.transform.localPosition = Vector3.zero;
            pivot.transform.localRotation = Quaternion.identity;
            pivot.transform.localScale = Vector3.one;

            GameObject model = Object.Instantiate(prefab);
            model.name = "MeshyModel";
            model.transform.SetParent(pivot.transform, false);
            SkinnedMeshRenderer[] skinned = model.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            for (int i = 0; i < skinned.Length; i++)
            {
                // Meshy's legacied humanoid renderers otherwise keep a stale degenerate
                // local-bounds cache (hundreds of metres), which breaks culling and asset checks.
                skinned[i].updateWhenOffscreen = true;
            }

            RemoveColliders(model);
            ApplyMaterials(model, def, tint);

            // A Meshy rig task authors the FBX in real metres at exactly the height requested
            // for this character (feet at the origin). Do NOT derive a scale from immediate
            // renderer.bounds here: before the first legacy-animation sample, Meshy humanoid
            // exports expose a transient ~100x rest state. Trust the authored rig metres and
            // apply only the gameplay extraScale. Animation is initialised afterwards, when
            // the pivot already carries its final orientation and scale.
            if (model.GetComponentInChildren<Renderer>(true) == null)
            {
                MissingAssetCount++;
                WarnOnce("empty-model-" + def.Id, "Meshy model '" + def.Id + "' has no measurable renderers; using a placeholder.");
                Object.Destroy(pivot);
                CreatePlaceholder(wrapper.transform, def.TargetHeight * extraScale, new Color(0.85f, 0.3f, 0.2f, 1f));
                AttachWrapper(wrapper.transform, parent);
                return wrapper;
            }

            pivot.transform.localRotation = Quaternion.Euler(0f, def.YawOffset, 0f);
            pivot.transform.localScale = Vector3.one * Mathf.Max(0.01f, extraScale);

            CharacterAnimation animation = model.GetComponent<CharacterAnimation>();
            if (animation == null)
            {
                animation = model.AddComponent<CharacterAnimation>();
            }

            animation.Initialize(def);

            return wrapper;
        }

        private static void AttachWrapper(Transform wrapper, Transform parent)
        {
            wrapper.SetParent(parent, false);
            wrapper.localPosition = Vector3.zero;
            wrapper.localRotation = Quaternion.identity;
            wrapper.localScale = Vector3.one;
        }

        public static void RemoveColliders(GameObject root)
        {
            Collider[] colliders = root.GetComponentsInChildren<Collider>(true);
            for (int i = 0; i < colliders.Length; i++)
            {
                if (colliders[i] != null)
                {
                    Object.Destroy(colliders[i]);
                }
            }
        }

        private GameObject LoadPrefab(CharacterDef def)
        {
            if (_prefabs.TryGetValue(def.Id, out GameObject cached))
            {
                return cached;
            }

            GameObject loaded = Resources.Load<GameObject>(def.ModelResource);
            _prefabs[def.Id] = loaded;
            return loaded;
        }

        private Texture2D LoadTexture(CharacterDef def)
        {
            if (_textures.TryGetValue(def.Id, out Texture2D cached))
            {
                return cached;
            }

            Texture2D loaded = Resources.Load<Texture2D>(def.TextureResource);
            if (loaded == null)
            {
                WarnOnce("missing-texture-" + def.Id, "Meshy base-colour texture missing for character '" + def.Id + "' at Resources/" + def.TextureResource + "; using the flat tint.");
            }

            _textures[def.Id] = loaded;
            return loaded;
        }

        private void ApplyMaterials(GameObject model, CharacterDef def, Color tint)
        {
            Material material = GetOrCreateMaterial(def, tint);
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer is ParticleSystemRenderer || renderer is LineRenderer || renderer is TrailRenderer)
                {
                    continue;
                }

                Material[] shared = renderer.sharedMaterials;
                bool changed = false;
                for (int m = 0; m < shared.Length; m++)
                {
                    if (shared[m] == null || shared[m].shader == null || shared[m].shader.name.Contains("Error"))
                    {
                        shared[m] = material;
                        changed = true;
                    }
                }

                if (changed)
                {
                    renderer.sharedMaterials = shared;
                }

                // One material on every slot also keeps UV sets consistent when the FBX
                // exporter split the mesh into several sub-materials.
                for (int m = 0; m < shared.Length; m++)
                {
                    shared[m] = material;
                }

                renderer.sharedMaterials = shared;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }
        }

        private Material GetOrCreateMaterial(CharacterDef def, Color tint)
        {
            string key = def.Id + "|" + ColorUtility.ToHtmlStringRGBA(tint);
            if (_materials.TryGetValue(key, out Material cached))
            {
                return cached;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            Material material = new Material(shader)
            {
                name = "Meshy_" + def.Id + "_" + ColorUtility.ToHtmlStringRGB(tint),
                mainTexture = LoadTexture(def),
                color = tint
            };

            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", tint);
            }

            if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", 0.18f);
            }

            if (material.HasProperty("_Metallic"))
            {
                material.SetFloat("_Metallic", 0.02f);
            }

            _materials[key] = material;
            return material;
        }

        private void CreatePlaceholder(Transform parent, float height, Color color)
        {
            GameObject capsule = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            capsule.name = "MISSING_MESHY_MODEL";
            Collider collider = capsule.GetComponent<Collider>();
            if (collider != null)
            {
                Object.Destroy(collider);
            }

            capsule.transform.SetParent(parent, false);
            capsule.transform.localPosition = new Vector3(0f, height * 0.5f, 0f);
            capsule.transform.localScale = new Vector3(height * 0.45f, height * 0.5f, height * 0.45f);
            Renderer renderer = capsule.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.sharedMaterial = VisualPalette.CreateLit(color, 0.25f, false);
            }
        }

        private static bool TryGetBounds(GameObject root, out Bounds bounds, out float height)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            bounds = new Bounds();
            bool has = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];
                if (renderer == null || renderer is ParticleSystemRenderer || renderer is LineRenderer || renderer is TrailRenderer)
                {
                    continue;
                }

                if (!has)
                {
                    bounds = renderer.bounds;
                    has = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            height = has ? bounds.size.y : 0f;
            return has;
        }

        private void WarnOnce(string key, string message)
        {
            if (_warned.Add(key))
            {
                Debug.LogWarning("[Emberwatch] " + message);
            }
        }
    }
}
