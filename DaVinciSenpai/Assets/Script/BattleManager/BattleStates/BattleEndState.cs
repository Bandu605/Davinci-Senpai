// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/BattleStates/BattleEndState.cs
// Version: beta 1.2.1 - Fixed XP Award System
// Modified By: Francesco, Lorenzo
// -----------------------------------------------------------------------------------------

using System.Collections;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using BattleSystem.UI;

namespace BattleSystem
{
    // ====================================================================================
    // BATTLE END STATE
    // ====================================================================================
    /// <summary>
    /// Final battle state handling battle resolution.
    /// Manages victory/defeat calculation, UI display, XP award system, and post-battle transitions.
    /// </summary>
    public class BattleEndState : BattleState
    {
        // Configuration constants
        private const float RESULT_DURATION = 6f;
        private const int XP_PER_ENEMY = 50; // Base XP awarded per defeated enemy

        // Battle manager reference for state operations
        private BattleManager _battleManager;

        // ================================
        // STATE LIFECYCLE
        // ================================

        /// <summary>
        /// Initializes the battle end state.
        /// Calculates battle result, displays appropriate UI, awards XP, and initiates post-battle routine.
        /// </summary>
        /// <param name="battleManager">The BattleManager instance controlling the state machine</param>
        public override void OnEnter(BattleManager battleManager)
        {
            Debug.Log(">>> ENTER BattleEndState <<<");
            _battleManager = battleManager;

            // UI: Hide action selection interface
            if (BattleCombatUIController.Instance != null)
                BattleCombatUIController.Instance.HideActionSelection();

            // Audio: Stop battle music immediately
            if (AudioManager.instance != null)
                AudioManager.instance.StopMusicImmediate();

            // Calculate battle outcome
            bool victory = ComputeVictory(battleManager);
            bool heroesDead = !victory;

            Debug.Log($"[BattleEndState] RESULT => victory={victory} | RouterNext={BattlePostActionRouter.NextAction}");

            // Display appropriate result UI
            ShowResultUI(heroesDead);

            // Award XP only on victory - MODIFIED: 50 XP per defeated enemy
            if (victory)
                AwardExperience(battleManager);

            // ✅ Start post-battle routine on persistent GameObject
            var persistentGO = new GameObject("BattleEndPersistent");
            Object.DontDestroyOnLoad(persistentGO);
            var handler = persistentGO.AddComponent<BattleEndPersistentHandler>();

            handler.StartPostBattleRoutine(
                victory,
                BattlePostActionRouter.NextAction,
                BattlePostActionRouter.SceneTarget,
                BattlePostActionRouter.QuestUpdate,
                BattlePostActionRouter.CompleteQuestID
            );

            // ✅ Reset router immediately (prevents stale data)
            BattlePostActionRouter.Reset();
        }

        /// <summary>
        /// Update method for BattleEndState (empty as state doesn't require per-frame updates).
        /// </summary>
        /// <param name="battleManager">The BattleManager instance</param>
        public override void OnUpdate(BattleManager battleManager) { }

        /// <summary>
        /// Cleanup method when exiting BattleEndState.
        /// </summary>
        /// <param name="battleManager">The BattleManager instance</param>
        public override void OnExit(BattleManager battleManager) { }

        // ================================
        // VICTORY CALCULATION
        // ================================

        /// <summary>
        /// Determines battle outcome based on living combatants.
        /// Victory if all enemies dead, defeat if all heroes dead, fallback to win to prevent softlock.
        /// </summary>
        /// <param name="battleManager">BattleManager containing combatant lists</param>
        /// <returns>True if battle resulted in victory, false otherwise</returns>
        private bool ComputeVictory(BattleManager battleManager)
        {
            // Case: enemies present => win if all dead
            if (battleManager != null && battleManager.enemies != null && battleManager.enemies.Count > 0)
            {
                bool allEnemiesDead = battleManager.enemies.All(e => e != null && e.IsDead());
                if (allEnemiesDead) return true;
            }

            // Case: heroes present => lose if all dead; win if at least one alive (fallback)
            if (battleManager != null && battleManager.heroes != null && battleManager.heroes.Count > 0)
            {
                bool allHeroesDead = battleManager.heroes.All(h => h != null && h.IsDead());
                if (allHeroesDead) return false;

                bool anyHeroAlive = battleManager.heroes.Any(h => h != null && !h.IsDead());
                if (anyHeroAlive) return true;
            }

            Debug.LogWarning("[BattleEndState] ComputeVictory fallback -> treating as WIN to avoid softlock.");
            return true;
        }

        // ================================
        // UI MANAGEMENT
        // ================================

        /// <summary>
        /// Displays victory or defeat UI based on battle outcome.
        /// </summary>
        /// <param name="heroesDead">True if all heroes are dead (defeat), false otherwise</param>
        private void ShowResultUI(bool heroesDead)
        {
            var resultUI = Object.FindAnyObjectByType<BattleResultUIController>();
            if (resultUI != null)
            {
                if (heroesDead) resultUI.ShowLose();
                else resultUI.ShowWin();
                return;
            }

            // Fallback to legacy UI objects
            var youWin = GameObject.Find("YouWin");
            var youLose = GameObject.Find("YouLose");

            if (youWin != null) youWin.SetActive(!heroesDead);
            if (youLose != null) youLose.SetActive(heroesDead);
        }

        // ================================
        // EXPERIENCE AWARD SYSTEM
        // ================================

        /// <summary>
        /// Awards experience points to all surviving heroes based on defeated enemies.
        /// Uses 50 XP per enemy formula and updates character levels accordingly.
        /// </summary>
        /// <param name="battleManager">BattleManager containing hero and enemy data</param>
        private void AwardExperience(BattleManager battleManager)
        {
            if (battleManager == null)
            {
                Debug.Log("[XP] battleManager is null");
                return;
            }

            // 🔴 USE BATTLEMANAGER METHOD FOR ACCURATE DEFEATED ENEMY COUNT
            int defeatedEnemies = battleManager.CalculateDefeatedEnemies();

            if (defeatedEnemies == 0)
            {
                Debug.Log("[XP] No enemies defeated, no XP awarded.");
                return;
            }

            int totalXp = defeatedEnemies * XP_PER_ENEMY;
            Debug.Log($"[XP] Defeated enemies: {defeatedEnemies}, Total XP to award: {totalXp} (50 XP per enemy)");

            if (battleManager.heroes == null)
            {
                Debug.Log("[XP] Heroes list is null");
                return;
            }

            // Award XP to each surviving hero
            foreach (var hero in battleManager.heroes)
            {
                if (hero == null) continue;

                if (hero.IsDead())
                {
                    Debug.Log($"[XP] Skipping {hero.fighterName} because they are dead");
                    continue;
                }

                if (hero.OriginatingData == null)
                {
                    Debug.LogWarning($"[XP] No CharacterData found for {hero.fighterName}");
                    continue;
                }

                AwardXpToCharacter(hero, totalXp);
            }
        }

        /// <summary>
        /// Awards XP to a specific character using reflection to access XP field.
        /// Updates level and stats if level threshold is reached.
        /// </summary>
        /// <param name="hero">The fighter receiving XP</param>
        /// <param name="xpToAdd">Amount of XP to award</param>
        private void AwardXpToCharacter(IFighter hero, int xpToAdd)
        {
            var characterData = hero.OriginatingData;
            if (characterData == null)
            {
                Debug.LogWarning($"[XP] No CharacterData found for {hero.fighterName}");
                return;
            }

            Debug.Log($"[XP] Attempting to award {xpToAdd} XP to {hero.fighterName}");

            // Method 1: Use reflection to find currentXp field in CharacterData
            var xpField = characterData.GetType().GetField("currentXp",
                BindingFlags.Public | BindingFlags.Instance | BindingFlags.NonPublic);

            if (xpField != null)
            {
                int currentXp = (int)xpField.GetValue(characterData);
                currentXp += xpToAdd;
                xpField.SetValue(characterData, currentXp);

                Debug.Log($"[XP] {hero.fighterName}: +{xpToAdd} XP (Total: {currentXp})");

                // Calculate new level
                int oldLevel = characterData.level;
                int newLevel = LevelSystem.GetLevelFromXp(currentXp);

                if (newLevel > oldLevel)
                {
                    characterData.level = newLevel;
                    Debug.Log($"🎉 {hero.fighterName} leveled up from {oldLevel} to {newLevel}!");
                    UpdateCharacterStats(characterData, newLevel);
                }
            }
            else
            {
                Debug.LogWarning($"[XP] currentXp field not found in CharacterData for {hero.fighterName}");

                // Method 2: Use PartyManager if available
                if (PartyManager.Instance != null)
                {
                    Debug.Log($"[XP] Using PartyManager to add XP to {hero.fighterName}");
                    PartyManager.Instance.AddExperienceToCharacter(characterData.characterSlot, xpToAdd);
                }
                else
                {
                    // Method 3: Fallback to PlayerPrefs
                    SaveXpToPlayerPrefs(hero.fighterName, xpToAdd);
                }
            }
        }

        /// <summary>
        /// Saves XP data to PlayerPrefs as fallback when other methods fail.
        /// </summary>
        /// <param name="heroName">Name of the hero to save XP for</param>
        /// <param name="xpToAdd">XP amount to add</param>
        private void SaveXpToPlayerPrefs(string heroName, int xpToAdd)
        {
            string xpKey = $"XP_{heroName}";
            int currentXp = PlayerPrefs.GetInt(xpKey, 0);
            currentXp += xpToAdd;
            PlayerPrefs.SetInt(xpKey, currentXp);

            int newLevel = LevelSystem.GetLevelFromXp(currentXp);
            PlayerPrefs.SetInt($"Level_{heroName}", newLevel);

            Debug.Log($"[XP-PlayerPrefs] {heroName}: +{xpToAdd} XP = {currentXp} total, Level {newLevel}");
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Updates character stats to match new level using LevelSystem.
        /// </summary>
        /// <param name="characterData">Character data to update</param>
        /// <param name="newLevel">New character level</param>
        private void UpdateCharacterStats(CharacterData characterData, int newLevel)
        {
            var newStats = LevelSystem.GetBaseStats(characterData.characterSlot, newLevel);
            characterData.baseStats = newStats;

            var totalStatsField = characterData.GetType().GetField("TotalStats",
                BindingFlags.Public | BindingFlags.Instance | BindingFlags.NonPublic);

            if (totalStatsField != null)
            {
                totalStatsField.SetValue(characterData, newStats);
                Debug.Log($"[Stats] {characterData.characterName} stats updated to level {newLevel}");
            }
        }
    }

    // ====================================================================================
    // BATTLE END PERSISTENT HANDLER
    // ====================================================================================

    /// <summary>
    /// Persistent GameObject component handling post-battle delays and scene transitions.
    /// Manages result UI timing, quest updates, and scene loading based on battle outcome.
    /// </summary>
    public class BattleEndPersistentHandler : MonoBehaviour
    {
        /// <summary>
        /// Starts the post-battle routine coroutine.
        /// </summary>
        /// <param name="victory">True if battle was won</param>
        /// <param name="nextAction">Next post-battle action from router</param>
        /// <param name="sceneTarget">Target scene name for scene transitions</param>
        /// <param name="questUpdate">Quest update string in format "questID:objectiveID"</param>
        /// <param name="completeQuestID">Quest ID to mark as complete</param>
        public void StartPostBattleRoutine(
            bool victory,
            BattlePostActionRouter.PostBattleAction nextAction,
            string sceneTarget,
            string questUpdate,
            string completeQuestID
        )
        {
            StartCoroutine(PostBattleRoutine(victory, nextAction, sceneTarget, questUpdate, completeQuestID));
        }

        /// <summary>
        /// Main post-battle coroutine handling result display, quest updates, and scene transitions.
        /// </summary>
        /// <param name="victory">Battle victory status</param>
        /// <param name="nextAction">Next action from post-battle router</param>
        /// <param name="sceneTarget">Target scene for loading</param>
        /// <param name="questUpdate">Quest objective update string</param>
        /// <param name="completeQuestID">Quest to complete</param>
        /// <returns>IEnumerator for coroutine execution</returns>
        private IEnumerator PostBattleRoutine(
            bool victory,
            BattlePostActionRouter.PostBattleAction nextAction,
            string sceneTarget,
            string questUpdate,
            string completeQuestID
        )
        {
            Debug.Log($"[BattleEndPersistentHandler] Post-battle routine. Victory={victory} Next={nextAction}");

            // Wait for result display duration
            yield return new WaitForSeconds(6f);

            // Hide result UI
            HideResultUI();

            // Restore roaming music (if using this controller)
            BattleMusicController.Instance?.RestorePreviousMusic();

            // -----------------------------
            // LOSE: Return to map (default)
            // -----------------------------
            if (!victory)
            {
                if (TemporarySceneManager.Instance != null)
                    TemporarySceneManager.Instance.UnloadTemporaryScene();

                Destroy(gameObject, 1f);
                yield break;
            }

            // -----------------------------
            // WIN: Determine flow
            // -----------------------------
            if (nextAction == BattlePostActionRouter.PostBattleAction.AdvanceWorld)
            {
                // 1) Unload battle scene
                if (TemporarySceneManager.Instance != null)
                {
                    TemporarySceneManager.Instance.UnloadTemporaryScene();
                    yield return WaitForBattleSceneUnload("BattleArena");
                }

                // 2) Advance world progression
                if (WorldQuestManager.Instance != null)
                {
                    WorldQuestManager.Instance.AdvanceToNextWorld();
                }
                else
                {
                    Debug.LogError("[BattleEndPersistentHandler] WorldQuestManager.Instance NULL!");
                }
            }
            else if (nextAction == BattlePostActionRouter.PostBattleAction.LoadSpecificScene)
            {
                // 1) Apply quest updates (if required)
                ApplyQuestUpdate(questUpdate, completeQuestID);

                // 2) Unload battle scene (if present)
                if (TemporarySceneManager.Instance != null)
                {
                    TemporarySceneManager.Instance.UnloadTemporaryScene();
                    yield return WaitForBattleSceneUnload("BattleArena");
                }

                // 3) Load target scene (with loading screen if available)
                if (!string.IsNullOrEmpty(sceneTarget))
                {
                    Debug.Log($"[BattleEndPersistentHandler] LoadSpecificScene -> {sceneTarget}");

                    if (LoadingScreenUI.Instance != null)
                        LoadingScreenUI.Instance.LoadSceneWithLoading(sceneTarget);
                    else
                        SceneManager.LoadScene(sceneTarget);
                }
                else
                {
                    Debug.LogWarning("[BattleEndPersistentHandler] LoadSpecificScene requested but SceneTarget is empty -> ReturnToMap");
                }
            }
            else
            {
                // Default: Return to map
                if (TemporarySceneManager.Instance != null)
                    TemporarySceneManager.Instance.UnloadTemporaryScene();
            }

            Destroy(gameObject, 1f);
        }

        /// <summary>
        /// Waits for battle scene to fully unload before proceeding.
        /// </summary>
        /// <param name="battleSceneName">Name of the battle scene to unload</param>
        /// <returns>IEnumerator for scene unloading wait</returns>
        private IEnumerator WaitForBattleSceneUnload(string battleSceneName)
        {
            Scene battleScene = SceneManager.GetSceneByName(battleSceneName);
            float elapsed = 0f;
            const float maxWaitSeconds = 6f;

            while (battleScene.IsValid() && battleScene.isLoaded && elapsed < maxWaitSeconds)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            yield return new WaitForSeconds(0.25f);
        }

        /// <summary>
        /// Applies quest updates and completes quests based on battle outcome.
        /// </summary>
        /// <param name="questUpdate">Quest update string in format "questID:objectiveID"</param>
        /// <param name="completeQuestID">Quest ID to mark as complete</param>
        private void ApplyQuestUpdate(string questUpdate, string completeQuestID)
        {
            // Example questUpdate: "labyrinth_escape:defeat_rac:1"
            if (QuestManager.Instance != null && !string.IsNullOrEmpty(questUpdate))
            {
                try
                {
                    var parts = questUpdate.Split(':');
                    if (parts.Length >= 2)
                    {
                        string questID = parts[0];
                        string objectiveID = parts[1];

                        Debug.Log($"[BattleEndPersistentHandler] QuestUpdate -> quest='{questID}' objective='{objectiveID}'");
                        QuestManager.Instance.UpdateObjective(questID, objectiveID);
                    }
                    else
                    {
                        Debug.LogWarning($"[BattleEndPersistentHandler] Invalid QuestUpdate format: '{questUpdate}'");
                    }
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[BattleEndPersistentHandler] ApplyQuestUpdate error: {e.Message}");
                }
            }

            if (QuestManager.Instance != null && !string.IsNullOrEmpty(completeQuestID))
            {
                try
                {
                    Debug.Log($"[BattleEndPersistentHandler] CompleteQuest -> '{completeQuestID}'");
                    QuestManager.Instance.CompleteQuest(completeQuestID);
                }
                catch (System.Exception e)
                {
                    Debug.LogError($"[BattleEndPersistentHandler] CompleteQuest error: {e.Message}");
                }
            }
        }

        /// <summary>
        /// Hides all result UI elements.
        /// </summary>
        private void HideResultUI()
        {
            var resultUI = Object.FindAnyObjectByType<BattleResultUIController>();
            if (resultUI != null)
            {
                resultUI.HideAll();
                return;
            }

            var youWin = GameObject.Find("YouWin");
            var youLose = GameObject.Find("YouLose");
            if (youWin != null) youWin.SetActive(false);
            if (youLose != null) youLose.SetActive(false);
        }
    }
}