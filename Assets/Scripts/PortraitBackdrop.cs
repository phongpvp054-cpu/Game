using UnityEngine;

namespace BlockBlast
{
    /// <summary>
    /// References the scene-authored backdrop. Artists edit sprites, colours,
    /// sorting and transforms on the two SpriteRenderers in the Hierarchy.
    /// </summary>
    public sealed class PortraitBackdrop : MonoBehaviour
    {
        [Header("Scene Visual References")]
        [SerializeField] private SpriteRenderer jungleBackground;
        [SerializeField] private SpriteRenderer backgroundDimmer;

        public void ConfigureSceneVisuals(SpriteRenderer background, SpriteRenderer dimmer)
        {
            jungleBackground = background;
            backgroundDimmer = dimmer;
        }
    }
}
