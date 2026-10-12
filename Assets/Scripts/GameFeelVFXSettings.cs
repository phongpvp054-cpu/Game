using System;
using UnityEngine;

namespace BlockBlast
{
    /// <summary>
    /// Authoring data for the floating and screen-space text emitted by GameFeelVFX.
    /// Place the asset in Resources so the runtime-created VFX component can load it.
    /// </summary>
    [CreateAssetMenu(fileName = "GameFeelVFXSettings", menuName = "Block Blast/Game Feel VFX Settings")]
    public sealed class GameFeelVFXSettings : ScriptableObject
    {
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
