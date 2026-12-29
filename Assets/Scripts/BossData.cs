using System;
using UnityEngine;

/// <summary>What a boss move does. "One card" is a random living card unless the effect says otherwise.</summary>
public enum BossEffect
{
    /// <summary>Damage only.</summary>
    Hit,
    /// <summary>Damage; the card cannot be played for <c>turns</c>. A full block prevents it.</summary>
    Stun,
    /// <summary>Damage; the tower shield is out of hand for <c>turns</c>.</summary>
    ShieldThrow,
    /// <summary>Damage; for <c>turns</c> every other card deals half damage.</summary>
    Duel,
    /// <summary>Damage; the move the card used last is locked for <c>turns</c>.</summary>
    Disarm,
    /// <summary><c>amount</c> damage if the player won this turn's bet, <c>damage</c> if not.</summary>
    Bet,
    /// <summary>Takes HP, never the last one. The next bet decides who gets it.</summary>
    Pawn,
    /// <summary>No hit now. Next turn's bet: the boss takes <c>amount</c>, or every card takes <c>damage</c>.</summary>
    DoubleOrNothing,
    /// <summary>Damage; the boss heals by the HP lost.</summary>
    Drain,
    /// <summary>Damage; the boss cannot regenerate for <c>turns</c>, this turn included.</summary>
    StopRegen,
    /// <summary>Uses the player's move of this turn, with at least <c>damage</c>.</summary>
    Mimic,
    /// <summary>A copy of the played card with <c>amount</c> HP. Hits for <c>damage</c> every turn and takes attacks first.</summary>
    Twin,
    /// <summary>Damage to the played card, which cannot be played for <c>turns</c>.</summary>
    Prison,
    /// <summary>Damage and <c>amount</c> curse marks.</summary>
    Curse,
    /// <summary>Every mark deals <c>damage</c> to its card and disappears.</summary>
    BurstMarks,
    /// <summary>Damage, plus <c>amount</c> for every hour passed.</summary>
    ClockSpear,
    /// <summary>Damage; the clock moves <c>amount</c> extra hours. Never brings midnight.</summary>
    ClockForward,
    /// <summary>Damage; <c>amount</c> more if the card is not played within <c>turns</c>.</summary>
    Hourglass,
    /// <summary>Damage to the living card with the least HP. The boss heals <c>amount</c> if it dies.</summary>
    Rake,
    /// <summary>One random move of <see cref="BossData.champions"/>.</summary>
    Champion,
    /// <summary>The boss heals <c>amount</c>. Never twice in a row.</summary>
    Restock,
}

/// <summary>One move a boss can make.</summary>
[Serializable]
public class BossMove
{
    public string title;
    public BossEffect effect;
    public int damage;
    public bool hitsAll;
    [Tooltip("Second number of the effect: heal, marks, hours and so on.")]
    public int amount;
    [Tooltip("How long the effect lasts, in turns.")]
    public int turns;
    [Tooltip("Relative chance of being picked.")]
    public int weight = 1;
    [Tooltip("Most uses in one battle. 0: no limit.")]
    public int maxUses;
}

/// <summary>A boss: picture, health, moves and the numbers of its special rule. A rule number of 0 turns that rule off.</summary>
[CreateAssetMenu(menuName = "Card Game/Boss")]
public class BossData : ScriptableObject
{
    public string title;
    public Texture2D art;
    public int maxHp;
    [TextArea, Tooltip("Special rule, shown to the player.")]
    public string rule;
    [Tooltip("If a picked move is not possible, the first possible one in this list is used.")]
    public BossMove[] moves;
    [Tooltip("Moves borrowed by the Champion effect.")]
    public BossMove[] champions;

    [Header("Tower shield")]
    public int shieldHp;
    public int shieldBrokenTurns;
    [Tooltip("Extra damage taken without the shield: 0.5 is 50% more.")]
    public float openBonus;

    [Header("Open bet")]
    [Tooltip("Rolls a d20 the player sees at the start of every turn.")]
    public bool openBet;

    [Header("Open wound")]
    public int regen;
    [Tooltip("Damage in one turn that stops the regeneration of that turn.")]
    public int regenStopDamage;
    [Tooltip("Heals this much once, the first time HP is below half.")]
    public int moltHeal;

    [Header("Curse marks")]
    [Tooltip("Each mark lowers the roll of its card by this.")]
    public int markPenalty;
    public int maxMarks;
    [Tooltip("A raw roll of at least this clears the marks of the played card.")]
    public int cleanseRoll;

    [Header("Midnight")]
    [Tooltip("The run is lost when this many hours have passed.")]
    public int clockHours;
    [Tooltip("Damage in one turn that turns the clock back one hour.")]
    public int rewindDamage;

    [Header("House die")]
    [Tooltip("Power multiplier of the boss for a roll of 1.")]
    public float dieMin;
    [Tooltip("Power multiplier of the boss for a roll of 20.")]
    public float dieMax;
    [Tooltip("Damage multiplier once HP has reached half.")]
    public int rageFactor;
}
