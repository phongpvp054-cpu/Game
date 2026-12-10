using System.Collections;
using UnityEngine;
using UnityEngine.Serialization;

namespace BlockBlast
{
                 
                                            
                                                                                 
                                                                
                                                               
                  
    [RequireComponent(typeof(Collider2D))]
    public class Block : MonoBehaviour
    {
                                                                          
        public int gridX { get; private set; }
        public int gridY { get; private set; }
        public BlockColor colorType { get; private set; }
        public AmmoType ammoType { get; private set; }
        public SpecialBlockType specialType { get; private set; }

                                                                          
        public RocketState rocketState { get; private set; } = RocketState.Idle;
        public int ignitedOnMoveId { get; private set; } = -1;
        public int ignitedAtY { get; private set; } = -1;                             

                                                                           
        [SerializeField] private SpriteRenderer spriteRenderer;
        [Header("Monkey Visual")]
        [Tooltip("Tỷ lệ gốc của con khỉ Rocket. Chỉnh trực tiếp trên Block/Square trong Inspector.")]
        [SerializeField, Range(0.05f, 0.5f)] private float monkeyVisualScale = 0.16f;
        [Tooltip("Kích thước tối đa của con khỉ trong một ô.")]
        [SerializeField, Range(0.1f, 1f)] private float monkeyCellVisualSize = 0.64f;
        [SerializeField] private float moveSpeed = 14f;
        [Tooltip("Kích thước tối đa của hình hoa quả trong ô (world units).")]
        [SerializeField, Range(0.1f, 1f)] private float normalBlockScale = 0.84f;
        [Tooltip("Kích thước ô vuông nền phía sau hoa quả (world units).")]
        [FormerlySerializedAs("borderScale")]
        [SerializeField, Range(0.1f, 1f)] private float blockBackgroundScale = 0.68f;
        [Tooltip("Kích thước hiển thị world-space của nền ô; chỉnh trực tiếp trong Inspector, tách khỏi collider để chỉ thay đổi visual.")]
        [SerializeField, Range(0.1f, 1.5f)] private float blockBackgroundVisualScale = 0.84f;
        [Header("Block Background")]
        [SerializeField] private Color blockBackgroundColor = new Color(1f, 0.91f, 0.72f, 1f);
        [Tooltip("-1 makes the background darker; +1 makes it lighter.")]
        [SerializeField, Range(-1f, 1f)] private float blockBackgroundBrightness = 0f;
        [SerializeField, Range(0f, 1f)] private float blockBackgroundOpacity = 1f;
        [SerializeField] private GameObject igniteVFX;                             
        [SerializeField] private GameObject launchVFX;                          

                                                                           
        private Vector2 swipeDragStart;
        private bool isDragging = false;
        private const float SWIPE_MIN_DISTANCE = 15f;                           

                                                                           
        private Vector3 targetPosition;
                                                                        
                                                                              
                                                
        private Vector3 visualRootScale = Vector3.one;
        private bool isMoving = false;
        private Coroutine moveCoroutine;
        private SpriteRenderer backgroundRenderer;
        private SpriteRenderer fruitRenderer;
        private SpriteRenderer specialRenderer;
        private static Sprite fallbackSprite;
        private static Sprite fallbackRocketSprite;
        private static Sprite plainBlockBackgroundSprite;

                                                                          
                         
                                                                          
        public void Initialize(int x, int y, BlockColor color, Sprite sprite, Color tint, AmmoType ammo = AmmoType.ArmorPiercing)
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            visualRootScale = Vector3.one;
            gridX = x;
            gridY = y;
            colorType = color;
            SetSpecialBlock(SpecialBlockType.None, null);
            ammoType = ammo;
            rocketState = RocketState.Idle;
            ignitedOnMoveId = -1;
            ignitedAtY = -1;

            if (spriteRenderer != null)
            {
                spriteRenderer.sortingOrder = color == BlockColor.Rocket ? 5 : 0;
                if (color == BlockColor.Rocket)
                {
                                                                                
                                                                              
                    if (fruitRenderer != null) fruitRenderer.enabled = false;
                    spriteRenderer.enabled = false;
                    MonkeyRocketAnimation monkey = GetComponentInChildren<MonkeyRocketAnimation>();
                    if (monkey == null) monkey = new GameObject("Monkey Rocket Visual").AddComponent<MonkeyRocketAnimation>();
                    monkey.transform.SetParent(transform, false);
                    bool monkeyVisible = monkey.Configure(monkeyVisualScale, monkeyCellVisualSize);
                    spriteRenderer.color = Color.white;
                    transform.localScale = Vector3.one;
                    SetColliderSize(blockBackgroundScale);
                    SetBackgroundVisible(false);
                    if (!monkeyVisible)
                    {
                        spriteRenderer.enabled = true;
                        spriteRenderer.sprite = GetFallbackRocketSprite();
                        spriteRenderer.sortingOrder = 7;
                    }
                }
                else
                {
                                                                           
                                                                           
                                                                
                    spriteRenderer.enabled = false;
                    SpriteRenderer fruit = GetFruitRenderer();
                    if (sprite != null)
                    {
                        fruit.sprite = sprite;
                        fruit.color = Color.white;
                    }
                    else
                    {
                        fruit.sprite = GetFallbackSprite();
                        fruit.color = tint;
                    }
                    fruit.transform.localScale = Vector3.one * GetFruitScale(fruit.sprite);
                    transform.localScale = Vector3.one;
                    SetColliderSize(blockBackgroundScale);
                    SetBackgroundVisible(true);
                }
            }
            targetPosition = transform.position;
        }

                     
                                                                              
                                                                           
                      
        public void InitializeSceneMetadata(int x, int y, BlockColor color, AmmoType ammo = AmmoType.ArmorPiercing)
        {
            if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
            gridX = x;
            gridY = y;
            colorType = color;
            SetSpecialBlock(SpecialBlockType.None, null);
            ammoType = ammo;
            rocketState = RocketState.Idle;
            ignitedOnMoveId = -1;
            ignitedAtY = -1;
                                                                             
                                                                            
                                                          
            if (color != BlockColor.Rocket && spriteRenderer != null && spriteRenderer.sprite != null)
            {
                Sprite sceneSprite = spriteRenderer.sprite;
                SpriteRenderer fruit = GetFruitRenderer();
                fruit.sprite = sceneSprite;
                fruit.color = Color.white;
                fruit.transform.localScale = Vector3.one * GetFruitScale(sceneSprite);
                spriteRenderer.enabled = false;
                transform.localScale = Vector3.one;
            }
            if (color != BlockColor.Rocket)
            {
                SetColliderSize(blockBackgroundScale);
                SetBackgroundVisible(true);
            }
            visualRootScale = transform.localScale;
            targetPosition = transform.position;
        }

        private SpriteRenderer GetFruitRenderer()
        {
            if (fruitRenderer != null) return fruitRenderer;

            Transform existing = transform.Find("Fruit Visual");
            if (existing == null)
            {
                GameObject fruit = new GameObject("Fruit Visual");
                fruit.transform.SetParent(transform, false);
                existing = fruit.transform;
            }

            fruitRenderer = existing.GetComponent<SpriteRenderer>();
            if (fruitRenderer == null) fruitRenderer = existing.gameObject.AddComponent<SpriteRenderer>();
            fruitRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
            fruitRenderer.sortingOrder = spriteRenderer.sortingOrder + 1;
            return fruitRenderer;
        }

        private float GetFruitScale(Sprite fruit)
        {
            if (fruit == null) return normalBlockScale;
            float spriteSize = Mathf.Max(fruit.bounds.size.x, fruit.bounds.size.y);
            return spriteSize > 0f ? normalBlockScale / spriteSize : normalBlockScale;
        }

        public void SetSpecialBlock(SpecialBlockType type, SpecialBlockAppearance appearance)
        {
            specialType = type;
            if (type == SpecialBlockType.None || appearance == null || appearance.sprite == null)
            {
                if (specialRenderer != null) specialRenderer.enabled = false;
                if (type == SpecialBlockType.None && fruitRenderer != null) fruitRenderer.enabled = true;
                return;
            }

            if (specialRenderer == null)
            {
                Transform existing = transform.Find("Special Block Visual");
                GameObject visual = existing != null ? existing.gameObject : new GameObject("Special Block Visual");
                if (existing == null) visual.transform.SetParent(transform, false);
                specialRenderer = visual.GetComponent<SpriteRenderer>();
                if (specialRenderer == null) specialRenderer = visual.AddComponent<SpriteRenderer>();
            }

            if (fruitRenderer == null && spriteRenderer != null)
                fruitRenderer = GetFruitRenderer();
            if (appearance.replaceFruitSprite && fruitRenderer != null)
                fruitRenderer.enabled = false;
            else if (fruitRenderer != null)
                fruitRenderer.enabled = true;

            specialRenderer.enabled = true;
            specialRenderer.sprite = appearance.sprite;
            specialRenderer.color = appearance.tint;
            specialRenderer.sortingLayerID = spriteRenderer != null ? spriteRenderer.sortingLayerID : 0;
            specialRenderer.sortingOrder = appearance.sortingOrder;
            specialRenderer.transform.localPosition = new Vector3(appearance.localOffset.x, appearance.localOffset.y, -0.01f);
            specialRenderer.transform.localRotation = Quaternion.Euler(0f, 0f, appearance.rotation);
            // The generated special sprites are much larger than a board cell in world units.
            // Match their visible size to a normal fruit first; Inspector scale remains a multiplier.
            specialRenderer.transform.localScale = Vector3.one *
                (GetFruitScale(appearance.sprite) * Mathf.Max(0.1f, appearance.scale));
        }

                     
                                                                               
                                                                              
                      
        public float GetVisualScaleForSprite(Sprite sprite)
        {
            return GetFruitScale(sprite);
        }

        private void SetColliderSize(float size)
        {
            BoxCollider2D boxCollider = GetComponent<BoxCollider2D>();
            if (boxCollider != null)
                boxCollider.size = Vector2.one * size;
        }

        private static Sprite GetFallbackSprite()
        {
            if (fallbackSprite != null) return fallbackSprite;

            Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            fallbackSprite = Sprite.Create(texture, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            return fallbackSprite;
        }

                     
                                                                          
                                                                                     
                      
        private void SetBackgroundVisible(bool visible)
        {
            if (backgroundRenderer == null)
            {
                                                                               
                                                                              
                Transform existing = transform.Find("Block Background") ?? transform.Find("Block Border");
                if (existing != null)
                {
                    backgroundRenderer = existing.GetComponent<SpriteRenderer>();
                    existing.name = "Block Background";
                }
                else if (!visible)
                {
                    return;
                }
                else
                {
                    GameObject background = new GameObject("Block Background");
                    background.transform.SetParent(transform, false);
                    backgroundRenderer = background.AddComponent<SpriteRenderer>();
                }
            }

            backgroundRenderer.enabled = visible;
            if (!visible) return;

            backgroundRenderer.sprite = GetPlainBlockBackgroundSprite();
            backgroundRenderer.color = GetBackgroundColor();
            backgroundRenderer.sortingLayerID = spriteRenderer.sortingLayerID;
            backgroundRenderer.sortingOrder = spriteRenderer.sortingOrder - 1;
                                                                              
                                                                              
                                                                        
            Vector3 lossyScale = transform.lossyScale;
            float parentScaleX = Mathf.Max(0.0001f, Mathf.Abs(lossyScale.x));
            float parentScaleY = Mathf.Max(0.0001f, Mathf.Abs(lossyScale.y));
            backgroundRenderer.transform.localScale = new Vector3(
                blockBackgroundVisualScale / parentScaleX,
                blockBackgroundVisualScale / parentScaleY,
                1f);
        }

        private Color GetBackgroundColor()
        {
            Color target = blockBackgroundBrightness >= 0f ? Color.white : Color.black;
            Color adjusted = Color.Lerp(blockBackgroundColor, target, Mathf.Abs(blockBackgroundBrightness));
            adjusted.a = blockBackgroundColor.a * blockBackgroundOpacity;
            return adjusted;
        }

        private static Sprite GetPlainBlockBackgroundSprite()
        {
            if (plainBlockBackgroundSprite != null) return plainBlockBackgroundSprite;

            const int size = 64;
            const int cornerRadius = 9;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            Color transparent = new Color(1f, 1f, 1f, 0f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int nearestX = Mathf.Clamp(x, cornerRadius, size - 1 - cornerRadius);
                    int nearestY = Mathf.Clamp(y, cornerRadius, size - 1 - cornerRadius);
                    int dx = x - nearestX;
                    int dy = y - nearestY;
                    pixels[y * size + x] = dx * dx + dy * dy <= cornerRadius * cornerRadius
                        ? Color.white
                        : transparent;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply();
            plainBlockBackgroundSprite = Sprite.Create(
                texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return plainBlockBackgroundSprite;
        }

        private static Sprite GetFallbackRocketSprite()
        {
            if (fallbackRocketSprite != null) return fallbackRocketSprite;

            const int size = 32;
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color clear = new Color(1f, 1f, 1f, 0f);
            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = clear;

                                                                                
            PaintCircle(pixels, size, 16, 16, 15, new Color(0.07f, 0.13f, 0.25f));
            PaintCircle(pixels, size, 16, 16, 13, new Color(0.12f, 0.22f, 0.4f));

            Color body = new Color(0.96f, 0.98f, 1f);
            Color outline = new Color(0.22f, 0.3f, 0.45f);
            FillRocketPixels(pixels, size, 11, 8, 20, 22, body);
            FillRocketPixels(pixels, size, 13, 23, 18, 25, body);
            FillRocketPixels(pixels, size, 8, 9, 10, 15, outline);
            FillRocketPixels(pixels, size, 21, 9, 23, 15, outline);
            FillRocketPixels(pixels, size, 12, 5, 15, 8, new Color(1f, 0.43f, 0.08f));
            FillRocketPixels(pixels, size, 16, 5, 19, 8, new Color(1f, 0.76f, 0.16f));
            PaintCircle(pixels, size, 16, 18, 3, new Color(0.2f, 0.75f, 1f));

            texture.SetPixels(pixels);
            texture.Apply();
            fallbackRocketSprite = Sprite.Create(
                texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
            return fallbackRocketSprite;
        }

        private static void FillRocketPixels(Color[] pixels, int size, int minX, int minY, int maxX, int maxY, Color color)
        {
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                    pixels[y * size + x] = color;
        }

        private static void PaintCircle(Color[] pixels, int size, int centerX, int centerY, int radius, Color color)
        {
            int radiusSquared = radius * radius;
            for (int y = centerY - radius; y <= centerY + radius; y++)
                for (int x = centerX - radius; x <= centerX + radius; x++)
                    if (x >= 0 && x < size && y >= 0 && y < size &&
                        (x - centerX) * (x - centerX) + (y - centerY) * (y - centerY) <= radiusSquared)
                        pixels[y * size + x] = color;
        }

                                                                          
                                                              
                                                                          
        public void SetGridPosition(int newX, int newY, Vector3 worldPos)
        {
            gridX = newX;
            gridY = newY;
            targetPosition = worldPos;

            if (moveCoroutine != null) StopCoroutine(moveCoroutine);
            moveCoroutine = StartCoroutine(AnimateMoveToTarget());
        }

        private IEnumerator AnimateMoveToTarget()
        {
            isMoving = true;
            transform.localScale = visualRootScale;
            Vector3 movement = targetPosition - transform.position;
            bool verticalMove = Mathf.Abs(movement.y) >= Mathf.Abs(movement.x);
            while (Vector3.Distance(transform.position, targetPosition) > 0.01f)
            {
                transform.position = Vector3.Lerp(transform.position, targetPosition, Time.deltaTime * moveSpeed);
                float stretch = Mathf.Clamp01(Vector3.Distance(transform.position, targetPosition) * 0.16f);
                Vector3 animationScale = verticalMove
                    ? new Vector3(1f - stretch * 0.05f, 1f + stretch * 0.08f, 1f)
                    : new Vector3(1f + stretch * 0.08f, 1f - stretch * 0.05f, 1f);
                transform.localScale = Vector3.Scale(visualRootScale, animationScale);
                yield return null;
            }
            transform.position = targetPosition;
            float landingElapsed = 0f;
            const float landingDuration = 0.11f;
            while (landingElapsed < landingDuration)
            {
                float normalized = landingElapsed / landingDuration;
                float bounce = Mathf.Sin(normalized * Mathf.PI) * 0.08f;
                transform.localScale = Vector3.Scale(
                    visualRootScale,
                    new Vector3(1f + bounce, 1f - bounce * 0.65f, 1f));
                landingElapsed += Time.deltaTime;
                yield return null;
            }
            transform.localScale = visualRootScale;
            isMoving = false;
        }

        public bool IsMoving() => isMoving;

                                                                          
                               
                                                                          

                     
                                                                      
                      
        public void SetIgnited(int moveId)
        {
            if (rocketState != RocketState.Idle) return;
            rocketState = RocketState.Ignited;
            ignitedOnMoveId = moveId;
            ignitedAtY = gridY;

                                         
            if (igniteVFX != null) igniteVFX.SetActive(true);
            GameAudio.Instance?.PlayRocketIgnition();
            GameFeelVFX.Instance?.PlayRocketIgnite(transform.position);
        }

                     
                                                                           
                                                     
                      
        public bool CanLaunchFromMove(int moveId, bool swipeWasBelowIgnitionLine)
        {
            return rocketState == RocketState.Ignited
                && moveId > ignitedOnMoveId
                && swipeWasBelowIgnitionLine;
        }

        public Coroutine TriggerLaunch()
        {
            if (rocketState != RocketState.Ignited) return null;
            rocketState = RocketState.Launched;
            GameAudio.Instance?.StopMonkeyOnLineLoop(this);
            return StartCoroutine(LaunchSequence());
        }

        private IEnumerator LaunchSequence()
        {
            if (launchVFX != null) launchVFX.SetActive(true);
            if (igniteVFX != null) igniteVFX.SetActive(false);
            GameAudio.Instance?.PlayRocketLaunch();
            GameFeelVFX.Instance?.PlayRocketLaunch(transform.position);

                                                
            var col = GetComponent<Collider2D>();
            if (col != null) col.enabled = false;

                                             
            float elapsed = 0f;
            float duration = 0.55f;
            Vector3 startPos = transform.position;
            Vector3 endPos = startPos + Vector3.up * 12f;
            float trailTimer = 0f;

            while (elapsed < duration)
            {
                float t = elapsed / duration;
                                        
                transform.position = Vector3.Lerp(startPos, endPos, t * t);
                trailTimer -= Time.deltaTime;
                if (trailTimer <= 0f)
                {
                    trailTimer = 0.035f;
                    GameFeelVFX.Instance?.PlayRocketTrail(transform.position);
                }
                elapsed += Time.deltaTime;
                yield return null;
            }

            Destroy(gameObject);
        }

                                                                          
                               
                                                                          
        public void DestroyBlock(GameObject fxPrefab = null)
        {
            if (fxPrefab != null)
                Instantiate(fxPrefab, transform.position, Quaternion.identity);
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            GameAudio.Instance?.StopMonkeyOnLineLoop(this);
        }

                                                                          
                                                                     
                                                                          
        private void OnMouseDown()
        {
            if (GridManager.Instance != null && GridManager.Instance.IsProcessing()) return;
            if (GameManager.Instance != null && GameManager.Instance.IsPaused) return;
            GameAudio.Instance?.PlayFruitSelect();
            isDragging = true;
            swipeDragStart = GetInputPosition();
        }

        private void OnMouseUp()
        {
            if (!isDragging) return;
            isDragging = false;

            if (GridManager.Instance == null || GridManager.Instance.IsProcessing()) return;

                                                                       
            if (GridManager.Instance.TryUseSelectedBooster(gridX, gridY)) return;

            Vector2 dragEnd = GetInputPosition();
            Vector2 delta = dragEnd - swipeDragStart;

            if (delta.magnitude < SWIPE_MIN_DISTANCE) return;                    

                                                                     
            Vector2Int direction;
            if (Mathf.Abs(delta.x) >= Mathf.Abs(delta.y))
                direction = delta.x > 0 ? Vector2Int.right : Vector2Int.left;
            else
                direction = delta.y > 0 ? Vector2Int.up : Vector2Int.down;

                                                
            GridManager.Instance.TrySwapBlocks(gridX, gridY, direction);
        }

        private Vector2 GetInputPosition()
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            return Input.mousePosition;
#else
            if (Input.touchCount > 0) return Input.GetTouch(0).position;
            return Input.mousePosition;
#endif
        }
    }
}
