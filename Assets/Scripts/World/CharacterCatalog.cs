using System;
using UnityEngine;

namespace Emberwatch
{
    public sealed class CharacterDef
    {
        public readonly string Id;
        public readonly string DisplayName;
        public readonly string ModelResource;
        public readonly string TextureResource;
        public readonly float TargetHeight;
        public readonly float YawOffset;
        public readonly Color Tint;

        public CharacterDef(string id, string displayName, string modelResource, string textureResource,
            float targetHeight, float yawOffset, Color tint)
        {
            Id = id;
            DisplayName = displayName;
            ModelResource = modelResource;
            TextureResource = textureResource;
            TargetHeight = targetHeight;
            YawOffset = yawOffset;
            Tint = tint;
        }
    }

    public sealed class CharacterMotion
    {
        public readonly string IdleClip;
        public readonly string AttackClip;
        public readonly string HitClip;
        public readonly string DeathClip;
        public readonly string MoveClip;
        public readonly string ExtraMoveResource;
        public readonly float MoveSpeed;

        public CharacterMotion(string idleClip, string attackClip, string hitClip, string deathClip,
            string moveClip, string extraMoveResource, float moveSpeed)
        {
            IdleClip = idleClip ?? string.Empty;
            AttackClip = attackClip ?? string.Empty;
            HitClip = hitClip ?? string.Empty;
            DeathClip = deathClip ?? string.Empty;
            MoveClip = moveClip ?? string.Empty;
            ExtraMoveResource = extraMoveResource ?? string.Empty;
            MoveSpeed = moveSpeed;
        }

        public bool HasIdle { get { return !string.IsNullOrEmpty(IdleClip); } }
        public bool HasAttack { get { return !string.IsNullOrEmpty(AttackClip); } }
        public bool HasHit { get { return !string.IsNullOrEmpty(HitClip); } }
        public bool HasDeath { get { return !string.IsNullOrEmpty(DeathClip); } }
        public bool HasMove { get { return !string.IsNullOrEmpty(MoveClip) || !string.IsNullOrEmpty(ExtraMoveResource); } }
    }

    /// <summary>
    /// The five Meshy characters and the orientation/height choices used when they are
    /// wrapped for the board. Yaw values are verified against actual imports, not guessed
    /// from the generator's coordinate convention.
    /// </summary>
    public static class CharacterCatalog
    {
        public const string Mage = "mage";
        public const string Ranger = "ranger";
        public const string Grunt = "grunt";
        public const string Wolf = "wolf";
        public const string Ogre = "ogre";

        public static readonly string[] AllIds = { Mage, Ranger, Grunt, Wolf, Ogre };

        private static readonly CharacterDef[] Definitions =
        {
            new CharacterDef(Mage, "星火法师", "Characters/Mage/model", "Characters/Mage/albedo",
                1.85f, 0f, Color.white),
            new CharacterDef(Ranger, "森语游侠", "Characters/Ranger/model", "Characters/Ranger/albedo",
                1.80f, 0f, Color.white),
            new CharacterDef(Grunt, "兽人掠夺者", "Characters/Grunt/model", "Characters/Grunt/albedo",
                1.90f, 0f, Color.white),
            new CharacterDef(Wolf, "荒原座狼", "Characters/Wolf/model", "Characters/Wolf/albedo",
                1.20f, 90f, Color.white),
            new CharacterDef(Ogre, "独眼食人魔", "Characters/Ogre/model", "Characters/Ogre/albedo",
                2.80f, 0f, Color.white)
        };

        private static readonly CharacterMotion[] Motions =
        {
            new CharacterMotion("Idle", "mage_soell_cast", null, null, null, null, 1f),
            new CharacterMotion("Idle", "Archery_Shot", null, null, null, null, 1f),
            new CharacterMotion(null, null, "Hit_Reaction", "dying_backwards",
                "Slow_Orc_Walk_inplace", null, 2.4f),
            new CharacterMotion(null, null, null, "wolf_dead",
                null, "Characters/Wolf/clips/Running", 1.15f),
            new CharacterMotion(null, null, "Hit_Reaction", "dying_backwards",
                "Slow_Orc_Walk_inplace", null, 1.6f)
        };

        public static CharacterDef Get(string id)
        {
            for (int i = 0; i < Definitions.Length; i++)
            {
                if (Definitions[i].Id == id)
                {
                    return Definitions[i];
                }
            }

            throw new ArgumentException("Unknown character id: " + id, nameof(id));
        }

        public static CharacterMotion GetMotion(string id)
        {
            for (int i = 0; i < Definitions.Length; i++)
            {
                if (Definitions[i].Id == id)
                {
                    return Motions[i];
                }
            }

            throw new ArgumentException("Unknown character id: " + id, nameof(id));
        }

        public static string ForTower(TowerKind kind)
        {
            return kind == TowerKind.Ranger ? Ranger : Mage;
        }

        public static string ForEnemy(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.Grunt: return Grunt;
                case EnemyKind.Wolf: return Wolf;
                case EnemyKind.OgreGuard:
                case EnemyKind.OgreWarlord:
                    return Ogre;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
        }

        public static Color EnemyTint(EnemyKind kind)
        {
            if (kind == EnemyKind.OgreWarlord)
            {
                return new Color(1.0f, 0.74f, 0.69f, 1f);
            }

            return Color.white;
        }
    }
}
