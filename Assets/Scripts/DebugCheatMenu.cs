using UnityEngine;

namespace BlockBlast
{
    /// <summary>Runtime controls for level and outcome testing.</summary>
    public sealed class DebugCheatMenu : MonoBehaviour
    {
        private bool isOpen;
        private string levelInput = "1";
        private Rect windowRect;
        private float uiScale = 1f;
        private float windowWidth;

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F1))
                isOpen = !isOpen;

            GameManager manager = GameManager.Instance;
            if (manager != null && !isOpen)
                levelInput = manager.CurrentRound.ToString();
        }

        private void OnGUI()
        {
            GameManager manager = GameManager.Instance;
            if (manager == null || manager.IsAtMainMenu) return;

            uiScale = Mathf.Clamp(Mathf.Min(Screen.width / 420f, Screen.height / 700f), 0.9f, 2.5f);
            windowWidth = Screen.width * 0.9f;
            GUI.skin.label.fontSize = Mathf.RoundToInt(18f * uiScale);
            GUI.skin.button.fontSize = Mathf.RoundToInt(18f * uiScale);
            GUI.skin.textField.fontSize = Mathf.RoundToInt(18f * uiScale);
            GUI.skin.window.fontSize = Mathf.RoundToInt(22f * uiScale);

            if (!isOpen)
            {
                GUI.backgroundColor = new Color(1f, 0.32f, 0.12f, 1f);
                PortraitGameHUD hud = UIManager.Instance != null ? UIManager.Instance.GetComponentInChildren<PortraitGameHUD>() : null;
                float buttonY = hud != null ? Screen.height - hud.ScreenBottom + 8f : 12f;
                if (GUI.Button(new Rect(12f, buttonY, 132f * uiScale, 58f * uiScale), "CHEAT"))
                {
                    levelInput = manager.CurrentRound.ToString();
                    isOpen = true;
                }
                GUI.backgroundColor = Color.white;
                return;
            }

            float windowHeight = Mathf.Min(Screen.height * 0.82f, 560f * uiScale);
            windowRect = new Rect((Screen.width - windowWidth) * 0.5f,
                (Screen.height - windowHeight) * 0.5f, windowWidth, windowHeight);
            windowRect = GUI.Window(GetInstanceID(), windowRect, DrawWindow, "CHEAT MENU (F1)");
        }

        private void DrawWindow(int windowId)
        {
            GameManager manager = GameManager.Instance;
            if (manager == null) return;

            GUILayout.Label($"Đang chơi: màn {manager.CurrentRound}/{manager.TotalLevels}");
            GUILayout.Space(10f * uiScale);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Chọn màn:", GUILayout.Width(110f * uiScale));
            levelInput = GUILayout.TextField(levelInput, GUILayout.Width(100f * uiScale), GUILayout.Height(42f * uiScale));
            if (GUILayout.Button("−", GUILayout.Width(52f * uiScale), GUILayout.Height(42f * uiScale)))
                SetLevelInput(ParseLevel() - 1, manager.TotalLevels);
            if (GUILayout.Button("+", GUILayout.Width(52f * uiScale), GUILayout.Height(42f * uiScale)))
                SetLevelInput(ParseLevel() + 1, manager.TotalLevels);
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Chơi màn này", GUILayout.Height(54f * uiScale)))
                StartSelectedLevel(manager);
            if (GUILayout.Button("Màn ngẫu nhiên", GUILayout.Height(54f * uiScale)))
            {
                int randomLevel = Random.Range(1, manager.TotalLevels + 1);
                levelInput = randomLevel.ToString();
                manager.StartLevel(randomLevel);
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(18f * uiScale);
            GUILayout.Label("Kết thúc màn hiện tại:");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Ép WIN", GUILayout.Height(58f * uiScale)))
            {
                manager.DebugForceWin();
                isOpen = false;
            }
            if (GUILayout.Button("Ép LOSE", GUILayout.Height(58f * uiScale)))
            {
                manager.DebugForceLose();
                isOpen = false;
            }
            GUILayout.EndHorizontal();

            GUILayout.FlexibleSpace();
            GUILayout.BeginHorizontal();
            GUILayout.Label("Phím tắt: F1");
            if (GUILayout.Button("Đóng", GUILayout.Width(82f * uiScale), GUILayout.Height(44f * uiScale)))
                isOpen = false;
            GUILayout.EndHorizontal();
            GUI.DragWindow(new Rect(0f, 0f, windowWidth, 36f * uiScale));
        }

        private void StartSelectedLevel(GameManager manager)
        {
            int level = ParseLevel();
            if (level < 1 || level > manager.TotalLevels)
            {
                levelInput = Mathf.Clamp(level, 1, manager.TotalLevels).ToString();
                return;
            }

            manager.StartLevel(level);
            isOpen = false;
        }

        private int ParseLevel()
        {
            return int.TryParse(levelInput, out int level) ? level : 1;
        }

        private void SetLevelInput(int level, int totalLevels)
        {
            levelInput = Mathf.Clamp(level, 1, totalLevels).ToString();
        }
    }
}
