using UnityEngine;

namespace BlockBlast
{
                 
                                                                              
                                                                           
                  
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
