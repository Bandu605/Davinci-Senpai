// -----------------------------------------------------------------------------------------
// File: Script/QuestSystem/Quest/HarmonicTower/HarmonicSphere.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// Controller per le sfere armoniche nell'ambientazione Harmonic Towers.
/// Gestisce fisica, audio, stati di attivazione e respawn delle sfere.
/// </summary>
/// <remarks>
/// Componente chiave per il puzzle delle torri armoniche:
/// - Fisica realistica con suoni di collisione e rotolamento
/// - Sistema di respawn con punti predefiniti
/// - Integrazione audio con AudioManager
/// - Eventi per attivazione target
/// </remarks>
public class HarmonicSphere : MonoBehaviour
{
    // ===================================
    // PUBLIC DELEGATES
    // ===================================

    /// <summary>
    /// Delegato chiamato quando la sfera raggiunge un bersaglio
    /// </summary>
    public System.Action OnSphereActivated;

    // ===================================
    // SERIALIZED FIELDS - SPHERE SETTINGS
    // ===================================

    [Header("Sphere Settings")]
    [Tooltip("Punto di respawn della sfera quando cade o viene ripristinata")]
    [SerializeField] private Transform respawnPoint;

    // ===================================
    // SERIALIZED FIELDS - AUDIO SETTINGS
    // ===================================

    [Header("Audio Settings")]
    [Tooltip("Suono riprodotto quando la sfera attiva un bersaglio")]
    [SerializeField] private AudioClip activationSound;

    [Tooltip("Suono riprodotto quando la sfera respawn")]
    [SerializeField] private AudioClip respawnSound;

    [Tooltip("Suono riprodotto alle collisioni")]
    [SerializeField] private AudioClip collisionSound;

    [Tooltip("Suono di rotolamento continuo")]
    [SerializeField] private AudioClip rollingSound;

    [Tooltip("Volume base per i suoni di collisione")]
    [SerializeField] private float collisionVolume = 0.7f;

    [Tooltip("Forza minima di collisione per attivare un suono")]
    [SerializeField] private float minCollisionForce = 2f;

    // ===================================
    // PRIVATE FIELDS - COMPONENT REFERENCES
    // ===================================

    private AudioSource sphereAudioSource;  // AudioSource locale per suoni 3D
    private Rigidbody sphereRigidbody;      // Componente fisico della sfera
    private bool isActivated = false;       // Flag di attivazione (previene attivazioni multiple)

    // ===================================
    // UNITY LIFECYCLE - START
    // ===================================

    /// <summary>
    /// Inizializzazione della sfera: configura tag, componenti fisici e audio
    /// </summary>
    private void Start()
    {
        // Assicurati che la palla abbia il tag corretto
        if (!gameObject.CompareTag("HarmonicSphere"))
        {
            gameObject.tag = "HarmonicSphere";
            Debug.Log($"🔵 Tag 'HarmonicSphere' assegnato a {gameObject.name}");
        }

        // Inizializza componenti fisici
        InitializeRigidbody();

        // Inizializza sistema audio
        InitializeAudioSource();

        Debug.Log($"🔵 HarmonicSphere initialized: {gameObject.name}");
    }

    /// <summary>
    /// Inizializza il componente Rigidbody con parametri ottimizzati per le sfere
    /// </summary>
    private void InitializeRigidbody()
    {
        sphereRigidbody = GetComponent<Rigidbody>();
        if (sphereRigidbody == null)
        {
            sphereRigidbody = gameObject.AddComponent<Rigidbody>();
            Debug.Log($"🔵 Rigidbody aggiunto a {gameObject.name}");
        }

        // Configura parametri fisici ottimizzati per sfere
        sphereRigidbody.mass = 5f;                 // Massa realistica
        sphereRigidbody.linearDamping = 0.5f;      // Smorzamento movimento lineare
        sphereRigidbody.angularDamping = 0.5f;     // Smorzamento rotazione
        sphereRigidbody.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; // Rilevamento collisioni preciso
        sphereRigidbody.interpolation = RigidbodyInterpolation.Interpolate; // Interpolazione per movimento fluido
    }

    /// <summary>
    /// Inizializza l'AudioSource con parametri ottimizzati per audio 3D
    /// </summary>
    private void InitializeAudioSource()
    {
        sphereAudioSource = gameObject.AddComponent<AudioSource>();
        sphereAudioSource.playOnAwake = false;
        sphereAudioSource.loop = false;
        sphereAudioSource.spatialBlend = 1.0f;           // Audio completamente 3D
        sphereAudioSource.rolloffMode = AudioRolloffMode.Logarithmic; // Attenuazione logaritmica
        sphereAudioSource.minDistance = 1f;              // Distanza minima per volume pieno
        sphereAudioSource.maxDistance = 20f;             // Distanza massima per audio udibile
        sphereAudioSource.dopplerLevel = 0.5f;           // Effetto Doppler moderato
    }

    // ===================================
    // UNITY LIFECYCLE - UPDATE
    // ===================================

    /// <summary>
    /// Gestione continua del suono di rotolamento basato sulla velocità
    /// </summary>
    private void Update()
    {
        HandleRollingSound();
    }

    /// <summary>
    /// Gestisce la riproduzione dinamica del suono di rotolamento in base alla velocità
    /// </summary>
    private void HandleRollingSound()
    {
        if (sphereAudioSource == null || sphereRigidbody == null) return;

        float velocity = sphereRigidbody.linearVelocity.magnitude;

        // Se la sfera si sta muovendo e non sta già suonando il rolling sound
        if (velocity > 0.5f && !sphereAudioSource.isPlaying && rollingSound != null)
        {
            sphereAudioSource.clip = rollingSound;
            sphereAudioSource.volume = Mathf.Clamp(velocity / 8f, 0.1f, 0.5f) * collisionVolume;
            sphereAudioSource.loop = true;
            sphereAudioSource.Play();
        }
        // Se la sfera si è fermata, ferma il suono
        else if (velocity < 0.1f && sphereAudioSource.isPlaying && sphereAudioSource.clip == rollingSound)
        {
            sphereAudioSource.Stop();
            sphereAudioSource.loop = false;
        }
        // Aggiorna volume in base alla velocità corrente
        else if (sphereAudioSource.isPlaying && sphereAudioSource.clip == rollingSound)
        {
            sphereAudioSource.volume = Mathf.Clamp(velocity / 8f, 0.1f, 0.5f) * collisionVolume;
        }
    }

    // ===================================
    // PUBLIC METHODS - SPHERE CONTROL
    // ===================================

    /// <summary>
    /// Riposiziona la sfera al punto di respawn configurato
    /// </summary>
    /// <remarks>
    /// Resetta velocità, stato di attivazione e riproduce suono di respawn
    /// </remarks>
    public void RespawnSphere()
    {
        if (respawnPoint != null)
        {
            // Riposiziona la sfera
            transform.position = respawnPoint.position;
            transform.rotation = Quaternion.identity;

            // Resetta la fisica
            if (sphereRigidbody != null)
            {
                sphereRigidbody.linearVelocity = Vector3.zero;
                sphereRigidbody.angularVelocity = Vector3.zero;
            }

            // 🔄 SUONO RESPAWN
            if (respawnSound != null)
            {
                PlaySound(respawnSound, collisionVolume);
            }
            else
            {
                PlaySound("sphere_respawn", collisionVolume);
            }

            // Reset stato attivazione
            isActivated = false;

            Debug.Log("🔄 Sphere respawned!");
        }
        else
        {
            Debug.LogWarning("❌ No respawn point set for sphere!");
        }
    }

    // ===================================
    // UNITY PHYSICS - TRIGGER EVENTS
    // ===================================

    /// <summary>
    /// Gestisce le interazioni con trigger (bersagli, aree di respawn, trigger speciali)
    /// </summary>
    /// <param name="other">Collider dell'oggetto con cui si è interagito</param>
    private void OnTriggerEnter(Collider other)
    {
        // 🎯 Attivazione bersaglio
        if (other.CompareTag("BallTarget"))
        {
            if (!isActivated)
            {
                ActivateTarget();
            }
        }

        // ⚠️ Respawn automatico in aree pericolose
        if (other.CompareTag("Respawn"))
        {
            HandleRespawnArea();
        }

        // 🔊 Trigger speciali armonici
        if (other.CompareTag("HarmonicTrigger"))
        {
            HandleHarmonicTrigger();
        }
    }

    /// <summary>
    /// Gestisce l'attivazione di un bersaglio
    /// </summary>
    private void ActivateTarget()
    {
        Debug.Log("🎯 Sphere reached target!");

        // ✅ SUONO ATTIVAZIONE
        if (activationSound != null)
        {
            PlaySound(activationSound, 1.0f);
        }
        else
        {
            PlaySound("sphere_activation", 1.0f);
        }

        // Notifica gli ascoltatori
        OnSphereActivated?.Invoke();
        isActivated = true;

        // 🔇 FERMA SUONO ROTOLAMENTO
        if (sphereAudioSource != null && sphereAudioSource.isPlaying)
        {
            sphereAudioSource.Stop();
        }
    }

    /// <summary>
    /// Gestisce l'ingresso in aree di respawn (precipizi, buchi, ecc.)
    /// </summary>
    private void HandleRespawnArea()
    {
        Debug.Log("⚠️ Sphere touched respawn area - respawning!");

        // 🔊 SUONO CADUTA/RESPAWN
        PlaySound("sphere_fall", collisionVolume * 0.8f);

        RespawnSphere();
    }

    /// <summary>
    /// Gestisce l'attivazione di trigger armonici speciali
    /// </summary>
    private void HandleHarmonicTrigger()
    {
        PlaySound("harmonic_trigger", collisionVolume * 0.6f);
        Debug.Log("🔊 Harmonic trigger activated");
    }

    // ===================================
    // UNITY PHYSICS - COLLISION EVENTS
    // ===================================

    /// <summary>
    /// Gestisce le collisioni fisiche con altri oggetti
    /// </summary>
    /// <param name="collision">Dati della collisione</param>
    private void OnCollisionEnter(Collision collision)
    {
        Debug.Log($"🔵 Sphere collided with: {collision.gameObject.name} (Tag: {collision.gameObject.tag})");

        // 🔊 SUONO COLLISIONE (solo se sufficientemente forte)
        float collisionForce = collision.impulse.magnitude;

        if (collisionForce >= minCollisionForce)
        {
            PlayCollisionSound(collisionForce);
        }
    }

    /// <summary>
    /// Riproduce il suono di collisione in base alla forza dell'impatto
    /// </summary>
    /// <param name="force">Forza della collisione</param>
    private void PlayCollisionSound(float force)
    {
        float volume = Mathf.Clamp(force / 15f, 0.1f, 1.0f) * collisionVolume;

        if (collisionSound != null)
        {
            // Usa l'AudioSource locale per suoni 3D delle collisioni
            sphereAudioSource.PlayOneShot(collisionSound, volume);
        }
        else
        {
            // Usa suono generico dal database
            AudioClip impactClip = GetFallbackClip("sphere_impact");
            if (impactClip != null)
            {
                sphereAudioSource.PlayOneShot(impactClip, volume);
            }
        }

        Debug.Log($"🔊 Collision sound - Force: {force:F1}, Volume: {volume:F2}");
    }

    // ===================================
    // AUDIO MANAGEMENT METHODS
    // ===================================

    /// <summary>
    /// Metodo centralizzato per riprodurre suoni tramite AudioManager
    /// </summary>
    /// <param name="clip">AudioClip da riprodurre</param>
    /// <param name="volume">Volume normalizzato (0-1)</param>
    private void PlaySound(AudioClip clip, float volume = 1.0f)
    {
        if (clip != null && AudioManager.instance != null)
        {
            AudioManager.instance.PlaySFX(clip, volume);
        }
    }

    /// <summary>
    /// Metodo centralizzato per riprodurre suoni per nome tramite AudioManager
    /// </summary>
    /// <param name="soundName">Nome identificativo del suono</param>
    /// <param name="volume">Volume normalizzato (0-1)</param>
    private void PlaySound(string soundName, float volume = 1.0f)
    {
        if (AudioManager.instance != null)
        {
            // Usa reflection per chiamare il metodo se esiste
            var stringMethod = AudioManager.instance.GetType().GetMethod("PlaySFX", new[] { typeof(string) });
            if (stringMethod != null)
            {
                stringMethod.Invoke(AudioManager.instance, new object[] { soundName });
            }
            else
            {
                // Fallback: usa il metodo per AudioClip se disponibile
                var clipMethod = AudioManager.instance.GetType().GetMethod("PlaySFX", new[] { typeof(AudioClip), typeof(float) });
                if (clipMethod != null)
                {
                    // Prova a ottenere il clip dal database
                    AudioClip clip = GetFallbackClip(soundName);
                    if (clip != null)
                    {
                        clipMethod.Invoke(AudioManager.instance, new object[] { clip, volume });
                    }
                    else
                    {
                        Debug.LogWarning($"🔊 Clip not found for: {soundName}");
                    }
                }
                else
                {
                    Debug.LogError($"❌ No PlaySFX method found in AudioManager for sound: {soundName}");
                }
            }
        }
    }

    /// <summary>
    /// Metodo fallback per ottenere clip dal database AudioManager
    /// </summary>
    /// <param name="soundName">Nome del suono da recuperare</param>
    /// <returns>AudioClip corrispondente o null se non trovato</returns>
    private AudioClip GetFallbackClip(string soundName)
    {
        if (AudioManager.instance != null)
        {
            var method = AudioManager.instance.GetType().GetMethod("GetSFXClip");
            if (method != null)
            {
                return (AudioClip)method.Invoke(AudioManager.instance, new object[] { soundName });
            }
        }
        return null;
    }

    // ===================================
    // DEBUG METHODS (CONTEXT MENU)
    // ===================================

    [ContextMenu("Test Activation Sound")]
    public void TestActivationSound()
    {
        if (activationSound != null)
        {
            PlaySound(activationSound, 1.0f);
        }
        else
        {
            PlaySound("sphere_activation", 1.0f);
        }
    }

    [ContextMenu("Test Respawn Sound")]
    public void TestRespawnSound()
    {
        if (respawnSound != null)
        {
            PlaySound(respawnSound, collisionVolume);
        }
        else
        {
            PlaySound("sphere_respawn", collisionVolume);
        }
    }

    [ContextMenu("Test Collision Sound")]
    public void TestCollisionSound()
    {
        PlayCollisionSound(8f);
    }

    [ContextMenu("Force Respawn")]
    public void ForceRespawn()
    {
        RespawnSphere();
    }

    [ContextMenu("Simulate Target Activation")]
    public void SimulateTargetActivation()
    {
        if (!isActivated)
        {
            OnSphereActivated?.Invoke();
            isActivated = true;
            Debug.Log("🎯 Simulated sphere activation");
        }
    }

    // ===================================
    // UNITY LIFECYCLE - ONDESTROY
    // ===================================

    /// <summary>
    /// Pulizia alla distruzione del componente
    /// </summary>
    private void OnDestroy()
    {
        // 🔇 FERMA tutti i suoni quando la sfera viene distrutta
        if (sphereAudioSource != null && sphereAudioSource.isPlaying)
        {
            sphereAudioSource.Stop();
        }
    }
}