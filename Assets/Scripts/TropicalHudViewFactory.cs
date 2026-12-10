using UnityEngine;
using UnityEngine.UI;

namespace BlockBlast
{
    // Ordinary uGUI children are also saved as an editable prefab by the Editor builder.
    public static class TropicalHudViewFactory
    {
        private static readonly Color Brown = new Color(.29f, .085f, .02f);
        private static readonly Color Gold = new Color(1f, .78f, .18f);
        private static Font Font => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static PortraitGameHUD Create(Transform parent)
        {
            RectTransform root = Rect("Tropical Top HUD", parent, Vector2.zero, Vector2.one);
            var hud = root.gameObject.AddComponent<PortraitGameHUD>();
            hud.artwork = Rect("Artwork", root, Vector2.zero, Vector2.one);
            Transform art = hud.artwork;
            // UV crops exclude remnants from the supplied extracted art, keeping PNGs intact.
            Art("Score Wood", art, "02_Panel_Score", new Rect(0, 10, 514, 197), .025f, .10f, .35f, .90f);
            Art("Moves Wood", art, "04_Panel_Moves", new Rect(38, 9, 446, 195), .65f, .10f, .975f, .90f);
            Art("Green Frame", art, "01_Frame_Green", default, 0, 0, 1, 1);
            Art("Monkey Cream", art, "03_Panel_Monkey", new Rect(15, 12, 543, 194), .345f, .075f, .655f, .925f);
            Label("Score Title", art, "ĐIỂM", Gold, 42, .07f, .55f, .31f, .78f);
            hud.scoreValue = Label("Score Value", art, "0", Color.white, 64, .055f, .30f, .32f, .61f);
            Label("Monkey Title", art, "SỐ MONKEY", Brown, 37, .36f, .66f, .64f, .90f, false);
            Art("Monkey Icon", art, "17_Monkey_Icon", new Rect(36, 19, 172, 172), .372f, .18f, .49f, .64f);
            hud.monkeyValue = Label("Monkey Value", art, "0", Brown, 88, .495f, .19f, .635f, .66f, false);
            Label("Moves Title", art, "LƯỢT ĐI", Gold, 42, .69f, .55f, .94f, .78f);
            hud.movesValue = Label("Moves Value", art, "0", Gold, 100, .70f, .15f, .93f, .59f);

            // The source bar has a baked partial fill. Sample clean track/fill regions separately.
            RectTransform bar = Rect("Score Progress", art, new Vector2(.065f, .18f), new Vector2(.315f, .30f));
            Art("Track", bar, "13_Progress_Bar", new Rect(340, 42, 86, 52), 0, 0, 1, 1);
            hud.progressFill = Art("Fill", bar, "13_Progress_Bar", new Rect(40, 42, 240, 52), 0, 0, 0, 1).rectTransform;
            hud.filledStars = new RawImage[3];
            for (int i = 0; i < 3; i++)
            {
                float x = Mathf.Lerp(.065f, .315f, (i + 1f) / 3f);
                Art("Star " + (i + 1) + " Empty", art, "16_Star_Empty", new Rect(23, 25, 124, 129), x - .029f, .125f, x + .029f, .365f);
                hud.filledStars[i] = Art("Star " + (i + 1) + " Filled", art, "15_Star_Filled_2", new Rect(23, 23, 117, 130), x - .029f, .125f, x + .029f, .365f);
                hud.filledStars[i].enabled = false;
            }
            Art("Top Left Leaves", art, "05_Leaves_Top", new Rect(53, 17, 202, 167), 0, .62f, .09f, 1.04f);
            Art("Bottom Right Leaves", art, "06_Leaves_Bottom", new Rect(274, 0, 167, 160), .91f, -.04f, 1, .40f);

            hud.utility = Rect("Utility Strip", root, Vector2.zero, Vector2.one);
            hud.levelValue = Label("Level", hud.utility, "", Color.white, 25, .02f, 0, .22f, 1);
            hud.walletValue = Label("Wallet and Record", hud.utility, "", new Color(1, .91f, .64f), 22, .22f, 0, .79f, 1);
            RectTransform button = Rect("Pause Button", hud.utility, new Vector2(.8f, 0), new Vector2(.99f, 1));
            Image background = button.gameObject.AddComponent<Image>(); background.color = new Color(.22f, .08f, .015f, .85f);
            hud.pauseButton = button.gameObject.AddComponent<Button>(); hud.pauseButton.targetGraphic = background;
            Label("Pause Label", button, "TẠM DỪNG", Gold, 22, 0, 0, 1, 1);
            root.anchorMin = root.anchorMax = new Vector2(.5f, 1f);
            root.pivot = new Vector2(.5f, 1f); root.sizeDelta = new Vector2(1080, 308);
            hud.artwork.anchorMin = new Vector2(0, 1); hud.artwork.anchorMax = Vector2.one;
            hud.artwork.offsetMin = new Vector2(0, -260); hud.artwork.offsetMax = Vector2.zero;
            hud.utility.anchorMin = Vector2.zero; hud.utility.anchorMax = new Vector2(1, 0);
            hud.utility.offsetMin = Vector2.zero; hud.utility.offsetMax = new Vector2(0, 48);
            return hud;
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
        {
            var obj = new GameObject(name, typeof(RectTransform)); obj.transform.SetParent(parent, false);
            var rect = (RectTransform)obj.transform; rect.anchorMin = min; rect.anchorMax = max;
            rect.offsetMin = rect.offsetMax = Vector2.zero; return rect;
        }

        private static RawImage Art(string name, Transform parent, string asset, Rect pixels, float x0, float y0, float x1, float y1)
        {
            var image = Rect(name, parent, new Vector2(x0, y0), new Vector2(x1, y1)).gameObject.AddComponent<RawImage>();
            Texture2D texture = Resources.Load<Texture2D>("UI/TropicalHUD/" + asset);
            image.texture = texture; image.raycastTarget = false;
            if (texture != null && pixels.width > 0)
                image.uvRect = new Rect(pixels.x / texture.width, 1f - pixels.yMax / texture.height, pixels.width / texture.width, pixels.height / texture.height);
            return image;
        }

        private static Text Label(string name, Transform parent, string value, Color color, int size, float x0, float y0, float x1, float y1, bool outlined = true)
        {
            Text text = Rect(name, parent, new Vector2(x0, y0), new Vector2(x1, y1)).gameObject.AddComponent<Text>();
            text.font = Font; text.fontStyle = FontStyle.Bold; text.text = value; text.color = color;
            text.alignment = TextAnchor.MiddleCenter; text.fontSize = size;
            text.resizeTextForBestFit = true; text.resizeTextMinSize = 10; text.resizeTextMaxSize = size;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
            text.raycastTarget = false;
            if (outlined)
            {
                Outline outline = text.gameObject.AddComponent<Outline>(); outline.effectColor = Brown;
                outline.effectDistance = new Vector2(2.5f, -2.5f);
            }
            return text;
        }
    }
}
