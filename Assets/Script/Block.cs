using System.Collections;
using UnityEngine;

public class Block : MonoBehaviour
{
    public int x;
    public int y;
    public int colorType;

    public IEnumerator MoveToPosition(Vector2 targetPos, float duration = 0.2f)
    {
        Vector2 startPos = transform.position;
        float elapsed = 0;

        while (elapsed < duration)
        {
            transform.position = Vector2.Lerp(startPos, targetPos, elapsed / duration);
            elapsed += Time.deltaTime;
            yield return null;
        }

        transform.position = targetPos;
    }
}