using UnityEngine;

namespace BlockBlast
{
                 
                                                                                 
                                                                                 
                                                                               
                  
    [AddComponentMenu("")]
    public sealed class PortraitGameHUD : MonoBehaviour
    {
        [Header("Layout (relative to 1080 pixel width)")]
        [Min(2f)] public float artworkAspect = 4.15f;
        [Min(0f)] public float sideInset = 12f;
        [Min(0f)] public float topInset = 12f;
        [Min(0f)] public float utilityHeight = 48f;
        public bool respectSafeArea = true;

        [Header("Score stars (presentation thresholds)")]
        [Min(1)] public int firstStarScore = 1000;
        [Min(1)] public int secondStarScore = 2500;
        [Min(1)] public int thirdStarScore = 5000;
        [Tooltip("On: monkeys still to collect. Off: collected / target.")]
        public bool showRemainingMonkeys = true;
        public Color lowMovesColor = new Color(1f, .35f, .12f);

        [Header("Editable UI references")]
        public RectTransform artwork;
        public RectTransform utility;
        public UnityEngine.UI.Text scoreValue, monkeyValue, movesValue, levelValue, walletValue;
        public RectTransform progressFill;
        public UnityEngine.UI.RawImage[] filledStars;
        public UnityEngine.UI.Button pauseButton;
        private RectTransform canvasRect;
        private Color movesColor;

        public float ScreenBottom
        {
            get
            {
                var rect = (RectTransform)transform;
                Canvas canvas = GetComponentInParent<Canvas>();
                Camera camera = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
                return RectTransformUtility.WorldToScreenPoint(camera, rect.TransformPoint(rect.rect.min)).y;
            }
        }

        public static PortraitGameHUD Install(Transform parent, UnityEngine.UI.Button originalPause)
        {
            PortraitGameHUD hud = parent.GetComponentInChildren<PortraitGameHUD>(true);
            if (hud == null)
            {
                GameObject prefab = Resources.Load<GameObject>("UI/TropicalHUD/TropicalTopHUD");
                hud = prefab != null ? Instantiate(prefab, parent, false).GetComponent<PortraitGameHUD>() : TropicalHudViewFactory.Create(parent);
            }
            if (hud == null) return null;
            Transform old = parent.Find("TopHUD");
            if (old != null && old != hud.transform)
            {
                hud.transform.SetSiblingIndex(old.GetSiblingIndex());
                old.gameObject.SetActive(false);
            }
            if (originalPause != null && hud.pauseButton != null)
                hud.pauseButton.onClick.AddListener(() => originalPause.onClick.Invoke());
            hud.movesColor = hud.movesValue != null ? hud.movesValue.color : Color.yellow;
            hud.UpdateLayout();
            return hud;
        }

        private void LateUpdate() => UpdateLayout();

        private void UpdateLayout()
        {
            if (canvasRect == null) canvasRect = transform.parent as RectTransform;
            if (canvasRect == null || artwork == null || utility == null || Screen.width == 0 || Screen.height == 0) return;
            Rect safe = respectSafeArea ? Screen.safeArea : new Rect(0, 0, Screen.width, Screen.height);
            float scale = canvasRect.rect.width / Screen.width;
            float width = Mathf.Max(1f, safe.width * scale);
            float unit = width / 1080f;
            float height = (width - sideInset * unit * 2f) / Mathf.Max(2f, artworkAspect);
            RectTransform root = (RectTransform)transform;
            root.anchorMin = new Vector2(safe.xMin / Screen.width, 1f);
            root.anchorMax = new Vector2(safe.xMax / Screen.width, 1f);
            root.pivot = new Vector2(.5f, 1f);
            root.offsetMin = new Vector2(sideInset * unit, -(Screen.height - safe.yMax) * scale - topInset * unit - height - utilityHeight * unit);
            root.offsetMax = new Vector2(-sideInset * unit, -(Screen.height - safe.yMax) * scale - topInset * unit);
            artwork.anchorMin = new Vector2(0, 1); artwork.anchorMax = Vector2.one;
            artwork.pivot = new Vector2(.5f, 1);
            artwork.offsetMin = new Vector2(0, -height); artwork.offsetMax = Vector2.zero;
            utility.anchorMin = Vector2.zero; utility.anchorMax = new Vector2(1, 0);
            utility.offsetMin = Vector2.zero; utility.offsetMax = new Vector2(0, utilityHeight * unit);
        }

        public void Refresh(GameManager gm)
        {
            if (gm == null) return;
            if (scoreValue != null) scoreValue.text = gm.Score.ToString("N0", System.Globalization.CultureInfo.InvariantCulture);
            if (monkeyValue != null) monkeyValue.text = showRemainingMonkeys ? gm.RemainingRockets.ToString() : $"{gm.CollectedRockets}/{gm.TargetRockets}";
            if (movesValue != null)
            {
                movesValue.text = gm.MovesRemaining.ToString();
                movesValue.color = gm.MovesRemaining <= 3 ? lowMovesColor : movesColor;
            }
            if (levelValue != null) levelValue.text = $"MÀN {gm.CurrentRound}/{gm.TotalLevels}";
            if (walletValue != null) walletValue.text = $"XU {gm.Coins:N0}  ·  KỶ LỤC {gm.HighScore:N0}";
            int first = Mathf.Max(1, firstStarScore);
            int second = Mathf.Max(first + 1, secondStarScore);
            int third = Mathf.Max(second + 1, thirdStarScore);
            if (progressFill != null)
            {
                float fraction = gm.Score < first ? Mathf.InverseLerp(0, first, gm.Score) / 3f
                    : gm.Score < second ? (1f + Mathf.InverseLerp(first, second, gm.Score)) / 3f
                    : (2f + Mathf.InverseLerp(second, third, gm.Score)) / 3f;
                progressFill.anchorMax = new Vector2(Mathf.Clamp01(fraction), 1f);
            }
            if (filledStars == null) return;
            int[] thresholds = { first, second, third };
            for (int i = 0; i < filledStars.Length && i < thresholds.Length; i++)
                if (filledStars[i] != null) filledStars[i].enabled = gm.Score >= thresholds[i];
        }
    }
}
