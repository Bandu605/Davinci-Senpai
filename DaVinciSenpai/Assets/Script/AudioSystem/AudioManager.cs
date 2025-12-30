// -----------------------------------------------------------------------------------------
// File: Script/Audio/AudioManager.cs
// Version: beta 1.5.0 - COMPLETE with ALL METHODS
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;
using System.Collections;
using System.Collections.Generic;

/// <summary>
/// Centralized audio management system with SINGLE SOURCE OF TRUTH for volume control.
/// COMPLETE version with all required methods for backward compatibility.
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager instance;

    [Header("⚖️ PERFECT AUDIO MIX SETTINGS")]
    [Tooltip("MASTER volume - CONTROLS EVERYTHING")]
    [Range(0f, 1f)]
    public float masterVolume = 0.8f;

    [Header("🎵 Music - Balanced Level")]
    [Range(0f, 1f)]
    public float musicVolume = 0.6f;

    [Header("🔊 SFX - Perfect Game Mix")]
    [Range(0f, 1f)]
    public float sfxVolume = 1.0f;

    [Header("🎮 UI Sounds - Subtle but Clear")]
    [Range(0f, 1f)]
    public float uiVolume = 0.8f;

    [Header("👣 Player & Movement - Balanced Gameplay")]
    [Range(0f, 1f)]
    public float playerVolume = 1.0f;

    [Header("👹 Monster & Enemies - Scary but Balanced")]
    [Range(0f, 1f)]
    public float enemyVolume = 0.9f;

    [Header("🌍 3D Audio Settings")]
    [Range(0f, 1.5f)]
    public float spatialVolumeBoost = 1.2f;

    [Header("Background Music")]
    public AudioClip[] backgroundMusicTracks;
    public float fadeDuration = 5f;

    [Header("SFX Database")]
    public List<SFXEntry> sfxDatabase = new List<SFXEntry>();

    [Header("Audio Source Reference")]
    public AudioSource musicSource;

    private int currentTrackIndex = 0;
    private bool isMuted = false;
    private AudioSource sfxSource;
    private AudioSource uiSource;
    private AudioSource playerSource;
    private Dictionary<string, AudioClip> sfxDictionary = new Dictionary<string, AudioClip>();
    private Dictionary<string, AudioCategory> soundCategories = new Dictionary<string, AudioCategory>();

    // Crossfade variables
    private Coroutine fadeCoroutine;
    private bool isFading = false;
    private AudioSource musicSource2;
    private bool usingPrimarySource = true;

    [System.Serializable]
    public class SFXEntry
    {
        public string soundName;
        public AudioClip clip;
        [Range(0f, 2f)]
        public float defaultVolume = 1.0f;
        public AudioCategory category = AudioCategory.SFX;
    }

    public enum AudioCategory
    {
        Music,
        SFX,
        UI,
        Player,
        Enemy,
        Ambient,
        Dialogue
    }

    void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeAudio();
            InitializeSFXDictionary();
            LoadVolumeSettings();

            // 🔥 CRITICAL: Set AudioListener volume ONCE at start
            AudioListener.volume = 1f;

            Debug.Log("✅ AudioManager created - ALL METHODS AVAILABLE");
        }
        else if (instance != this)
        {
            Debug.LogError($"❌ DUPLICATE AUDIOMANAGER: {gameObject.name} - DESTROYING IMMEDIATELY");
            DestroyImmediate(gameObject);
            return;
        }
    }

    void InitializeAudio()
    {
        // Create two AudioSources for crossfade
        if (musicSource == null)
        {
            musicSource = gameObject.AddComponent<AudioSource>();
        }

        // Create second source for crossfade
        GameObject musicSource2Object = new GameObject("MusicSource2");
        musicSource2Object.transform.SetParent(transform);
        musicSource2 = musicSource2Object.AddComponent<AudioSource>();

        // Configure both sources
        ConfigureAudioSource(musicSource);
        ConfigureAudioSource(musicSource2);
        musicSource2.volume = 0f;

        GameObject sfxObject = new GameObject("SFX_AudioSource");
        sfxObject.transform.SetParent(transform);
        sfxSource = sfxObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;
        sfxSource.loop = false;

        GameObject uiObject = new GameObject("UI_AudioSource");
        uiObject.transform.SetParent(transform);
        uiSource = uiObject.AddComponent<AudioSource>();
        uiSource.playOnAwake = false;
        uiSource.loop = false;

        GameObject playerObject = new GameObject("Player_AudioSource");
        playerObject.transform.SetParent(transform);
        playerSource = playerObject.AddComponent<AudioSource>();
        playerSource.playOnAwake = false;
        playerSource.loop = false;
        playerSource.spatialBlend = 0.3f;

        Debug.Log("✅ All audio sources initialized");
    }

    private void ConfigureAudioSource(AudioSource source)
    {
        source.loop = true;
        source.volume = CalculateFinalVolume(AudioCategory.Music, 1f);
        source.playOnAwake = false;
        source.spatialBlend = 0f;
    }

    void InitializeSFXDictionary()
    {
        sfxDictionary.Clear();
        soundCategories.Clear();

        foreach (SFXEntry entry in sfxDatabase)
        {
            if (entry.clip != null && !string.IsNullOrEmpty(entry.soundName))
            {
                if (!sfxDictionary.ContainsKey(entry.soundName))
                {
                    sfxDictionary.Add(entry.soundName, entry.clip);
                    soundCategories[entry.soundName] = entry.category;
                }
                else
                {
                    Debug.LogWarning($"⚠️ Duplicate name in SFX database: {entry.soundName}");
                }
            }
        }
        Debug.Log($"✅ SFX database initialized with {sfxDictionary.Count} sounds");
    }

    /// <summary>
    /// Calculate final volume - THIS IS THE SINGLE SOURCE OF TRUTH
    /// </summary>
    private float CalculateFinalVolume(AudioCategory category, float clipRelativeVolume)
    {
        float categoryMultiplier = GetCategoryMultiplier(category);
        float finalVolume = masterVolume * categoryMultiplier * clipRelativeVolume;
        return Mathf.Clamp01(finalVolume);
    }

    private float GetCategoryMultiplier(AudioCategory category)
    {
        switch (category)
        {
            case AudioCategory.Music: return musicVolume;
            case AudioCategory.SFX: return sfxVolume;
            case AudioCategory.UI: return uiVolume;
            case AudioCategory.Player: return playerVolume;
            case AudioCategory.Enemy: return enemyVolume;
            default: return 1.0f;
        }
    }

    private AudioCategory GetCategoryForSound(string soundName)
    {
        if (soundCategories.ContainsKey(soundName))
            return soundCategories[soundName];

        // Default categories based on common naming patterns
        if (soundName.ToLower().Contains("ui") || soundName.ToLower().Contains("menu"))
            return AudioCategory.UI;
        if (soundName.ToLower().Contains("player") || soundName.ToLower().Contains("footstep"))
            return AudioCategory.Player;
        if (soundName.ToLower().Contains("enemy") || soundName.ToLower().Contains("monster"))
            return AudioCategory.Enemy;

        return AudioCategory.SFX;
    }

    // ======================= BACKWARD COMPATIBLE METHODS =======================

    public bool HasSFX(string soundName)
    {
        return sfxDictionary.ContainsKey(soundName);
    }

    public AudioClip GetCurrentMusic()
    {
        AudioSource currentSource = usingPrimarySource ? musicSource : musicSource2;
        return currentSource.clip;
    }

    public bool IsPlayingMusic()
    {
        AudioSource currentSource = usingPrimarySource ? musicSource : musicSource2;
        return currentSource.isPlaying;
    }

    public bool IsFading()
    {
        return isFading;
    }

    public void PlayMusicImmediate(AudioClip newMusic)
    {
        if (newMusic == null)
        {
            Debug.LogWarning("Cannot play null music clip");
            return;
        }

        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            isFading = false;
        }

        musicSource.Stop();
        musicSource2.Stop();

        musicSource.clip = newMusic;
        musicSource.volume = CalculateFinalVolume(AudioCategory.Music, 1f);
        musicSource.Play();

        usingPrimarySource = true;
    }

    public void PlayMusicWithFade(AudioClip newMusic)
    {
        PlayMusicWithCrossfade(newMusic);
    }

    public void StopMusicImmediate()
    {
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            isFading = false;
        }

        musicSource.Stop();
        musicSource2.Stop();
    }

    public void TryFixCommonIssues()
    {
        Debug.Log("🔧 Attempting to fix common audio issues...");
        int fixCount = 0;

        AudioSource[] sources = FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
        foreach (var source in sources)
        {
            if (Mathf.Abs(source.pitch - 1.0f) > 0.01f)
            {
                source.pitch = 1.0f;
                fixCount++;
            }
        }

        if (Mathf.Abs(Time.timeScale - 1.0f) > 0.01f)
        {
            Time.timeScale = 1.0f;
            fixCount++;
        }

        AudioListener[] listeners = FindObjectsByType<AudioListener>(FindObjectsSortMode.None);
        if (listeners.Length > 1)
        {
            for (int i = 1; i < listeners.Length; i++)
            {
                listeners[i].enabled = false;
                fixCount++;
            }
        }

        if (AudioListener.pause)
        {
            AudioListener.pause = false;
            fixCount++;
        }

        AudioListener.volume = 1f;

        Debug.Log($"🔧 Fixed {fixCount} issues");
    }

    public void ResetVolumesToDefault()
    {
        SetMasterVolume(1.0f);
        SetMusicVolume(0.7f);
        SetSFXVolume(1.0f);
        SetUIVolume(1.0f);
        SetPlayerVolume(1.0f);
        SetEnemyVolume(0.9f);
        Debug.Log("🔊 All volumes reset to default");
    }

    // ======================= VOLUME SETTINGS =======================

    private void LoadVolumeSettings()
    {
        masterVolume = PlayerPrefs.GetFloat("MasterVolume", 0.8f);
        musicVolume = PlayerPrefs.GetFloat("MusicVolume", 0.6f);
        sfxVolume = PlayerPrefs.GetFloat("SFXVolume", 1.0f);
        uiVolume = PlayerPrefs.GetFloat("UIVolume", 0.8f);
        playerVolume = PlayerPrefs.GetFloat("PlayerVolume", 1.0f);
        enemyVolume = PlayerPrefs.GetFloat("EnemyVolume", 0.9f);

        UpdateAllVolumes();
    }

    public void SaveVolumeSettings()
    {
        PlayerPrefs.SetFloat("MasterVolume", masterVolume);
        PlayerPrefs.SetFloat("MusicVolume", musicVolume);
        PlayerPrefs.SetFloat("SFXVolume", sfxVolume);
        PlayerPrefs.SetFloat("UIVolume", uiVolume);
        PlayerPrefs.SetFloat("PlayerVolume", playerVolume);
        PlayerPrefs.SetFloat("EnemyVolume", enemyVolume);
        PlayerPrefs.Save();
        Debug.Log("💾 Volume settings saved");
    }

    public void UpdateAllVolumes()
    {
        // Update music sources
        if (musicSource != null)
        {
            musicSource.volume = CalculateFinalVolume(AudioCategory.Music, 1f);
        }

        if (musicSource2 != null)
        {
            musicSource2.volume = CalculateFinalVolume(AudioCategory.Music, 1f);
        }

        Debug.Log($"🔊 Volume Update");
    }

    // ======================= VOLUME SETTERS =======================

    public void SetMasterVolume(float volume)
    {
        masterVolume = Mathf.Clamp01(volume);
        UpdateAllVolumes();
        PlayerPrefs.SetFloat("MasterVolume", masterVolume);

        if (masterVolume <= 0.01f)
        {
            Debug.Log("🔇 MASTER VOLUME IS 0 - ALL AUDIO SHOULD BE SILENT");
        }
    }

    public void SetMusicVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);
        UpdateAllVolumes();
        PlayerPrefs.SetFloat("MusicVolume", musicVolume);
    }

    public void SetSFXVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
        UpdateAllVolumes();
        PlayerPrefs.SetFloat("SFXVolume", sfxVolume);
    }

    public void SetUIVolume(float volume)
    {
        uiVolume = Mathf.Clamp01(volume);
        UpdateAllVolumes();
        PlayerPrefs.SetFloat("UIVolume", uiVolume);
    }

    public void SetPlayerVolume(float volume)
    {
        playerVolume = Mathf.Clamp01(volume);
        UpdateAllVolumes();
        PlayerPrefs.SetFloat("PlayerVolume", playerVolume);
    }

    public void SetEnemyVolume(float volume)
    {
        enemyVolume = Mathf.Clamp01(volume);
        UpdateAllVolumes();
        PlayerPrefs.SetFloat("EnemyVolume", enemyVolume);
    }

    // ======================= PLAYBACK METHODS =======================

    public void PlayMusicWithCrossfade(AudioClip newMusic)
    {
        if (newMusic == null) return;

        AudioSource currentSource = usingPrimarySource ? musicSource : musicSource2;
        AudioSource nextSource = usingPrimarySource ? musicSource2 : musicSource;

        if (currentSource.clip == newMusic && currentSource.isPlaying) return;

        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
            isFading = false;
        }

        fadeCoroutine = StartCoroutine(CrossfadeToNewTrack(newMusic));
    }

    private IEnumerator CrossfadeToNewTrack(AudioClip newMusic)
    {
        isFading = true;
        AudioSource currentSource = usingPrimarySource ? musicSource : musicSource2;
        AudioSource nextSource = usingPrimarySource ? musicSource2 : musicSource;

        nextSource.clip = newMusic;
        nextSource.volume = 0f;
        nextSource.Play();

        float timer = 0f;
        float currentMusicVol = CalculateFinalVolume(AudioCategory.Music, 1f);

        while (timer < fadeDuration)
        {
            timer += Time.deltaTime;
            float progress = timer / fadeDuration;

            currentSource.volume = Mathf.Lerp(currentMusicVol, 0f, progress);
            nextSource.volume = Mathf.Lerp(0f, currentMusicVol, progress);

            yield return null;
        }

        currentSource.volume = 0f;
        nextSource.volume = currentMusicVol;
        currentSource.Stop();
        usingPrimarySource = !usingPrimarySource;
        isFading = false;
    }

    public void PlayNextTrackWithCrossfade()
    {
        if (backgroundMusicTracks.Length == 0) return;
        currentTrackIndex = (currentTrackIndex + 1) % backgroundMusicTracks.Length;
        PlayMusicWithCrossfade(backgroundMusicTracks[currentTrackIndex]);
    }

    public void PlayTrackWithCrossfade(int trackIndex)
    {
        if (trackIndex >= 0 && trackIndex < backgroundMusicTracks.Length)
        {
            currentTrackIndex = trackIndex;
            PlayMusicWithCrossfade(backgroundMusicTracks[trackIndex]);
        }
    }

    public void StopMusicWithCrossfade()
    {
        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
        }
        fadeCoroutine = StartCoroutine(CrossfadeOutAndStop());
    }

    private IEnumerator CrossfadeOutAndStop()
    {
        isFading = true;
        AudioSource currentSource = usingPrimarySource ? musicSource : musicSource2;

        if (currentSource.isPlaying)
        {
            float startVolume = currentSource.volume;
            float timer = 0f;

            while (timer < fadeDuration)
            {
                timer += Time.deltaTime;
                currentSource.volume = Mathf.Lerp(startVolume, 0f, timer / fadeDuration);
                yield return null;
            }
        }

        musicSource.Stop();
        musicSource2.Stop();
        isFading = false;
    }

    // ======================= SFX PLAYBACK =======================

    public void PlaySFX(string soundName)
    {
        if (string.IsNullOrEmpty(soundName))
        {
            Debug.LogWarning("⚠️ Sound name is null or empty");
            return;
        }

        if (sfxDictionary.ContainsKey(soundName))
        {
            AudioClip clip = sfxDictionary[soundName];
            SFXEntry entry = sfxDatabase.Find(x => x.soundName == soundName);
            float baseVolume = entry != null ? entry.defaultVolume : 1.0f;
            AudioCategory category = GetCategoryForSound(soundName);

            float finalVolume = CalculateFinalVolume(category, baseVolume);

            if (masterVolume <= 0.01f && finalVolume <= 0.01f)
            {
                return;
            }

            AudioSource sourceToUse = sfxSource;
            if (category == AudioCategory.UI && uiSource != null)
                sourceToUse = uiSource;
            else if (category == AudioCategory.Player && playerSource != null)
                sourceToUse = playerSource;

            if (sourceToUse != null)
            {
                sourceToUse.PlayOneShot(clip, finalVolume);
            }
        }
        else
        {
            Debug.LogWarning($"⚠️ SFX not found: {soundName}");
        }
    }

    public void PlaySFX(AudioClip clip, float volume = 1.0f)
    {
        if (clip == null) return;

        float finalVolume = CalculateFinalVolume(AudioCategory.SFX, volume);

        if (masterVolume <= 0.01f && finalVolume <= 0.01f)
        {
            return;
        }

        if (sfxSource != null)
        {
            sfxSource.PlayOneShot(clip, finalVolume);
        }
    }

    public void PlayUISound(AudioClip clip, float volume = 1.0f)
    {
        if (clip == null) return;

        float finalVolume = CalculateFinalVolume(AudioCategory.UI, volume);

        if (masterVolume <= 0.01f && finalVolume <= 0.01f)
        {
            return;
        }

        if (uiSource != null)
        {
            uiSource.PlayOneShot(clip, finalVolume);
        }
    }

    public void PlayUISound(string soundName)
    {
        PlaySFX(soundName);
    }

    public void PlayPlayerSound(AudioClip clip, float volume = 1.0f)
    {
        if (clip == null) return;

        float finalVolume = CalculateFinalVolume(AudioCategory.Player, volume);

        if (masterVolume <= 0.01f && finalVolume <= 0.01f)
        {
            return;
        }

        if (playerSource != null)
        {
            playerSource.PlayOneShot(clip, finalVolume);
        }
    }

    public void PlayPlayerSound(string soundName)
    {
        if (sfxDictionary.ContainsKey(soundName))
        {
            AudioClip clip = sfxDictionary[soundName];
            PlayPlayerSound(clip);
        }
    }

    public void PlayEnemySound(AudioClip clip, float volume = 1.0f)
    {
        if (clip == null) return;

        float finalVolume = CalculateFinalVolume(AudioCategory.Enemy, volume);

        if (masterVolume <= 0.01f && finalVolume <= 0.01f)
        {
            return;
        }

        if (sfxSource != null)
        {
            sfxSource.PlayOneShot(clip, finalVolume);
        }
    }

    // ======================= 3D AUDIO METHODS =======================

    /// <summary>
    /// 🔥 ADDED BACK: Play 3D sound effect with AudioClip
    /// </summary>
    public void PlaySoundEffect3D(AudioClip clip, Vector3 position, float volume = 1.0f)
    {
        if (clip == null) return;

        float finalVolume = CalculateFinalVolume(AudioCategory.SFX, volume) * spatialVolumeBoost;

        if (masterVolume <= 0.01f && finalVolume <= 0.01f)
        {
            return;
        }

        GameObject soundObject = new GameObject("Temp3DAudio");
        soundObject.transform.position = position;
        AudioSource tempSource = soundObject.AddComponent<AudioSource>();
        tempSource.clip = clip;
        tempSource.volume = Mathf.Clamp01(finalVolume);
        tempSource.spatialBlend = 1f;
        tempSource.Play();
        Destroy(soundObject, clip.length + 0.1f);
    }

    /// <summary>
    /// 🔥 ADDED BACK: Play 3D sound effect by name
    /// </summary>
    public void PlaySoundEffect3D(string soundName, Vector3 position)
    {
        if (sfxDictionary.ContainsKey(soundName))
        {
            AudioClip clip = sfxDictionary[soundName];
            SFXEntry entry = sfxDatabase.Find(x => x.soundName == soundName);
            float baseVolume = entry != null ? entry.defaultVolume : 1.0f;
            AudioCategory category = GetCategoryForSound(soundName);

            float finalVolume = CalculateFinalVolume(category, baseVolume) * spatialVolumeBoost;

            if (masterVolume <= 0.01f && finalVolume <= 0.01f)
            {
                return;
            }

            GameObject soundObject = new GameObject("Temp3DAudio");
            soundObject.transform.position = position;
            AudioSource tempSource = soundObject.AddComponent<AudioSource>();
            tempSource.clip = clip;
            tempSource.volume = Mathf.Clamp01(finalVolume);
            tempSource.spatialBlend = 1f;
            tempSource.Play();
            Destroy(soundObject, clip.length + 0.1f);
        }
    }

    /// <summary>
    /// 🔥 ADDED BACK: Play 3D sound with category specification
    /// </summary>
    public void PlaySoundEffect3D(AudioClip clip, Vector3 position, float volume = 1.0f, AudioCategory category = AudioCategory.SFX)
    {
        if (clip == null) return;

        float finalVolume = CalculateFinalVolume(category, volume) * spatialVolumeBoost;

        if (masterVolume <= 0.01f && finalVolume <= 0.01f)
        {
            return;
        }

        GameObject soundObject = new GameObject("Temp3DAudio");
        soundObject.transform.position = position;
        AudioSource tempSource = soundObject.AddComponent<AudioSource>();
        tempSource.clip = clip;
        tempSource.volume = Mathf.Clamp01(finalVolume);
        tempSource.spatialBlend = 1f;
        tempSource.Play();
        Destroy(soundObject, clip.length + 0.1f);
    }

    // ======================= DATABASE METHODS =======================

    /// <summary>
    /// 🔥 ADDED BACK: Add SFX to database with all parameters
    /// </summary>
    public void AddSFXToDatabase(string soundName, AudioClip clip, float volume = 1.0f, AudioCategory category = AudioCategory.SFX)
    {
        SFXEntry newEntry = new SFXEntry();
        newEntry.soundName = soundName;
        newEntry.clip = clip;
        newEntry.defaultVolume = volume;
        newEntry.category = category;
        sfxDatabase.Add(newEntry);

        if (!sfxDictionary.ContainsKey(soundName))
        {
            sfxDictionary.Add(soundName, clip);
            soundCategories[soundName] = category;
        }

        Debug.Log($"✅ Added {category} sound to database: {soundName}");
    }

    /// <summary>
    /// 🔥 ADDED BACK: Add SFX to database (backward compatible version)
    /// </summary>
    public void AddSFXToDatabase(string soundName, AudioClip clip, float volume = 1.0f)
    {
        AddSFXToDatabase(soundName, clip, volume, AudioCategory.SFX);
    }

    public AudioClip GetSFXClip(string soundName)
    {
        if (sfxDictionary.ContainsKey(soundName))
        {
            return sfxDictionary[soundName];
        }
        return null;
    }

    // ======================= OTHER METHODS =======================

    public void StopAllAudio()
    {
        if (musicSource != null) musicSource.Stop();
        if (musicSource2 != null) musicSource2.Stop();
        if (sfxSource != null) sfxSource.Stop();
        if (uiSource != null) uiSource.Stop();
        if (playerSource != null) playerSource.Stop();
    }

    public void StopAllSFX()
    {
        if (sfxSource != null) sfxSource.Stop();
    }

    public void SetMusicVolumeOnly(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);
        UpdateAllVolumes();
    }

    public void ToggleAllAudio()
    {
        isMuted = !isMuted;

        if (isMuted)
        {
            float previousMaster = masterVolume;
            PlayerPrefs.SetFloat("PreviousMasterVolume", previousMaster);
            SetMasterVolume(0f);
            Debug.Log("🔇 Audio muted (master volume = 0)");
        }
        else
        {
            float previousVolume = PlayerPrefs.GetFloat("PreviousMasterVolume", 0.8f);
            SetMasterVolume(previousVolume);
            Debug.Log($"🔊 Audio unmuted (master volume = {previousVolume:F2})");
        }
    }

    public void ToggleMute()
    {
        isMuted = !isMuted;
        AudioSource currentSource = usingPrimarySource ? musicSource : musicSource2;
        if (currentSource != null)
        {
            if (isMuted)
            {
                float previousMusic = musicVolume;
                PlayerPrefs.SetFloat("PreviousMusicVolume", previousMusic);
                SetMusicVolume(0f);
            }
            else
            {
                float previousVolume = PlayerPrefs.GetFloat("PreviousMusicVolume", 0.6f);
                SetMusicVolume(previousVolume);
            }
        }
    }

    // ======================= CONTEXT MENU METHODS =======================

    [ContextMenu("TEST Volume 100%")]
    public void TestVolumeMax()
    {
        SetMasterVolume(1.0f);
        SetMusicVolume(1.0f);
        SetSFXVolume(1.0f);
        SetUIVolume(1.0f);
        SetPlayerVolume(1.0f);
        SetEnemyVolume(1.0f);
        Debug.Log("🔊 All volumes set to 100%");
    }

    [ContextMenu("TEST Immediate Play - Track 1")]
    public void TestImmediatePlay1()
    {
        if (backgroundMusicTracks.Length > 0)
        {
            PlayMusicImmediate(backgroundMusicTracks[0]);
        }
    }

    [ContextMenu("TEST Immediate Play - Track 2")]
    public void TestImmediatePlay2()
    {
        if (backgroundMusicTracks.Length > 1)
        {
            PlayMusicImmediate(backgroundMusicTracks[1]);
        }
    }

    [ContextMenu("TEST Crossfade - Track 1")]
    public void TestCrossfadePlay1()
    {
        if (backgroundMusicTracks.Length > 0)
        {
            PlayMusicWithCrossfade(backgroundMusicTracks[0]);
        }
    }

    [ContextMenu("TEST Crossfade - Track 2")]
    public void TestCrossfadePlay2()
    {
        if (backgroundMusicTracks.Length > 1)
        {
            PlayMusicWithCrossfade(backgroundMusicTracks[1]);
        }
    }

    [ContextMenu("TEST Next Track Crossfade")]
    public void TestNextTrackCrossfade()
    {
        PlayNextTrackWithCrossfade();
    }

    [ContextMenu("TEST Stop With Crossfade")]
    public void TestStopWithCrossfade()
    {
        StopMusicWithCrossfade();
    }

    [ContextMenu("Debug Audio Status")]
    public void DebugAudioStatus()
    {
        Debug.Log("=== 🎵 AUDIO MANAGER STATUS ===");
        AudioSource currentSource = usingPrimarySource ? musicSource : musicSource2;
        Debug.Log($"Is Playing: {currentSource.isPlaying}");
        Debug.Log($"Current Clip: {currentSource.clip?.name ?? "None"}");
        Debug.Log($"Volume: {currentSource.volume}");
        Debug.Log($"Is Crossfading: {isFading}");
        Debug.Log($"Master Volume: {masterVolume}");
        Debug.Log($"Music Volume: {musicVolume}");
        Debug.Log($"SFX Volume: {sfxVolume}");
        Debug.Log($"UI Volume: {uiVolume}");
        Debug.Log($"Player Volume: {playerVolume}");
        Debug.Log($"Enemy Volume: {enemyVolume}");
    }

    [ContextMenu("FIND All Audio Sources")]
    public void FindAllAudioSources()
    {
        AudioSource[] allAudioSources = FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
        Debug.Log($"=== 🔊 FOUND {allAudioSources.Length} AUDIO SOURCES ===");
        int playingCount = 0;
        foreach (AudioSource source in allAudioSources)
        {
            if (source.isPlaying)
            {
                playingCount++;
                Debug.Log($"🔊 PLAYING: {source.gameObject.name} - Clip: {source.clip?.name ?? "None"} - Volume: {source.volume}");
            }
        }
        Debug.Log($"📊 Summary: {playingCount} out of {allAudioSources.Length} playing");
    }

    [ContextMenu("STOP All Music")]
    public void StopAllMusic()
    {
        AudioSource[] allAudioSources = FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
        int stoppedCount = 0;
        foreach (AudioSource source in allAudioSources)
        {
            if (source.isPlaying && source.clip != null)
            {
                stoppedCount++;
                source.Stop();
            }
        }
        if (musicSource != null && musicSource.isPlaying)
        {
            musicSource.Stop();
            stoppedCount++;
        }
        if (musicSource2 != null && musicSource2.isPlaying)
        {
            musicSource2.Stop();
            stoppedCount++;
        }
        Debug.Log($"✅ STOPPED {stoppedCount} AUDIO SOURCES");
    }

    [ContextMenu("TEST SFX Play - First Sound")]
    public void TestSFXPlay()
    {
        if (sfxDatabase.Count > 0)
        {
            PlaySFX(sfxDatabase[0].soundName);
        }
        else
        {
            Debug.LogWarning("⚠️ No SFX in database");
        }
    }

    [ContextMenu("TEST UI Sound - First Sound")]
    public void TestUISound()
    {
        if (sfxDatabase.Count > 0)
        {
            PlayUISound(sfxDatabase[0].soundName);
        }
        else
        {
            Debug.LogWarning("⚠️ No SFX in database");
        }
    }

    [ContextMenu("TEST 3D Sound - First Sound")]
    public void Test3DSound()
    {
        if (sfxDatabase.Count > 0)
        {
            PlaySoundEffect3D(sfxDatabase[0].soundName, Vector3.zero);
        }
        else
        {
            Debug.LogWarning("⚠️ No SFX in database");
        }
    }

    [ContextMenu("RELOAD SFX Database")]
    public void ReloadSFXDatabase()
    {
        InitializeSFXDictionary();
    }

    [ContextMenu("Show Audio Statistics")]
    public void ShowAudioStatistics()
    {
        Debug.Log("=== 📊 AUDIO STATISTICS ===");
        Debug.Log($"Music Tracks: {backgroundMusicTracks.Length}");
        Debug.Log($"SFX Database Entries: {sfxDatabase.Count}");
        Debug.Log($"Master Volume: {masterVolume}");
        Debug.Log($"Music Volume: {musicVolume}");
        Debug.Log($"SFX Volume: {sfxVolume}");
        Debug.Log($"UI Volume: {uiVolume}");
        Debug.Log($"Player Volume: {playerVolume}");
        Debug.Log($"Enemy Volume: {enemyVolume}");
        Debug.Log($"Muted: {isMuted}");
        Debug.Log($"Is Crossfading: {isFading}");
    }

    [ContextMenu("Clean and Rebuild Database")]
    public void CleanAndRebuildDatabase()
    {
        sfxDatabase.RemoveAll(entry => entry.clip == null || string.IsNullOrEmpty(entry.soundName));
        InitializeSFXDictionary();
        Debug.Log($"🧹 Database cleaned: {sfxDatabase.Count} valid entries");
    }

    [ContextMenu("Add Dialogue Sounds to Database")]
    public void AddDialogueSoundsToDatabase()
    {
        AddSFXToDatabase("dialogue_appear", null, 1.0f, AudioCategory.Dialogue);
        AddSFXToDatabase("choice_select", null, 1.0f, AudioCategory.Dialogue);
        AddSFXToDatabase("typing", null, 0.3f, AudioCategory.Dialogue);
        Debug.Log("✅ Dialogue sounds added to database");
    }

    public void SyncWithMenuVolume(float menuVolume)
    {
        SetMasterVolume(menuVolume);

        if (!PlayerPrefs.HasKey("MusicVolume") || !PlayerPrefs.HasKey("SFXVolume"))
        {
            SetMusicVolume(menuVolume);
            SetSFXVolume(menuVolume);
            SetUIVolume(menuVolume);
        }
    }

    public void PlayNextTrackWithFade()
    {
        PlayNextTrackWithCrossfade();
    }

    [ContextMenu("DEBUG: Check All Volumes")]
    public void DebugCheckAllVolumes()
    {
        Debug.Log("=== 🔍 VOLUME DIAGNOSTICS ===");
        Debug.Log($"Master Volume: {masterVolume}");
        Debug.Log($"Music Volume: {musicVolume}");
        Debug.Log($"Music Calculated: {CalculateFinalVolume(AudioCategory.Music, 1f)}");

        if (musicSource != null)
        {
            Debug.Log($"Music Source Volume: {musicSource.volume}");
            Debug.Log($"Music Source Playing: {musicSource.isPlaying}");
        }

        Debug.Log($"AudioListener.volume: {AudioListener.volume}");

        if (masterVolume <= 0.01f && musicSource != null && musicSource.isPlaying)
        {
            Debug.LogError("❌ PROBLEM: Music playing with master volume = 0!");
        }
    }

    [ContextMenu("DEBUG: Force Silence")]
    public void DebugForceSilence()
    {
        Debug.Log("🔇 FORCING COMPLETE SILENCE");
        SetMasterVolume(0f);

        if (musicSource != null) musicSource.Stop();
        if (musicSource2 != null) musicSource2.Stop();
        if (sfxSource != null) sfxSource.Stop();
        if (uiSource != null) uiSource.Stop();
        if (playerSource != null) playerSource.Stop();

        AudioSource[] allSources = FindObjectsByType<AudioSource>(FindObjectsSortMode.None);
        foreach (AudioSource source in allSources)
        {
            source.Stop();
        }

        Debug.Log($"✅ Stopped {allSources.Length} audio sources");
    }

    void Update()
    {
        // Safety check
        if (masterVolume <= 0.01f)
        {
            if (musicSource != null && musicSource.isPlaying && musicSource.volume > 0.01f)
            {
                musicSource.Stop();
            }
            if (musicSource2 != null && musicSource2.isPlaying && musicSource2.volume > 0.01f)
            {
                musicSource2.Stop();
            }
        }
    }
}