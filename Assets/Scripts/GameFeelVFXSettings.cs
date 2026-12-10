using System;
using UnityEngine;

namespace BlockBlast
{
                 
                                                                                     
                                                                                      
                  
    [CreateAssetMenu(fileName = "GameFeelVFXSettings", menuName = "Block Blast/Game Feel VFX Settings")]
    public sealed class GameFeelVFXSettings : ScriptableObject
    {
        [Header("Special block explosions")]
        public SpecialBlockVfxStyle specialBlocks = new SpecialBlockVfxStyle();
        [Header("World-space labels")]
        public VfxTextStyle rocketIgnite = new VfxTextStyle("SẴN SÀNG!", new Color(1f, 0.84f, 0.2f), 0.75f, 23f, 0.55f);
        public VfxTextStyle rocketLaunch = new VfxTextStyle("PHÓNG!", new Color(1f, 0.9f, 0.3f), 0.9f, 60f, 0.55f);
        public VfxTextStyle greatMatch = new VfxTextStyle("TUYỆT VỜI!", new Color(1f, 0.83f, 0.24f), 0.8f, 29f, 0.55f);
        [Tooltip("Use {0} for the combo count.")]
        public VfxTextStyle combo = new VfxTextStyle("COMBO x{0}", new Color(0.45f, 1f, 0.72f), 0.9f, 28f, 0.55f);
        [Tooltip("Use {0} for the combo count.")]
        public VfxTextStyle superCombo = new VfxTextStyle("SIÊU COMBO x{0}!", new Color(1f, 0.78f, 0.15f), 0.9f, 28f, 0.55f);
        [Min(0f)] public float comboFontSizePerLevel = 2f;

        [Header("Screen-space labels")]
        public VfxTextStyle extraMoves = new VfxTextStyle("+5 LƯỢT", new Color(0.4f, 1f, 0.55f), 1f, 34f, 55f);
        public VfxTextStyle shuffle = new VfxTextStyle("XÁO BÀN!", new Color(0.8f, 0.55f, 1f), 0.9f, 32f, 55f);
        public VfxTextStyle win = new VfxTextStyle("HOÀN THÀNH!", new Color(1f, 0.86f, 0.22f), 1.25f, 42f, 55f);
        public VfxTextStyle lose = new VfxTextStyle("THỬ LẠI NHÉ!", new Color(1f, 0.62f, 0.35f), 1f, 34f, 55f);
        public VfxTextStyle rocketCollected = new VfxTextStyle("+1 TÊN LỬA", new Color(1f, 0.8f, 0.18f), 0.9f, 30f, 55f);
        [Tooltip("Use {0} for the awarded score.")]
        public VfxTextStyle scoreGained = new VfxTextStyle("+{0:N0}", new Color(0.48f, 1f, 0.68f), 0.65f, 25f, 55f);
        public VfxTextStyle finalMove = new VfxTextStyle("LƯỢT CUỐI!", new Color(1f, 0.42f, 0.2f), 0.75f, 28f, 55f);
        [Tooltip("Use {0} for the remaining move count.")]
        public VfxTextStyle lowMoves = new VfxTextStyle("CÒN {0} LƯỢT", new Color(1f, 0.42f, 0.2f), 0.75f, 28f, 55f);
    }

    [Serializable]
    public sealed class SpecialBlockVfxStyle
    {
        public bool enabled = true;
        public Color stripeColor = new Color(1f, 0.74f, 0.16f, 1f);
        public Color wrappedColor = new Color(0.15f, 1f, 0.85f, 1f);
        public Color colorBombColor = new Color(0.8f, 0.45f, 1f, 1f);
        [Min(0.05f)] public float duration = 0.5f;
        [Tooltip("Time to show the blast path before removing fruit blocks.")]
        [Range(0f, 0.6f)] public float impactDelay = 0.16f;
        [Range(0.02f, 0.6f)] public float beamWidth = 0.16f;
        [Range(0f, 1f)] public float glowOpacity = 0.35f;
        [Range(0f, 1f)] public float cellHighlightOpacity = 0.45f;
        [Range(0, 32)] public int burstParticles = 14;
        public int sortingOrder = 45;
    }

    [Serializable]
    public sealed class VfxTextStyle
    {
        [Tooltip("Use {0} where the dynamic number should appear, when applicable.")]
        public string text;
        public Color color;
        [Min(0.05f)] public float lifetime;
        [Min(1f)] public float fontSize;
        [Tooltip("World labels use world units; screen labels use pixels.")]
        [Min(0f)] public float verticalTravel;

        public VfxTextStyle(string text, Color color, float lifetime, float fontSize, float verticalTravel)
        {
            this.text = text;
            this.color = color;
            this.lifetime = lifetime;
            this.fontSize = fontSize;
            this.verticalTravel = verticalTravel;
        }
    }
}
