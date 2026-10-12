using System.Collections;
using UnityEngine;

namespace BlockBlast
{
    /// <summary>
    /// RocketBooster: Vật phẩm đặc biệt (item/skill) của người chơi.
    /// Khác với Rocket Block (mục tiêu màn chơi), đây là vũ khí người chơi chủ động dùng.
    /// Tác dụng: Phá hủy toàn bộ 1 cột ngẫu nhiên và kích hoạt Cascade sau đó.
    /// 
    /// Cách dùng trong Unity: Gắn script này vào GameObject tên lửa trong scene,
    /// hoặc gọi TriggerBoosterOnColumn(col) từ UIManager khi người chơi nhấn nút booster.
    /// </summary>
    public class RocketBooster : MonoBehaviour
    {
        [SerializeField] private float launchSpeed = 18f;
        [SerializeField] private TrailRenderer trailRenderer;

        // ═══════════════════════════════════════════════════════════════
        // API công khai: Kích hoạt Booster vào cột chỉ định
        // ═══════════════════════════════════════════════════════════════

        /// <summary>
        /// Gọi từ UIManager. Tạo hiệu ứng tên lửa bay từ dưới lên,
        /// sau đó xóa toàn bộ cột targetColumn trên lưới.
        /// </summary>
        public void TriggerBoosterOnColumn(int targetColumn)
        {
            StartCoroutine(BoosterSequence(targetColumn));
        }

        private IEnumerator BoosterSequence(int col)
        {
            // Lấy vị trí đáy cột
            if (GridManager.Instance == null) yield break;

            Vector3 startPos = GridManager.Instance.GetWorldPos(col, -2); // Xuất phát từ dưới màn
            Vector3 endPos   = GridManager.Instance.GetWorldPos(col, GridManager.Instance.height + 2);

            transform.position = startPos;
            gameObject.SetActive(true);

            // Bay từ dưới lên trên
            float elapsed  = 0f;
            float duration = 0.4f;

            while (elapsed < duration)
            {
                transform.position = Vector3.Lerp(startPos, endPos, elapsed / duration);
                elapsed += Time.deltaTime;
                yield return null;
            }

            // Kích hoạt xóa cột
            GridManager.Instance.ClearColumn(col);
            Destroy(gameObject);
        }
    }
}
