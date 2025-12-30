// -----------------------------------------------------------------------------------------
// File: Script/InteractionSystem/Base/Interactor.cs
// Version: betha 1.0.0
// Modified By: Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;

public class Interactor : MonoBehaviour
{
    public Transform InteractorSource;
    public float InteractRange = 5f;

    void Update()
    {
        // DEBUG VISIVO SEMPRE ATTIVO
        Debug.DrawRay(InteractorSource.position, InteractorSource.forward * InteractRange, Color.green);

        if (Input.GetKeyDown(KeyCode.E))
        {
            Debug.Log("✅ E premuto!");

            Ray r = new Ray(InteractorSource.position, InteractorSource.forward);
            // Cambia colore quando premi E
            Debug.DrawRay(InteractorSource.position, InteractorSource.forward * InteractRange, Color.red, 2f);

            if (Physics.Raycast(r, out RaycastHit hitInfo, InteractRange))
            {
                Debug.Log($"🎯 Colpito: {hitInfo.collider.gameObject.name}");

                if (hitInfo.collider.gameObject.TryGetComponent(out IInteractable interactObj))
                {
                    Debug.Log("✅ Trovato IInteractable!");
                    interactObj.Interact();
                }
                else
                {
                    Debug.Log("❌ Nessun IInteractable sul oggetto");
                }
            }
            else
            {
                Debug.Log("❌ Raycast non ha colpito niente");
            }
        }
    }
}