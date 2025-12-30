// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/NewUI/BattleResultUIController.cs
// Version: beta 1.0.0
// Modified By: Francesco, Lorenzo
// -----------------------------------------------------------------------------------------

using UnityEngine;

namespace BattleSystem.UI
{
    /// <summary>
    /// Controls the display of battle result UI (Win/Lose screens).
    /// Manages canvas activation, audio playback with volume boost, and render settings.
    /// </summary>
    public class BattleResultUIController : MonoBehaviour
    {
        // ===== UI CONFIGURATION =====
        [Header("Result Canvases (GameObjects)")]
        /// <summary>GameObject containing the win screen UI canvas.</summary>
        public GameObject youWinCanvas;

        /// <summary>GameObject containing the lose screen UI canvas.</summary>
        public GameObject youLoseCanvas;

        // ===== AUDIO CONFIGURATION =====

        [Header("Audio (optional)")]
        /// <summary>Audio clip to play when player wins.</summary>
        public AudioClip winClip;

        /// <summary>Audio clip to play when player loses.</summary>
        public AudioClip loseClip;

        /// <summary>AudioSource for playing result SFX. Created automatically if null.</summary>
        public AudioSource audioSource;

        // ===== VOLUME SETTINGS =====

        [Header("Result SFX Volume Boost")]
        [Tooltip("Moltiplicatore volume del suono Win/Lose. Prova 2.0 / 3.0 / 4.0")]
        [Range(0.1f, 5f)]
        /// <summary>Volume multiplier for win/lose sound effects (0.1 to 5.0 range).</summary>
        public float resultSfxVolumeMultiplier = 3.0f;

        // ===== RENDER SETTINGS =====

        [Header("Force Render Settings")]
        /// <summary>If true, forces canvas to use ScreenSpaceOverlay render mode.</summary>
        public bool forceOverlay = true;

        /// <summary>Sorting order for the overlay canvas (higher values render on top).</summary>
        public int overlaySortingOrder = 9999;

        // ===== INITIALIZATION =====

        /// <summary>
        /// Hides all result canvases on startup.
        /// </summary>
        private void Awake()
        {
            HideAll();
        }

        // ================================
        // PUBLIC API
        // ================================

        /// <summary>
        /// Hides both win and lose result canvases.
        /// </summary>
        public void HideAll()
        {
            if (youWinCanvas != null) youWinCanvas.SetActive(false);
            if (youLoseCanvas != null) youLoseCanvas.SetActive(false);
        }

        /// <summary>
        /// Displays the win screen and plays win sound effect.
        /// </summary>
        public void ShowWin()
        {
            HideAll();

            if (youWinCanvas == null)
            {
                Debug.LogError("[BattleResultUIController] youWinCanvas NON assegnato!");
                Play(winClip);
                return;
            }

            PrepareCanvasForDisplay(youWinCanvas);
            youWinCanvas.SetActive(true);
            Play(winClip);

            Debug.Log("[BattleResultUIController] ShowWin -> attivato YouWinCanvas");
        }

        /// <summary>
        /// Displays the lose screen and plays lose sound effect.
        /// </summary>
        public void ShowLose()
        {
            HideAll();

            if (youLoseCanvas == null)
            {
                Debug.LogError("[BattleResultUIController] youLoseCanvas NON assegnato!");
                Play(loseClip);
                return;
            }

            PrepareCanvasForDisplay(youLoseCanvas);
            youLoseCanvas.SetActive(true);
            Play(loseClip);

            Debug.Log("[BattleResultUIController] ShowLose -> attivato YouLoseCanvas");
        }

        // ================================
        // PRIVATE METHODS
        // ================================

        /// <summary>
        /// Prepares a canvas GameObject for display by adjusting its render settings and position.
        /// </summary>
        /// <param name="canvasGO">The canvas GameObject to prepare.</param>
        private void PrepareCanvasForDisplay(GameObject canvasGO)
        {
            // Move to front in hierarchy
            canvasGO.transform.SetAsLastSibling();

            // Configure Canvas component
            var c = canvasGO.GetComponent<Canvas>();
            if (c != null && forceOverlay)
            {
                c.renderMode = RenderMode.ScreenSpaceOverlay;
                c.sortingOrder = overlaySortingOrder;
                c.overrideSorting = true;
            }

            // Configure CanvasGroup
            var cg = canvasGO.GetComponent<CanvasGroup>();
            if (cg != null)
            {
                cg.alpha = 1f;
                cg.blocksRaycasts = true;
                cg.interactable = true;
            }

            // Ensure visible scale
            if (canvasGO.transform.localScale == Vector3.zero)
                canvasGO.transform.localScale = Vector3.one;
        }

        /// <summary>
        /// Plays an audio clip with volume boost applied.
        /// Creates AudioSource if none exists.
        /// </summary>
        /// <param name="clip">Audio clip to play.</param>
        private void Play(AudioClip clip)
        {
            if (clip == null) return;

            // Ensure AudioSource exists
            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
                if (audioSource == null) audioSource = gameObject.AddComponent<AudioSource>();
            }

            // Apply volume boost using PlayOneShot with volumeScale parameter
            float volumeScale = Mathf.Clamp(resultSfxVolumeMultiplier, 0.1f, 5f);
            audioSource.PlayOneShot(clip, volumeScale);
        }
    }
}