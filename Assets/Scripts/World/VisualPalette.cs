using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Emberwatch
{
    /// <summary>Small procedural-art toolkit: flat-colour URP materials, cones and rings.</summary>
    public static class VisualPalette
    {
        public static readonly Color Gold = new Color(0.95f, 0.72f, 0.33f, 1f);
        public static readonly Color BrightGold = new Color(1.0f, 0.86f, 0.52f, 1f);
        public static readonly Color Paper = new Color(0.94f, 0.90f, 0.81f, 1f);
        public static readonly Color Dim = new Color(0.66f, 0.65f, 0.60f, 1f);
        public static readonly Color Ink = new Color(0.055f, 0.060f, 0.075f, 0.94f);
        public static readonly Color Panel = new Color(0.095f, 0.090f, 0.105f, 0.95f);
        public static readonly Color PanelLight = new Color(0.16f, 0.145f, 0.155f, 0.98f);
        public static readonly Color Line = new Color(0.37f, 0.32f, 0.26f, 0.95f);
        public static readonly Color Green = new Color(0.45f, 0.82f, 0.46f, 1f);
        public static readonly Color Red = new Color(0.95f, 0.34f, 0.27f, 1f);
        public static readonly Color Cyan = new Color(0.35f, 0.85f, 0.94f, 1f);
        public static readonly Color Violet = new Color(0.63f, 0.45f, 0.96f, 1f);

        public static readonly Color Grass = new Color(0.205f, 0.265f, 0.165f, 1f);
        public static readonly Color GrassDark = new Color(0.135f, 0.185f, 0.135f, 1f);
        public static readonly Color Earth = new Color(0.225f, 0.175f, 0.130f, 1f);
        public static readonly Color Stone = new Color(0.36f, 0.335f, 0.30f, 1f);
        public static readonly Color StoneLight = new Color(0.51f, 0.47f, 0.40f, 1f);
        public static readonly Color StoneDark = new Color(0.19f, 0.185f, 0.18f, 1f);
        public static readonly Color Wood = new Color(0.28f, 0.19f, 0.115f, 1f);
        public static readonly Color Pine = new Color(0.115f, 0.22f, 0.165f, 1f);
        public static readonly Color PineLight = new Color(0.18f, 0.30f, 0.20f, 1f);
        public static readonly Color Ember = new Color(1.0f, 0.47f, 0.16f, 1f);

        private static readonly Dictionary<int, Mesh> Cones = new Dictionary<int, Mesh>();

        public static Material CreateLit(Color color, float smoothness = 0.2f, bool emissive = false, Color? emission = null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            Material material = new Material(shader) { name = "EW_Lit_" + ColorUtility.ToHtmlStringRGB(color) };
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            material.color = color;

            if (material.HasProperty("_Smoothness"))
            {
                material.SetFloat("_Smoothness", smoothness);
            }

            if (material.HasProperty("_Metallic"))
            {
                material.SetFloat("_Metallic", 0f);
            }

            if (emissive)
            {
                Color e = emission ?? color;
                if (material.HasProperty("_EmissionColor"))
                {
                    material.SetColor("_EmissionColor", e * 1.6f);
                    material.EnableKeyword("_EMISSION");
                }
            }

            return material;
        }

        public static Material CreateUnlit(Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
            {
                shader = Shader.Find("Unlit/Color");
            }

            Material material = new Material(shader) { name = "EW_Unlit_" + ColorUtility.ToHtmlStringRGB(color) };
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            material.color = color;
            return material;
        }

        public static Material CreateLineMaterial(Color color)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Unlit");
            }

            Material material = new Material(shader) { name = "EW_Line_" + ColorUtility.ToHtmlStringRGB(color) };
            material.color = color;
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }

            return material;
        }

        public static GameObject CreatePrimitive(PrimitiveType type, Transform parent, string name, Vector3 localPosition,
            Vector3 localScale, Quaternion localRotation, Material material, bool keepCollider = false)
        {
            GameObject gameObject = GameObject.CreatePrimitive(type);
            gameObject.name = name;
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.localPosition = localPosition;
            gameObject.transform.localRotation = localRotation;
            gameObject.transform.localScale = localScale;
            if (!keepCollider)
            {
                Collider collider = gameObject.GetComponent<Collider>();
                if (collider != null)
                {
                    Object.Destroy(collider);
                }
            }

            Renderer renderer = gameObject.GetComponent<Renderer>();
            if (renderer != null && material != null)
            {
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.On;
                renderer.receiveShadows = true;
            }

            return gameObject;
        }

        public static GameObject CreateCone(Transform parent, string name, Vector3 localPosition, float radius, float height,
            Material material, int segments = 9)
        {
            GameObject gameObject = new GameObject(name);
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.localPosition = localPosition;
            MeshFilter filter = gameObject.AddComponent<MeshFilter>();
            filter.sharedMesh = GetConeMesh(segments);
            MeshRenderer renderer = gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            gameObject.transform.localScale = new Vector3(radius, height, radius);
            return gameObject;
        }

        private static Mesh GetConeMesh(int segments)
        {
            segments = Mathf.Max(3, segments);
            if (Cones.TryGetValue(segments, out Mesh cached))
            {
                return cached;
            }

            Vector3[] vertices = new Vector3[segments + 2];
            for (int i = 0; i < segments; i++)
            {
                float a = (i / (float)segments) * Mathf.PI * 2f;
                vertices[i] = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            }

            vertices[segments] = new Vector3(0f, 1f, 0f);       // apex
            vertices[segments + 1] = Vector3.zero;               // base centre

            List<int> triangles = new List<int>();
            for (int i = 0; i < segments; i++)
            {
                int next = (i + 1) % segments;
                triangles.Add(i);
                triangles.Add(segments);
                triangles.Add(next);
                triangles.Add(segments + 1);
                triangles.Add(next);
                triangles.Add(i);
            }

            Mesh mesh = new Mesh { name = "EW_Cone_" + segments };
            mesh.vertices = vertices;
            mesh.triangles = triangles.ToArray();
            mesh.RecalculateBounds();
            mesh.RecalculateNormals();
            Cones[segments] = mesh;
            return mesh;
        }

        public static LineRenderer CreateGroundRing(Transform parent, string name, Vector3 localPosition, float radius,
            Color color, float width = 0.06f, int segments = 64)
        {
            GameObject gameObject = new GameObject(name);
            gameObject.transform.SetParent(parent, false);
            gameObject.transform.localPosition = localPosition;
            gameObject.transform.localRotation = Quaternion.identity;
            LineRenderer line = gameObject.AddComponent<LineRenderer>();
            line.useWorldSpace = false;
            line.loop = true;
            line.positionCount = segments;
            line.startWidth = width;
            line.endWidth = width;
            line.numCornerVertices = 2;
            line.numCapVertices = 2;
            line.material = CreateLineMaterial(color);
            line.startColor = color;
            line.endColor = color;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            for (int i = 0; i < segments; i++)
            {
                float a = (i / (float)segments) * Mathf.PI * 2f;
                line.SetPosition(i, new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius));
            }

            return line;
        }
    }
}
