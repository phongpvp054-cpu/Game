using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace BlockBlast
{
    // Also used by the Editor to create an editable prefab with ordinary RectTransforms.
    public static class MainMenuViewFactory
    {
        private static readonly Color PanelColor = new Color(0.04f,0.22f,0.22f,0.98f);
        private static Font Font => Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static MainMenuController Create(bool createEventSystem = true)
        {
            var root = new GameObject("Main Menu",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            Canvas canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 200;
            CanvasScaler scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f,1920f); scaler.matchWidthOrHeight = 0f;
            MainMenuController menu = root.AddComponent<MainMenuController>();
            Image bars = Image("Letterbox",root.transform,null,Color.black); Stretch(bars.rectTransform);
            // Scenic art fills the physical display, including the notch/home indicator areas.
            Image background = Image("Tropical Background",root.transform,Sprite("background"),Color.white);
            Stretch(background.rectTransform);
            var backgroundFit = background.gameObject.AddComponent<AspectRatioFitter>();
            backgroundFit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            backgroundFit.aspectRatio = 941f/1672f;
            background.raycastTarget = true;
            Image logo = Image("Monkey Crush Logo",root.transform,Sprite("logo"),Color.white);
            Place(logo.rectTransform,new Vector2(.5f,1f),new Vector2(1020f,765f),Vector2.zero,new Vector2(.5f,1f));
            logo.preserveAspect = true;
            menu.safeArea = Rect("Safe Area",root.transform); Stretch(menu.safeArea);
            RectTransform portrait = Rect("Portrait Layout",menu.safeArea); Stretch(portrait);
            menu.startButton = ArtButton("Start Button",portrait,"start",new Vector2(.5f,.238f),new Vector2(860f,287f));
            menu.progressButton = ArtButton("Progress Button",portrait,"progress",new Vector2(.5f,.145f),new Vector2(740f,247f));
            menu.settingsButton = ArtButton("Settings Button",portrait,"settings",new Vector2(.102f,.075f),new Vector2(200f,200f));

            RectTransform progress = Modal("Progress Panel",portrait,new Vector2(900f,1260f));
            menu.progressPanel = progress.parent.gameObject;
            Label("Title",progress,"Tiến trình của tôi",48,new Vector2(0f,530f),new Vector2(820f,90f));
            menu.progressSummary = Label("Summary",progress,"",28,new Vector2(0f,425f),new Vector2(820f,130f));
            RectTransform scrollRect = Rect("Level Scroll",progress);
            Place(scrollRect,Vector2.one*.5f,new Vector2(820f,800f),new Vector2(0f,-50f));
            Image viewport = Image("Viewport",scrollRect,null,new Color(0f,0f,0f,.14f)); Stretch(viewport.rectTransform);
            viewport.raycastTarget = true;
            viewport.gameObject.AddComponent<RectMask2D>();
            RectTransform content = Rect("Levels",viewport.transform);
            content.anchorMin = new Vector2(0f,1f); content.anchorMax = Vector2.one;
            content.pivot = new Vector2(.5f,1f); content.sizeDelta = Vector2.zero;
            var grid = content.gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = new Vector2(138f,104f); grid.spacing = new Vector2(18f,18f);
            grid.padding = new RectOffset(24,24,24,24);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount; grid.constraintCount = 5;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var scroll = scrollRect.gameObject.AddComponent<ScrollRect>();
            scroll.viewport = viewport.rectTransform; scroll.content = content; scroll.horizontal = false;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            menu.levelGrid = content;
            menu.levelTemplate = TextButton("Level Template",content,"1",new Vector2(138f,104f),Vector2.zero);
            menu.levelTemplate.gameObject.SetActive(false);
            menu.closeProgressButton = TextButton("Back Button",progress,"Quay lại",new Vector2(450f,96f),new Vector2(0f,-540f));

            RectTransform settings = Modal("Settings Panel",portrait,new Vector2(860f,820f));
            menu.settingsPanel = settings.parent.gameObject;
            Label("Title",settings,"Cài đặt",52,new Vector2(0f,300f),new Vector2(750f,90f));
            Label("Music Label",settings,"Nhạc nền",34,new Vector2(0f,180f),new Vector2(700f,60f));
            menu.musicSlider = Slider("Music Volume",settings,new Vector2(0f,100f));
            Label("Effects Label",settings,"Âm thanh hiệu ứng",34,new Vector2(0f,-30f),new Vector2(700f,60f));
            menu.effectsSlider = Slider("Effects Volume",settings,new Vector2(0f,-110f));
            menu.closeSettingsButton = TextButton("Back Button",settings,"Xong",new Vector2(450f,96f),new Vector2(0f,-290f));
            menu.progressPanel.SetActive(false); menu.settingsPanel.SetActive(false);

            if (createEventSystem && Object.FindObjectOfType<EventSystem>() == null)
                new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
            return menu;
        }

        private static Sprite Sprite(string name) => Resources.Load<Sprite>("UI/MainMenu/"+name);

        private static RectTransform Rect(string name,Transform parent)
        {
            var obj = new GameObject(name,typeof(RectTransform)); obj.transform.SetParent(parent,false);
            return obj.GetComponent<RectTransform>();
        }

        private static void Stretch(RectTransform rect)
        {
            rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static void Place(RectTransform rect,Vector2 anchor,Vector2 size,Vector2 offset,Vector2? pivot=null)
        {
            rect.anchorMin = rect.anchorMax = anchor; rect.pivot = pivot ?? Vector2.one*.5f;
            rect.sizeDelta = size; rect.anchoredPosition = offset;
        }

        private static Image Image(string name,Transform parent,Sprite sprite,Color color)
        {
            RectTransform rect = Rect(name,parent); Image image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite; image.color = color; image.raycastTarget = false; return image;
        }

        private static Button ArtButton(string name,Transform parent,string sprite,Vector2 anchor,Vector2 size)
        {
            Image image = Image(name,parent,Sprite(sprite),Color.white);
            image.preserveAspect = true; image.raycastTarget = true;
            Place(image.rectTransform,anchor,size,Vector2.zero);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors; colors.pressedColor = new Color(.8f,.8f,.8f); button.colors = colors;
            return button;
        }

        private static RectTransform Modal(string name,Transform parent,Vector2 size)
        {
            Image dimmer = Image(name,parent,null,new Color(0f,0f,0f,.6f));
            dimmer.raycastTarget = true; Stretch(dimmer.rectTransform);
            Image panel = Image("Card",dimmer.transform,null,PanelColor);
            panel.raycastTarget = true; Place(panel.rectTransform,Vector2.one*.5f,size,Vector2.zero);
            return panel.rectTransform;
        }

        private static Text Label(string name,Transform parent,string value,int size,Vector2 position,Vector2 dimensions)
        {
            RectTransform rect = Rect(name,parent); Place(rect,Vector2.one*.5f,dimensions,position);
            Text text = rect.gameObject.AddComponent<Text>(); text.font = Font; text.fontSize = size;
            text.text = value; text.color = Color.white; text.alignment = TextAnchor.MiddleCenter;
            text.raycastTarget = false; return text;
        }

        private static Button TextButton(string name,Transform parent,string value,Vector2 size,Vector2 position)
        {
            Image image = Image(name,parent,null,new Color(.06f,.6f,.49f));
            image.raycastTarget = true; Place(image.rectTransform,Vector2.one*.5f,size,position);
            Button button = image.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            Text label = Label("Label",image.transform,value,34,Vector2.zero,size);
            Stretch(label.rectTransform); return button;
        }

        private static Slider Slider(string name,Transform parent,Vector2 position)
        {
            RectTransform root = Rect(name,parent); Place(root,Vector2.one*.5f,new Vector2(660f,64f),position);
            Image track = Image("Track",root,null,new Color(1f,1f,1f,.2f));
            track.raycastTarget = true;
            Place(track.rectTransform,Vector2.one*.5f,new Vector2(660f,20f),Vector2.zero);
            Image fill = Image("Fill",root,null,new Color(.5f,.92f,.28f)); Stretch(fill.rectTransform);
            fill.rectTransform.offsetMin = new Vector2(0f,22f); fill.rectTransform.offsetMax = new Vector2(0f,-22f);
            RectTransform handleArea = Rect("Handle Area",root); Stretch(handleArea);
            handleArea.offsetMin = new Vector2(20f,0f); handleArea.offsetMax = new Vector2(-20f,0f);
            Image handle = Image("Handle",handleArea,null,Color.white); handle.raycastTarget = true;
            Place(handle.rectTransform,Vector2.one*.5f,new Vector2(42f,60f),Vector2.zero);
            Slider slider = root.gameObject.AddComponent<Slider>();
            slider.fillRect = fill.rectTransform; slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle; slider.minValue = 0f; slider.maxValue = 1f; slider.value = 1f;
            return slider;
        }
    }
}
