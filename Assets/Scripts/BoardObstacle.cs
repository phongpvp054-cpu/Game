using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BlockBlast
{
    /// <summary>Level-authored blocker that sits on a board cell until it has absorbed enough adjacent matches.</summary>
    public enum ObstacleType
    {
        None = 0,
        WoodenCrate = 10,
        VineLock = 11,
        Honey = 12,
        FrozenIce = 13,
        CorrosiveThornVine = 14,
        PinkJelly = 15,
        Moss = 16,
        LicoriceSwirl = 17
    }

    /// <summary>
    /// Inspector-facing presentation settings. Gameplay rules (hit counts,
    /// blocking and spreading) deliberately remain on BoardObstacle.
    /// </summary>
    [Serializable]
    public sealed class ObstacleVisualProfile
    {
        [Tooltip("Profile identity. Keep this type unchanged; tune the fields below instead.")]
        public ObstacleType obstacleType;

        [Header("Appearance")]
        public Color tint = Color.white;
        [Range(0f, 1f)] public float opacity = 1f;
        [Range(0.2f, 1.4f)] public float displaySize = 0.82f;
        [Range(0, 20)] public int sortingOrder = 3;

        [Header("Damaged State")]
        public Color damagedTint = Color.white;
        [Range(0f, 1f)] public float damagedOpacity = 0.72f;
        [Range(0.2f, 1.2f)] public float damagedScale = 0.84f;

        [Header("Hit Feedback")]
        public Color hitFlashColor = Color.white;
        [Range(0f, 1f)] public float hitFlashStrength = 0.55f;
        [Range(1f, 1.6f)] public float hitPulseScale = 1.13f;
        [Range(0.02f, 0.5f)] public float hitPulseDuration = 0.12f;

        [Header("Break Effect")]
        public Color breakEffectColor = new Color(0.9f, 0.95f, 1f);
        [Range(0, 24)] public int breakParticleCount = 9;
        [Range(0.05f, 1.2f)] public float breakParticleScale = 0.38f;
        [Range(0.1f, 2f)] public float breakRingScale = 0.78f;

        public static List<ObstacleVisualProfile> CreateDefaultProfiles()
        {
            List<ObstacleVisualProfile> profiles = new List<ObstacleVisualProfile>();
            foreach (ObstacleType type in new[]
            {
                ObstacleType.WoodenCrate, ObstacleType.VineLock, ObstacleType.Honey,
                ObstacleType.FrozenIce, ObstacleType.CorrosiveThornVine, ObstacleType.PinkJelly,
                ObstacleType.Moss, ObstacleType.LicoriceSwirl
            })
            {
                profiles.Add(CreateDefault(type));
            }
            return profiles;
        }

        public static ObstacleVisualProfile CreateDefault(ObstacleType type)
        {
            Color breakColor = type switch
            {
                ObstacleType.WoodenCrate => new Color(0.78f, 0.40f, 0.12f),
                ObstacleType.VineLock => new Color(0.28f, 0.86f, 0.32f),
                ObstacleType.Honey => new Color(1f, 0.68f, 0.08f),
                ObstacleType.FrozenIce => new Color(0.38f, 0.82f, 1f),
                ObstacleType.CorrosiveThornVine => new Color(0.24f, 0.78f, 0.18f),
                ObstacleType.PinkJelly => new Color(1f, 0.34f, 0.64f),
                ObstacleType.Moss => new Color(0.48f, 0.88f, 0.20f),
                ObstacleType.LicoriceSwirl => new Color(0.48f, 0.38f, 0.74f),
                _ => Color.white
            };
            return new ObstacleVisualProfile { obstacleType = type, breakEffectColor = breakColor };
        }
    }

    [DisallowMultipleComponent]
    public sealed class BoardObstacle : MonoBehaviour
    {
        public ObstacleType Type { get; private set; }
        public int HitsRemaining { get; private set; }
        /// <summary>
        /// Every obstacle owns the block beneath it until its final hit. The
        /// block cannot be swapped, matched, or displaced by gravity.
        /// </summary>
        public bool LocksUnderlyingBlock => true;
        public bool BlocksSwap => LocksUnderlyingBlock;
        public bool BlocksMatch => LocksUnderlyingBlock;
        /// <summary>A locked board cell is a solid ledge for falling monkey rockets.</summary>
        public bool BlocksRocketFall => LocksUnderlyingBlock;
        /// <summary>Both vine variants claim one neighbouring ordinary block per completed player move.</summary>
        public bool SpreadsToNeighbour => Type == ObstacleType.VineLock || Type == ObstacleType.CorrosiveThornVine;
        public ObstacleVisualProfile VisualProfile => visualProfile;

        private int startingHits;
        private SpriteRenderer overlayRenderer;
        private ObstacleVisualProfile visualProfile;
        private Sprite[] stateSprites;
        private bool usesArtwork;
        private Coroutine hitFeedbackRoutine;
        private static Sprite fallbackSprite;

        public static bool TryGetType(int levelCode, out ObstacleType type)
        {
            type = (ObstacleType)levelCode;
            return type == ObstacleType.WoodenCrate || type == ObstacleType.VineLock || type == ObstacleType.Honey ||
                type == ObstacleType.FrozenIce || type == ObstacleType.CorrosiveThornVine ||
                type == ObstacleType.PinkJelly || type == ObstacleType.Moss || type == ObstacleType.LicoriceSwirl;
        }

        public void Initialize(ObstacleType type, Sprite[] sprites, ObstacleVisualProfile profile)
        {
            Type = type;
            visualProfile = profile ?? ObstacleVisualProfile.CreateDefault(type);
            stateSprites = sprites;
            startingHits = type switch
            {
                ObstacleType.WoodenCrate => 3,
                ObstacleType.CorrosiveThornVine => 2,
                ObstacleType.PinkJelly => 2,
                ObstacleType.Moss => 2,
                _ => 1
            };
            HitsRemaining = startingHits;

            overlayRenderer = gameObject.AddComponent<SpriteRenderer>();
            overlayRenderer.sortingOrder = visualProfile.sortingOrder;
            RefreshVisual();
        }

        /// <summary>Initializes gameplay state for a scene-authored obstacle while preserving visual overrides.</summary>
        public void InitializeSceneMetadata(ObstacleType type, Sprite[] sprites, ObstacleVisualProfile profile)
        {
            Type = type;
            visualProfile = profile ?? ObstacleVisualProfile.CreateDefault(type);
            stateSprites = sprites;
            startingHits = type switch
            {
                ObstacleType.WoodenCrate => 3,
                ObstacleType.CorrosiveThornVine => 2,
                ObstacleType.PinkJelly => 2,
                ObstacleType.Moss => 2,
                _ => 1
            };
            HitsRemaining = startingHits;
            overlayRenderer = GetComponent<SpriteRenderer>();
        }

        /// <returns>True when this hit removes the obstacle.</returns>
        public bool AbsorbHit()
        {
            if (HitsRemaining <= 0) return true;
            HitsRemaining--;
            if (HitsRemaining <= 0)
            {
                Destroy(gameObject);
                return true;
            }

            RefreshVisual();
            PlayHitFeedback();
            return false;
        }

        private void RefreshVisual()
        {
            if (overlayRenderer == null) return;

            float damage = 1f - HitsRemaining / (float)startingHits;
            Sprite stateSprite = GetStateSprite(startingHits - HitsRemaining);
            overlayRenderer.sprite = stateSprite;
            usesArtwork = stateSprite != fallbackSprite;
            Color tint = Color.Lerp(visualProfile.tint, visualProfile.damagedTint, damage);
            if (!usesArtwork)
                tint = Multiply(FallbackTintFor(Type), tint);
            tint.a *= Mathf.Lerp(visualProfile.opacity, visualProfile.damagedOpacity, damage);
            overlayRenderer.color = tint;
            float spriteSize = Mathf.Max(stateSprite.bounds.size.x, stateSprite.bounds.size.y);
            float desiredSize = Mathf.Max(0.01f, visualProfile.displaySize);
            float baseScale = spriteSize > 0f ? desiredSize / spriteSize : desiredSize;
            transform.localScale = Vector3.one * baseScale * Mathf.Lerp(1f, visualProfile.damagedScale, damage);
        }

        private Sprite GetStateSprite(int damageStep)
        {
            if (stateSprites != null && stateSprites.Length > 0)
            {
                int index = Mathf.Clamp(damageStep, 0, stateSprites.Length - 1);
                if (stateSprites[index] != null) return stateSprites[index];
                if (stateSprites[0] != null) return stateSprites[0];
            }

            return GetFallbackSprite();
        }

        private void PlayHitFeedback()
        {
            if (hitFeedbackRoutine != null) StopCoroutine(hitFeedbackRoutine);
            if (visualProfile.hitPulseDuration <= 0f || visualProfile.hitFlashStrength <= 0f) return;
            hitFeedbackRoutine = StartCoroutine(PlayHitFeedbackRoutine());
        }

        private IEnumerator PlayHitFeedbackRoutine()
        {
            Color restingColor = overlayRenderer.color;
            Vector3 restingScale = transform.localScale;
            float elapsed = 0f;
            while (elapsed < visualProfile.hitPulseDuration)
            {
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / visualProfile.hitPulseDuration);
                float pulse = Mathf.Sin(t * Mathf.PI);
                overlayRenderer.color = Color.Lerp(restingColor, visualProfile.hitFlashColor, pulse * visualProfile.hitFlashStrength);
                transform.localScale = restingScale * Mathf.Lerp(1f, visualProfile.hitPulseScale, pulse);
                yield return null;
            }

            RefreshVisual();
            hitFeedbackRoutine = null;
        }

        internal static Color FallbackTintFor(ObstacleType type) => type switch
        {
            ObstacleType.WoodenCrate => new Color(0.29f, 0.11f, 0.03f),
            ObstacleType.VineLock => new Color(0.12f, 0.46f, 0.16f),
            _ => new Color(0.9f, 0.9f, 0.95f)
        };

        private static Color Multiply(Color left, Color right) => new Color(
            left.r * right.r, left.g * right.g, left.b * right.b, left.a * right.a);

        private static Sprite GetFallbackSprite()
        {
            if (fallbackSprite != null) return fallbackSprite;

            Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            fallbackSprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            return fallbackSprite;
        }
    }
}
