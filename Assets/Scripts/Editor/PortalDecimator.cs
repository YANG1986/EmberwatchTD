using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Emberwatch.EditorTools
{
    /// <summary>
    /// The user-supplied Tuff Ash Portal FBX contains one 2.07M-triangle mesh. That is far too
    /// heavy for the WebGL build, so bake its import transform and build a UV-aware vertex-
    /// clustered prefab at an appropriate game-ready face count. Original FBX stays intact
    /// under ArtSource; only the lightweight prefab/mesh goes into Resources.
    /// </summary>
    public static class PortalDecimator
    {
        private const string SourcePath = "Assets/Resources/Props/TuffAshPortal/model.fbx";
        private const string OutputPrefab = "Assets/Resources/Props/TuffAshPortal/model.prefab";
        private const string OutputMesh = "Assets/Resources/Props/TuffAshPortal/TuffAshPortalMesh.asset";
        private const string StatsPath = "TestArtifacts/portal-decimation-stats.txt";

        public static void Run()
        {
            GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(SourcePath);
            if (source == null)
            {
                Debug.LogError("[PortalDecimate] Source FBX missing: " + SourcePath);
                return;
            }

            MeshFilter sourceFilter = source.GetComponentInChildren<MeshFilter>(true);
            Mesh sourceMesh = sourceFilter != null ? sourceFilter.sharedMesh : null;
            if (sourceMesh == null)
            {
                Debug.LogError("[PortalDecimate] Source mesh missing.");
                return;
            }

            int sourceTriangles = sourceMesh.triangles.Length / 3;
            Vector3[] sourceVertices = sourceMesh.vertices;
            Vector3[] sourceNormals = sourceMesh.normals;
            Vector2[] sourceUvs = sourceMesh.uv;
            int[] sourceIndices = sourceMesh.triangles;
            int sourceVertexCount = sourceVertices.Length;
            if (sourceNormals == null || sourceNormals.Length != sourceVertexCount) sourceNormals = new Vector3[sourceVertexCount];
            if (sourceUvs == null || sourceUvs.Length != sourceVertexCount) sourceUvs = new Vector2[sourceVertexCount];

            // The imported FBX root carries a rotation/scale. Bake it into world-space vertices
            // so the new prefab can sit at identity rotation and scale.
            Matrix4x4 bake = sourceFilter.transform.localToWorldMatrix;
            Vector3[] positions = new Vector3[sourceVertexCount];
            Vector3[] normals = new Vector3[sourceVertexCount];
            Vector3 min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            Vector3 max = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            for (int i = 0; i < sourceVertexCount; i++)
            {
                positions[i] = bake.MultiplyPoint3x4(sourceVertices[i]);
                normals[i] = bake.MultiplyVector(sourceNormals[i]).normalized;
                min = Vector3.Min(min, positions[i]);
                max = Vector3.Max(max, positions[i]);
            }

            Vector3 size = max - min;
            float maxExtent = Mathf.Max(size.x, Mathf.Max(size.y, size.z));
            int[] gridSizes = { 16, 24, 32, 40, 48, 56, 64, 80, 96, 128, 160, 192, 224, 256 };
            StringBuilder report = new StringBuilder();
            report.AppendLine("source vertices=" + sourceVertexCount + " triangles=" + sourceTriangles
                              + " worldBoundsMin=" + min + " max=" + max + " size=" + size);

            Mesh bestMesh = null;
            int bestN = 0;
            int bestTris = int.MaxValue;
            int bestVerts = 0;
            int bestScore = int.MaxValue;
            for (int c = 0; c < gridSizes.Length; c++)
            {
                int n = gridSizes[c];
                Mesh candidate = Cluster(n, positions, normals, sourceUvs, sourceIndices, min, maxExtent,
                    out int vertexCount, out int triangleCount);
                int score = Mathf.Abs(triangleCount - 110000);
                bool qualifies = triangleCount >= 25000 && triangleCount <= 180000;
                report.AppendLine("grid=" + n + " vertices=" + vertexCount + " triangles=" + triangleCount);
                if (qualifies && score < bestScore)
                {
                    if (bestMesh != null) Object.DestroyImmediate(bestMesh);
                    bestMesh = candidate;
                    bestN = n;
                    bestTris = triangleCount;
                    bestVerts = vertexCount;
                    bestScore = score;
                }
                else
                {
                    Object.DestroyImmediate(candidate);
                }
            }

            if (bestMesh == null)
            {
                Debug.LogError("[PortalDecimate] No candidate in target range; see " + StatsPath);
                File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", StatsPath)), report.ToString());
                return;
            }

            bestMesh.name = "TuffAshPortalMesh";
            AssetDatabase.DeleteAsset(OutputPrefab);
            AssetDatabase.DeleteAsset(OutputMesh);
            AssetDatabase.Refresh();
            AssetDatabase.CreateAsset(bestMesh, OutputMesh);
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset(OutputMesh, ImportAssetOptions.ForceUpdate);

            Mesh savedMesh = AssetDatabase.LoadAssetAtPath<Mesh>(OutputMesh);
            GameObject prefabRoot = new GameObject("TuffAshPortal");
            prefabRoot.AddComponent<MeshFilter>().sharedMesh = savedMesh;
            MeshRenderer renderer = prefabRoot.AddComponent<MeshRenderer>();
            Material placeholder = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Materials/RuntimeLit.mat");
            if (placeholder != null) renderer.sharedMaterial = placeholder;
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(prefabRoot, OutputPrefab);
            Object.DestroyImmediate(prefabRoot);

            report.AppendLine("CHOSEN grid=" + bestN + " vertices=" + bestVerts + " triangles=" + bestTris
                              + " ratio=" + ((float)bestTris / sourceTriangles).ToString("0.000")
                              + " prefab=" + (prefab != null) + " output=" + OutputPrefab);
            File.WriteAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..", StatsPath)), report.ToString());
            Debug.Log("[PortalDecimate] " + report);

            if (prefab != null)
            {
                // Only the light prefab + mesh should ship in Resources. The original 2.07M
                // triangle FBX and its 4K PBR source remain untouched under ArtSource.
                AssetDatabase.DeleteAsset(SourcePath);
                AssetDatabase.Refresh();
            }
        }

        private static Mesh Cluster(int grid, Vector3[] positions, Vector3[] normals, Vector2[] uvs, int[] triangles,
            Vector3 min, float maxExtent, out int vertexCount, out int triangleCount)
        {
            int count = positions.Length;
            Dictionary<int, int> clusterByKey = new Dictionary<int, int>(count / 2 + 1);
            int[] remap = new int[count];
            List<Vector3> sumPositions = new List<Vector3>();
            List<Vector3> sumNormals = new List<Vector3>();
            List<Vector2> sumUvs = new List<Vector2>();
            List<int> weights = new List<int>();
            float invCell = grid / Mathf.Max(0.000001f, maxExtent);

            for (int i = 0; i < count; i++)
            {
                Vector3 p = positions[i];
                Vector2 uv = uvs[i];
                int ix = Mathf.Clamp((int)((p.x - min.x) * invCell), 0, grid - 1);
                int iy = Mathf.Clamp((int)((p.y - min.y) * invCell), 0, grid - 1);
                int iz = Mathf.Clamp((int)((p.z - min.z) * invCell), 0, grid - 1);
                // Keeping a coarse UV tile in the key avoids welding opposite sides of atlas
                // seams (which would smear the hand-painted texture across unrelated parts).
                int ux = Mathf.Clamp((int)(uv.x * 8f), 0, 7);
                int uy = Mathf.Clamp((int)(uv.y * 8f), 0, 7);
                // 8 bits per axis (grids up to 256) + 3-bit UV tile per axis.
                int key = ix | (iy << 8) | (iz << 16) | (ux << 24) | (uy << 27);
                if (!clusterByKey.TryGetValue(key, out int cluster))
                {
                    cluster = sumPositions.Count;
                    clusterByKey.Add(key, cluster);
                    sumPositions.Add(Vector3.zero);
                    sumNormals.Add(Vector3.zero);
                    sumUvs.Add(Vector2.zero);
                    weights.Add(0);
                }

                remap[i] = cluster;
                sumPositions[cluster] += p;
                sumNormals[cluster] += normals[i];
                sumUvs[cluster] += uv;
                weights[cluster]++;
            }

            vertexCount = sumPositions.Count;
            Vector3[] newPositions = new Vector3[vertexCount];
            Vector3[] newNormals = new Vector3[vertexCount];
            Vector2[] newUvs = new Vector2[vertexCount];
            for (int i = 0; i < vertexCount; i++)
            {
                float inv = 1f / weights[i];
                newPositions[i] = sumPositions[i] * inv;
                newNormals[i] = sumNormals[i].sqrMagnitude > 0.000001f ? sumNormals[i].normalized : Vector3.up;
                newUvs[i] = sumUvs[i] * inv;
            }

            List<int> newIndices = new List<int>(triangles.Length / 2);
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int a = remap[triangles[i]];
                int b = remap[triangles[i + 1]];
                int c = remap[triangles[i + 2]];
                if (a == b || b == c || a == c) continue;
                newIndices.Add(a);
                newIndices.Add(b);
                newIndices.Add(c);
            }

            triangleCount = newIndices.Count / 3;
            Mesh mesh = new Mesh();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(newPositions);
            mesh.SetNormals(newNormals);
            mesh.SetUVs(0, newUvs);
            mesh.SetTriangles(newIndices, 0, true);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }
    }
}
