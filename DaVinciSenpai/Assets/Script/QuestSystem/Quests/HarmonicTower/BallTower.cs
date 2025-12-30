// -----------------------------------------------------------------------------------------
// File: Script/QuestSystem/Quest/HarmonicTower/BallTower.cs
// Version: betha 1.1.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

public class BallTower : HarmonicTower
{
    [Header("Ball Tower Configuration")]
    [SerializeField] private GameObject towerSphereObject; // Riferimento all'oggetto sfera della torre
    [SerializeField] private Transform ballSpawnPoint; // Punto di spawn iniziale della sfera
    [SerializeField] private Transform ballTargetPoint; // Punto target per l'attivazione della torre
    [SerializeField] private GameObject[] activationFlames; // Array di oggetti fiamma per feedback visivo

    [Header("Ball Settings")]
    [SerializeField] private float activationDistance = 1.5f; // Distanza massima per l'attivazione della sfera

    [Header("Audio Settings")]
    [SerializeField] private AudioClip activationSound; // Suono di attivazione della torre
    [SerializeField] private AudioClip sphereRollingSound; // Suono della sfera in movimento
    [SerializeField] private AudioClip flameActivationSound; // Suono di attivazione delle fiamme
    [SerializeField] private float activationVolume = 1.0f; // Volume base per i suoni di attivazione

    private HarmonicSphere towerSphere; // Componente HarmonicSphere della sfera
    private bool isBallActivated = false; // Flag che indica se la sfera è stata attivata
    private AudioSource sphereAudioSource; // AudioSource per suoni continuativi della sfera

    /// <summary>
    /// Inizializza la torre chiamando il metodo base e configura la sfera armonica.
    /// </summary>
    protected override void Start()
    {
        base.Start();
        InitializeBallTower();
    }

    /// <summary>
    /// Configura la sfera armonica, gli eventi e gli elementi audio della torre.
    /// </summary>
    private void InitializeBallTower()
    {
        if (towerSphereObject != null)
        {
            towerSphere = towerSphereObject.GetComponent<HarmonicSphere>();
            if (towerSphere == null)
            {
                towerSphere = towerSphereObject.AddComponent<HarmonicSphere>();
            }
        }
        else
        {
            CreateDefaultSphere();
        }

        if (towerSphere != null)
        {
            towerSphere.OnSphereActivated += OnSphereActivated;

            // Aggiungi AudioSource alla sfera per suoni continuativi
            sphereAudioSource = towerSphere.gameObject.AddComponent<AudioSource>();
            sphereAudioSource.playOnAwake = false;
            sphereAudioSource.loop = false;
            sphereAudioSource.spatialBlend = 1.0f; // Audio 3D
        }

        SetFlamesActive(false);
        Debug.Log($"🏀 BallTower initialized: {gameObject.name}");
    }

    /// <summary>
    /// Crea una sfera armonica di default quando non è stata assegnata nell'Inspector.
    /// </summary>
    private void CreateDefaultSphere()
    {
        GameObject sphereObj = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        sphereObj.name = "HarmonicSphere_Ball";

        if (ballSpawnPoint != null)
        {
            sphereObj.transform.position = ballSpawnPoint.position;
        }
        else
        {
            sphereObj.transform.position = transform.position + Vector3.forward * 3f;
        }

        sphereObj.transform.localScale = Vector3.one * 2f;

        towerSphere = sphereObj.AddComponent<HarmonicSphere>();
        var rigidbody = sphereObj.AddComponent<Rigidbody>();
        rigidbody.mass = 5f;
        rigidbody.linearDamping = 0.5f;

        // Aggiungi AudioSource per suoni della sfera
        sphereAudioSource = sphereObj.AddComponent<AudioSource>();
        sphereAudioSource.playOnAwake = false;
        sphereAudioSource.loop = false;
        sphereAudioSource.spatialBlend = 1.0f; // Audio 3D

        sphereObj.tag = "HarmonicSphere";
        towerSphereObject = sphereObj;

        Debug.Log("🏀 Created default harmonic sphere");
    }

    /// <summary>
    /// Gestisce l'evento di attivazione della sfera armonica.
    /// Attiva le fiamme, riproduce i suoni e marca la torre come risolta.
    /// </summary>
    private void OnSphereActivated()
    {
        if (isBallActivated) return;

        isBallActivated = true;
        SetFlamesActive(true);

        // 🔊 SUONO DI ATTIVAZIONE - usa il metodo della classe base
        if (activationSound != null)
        {
            PlayTowerSound(activationSound, activationVolume);
            Debug.Log("🔊 Playing ball tower activation sound");
        }
        else
        {
            // Usa un suono generico dal database se specifico non assegnato
            PlayTowerSound("tower_activation", activationVolume);
        }

        // 🔊 SUONO ATTIVAZIONE FIAMME
        if (flameActivationSound != null)
        {
            PlayTowerSound(flameActivationSound, activationVolume * 0.8f);
        }

        if (!IsFixed)
        {
            FixTower();
        }

        Debug.Log("✅ Ball Tower activated!");
    }

    /// <summary>
    /// Attiva o disattiva gli oggetti fiamma con feedback audio opzionale.
    /// </summary>
    /// <param name="active">Stato di attivazione delle fiamme</param>
    private void SetFlamesActive(bool active)
    {
        foreach (GameObject flame in activationFlames)
        {
            if (flame != null)
            {
                flame.SetActive(active);

                // 🔊 SUONO FIAMMA quando si attiva
                if (active && flameActivationSound != null)
                {
                    // Suono 3D alla posizione della fiamma
                    PlayTowerSound3D(flameActivationSound, flame.transform.position, activationVolume * 0.6f);
                }
            }
        }
    }

    /// <summary>
    /// Controlla la distanza della sfera dal target e gestisce i suoni di rotolamento.
    /// </summary>
    private void Update()
    {
        if (!isBallActivated && towerSphere != null && ballTargetPoint != null)
        {
            float distance = Vector3.Distance(towerSphere.transform.position, ballTargetPoint.position);
            if (distance <= activationDistance)
            {
                Debug.Log($"📏 Distance to target: {distance} - ACTIVATING!");
                OnSphereActivated();
            }
        }

        // 🔊 CONTROLLO SUONO ROTOLAMENTO SFERA
        HandleSphereRollingSound();
    }

    /// <summary>
    /// Gestisce la riproduzione del suono di rotolamento della sfera in base alla sua velocità.
    /// </summary>
    private void HandleSphereRollingSound()
    {
        if (towerSphere != null && sphereAudioSource != null && !isBallActivated)
        {
            Rigidbody rb = towerSphere.GetComponent<Rigidbody>();
            if (rb != null)
            {
                float velocity = rb.linearVelocity.magnitude;

                // Se la sfera si sta muovendo e non sta già suonando
                if (velocity > 0.5f && !sphereAudioSource.isPlaying)
                {
                    if (sphereRollingSound != null)
                    {
                        sphereAudioSource.clip = sphereRollingSound;
                        sphereAudioSource.volume = Mathf.Clamp(velocity / 5f, 0.1f, 1.0f) * activationVolume;
                        sphereAudioSource.loop = true;
                        sphereAudioSource.Play();
                        Debug.Log("🔊 Starting sphere rolling sound");
                    }
                    else
                    {
                        // Usa suono generico dal database
                        AudioClip rollingClip = GetFallbackClip("sphere_rolling");
                        if (rollingClip != null)
                        {
                            sphereAudioSource.clip = rollingClip;
                            sphereAudioSource.volume = Mathf.Clamp(velocity / 5f, 0.1f, 1.0f) * activationVolume;
                            sphereAudioSource.loop = true;
                            sphereAudioSource.Play();
                        }
                    }
                }
                // Se la sfera si è fermata, ferma il suono
                else if (velocity < 0.1f && sphereAudioSource.isPlaying)
                {
                    sphereAudioSource.Stop();
                    sphereAudioSource.loop = false;
                }
                // Aggiorna volume in base alla velocità
                else if (sphereAudioSource.isPlaying)
                {
                    sphereAudioSource.volume = Mathf.Clamp(velocity / 5f, 0.1f, 1.0f) * activationVolume;
                }
            }
        }
    }

    /// <summary>
    /// Ottiene un AudioClip di fallback dal database AudioManager.
    /// </summary>
    /// <param name="soundName">Nome del suono da recuperare</param>
    /// <returns>AudioClip se trovato, altrimenti null</returns>
    private AudioClip GetFallbackClip(string soundName)
    {
        // Fallback per ottenere clip dal database AudioManager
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

    /// <summary>
    /// Metodo di debug per testare l'attivazione della torre posizionando la sfera sul target.
    /// </summary>
    [ContextMenu("Test Ball Activation")]
    public void TestBallActivation()
    {
        if (towerSphere != null && ballTargetPoint != null)
        {
            towerSphere.transform.position = ballTargetPoint.position;
            OnSphereActivated();
        }
        else
        {
            Debug.LogWarning("❌ Cannot test activation - towerSphere or ballTargetPoint is null");
        }
    }

    /// <summary>
    /// Resetta la sfera alla posizione iniziale e ripristina lo stato della torre.
    /// </summary>
    [ContextMenu("Reset Ball")]
    public void ResetBall()
    {
        isBallActivated = false;
        SetFlamesActive(false);

        // 🔇 FERMA SUONO ROTOLAMENTO
        if (sphereAudioSource != null && sphereAudioSource.isPlaying)
        {
            sphereAudioSource.Stop();
            sphereAudioSource.loop = false;
        }

        if (towerSphere != null && ballSpawnPoint != null)
        {
            towerSphere.transform.position = ballSpawnPoint.position;

            Rigidbody rb = towerSphere.GetComponent<Rigidbody>();
            if (rb != null)
            {
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
            }
        }

        // 🔊 SUONO RESET
        PlayTowerSound("ui_reset", 0.7f);
        Debug.Log("🔄 Ball reset complete");
    }

    /// <summary>
    /// Metodo di debug per testare il suono di attivazione della torre.
    /// </summary>
    [ContextMenu("Test Activation Sound")]
    public void TestActivationSound()
    {
        if (activationSound != null)
        {
            PlayTowerSound(activationSound, activationVolume);
            Debug.Log("🔊 Testing activation sound");
        }
        else
        {
            PlayTowerSound("tower_activation", activationVolume);
            Debug.Log("🔊 Testing generic activation sound");
        }
    }

    /// <summary>
    /// Metodo di debug per testare il suono di rotolamento della sfera.
    /// </summary>
    [ContextMenu("Test Rolling Sound")]
    public void TestRollingSound()
    {
        if (sphereRollingSound != null && sphereAudioSource != null)
        {
            sphereAudioSource.clip = sphereRollingSound;
            sphereAudioSource.volume = activationVolume;
            sphereAudioSource.loop = false;
            sphereAudioSource.Play();
            Debug.Log("🔊 Testing rolling sound");
        }
    }

    /// <summary>
    /// Pulisce le risorse e scollega gli eventi quando l'oggetto viene distrutto.
    /// </summary>
    protected override void OnDestroy()
    {
        base.OnDestroy();

        // 🔇 PULIZIA: ferma tutti i suoni quando l'oggetto viene distrutto
        if (sphereAudioSource != null && sphereAudioSource.isPlaying)
        {
            sphereAudioSource.Stop();
        }

        if (towerSphere != null)
        {
            towerSphere.OnSphereActivated -= OnSphereActivated;
        }
    }

    /// <summary>
    /// Disegna gizmi nell'Editor per visualizzare spawn point, target point e percorso.
    /// </summary>
    private void OnDrawGizmos()
    {
        if (ballSpawnPoint != null)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawWireSphere(ballSpawnPoint.position, 0.5f);
        }

        if (ballTargetPoint != null)
        {
            Gizmos.color = Color.blue;
            Gizmos.DrawWireSphere(ballTargetPoint.position, activationDistance);
        }

        if (ballSpawnPoint != null && ballTargetPoint != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawLine(ballSpawnPoint.position, ballTargetPoint.position);
        }
    }

    /// <summary>
    /// Forza l'attivazione e il fix della torre, utile per debug o eventi scriptati.
    /// </summary>
    public void ForceFixTower()
    {
        if (isFixed) return;

        Debug.Log("🔧 FORCE FIXING BALL TOWER");
        isBallActivated = true;
        SetFlamesActive(true);

        // Suoni di attivazione
        if (activationSound != null)
        {
            PlayTowerSound(activationSound, activationVolume);
        }

        FixTower(); // Questo chiama il metodo base che gestisce tutto
    }
}