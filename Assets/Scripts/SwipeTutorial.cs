using UnityEngine;
using UnityEngine.UI;

namespace BlockBlast
{
    [DisallowMultipleComponent]
    public sealed class SwipeTutorial : MonoBehaviour
    {
        private GridManager board;
        private GameManager game;
        private Canvas overlay;
        private RectTransform card, frame, arrow;
        private Text heading, instruction;
        private Vector2Int start, end;
        private bool guided;
        private static readonly Color Gold = new Color(1f, .85f, .28f);

        public void Begin(GridManager grid, GameManager manager)
        {
            Dismiss();
            board = grid;
            game = manager;
            guided = game.CurrentRound == 1 && !CampaignProgress.IsCompleted(1);
            if (game.CurrentRound != 1 && CampaignProgress.IsCompleted(game.CurrentRound)) return;

            switch (game.CurrentRound)
            {
                case 1:
                    Show(0, 3, Vector2Int.down, "Ghép 3 trái cùng màu",
                        "Vuốt trái ở ô viền vàng xuống\nđể cứu chú khỉ.");
                    break;
                case 2:
                    Show(3, 1, new Vector2Int(0, 1), "Đọc đường rơi",
                        "Thử nước được đánh dấu\nđể dọn trái dưới khỉ.");
                    break;
                case 3:
                    Show(1, 0, new Vector2Int(1, 0), "Chọn cột có khỉ",
                        "Đổi chỗ tốn một lượt.\nQuan sát trái rơi sau khi ghép.");
                    break;
                case 11:
                    Show(3, 0, new Vector2Int(1, 0), "Mở đường qua vật cản",
                        "Ghép cạnh ô khóa để\nloại bỏ từng lớp cản.");
                    break;
                case 21:
                    Show(4, 2, new Vector2Int(0, 1), "Tận dụng trái sọc",
                        "Quan sát hướng quét và\ncác cột đang có khỉ.");
                    break;
                case 31:
                    Show(1, 3, new Vector2Int(1, 0), "Ghép gần đường khỉ",
                        "Ưu tiên vùng chắn khỉ\ntrước khi dùng thêm lượt.");
                    break;
                case 40:
                    Show(1, 1, new Vector2Int(0, 1), "Khai thác trái đặc biệt",
                        "Theo dõi vùng nổ và các\ncơ hội ghép mới.");
                    break;
                case 51:
                    Show(3, 3, new Vector2Int(0, 1), "Đọc số lớp vật cản",
                        "Khóa nhiều lớp có thể\ncần nhiều lượt tác động.");
                    break;
            }
        }

        private void Show(int x, int y, Vector2Int direction, string title, string message)
        {
            start = new Vector2Int(x, y);
            end = start + direction;
            if (!board.IsTutorialMatch(start, end))
            {
                Dismiss();
                return;
            }
            if (overlay == null) BuildOverlay();
            heading.text = title;
            instruction.text = message;
            enabled = true;
            UIManager.Instance?.SetTutorialVisible(true);
        }

        public bool AcceptSwap(Vector2Int origin, Vector2Int direction)
        {
            if (!enabled) return true;
            Vector2Int target = origin + direction;
            bool followsHint = (origin == start && target == end) || (origin == end && target == start);
            if (guided && !followsHint)
            {
                instruction.text = "Vuốt giữa hai ô viền vàng\nhoặc chọn Bỏ qua.";
                return false;
            }

            Dismiss();
            return true;
        }

        public void Dismiss()
        {
            enabled = false;
            if (overlay != null)
            {
                overlay.gameObject.SetActive(false);
                UIManager.Instance?.SetTutorialVisible(false);
            }
        }

        private void LateUpdate()
        {
            bool visible = !game.IsPaused && !game.IsGameOver && !board.IsProcessing();
            Camera camera = Camera.main;
            overlay.gameObject.SetActive(visible && camera != null);
            if (!visible || camera == null) return;


            // Convert the live board to screen space so the cue follows camera and aspect changes.
            Vector2 a = camera.WorldToScreenPoint(board.GetWorldPos(start.x, start.y));
            Vector2 b = camera.WorldToScreenPoint(board.GetWorldPos(end.x, end.y));
            float cell = (b - a).magnitude;
            float unit = Mathf.Min(Screen.safeArea.width, Screen.height * .72f) / 1080f;
            Vector2 axis = (b - a).normalized;
            frame.position = (a + b) / 2f;
            frame.localScale = Vector3.one * (cell / 110f);
            frame.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(axis.y, axis.x) * Mathf.Rad2Deg);
            arrow.anchoredPosition = Vector2.right * (Mathf.PingPong(Time.time * 1.25f, 1f) - .5f) * 72f;

            float bottom = camera.WorldToScreenPoint(board.GetWorldPos(0, 0)).y - cell * .5f;
            float lowerEdge = Mathf.Max(Screen.safeArea.yMin, Screen.height * .125f);
            float gap = bottom - lowerEdge;
            float scale = Mathf.Min(unit, gap / (card.rect.height + 60f));
            card.localScale = Vector3.one * scale;
            card.position = new Vector2(Screen.safeArea.center.x, bottom - gap * .44f);
        }

        private void BuildOverlay()
        {
            var root = new GameObject("Swipe Tutorial", typeof(Canvas), typeof(GraphicRaycaster));
            root.transform.SetParent(transform, false);
            overlay = root.GetComponent<Canvas>();
            overlay.renderMode = RenderMode.ScreenSpaceOverlay;
            overlay.sortingOrder = 20;
            var panel = Box(root.transform, "Lesson", new Vector2(1000, 212), new Color(.025f, .20f, .17f, .98f));
            card = panel.rectTransform;
            Box(card, "Accent", new Vector2(10, 212), Gold).rectTransform.anchoredPosition = new Vector2(-495, 0);
            heading = Label(card, "Title", 50, new Vector2(-105, 56), 740, Gold);
            instruction = Label(card, "Instruction", 44, new Vector2(-105, -33), 740, Color.white);
            var skip = Box(card, "Skip", new Vector2(196, 132), new Color(.035f, .43f, .33f));
            skip.rectTransform.anchoredPosition = new Vector2(376, 0);
            skip.raycastTarget = true;
            var button = skip.gameObject.AddComponent<Button>();
            button.targetGraphic = skip;
            button.onClick.AddListener(Dismiss);
            Label(skip.transform, "Label", 42, Vector2.zero, 192, Color.white).text = "Bỏ qua";

            frame = Box(root.transform, "Swipe area", new Vector2(220, 110), new Color(1f, .9f, .3f, .08f)).rectTransform;
            arrow = Box(frame, "Arrow", new Vector2(58, 10), Color.white).rectTransform;
            foreach (int sign in new[] { -1, 1 })
            {
                Box(frame, "Edge", new Vector2(220, 6), Gold).rectTransform.anchoredPosition = new Vector2(0, 52 * sign);
                Box(frame, "Edge", new Vector2(6, 110), Gold).rectTransform.anchoredPosition = new Vector2(107 * sign, 0);
                var tip = Box(arrow, "Tip", new Vector2(34, 10), Color.white).rectTransform;
                tip.anchoredPosition = new Vector2(17, 10 * sign);
                tip.localRotation = Quaternion.Euler(0, 0, -sign * 45f);
            }
            var shadow = arrow.gameObject.AddComponent<Shadow>();
            shadow.effectDistance = new Vector2(0, -3);
        }

        private static Image Box(Transform parent, string name, Vector2 size, Color color)
        {
            var image = new GameObject(name, typeof(Image)).GetComponent<Image>();
            image.transform.SetParent(parent, false);
            image.rectTransform.sizeDelta = size;
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static Text Label(Transform parent, string name, int size, Vector2 position, float width, Color color)
        {
            var text = new GameObject(name, typeof(Text)).GetComponent<Text>();
            text.transform.SetParent(parent, false);
            text.rectTransform.sizeDelta = new Vector2(width, 116);
            text.rectTransform.anchoredPosition = position;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = size;
            text.fontStyle = FontStyle.Bold;
            text.alignment = TextAnchor.MiddleCenter;
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 23;
            text.resizeTextMaxSize = size;
            text.color = color;
            text.raycastTarget = false;
            return text;
        }
    }
}
