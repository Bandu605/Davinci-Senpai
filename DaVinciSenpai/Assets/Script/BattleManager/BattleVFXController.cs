// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/BattleVFXController.cs
// Version: beta 1.0.0
// Modified By: Francesco
// -----------------------------------------------------------------------------------------

using UnityEngine;
using System.Collections;
using FullOpaqueVFX;

namespace BattleSystem
{
    /// <summary>
    /// Manages visual effects for battle spells, including spell casting, projectile spawning,
    /// camera shake effects, and target tracking. Implements Singleton pattern for global access.
    /// </summary>
    public class BattleVFXController : MonoBehaviour
    {
        // Singleton instance for global access to VFX controller
        public static BattleVFXController Instance { get; private set; }

        // Reference to camera shake component for spell effects
        private CameraShake _cameraShake;

        // =============================================================================
        // INITIALIZATION
        // =============================================================================

        /// <summary>
        /// Initializes Singleton instance.
        /// Ensures only one instance exists in the scene.
        /// </summary>
        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);
        }

        /// <summary>
        /// Finds and caches CameraShake component in the scene.
        /// Logs warning if CameraShake is not found.
        /// </summary>
        private void Start()
        {
            _cameraShake = FindFirstObjectByType<CameraShake>();
            if (_cameraShake == null)
            {
                Debug.LogWarning("No CameraShake object found in the scene. Spell shake effects will be disabled.");
            }
        }

        // =============================================================================
        // PUBLIC SPELL PLAYBACK
        // =============================================================================

        /// <summary>
        /// Plays a spell's visual effects sequence.
        /// </summary>
        /// <param name="spellData">Spell configuration containing VFX prefabs and timing</param>
        /// <param name="sourcePos">Casting position (where spell originates)</param>
        /// <param name="targetPos">Target position (where spell is aimed)</param>
        /// <param name="targetTransformForTracking">Optional transform for tracking moving targets</param>
        /// <returns>Total duration of spell effects (cast time + 1 second minimum)</returns>
        public float PlaySpell(SpellData spellData, Vector3 sourcePos, Vector3 targetPos, Transform targetTransformForTracking = null)
        {
            if (spellData == null) return 0f;
            StartCoroutine(CastSpellCoroutine(spellData, sourcePos, targetPos, targetTransformForTracking));

            return Mathf.Max(1.5f, spellData.castTime + 1.0f);
        }

        // =============================================================================
        // SPELL CASTING COROUTINE
        // =============================================================================

        /// <summary>
        /// Coroutine that handles the complete spell casting sequence:
        /// 1. Incantation phase with camera shake
        /// 2. Main spell spawning with target tracking
        /// 3. Optional spell burst effect
        /// </summary>
        /// <param name="spell">Spell configuration data</param>
        /// <param name="sourcePos">Casting position</param>
        /// <param name="targetPos">Target position</param>
        /// <param name="targetTransformForTracking">Optional transform for tracking</param>
        private IEnumerator CastSpellCoroutine(SpellData spell, Vector3 sourcePos, Vector3 targetPos, Transform targetTransformForTracking)
        {
            // Phase 1: Incantation
            GameObject incantation = spell.SpawnEffect(spell.incantationPrefab, sourcePos, Quaternion.identity);
            if (incantation != null && spell.shakeEnabled && _cameraShake != null)
            {
                _cameraShake.Shake(spell.shakeStrengthIncantation, spell.shakeDurationIncantation);
            }

            yield return new WaitForSeconds(spell.castTime);

            if (incantation != null) Destroy(incantation);

            // Calculate direction for rotation and spawn offset
            Vector3 direction = (targetPos - sourcePos).normalized;
            if (direction == Vector3.zero) direction = Vector3.forward;

            // Apply offset to spawn position to avoid self-collision
            // Pushes spawn point 1.5 meters towards target to start outside caster's collider
            Vector3 spawnPosition = sourcePos + (direction * 1.5f);
            Quaternion spawnRotation = Quaternion.identity;

            // Adjust spawn position/rotation based on spell behavior
            if (spell.spellTargetBehavior == SpellData.SpellTargetBehavior.SpawnOnTarget)
            {
                spawnPosition = targetPos;
            }
            else if (spell.spellTargetBehavior == SpellData.SpellTargetBehavior.FromCasterLookAtTarget)
            {
                // spawnPosition is already set to sourcePos + offset
                spawnRotation = Quaternion.LookRotation(direction);
            }

            // Phase 2: Main Spell
            GameObject mainSpell = spell.SpawnEffect(spell.mainSpellPrefab, spawnPosition, spawnRotation);
            if (mainSpell != null)
            {
                mainSpell.transform.rotation = spawnRotation;

                MainSpellManager mainSpellManager = mainSpell.GetComponent<MainSpellManager>();
                if (mainSpellManager != null)
                {
                    // Ensure force field target exists
                    if (mainSpellManager.forceFieldTarget == null)
                    {
                        Transform existingChild = mainSpell.transform.Find("ForceFieldTarget");
                        if (existingChild != null)
                        {
                            mainSpellManager.forceFieldTarget = existingChild;
                        }
                        else
                        {
                            GameObject anchor = new GameObject("ForceFieldTarget (Runtime)");
                            mainSpellManager.forceFieldTarget = anchor.transform;
                        }
                    }

                    // Configure force field target positioning
                    mainSpellManager.forceFieldTarget.SetParent(null);
                    mainSpellManager.forceFieldTarget.position = targetPos;

                    if (targetTransformForTracking != null)
                    {
                        // Attach to tracking target if provided
                        mainSpellManager.forceFieldTarget.SetParent(targetTransformForTracking);
                        mainSpellManager.forceFieldTarget.localPosition = Vector3.zero;
                    }
                    else
                    {
                        // Clean up if no tracking target
                        Destroy(mainSpellManager.forceFieldTarget.gameObject, 5f);
                    }

                    // Configure camera shake for impact
                    mainSpellManager.SetImpactShakeStrength(spell.shakeStrengthImpact);
                    mainSpellManager.SetImpactShakeDuration(spell.shakeDurationImpact);

                    // Set target for spell behavior
                    mainSpellManager.SetTarget(targetTransformForTracking);

                    if (spell.spellTracking)
                        mainSpellManager.EnableTracking();

                    // Force anchor position updates for initial frames
                    StartCoroutine(ForceAnchorPosition(mainSpellManager.forceFieldTarget, targetPos, targetTransformForTracking));
                }
            }

            // Phase 3: Optional Spell Burst
            if (spell.spellBurstPrefab != null)
            {
                GameObject spellBurst = spell.SpawnEffect(spell.spellBurstPrefab, sourcePos, Quaternion.identity);
                if (spellBurst != null && spell.shakeEnabled && _cameraShake != null)
                {
                    _cameraShake.Shake(spell.shakeStrengthBurst, spell.shakeDurationBurst);
                }
            }
        }

        // =============================================================================
        // ANCHOR POSITION FORCING
        // =============================================================================

        /// <summary>
        /// Forces anchor position updates for initial frames to ensure proper targeting.
        /// Prevents anchor from being in wrong position during first frames of spell.
        /// </summary>
        /// <param name="anchor">Force field anchor transform</param>
        /// <param name="targetPos">Initial target position</param>
        /// <param name="trackingTarget">Optional tracking target transform</param>
        private IEnumerator ForceAnchorPosition(Transform anchor, Vector3 targetPos, Transform trackingTarget)
        {
            for (int i = 0; i < 5; i++)
            {
                if (anchor == null) yield break;

                Vector3 desiredPos = (trackingTarget != null) ? trackingTarget.position : targetPos;

                if (anchor.parent == null)
                {
                    anchor.position = desiredPos;
                }

                yield return null;
            }
        }
    }
}