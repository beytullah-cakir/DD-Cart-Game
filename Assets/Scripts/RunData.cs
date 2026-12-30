using System;
using UnityEngine;

/// <summary>Which of the three choices a reward fills. A special one takes the place of a power or dice reward.</summary>
public enum RewardKind { Health, Power, Dice, Special }

/// <summary>What a reward does. "Percent" amounts are added: 25 means +25%.</summary>
public enum RewardEffect
{
    /// <summary>Every card is at full HP.</summary>
    FullHeal,
    /// <summary>A card gets <c>amount</c> more max HP and heals as much.</summary>
    Toughness,
    /// <summary>A card heals by <c>amount</c> percent of the damage it deals.</summary>
    Lifesteal,
    /// <summary>Once in the run, the first card that would die keeps 1 HP.</summary>
    SecondChance,
    /// <summary>A move gets <c>amount</c> percent more base power.</summary>
    Sharpen,
    /// <summary>The cooldown of a move drops to <c>amount</c>.</summary>
    QuickHand,
    /// <summary>Every shield is <c>amount</c> percent stronger.</summary>
    Armor,
    /// <summary>Cards below half HP deal <c>amount</c> percent more damage.</summary>
    LastBreath,
    /// <summary>All dice multipliers of a card rise by <c>amount</c> percent.</summary>
    GoldenDie,
    /// <summary>The two highest dice multipliers of a card rise by <c>amount</c> percent.</summary>
    SharpEdge,
    /// <summary>The two lowest dice multipliers of a card are at least <c>amount</c> percent.</summary>
    LoadedDie,
    /// <summary>A counted roll of 20 multiplies the move by <c>amount</c>.</summary>
    LuckyNumber,
    /// <summary>Two dice are rolled in the first <c>amount</c> turns of a battle, the higher one counts.</summary>
    DoubleDice,
    /// <summary><c>amount</c> tokens. Each one rolls a die again.</summary>
    Reroll,
    /// <summary>A new character joins the team.</summary>
    NewCard,
    /// <summary>Every card loses <c>cost</c> percent of its HP, every attack deals <c>amount</c> percent more.</summary>
    BloodPact,
}

/// <summary>One reward of the pool.</summary>
[Serializable]
public class RewardData
{
    public string title;
    public RewardKind kind;
    public RewardEffect effect;
    public int amount;
    [Tooltip("Second number of the effect.")]
    public int cost;
    [TextArea, Tooltip("Shown to the player. {0} is the amount, {1} the cost.")]
    public string text;

    public bool NeedsMove => effect == RewardEffect.Sharpen || effect == RewardEffect.QuickHand;
    public bool NeedsCard => NeedsMove || effect == RewardEffect.Toughness || effect == RewardEffect.Lifesteal
        || effect == RewardEffect.GoldenDie || effect == RewardEffect.SharpEdge || effect == RewardEffect.LoadedDie;
}

/// <summary>Numbers and rewards of a run.</summary>
[CreateAssetMenu(menuName = "Card Game/Run")]
public class RunData : ScriptableObject
{
    [Tooltip("Part of the max HP a card gets back after a boss. A dead card returns with it.")]
    public float recovery;
    [Tooltip("Chance that a special reward takes the place of the power or dice reward.")]
    public float specialChance;
    public int teamSize, maxTeam;
    public RewardData[] rewards;
}
