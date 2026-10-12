using System;
using System.Collections.Generic;
using UnityEngine;

namespace BlockBlast
{
    /// <summary>
    /// Lightweight, pooled visual feedback for the whole game. Everything is
    /// generated at runtime so the effects always match the fruit palette and
    /// do not require scene wiring or additional packages.
    /// </summary>
    [DefaultExecutionOrder(-40)]
    public sealed class GameFeelVFX : MonoBehaviour
    {
        private sealed class Particle
        {
            public GameObject gameObject;
            public Transform transform;
            public SpriteRenderer renderer;
            public Vector3 velocity;
            public Color startColor;
            public float age;
            public float lifetime;
            public float startScale;
            public float endScale;
            public float gravity;
            public float drag;
            public float spin;
            public bool active;
        }

        private sealed class FloatingLabel
        {
            public string text;
            public Vector3 worldPosition;
            public Color color;
            public float age;
            public float lifetime;
            public float size;
            public float verticalTravel;
            public bool screenSpace;
        }

        private const int MaxParticles = 160;
        private const int InitialPoolSize = 52;

        public static GameFeelVFX Instance { get; private set; }

        [SerializeField] private GameFeelVFXSettings textSettings;
        private readonly List<Particle> particles = new List<Particle>(MaxParticles);
        private readonly List<FloatingLabel> labels = new List<FloatingLabel>(12);
        private Sprite softSprite;
        private Sprite sparkleSprite;
        private Sprite ringSprite;
        private Texture2D whiteTexture;
        private Camera targetCamera;
        private Vector3 cameraRestPosition;
        private float shakeStrength;
        private float shakeTime;
        private float flashAlpha;
        private Color flashColor = Color.white;
        private float ambientTimer;
        private int lastScore;
        private int lastMoves;
        private int lastRockets;
        private bool stateInitialized;

        private GameFeelVFXSettings TextSettings
        {
            get
            {
                if (textSettings == null)
                    textSettings = Resources.Load<GameFeelVFXSettings>("GameFeelVFXSettings");
                if (textSettings == null)
                    textSettings = ScriptableObject.CreateInstance<GameFeelVFXSettings>();
                return textSettings;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            targetCamera = Camera.main;
            if (targetCamera != null) cameraRestPosition = targetCamera.transform.position;
            CreateRuntimeAssets();
            for (int i = 0; i < InitialPoolSize; i++) CreateParticle();
            Subscribe();
        }

        private void OnEnable() => Subscribe();

        private void OnDisable()
        {
            if (targetCamera != null) targetCamera.transform.position = cameraRestPosition;
            if (GameManager.Instance == null) return;
            GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
            GameManager.Instance.OnWin -= PlayWin;
            GameManager.Instance.OnLose -= PlayLose;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (targetCamera != null) targetCamera.transform.position = cameraRestPosition;
            if (whiteTexture != null) Destroy(whiteTexture);
            if (softSprite != null) Destroy(softSprite.texture);
            if (sparkleSprite != null) Destroy(sparkleSprite.texture);
            if (ringSprite != null) Destroy(ringSprite.texture);
        }

        private void Subscribe()
        {
            if (GameManager.Instance == null) return;
            GameManager.Instance.OnGameStateChanged -= HandleGameStateChanged;
            GameManager.Instance.OnWin -= PlayWin;
            GameManager.Instance.OnLose -= PlayLose;
            GameManager.Instance.OnGameStateChanged += HandleGameStateChanged;
            GameManager.Instance.OnWin += PlayWin;
            GameManager.Instance.OnLose += PlayLose;
        }

        private void Update()
        {
            float delta = Time.unscaledDeltaTime;
            UpdateParticles(delta);
            UpdateLabels(delta);
            flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, delta * 2.8f);
            ambientTimer -= delta;
            if (ambientTimer <= 0f)
            {
                ambientTimer = UnityEngine.Random.Range(0.16f, 0.32f);
                EmitAmbientMote();
            }
        }

        private void LateUpdate()
        {
            if (targetCamera == null)
            {
                targetCamera = Camera.main;
                if (targetCamera != null) cameraRestPosition = targetCamera.transform.position;
            }
            if (targetCamera == null) return;

            if (shakeTime > 0f)
            {
                shakeTime -= Time.unscaledDeltaTime;
                Vector2 offset = UnityEngine.Random.insideUnitCircle * shakeStrength;
                targetCamera.transform.position = cameraRestPosition + new Vector3(offset.x, offset.y, 0f);
                shakeStrength = Mathf.MoveTowards(shakeStrength, 0f, Time.unscaledDeltaTime * 0.65f);
            }
            else
            {
                targetCamera.transform.position = cameraRestPosition;
            }
        }

        public void PlayBlockPop(Vector3 position, BlockColor color)
        {
            Color tint = ColorFor(color);
            for (int i = 0; i < 7; i++)
            {
                Vector2 direction = UnityEngine.Random.insideUnitCircle.normalized;
                float speed = UnityEngine.Random.Range(1.25f, 2.75f);
                Emit(position, direction * speed + Vector2.up * 0.35f, tint,
                    UnityEngine.Random.Range(0.08f, 0.15f), 0.01f, UnityEngine.Random.Range(0.28f, 0.48f),
                    2.8f, 1.4f, UnityEngine.Random.Range(-260f, 260f), i % 3 == 0 ? sparkleSprite : softSprite, 32);
            }
            Emit(position, Vector2.zero, Color.Lerp(tint, Color.white, 0.6f), 0.24f, 0.72f, 0.24f,
                0f, 0f, 0f, ringSprite, 30);
        }

        /// <summary>Obstacle-specific break feedback driven by its Inspector visual profile.</summary>
        public void PlayObstacleBreak(Vector3 position, ObstacleVisualProfile profile)
        {
            if (profile == null)
            {
                PlayBlockPop(position, BlockColor.Silver);
                return;
            }

            int particleCount = Mathf.Clamp(profile.breakParticleCount, 0, 24);
            float particleScale = Mathf.Max(0.01f, profile.breakParticleScale);
            for (int i = 0; i < particleCount; i++)
            {
                Vector2 direction = UnityEngine.Random.insideUnitCircle.normalized;
                float speed = UnityEngine.Random.Range(1.0f, 2.6f);
                Emit(position, direction * speed + Vector2.up * 0.28f, profile.breakEffectColor,
                    particleScale * UnityEngine.Random.Range(0.7f, 1.25f), 0.01f,
                    UnityEngine.Random.Range(0.24f, 0.46f), 2.4f, 1.2f,
                    UnityEngine.Random.Range(-230f, 230f), i % 3 == 0 ? sparkleSprite : softSprite, 32);
            }

            Emit(position, Vector2.zero, profile.breakEffectColor, 0.20f,
                Mathf.Max(0.01f, profile.breakRingScale), 0.26f, 0f, 0f, 0f, ringSprite, 30);
        }

        public void PlayMatchComplete(Vector3 center, int blockCount, int cascade)
        {
            int level = Mathf.Max(1, cascade);
            AddShake(0.035f + level * 0.018f, 0.10f + level * 0.025f);
            if (level > 1)
            {
                ShowWorldLabel(center, level >= 4 ? $"SIÊU COMBO x{level}!" : $"COMBO x{level}",
                    level >= 4 ? new Color(1f, 0.78f, 0.15f) : new Color(0.45f, 1f, 0.72f), 0.9f, 28f + level * 2f);
            }
            else if (blockCount >= 5)
            {
                ShowWorldLabel(center, "TUYỆT VỜI!", new Color(1f, 0.83f, 0.24f), 0.8f, 29f);
            }
        }

        public void PlaySoftMove(Vector3 position)
        {
            for (int i = 0; i < 4; i++)
                Emit(position, UnityEngine.Random.insideUnitCircle * 0.55f, new Color(0.45f, 0.9f, 1f),
                    0.06f, 0.01f, 0.26f, 0f, 2.5f, 120f, sparkleSprite, 28);
        }

        public void PlayRocketIgnite(Vector3 position)
        {
            for (int i = 0; i < 18; i++)
            {
                Color fire = Color.Lerp(new Color(1f, 0.18f, 0.03f), new Color(1f, 0.9f, 0.18f), UnityEngine.Random.value);
                Emit(position + Vector3.down * 0.22f, new Vector2(UnityEngine.Random.Range(-0.45f, 0.45f), UnityEngine.Random.Range(0.3f, 1.25f)),
                    fire, UnityEngine.Random.Range(0.08f, 0.18f), 0.01f, UnityEngine.Random.Range(0.35f, 0.62f),
                    -0.4f, 2.2f, UnityEngine.Random.Range(-160f, 160f), softSprite, 35);
            }
            Emit(position, Vector2.zero, new Color(1f, 0.68f, 0.12f), 0.35f, 0.95f, 0.34f, 0f, 0f, 0f, ringSprite, 34);
            ShowWorldLabel(position + Vector3.up * 0.5f, "SẴN SÀNG!", new Color(1f, 0.84f, 0.2f), 0.75f, 23f);
            AddShake(0.055f, 0.14f);
        }

        public void PlayRocketLaunch(Vector3 position)
        {
            SetFlash(new Color(1f, 0.88f, 0.45f), 0.16f);
            AddShake(0.15f, 0.30f);
            ShowWorldLabel(position + Vector3.up * 0.7f, "TungHa!", new Color(1f, 0.9f, 0.3f), 0.9f, 60f);
            for (int i = 0; i < 26; i++)
            {
                Vector2 velocity = new Vector2(UnityEngine.Random.Range(-2.2f, 2.2f), UnityEngine.Random.Range(-2.6f, 0.4f));
                Emit(position, velocity, Color.Lerp(new Color(1f, 0.25f, 0.05f), Color.yellow, UnityEngine.Random.value),
                    UnityEngine.Random.Range(0.07f, 0.18f), 0.01f, UnityEngine.Random.Range(0.3f, 0.65f),
                    2.5f, 1.6f, UnityEngine.Random.Range(-220f, 220f), sparkleSprite, 40);
            }
        }

        public void PlayRocketTrail(Vector3 position)
        {
            Color color = Color.Lerp(new Color(1f, 0.2f, 0.04f), new Color(1f, 0.9f, 0.2f), UnityEngine.Random.value);
            Emit(position + Vector3.down * 0.25f, new Vector2(UnityEngine.Random.Range(-0.28f, 0.28f), UnityEngine.Random.Range(-1.4f, -0.55f)),
                color, UnityEngine.Random.Range(0.09f, 0.18f), 0.02f, 0.34f, 0.2f, 2.2f, 80f, softSprite, 37);
        }

        public void PlayBooster(BoosterType booster, Vector3 position)
        {
            Color color = booster == BoosterType.Hammer ? new Color(0.45f, 0.9f, 1f) :
                booster == BoosterType.Bomb ? new Color(1f, 0.38f, 0.12f) :
                booster == BoosterType.ExtraMoves ? new Color(0.34f, 1f, 0.5f) : new Color(0.76f, 0.48f, 1f);
            int amount = booster == BoosterType.Bomb ? 32 : 18;
            for (int i = 0; i < amount; i++)
                Emit(position, UnityEngine.Random.insideUnitCircle.normalized * UnityEngine.Random.Range(1.2f, 3.8f),
                    Color.Lerp(color, Color.white, UnityEngine.Random.Range(0f, 0.45f)),
                    UnityEngine.Random.Range(0.07f, 0.16f), 0.01f, UnityEngine.Random.Range(0.3f, 0.65f),
                    1.2f, 1.6f, UnityEngine.Random.Range(-300f, 300f), i % 2 == 0 ? sparkleSprite : softSprite, 38);
            Emit(position, Vector2.zero, color, 0.3f, booster == BoosterType.Bomb ? 3.0f : 1.1f, 0.35f, 0f, 0f, 0f, ringSprite, 36);
            AddShake(booster == BoosterType.Bomb ? 0.14f : 0.075f, booster == BoosterType.Bomb ? 0.25f : 0.14f);
        }

        public void PlayInstantBooster(BoosterType booster)
        {
            if (booster == BoosterType.ExtraMoves)
            {
                ShowScreenLabel("+5 LƯỢT", new Color(0.4f, 1f, 0.55f), 1f, 34f);
                SetFlash(new Color(0.25f, 1f, 0.55f), 0.10f);
            }
            else
            {
                ShowScreenLabel("XÁO BÀN!", new Color(0.8f, 0.55f, 1f), 0.9f, 32f);
                SetFlash(new Color(0.65f, 0.35f, 1f), 0.10f);
                Vector3 center = targetCamera != null ? new Vector3(targetCamera.transform.position.x, targetCamera.transform.position.y, 0f) : Vector3.zero;
                for (int i = 0; i < 38; i++)
                    Emit(center + (Vector3)UnityEngine.Random.insideUnitCircle * 3.2f,
                        UnityEngine.Random.insideUnitCircle * 1.4f, new Color(0.75f, 0.5f, 1f),
                        UnityEngine.Random.Range(0.06f, 0.13f), 0.01f, UnityEngine.Random.Range(0.45f, 0.8f),
                        0f, 1.8f, UnityEngine.Random.Range(-260f, 260f), sparkleSprite, 33);
            }
        }

        public void PlayColumnClear(Vector3 position)
        {
            SetFlash(new Color(0.3f, 0.85f, 1f), 0.08f);
            AddShake(0.1f, 0.22f);
            for (int i = 0; i < 28; i++)
                Emit(position + Vector3.up * UnityEngine.Random.Range(-2.8f, 2.8f),
                    new Vector2(UnityEngine.Random.Range(-2.2f, 2.2f), UnityEngine.Random.Range(-0.2f, 1.8f)),
                    new Color(0.35f, 0.9f, 1f), 0.08f, 0.01f, UnityEngine.Random.Range(0.3f, 0.65f),
                    1.4f, 1.8f, UnityEngine.Random.Range(-240f, 240f), sparkleSprite, 36);
        }

        private void PlayWin()
        {
            SetFlash(new Color(1f, 0.9f, 0.38f), 0.20f);
            ShowScreenLabel("HOÀN THÀNH!", new Color(1f, 0.86f, 0.22f), 1.25f, 42f);
            AddShake(0.09f, 0.32f);
            Vector3 center = targetCamera != null ? new Vector3(targetCamera.transform.position.x, targetCamera.transform.position.y, 0f) : Vector3.zero;
            for (int i = 0; i < 72; i++)
            {
                Color color = Color.HSVToRGB(UnityEngine.Random.value, 0.65f, 1f);
                Vector3 position = center + new Vector3(UnityEngine.Random.Range(-3.5f, 3.5f), UnityEngine.Random.Range(-1f, 4.8f), 0f);
                Emit(position, new Vector2(UnityEngine.Random.Range(-0.6f, 0.6f), UnityEngine.Random.Range(-2f, -0.4f)),
                    color, UnityEngine.Random.Range(0.06f, 0.13f), 0.02f, UnityEngine.Random.Range(1.2f, 2.2f),
                    0.65f, 0.15f, UnityEngine.Random.Range(-300f, 300f), sparkleSprite, 45);
            }
        }

        private void PlayLose()
        {
            SetFlash(new Color(0.9f, 0.16f, 0.12f), 0.12f);
            AddShake(0.11f, 0.22f);
            ShowScreenLabel("THỬ LẠI NHÉ!", new Color(1f, 0.62f, 0.35f), 1f, 34f);
        }

        private void HandleGameStateChanged()
        {
            GameManager game = GameManager.Instance;
            if (game == null) return;
            if (!stateInitialized)
            {
                stateInitialized = true;
                lastScore = game.Score;
                lastMoves = game.MovesRemaining;
                lastRockets = game.CollectedRockets;
                return;
            }

            if (game.CollectedRockets > lastRockets)
            {
                ShowScreenLabel("+1 TÊN LỬA", new Color(1f, 0.8f, 0.18f), 0.9f, 30f);
                SetFlash(new Color(1f, 0.68f, 0.16f), 0.08f);
            }
            else if (game.Score - lastScore >= 100)
            {
                ShowScreenLabel($"+{game.Score - lastScore:N0}", new Color(0.48f, 1f, 0.68f), 0.65f, 25f);
            }

            if (game.MovesRemaining <= 3 && game.MovesRemaining < lastMoves && !game.IsGameOver)
                ShowScreenLabel(game.MovesRemaining == 1 ? "LƯỢT CUỐI!" : $"CÒN {game.MovesRemaining} LƯỢT", new Color(1f, 0.42f, 0.2f), 0.75f, 28f);

            lastScore = game.Score;
            lastMoves = game.MovesRemaining;
            lastRockets = game.CollectedRockets;
        }

        private void SetFlash(Color color, float alpha)
        {
            flashColor = color;
            flashAlpha = Mathf.Max(flashAlpha, alpha);
        }

        private void AddShake(float strength, float duration)
        {
            shakeStrength = Mathf.Max(shakeStrength, Mathf.Min(strength, 0.18f));
            shakeTime = Mathf.Max(shakeTime, duration);
        }

        private void ShowWorldLabel(Vector3 position, string text, Color color, float lifetime, float size)
        {
            AddLabel(text, position, color, lifetime, size, false);
        }

        private void ShowScreenLabel(string text, Color color, float lifetime, float size)
        {
            AddLabel(text, Vector3.zero, color, lifetime, size, true);
        }

        private void AddLabel(string text, Vector3 position, Color color, float lifetime, float size, bool screenSpace)
        {
            if (labels.Count >= 10) labels.RemoveAt(0);
            labels.Add(new FloatingLabel
            {
                text = text,
                worldPosition = position,
                color = color,
                lifetime = lifetime,
                size = size,
                screenSpace = screenSpace
            });
        }

        private void UpdateLabels(float delta)
        {
            for (int i = labels.Count - 1; i >= 0; i--)
            {
                labels[i].age += delta;
                if (labels[i].age >= labels[i].lifetime) labels.RemoveAt(i);
            }
        }

        private void UpdateParticles(float delta)
        {
            foreach (Particle particle in particles)
            {
                if (!particle.active) continue;
                particle.age += delta;
                if (particle.age >= particle.lifetime)
                {
                    particle.active = false;
                    particle.gameObject.SetActive(false);
                    continue;
                }

                float normalized = particle.age / particle.lifetime;
                particle.velocity.y -= particle.gravity * delta;
                particle.velocity *= 1f / (1f + particle.drag * delta);
                particle.transform.position += particle.velocity * delta;
                particle.transform.Rotate(0f, 0f, particle.spin * delta);
                float scale = Mathf.Lerp(particle.startScale, particle.endScale, normalized);
                particle.transform.localScale = Vector3.one * scale;
                Color color = particle.startColor;
                color.a *= 1f - Mathf.SmoothStep(0.55f, 1f, normalized);
                particle.renderer.color = color;
            }
        }

        private void EmitAmbientMote()
        {
            if (targetCamera == null) return;
            Vector3 cameraPosition = targetCamera.transform.position;
            Vector3 position = new Vector3(cameraPosition.x + UnityEngine.Random.Range(-3.4f, 3.4f),
                cameraPosition.y + UnityEngine.Random.Range(-4.7f, 4.7f), 0f);
            Color color = UnityEngine.Random.value > 0.45f ? new Color(0.55f, 1f, 0.45f, 0.32f) : new Color(1f, 0.86f, 0.25f, 0.28f);
            Emit(position, new Vector2(UnityEngine.Random.Range(-0.08f, 0.08f), UnityEngine.Random.Range(0.05f, 0.18f)),
                color, UnityEngine.Random.Range(0.025f, 0.055f), 0.01f, UnityEngine.Random.Range(1.8f, 3.2f),
                0f, 0.1f, 0f, softSprite, -20);
        }

        private void Emit(Vector3 position, Vector2 velocity, Color color, float startScale, float endScale,
            float lifetime, float gravity, float drag, float spin, Sprite sprite, int sortingOrder)
        {
            Particle particle = GetFreeParticle();
            if (particle == null) return;
            particle.active = true;
            particle.age = 0f;
            particle.lifetime = lifetime;
            particle.velocity = velocity;
            particle.startColor = color;
            particle.startScale = startScale;
            particle.endScale = endScale;
            particle.gravity = gravity;
            particle.drag = drag;
            particle.spin = spin;
            particle.transform.position = position;
            particle.transform.rotation = Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));
            particle.transform.localScale = Vector3.one * startScale;
            particle.renderer.sprite = sprite;
            particle.renderer.color = color;
            particle.renderer.sortingOrder = sortingOrder;
            particle.gameObject.SetActive(true);
        }

        private Particle GetFreeParticle()
        {
            foreach (Particle particle in particles)
                if (!particle.active) return particle;
            return particles.Count < MaxParticles ? CreateParticle() : null;
        }

        private Particle CreateParticle()
        {
            GameObject particleObject = new GameObject("Pooled Juice Particle");
            particleObject.transform.SetParent(transform, false);
            SpriteRenderer renderer = particleObject.AddComponent<SpriteRenderer>();
            renderer.sprite = softSprite;
            particleObject.SetActive(false);
            Particle particle = new Particle
            {
                gameObject = particleObject,
                transform = particleObject.transform,
                renderer = renderer
            };
            particles.Add(particle);
            return particle;
        }

        private void CreateRuntimeAssets()
        {
            whiteTexture = MakeSolidTexture(Color.white);
            softSprite = CreateRadialSprite(32, false);
            sparkleSprite = CreateSparkleSprite(32);
            ringSprite = CreateRadialSprite(64, true);
        }

        private static Texture2D MakeSolidTexture(Color color)
        {
            Texture2D texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.name = "Runtime VFX White";
            texture.SetPixel(0, 0, color);
            texture.Apply();
            return texture;
        }

        private static Sprite CreateRadialSprite(int size, bool ring)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = ring ? "Runtime VFX Ring" : "Runtime VFX Soft Dot";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[size * size];
            Vector2 center = Vector2.one * (size - 1) * 0.5f;
            float radius = size * 0.48f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float distance = Vector2.Distance(new Vector2(x, y), center) / radius;
                    float alpha = ring
                        ? Mathf.Clamp01(1f - Mathf.Abs(distance - 0.76f) * 12f) * Mathf.Clamp01((1f - distance) * 8f)
                        : Mathf.Clamp01(1f - distance * distance);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, size);
        }

        private static Sprite CreateSparkleSprite(int size)
        {
            Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            texture.name = "Runtime VFX Sparkle";
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.filterMode = FilterMode.Bilinear;
            Color[] pixels = new Color[size * size];
            float center = (size - 1) * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x - center) / center;
                    float dy = Mathf.Abs(y - center) / center;
                    float diamond = 1f - dx - dy;
                    float cross = Mathf.Max(1f - dx * 5f - dy * 0.8f, 1f - dy * 5f - dx * 0.8f);
                    float alpha = Mathf.Clamp01(Mathf.Max(diamond * 1.8f, cross));
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            }
            texture.SetPixels(pixels);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, size, size), Vector2.one * 0.5f, size);
        }

        public static Color ColorFor(BlockColor color)
        {
            switch (color)
            {
                case BlockColor.Yellow: return new Color(1f, 0.82f, 0.14f);
                case BlockColor.Red: return new Color(1f, 0.28f, 0.22f);
                case BlockColor.Purple: return new Color(0.62f, 0.36f, 1f);
                case BlockColor.Silver: return new Color(0.82f, 0.9f, 1f);
                case BlockColor.Blue: return new Color(0.2f, 0.72f, 1f);
                case BlockColor.Green: return new Color(0.3f, 0.9f, 0.42f);
                case BlockColor.Orange: return new Color(1f, 0.48f, 0.1f);
                case BlockColor.Pink: return new Color(1f, 0.35f, 0.68f);
                default: return new Color(1f, 0.62f, 0.12f);
            }
        }
    }

    /// <summary>Breathing launch-line glow that keeps the rocket threshold readable.</summary>
    public sealed class IgnitionLinePulse : MonoBehaviour
    {
        private SpriteRenderer mainRenderer;
        private SpriteRenderer glowRenderer;
        private Vector3 baseScale;

        private void Awake()
        {
            mainRenderer = GetComponent<SpriteRenderer>();
            baseScale = transform.localScale;
            if (mainRenderer == null) return;

            GameObject glow = new GameObject("Launch Line Glow");
            glow.transform.SetParent(transform, false);
            glow.transform.localScale = new Vector3(1f, 4.2f, 1f);
            glowRenderer = glow.AddComponent<SpriteRenderer>();
            glowRenderer.sprite = mainRenderer.sprite;
            glowRenderer.sortingLayerID = mainRenderer.sortingLayerID;
            glowRenderer.sortingOrder = mainRenderer.sortingOrder - 1;
        }

        private void Update()
        {
            float pulse = 0.5f + Mathf.Sin(Time.unscaledTime * 4.5f) * 0.5f;
            transform.localScale = new Vector3(baseScale.x, baseScale.y * Mathf.Lerp(0.78f, 1.2f, pulse), baseScale.z);
            if (mainRenderer != null)
                mainRenderer.color = Color.Lerp(new Color(1f, 0.23f, 0.10f), new Color(1f, 0.78f, 0.16f), pulse * 0.72f);
            if (glowRenderer != null)
                glowRenderer.color = new Color(1f, 0.35f, 0.08f, Mathf.Lerp(0.08f, 0.24f, pulse));
        }
    }
}
