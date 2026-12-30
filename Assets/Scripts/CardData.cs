using System;
using UnityEngine;

/// <summary>What a move does with its rolled power. A hex deals no damage of its own; its effect does the work.</summary>
public enum MoveKind { Damage, Shield, Heal, ShieldAll, Hex }

/// <summary>What a move does besides its kind. "Rolled" amounts follow the die like power does.</summary>
public enum MoveEffect
{
    None,
    /// <summary>Self shield. What it blocks this turn hits the boss.</summary>
    Thorns,
    /// <summary>Heals the most wounded card by the rolled <c>amount</c>.</summary>
    LifeArrow,
    /// <summary>Every boss hit of this turn is weaker by the rolled <c>amount</c>.</summary>
    Weaken,
    /// <summary>The team's next attack is <c>amount</c> percent stronger.</summary>
    HunterMark,
    /// <summary>Hits twice when the counted roll is at least <c>amount</c>.</summary>
    DoubleStrike,
    /// <summary>The boss's single-target hits of the next turn go to the chosen card.</summary>
    Taunt,
    /// <summary>Self shield. The card's next attack is multiplied by <c>amount</c>.</summary>
    Focus,
    /// <summary>The damage lands <c>turns</c> turns later, even if the card is dead by then.</summary>
    Meteor,
    /// <summary>Base power is <c>amount</c> while the boss is poisoned.</summary>
    PoisonedBonus,
    /// <summary>The boss takes the power for <c>turns</c> turns, this one included. Does not stack.</summary>
    Poison,
    /// <summary>Costs the card <c>amount</c> HP. Not usable when that would kill it.</summary>
    BloodPrice,
    /// <summary>The boss's single-target hits of this turn go to this card.</summary>
    Challenge,
    /// <summary>Base power is <c>amount</c> while the card is below half HP.</summary>
    LastStand,
}

/// <summary>One of a card's three moves.</summary>
[Serializable]
public class MoveData
{
    public string title;
    [Tooltip("Own picture of the move. Empty: the picture of its kind.")]
    public Texture2D icon;
    public MoveKind kind;
    public int power;
    public MoveEffect effect;
    [Tooltip("Number of the effect: heal, percent, roll, HP and so on.")]
    public int amount;
    [Tooltip("How long the effect lasts, in turns.")]
    public int turns;
    [Tooltip("Turns the move must wait after it is used.")]
    public int cooldown;
    /// <summary>Percent a reward added to the base power. Only on the copies of a run.</summary>
    [NonSerialized] public int bonus;

    public bool IsShield => kind == MoveKind.Shield || kind == MoveKind.ShieldAll;

    /// <summary>True when the player must pick the card that receives it.</summary>
    public bool NeedsTarget => effect == MoveEffect.Taunt || effect == MoveEffect.None && (kind == MoveKind.Shield || kind == MoveKind.Heal);
}

/// <summary>A player card: picture, health, dice profile and moves.</summary>
[CreateAssetMenu(menuName = "Card Game/Card")]
public class CardData : ScriptableObject
{
    public string title;
    public Texture2D art;
    public int maxHp;
    [Tooltip("Multipliers from the lowest roll (1) to the highest (20). Rolls in between are interpolated.")]
    public float[] diceCurve;
    public MoveData[] moves;
    /// <summary>Percent of the dealt damage the card heals by, from a reward. Only on the copies of a run.</summary>
    [NonSerialized] public int lifesteal;

    /// <summary>Power multiplier for a d20 roll (1 to 20).</summary>
    public float Multiplier(int roll)
    {
        float t = (roll - 1) / 19f * (diceCurve.Length - 1);
        int i = Mathf.Min((int)t, diceCurve.Length - 2);
        return Mathf.Lerp(diceCurve[i], diceCurve[i + 1], t - i);
    }

    /// <summary>A base number after a d20 roll.</summary>
    public int Rolled(float basePower, int roll) => Mathf.FloorToInt(basePower * Multiplier(roll) + .5f);

    /// <summary>Power of a move for a d20 roll, before any battle effect.</summary>
    public int Power(int move, int roll) => Rolled(moves[move].power, roll);
}
