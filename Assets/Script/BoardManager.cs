using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class BoardManager : MonoBehaviour
{
    public int width = 4;
    public int height = 8;
    public int ignitionLineY = 3;
    public int currentMoves = 13;
    public Text moveTextUI;

    public GameObject[] blockPrefabs; // Mảng chứa Prefab (Phần tử cuối cùng là Pháo)
    public Block[,] allBlocks;

    private bool isInputLocked = false;
    private Vector2 firstTouchPos;
    private Vector2 finalTouchPos;
    private float swipeResist = 0.5f; // Độ nhạy của thao tác vuốt

    void Start()
    {
        allBlocks = new Block[width, height];
        SetUpBoard();
        UpdateUI();
    }

    void SetUpBoard()
    {
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                // Spawn Pháo ở hàng trên cùng, còn lại là khối màu ngẫu nhiên
                int typeIndex = (y == height - 1) ? blockPrefabs.Length - 1 : Random.Range(0, blockPrefabs.Length - 1);

                GameObject go = Instantiate(blockPrefabs[typeIndex], new Vector2(x, y), Quaternion.identity);
                go.transform.parent = this.transform;
                go.name = $"Block {x}, {y}";

                Block block = go.GetComponent<Block>();
                block.x = x;
                block.y = y;
                block.colorType = (typeIndex == blockPrefabs.Length - 1) ? -1 : typeIndex;
                allBlocks[x, y] = block;
            }
        }
    }

    void Update()
    {
        if (isInputLocked || currentMoves <= 0) return;

        // Xử lý Input Vuốt (Tương thích cả PC lẫn Mobile)
        if (Input.GetMouseButtonDown(0))
        {
            firstTouchPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
        }
        else if (Input.GetMouseButtonUp(0))
        {
            finalTouchPos = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            CalculateSwipe();
        }
    }

    void CalculateSwipe()
    {
        // Tính toán khoảng cách vuốt có đủ lớn không
        if (Mathf.Abs(finalTouchPos.x - firstTouchPos.x) > swipeResist || Mathf.Abs(finalTouchPos.y - firstTouchPos.y) > swipeResist)
        {
            float angle = Mathf.Atan2(finalTouchPos.y - firstTouchPos.y, finalTouchPos.x - firstTouchPos.x) * 180 / Mathf.PI;

            // Ép tọa độ click về chuẩn Grid (int)
            int startX = Mathf.RoundToInt(firstTouchPos.x);
            int startY = Mathf.RoundToInt(firstTouchPos.y);

            if (startX >= 0 && startX < width && startY >= 0 && startY < height)
            {
                DetermineDirection(startX, startY, angle);
            }
        }
    }

    void DetermineDirection(int x, int y, float angle)
    {
        int targetX = x;
        int targetY = y;

        if (angle > -45 && angle <= 45) targetX++;         // Vuốt Phải
        else if (angle > 45 && angle <= 135) targetY++;    // Vuốt Lên
        else if (angle > -135 && angle <= -45) targetY--;  // Vuốt Xuống
        else targetX--;                                    // Vuốt Trái

        // Chặn vuốt ra ngoài viền bàn cờ
        if (targetX >= 0 && targetX < width && targetY >= 0 && targetY < height)
        {
            StartCoroutine(SwapBlocksLogic(x, y, targetX, targetY));
        }
    }

    IEnumerator SwapBlocksLogic(int x1, int y1, int x2, int y2)
    {
        isInputLocked = true; // Khóa Input ngay lập tức

        Block block1 = allBlocks[x1, y1];
        Block block2 = allBlocks[x2, y2];

        // 1. Hoán đổi dữ liệu trong mảng
        allBlocks[x1, y1] = block2;
        allBlocks[x2, y2] = block1;
        block1.x = x2; block1.y = y2;
        block2.x = x1; block2.y = y1;

        // 2. Chạy Animation di chuyển
        StartCoroutine(block1.MoveToPosition(new Vector2(x2, y2)));
        yield return StartCoroutine(block2.MoveToPosition(new Vector2(x1, y1)));

        // [TẠI ĐÂY SẼ GỌI HÀM CHECK MATCH-3 ĐỂ XÓA KHỐI]
        // Nếu vuốt không tạo ra Match, bạn sẽ gọi lại Coroutine này để đổi 2 khối về chỗ cũ.

        // 3. Trừ Move & Mở khóa Input
        currentMoves--;
        UpdateUI();
        isInputLocked = false;
    }

    void UpdateUI()
    {
        if (moveTextUI != null) moveTextUI.text = $"MOVES: {currentMoves}";
    }
}