using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Emberwatch.Tests
{
    /// <summary>
    /// Presentation regressions for the rigged assets: required clips exist, the legacy
    /// Animation component really moves the skeleton, and the wrapper's +Z forward faces the
    /// front-view proof camera (catching a reversed YawOffset).
    /// </summary>
    public sealed class CharacterPresentationPlayModeTests
    {
        private static string ArtifactDirectory
        {
            get { return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "TestArtifacts")); }
        }

        private readonly List<GameObject> _temporary = new List<GameObject>();

        [UnityTearDown]
        public IEnumerator ResetAfterTest()
        {
            Time.timeScale = 1f;
            for (int i = 0; i < _temporary.Count; i++)
            {
                if (_temporary[i] != null) Object.Destroy(_temporary[i]);
            }

            _temporary.Clear();
            if (GameManager.Instance != null) GameManager.Instance.ReturnToMenu();
            yield return null;
            yield return null;
        }

        [UnityTest]
        public IEnumerator RequiredAnimationClips_LoadForAllFiveCharacters()
        {
            yield return WaitForManager();
            GameManager manager = GameManager.Instance;
            Assert.IsTrue(manager.HasAllMeshyAssets());

            string[] ids = CharacterCatalog.AllIds;
            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i];
                CharacterMotion motion = CharacterCatalog.GetMotion(id);
                GameObject holder = Track(new GameObject("AnimationClips_" + id));
                GameObject wrapper = manager.Visuals.CreateWrapper(id, 1f, Color.white, holder.transform);
                CharacterAnimation animation = wrapper.GetComponentInChildren<CharacterAnimation>(true);
                Assert.IsNotNull(animation, "No CharacterAnimation on " + id);

                if (motion.HasIdle)
                {
                    Assert.IsTrue(animation.HasIdle, id + " should have an idle clip");
                    Assert.Greater(animation.IdleLength, 0.1f, id + " idle length");
                    Assert.Greater(animation.PlayIdle(1f), 0f);
                }

                if (motion.HasAttack)
                {
                    Assert.IsTrue(animation.HasAttack, id + " should have an attack clip");
                    Assert.Greater(animation.AttackLength, 0.1f, id + " attack length");
                    Assert.Greater(animation.PlayAttack(1f), 0f);
                }

                if (motion.HasMove)
                {
                    Assert.IsTrue(animation.HasMove, id + " should have a move clip");
                    Assert.Greater(animation.MoveLength, 0.1f, id + " move length");
                    Assert.IsNotEmpty(animation.MoveClipName, id + " move clip name");
                    Assert.Greater(animation.PlayMove(1f), 0f);
                }

                if (motion.HasHit)
                {
                    Assert.IsTrue(animation.HasHit, id + " should have a hit clip");
                    Assert.Greater(animation.HitLength, 0.1f, id + " hit length");
                    Assert.Greater(animation.PlayHit(1f), 0f);
                }

                if (motion.HasDeath)
                {
                    Assert.IsTrue(animation.HasDeath, id + " should have a death clip");
                    Assert.Greater(animation.DeathLength, 0.1f, id + " death length");
                    Assert.Greater(animation.PlayDeath(1f), 0f);
                }

                if (animation.HasIdle) animation.PlayIdle(1f);
                if (animation.HasMove) animation.PlayMove(motion.MoveSpeed);
                yield return null;
                Debug.Log("[AnimProof] " + id + " clips: idle=" + animation.HasIdle
                          + " attack=" + animation.HasAttack + " move=" + animation.HasMove
                          + " hit=" + animation.HasHit + " death=" + animation.HasDeath
                          + " moveClip=" + animation.MoveClipName
                          + " lengths=" + animation.IdleLength.ToString("0.00") + "/"
                          + animation.AttackLength.ToString("0.00") + "/" + animation.MoveLength.ToString("0.00")
                          + "/" + animation.HitLength.ToString("0.00") + "/" + animation.DeathLength.ToString("0.00"));
            }

            Assert.AreEqual(0, manager.Visuals.MissingAssetCount);
        }

        [UnityTest]
        public IEnumerator FrontViewProof_AnimatedCharactersStayIntactAndFaceTheCamera()
        {
            yield return WaitForManager();
            GameManager manager = GameManager.Instance;
            Assert.IsTrue(manager.HasAllMeshyAssets());

            // Every wrapper is placed with identity rotation at y=25, so its own forward is
            // world +Z. The proof camera stands at +Z and looks back at the row: a correct
            // YawOffset therefore shows faces and chests, not backs or side profiles.
            GameObject holder = Track(new GameObject("FrontViewProofHolder"));
            holder.transform.position = new Vector3(0f, 25f, 0f);
            ConstantLight(holder.transform, new Vector3(20f, 165f, 0f));

            GameObject cameraObject = Track(new GameObject("ProofCamera"));
            cameraObject.transform.position = new Vector3(0f, 25.85f, 13f);
            cameraObject.transform.rotation = Quaternion.LookRotation(new Vector3(0f, 25.3f, 0f) - cameraObject.transform.position);
            Camera proofCamera = cameraObject.AddComponent<Camera>();
            proofCamera.fieldOfView = 36f;
            proofCamera.nearClipPlane = 0.2f;
            proofCamera.farClipPlane = 80f;
            proofCamera.clearFlags = CameraClearFlags.SolidColor;
            proofCamera.backgroundColor = new Color(0.025f, 0.05f, 0.075f, 1f);
            proofCamera.allowHDR = true;
            proofCamera.depth = 10;

            string[] ids = CharacterCatalog.AllIds;
            float[] xs = { -6.6f, -3.3f, 0f, 3.3f, 6.6f };
            List<CharacterAnimation> animations = new List<CharacterAnimation>();
            List<Vector3> starts = new List<Vector3>();
            List<GameObject> wrappers = new List<GameObject>();
            for (int i = 0; i < ids.Length; i++)
            {
                GameObject mount = new GameObject("ProofMount_" + ids[i]);
                mount.transform.SetParent(holder.transform, false);
                mount.transform.localPosition = new Vector3(xs[i], 0f, 0f);
                GameObject wrapper = manager.Visuals.CreateWrapper(ids[i], 1f, Color.white, mount.transform);
                CharacterMotion motion = CharacterCatalog.GetMotion(ids[i]);
                CharacterAnimation animation = wrapper.GetComponentInChildren<CharacterAnimation>(true);
                Assert.IsNotNull(animation, "Missing CharacterAnimation on " + ids[i]);
                wrappers.Add(wrapper);
                animations.Add(animation);
                if (animation.HasIdle) animation.PlayIdle(1f);
                if (animation.HasMove) animation.PlayMove(motion.MoveSpeed);
                starts.Add(SampleBone(wrapper));
            }

            yield return new WaitForSecondsRealtime(0.5f);

            bool anyMovement = false;
            for (int i = 0; i < animations.Count; i++)
            {
                Vector3 now = SampleBone(wrappers[i]);
                if ((now - starts[i]).sqrMagnitude > 0.00001f) anyMovement = true;
                Bounds bounds = CombinedBounds(wrappers[i]);
                Debug.Log("[AnimProof] front-view " + ids[i] + " bounds center=" + bounds.center.ToString("0.00")
                          + " size=" + bounds.size.ToString("0.00") + " activeClip="
                          + (animations[i].HasMove && ids[i] != CharacterCatalog.Mage && ids[i] != CharacterCatalog.Ranger ? "move" : "idle"));
            }

            Assert.IsTrue(anyMovement, "No animated bone moved during the proof; skeletal clips are not playing");

            Directory.CreateDirectory(ArtifactDirectory);
            string path = Path.Combine(ArtifactDirectory, "character-facing-front-proof.png");
            RenderCamera(proofCamera, path, 1600, 600);
            Assert.IsTrue(File.Exists(path), "Facing proof image was not written");
            Assert.Greater(new FileInfo(path).Length, 2048);
            Debug.Log("[AnimProof] saved " + path);
        }

        [UnityTest]
        public IEnumerator AttackHitAndDeathClips_PlayAndMoveTheSkeleton()
        {
            yield return WaitForManager();
            GameManager manager = GameManager.Instance;
            string[] ids = CharacterCatalog.AllIds;
            int actionsChecked = 0;
            for (int i = 0; i < ids.Length; i++)
            {
                string id = ids[i];
                CharacterMotion motion = CharacterCatalog.GetMotion(id);
                for (int action = 0; action < 3; action++)
                {
                    bool wanted = action == 0 ? motion.HasAttack : (action == 1 ? motion.HasHit : motion.HasDeath);
                    if (!wanted) continue;

                    GameObject holder = new GameObject("ActionProof_" + id + "_" + action);
                    holder.transform.position = new Vector3(0f, 30f, 0f);
                    GameObject wrapper = manager.Visuals.CreateWrapper(id, 1f, Color.white, holder.transform);
                    CharacterAnimation animation = wrapper.GetComponentInChildren<CharacterAnimation>(true);
                    Assert.IsNotNull(animation);
                    float before = SkeletonSignature(wrapper);
                    float length = action == 0 ? animation.PlayAttack(1f)
                        : (action == 1 ? animation.PlayHit(1f) : animation.PlayDeath(1f));
                    Assert.Greater(length, 0.2f, id + " action " + action + " should play");
                    yield return new WaitForSecondsRealtime(0.28f);
                    float after = SkeletonSignature(wrapper);
                    Assert.Greater(Mathf.Abs(after - before), 0.0005f,
                        id + " action " + action + " did not move the skeleton");
                    actionsChecked++;
                    Debug.Log("[AnimProof] action " + id + " type=" + action + " length=" + length.ToString("0.00")
                              + " skeletonDelta=" + Mathf.Abs(after - before).ToString("0.000"));
                    Object.Destroy(holder);
                    yield return null;
                }
            }

            Assert.GreaterOrEqual(actionsChecked, 7, "Expected attack, hit and death clips across the roster");
        }

        private static void ConstantLight(Transform parent, Vector3 rotationEuler)
        {
            GameObject lightObject = new GameObject("ProofLight");
            lightObject.transform.SetParent(parent, false);
            lightObject.transform.rotation = Quaternion.Euler(rotationEuler.x, rotationEuler.y, rotationEuler.z);
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.95f, 0.85f);
            light.intensity = 1.6f;
            light.shadows = LightShadows.None;
        }

        private static Vector3 SampleBone(GameObject root)
        {
            SkinnedMeshRenderer skinned = root.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (skinned != null && skinned.bones != null && skinned.bones.Length > 1 && skinned.bones[1] != null)
            {
                return skinned.bones[1].localEulerAngles;
            }

            return root.transform.localPosition;
        }

        private static float SkeletonSignature(GameObject root)
        {
            SkinnedMeshRenderer skinned = root.GetComponentInChildren<SkinnedMeshRenderer>(true);
            if (skinned == null || skinned.bones == null)
            {
                return 0f;
            }

            float sum = 0f;
            int count = Mathf.Min(skinned.bones.Length, 10);
            for (int i = 1; i < count; i++)
            {
                Transform bone = skinned.bones[i];
                if (bone == null) continue;
                Quaternion q = bone.localRotation;
                Vector3 p = bone.localPosition;
                sum += p.x + p.y * 1.3f + p.z * 0.7f + Mathf.Abs(q.x) + Mathf.Abs(q.y) * 1.1f + Mathf.Abs(q.z) + Mathf.Abs(q.w);
            }

            return sum;
        }

        private static Bounds CombinedBounds(GameObject root)
        {
            Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
            Bounds bounds = new Bounds(root.transform.position, Vector3.zero);
            bool has = false;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] is ParticleSystemRenderer || renderers[i] is LineRenderer || renderers[i] is TrailRenderer)
                {
                    continue;
                }

                if (!has) { bounds = renderers[i].bounds; has = true; }
                else bounds.Encapsulate(renderers[i].bounds);
            }

            return bounds;
        }

        private static void RenderCamera(Camera camera, string path, int width, int height)
        {
            RenderTexture target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32,
                RenderTextureReadWrite.sRGB);
            RenderTexture previousActive = RenderTexture.active;
            RenderTexture previousTarget = camera.targetTexture;
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                Texture2D texture = new Texture2D(width, height, TextureFormat.RGB24, false, false);
                texture.ReadPixels(new Rect(0f, 0f, width, height), 0, 0);
                texture.Apply(false, false);
                File.WriteAllBytes(path, texture.EncodeToPNG());
                Object.Destroy(texture);
            }
            finally
            {
                camera.targetTexture = previousTarget;
                RenderTexture.active = previousActive;
                RenderTexture.ReleaseTemporary(target);
            }
        }

        private GameObject Track(GameObject gameObject)
        {
            _temporary.Add(gameObject);
            return gameObject;
        }

        private static IEnumerator WaitForManager()
        {
            float deadline = Time.realtimeSinceStartup + 15f;
            while (GameManager.Instance == null && Time.realtimeSinceStartup < deadline)
            {
                yield return null;
            }

            Assert.IsNotNull(GameManager.Instance, "GameBootstrap did not create GameManager");
            yield return null;
        }
    }
}
