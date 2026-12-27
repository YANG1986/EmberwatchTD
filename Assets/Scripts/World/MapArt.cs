using System.Collections.Generic;
using UnityEngine;

namespace Emberwatch
{
    /// <summary>
    /// Art-direction helpers for the bright jade-and-ivory "radiant rift" look: procedural
    /// colour textures, marble/gold/crystal materials and reusable fantasy scenery pieces.
    /// It is an original MOBA-inspired art direction, not a copy of any specific map.
    /// </summary>
    public sealed class MapMaterials
    {
        public Material grass;
        public Material grassDark;
        public Material grassLight;
        public Material earth;
        public Material marble;
        public Material marbleWarm;
        public Material marbleCool;
        public Material marbleDark;
        public Material gold;
        public Material goldGlow;
        public Material jade;
        public Material jadeGlow;
        public Material cyanGlow;
        public Material cyanCore;
        public Material wood;
        public Material leafDark;
        public Material leafMid;
        public Material leafLight;
        public Material leafTeal;
        public Material blossom;
        public Material blossomGold;
        public Material clothRed;
        public Material clothBlue;
        public Material stone;
        public Material stoneDark;
        public Material water;
        public Material pathA;
        public Material pathB;
        public Material pathC;
    }

    public static class MapArt
    {
        private static readonly Dictionary<string, Mesh> TorusMeshes = new Dictionary<string, Mesh>();
        private static MapMaterials _cachedMaterials;

        public static MapMaterials CreateMaterials()
        {
            if (_cachedMaterials != null)
            {
                // Materials are shared across the arena lifetime; the game has one arena.
                return _cachedMaterials;
            }

            Texture2D grassTexture = MakeGrassTexture(256);
            Texture2D marbleTexture = MakeMarbleTexture(256);
            Texture2D waterTexture = MakeWaterTexture(256);
            Texture2D handPaintedGrass = Resources.Load<Texture2D>("MapV2/Textures/grass_albedo");
            Texture2D groundGrassTexture = handPaintedGrass != null ? handPaintedGrass : grassTexture;
            Vector2 groundGrassTiling = handPaintedGrass != null ? new Vector2(5f, 3.35f) : new Vector2(7f, 5f);

            MapMaterials m = new MapMaterials
            {
                grass = TexturedMaterial("JadeGrass", groundGrassTexture, Color.white, groundGrassTiling, 0.08f),
                grassDark = TexturedMaterial("JadeGrassDark", grassTexture, new Color(0.72f, 0.84f, 0.78f, 1f), new Vector2(5f, 4f), 0.05f),
                grassLight = TexturedMaterial("JadeGrassLight", grassTexture, new Color(1.04f, 1.06f, 0.94f, 1f), new Vector2(4f, 3f), 0.05f),
                earth = VisualPalette.CreateLit(new Color(0.17f, 0.22f, 0.2f, 1f), 0.05f),
                marble = TexturedMaterial("IvoryMarble", marbleTexture, Color.white, new Vector2(1f, 1f), 0.34f),
                marbleWarm = TexturedMaterial("WarmMarble", marbleTexture, new Color(1f, 0.96f, 0.88f, 1f), new Vector2(1f, 1f), 0.34f),
                marbleCool = TexturedMaterial("CoolMarble", marbleTexture, new Color(0.86f, 0.92f, 0.97f, 1f), new Vector2(1f, 1f), 0.4f),
                marbleDark = TexturedMaterial("BlueMarble", marbleTexture, new Color(0.42f, 0.52f, 0.6f, 1f), new Vector2(1.5f, 1.5f), 0.3f),
                pathA = TexturedMaterial("LaneSlabA", marbleTexture, Color.white, new Vector2(1f, 0.8f), 0.34f),
                pathB = TexturedMaterial("LaneSlabB", marbleTexture, new Color(0.94f, 0.94f, 0.9f, 1f), new Vector2(1.1f, 0.9f), 0.34f),
                pathC = TexturedMaterial("LaneSlabC", marbleTexture, new Color(0.88f, 0.93f, 0.95f, 1f), new Vector2(0.9f, 0.8f), 0.38f),
                gold = VisualPalette.CreateLit(new Color(0.9f, 0.68f, 0.3f, 1f), 0.66f),
                goldGlow = VisualPalette.CreateLit(new Color(1f, 0.76f, 0.36f, 1f), 0.45f, true, new Color(0.32f, 0.19f, 0.05f)),
                jade = VisualPalette.CreateLit(new Color(0.22f, 0.56f, 0.43f, 1f), 0.58f),
                jadeGlow = VisualPalette.CreateLit(new Color(0.16f, 0.74f, 0.55f, 1f), 0.45f, true, new Color(0.1f, 0.4f, 0.3f)),
                cyanGlow = VisualPalette.CreateLit(new Color(0.18f, 0.7f, 0.95f, 1f), 0.5f, true, new Color(0.08f, 0.35f, 0.65f)),
                cyanCore = VisualPalette.CreateLit(new Color(0.82f, 0.94f, 1f, 1f), 0.25f, true, new Color(0.4f, 0.7f, 0.9f)),
                wood = VisualPalette.CreateLit(new Color(0.3f, 0.21f, 0.14f, 1f), 0.12f),
                leafDark = VisualPalette.CreateLit(new Color(0.055f, 0.26f, 0.16f, 1f), 0.08f),
                leafMid = VisualPalette.CreateLit(new Color(0.085f, 0.33f, 0.18f, 1f), 0.08f),
                leafLight = VisualPalette.CreateLit(new Color(0.22f, 0.48f, 0.23f, 1f), 0.08f),
                leafTeal = VisualPalette.CreateLit(new Color(0.05f, 0.29f, 0.26f, 1f), 0.08f),
                blossom = VisualPalette.CreateLit(new Color(1f, 0.48f, 0.62f, 1f), 0.25f, true, new Color(0.28f, 0.06f, 0.1f)),
                blossomGold = VisualPalette.CreateLit(new Color(1f, 0.78f, 0.28f, 1f), 0.25f, true, new Color(0.3f, 0.2f, 0.03f)),
                clothRed = VisualPalette.CreateLit(new Color(0.55f, 0.12f, 0.13f, 1f), 0.08f),
                clothBlue = VisualPalette.CreateLit(new Color(0.06f, 0.22f, 0.46f, 1f), 0.1f),
                stone = VisualPalette.CreateLit(new Color(0.38f, 0.48f, 0.5f, 1f), 0.18f),
                stoneDark = VisualPalette.CreateLit(new Color(0.12f, 0.19f, 0.21f, 1f), 0.12f),
                water = TexturedMaterial("RadiantWater", waterTexture, Color.white, new Vector2(5f, 4f), 0.68f)
            };
            m.water.SetFloat("_Metallic", 0.02f);
            _cachedMaterials = m;
            return m;
        }

        public static Material TexturedMaterial(string name, Texture2D texture, Color tint, Vector2 tiling, float smoothness)
        {
            Material material = VisualPalette.CreateLit(tint, smoothness, false, null);
            material.name = name;
            material.mainTexture = texture;
            material.mainTextureScale = tiling;
            return material;
        }

        public static Texture2D MakeGrassTexture(int size)
        {
            Color deep = new Color(0.045f, 0.155f, 0.105f, 1f);
            Color mid = new Color(0.085f, 0.27f, 0.165f, 1f);
            Color light = new Color(0.20f, 0.43f, 0.23f, 1f);
            Color sparkle = new Color(0.36f, 0.56f, 0.30f, 1f);
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "ProceduralJadeGrass", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear,
                anisoLevel = 4
            };
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;
                    float large = Mathf.PerlinNoise(u * 3.2f + 4.1f, v * 3.2f + 8.7f);
                    float medium = Mathf.PerlinNoise(u * 11f + 21f, v * 11f + 5f);
                    float small = Mathf.PerlinNoise(u * 37f + 3f, v * 37f + 44f);
                    float n = Mathf.Clamp01(large * 0.55f + medium * 0.3f + small * 0.15f);
                    Color c = Color.Lerp(deep, mid, Mathf.SmoothStep(0f, 1f, n));
                    c = Color.Lerp(c, light, Mathf.SmoothStep(0.55f, 0.95f, medium) * 0.65f);
                    float glint = Mathf.SmoothStep(0.78f, 0.97f, small) * Mathf.SmoothStep(0.55f, 0.9f, large);
                    c = Color.Lerp(c, sparkle, glint * 0.5f);
                    // Gentle colour drift keeps the tile from looking mechanically repeated.
                    c.r += (large - 0.5f) * 0.025f;
                    c.b += (medium - 0.5f) * 0.035f;
                    c.a = 1f;
                    pixels[y * size + x] = c;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(true, false);
            return texture;
        }

        public static Texture2D MakeMarbleTexture(int size)
        {
            Color baseColor = new Color(0.92f, 0.89f, 0.82f, 1f);
            Color shade = new Color(0.78f, 0.8f, 0.78f, 1f);
            Color gold = new Color(0.8f, 0.64f, 0.36f, 1f);
            Color blue = new Color(0.68f, 0.79f, 0.85f, 1f);
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "ProceduralIvoryMarble", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear,
                anisoLevel = 4
            };
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;
                    float warp = Mathf.PerlinNoise(u * 2.5f + .4f, v * 2.5f + 2.2f);
                    float vein = Mathf.Abs(Mathf.Sin((u * 3f + v * 2f + warp * 1.7f) * Mathf.PI));
                    vein = Mathf.Pow(vein, 22f);
                    float clouds = Mathf.PerlinNoise(u * 5f + 13f, v * 5f + 6f);
                    Color c = Color.Lerp(baseColor, shade, Mathf.Clamp01(clouds * 0.35f - 0.05f));
                    c = Color.Lerp(c, blue, vein * 0.16f);
                    float goldLine = Mathf.SmoothStep(0.985f, 0.999f, Mathf.PerlinNoise(u * 8f + 1f, v * 8f + 19f));
                    c = Color.Lerp(c, gold, goldLine * 0.55f);
                    // Subtle tile seam, like large ceremonial floor slabs.
                    float seamX = Mathf.Min(u, 1f - u);
                    float seamY = Mathf.Min(v, 1f - v);
                    float seam = Mathf.SmoothStep(0.022f, 0.006f, Mathf.Min(seamX, seamY));
                    c = Color.Lerp(c, shade * 0.82f, seam * 0.45f);
                    c.a = 1f;
                    pixels[y * size + x] = c;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(true, false);
            return texture;
        }

        public static Texture2D MakeWaterTexture(int size)
        {
            Color deep = new Color(0.012f, 0.095f, 0.17f, 1f);
            Color mid = new Color(0.022f, 0.21f, 0.31f, 1f);
            Color bright = new Color(0.14f, 0.55f, 0.62f, 1f);
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                name = "ProceduralRadiantWater", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear,
                anisoLevel = 4
            };
            Color[] pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = x / (float)size;
                    float v = y / (float)size;
                    float waveA = Mathf.Sin((u * 3f + v * 1.2f) * Mathf.PI * 2f);
                    float waveB = Mathf.Sin((v * 4f - u * 1.5f) * Mathf.PI * 2f + 1.4f);
                    float n = Mathf.PerlinNoise(u * 5f + 9f, v * 4f + 3f);
                    float ripple = Mathf.Clamp01(0.5f + waveA * 0.2f + waveB * 0.16f + (n - 0.5f) * 0.35f);
                    Color c = Color.Lerp(deep, mid, ripple);
                    float foam = Mathf.SmoothStep(0.84f, 0.98f, ripple);
                    c = Color.Lerp(c, bright, foam * 0.65f);
                    c.a = 1f;
                    pixels[y * size + x] = c;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(true, false);
            return texture;
        }

        public static GameObject Cylinder(Transform parent, string name, Vector3 xzPosition, float radius, float height,
            float bottomY, Material material, bool shadows = true)
        {
            GameObject go = VisualPalette.CreatePrimitive(PrimitiveType.Cylinder, parent, name,
                new Vector3(xzPosition.x, bottomY + height * 0.5f, xzPosition.z),
                new Vector3(radius * 2f, height * 0.5f, radius * 2f), Quaternion.identity, material);
            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            return go;
        }

        public static GameObject Sphere(Transform parent, string name, Vector3 localPosition, Vector3 localScale,
            Material material, bool shadows = true)
        {
            GameObject go = VisualPalette.CreatePrimitive(PrimitiveType.Sphere, parent, name, localPosition, localScale,
                Quaternion.identity, material);
            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            return go;
        }

        public static GameObject Box(Transform parent, string name, Vector3 localPosition, Vector3 localScale,
            Quaternion localRotation, Material material, bool shadows = true)
        {
            GameObject go = VisualPalette.CreatePrimitive(PrimitiveType.Cube, parent, name, localPosition, localScale,
                localRotation, material);
            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer != null)
            {
                renderer.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            return go;
        }

        public static Mesh CreateTorusMesh(float majorRadius, float tubeRadius, int majorSegments = 40, int minorSegments = 8)
        {
            string key = majorRadius.ToString("0.###") + "|" + tubeRadius.ToString("0.###") + "|" + majorSegments + "|" + minorSegments;
            if (TorusMeshes.TryGetValue(key, out Mesh cached))
            {
                return cached;
            }

            int columns = minorSegments + 1;
            int rows = majorSegments + 1;
            Vector3[] vertices = new Vector3[columns * rows];
            Vector2[] uvs = new Vector2[vertices.Length];
            for (int i = 0; i < rows; i++)
            {
                float theta = (i / (float)majorSegments) * Mathf.PI * 2f;
                for (int j = 0; j < columns; j++)
                {
                    float phi = (j / (float)minorSegments) * Mathf.PI * 2f;
                    float r = majorRadius + tubeRadius * Mathf.Cos(phi);
                    vertices[i * columns + j] = new Vector3(Mathf.Cos(theta) * r, tubeRadius * Mathf.Sin(phi),
                        Mathf.Sin(theta) * r);
                    uvs[i * columns + j] = new Vector2(i / (float)majorSegments, j / (float)minorSegments);
                }
            }

            int[] triangles = new int[majorSegments * minorSegments * 6];
            int index = 0;
            for (int i = 0; i < majorSegments; i++)
            {
                for (int j = 0; j < minorSegments; j++)
                {
                    int a = i * columns + j;
                    int b = (i + 1) * columns + j;
                    int c = i * columns + j + 1;
                    int d = (i + 1) * columns + j + 1;
                    triangles[index++] = a;
                    triangles[index++] = b;
                    triangles[index++] = c;
                    triangles[index++] = b;
                    triangles[index++] = d;
                    triangles[index++] = c;
                }
            }

            Mesh mesh = new Mesh { name = "EW_Torus_" + majorRadius.ToString("0.###") };
            mesh.vertices = vertices;
            mesh.uv = uvs;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            TorusMeshes[key] = mesh;
            return mesh;
        }

        public static GameObject Torus(Transform parent, string name, Vector3 localPosition, Quaternion localRotation,
            float majorRadius, float tubeRadius, Material material, bool shadows = true)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            go.transform.localRotation = localRotation;
            MeshFilter filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = CreateTorusMesh(majorRadius, tubeRadius);
            MeshRenderer renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = shadows
                ? UnityEngine.Rendering.ShadowCastingMode.On
                : UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = shadows;
            return go;
        }

        public static void BuildRoundTree(Transform parent, Vector3 position, float scale, MapMaterials m, int seed,
            bool blossoms)
        {
            System.Random rng = new System.Random(seed);
            Transform tree = new GameObject("JadeTree_" + seed).transform;
            tree.SetParent(parent, false);
            tree.localPosition = position;
            tree.localScale = Vector3.one * scale;

            Cylinder(tree, "Trunk", Vector3.zero, 0.19f, 1.7f, 0f, m.wood);
            Cylinder(tree, "Roots", Vector3.zero, 0.3f, 0.18f, 0f, m.wood);
            float wobble = (float)(rng.NextDouble() - 0.5) * 0.25f;
            Sphere(tree, "CanopyDark", new Vector3(wobble, 2.25f, 0.05f), new Vector3(2.05f, 1.55f, 2.05f), m.leafDark);
            Sphere(tree, "CanopyMidA", new Vector3(0.72f + wobble, 2.0f, 0.25f), new Vector3(1.55f, 1.3f, 1.55f), m.leafMid);
            Sphere(tree, "CanopyMidB", new Vector3(-0.72f + wobble, 2.05f, -0.22f), new Vector3(1.6f, 1.25f, 1.6f), m.leafMid);
            Sphere(tree, "CanopyLightA", new Vector3(0.1f + wobble, 2.82f, 0.1f), new Vector3(1.45f, 1.15f, 1.45f), m.leafLight);
            Sphere(tree, "CanopyTeal", new Vector3(-0.2f + wobble, 2.35f, 0.72f), new Vector3(1.25f, 1.0f, 1.25f), m.leafTeal);
            Sphere(tree, "CanopyCap", new Vector3(0.35f + wobble, 3.12f, -0.15f), new Vector3(0.95f, 0.78f, 0.95f), m.leafLight);

            if (blossoms)
            {
                Material petal = rng.NextDouble() > 0.45 ? m.blossom : m.blossomGold;
                for (int i = 0; i < 10; i++)
                {
                    float angle = (float)rng.NextDouble() * Mathf.PI * 2f;
                    float radius = 0.3f + (float)rng.NextDouble() * 0.65f;
                    float y = 2.28f + (float)rng.NextDouble() * 0.75f;
                    float s = 0.13f + (float)rng.NextDouble() * 0.12f;
                    Sphere(tree, "Blossom_" + i, new Vector3(Mathf.Cos(angle) * radius + wobble, y, Mathf.Sin(angle) * radius),
                        Vector3.one * s, petal, false);
                }
            }
        }

        public static void BuildObelisk(Transform parent, Vector3 position, float height, MapMaterials m, float yaw,
            bool withCrystal)
        {
            Transform obelisk = new GameObject("Obelisk").transform;
            obelisk.SetParent(parent, false);
            obelisk.localPosition = position;
            obelisk.localRotation = Quaternion.Euler(0f, yaw, 0f);
            Box(obelisk, "Plinth", new Vector3(0f, 0.15f, 0f), new Vector3(1.15f, 0.3f, 1.15f),
                Quaternion.Euler(0f, 45f, 0f), m.marbleCool);
            Box(obelisk, "PlinthTop", new Vector3(0f, 0.36f, 0f), new Vector3(0.82f, 0.16f, 0.82f),
                Quaternion.identity, m.marbleWarm);
            Cylinder(obelisk, "Shaft", Vector3.zero, 0.3f, height, 0.44f, m.marbleWarm);
            Cylinder(obelisk, "BandLow", Vector3.zero, 0.4f, 0.11f, 0.52f, m.gold);
            Cylinder(obelisk, "BandMid", Vector3.zero, 0.355f, 0.13f, 0.44f + height * 0.58f, m.gold);
            Cylinder(obelisk, "Capital", Vector3.zero, 0.46f, 0.2f, 0.44f + height - 0.14f, m.marbleCool);
            Cylinder(obelisk, "CapitalBand", Vector3.zero, 0.5f, 0.09f, 0.44f + height + 0.05f, m.gold);
            GameObject cap = VisualPalette.CreateCone(obelisk, "Spire", new Vector3(0f, 0.44f + height + 0.12f, 0f),
                0.38f, 0.85f, m.gold, 6);
            cap.name = "Spire";
            if (withCrystal)
            {
                GameObject crystal = Box(obelisk, "Crystal", new Vector3(0f, 0.44f + height + 1.22f, 0f),
                    new Vector3(0.3f, 0.56f, 0.3f), Quaternion.Euler(35f, 45f, 35f), m.cyanGlow, false);
                crystal.name = "Crystal";
                Sphere(obelisk, "CrystalGlow", new Vector3(0f, 0.44f + height + 1.22f, 0f), Vector3.one * 0.85f,
                    m.cyanCore, false).GetComponent<Renderer>().sharedMaterial = VisualPalette.CreateLineMaterial(new Color(0.3f, 0.8f, 1f, 0.2f));
            }
        }

        public static void BuildLily(Transform parent, Vector3 position, float radius, MapMaterials m)
        {
            Transform lily = new GameObject("Lily").transform;
            lily.SetParent(parent, false);
            lily.localPosition = position;
            Cylinder(lily, "Pad", Vector3.zero, radius, 0.035f, 0f, m.jade, false);
            for (int i = 0; i < 5; i++)
            {
                float a = (i / 5f) * Mathf.PI * 2f;
                Vector3 p = new Vector3(Mathf.Cos(a) * radius * 0.36f, 0.14f, Mathf.Sin(a) * radius * 0.36f);
                Sphere(lily, "Petal_" + i, p, new Vector3(radius * 0.34f, radius * 0.2f, radius * 0.34f),
                    i % 2 == 0 ? m.blossom : m.marbleWarm, false);
            }

            Sphere(lily, "Bud", new Vector3(0f, 0.17f, 0f), Vector3.one * radius * 0.36f, m.blossomGold, false);
        }
    }
}
