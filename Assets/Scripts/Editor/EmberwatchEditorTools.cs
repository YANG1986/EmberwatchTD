using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Emberwatch.EditorTools
{
    public static class EmberwatchEditorTools
    {
        private const string BootScene = "Assets/Scenes/Boot.unity";
        private const string BundledFontPath = "Assets/Resources/Fonts/NotoSansSC-Regular.otf";

        [InitializeOnLoadMethod]
        private static void ScheduleBundledFontCheck()
        {
            EditorApplication.delayCall += () =>
            {
                if (!EditorApplication.isPlayingOrWillChangePlaymode)
                {
                    EnsureBundledFontSettings();
                }
            };
        }

        [MenuItem("Tools/Emberwatch/Open Boot Scene")]
        public static void OpenBootScene()
        {
            if (File.Exists(BootScene))
            {
                EditorSceneManager.OpenScene(BootScene, OpenSceneMode.Single);
            }
            else
            {
                Debug.LogError("[Emberwatch] Boot scene missing: " + BootScene);
            }
        }

        [MenuItem("Tools/Emberwatch/Build macOS")]
        public static void BuildMacFromMenu()
        {
            BuildMac(false);
        }

        /// <summary>Batch entry: Unity -batchmode -projectPath ... -executeMethod Emberwatch.EditorTools.EmberwatchEditorTools.BuildMacFromCommandLine</summary>
        public static void BuildMacFromCommandLine()
        {
            bool ok = BuildMac(true);
            if (!ok)
            {
                EditorApplication.Exit(1);
            }
        }

        private static bool BuildMac(bool commandLine)
        {
            try
            {
                if (!File.Exists(BootScene))
                {
                    throw new FileNotFoundException("Boot scene is missing", BootScene);
                }

                EnsureRuntimeShaderMaterials();
                EnsureMinimalAlwaysIncludedShaders();
                EnsureBundledFontSettings();
                PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Standalone, "com.emberwatch.td");
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(BootScene, true) };
                AssetDatabase.SaveAssets();

                string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                string outputDirectory = Path.Combine(projectRoot, "Builds", "macOS");
                Directory.CreateDirectory(outputDirectory);
                string appPath = Path.Combine(outputDirectory, "Emberwatch.app");

                BuildPlayerOptions options = new BuildPlayerOptions
                {
                    scenes = new[] { BootScene },
                    locationPathName = appPath,
                    target = BuildTarget.StandaloneOSX,
                    options = BuildOptions.None
                };

                BuildReport report = BuildPipeline.BuildPlayer(options);
                bool succeeded = report.summary.result == BuildResult.Succeeded;
                Debug.Log("[Emberwatch] Build " + (succeeded ? "succeeded" : "failed") + ": " + appPath
                          + " | result=" + report.summary.result
                          + " | errors=" + report.summary.totalErrors
                          + " | size=" + report.summary.totalSize);
                if (!succeeded)
                {
                    Debug.LogError("[Emberwatch] Build did not succeed. Inspect the Unity Editor log.");
                }

                return succeeded;
            }
            catch (Exception exception)
            {
                Debug.LogError("[Emberwatch] Build threw: " + exception);
                return false;
            }
        }

        [MenuItem("Tools/Emberwatch/Build WebGL")]
        public static void BuildWebGLFromMenu()
        {
            BuildWebGL(false);
        }

        /// <summary>Batch entry for a static, local-server-friendly WebGL build.</summary>
        public static void BuildWebGLFromCommandLine()
        {
            bool ok = BuildWebGL(true);
            if (!ok)
            {
                EditorApplication.Exit(1);
            }
        }

        private static bool BuildWebGL(bool commandLine)
        {
            try
            {
                if (!File.Exists(BootScene))
                {
                    throw new FileNotFoundException("Boot scene is missing", BootScene);
                }

                EnsureRuntimeShaderMaterials();
                EnsureMinimalAlwaysIncludedShaders();
                EnsureBundledFontSettings();
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(BootScene, true) };
                PlayerSettings.WebGL.template = "PROJECT:Emberwatch";
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
                PlayerSettings.WebGL.memorySize = 512;
                PlayerSettings.WebGL.dataCaching = true;
                AssetDatabase.SaveAssets();

                string projectRoot = Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
                string outputDirectory = Path.Combine(projectRoot, "Builds", "WebGL");
                if (Directory.Exists(outputDirectory))
                {
                    Directory.Delete(outputDirectory, true);
                }

                Directory.CreateDirectory(outputDirectory);
                BuildPlayerOptions options = new BuildPlayerOptions
                {
                    scenes = new[] { BootScene },
                    locationPathName = outputDirectory,
                    target = BuildTarget.WebGL,
                    options = BuildOptions.None
                };

                BuildReport report = BuildPipeline.BuildPlayer(options);
                bool succeeded = report.summary.result == BuildResult.Succeeded;
                Debug.Log("[Emberwatch] WebGL build " + (succeeded ? "succeeded" : "failed") + ": " + outputDirectory
                          + " | result=" + report.summary.result
                          + " | errors=" + report.summary.totalErrors
                          + " | size=" + report.summary.totalSize);
                if (!succeeded)
                {
                    Debug.LogError("[Emberwatch] WebGL build did not succeed. Inspect the Unity Editor log for details.");
                }

                return succeeded;
            }
            catch (Exception exception)
            {
                Debug.LogError("[Emberwatch] WebGL build threw: " + exception);
                return false;
            }
        }

        private static void EnsureBundledFontSettings()
        {
            if (!File.Exists(BundledFontPath))
            {
                return;
            }

            TrueTypeFontImporter importer = AssetImporter.GetAtPath(BundledFontPath) as TrueTypeFontImporter;
            if (importer == null)
            {
                return;
            }

            bool changed = false;
            if (importer.fontTextureCase != FontTextureCase.Dynamic)
            {
                importer.fontTextureCase = FontTextureCase.Dynamic;
                changed = true;
            }

            if (!importer.includeFontData)
            {
                importer.includeFontData = true;
                changed = true;
            }

            if (changed)
            {
                importer.SaveAndReimport();
            }
        }

        /// <summary>
        /// Runtime-created materials call Shader.Find. Referencing the shaders from real
        /// material assets keeps the needed URP/Lit variants in the player without
        /// force-compiling every URP keyword combination for WebGL (which is enormous
        /// when URP/Lit sits in Always Included Shaders).
        /// </summary>
        private static void EnsureRuntimeShaderMaterials()
        {
            const string materialsFolder = "Assets/Resources/Materials";
            if (!AssetDatabase.IsValidFolder(materialsFolder))
            {
                AssetDatabase.CreateFolder("Assets/Resources", "Materials");
            }

            Shader litShader = Shader.Find("Universal Render Pipeline/Lit");
            if (litShader != null)
            {
                const string litPath = materialsFolder + "/RuntimeLit.mat";
                Material lit = AssetDatabase.LoadAssetAtPath<Material>(litPath);
                if (lit == null)
                {
                    lit = new Material(litShader) { name = "RuntimeLit" };
                    AssetDatabase.CreateAsset(lit, litPath);
                }
                else if (lit.shader != litShader)
                {
                    lit.shader = litShader;
                }

                if (lit.HasProperty("_BaseColor")) lit.SetColor("_BaseColor", Color.white);
                if (lit.HasProperty("_Smoothness")) lit.SetFloat("_Smoothness", 0.18f);
                if (lit.HasProperty("_Metallic")) lit.SetFloat("_Metallic", 0f);
                if (lit.HasProperty("_EmissionColor"))
                {
                    lit.SetColor("_EmissionColor", Color.white);
                    lit.EnableKeyword("_EMISSION");
                }

                EditorUtility.SetDirty(lit);
            }

            Shader spritesShader = Shader.Find("Sprites/Default");
            if (spritesShader != null)
            {
                const string spritesPath = materialsFolder + "/RuntimeSprites.mat";
                Material sprites = AssetDatabase.LoadAssetAtPath<Material>(spritesPath);
                if (sprites == null)
                {
                    sprites = new Material(spritesShader) { name = "RuntimeSprites" };
                    AssetDatabase.CreateAsset(sprites, spritesPath);
                }
                else if (sprites.shader != spritesShader)
                {
                    sprites.shader = spritesShader;
                }

                EditorUtility.SetDirty(sprites);
            }
        }

        private static void EnsureMinimalAlwaysIncludedShaders()
        {
            UnityEngine.Object[] settingsObjects = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
            if (settingsObjects == null || settingsObjects.Length == 0)
            {
                return;
            }

            SerializedObject serialized = new SerializedObject(settingsObjects[0]);
            SerializedProperty array = serialized.FindProperty("m_AlwaysIncludedShaders");
            if (array == null || !array.isArray)
            {
                return;
            }

            string[] heavyShaderNames =
            {
                "Universal Render Pipeline/Lit",
                "Universal Render Pipeline/Unlit",
                "Standard",
                "Unlit/Color"
            };
            HashSet<string> heavy = new HashSet<string>(heavyShaderNames);
            bool changed = false;
            // Remove the heavy URP/Lit entry left by the earlier setup approach; the
            // RuntimeLit material asset now keeps only the variants the game needs.
            for (int i = array.arraySize - 1; i >= 0; i--)
            {
                Shader shaderObject = array.GetArrayElementAtIndex(i).objectReferenceValue as Shader;
                if (shaderObject != null && heavy.Contains(shaderObject.name))
                {
                    array.DeleteArrayElementAtIndex(i);
                    changed = true;
                }
            }

            HashSet<UnityEngine.Object> existing = new HashSet<UnityEngine.Object>();
            for (int i = 0; i < array.arraySize; i++)
            {
                UnityEngine.Object shaderObject = array.GetArrayElementAtIndex(i).objectReferenceValue;
                if (shaderObject != null)
                {
                    existing.Add(shaderObject);
                }
            }

            Shader sprites = Shader.Find("Sprites/Default");
            if (sprites != null && !existing.Contains(sprites))
            {
                array.InsertArrayElementAtIndex(array.arraySize);
                array.GetArrayElementAtIndex(array.arraySize - 1).objectReferenceValue = sprites;
                changed = true;
            }

            if (changed)
            {
                serialized.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
            }
        }
    }
}
