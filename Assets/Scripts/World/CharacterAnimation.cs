using System.Collections.Generic;
using UnityEngine;

namespace Emberwatch
{
    /// <summary>
    /// Plays the Meshy-rigged legacy clips under stable aliases. The main prefab carries
    /// Idle/Attack, the orc walk, and Hit/Death clips. Only the wolf's quadruped run comes
    /// from a bundled rig-task FBX. Do not transplant clips between biped FBXs: Meshy's
    /// humanoid animation exports can share path names while differing in bind pose.
    /// </summary>
    public sealed class CharacterAnimation : MonoBehaviour
    {
        public const string IdleAlias = "EW_Idle";
        public const string AttackAlias = "EW_Attack";
        public const string MoveAlias = "EW_Move";
        public const string HitAlias = "EW_Hit";
        public const string DeathAlias = "EW_Death";

        public bool HasIdle { get; private set; }
        public bool HasAttack { get; private set; }
        public bool HasMove { get; private set; }
        public bool HasHit { get; private set; }
        public bool HasDeath { get; private set; }
        public float IdleLength { get; private set; }
        public float AttackLength { get; private set; }
        public float MoveLength { get; private set; }
        public float HitLength { get; private set; }
        public float DeathLength { get; private set; }
        public string MoveClipName { get; private set; }

        private sealed class ClipInfo
        {
            public AnimationClip Clip;
            public float Length;
            public string StateName;
        }

        private readonly Dictionary<string, ClipInfo> _clips = new Dictionary<string, ClipInfo>();
        private Animation _animation;
        private string _currentAlias;
        private bool _initialized;

        public void Initialize(CharacterDef def)
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            CharacterMotion motion = CharacterCatalog.GetMotion(def.Id);
            _animation = GetComponent<Animation>();
            if (_animation == null)
            {
                _animation = gameObject.AddComponent<Animation>();
            }

            _animation.playAutomatically = false;
            _animation.cullingType = AnimationCullingType.AlwaysAnimate;

            List<AnimationClip> sourceClips = new List<AnimationClip>();
            CollectClips(_animation, sourceClips);

            AnimationClip moveClip = null;
            bool moveIsNative = false;
            if (!string.IsNullOrEmpty(motion.MoveClip))
            {
                // Walk clips already present in the same FBX use that file's own bind pose.
                moveClip = FindClip(sourceClips, motion.MoveClip);
                moveIsNative = moveClip != null;
            }

            if (moveClip == null && !string.IsNullOrEmpty(motion.ExtraMoveResource))
            {
                GameObject extra = Resources.Load<GameObject>(motion.ExtraMoveResource);
                if (extra != null)
                {
                    Animation extraAnimation = extra.GetComponentInChildren<Animation>(true);
                    if (extraAnimation != null)
                    {
                        List<AnimationClip> extraClips = new List<AnimationClip>();
                        CollectClips(extraAnimation, extraClips);
                        if (extraClips.Count > 0)
                        {
                            moveClip = extraClips[0];
                        }
                    }
                }
            }

            if (moveClip != null)
            {
                if (moveIsNative)
                {
                    RegisterNativeClip(MoveAlias, moveClip);
                }
                else
                {
                    // Only the wolf's extra Run uses this path. Its rig bundle was verified
                    // to share the quadruped bind pose; biped clips must stay in one FBX.
                    _animation.Stop();
                    RegisterExtraClip(MoveAlias, moveClip);
                }
            }

            if (motion.HasIdle)
            {
                AnimationClip idleClip = FindClip(sourceClips, motion.IdleClip);
                if (idleClip != null)
                {
                    RegisterNativeClip(IdleAlias, idleClip);
                    HasIdle = true;
                    IdleLength = idleClip.length;
                }
            }

            if (motion.HasAttack)
            {
                AnimationClip attackClip = FindClip(sourceClips, motion.AttackClip);
                if (attackClip != null)
                {
                    RegisterNativeClip(AttackAlias, attackClip);
                    HasAttack = true;
                    AttackLength = attackClip.length;
                }
            }

            if (motion.HasHit)
            {
                AnimationClip hitClip = FindClip(sourceClips, motion.HitClip);
                if (hitClip != null)
                {
                    RegisterNativeClip(HitAlias, hitClip);
                    HasHit = true;
                    HitLength = hitClip.length;
                }
            }

            if (motion.HasDeath)
            {
                AnimationClip deathClip = FindClip(sourceClips, motion.DeathClip);
                if (deathClip != null)
                {
                    RegisterNativeClip(DeathAlias, deathClip);
                    HasDeath = true;
                    DeathLength = deathClip.length;
                }
            }

            _currentAlias = null;
            if (moveClip != null)
            {
                HasMove = true;
                MoveLength = moveClip.length;
                MoveClipName = moveClip.name;
            }

            // This runs after CharacterVisualFactory has scaled and grounded the pivot.
            // Starting a loop here also avoids leaving Unity's legacy Animation stopped
            // on Meshy exports, whose unsampled humanoid rest state can be degenerate.
            if (HasIdle)
            {
                PlayIdle(1f);
            }
            else if (HasMove)
            {
                PlayMove(1f);
            }
        }

        private static void CollectClips(Animation animation, List<AnimationClip> output)
        {
            if (animation == null)
            {
                return;
            }

            foreach (AnimationState state in animation)
            {
                AnimationClip clip = state != null ? state.clip : null;
                if (clip == null || clip.length <= 0.0001f)
                {
                    continue;
                }

                bool duplicate = false;
                for (int i = 0; i < output.Count; i++)
                {
                    if (output[i] == clip || output[i].name == clip.name)
                    {
                        duplicate = true;
                        break;
                    }
                }

                if (!duplicate)
                {
                    output.Add(clip);
                }
            }
        }

        private static AnimationClip FindClip(List<AnimationClip> clips, string key)
        {
            if (clips == null || string.IsNullOrEmpty(key))
            {
                return null;
            }

            for (int i = 0; i < clips.Count; i++)
            {
                if (string.Equals(clips[i].name, key, System.StringComparison.OrdinalIgnoreCase))
                {
                    return clips[i];
                }
            }

            for (int i = 0; i < clips.Count; i++)
            {
                if (clips[i].name.EndsWith("|" + key, System.StringComparison.OrdinalIgnoreCase)
                    || clips[i].name.EndsWith("__" + key, System.StringComparison.OrdinalIgnoreCase))
                {
                    return clips[i];
                }
            }

            for (int i = 0; i < clips.Count; i++)
            {
                if (clips[i].name.IndexOf(key, System.StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return clips[i];
                }
            }

            return null;
        }

        private void RegisterNativeClip(string alias, AnimationClip clip)
        {
            if (clip == null)
            {
                return;
            }

            // Reuse the imported legacy state by its real name. Adding an alias for a
            // clip that is already on the component means stopping and restarting the
            // humanoid rig, which can re-expose Meshy's degenerate unscaled rest state.
            foreach (AnimationState state in _animation)
            {
                if (state != null && state.clip == clip)
                {
                    _clips[alias] = new ClipInfo { Clip = clip, Length = clip.length, StateName = state.name };
                    return;
                }
            }

            RegisterExtraClip(alias, clip);
        }

        private void RegisterExtraClip(string alias, AnimationClip clip)
        {
            if (clip == null)
            {
                return;
            }

            _animation.AddClip(clip, alias);
            _clips[alias] = new ClipInfo { Clip = clip, Length = clip.length, StateName = alias };
        }

        public float PlayIdle(float speed = 1f)
        {
            return PlayLoop(IdleAlias, speed);
        }

        public float PlayMove(float speed = 1f)
        {
            return PlayLoop(MoveAlias, speed);
        }

        public float PlayAttack(float speed = 1f)
        {
            return PlayOnce(AttackAlias, speed);
        }

        public float PlayHit(float speed = 1f)
        {
            return PlayOnce(HitAlias, speed);
        }

        public float PlayDeath(float speed = 1f)
        {
            return PlayOnce(DeathAlias, speed);
        }

        private float PlayLoop(string alias, float speed)
        {
            if (_animation == null || !_clips.TryGetValue(alias, out ClipInfo info))
            {
                return 0f;
            }

            speed = Mathf.Max(0.05f, speed);
            AnimationState state = _animation[info.StateName];
            if (state == null)
            {
                return 0f;
            }

            if (_currentAlias != alias || !_animation.IsPlaying(info.StateName))
            {
                state.wrapMode = WrapMode.Loop;
                state.speed = speed;
                state.layer = 0;
                _animation.CrossFade(info.StateName, 0.12f);
                _currentAlias = alias;
            }
            else
            {
                state.speed = speed;
            }

            return info.Length / speed;
        }

        private float PlayOnce(string alias, float speed)
        {
            if (_animation == null || !_clips.TryGetValue(alias, out ClipInfo info))
            {
                return 0f;
            }

            speed = Mathf.Max(0.05f, speed);
            AnimationState state = _animation[info.StateName];
            if (state == null)
            {
                return 0f;
            }

            state.wrapMode = WrapMode.ClampForever;
            state.speed = speed;
            state.layer = 0;
            state.time = 0f;
            _animation.Play(info.StateName);
            _currentAlias = alias;
            return info.Length / speed;
        }

        public float GetClipLength(string alias)
        {
            return _clips.TryGetValue(alias, out ClipInfo info) ? info.Length : 0f;
        }

        public bool HasRequiredClips()
        {
            bool needsIdle = HasIdle || !HasMove; // towers have Idle; enemies have Move instead
            if (needsIdle && !HasIdle)
            {
                return false;
            }

            if (!HasMove && HasDeath)
            {
                return false;
            }

            return HasIdle || HasMove;
        }
    }
}
