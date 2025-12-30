using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Sistema audio per mostri che emette versi casuali a intervalli regolari
/// Utilizza l'AudioManager esistente per la riproduzione dei suoni
/// </summary>
public class MonsterSound : MonoBehaviour
{
    [Header("Configurazione Audio")]
    [Tooltip("Lista di AudioClip per i versi casuali del mostro")]
    [SerializeField] private List<AudioClip> monsterSounds = new List<AudioClip>();

    [Header("Timing")]
    [Tooltip("Intervallo minimo tra un verso e l'altro (in secondi)")]
    [SerializeField] private float minInterval = 10f;

    [Tooltip("Intervallo massimo tra un verso e l'altro (in secondi)")]
    [SerializeField] private float maxInterval = 30f;

    [Header("Impostazioni Audio")]
    [Tooltip("Volume base per i versi (0-1)")]
    [SerializeField][Range(0f, 1f)] private float baseVolume = 0.7f;

    [Tooltip("Randomizzazione del volume (± questo valore)")]
    [SerializeField][Range(0f, 0.5f)] private float volumeRandomness = 0.1f;

    [Tooltip("Randomizzazione del pitch (± questo valore)")]
    [SerializeField][Range(0f, 0.3f)] private float pitchRandomness = 0.05f;

    [Header("Controllo Stato")]
    [Tooltip("Abilita/disabilita l'emissione di versi")]
    [SerializeField] private bool isActive = true;

    [Tooltip("Il mostro deve essere visibile per emettere versi?")]
    [SerializeField] private bool requireVisibility = false;

    [Tooltip("Distanza massima dal player per emettere versi")]
    [SerializeField] private float maxDistanceToPlayer = 50f;

    [Header("Integrazione AudioManager")]
    [Tooltip("Registra automaticamente i suoni con AudioManager all'avvio")]
    [SerializeField] private bool autoRegisterWithAudioManager = true;

    [Tooltip("Prefisso per i nomi dei suoni nell'AudioManager")]
    [SerializeField] private string soundNamePrefix = "Monster_";

    [Header("Debug")]
    [Tooltip("Mostra messaggi di debug in console")]
    [SerializeField] private bool showDebugLogs = true;

    /// <summary>
    /// Timer per il prossimo verso
    /// </summary>
    private float nextSoundTimer = 0f;

    /// <summary>
    /// Riferimento al player (per la distanza)
    /// </summary>
    private GameObject player;

    /// <summary>
    /// Renderer per controllare la visibilità
    /// </summary>
    private Renderer monsterRenderer;

    /// <summary>
    /// Dizionario per mappare i nomi dei suoni nei registri AudioManager
    /// </summary>
    private Dictionary<AudioClip, string> soundNameMapping = new Dictionary<AudioClip, string>();

    void Start()
    {
        // Trova il player
        player = GameObject.FindGameObjectWithTag("Player");
        if (player == null && showDebugLogs)
            Debug.LogWarning("⚠️ Nessun player trovato con tag 'Player'");

        // Ottieni il renderer per controllare la visibilità
        monsterRenderer = GetComponent<Renderer>();

        // Registra i suoni con AudioManager
        if (autoRegisterWithAudioManager)
        {
            RegisterSoundsWithAudioManager();
        }

        // Imposta il timer iniziale
        ResetTimer();

        if (showDebugLogs)
            Debug.Log($"✅ MonsterSound inizializzato su {gameObject.name} con {monsterSounds.Count} suoni");
    }

    void Update()
    {
        if (!isActive) return;
        if (monsterSounds.Count == 0) return;
        if (AudioManager.instance == null)
        {
            if (showDebugLogs && Time.frameCount % 60 == 0)
                Debug.LogWarning("⚠️ AudioManager non trovato per MonsterSound");
            return;
        }

        // Controlla se possiamo emettere un verso
        if (CanPlaySound())
        {
            // Aggiorna il timer
            nextSoundTimer -= Time.deltaTime;

            // Se è il momento di emettere un verso
            if (nextSoundTimer <= 0f)
            {
                PlayRandomSound();
                ResetTimer();
            }
        }
    }

    /// <summary>
    /// Controlla se possiamo emettere un verso
    /// </summary>
    private bool CanPlaySound()
    {
        // Controllo visibilità
        if (requireVisibility && monsterRenderer != null && !monsterRenderer.isVisible)
        {
            return false;
        }

        // Controllo distanza dal player
        if (player != null)
        {
            float distance = Vector3.Distance(transform.position, player.transform.position);
            if (distance > maxDistanceToPlayer)
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Riproduce un suono casuale dalla lista usando AudioManager
    /// </summary>
    private void PlayRandomSound()
    {
        if (monsterSounds.Count == 0) return;
        if (AudioManager.instance == null) return;

        int randomIndex = Random.Range(0, monsterSounds.Count);
        AudioClip selectedClip = monsterSounds[randomIndex];
        if (selectedClip == null) return;

        float finalVolume = CalculateRandomizedVolume();

        // USIAMO LA NUOVA CATEGORIA ENEMY!
        AudioManager.instance.PlaySoundEffect3D(
            selectedClip,
            transform.position,
            finalVolume,
            AudioManager.AudioCategory.Enemy  // <-- IMPORTANTE!
        );

        if (showDebugLogs)
            Debug.Log($"👹 Mostro {gameObject.name} emette: {selectedClip.name} (Cat: Enemy)");
    }

    /// <summary>
    /// Calcola il volume con randomizzazione
    /// </summary>
    private float CalculateRandomizedVolume()
    {
        float volumeVariation = Random.Range(-volumeRandomness, volumeRandomness);
        return Mathf.Clamp01(baseVolume + volumeVariation);
    }

    /// <summary>
    /// Calcola il pitch con randomizzazione
    /// </summary>
    private float CalculateRandomizedPitch()
    {
        float pitchVariation = Random.Range(-pitchRandomness, pitchRandomness);
        return Mathf.Clamp(1f + pitchVariation, 0.5f, 2f);
    }

    /// <summary>
    /// Resetta il timer per il prossimo verso
    /// </summary>
    private void ResetTimer()
    {
        nextSoundTimer = Random.Range(minInterval, maxInterval);

        if (showDebugLogs && monsterSounds.Count > 0)
            Debug.Log($"⏱️ {gameObject.name} - Prossimo verso tra {nextSoundTimer:F1} secondi");
    }

    /// <summary>
    /// Registra tutti i suoni con AudioManager
    /// </summary>
    private void RegisterSoundsWithAudioManager()
    {
        if (AudioManager.instance == null)
        {
            if (showDebugLogs)
                Debug.LogWarning("⚠️ AudioManager non trovato - impossibile registrare suoni");
            return;
        }

        if (monsterSounds.Count == 0)
        {
            if (showDebugLogs)
                Debug.LogWarning("⚠️ Nessun suono da registrare con AudioManager");
            return;
        }

        soundNameMapping.Clear();
        int registeredCount = 0;

        foreach (AudioClip clip in monsterSounds)
        {
            if (clip == null) continue;

            // Crea un nome unico per il suono
            string soundName = $"{soundNamePrefix}{gameObject.name}_{clip.name}";
            soundNameMapping[clip] = soundName;

            // Registra con AudioManager
            if (!AudioManager.instance.HasSFX(soundName))
            {
                AudioManager.instance.AddSFXToDatabase(soundName, clip, baseVolume);
                registeredCount++;
            }
        }

        if (showDebugLogs)
            Debug.Log($"✅ Registrati {registeredCount} suoni con AudioManager");
    }

    /// <summary>
    /// Forza l'emissione di un verso immediatamente usando AudioManager
    /// </summary>
    /// <param name="specificIndex">Indice specifico del suono (-1 per casuale)</param>
    public void PlaySoundImmediate(int specificIndex = -1)
    {
        if (monsterSounds.Count == 0) return;
        if (AudioManager.instance == null) return;

        AudioClip clipToPlay;
        if (specificIndex >= 0 && specificIndex < monsterSounds.Count)
        {
            clipToPlay = monsterSounds[specificIndex];
        }
        else
        {
            int randomIndex = Random.Range(0, monsterSounds.Count);
            clipToPlay = monsterSounds[randomIndex];
        }

        if (clipToPlay == null) return;

        float finalVolume = CalculateRandomizedVolume();

        // USIAMO LA CATEGORIA ENEMY
        AudioManager.instance.PlaySoundEffect3D(
            clipToPlay,
            transform.position,
            finalVolume,
            AudioManager.AudioCategory.Enemy  // <-- IMPORTANTE!
        );

        ResetTimer();
    }

    /// <summary>
    /// Riproduce un verso specifico per un evento (come attacco o danno)
    /// </summary>
    /// <param name="clip">Il clip audio da riprodurre</param>
    /// <param name="volume">Volume specifico (usa -1 per volume base)</param>
    public void PlaySoundForEvent(AudioClip clip, float volume = -1f)
    {
        if (clip == null) return;
        if (AudioManager.instance == null) return;

        float finalVolume = (volume >= 0) ? Mathf.Clamp01(volume) : baseVolume;

        AudioManager.instance.PlaySoundEffect3D(clip, transform.position, finalVolume);

        if (showDebugLogs)
            Debug.Log($"🔊 [EVENTO] Mostro {gameObject.name} emette: {clip.name} per evento");
    }

    /// <summary>
    /// Aggiunge un AudioClip alla lista e lo registra con AudioManager
    /// </summary>
    public void AddSound(AudioClip newSound)
    {
        if (newSound != null && !monsterSounds.Contains(newSound))
        {
            monsterSounds.Add(newSound);

            // Registra con AudioManager se necessario
            if (autoRegisterWithAudioManager && AudioManager.instance != null)
            {
                string soundName = $"{soundNamePrefix}{gameObject.name}_{newSound.name}";
                soundNameMapping[newSound] = soundName;
                AudioManager.instance.AddSFXToDatabase(soundName, newSound, baseVolume);
            }

            if (showDebugLogs)
                Debug.Log($"✅ Aggiunto suono: {newSound.name}");
        }
    }

    /// <summary>
    /// Rimuove un AudioClip dalla lista
    /// </summary>
    public void RemoveSound(AudioClip soundToRemove)
    {
        if (monsterSounds.Contains(soundToRemove))
        {
            // Rimuovi dalla mappatura AudioManager
            if (soundNameMapping.ContainsKey(soundToRemove))
            {
                // Nota: AudioManager non ha un metodo per rimuovere SFX, 
                // ma possiamo rimuoverlo dalla nostra mappatura locale
                soundNameMapping.Remove(soundToRemove);
            }

            monsterSounds.Remove(soundToRemove);

            if (showDebugLogs)
                Debug.Log($"🗑️ Rimosso suono: {soundToRemove.name}");
        }
    }

    /// <summary>
    /// Attiva/disattiva l'emissione di versi
    /// </summary>
    public void SetActive(bool active)
    {
        isActive = active;

        if (showDebugLogs)
            Debug.Log($"{(active ? "✅" : "⏸️")} MonsterSound {(active ? "attivato" : "disattivato")} su {gameObject.name}");
    }

    /// <summary>
    /// Imposta nuovi intervalli per i versi
    /// </summary>
    public void SetIntervals(float newMinInterval, float newMaxInterval)
    {
        minInterval = Mathf.Max(0.1f, newMinInterval);
        maxInterval = Mathf.Max(minInterval + 0.1f, newMaxInterval);

        // Aggiorna il timer corrente proporzionalmente
        float progress = 1f - (nextSoundTimer / (maxInterval - minInterval));
        nextSoundTimer = Mathf.Lerp(minInterval, maxInterval, progress);

        if (showDebugLogs)
            Debug.Log($"⏱️ {gameObject.name} - Intervalli impostati: {minInterval}-{maxInterval} secondi");
    }

    /// <summary>
    /// Aggiorna le impostazioni audio
    /// </summary>
    public void UpdateAudioSettings(float newBaseVolume, float newVolumeRandomness, float newPitchRandomness)
    {
        baseVolume = Mathf.Clamp01(newBaseVolume);
        volumeRandomness = Mathf.Clamp(newVolumeRandomness, 0f, 0.5f);
        pitchRandomness = Mathf.Clamp(newPitchRandomness, 0f, 0.3f);

        if (showDebugLogs)
            Debug.Log($"🔊 {gameObject.name} - Impostazioni audio aggiornate: Vol={baseVolume}, VolRand={volumeRandomness}, PitchRand={pitchRandomness}");
    }

    /// <summary>
    /// Controlla se l'AudioManager è disponibile
    /// </summary>
    public bool IsAudioManagerAvailable()
    {
        return AudioManager.instance != null;
    }

    /// <summary>
    /// Metodo per il menu contestuale (debug)
    /// </summary>
    [ContextMenu("Test Suono Casuale")]
    private void TestRandomSound()
    {
        PlaySoundImmediate();
    }

    /// <summary>
    /// Metodo per il menu contestuale (debug) - Test AudioManager
    /// </summary>
    [ContextMenu("Test Connessione AudioManager")]
    private void TestAudioManagerConnection()
    {
        Debug.Log($"=== 🔗 TEST AUDIOMANAGER CONNECTION ===");
        Debug.Log($"AudioManager.instance: {AudioManager.instance}");
        Debug.Log($"Suoni registrati: {soundNameMapping.Count}");
        Debug.Log($"Suoni disponibili: {monsterSounds.Count}");

        if (AudioManager.instance != null)
        {
            foreach (var mapping in soundNameMapping)
            {
                bool hasSFX = AudioManager.instance.HasSFX(mapping.Value);
                Debug.Log($"  {mapping.Value}: {(hasSFX ? "✅ Registrato" : "❌ Non trovato")}");
            }
        }
    }

    /// <summary>
    /// Metodo per il menu contestuale (debug)
    /// </summary>
    [ContextMenu("Debug Stato")]
    private void DebugStatus()
    {
        Debug.Log($"=== 🎭 MONSTER SOUND STATUS ===");
        Debug.Log($"GameObject: {gameObject.name}");
        Debug.Log($"Attivo: {isActive}");
        Debug.Log($"Suoni disponibili: {monsterSounds.Count}");
        Debug.Log($"Suoni registrati in AudioManager: {soundNameMapping.Count}");
        Debug.Log($"Timer corrente: {nextSoundTimer:F1}s");
        Debug.Log($"Intervallo: {minInterval}-{maxInterval}s");
        Debug.Log($"AudioManager disponibile: {AudioManager.instance != null}");
        Debug.Log($"Player trovato: {player != null}");
        Debug.Log($"Visibilità richiesta: {requireVisibility}");
        Debug.Log($"Renderer: {(monsterRenderer != null ? "OK" : "Mancante")}");

        if (monsterSounds.Count > 0)
        {
            Debug.Log("Lista suoni:");
            for (int i = 0; i < monsterSounds.Count; i++)
            {
                string registeredInfo = "";
                if (soundNameMapping.ContainsKey(monsterSounds[i]))
                {
                    registeredInfo = $" -> {soundNameMapping[monsterSounds[i]]}";
                }
                Debug.Log($"  [{i}] {(monsterSounds[i] != null ? monsterSounds[i].name : "NULL")}{registeredInfo}");
            }
        }
    }

    /// <summary>
    /// Metodo per il menu contestuale (debug)
    /// </summary>
    [ContextMenu("Resetta Timer")]
    private void ResetTimerManual()
    {
        ResetTimer();
    }

    /// <summary>
    /// Metodo per il menu contestuale (debug) - Registra suoni
    /// </summary>
    [ContextMenu("Registra Suoni con AudioManager")]
    private void RegisterNow()
    {
        RegisterSoundsWithAudioManager();
    }
}