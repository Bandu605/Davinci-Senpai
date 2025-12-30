// -----------------------------------------------------------------------------------------
// File: Script/BattleManager/Fighters/Fighter.cs
// Version: beta 1.0.0
// Modified By: Francesco, Lorenzo
// -----------------------------------------------------------------------------------------

using System.Collections.Generic;
using UnityEngine;
using BattleSystem;

/// <summary>
/// Base abstract class for all battle participants (characters, enemies).
/// Implements core fighter attributes, stat management, damage/healing logic, and death handling.
/// Serves as the foundation for both playable characters and enemies in the battle system.
/// </summary>
public abstract class Fighter : MonoBehaviour, IFighter
{
    // ===== FIGHTER IDENTITY & ABILITIES =====
    /// <summary>Display name of the fighter in battle UI.</summary>
    public string fighterName { get; set; }

    /// <summary>List of abilities (skills, spells) available to this fighter.</summary>
    public List<IAbility> abilities { get; set; }

    /// <summary>Number of times special/signature moves have been used (for limit breaks, etc.).</summary>
    public int specialUsed { get; set; }

    /// <summary>Reference to the original character data (stats, progression) used for initialization.</summary>
    public CharacterData OriginatingData { get; protected set; }


    // ===== ACTIVE EFFECTS & STATUS =====

    /// <summary>Currently active stance effect (modifies behavior/defense).</summary>
    public EffectInstance ActiveStance { get; set; }

    /// <summary>Flag to skip this fighter's next turn (stun, delay, etc.).</summary>
    public bool SkipNextTurn { get; set; }

    /// <summary>Counter-attack effect that triggers when hit.</summary>
    public EffectInstance ActiveCounter { get; set; }

    /// <summary>Protection effect that reduces/absorbs incoming damage.</summary>
    public EffectInstance ActiveProtection { get; set; }

    /// <summary>Indicates if the fighter can enter a powered-up 'Absolute Form'.</summary>
    public bool IsAbsoluteFormReady { get; set; }

    /// <summary>
    /// Flag for Servant Sacrifice mechanic.
    /// When active, indicates this fighter will sacrifice itself to protect another.
    /// </summary>
    public bool IsServantSacrificeActive { get; set; }


    // ===== CURRENT STATS =====

    /// <summary>Current character level.</summary>
    public int currentLevel { get; set; }

    /// <summary>Current health points. When <=0, fighter is dead.</summary>
    public float currentHp { get; set; }

    /// <summary>Current agility stat (affects turn order and evasion).</summary>
    public float currentAgility { get; set; }

    /// <summary>Current strength stat (affects physical damage).</summary>
    public float currentStrength { get; set; }

    /// <summary>Current magic stat (affects spell damage and healing).</summary>
    public float currentMagic { get; set; }

    /// <summary>Current accuracy stat (affects hit chance).</summary>
    public float currentAccuracy { get; set; }

    /// <summary>Death flag. True when HP reaches zero.</summary>
    public bool dead { get; set; }


    // ===== STAT BUFFERS (TEMPORARY MODIFIERS) =====
    // These buffers hold temporary stat changes from buffs/debuffs and are applied on top of base stats.

    private float _agilityBuffer;
    private float _strengthBuffer;
    private float _magicBuffer;
    private float _accuracyBuffer;
    private float _hpBuffer; // Acts as temporary shield/overheal buffer


    // ===== INITIALIZATION =====

    /// <summary>
    /// Initializes the fighter with data from a CharacterData asset.
    /// Sets base stats, name, level, and prepares ability list.
    /// </summary>
    /// <param name="characterData">The CharacterData scriptable object containing base stats and identity.</param>
    public virtual void Initialize(CharacterData characterData)
    {
        OriginatingData = characterData;
        fighterName = characterData.characterName;
        currentLevel = characterData.level;
        currentHp = characterData.TotalStats.hp;
        currentAgility = characterData.TotalStats.agility;
        currentStrength = characterData.TotalStats.strength;
        currentMagic = characterData.TotalStats.magic;
        currentAccuracy = characterData.TotalStats.accuracy;
        abilities = new List<IAbility>();
        SkipNextTurn = false;
        IsAbsoluteFormReady = false;
        IsServantSacrificeActive = false;
        dead = false; // Explicitly set to false on initialization
    }


    // ===== STAT RETRIEVAL =====

    /// <summary>
    /// Gets the current value of a specified attribute, including temporary buffers.
    /// Returned value is clamped to be non-negative.
    /// </summary>
    /// <param name="attributeType">The attribute to retrieve (HP, Agility, Strength, etc.).</param>
    /// <returns>The final calculated value of the attribute.</returns>
    public float getAttribute(AttributeType attributeType)
    {
        switch (attributeType)
        {
            case AttributeType.Hp:
                return Mathf.Max(0, currentHp);
            case AttributeType.Agility:
                return Mathf.Max(0, currentAgility + _agilityBuffer);
            case AttributeType.Strength:
                return Mathf.Max(0, currentStrength + _strengthBuffer);
            case AttributeType.Magic:
                return Mathf.Max(0, currentMagic + _magicBuffer);
            case AttributeType.Accuracy:
                return Mathf.Max(0, currentAccuracy + _accuracyBuffer);
            default:
                return 0f;
        }
    }


    // ===== BUFFER & EFFECT MANAGEMENT =====

    /// <summary>
    /// Resets all temporary stat buffers and clears active combat effects (Stance, Counter, Protection).
    /// Note: ServantSacrificeActive flag is NOT reset here; it persists until consumed.
    /// </summary>
    public void ResetBuffers()
    {
        _agilityBuffer = 0;
        _strengthBuffer = 0;
        _magicBuffer = 0;
        _accuracyBuffer = 0;
        ActiveStance = null;
        ActiveCounter = null;
        ActiveProtection = null;
        // NOTE: ServantSacrifice is NOT reset here, it's consumed on use.
    }

    /// <summary>
    /// Applies a temporary buff (or debuff if negative) to a specific attribute.
    /// The change is stored in the corresponding buffer.
    /// </summary>
    /// <param name="attribute">The attribute to modify.</param>
    /// <param name="value">The amount to add to the buffer (can be positive or negative).</param>
    public void ApplyBuff(AttributeType attribute, float value)
    {
        switch (attribute)
        {
            case AttributeType.Agility: _agilityBuffer += value; break;
            case AttributeType.Strength: _strengthBuffer += value; break;
            case AttributeType.Magic: _magicBuffer += value; break;
            case AttributeType.Accuracy: _accuracyBuffer += value; break;
            case AttributeType.Hp: _hpBuffer += value; break;
        }
    }


    // ===== DAMAGE & HEALING =====

    /// <summary>
    /// Processes incoming damage. Damage is first absorbed by the HP buffer (shield),
    /// then applied to actual HP. Triggers death if HP reaches zero.
    /// </summary>
    /// <param name="damageAmount">Raw incoming damage amount.</param>
    /// <returns>A DamageResult struct detailing absorbed damage, HP damage, and new HP value.</returns>
    public virtual DamageResult TakeDamage(float damageAmount)
    {
        float damageAbsorbed = 0;
        float damageToHp = 0;

        float remainingDamage = damageAmount;
        // Apply damage to HP buffer (temporary shield) first
        if (_hpBuffer > 0)
        {
            damageAbsorbed = Mathf.Min(remainingDamage, _hpBuffer);
            _hpBuffer -= damageAbsorbed;
            remainingDamage -= damageAbsorbed;
        }

        // Apply remaining damage to actual HP
        if (remainingDamage > 0)
        {
            damageToHp = remainingDamage;
            currentHp -= damageToHp;
        }

        // Check for death
        if (currentHp <= 0 && !dead)
        {
            dead = true;
            currentHp = 0;
            OnDeath(); // Call death handler
        }

        return new DamageResult
        {
            NewHp = this.currentHp,
            DamageAbsorbed = damageAbsorbed,
            DamageToHp = damageToHp
        };
    }

    /// <summary>
    /// Restores HP to the fighter. Healing is ignored if the fighter is dead.
    /// HP is capped at the maximum defined in OriginatingData.
    /// </summary>
    /// <param name="healAmount">Amount of HP to restore.</param>
    public virtual void Heal(float healAmount)
    {
        if (dead) return; // Cannot heal a dead fighter
        currentHp += healAmount;
        // Cap HP at maximum from original data
        if (OriginatingData != null && currentHp > OriginatingData.TotalStats.hp)
        {
            currentHp = OriginatingData.TotalStats.hp;
        }
    }


    // ===== UTILITY METHODS =====

    /// <summary>
    /// Increments the special move usage counter.
    /// </summary>
    public void IncrementSpecialCounter() => specialUsed++;

    /// <summary>
    /// Checks if the fighter is dead.
    /// </summary>
    /// <returns>True if the fighter's HP is zero and the dead flag is set.</returns>
    public bool IsDead() => dead;


    // ===== DEATH HANDLING =====

    /// <summary>
    /// Default death behavior. Destroys the associated GameObject.
    /// Called automatically when HP reaches zero.
    /// </summary>
    public virtual void OnDeath()
    {
        // Destroy the GameObject when the character dies
        if (Application.isPlaying)
        {
            Destroy(gameObject, 0.5f); // Destroy after a 0.5 second delay
        }
        else
        {
            DestroyImmediate(gameObject); // Immediate destruction in editor
        }
    }
}