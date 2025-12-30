// -----------------------------------------------------------------------------------------
// File: Script/Player/PlayerFloorGuard.cs
// Version: 1.0.0
// Last Modified By: Lorenzo
// -----------------------------------------------------------------------------------------
using UnityEngine;

/// <summary>
/// Sistema di sicurezza che previene il player di scendere sotto la coordinata Y = 0.
/// Implementa controlli multipli per garantire che il player rimanga sempre sopra il "pavimento" del mondo.
/// Fornisce meccanismi di recupero automatico e logging diagnostico per situazioni critiche.
/// </summary>
[RequireComponent(typeof(CharacterController))] // Assicura che ci sia un CharacterController
public class PlayerFloorGuard : MonoBehaviour
{
    [Header("Floor Protection Settings")]
    [Tooltip("Y-coordinate minima assoluta che il player non può superare")]
    [SerializeField] private float absoluteMinimumY = 0f;

    [Tooltip("Soglia di tolleranza prima dell'intervento (evita micro-correzioni)")]
    [SerializeField] private float interventionThreshold = 0.1f;

    [Tooltip("Attiva/disattiva la protezione del pavimento")]
    [SerializeField] private bool enableFloorProtection = true;

    [Header("Recovery Settings")]
    [Tooltip("Posizione Y di recupero se il player cade troppo in basso")]
    [SerializeField] private float recoveryYPosition = 1.5f;

    [Tooltip("Distanza di controllo per verificare il terreno sotto il player")]
    [SerializeField] private float groundCheckDistance = 10f;

    [Tooltip("Layer mask per il rilevamento del terreno")]
    [SerializeField] private LayerMask groundLayerMask = 1; // Default layer

    [Header("Debug & Monitoring")]
    [Tooltip("Mostra messaggi di debug in console")]
    [SerializeField] private bool enableDebugLogs = true;

    [Tooltip("Visualizza gizmos di debug in Scene view")]
    [SerializeField] private bool showDebugGizmos = true;

    // Componenti di riferimento
    private CharacterController characterController;
    private Transform playerTransform;

    // Stato del sistema
    private bool wasBelowFloor = false;
    private float lastValidY = 0f;
    private Vector3 lastSafePosition;

    /// <summary>
    /// Inizializza i componenti e configura lo stato iniziale.
    /// Verifica le dipendenze critiche e prepara il sistema per il monitoraggio.
    /// </summary>
    private void Awake()
    {
        // Ottieni i riferimenti ai componenti necessari
        characterController = GetComponent<CharacterController>();
        playerTransform = transform;

        // Inizializza lo stato
        lastValidY = Mathf.Max(playerTransform.position.y, absoluteMinimumY);
        lastSafePosition = playerTransform.position;

        if (characterController == null)
        {
            Debug.LogError($"❌ PlayerFloorGuard richiede un CharacterController su {gameObject.name}!");
            enabled = false;
            return;
        }

        if (enableDebugLogs)
        {
            Debug.Log($"✅ PlayerFloorGuard inizializzato su {gameObject.name}");
            Debug.Log($"🔧 Min Y: {absoluteMinimumY}, Soglia: {interventionThreshold}");
        }
    }

    /// <summary>
    /// Update principale che monitora continuamente la posizione Y del player.
    /// Implementa il controllo della caduta sotto il pavimento con soglia di intervento.
    /// </summary>
    private void Update()
    {
        if (!enableFloorProtection) return;

        MonitorPlayerHeight();
    }

    /// <summary>
    /// Monitoraggio della posizione Y del player con logica di intervento multi-fase.
    /// Verifica se il player ha superato la soglia minima e applica correzioni appropriate.
    /// </summary>
    private void MonitorPlayerHeight()
    {
        float currentY = playerTransform.position.y;

        // Caso 1: Player è già sotto il pavimento (situazione critica)
        if (currentY < absoluteMinimumY - interventionThreshold)
        {
            HandleBelowFloorSituation(currentY);
        }
        // Caso 2: Player è molto vicino al pavimento (situazione di allerta)
        else if (currentY < absoluteMinimumY + interventionThreshold)
        {
            HandleNearFloorSituation(currentY);
        }
        // Caso 3: Player è in posizione sicura
        else
        {
            if (wasBelowFloor)
            {
                wasBelowFloor = false;
                if (enableDebugLogs)
                    Debug.Log($"🔄 Player recuperato: Y = {currentY:F2}");
            }

            // Memorizza l'ultima posizione sicura
            lastValidY = currentY;
            lastSafePosition = playerTransform.position;
        }
    }

    /// <summary>
    /// Gestione della situazione critica quando il player è sotto il pavimento.
    /// Applica correzioni immediate e cerca posizioni di recupero sicure.
    /// </summary>
    /// <param name="currentY">Posizione Y attuale del player</param>
    private void HandleBelowFloorSituation(float currentY)
    {
        if (!wasBelowFloor)
        {
            wasBelowFloor = true;

            if (enableDebugLogs)
            {
                Debug.LogWarning($"⚠️ Player sotto il pavimento! Y = {currentY:F2}");
                Debug.Log($"📍 Ultima posizione sicura: {lastSafePosition}");
            }
        }

        // Tentativo 1: Ripristina all'ultima posizione sicura
        if (lastSafePosition.y > absoluteMinimumY)
        {
            PerformSafeRecovery(lastSafePosition);
            return;
        }

        // Tentativo 2: Trova posizione di recupero sopra il terreno
        Vector3 recoveryPosition = FindSafeRecoveryPosition();

        if (recoveryPosition != Vector3.zero)
        {
            PerformSafeRecovery(recoveryPosition);
        }
        // Tentativo 3: Riposizionamento di emergenza
        else
        {
            PerformEmergencyRecovery(currentY);
        }
    }

    /// <summary>
    /// Gestione della situazione di allerta quando il player è vicino al pavimento.
    /// Applica correzioni morbide per prevenire la caduta completa.
    /// </summary>
    /// <param name="currentY">Posizione Y attuale del player</param>
    private void HandleNearFloorSituation(float currentY)
    {
        // Applica una leggera spinta verso l'alto per prevenire la caduta
        float pushUpForce = (absoluteMinimumY + interventionThreshold - currentY) * 0.5f;

        // Solo per CharacterController
        if (characterController != null && characterController.enabled)
        {
            Vector3 pushVector = new Vector3(0, pushUpForce, 0);
            characterController.Move(pushVector * Time.deltaTime);
        }
        else
        {
            // Per altri tipi di movimento
            playerTransform.position += new Vector3(0, pushUpForce * Time.deltaTime, 0);
        }

        if (enableDebugLogs && pushUpForce > 0.01f)
        {
            Debug.Log($"🔼 Prevenzione caduta: +{pushUpForce:F2} su Y");
        }
    }

    /// <summary>
    /// Trova una posizione di recupero sicura sopra il terreno usando raycast.
    /// Cerca il punto più alto del terreno sotto il player per un recupero preciso.
    /// </summary>
    /// <returns>Posizione di recupero sicura o Vector3.zero se non trovata</returns>
    private Vector3 FindSafeRecoveryPosition()
    {
        Vector3 raycastStart = new Vector3(
            playerTransform.position.x,
            playerTransform.position.y + 5f, // Inizia dall'alto
            playerTransform.position.z
        );

        // Raycast verso il basso per trovare il terreno
        if (Physics.Raycast(raycastStart, Vector3.down,
            out RaycastHit groundHit, groundCheckDistance + 5f, groundLayerMask))
        {
            Vector3 recoveryPos = groundHit.point;
            recoveryPos.y += recoveryYPosition; // Alza il player sopra il terreno

            if (enableDebugLogs)
            {
                Debug.Log($"🔍 Terreno trovato a Y = {groundHit.point.y:F2}");
                Debug.Log($"📍 Posizione di recupero: {recoveryPos}");
            }

            return recoveryPos;
        }

        return Vector3.zero;
    }

    /// <summary>
    /// Esegue il recupero sicuro del player a una posizione specificata.
    /// Disabilita temporaneamente il CharacterController per evitare conflitti.
    /// </summary>
    /// <param name="recoveryPosition">Posizione di recupero target</param>
    private void PerformSafeRecovery(Vector3 recoveryPosition)
    {
        if (enableDebugLogs)
            Debug.Log($"🔄 Recupero sicuro a: {recoveryPosition}");

        // Disabilita temporaneamente il CharacterController per il teletrasporto
        bool wasControllerEnabled = false;
        if (characterController != null)
        {
            wasControllerEnabled = characterController.enabled;
            characterController.enabled = false;
        }

        // Applica la posizione di recupero
        playerTransform.position = recoveryPosition;
        lastSafePosition = recoveryPosition;
        lastValidY = recoveryPosition.y;

        // Riabilita il CharacterController
        if (characterController != null && wasControllerEnabled)
        {
            characterController.enabled = true;
        }
    }

    /// <summary>
    /// Recupero di emergenza quando non viene trovato terreno.
    /// Riposiziona il player a un'altezza fissa sopra lo zero.
    /// </summary>
    /// <param name="currentY">Posizione Y attuale del player</param>
    private void PerformEmergencyRecovery(float currentY)
    {
        if (enableDebugLogs)
            Debug.LogError($"🚨 RECUPERO EMERGENZA! Player a Y = {currentY:F2}");

        Vector3 emergencyPosition = playerTransform.position;
        emergencyPosition.y = Mathf.Max(absoluteMinimumY + recoveryYPosition, 2f);

        PerformSafeRecovery(emergencyPosition);
    }

    /// <summary>
    /// Metodo pubblico per forzare un controllo immediato dell'altezza.
    /// Utile per chiamate esterne da altri sistemi (es. checkpoint, teleport).
    /// </summary>
    public void ForceHeightCheck()
    {
        if (!enableFloorProtection) return;

        MonitorPlayerHeight();

        if (enableDebugLogs)
            Debug.Log($"📏 Controllo altezza forzato: Y = {playerTransform.position.y:F2}");
    }

    /// <summary>
    /// Imposta una nuova altezza minima personalizzata.
    /// Utile per livelli con pavimenti a diverse altezze.
    /// </summary>
    /// <param name="newMinimumY">Nuovo valore minimo per Y</param>
    public void SetMinimumHeight(float newMinimumY)
    {
        absoluteMinimumY = newMinimumY;

        if (enableDebugLogs)
            Debug.Log($"📐 Min Y aggiornato a: {absoluteMinimumY}");
    }

    /// <summary>
    /// Attiva/disattiva la protezione del pavimento in runtime.
    /// Utile per sequenze cinematiche o scene specifiche.
    /// </summary>
    /// <param name="enabled">Stato della protezione</param>
    public void SetFloorProtection(bool enabled)
    {
        enableFloorProtection = enabled;

        if (enableDebugLogs)
            Debug.Log($"🛡️ Protezione pavimento: {(enabled ? "ATTIVA" : "DISATTIVATA")}");
    }

    /// <summary>
    /// Ottieni l'attuale stato di protezione.
    /// </summary>
    /// <returns>True se la protezione è attiva</returns>
    public bool IsFloorProtectionEnabled()
    {
        return enableFloorProtection;
    }

    /// <summary>
    /// Ottieni l'ultima posizione sicura registrata.
    /// Utile per sistemi di checkpoint o salvataggio.
    /// </summary>
    /// <returns>Ultima posizione sicura conosciuta</returns>
    public Vector3 GetLastSafePosition()
    {
        return lastSafePosition;
    }

    /// <summary>
    /// Visualizzazione di debug in Scene view per monitoraggio visivo.
    /// Mostra il piano di sicurezza e i raycast di controllo terreno.
    /// </summary>
    private void OnDrawGizmosSelected()
    {
        if (!showDebugGizmos || playerTransform == null) return;

        // Disegna il piano di sicurezza minimo
        Gizmos.color = Color.red;
        Vector3 floorCenter = new Vector3(
            playerTransform.position.x,
            absoluteMinimumY,
            playerTransform.position.z
        );

        Gizmos.DrawWireCube(floorCenter, new Vector3(5f, 0.1f, 5f));

        // Linea dalla posizione attuale al piano
        Gizmos.DrawLine(playerTransform.position,
                       new Vector3(playerTransform.position.x, absoluteMinimumY, playerTransform.position.z));

        // Disegna la sfera di posizione attuale
        Gizmos.color = playerTransform.position.y < absoluteMinimumY ? Color.red : Color.green;
        Gizmos.DrawWireSphere(playerTransform.position, 0.3f);

        // Disegna il raycast di controllo terreno
        if (Application.isPlaying)
        {
            Gizmos.color = Color.yellow;
            Vector3 rayStart = new Vector3(
                playerTransform.position.x,
                playerTransform.position.y + 5f,
                playerTransform.position.z
            );
            Gizmos.DrawLine(rayStart, rayStart + Vector3.down * (groundCheckDistance + 5f));
            Gizmos.DrawWireSphere(rayStart, 0.2f);
        }
    }
}