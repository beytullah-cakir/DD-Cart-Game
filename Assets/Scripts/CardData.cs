using System;
using UnityEngine;

/// <summary>What a move does with its rolled power.</summary>
public enum MoveKind { Damage, Shield, Heal, ShieldAll }

/// <summary>One of a card's three moves.</summary>
[Serializable]
public class MoveData
{
    public string title;
    [Tooltip("Own picture of the move. Empty: the picture of its kind.")]
    public Texture2D icon;
    public MoveKind kind;
    public int power;
    [Tooltip("Turns the move must wait after it is used.")]
    public int cooldown;

    /// <summary>True when the player must pick the card that receives it.</summary>
    public bool NeedsTarget => kind == MoveKind.Shield || kind == MoveKind.Heal;
}

/// <summary>A player card: picture, health, dice profile and moves.</summary>
[CreateAssetMenu(menuName = "Card Game/Card")]
public class CardData : ScriptableObject
{
    public Texture2D art;
    public int maxHp;
    [Tooltip("Multipliers from the lowest roll (1) to the highest (20). Rolls in between are interpolated.")]
    public float[] diceCurve;
    public MoveData[] moves;

    /// <summary>Power multiplier for a d20 roll (1 to 20).</summary>
    public float Multiplier(int roll)
    {
        float t = (roll - 1) / 19f * (diceCurve.Length - 1);
        int i = Mathf.Min((int)t, diceCurve.Length - 2);
        return Mathf.Lerp(diceCurve[i], diceCurve[i + 1], t - i);
    }

    /// <summary>Real power of a move for a d20 roll.</summary>
    public int Power(int move, int roll) => Mathf.FloorToInt(moves[move].power * Multiplier(roll) + .5f);
}
