using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Emberwatch
{
    public sealed class TowerPad : MonoBehaviour
    {
        public int Index;
        public TowerController Tower;
        public GameObject SelectionRing;

        public bool IsEmpty
        {
            get { return Tower == null; }
        }

        public Vector3 MountPoint
        {
            get { return transform.position + Vector3.up * ArenaLayout.PadTopY; }
        }

        public void SetHighlighted(bool highlighted)
        {
            if (SelectionRing != null)
            {
                SelectionRing.SetActive(highlighted);
            }
        }
    }

    public sealed class ArenaBuildResult
    {
        public Camera Camera;
        public TowerPad[] Pads;
        public Transform PortalCrystal;
        public Vector3 PortalCrystalBasePosition;
        public Light PortalLight;
    }

    public sealed class Spinner : MonoBehaviour
    {
        public Vector3 localAxis = Vector3.up;
        public float degreesPerSecond = 25f;

        private void Update()
        {
            transform.Rotate(localAxis, degreesPerSecond * Time.unscaledDeltaTime, Space.Self);
        }
    }

    public sealed class WaterScroller : MonoBehaviour
    {
        private Material _material;
        private Vector2 _speed;
        private Vector2 _offset;

        public void Initialize(Material material, Vector2 speed)
        {
            _material = material;
            _speed = speed;
            _offset = material != null ? material.mainTextureOffset : Vector2.zero;
        }

        private void Update()
        {
            if (_material == null)
            {
                return;
            }

            _offset += _speed * Time.unscaledDeltaTime;
            _material.mainTextureOffset = _offset;
        }
    }

    /// <summary>
    /// Original jade-and-ivory "radiant rift" diorama: luminous water moat, marble lane with gold
    /// inlays and corner daises, ornate gate, floating crystal nexus, jade gardens and obelisks.
    /// All gameplay coordinates still come from ArenaLayout; only the presentation changed.
    /// </summary>
    public static class ArenaBuilder
    {
        public static ArenaBuildResult Build(Transform gameRoot)
        {
            Transform arena = new GameObject("Arena").transform;
            arena.SetParent(gameRoot, false);
            MapMaterials m = MapArt.CreateMaterials();
            Material ember = VisualPalette.CreateLit(new Color(0.95f, 0.42f, 0.16f, 1f), 0.35f, true,
                new Color(0.35f, 0.1f, 0.02f));
            Material emberCore = VisualPalette.CreateLit(new Color(1f, 0.8f, 0.5f, 1f), 0.25f, true,
                new Color(0.45f, 0.25f, 0.08f));

            // Radiant moat: a huge luminous water plane fills the formerly black backdrop.
            GameObject moat = MapArt.Box(arena, "RadiantMoat", new Vector3(0f, -0.8f, 0f),
                new Vector3(52f, 0.6f, 40f), Quaternion.identity, m.water, false);
            moat.AddComponent<WaterScroller>().Initialize(m.water, new Vector2(0.012f, 0.006f));

            BuildIsland(arena, m);
            BuildPath(arena, m);
            TowerPad[] pads = BuildPads(arena, m);
            BuildGate(arena, m, ember, emberCore);
            PortalParts portal = BuildPortal(arena, m);
            BuildScenery(arena, m);

            VfxManager.AmbientAura(arena, new Vector3(-12.35f, 4.6f, 3.5f), new Color(1f, 0.55f, 0.25f, 0.9f),
                1.25f, 5f, 0.16f, 2.6f, 0.35f);
            VfxManager.AmbientAura(arena, new Vector3(12.65f, 2.2f, -3.5f), new Color(0.45f, 0.86f, 1f, 0.9f),
                1.0f, 8f, 0.14f, 2.5f, 0.42f);
            VfxManager.AmbientAura(arena, new Vector3(0f, 4.0f, 0f), new Color(1f, 0.86f, 0.5f, 0.6f),
                8f, 4f, 0.095f, 5.0f, 0.12f);

            ArenaBuildResult result = new ArenaBuildResult
            {
                Pads = pads,
                PortalCrystal = portal.Crystal,
                PortalCrystalBasePosition = portal.Crystal != null ? portal.Crystal.position : portal.Light.transform.position,
                PortalLight = portal.Light
            };

            result.Camera = BuildCamera(arena.gameObject);
            BuildLighting(arena);
            return result;
        }

        private static void BuildIsland(Transform arena, MapMaterials m)
        {
            Transform ground = new GameObject("Ground").transform;
            ground.SetParent(arena, false);

            // White marble island skirt, visible from the waterline up to just below the grass.
            MapArt.Box(ground, "IslandBase", new Vector3(0f, -0.34f, 0f), new Vector3(27.75f, 0.6f, 18.75f),
                Quaternion.identity, m.marbleDark);
            MapArt.Box(ground, "BaseGoldFront", new Vector3(0f, -0.16f, -9.385f), new Vector3(27.95f, 0.085f, 0.09f),
                Quaternion.identity, m.gold);
            MapArt.Box(ground, "BaseGoldBack", new Vector3(0f, -0.16f, 9.385f), new Vector3(27.95f, 0.085f, 0.09f),
                Quaternion.identity, m.gold);
            MapArt.Box(ground, "BaseGoldLeft", new Vector3(-13.885f, -0.16f, 0f), new Vector3(0.09f, 0.085f, 18.85f),
                Quaternion.identity, m.gold);
            MapArt.Box(ground, "BaseGoldRight", new Vector3(13.885f, -0.16f, 0f), new Vector3(0.09f, 0.085f, 18.85f),
                Quaternion.identity, m.gold);

            GameObject groundTop = VisualPalette.CreatePrimitive(PrimitiveType.Cube, ground, "GroundTop",
                new Vector3(0f, -0.25f, 0f), new Vector3(ArenaLayout.HalfWidth * 2f, 0.5f, ArenaLayout.HalfDepth * 2f),
                Quaternion.identity, m.grass, true);
            groundTop.AddComponent<GroundClickArea>();

            // Ivory-and-gold rim terrace.
            MapArt.Box(ground, "RimFront", new Vector3(0f, 0.055f, -8.86f), new Vector3(27.15f, 0.13f, 0.3f),
                Quaternion.identity, m.marbleCool);
            MapArt.Box(ground, "RimBack", new Vector3(0f, 0.055f, 8.86f), new Vector3(27.15f, 0.13f, 0.3f),
                Quaternion.identity, m.marbleCool);
            MapArt.Box(ground, "RimLeft", new Vector3(-13.36f, 0.055f, 0f), new Vector3(0.3f, 0.13f, 18.05f),
                Quaternion.identity, m.marbleCool);
            MapArt.Box(ground, "RimRight", new Vector3(13.36f, 0.055f, 0f), new Vector3(0.3f, 0.13f, 18.05f),
                Quaternion.identity, m.marbleCool);

            MapArt.Box(ground, "RimGoldFront", new Vector3(0f, 0.126f, -8.86f), new Vector3(27.1f, 0.03f, 0.1f),
                Quaternion.identity, m.gold);
            MapArt.Box(ground, "RimGoldBack", new Vector3(0f, 0.126f, 8.86f), new Vector3(27.1f, 0.03f, 0.1f),
                Quaternion.identity, m.gold);
            MapArt.Box(ground, "RimGoldLeft", new Vector3(-13.36f, 0.126f, 0f), new Vector3(0.1f, 0.03f, 18f),
                Quaternion.identity, m.gold);
            MapArt.Box(ground, "RimGoldRight", new Vector3(13.36f, 0.126f, 0f), new Vector3(0.1f, 0.03f, 18f),
                Quaternion.identity, m.gold);

            Vector2[] corners =
            {
                new Vector2(-13.3f, -8.8f), new Vector2(13.3f, -8.8f),
                new Vector2(-13.3f, 8.8f), new Vector2(13.3f, 8.8f)
            };
            for (int i = 0; i < corners.Length; i++)
            {
                MapArt.Cylinder(ground, "CornerPost_" + i, new Vector3(corners[i].x, 0f, corners[i].y), 0.25f, 0.5f,
                    0.01f, m.marbleWarm);
                MapArt.Sphere(ground, "CornerOrb_" + i, new Vector3(corners[i].x, 0.64f, corners[i].y),
                    Vector3.one * 0.27f, m.goldGlow, false);
            }
        }

        private static void BuildPath(Transform arena, MapMaterials m)
        {
            Transform pathRoot = new GameObject("Path").transform;
            pathRoot.SetParent(arena, false);
            Texture2D laneTexture = Resources.Load<Texture2D>("MapV2/Textures/lane_albedo");
            const float worldTile = 6.4f;
            Vector2[] points = ArenaLayout.WaypointData;
            for (int i = 1; i < points.Length; i++)
            {
                Vector2 a = points[i - 1];
                Vector2 b = points[i];
                Vector2 delta = b - a;
                float length = delta.magnitude;
                Vector2 direction = delta / length;
                Vector2 perpendicular = new Vector2(-direction.y, direction.x);
                Vector3 midpoint = new Vector3((a.x + b.x) * 0.5f, 0f, (a.y + b.y) * 0.5f);
                Quaternion rotation = Quaternion.Euler(0f, Mathf.Atan2(delta.x, delta.y) * Mathf.Rad2Deg, 0f);

                MapArt.Box(pathRoot, "LaneBed_" + i, midpoint + new Vector3(0f, 0.036f, 0f),
                    new Vector3(3.22f, 0.05f, length + 0.14f), rotation, m.marbleDark, false);
                Material surfaceMaterial = laneTexture != null
                    ? MapArt.TexturedMaterial("LaneSurface_" + i, laneTexture, Color.white,
                        new Vector2(2.72f / worldTile, (length + 0.04f) / worldTile), 0.32f)
                    : m.pathA;
                MapArt.Box(pathRoot, "LaneOrnateSurface_" + i, midpoint + new Vector3(0f, 0.078f, 0f),
                    new Vector3(2.72f, 0.064f, length + 0.04f), rotation, surfaceMaterial);

                // Trim the raised gold curbs short of every corner dais; otherwise their
                // straight runs cross above the circular plazas and form a plus-shaped rail.
                float trimStart = i > 1 ? 1.52f : 0.1f;
                float trimEnd = i < points.Length - 1 ? 1.52f : 0.15f;
                float usable = length - trimStart - trimEnd;
                if (usable < 0.8f)
                {
                    trimStart = 0.08f;
                    trimEnd = 0.08f;
                    usable = length - 0.16f;
                }

                Vector2 curbCenter = a + delta * ((trimStart + usable * 0.5f) / length);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 curb = new Vector3(curbCenter.x + perpendicular.x * side * 1.43f, 0.1f,
                        curbCenter.y + perpendicular.y * side * 1.43f);
                    MapArt.Box(pathRoot, "LaneCurbGold_" + i + "_" + side, curb,
                        new Vector3(0.16f, 0.075f, usable), rotation, m.gold);
                    Vector3 trim = new Vector3(curbCenter.x + perpendicular.x * side * 1.29f, 0.113f,
                        curbCenter.y + perpendicular.y * side * 1.29f);
                    MapArt.Box(pathRoot, "LaneTrim_" + i + "_" + side, trim,
                        new Vector3(0.035f, 0.02f, Mathf.Max(0.2f, usable - 0.06f)), rotation, m.gold, false);
                    Vector3 edge = midpoint + new Vector3(perpendicular.x * side * 1.54f, 0.085f, perpendicular.y * side * 1.54f);
                    MapArt.Box(pathRoot, "LaneGlowEdge_" + i + "_" + side, edge,
                        new Vector3(0.05f, 0.03f, length), rotation, m.jadeGlow, false);
                }

            }

            // Ceremonial round daises cover every corner join.
            for (int i = 1; i < points.Length - 1; i++)
            {
                Vector2 p = points[i];
                Vector3 xz = new Vector3(p.x, 0f, p.y);
                Material daisMaterial = laneTexture != null
                    ? MapArt.TexturedMaterial("CornerDaisOrnate_" + i, laneTexture, new Color(1f, 0.98f, 0.93f, 1f),
                        new Vector2(1.8f, 1.8f), 0.3f)
                    : m.marbleWarm;
                MapArt.Cylinder(pathRoot, "CornerDais_" + i, xz, 1.62f, 0.095f, 0.015f, daisMaterial);
                MapArt.Torus(pathRoot, "CornerRingGold_" + i, new Vector3(p.x, 0.114f, p.y), Quaternion.identity,
                    1.48f, 0.036f, m.gold, false);
                MapArt.Torus(pathRoot, "CornerRingJade_" + i, new Vector3(p.x, 0.122f, p.y), Quaternion.identity,
                    1.13f, 0.018f, m.jadeGlow, false);
            }
        }

        private static TowerPad[] BuildPads(Transform arena, MapMaterials m)
        {
            Transform padsRoot = new GameObject("TowerPads").transform;
            padsRoot.SetParent(arena, false);
            TowerPad[] pads = new TowerPad[ArenaLayout.PadData.Length];
            for (int i = 0; i < ArenaLayout.PadData.Length; i++)
            {
                Vector2 p = ArenaLayout.PadData[i];
                GameObject padObject = new GameObject("TowerPad_" + (i + 1));
                padObject.transform.SetParent(padsRoot, false);
                padObject.transform.localPosition = new Vector3(p.x, 0f, p.y);
                TowerPad pad = padObject.AddComponent<TowerPad>();
                pad.Index = i;

                // A single generous box collider makes world clicks reliable on every platform
                // (the high-detail pedestal below is collider-free).
                BoxCollider collider = padObject.AddComponent<BoxCollider>();
                collider.center = new Vector3(0f, 0.19f, 0f);
                collider.size = new Vector3(2.45f, 0.5f, 2.45f);

                // v3 hero pedestal: hand-painted lotus-and-jade circular dais from Meshy.
                // Its authored aspect (height ≈ 0.148 × width) gives a top at ≈0.37 m for
                // the 2.5 m footprint; ArenaLayout.PadTopY is matched to that top.
                GameObject pedestal = EnvironmentProps.Place("Pedestal", padObject.transform, Vector3.zero,
                    (i * 45f) % 360f, 2.5f, true, 0.005f, 0.3f);
                if (pedestal == null)
                {
                    MapArt.Cylinder(padObject.transform, "FallbackBase", Vector3.zero, 1.1f, 0.38f, 0f, m.marbleWarm);
                }

                VisualPalette.CreateGroundRing(padObject.transform, "BuildMark", new Vector3(0f, 0.055f, 0f), 1.46f,
                    new Color(0.36f, 0.95f, 0.82f, 0.55f), 0.05f, 56);
                LineRenderer selection = VisualPalette.CreateGroundRing(padObject.transform, "SelectionRing",
                    new Vector3(0f, 0.075f, 0f), 1.58f, VisualPalette.BrightGold, 0.085f, 64);
                pad.SelectionRing = selection.gameObject;
                pad.SelectionRing.SetActive(false);
                pads[i] = pad;
            }

            return pads;
        }

        private static void BuildGate(Transform arena, MapMaterials m, Material ember, Material emberCore)
        {
            Transform gate = new GameObject("SpawnGate").transform;
            gate.SetParent(arena, false);
            gate.localPosition = new Vector3(-12.35f, 0f, ArenaLayout.SpawnPoint.y);

            // Left spawn landmark: the user-supplied "Tuff Ash Portal" replaces the previous
            // Meshy jade gateway. Its source opens along local Z; yaw 90 turns the passage
            // across the lane so units travel along +X through it. Its PBR normal/metal maps
            // are loaded by EnvironmentProps.GetMaterial.
            GameObject prop = EnvironmentProps.Place("TuffAshPortal", gate, Vector3.zero, 90f, 4.65f, true, 0f, 0.25f);
            if (prop == null)
            {
                Debug.LogWarning("[Emberwatch] High-detail gateway prop missing; spawn gate will be absent.");
            }

            GameObject lightObject = new GameObject("SpawnLight");
            lightObject.transform.SetParent(gate, false);
            lightObject.transform.localPosition = new Vector3(0.65f, 2.65f, 0f);
            Light spawnLight = lightObject.AddComponent<Light>();
            spawnLight.type = LightType.Point;
            spawnLight.color = new Color(1f, 0.62f, 0.32f);
            spawnLight.intensity = 2.1f;
            spawnLight.range = 8.5f;
            spawnLight.shadows = LightShadows.None;
        }

        private sealed class PortalParts
        {
            public Transform Crystal;
            public Light Light;
        }

        private static PortalParts BuildPortal(Transform arena, MapMaterials m)
        {
            // The v3 nexus is a dedicated terrace jutting over the radiant moat, so its
            // carved pedestal never sits inside the last path step. The Meshy hero shrine
            // supplies the marble/gold/jade sculpture and faceted blue crystal; the light
            // and orbiting shards are added around it for subtle in-engine motion.
            Transform portal = new GameObject("Portal").transform;
            portal.SetParent(arena, false);
            portal.localPosition = new Vector3(13.46f, 0f, ArenaLayout.PortalPoint.y);

            MapArt.Cylinder(portal, "NexusTerrace", new Vector3(0.08f, 0f, 0f), 1.88f, 0.13f, -0.02f, m.marbleWarm);
            MapArt.Cylinder(portal, "NexusTerraceTop", new Vector3(0.08f, 0f, 0f), 1.68f, 0.035f, 0.08f, m.marbleCool);
            MapArt.Torus(portal, "NexusTerraceGold", new Vector3(0.08f, 0.115f, 0f), Quaternion.identity, 1.8f, 0.04f, m.gold, false);
            MapArt.Torus(portal, "NexusTerraceJade", new Vector3(0.08f, 0.122f, 0f), Quaternion.identity, 1.52f, 0.02f, m.jadeGlow, false);

            GameObject prop = EnvironmentProps.Place("Nexus", portal, new Vector3(0.08f, 0.115f, 0f), 0f, 2.65f,
                false, 0f, 0.22f);
            if (prop == null)
            {
                Debug.LogWarning("[Emberwatch] High-detail nexus prop missing; portal shrine will be absent.");
            }

            GameObject lightObject = new GameObject("PortalLight");
            lightObject.transform.SetParent(portal, false);
            lightObject.transform.localPosition = new Vector3(0.08f, 1.85f, 0f);
            Light portalLight = lightObject.AddComponent<Light>();
            portalLight.type = LightType.Point;
            portalLight.color = new Color(0.3f, 0.72f, 1f);
            portalLight.intensity = 2.7f;
            portalLight.range = 9.5f;
            portalLight.shadows = LightShadows.None;

            return new PortalParts { Crystal = null, Light = portalLight };
        }

        private static void BuildScenery(Transform arena, MapMaterials m)
        {
            Transform decor = new GameObject("Scenery").transform;
            decor.SetParent(arena, false);
            BuildCentralSpiritGarden(decor, m);

            Vector3[] treePositions =
            {
                new Vector3(-11.6f, 0f, -6.8f), new Vector3(-9.7f, 0f, 7.2f), new Vector3(-1.7f, 0f, 7.35f),
                new Vector3(1.7f, 0f, -7.45f), new Vector3(9.5f, 0f, 7.15f), new Vector3(11.35f, 0f, 6.0f),
                new Vector3(11.4f, 0f, -7.45f), new Vector3(-12.0f, 0f, -2.7f), new Vector3(12.0f, 0f, 1.9f),
                new Vector3(7.8f, 0f, -7.3f), new Vector3(-7.0f, 0f, 7.05f), new Vector3(5.95f, 0f, 6.95f)
            };
            for (int i = 0; i < treePositions.Length; i++)
            {
                // v3 hero trees: high-detail hand-painted Meshy blossom trees replace the
                // primitive sphere canopies. Rotate and vary height so repeated props read
                // as a natural grove rather than stamped copies.
                float height = 3.55f + 0.25f * (i % 3);
                float yaw = (i * 67f + 18f) % 360f;
                GameObject heroTree = EnvironmentProps.Place("TreeBlossom", decor, treePositions[i], yaw, height,
                    false, 0.03f, 0.2f);
                if (heroTree == null)
                {
                    float scale = 0.82f + 0.08f * (i % 4);
                    MapArt.BuildRoundTree(decor, treePositions[i], scale, m, 5100 + i * 17, i % 3 == 0);
                }
            }

            // The v2 primitive crystal obelisks and cloth flags were removed: beside the
            // hand-painted Meshy gate/trees/nexus they looked like toy blocks. The gate now
            // carries the banner accent and the hero trees carry the vertical silhouette.

            Vector3[] rockPositions =
            {
                new Vector3(-12.45f, 0f, 6.5f), new Vector3(-8.2f, 0f, -7.45f), new Vector3(-4.9f, 0f, -7.9f),
                new Vector3(6.8f, 0f, -7.4f), new Vector3(12.3f, 0f, 4.2f), new Vector3(-4.9f, 0f, 7.6f),
                new Vector3(8.4f, 0f, 7.5f), new Vector3(-12.6f, 0f, 1.1f)
            };
            for (int i = 0; i < rockPositions.Length; i++)
            {
                float s = 0.42f + (i % 3) * 0.16f;
                MapArt.Sphere(decor, "CrystalRock_" + i, rockPositions[i] + new Vector3(0f, s * 0.3f, 0f),
                    new Vector3(s * 1.7f, s * 0.95f, s * 1.25f), i % 2 == 0 ? m.marbleCool : m.stone,
                    true).transform.localRotation = Quaternion.Euler(4f + i * 5f, i * 37f, 7f + i * 2f);
            }

            // Tiny floating lotus gardens out in the radiant moat.
            Vector3[] lilyPositions =
            {
                new Vector3(15.35f, -0.5f, -5.2f), new Vector3(15.7f, -0.5f, 3.2f),
                new Vector3(-15.2f, -0.5f, 5.2f), new Vector3(-15.3f, -0.5f, -6.2f),
                new Vector3(15.1f, -0.5f, 8.4f), new Vector3(-7.4f, -0.5f, 10.2f)
            };
            float[] lilyRadius = { 0.68f, 0.52f, 0.6f, 0.48f, 0.45f, 0.55f };
            for (int i = 0; i < lilyPositions.Length; i++)
            {
                MapArt.BuildLily(decor, lilyPositions[i], lilyRadius[i], m);
            }

            // Grass tufts, wild flowers and luminous blossoms give the jade lawn its detail.
            System.Random rng = new System.Random(1867);
            int tufts = 0;
            int attempts = 0;
            while (tufts < 36 && attempts < 420)
            {
                attempts++;
                float x = -12.8f + (float)rng.NextDouble() * 25.6f;
                float z = -8.35f + (float)rng.NextDouble() * 16.7f;
                Vector2 p = new Vector2(x, z);
                if (ArenaLayout.DistanceToPath(p) < 2.1f || DistanceToPad(p) < 2.0f)
                {
                    continue;
                }

                float h = 0.22f + (float)rng.NextDouble() * 0.22f;
                GameObject tuft = VisualPalette.CreateCone(decor, "GrassTuft_" + tufts, new Vector3(x, 0.04f, z),
                    0.1f + (float)rng.NextDouble() * 0.07f, h,
                    tufts % 3 == 0 ? m.leafLight : (tufts % 3 == 1 ? m.leafMid : m.leafTeal), 5);
                tuft.transform.localRotation = Quaternion.Euler((float)rng.NextDouble() * 12f - 6f,
                    (float)rng.NextDouble() * 180f, (float)rng.NextDouble() * 12f - 6f);
                tufts++;
            }

            int flowers = 0;
            attempts = 0;
            Material[] petals = { m.blossom, m.blossomGold, m.marbleWarm, m.cyanGlow };
            while (flowers < 34 && attempts < 500)
            {
                attempts++;
                float x = -12.7f + (float)rng.NextDouble() * 25.4f;
                float z = -8.2f + (float)rng.NextDouble() * 16.4f;
                Vector2 p = new Vector2(x, z);
                if (ArenaLayout.DistanceToPath(p) < 2.05f || DistanceToPad(p) < 1.95f)
                {
                    continue;
                }

                float s = 0.11f + (float)rng.NextDouble() * 0.11f;
                MapArt.Sphere(decor, "Flower_" + flowers, new Vector3(x, 0.14f + s * 0.4f, z), Vector3.one * s,
                    petals[flowers % petals.Length], false);
                flowers++;
            }
        }

        /// <summary>
        /// A low jade lotus basin between the middle pads anchors the composition and gives
        /// the lawn a distinctly MOBA-like magical landmark without obstructing targeting.
        /// </summary>
        private static void BuildCentralSpiritGarden(Transform decor, MapMaterials m)
        {
            Transform garden = new GameObject("CentralSpiritGarden").transform;
            garden.SetParent(decor, false);
            garden.localPosition = Vector3.zero;

            MapArt.Cylinder(garden, "GardenPlinth", Vector3.zero, 1.12f, 0.13f, 0.02f, m.marbleWarm);
            MapArt.Cylinder(garden, "GardenPool", Vector3.zero, 0.95f, 0.03f, 0.15f, m.jade);
            MapArt.Torus(garden, "GardenGoldRim", new Vector3(0f, 0.154f, 0f), Quaternion.identity, 1.02f, 0.044f, m.gold, false);
            MapArt.Torus(garden, "GardenJadeInlay", new Vector3(0f, 0.186f, 0f), Quaternion.identity, 0.72f, 0.02f, m.jadeGlow, false);
            MapArt.Cylinder(garden, "LotusStem", Vector3.zero, 0.09f, 0.38f, 0.18f, m.leafTeal);

            for (int i = 0; i < 8; i++)
            {
                float angle = i * 45f * Mathf.Deg2Rad;
                MapArt.Sphere(garden, "LotusPetalOuter_" + i,
                    new Vector3(Mathf.Cos(angle) * 0.42f, 0.52f + (i % 2) * 0.04f, Mathf.Sin(angle) * 0.42f),
                    new Vector3(0.46f, 0.16f, 0.32f), i % 2 == 0 ? m.blossom : m.marbleWarm, false);
            }

            for (int i = 0; i < 6; i++)
            {
                float angle = (i * 60f + 30f) * Mathf.Deg2Rad;
                MapArt.Sphere(garden, "LotusPetalInner_" + i,
                    new Vector3(Mathf.Cos(angle) * 0.25f, 0.65f, Mathf.Sin(angle) * 0.25f),
                    new Vector3(0.34f, 0.18f, 0.25f), i % 2 == 0 ? m.blossomGold : m.blossom, false);
            }

            MapArt.Sphere(garden, "LotusHeart", new Vector3(0f, 0.71f, 0f), Vector3.one * 0.27f, m.cyanGlow, false);
            MapArt.Sphere(garden, "LotusHeartCore", new Vector3(0f, 0.74f, 0f), Vector3.one * 0.13f, m.cyanCore, false);

            Transform orb = new GameObject("FloatingLotusOrb").transform;
            orb.SetParent(garden, false);
            orb.localPosition = new Vector3(0f, 1.2f, 0f);
            MapArt.Torus(orb, "OrbHalo", Vector3.zero, Quaternion.Euler(24f, 0f, 20f), 0.32f, 0.022f, m.goldGlow, false);
            MapArt.Sphere(orb, "Orb", Vector3.zero, Vector3.one * 0.17f, m.cyanGlow, false);
            Spinner spinner = orb.gameObject.AddComponent<Spinner>();
            spinner.localAxis = Vector3.up;
            spinner.degreesPerSecond = 24f;
        }

        private static void BuildBanner(Transform parent, Vector3 position, float yaw, MapMaterials m, Material cloth)
        {
            Transform banner = new GameObject("Banner").transform;
            banner.SetParent(parent, false);
            banner.localPosition = position;
            banner.localRotation = Quaternion.Euler(0f, yaw, 0f);
            MapArt.Cylinder(banner, "Pole", Vector3.zero, 0.075f, 2.45f, 0f, m.marbleWarm);
            MapArt.Sphere(banner, "PoleFinial", new Vector3(0f, 2.56f, 0f), Vector3.one * 0.2f, m.goldGlow, false);
            MapArt.Box(banner, "Bar", new Vector3(0.34f, 2.32f, 0f), new Vector3(0.8f, 0.07f, 0.07f),
                Quaternion.identity, m.gold);
            MapArt.Box(banner, "Cloth", new Vector3(0.35f, 1.86f, 0f), new Vector3(0.63f, 0.9f, 0.045f),
                Quaternion.Euler(0f, 0f, -8f), cloth);
            MapArt.Box(banner, "ClothTrim", new Vector3(0.46f, 1.39f, 0f), new Vector3(0.62f, 0.05f, 0.05f),
                Quaternion.Euler(0f, 0f, -8f), m.goldGlow, false);
        }

        private static float DistanceToPad(Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 0; i < ArenaLayout.PadData.Length; i++)
            {
                best = Mathf.Min(best, Vector2.Distance(p, ArenaLayout.PadData[i]));
            }

            return best;
        }

        private static Camera BuildCamera(GameObject arenaObject)
        {
            GameObject cameraObject = new GameObject("MainCamera");
            cameraObject.tag = "MainCamera";
            Camera camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 38f;
            camera.nearClipPlane = 0.2f;
            camera.farClipPlane = 150f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.012f, 0.045f, 0.065f, 1f);
            camera.allowHDR = true;
            camera.allowMSAA = true;

            Vector3 position = new Vector3(0f, 22.5f, -23.5f);
            Vector3 target = new Vector3(0f, 0.25f, 0.45f);
            cameraObject.transform.position = position;
            cameraObject.transform.rotation = Quaternion.LookRotation(target - position, Vector3.up);
            cameraObject.AddComponent<AudioListener>();

            try
            {
                UniversalAdditionalCameraData data = camera.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = true;
                data.antialiasing = AntialiasingMode.FastApproximateAntialiasing;
                data.renderShadows = true;

                GameObject volumeObject = new GameObject("GlobalPostProcess");
                volumeObject.transform.SetParent(arenaObject.transform, false);
                Volume volume = volumeObject.AddComponent<Volume>();
                volume.isGlobal = true;
                VolumeProfile profile = ScriptableObject.CreateInstance<VolumeProfile>();
                volume.sharedProfile = profile;
                Bloom bloom = profile.Add<Bloom>(true);
                bloom.intensity.Override(0.32f);
                bloom.threshold.Override(1.08f);
                bloom.scatter.Override(0.62f);
                Vignette vignette = profile.Add<Vignette>(true);
                vignette.intensity.Override(0.17f);
                vignette.smoothness.Override(0.4f);
                vignette.color.Override(new Color(0.015f, 0.03f, 0.045f));
                ColorAdjustments adjustments = profile.Add<ColorAdjustments>(true);
                adjustments.postExposure.Override(0.03f);
                adjustments.contrast.Override(6f);
                adjustments.saturation.Override(10f);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[Emberwatch] URP post-processing unavailable, continuing without it: " + exception.Message);
            }

            return camera;
        }

        private static void BuildLighting(Transform arena)
        {
            GameObject sunObject = new GameObject("SunLight");
            sunObject.transform.SetParent(arena, false);
            sunObject.transform.rotation = Quaternion.Euler(46f, -28f, 0f);
            Light sun = sunObject.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1.0f, 0.94f, 0.84f);
            sun.intensity = 1.55f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.62f;
            sun.shadowBias = 0.05f;

            GameObject fillObject = new GameObject("SkyFill");
            fillObject.transform.SetParent(arena, false);
            fillObject.transform.rotation = Quaternion.Euler(32f, 155f, 0f);
            Light fill = fillObject.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.42f, 0.66f, 0.95f);
            fill.intensity = 0.42f;
            fill.shadows = LightShadows.None;

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.26f, 0.36f, 0.42f);
            RenderSettings.ambientEquatorColor = new Color(0.18f, 0.24f, 0.22f);
            RenderSettings.ambientGroundColor = new Color(0.09f, 0.11f, 0.10f);
            RenderSettings.ambientIntensity = 1.1f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.04f, 0.13f, 0.18f);
            RenderSettings.fogDensity = 0.0035f;
            QualitySettings.shadows = UnityEngine.ShadowQuality.All;
            QualitySettings.shadowDistance = 60f;
            QualitySettings.antiAliasing = 4;
        }
    }

    public sealed class GroundClickArea : MonoBehaviour
    {
    }

    public sealed class GateMarker : MonoBehaviour
    {
        public Light Light;
    }
}
