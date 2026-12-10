using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using FMODUnity;

namespace BlockBlast
{
    
    [DefaultExecutionOrder(-60)]
    public sealed class GameAudio : MonoBehaviour
    {
        private const float CorrectRepeatDelay = 0.15f;
        private const string LegacyMasterVolumePreference = "BlockBlast.MasterVolume";
        private const string VfxVolumePreference = "BlockBlast.VfxVolume";
        private const string MusicVolumePreference = "BlockBlast.MusicVolume";
        public static GameAudio Instance { get; private set; }

        private AudioSource effectsSource;
        private AudioSource matchSource;
        private AudioSource monkeyOnLineSource;
        private AudioSource eventSource;
        private AudioSource musicSource;
        private Coroutine correctRepeatRoutine;
        private int pendingCorrectRepetitions;
        private readonly HashSet<Block> monkeysOnLine = new HashSet<Block>();

        private AudioClip clickClip;
        private AudioClip correctClip;
        private AudioClip bombClip;
        private AudioClip extraMoveClip;
        private AudioClip rocketClip;
        private AudioClip monkeyOnLineClip;
        private AudioClip victoryClip;
        private AudioClip loseClip;
        private AudioClip backgroundMusicClip;
        private float vfxVolume = 1f;
        private float musicVolume = 1f;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;
            float legacyVolume = PlayerPrefs.GetFloat(LegacyMasterVolumePreference, 1f);
            vfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(VfxVolumePreference, legacyVolume));
            musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumePreference, 1f));
            
            AudioListener.volume = 1f;
            effectsSource = CreateSource("Audio Effects", 0.85f * vfxVolume);
            matchSource = CreateSource("Match Audio", 0.85f * vfxVolume);
            monkeyOnLineSource = CreateSource("Monkey On Line Audio", 0.9f * vfxVolume);
            eventSource = CreateSource("Audio Events", 1f * vfxVolume);
            musicSource = CreateSource("Background Music", musicVolume);
            LoadClips();
            StartCoroutine(EnsureFmodBanksLoaded());
            backgroundMusicClip = LoadClip("backgroundMusic");
            if (backgroundMusicClip != null)
            {
                musicSource.clip = backgroundMusicClip;
                musicSource.loop = true;
                musicSource.Play();
            }
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            StopCorrectRepeats();
            StopAllMonkeyOnLineAudio();
            Unsubscribe();
        }

        private void OnDestroy()
        {
            Unsubscribe();
            if (Instance == this) Instance = null;
        }

        public void PlayClick() { if (!PlayVariation("event:/UI/UI_Click", 3)) PlayEffect(clickClip); }

        public void PlayFruitSelect() => PlayVariation("event:/Gameplay/Fruit_Select", 3);
        public void PlayFruitSwap() => PlayVariation("event:/Gameplay/Fruit_Swap", 3);
        public void PlayInvalidSwap() => PlayVariation("event:/Gameplay/Invalid_Swap", 2);
        public void PlayFruitLand() => PlayVariation("event:/Gameplay/Fruit_Land", 4);

        public void PlayMatch(int matchSize = 3, int cascade = 0)
        {
            if (!PlayVariation("event:/Gameplay/Match_Pop", 5)) PlayCorrect();
            if (cascade > 0) PlayFmod($"event:/Gameplay/Combo_{Mathf.Clamp(cascade, 0, 5)}");
            if (cascade >= 3) PlayFmod("event:/Gameplay/Big_Cascade");
        }

        public void PlayObstacleHit(string obstacleType, bool breaking)
        {
            string key = string.IsNullOrEmpty(obstacleType) ? "Crate" : obstacleType;
            PlayFmod($"event:/Obstacles/{key}_{(breaking ? "Break" : "Hit")}");
        }

        public void PlayVineGrow() => PlayFmod("event:/Obstacles/Vine_Grow");
        public void PlayRocketDrop() => PlayFmod("event:/Rocket/Rocket_Drop");
        public void PlayRocketLand() => PlayFmod("event:/Rocket/Rocket_Land");
        public void PlayRocketIgnition() => PlayFmod("event:/Rocket/Rocket_Ignition");
        public void PlayRocketReward() => PlayFmod("event:/Rocket/Rocket_Reward");
        public void PlayMonkeyHappy() => PlayFmod("event:/Rocket/Monkey_Happy");
        public void PlayBoosterSelect() => PlayFmod("event:/Boosters/Booster_Select");
        public void PlayHammerSwing() => PlayFmod("event:/Boosters/Hammer_Swing");
        public void PlayHammerImpact() => PlayFmod("event:/Boosters/Hammer_Impact");
        public void PlayBombFuse() => PlayFmod("event:/Boosters/Bomb_Fuse");
        public void PlayBombExplosion() => PlayFmod("event:/Boosters/Bomb_Explosion");
        public void PlayShuffleStart() => PlayFmod("event:/Boosters/Shuffle_Start");
        public void PlayShuffleMove() => PlayFmod("event:/Boosters/Shuffle_Move");
        public void PlayShuffleFinish() => PlayFmod("event:/Boosters/Shuffle_Finish");
        public void PlayExtraMovesActivate() => PlayFmod("event:/Boosters/ExtraMoves_Activate");
        public void PlayExtraMovesPlus5() => PlayFmod("event:/Boosters/ExtraMoves_Plus5");
        public void PlayLevelStart() => PlayFmod("event:/UI/Level_Start");
        public void PlayPause() => PlayFmod("event:/UI/Pause");
        public void PlayResume() => PlayFmod("event:/UI/Resume");
        public void PlayScoreCoin() => PlayFmod("event:/UI/Score_Coin");

        public float VfxVolume => vfxVolume;
        public float MusicVolume => musicVolume;

        public void SetVfxVolume(float value)
        {
            vfxVolume = Mathf.Clamp01(value);
            effectsSource.volume = 0.85f * vfxVolume;
            matchSource.volume = 0.85f * vfxVolume;
            monkeyOnLineSource.volume = 0.9f * vfxVolume;
            eventSource.volume = 1f * vfxVolume;
            PlayerPrefs.SetFloat(VfxVolumePreference, vfxVolume);
            PlayerPrefs.SetFloat(LegacyMasterVolumePreference, vfxVolume);
            PlayerPrefs.Save();
        }

        public void SetMusicVolume(float value)
        {
            musicVolume = Mathf.Clamp01(value);
            if (musicSource != null) musicSource.volume = musicVolume;
            PlayerPrefs.SetFloat(MusicVolumePreference, musicVolume);
            PlayerPrefs.Save();
        }

                                                                                        
        public void PlayCorrect()
        {
            if (correctClip == null) return;
            pendingCorrectRepetitions += 3;
            if (correctRepeatRoutine == null)
                correctRepeatRoutine = StartCoroutine(PlayQueuedCorrect());
        }

        public void PlayBomb() { if (!PlayFmod("event:/Boosters/Bomb_Explosion")) PlayEffect(bombClip); }
        public void PlayExtraMove() { if (!PlayFmod("event:/Boosters/ExtraMoves_Plus5")) PlayEffect(extraMoveClip); }
        public void PlayRocketLaunch() { if (!PlayFmod("event:/Rocket/Rocket_Launch")) PlayEvent(rocketClip); }

                                                                                                           
        public void StartMonkeyOnLineLoop(Block rocket)
        {
            if (rocket == null || monkeyOnLineClip == null || !monkeysOnLine.Add(rocket)) return;

            if (monkeyOnLineSource.isPlaying) return;
            monkeyOnLineSource.clip = monkeyOnLineClip;
            monkeyOnLineSource.loop = true;
            monkeyOnLineSource.Play();
        }

                                                                                                     
        public void StopMonkeyOnLineLoop(Block rocket)
        {
            if (rocket != null) monkeysOnLine.Remove(rocket);
            if (monkeysOnLine.Count > 0) return;

            monkeyOnLineSource.Stop();
            monkeyOnLineSource.loop = false;
            monkeyOnLineSource.clip = null;
        }

        private AudioSource CreateSource(string sourceName, float volume)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.name = sourceName;
            source.playOnAwake = false;
            source.loop = false;
            source.spatialBlend = 0f;
            source.volume = volume;
            return source;
        }

        private void LoadClips()
        {
            clickClip = LoadClip("click");
            correctClip = LoadClip("correct");
            bombClip = LoadClip("bomb");
            extraMoveClip = LoadClip("extraMove");
            rocketClip = LoadClip("rocket");
            monkeyOnLineClip = LoadClip("whenTheMonkeyontheLine");
            victoryClip = LoadClip("victory");
            loseClip = LoadClip("lose");
        }

        private static AudioClip LoadClip(string clipName)
        {
            AudioClip clip = Resources.Load<AudioClip>($"Audio/{clipName}");
            if (clip == null)
                Debug.LogWarning($"GameAudio could not load Resources/Audio/{clipName}.");
            return clip;
        }

        private void Subscribe()
        {
            if (GameManager.Instance == null) return;
            GameManager.Instance.OnWin -= PlayVictory;
            GameManager.Instance.OnLose -= PlayLose;
            GameManager.Instance.OnWin += PlayVictory;
            GameManager.Instance.OnLose += PlayLose;
        }

        private void Unsubscribe()
        {
            if (GameManager.Instance == null) return;
            GameManager.Instance.OnWin -= PlayVictory;
            GameManager.Instance.OnLose -= PlayLose;
        }

        private void PlayVictory() { if (!PlayFmod("event:/UI/Victory_Jingle")) PlayEvent(victoryClip); }
        private void PlayLose() { if (!PlayFmod("event:/UI/Defeat_Jingle")) PlayEvent(loseClip); }

        private IEnumerator PlayQueuedCorrect()
        {
            while (pendingCorrectRepetitions > 0)
            {
                pendingCorrectRepetitions--;
                matchSource.PlayOneShot(correctClip);
                yield return new WaitForSecondsRealtime(CorrectRepeatDelay);
            }

            correctRepeatRoutine = null;
        }

        private void StopCorrectRepeats()
        {
            if (correctRepeatRoutine != null)
                StopCoroutine(correctRepeatRoutine);

            correctRepeatRoutine = null;
            pendingCorrectRepetitions = 0;
            if (matchSource != null) matchSource.Stop();
        }

        private void StopAllMonkeyOnLineAudio()
        {
            monkeysOnLine.Clear();
            if (monkeyOnLineSource == null) return;
            monkeyOnLineSource.Stop();
            monkeyOnLineSource.loop = false;
            monkeyOnLineSource.clip = null;
        }

        private void PlayEffect(AudioClip clip)
        {
            if (clip != null) effectsSource.PlayOneShot(clip);
        }

        private void PlayEvent(AudioClip clip)
        {
            if (clip == null) return;
            eventSource.Stop();
            eventSource.clip = clip;
            eventSource.Play();
        }

        private IEnumerator EnsureFmodBanksLoaded()
        {
            
            yield return null;
            if (!RuntimeManager.IsInitialized) yield break;
            if (!RuntimeManager.HasBankLoaded("Master.strings"))
                RuntimeManager.LoadBank("Master.strings");
            if (!RuntimeManager.HasBankLoaded("Master"))
                RuntimeManager.LoadBank("Master");
        }

        private bool PlayVariation(string basePath, int count)
        {
            return PlayFmod($"{basePath}_{Random.Range(1, count + 1):00}");
        }

        private bool PlayFmod(string path)
        {
            if (!RuntimeManager.IsInitialized || !RuntimeManager.HasBankLoaded("Master"))
                return PlayPackFallback(path);
            try
            {
                RuntimeManager.PlayOneShot(path);
                return true;
            }
            catch (System.Exception exception)
            {
                Debug.LogWarning($"FMOD event could not be played: {path}. {exception.Message}");
                return PlayPackFallback(path);
            }
        }

        private bool PlayPackFallback(string eventPath)
        {
            const string eventPrefix = "event:/";
            if (!eventPath.StartsWith(eventPrefix)) return false;
            string resourcePath = "Audio/FMODPack/" + eventPath.Substring(eventPrefix.Length);
            AudioClip clip = Resources.Load<AudioClip>(resourcePath);
            if (clip == null) return false;
            PlayEffect(clip);
            return true;
        }
    }
}
