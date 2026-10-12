using UnityEngine;

public enum RocketState { Idle, Ignited, Launched }

public class Rocket : MonoBehaviour
{
    private Block blockData;
    public RocketState currentState = RocketState.Idle;

    [SerializeField] private int ignitedY = -1; // Tọa độ Y lúc chạm vạch đỏ

    void Awake()
    {
        blockData = GetComponent<Block>();
    }

    // Gọi hàm này mỗi khi bàn cờ dừng rơi (Cascade kết thúc)
    public void CheckRocketLogic(int ignitionLineY)
    {
        // Bước 1: Kiểm tra châm ngòi
        if (currentState == RocketState.Idle && blockData.y <= ignitionLineY)
        {
            currentState = RocketState.Ignited;
            ignitedY = blockData.y;
            Debug.Log($"Pháo ở cột {blockData.x} đã được châm ngòi!");
            return;
        }

        // Bước 2: Kiểm tra cất cánh (Rơi thêm ít nhất 1 block so với lúc châm ngòi)
        if (currentState == RocketState.Ignited && blockData.y <= ignitedY - 1)
        {
            currentState = RocketState.Launched;
            LaunchRocket();
        }
    }

    private void LaunchRocket()
    {
        Debug.Log($"Pháo cột {blockData.x} CẤT CÁNH!");
        // Chèn hiệu ứng Particle, Sound và hàm cộng điểm tại đây
        Destroy(gameObject, 0.5f); // Hủy object sau khi phóng
    }
}