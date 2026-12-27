using System;
using UnityEditor;
using UnityEngine;

namespace Emberwatch.EditorTools
{
    /// <summary>
    /// Every Meshy character FBX in Resources is a skinned legacy-animation prefab.
    /// Importing it as Legacy gives a normal Animation component with clips that share the
    /// SmartRigArmature hierarchy, so the bundled Walking/Running clips can be added to the
    /// main prefab at runtime.
    /// </summary>
    public sealed class CharacterModelPostprocessor : AssetPostprocessor
    {
        public override uint GetVersion()
        {
            return 3;
        }

        private void OnPreprocessModel()
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.StartsWith("Assets/Resources/Characters/", StringComparison.OrdinalIgnoreCase)
                || !path.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)
                || path.Contains("/_AnimTest/"))
            {
                return;
            }

            ModelImporter importer = assetImporter as ModelImporter;
            if (importer == null)
            {
                return;
            }

            importer.animationType = ModelImporterAnimationType.Legacy;
            importer.importAnimation = true;
            importer.optimizeGameObjects = false;
            importer.importBlendShapes = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.importVisibility = false;
        }
    }
}
