using UnityEngine;

namespace BlockBlast
{
    public enum AmmoType { ArmorPiercing, Incendiary, Frost, Recovery, Emp, Acid, Cluster, BlackHole }

    // Màu sắc của block thông thường
    public enum BlockColor
    {
        Yellow = 1,
        Red = 2,
        Purple = 3,
        Silver = 4,
        Blue = 5,
        Green = 6,
        Orange = 7,
        Pink = 8,
        Rocket = 9 // Block Rocket đặc biệt - không thể phá bằng Match thường
    }

    // Trạng thái State Machine của Rocket Block (Cơ chế 2-Step)
    public enum RocketState
    {
        Idle,    // State 1: Đang nằm phía TRÊN Vạch Đỏ, chưa chạm Ignition Line
        Ignited, // State 2: Đã chạm/vượt Vạch Đỏ, đang chờ rơi thêm 1 ô
        Launched // State 3: Đã rơi đủ điều kiện, phóng lên và tính là thu thập thành công
    }

    // Dữ liệu cấu hình cho mỗi loại block (được gán qua Inspector)
    [System.Serializable]
    public class BlockData
    {
        public BlockColor colorType;
        public AmmoType ammoType;
        [Tooltip("Mã dùng cho tool xếp level: Vàng=1, Đỏ=2, Tím=3, Bạc=4, Rocket=9.")]
        public int EditorCode => (int)colorType;
        public Sprite blockSprite;
        public Color glowColor;
        public GameObject destroyFX; // Particle FX khi bị phá hủy
    }
}
