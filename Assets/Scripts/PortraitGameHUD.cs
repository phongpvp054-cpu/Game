using UnityEngine;

namespace BlockBlast
{
    /// <summary>
    /// Legacy compatibility component. HUD rendering now lives in the serialized
    /// Canvas/UIManager hierarchy, so this type intentionally contains no IMGUI.
    /// Existing scenes containing it remain loadable and can remove it safely.
    /// </summary>
    [AddComponentMenu("")]
    public sealed class PortraitGameHUD : MonoBehaviour { }
}
