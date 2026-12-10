using DragonBones;
using UnityEngine;

namespace BlockBlast
{
                                                                                                                      
    public sealed class MonkeyRocketAnimation : MonoBehaviour
    {
        private const string DataName = "loongbones-web_ske";
        private const string ResourcesPath = "Monkey/loongbones-web";
        private const string AnimationName = "newAnimation";
        private const string ClockObjectName = "DragonBones Object";
                                                                            
                                                                     
                                                                         
                                                                       
        private const float DefaultCellVisualSize = 0.64f;
        private bool configured;
        private UnityArmatureComponent armatureComponent;
        private float visualScale = 0.16f;
        private float cellVisualSize = DefaultCellVisualSize;

        public bool Configure(float configuredScale = 0.16f, float configuredCellSize = DefaultCellVisualSize)
        {
            if (configured && armatureComponent != null) return true;

            visualScale = Mathf.Max(0.01f, configuredScale);
            cellVisualSize = Mathf.Max(0.1f, configuredCellSize);

            EnsureAnimationClock();

                                                                            
                                                                           
                                                                               
                                                                                
                                                                   
            if (UnityFactory.factory.GetDragonBonesData(DataName) == null ||
                UnityFactory.factory.GetArmatureData("armature1", DataName) == null)
            {
                if (UnityFactory.factory.GetDragonBonesData(DataName) != null)
                    UnityFactory.factory.RemoveDragonBonesData(DataName);
                UnityFactory.factory.LoadDragonBonesData(ResourcesPath + "_ske", DataName);
            }

            var atlasData = UnityFactory.factory.GetTextureAtlasData(DataName);
            bool atlasReady = atlasData != null && atlasData.Count > 0 &&
                atlasData[0] is UnityTextureAtlasData unityAtlas &&
                unityAtlas.texture != null && unityAtlas.texture.mainTexture != null;
            if (!atlasReady)
            {
                if (atlasData != null)
                    UnityFactory.factory.RemoveTextureAtlasData(DataName);
                UnityFactory.factory.LoadTextureAtlasData(ResourcesPath + "_tex", DataName);
            }

            atlasData = UnityFactory.factory.GetTextureAtlasData(DataName);
            atlasReady = atlasData != null && atlasData.Count > 0 &&
                atlasData[0] is UnityTextureAtlasData readyAtlas &&
                readyAtlas.texture != null && readyAtlas.texture.mainTexture != null;
            if (UnityFactory.factory.GetDragonBonesData(DataName) == null ||
                UnityFactory.factory.GetArmatureData("armature1", DataName) == null || !atlasReady)
            {
                Debug.LogError($"Unable to load monkey DragonBones resources at '{ResourcesPath}'.");
                return false;
            }

            armatureComponent = UnityFactory.factory.BuildArmatureComponent(
                "armature1", DataName, null, DataName, gameObject);
            if (armatureComponent == null)
            {
                Debug.LogError("Unable to build the monkey DragonBones armature.");
                return false;
            }

                                                                               
                                                                          
            transform.localPosition = Vector3.zero;
            transform.localScale = Vector3.one * visualScale;
            armatureComponent.sortingOrder = 5;
            if (armatureComponent.animation == null)
            {
                Debug.LogError("Monkey armature has no animation player.");
                return false;
            }

            DragonBones.AnimationState state = armatureComponent.animation.Play(AnimationName, 0);
            if (state == null)
            {
                Debug.LogError($"Unable to play monkey animation '{AnimationName}'.");
                return false;
            }

                                                                               
                                       
            armatureComponent.armature.AdvanceTime(0f);
            FitVisualInsideCell();
            configured = true;
            return true;
        }

        private void FitVisualInsideCell()
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
            if (!TryGetRendererBounds(renderers, out Bounds bounds)) return;

                                                                             
                                                                             
                                                                               
            float widestSide = Mathf.Max(bounds.size.x, bounds.size.y);
            if (widestSide > cellVisualSize)
                transform.localScale *= cellVisualSize / widestSide;

            if (!TryGetRendererBounds(renderers, out bounds) || transform.parent == null) return;
            Vector3 offsetFromTileCentre = transform.parent.InverseTransformPoint(bounds.center);
            transform.localPosition -= new Vector3(offsetFromTileCentre.x, offsetFromTileCentre.y, 0f);
        }

        private static bool TryGetRendererBounds(Renderer[] renderers, out Bounds bounds)
        {
            bounds = new Bounds();
            bool foundVisibleRenderer = false;
            foreach (Renderer renderer in renderers)
            {
                if (renderer == null || !renderer.enabled) continue;

                if (!foundVisibleRenderer)
                {
                    bounds = renderer.bounds;
                    foundVisibleRenderer = true;
                }
                else
                {
                    bounds.Encapsulate(renderer.bounds);
                }
            }

            return foundVisibleRenderer;
        }

        private void Update()
        {
            if (!configured || armatureComponent == null || armatureComponent.animation == null) return;

                                                                            
                                                                          
            if (!armatureComponent.animation.isPlaying)
                armatureComponent.animation.Play(AnimationName, 0);
        }

        private static void EnsureAnimationClock()
        {
            GameObject clockObject = GameObject.Find(ClockObjectName);
            if (clockObject == null)
            {
                clockObject = new GameObject(ClockObjectName);
                DontDestroyOnLoad(clockObject);
            }

            if (clockObject.GetComponent<ClockHandler>() == null)
                clockObject.AddComponent<ClockHandler>();
        }
    }
}
