using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>Rewards that work for the whole team. A battle uses up the second chance and the tokens.</summary>
public class Perks
{
    public int Armor, LastBreath, Attack, Lucky = 1, DoubleDiceTurns, Rerolls;
    public bool SecondChance;
}

/// <summary>A character in the run. Its card is a copy that rewards can change.</summary>
public class Hero
{
    public readonly CardData Source, Card;
    public int Hp;
    internal int DiceFloor, EdgeBonus, DiceBonus; // percent

    public Hero(CardData source)
    {
        Source = source;
        Card = UnityEngine.Object.Instantiate(source);
        Card.name = source.name;
        Hp = source.maxHp;
    }

    // Always from the original dice, so the order of the rewards does not matter.
    internal void UpdateDice()
    {
        int n = Source.diceCurve.Length;
        for (int i = 0; i < n; i++)
        {
            float x = Source.diceCurve[i];
            if (i < 2) x = Mathf.Max(x, DiceFloor / 100f);
            if (i >= n - 2) x *= 1 + EdgeBonus / 100f;
            Card.diceCurve[i] = x * (1 + DiceBonus / 100f);
        }
    }
}

/// <summary>One of the three rewards on offer.</summary>
public class RewardOption
{
    public RewardData Reward;
    /// <summary>The character a new card reward brings.</summary>
    public CardData NewCard;

    public string Text => NewCard != null ? $"{NewCard.title} takıma katılır: {string.Join(", ", NewCard.moves.Select(m => m.title))}. {NewCard.maxHp} can."
        : string.Format(Reward.text, Reward.amount, Reward.cost);
}

/// <summary>A run: the team, its HP between bosses and the rewards it took. No UI.</summary>
public class Run
{
    public readonly RunData Data;
    public readonly List<Hero> Team = new List<Hero>();
    public readonly Perks Perks = new Perks();

    readonly CardData[] pool;
    readonly System.Random rng;
    readonly HashSet<(RewardEffect, Hero, int)> taken = new HashSet<(RewardEffect, Hero, int)>();

    public Run(RunData data, CardData[] pool, System.Random rng)
    {
        Data = data;
        this.pool = pool;
        this.rng = rng;
    }

    /// <summary>Random characters that are not in the team.</summary>
    public CardData[] Candidates(int count) => pool.Except(Team.Select(h => h.Source)).OrderBy(_ => rng.Next()).Take(count).ToArray();

    public void Add(CardData character) => Team.Add(new Hero(character));

    /// <summary>A battle of the team with its current HP.</summary>
    public Battle Fight(BossData boss) => new Battle(Team.Select(h => h.Card).ToArray(), boss, rng, Team.Select(h => h.Hp).ToArray(), Perks);

    /// <summary>Takes the HP over from a beaten boss's battle and gives a part of it back.</summary>
    public void Recover(Battle won)
    {
        for (int i = 0; i < Team.Count; i++)
        {
            int max = Team[i].Card.maxHp;
            Team[i].Hp = Math.Min(max, won.Cards[i].Hp + Battle.Round(max * Data.recovery));
        }
    }

    /// <summary>One health, one power and one dice reward. A special one may replace power or dice.</summary>
    public RewardOption[] Options()
    {
        var options = new[] { Pick(RewardKind.Health), Pick(RewardKind.Power), Pick(RewardKind.Dice) };
        if (rng.NextDouble() < Data.specialChance && Pick(RewardKind.Special) is RewardOption special) options[rng.Next(1, 3)] = special;
        return options.Where(o => o != null).ToArray();
    }

    RewardOption Pick(RewardKind kind)
    {
        var useful = Data.rewards.Where(r => r.kind == kind && Fits(r)).ToArray();
        if (useful.Length == 0) return null;
        var reward = useful[rng.Next(useful.Length)];
        return new RewardOption { Reward = reward, NewCard = reward.effect == RewardEffect.NewCard ? Candidates(1)[0] : null };
    }

    /// <summary>True when the reward can still do something for the team.</summary>
    public bool Fits(RewardData r)
    {
        if (r.NeedsCard) return Enumerable.Range(0, Team.Count).Any(i => Fits(r, i));
        switch (r.effect)
        {
            case RewardEffect.FullHeal: return Team.Any(h => h.Hp < h.Card.maxHp);
            case RewardEffect.NewCard: return Team.Count < Data.maxTeam && Candidates(1).Length > 0;
            case RewardEffect.Armor when !Team.Any(h => h.Card.moves.Any(m => m.IsShield)): return false;
            default: return !taken.Contains((r.effect, null, -1));
        }
    }

    /// <summary>True when the reward can be given to this card.</summary>
    public bool Fits(RewardData r, int card)
    {
        if (r.NeedsMove) return Enumerable.Range(0, Team[card].Card.moves.Length).Any(m => Fits(r, card, m));
        if (r.effect == RewardEffect.LoadedDie && Team[card].Source.diceCurve[0] * 100 >= r.amount) return false;
        return !taken.Contains((r.effect, Team[card], -1));
    }

    /// <summary>True when the reward can be given to this move.</summary>
    public bool Fits(RewardData r, int card, int move) =>
        (r.effect != RewardEffect.QuickHand || Team[card].Card.moves[move].cooldown > r.amount) && !taken.Contains((r.effect, Team[card], move));

    /// <summary>Applies a reward. Card and move matter only when the reward needs them.</summary>
    public void Take(RewardOption option, int card = -1, int move = -1)
    {
        var r = option.Reward;
        var hero = r.NeedsCard ? Team[card] : null;
        taken.Add((r.effect, hero, r.NeedsMove ? move : -1));
        switch (r.effect)
        {
            case RewardEffect.FullHeal: foreach (var h in Team) h.Hp = h.Card.maxHp; break;
            case RewardEffect.Toughness:
                hero.Card.maxHp += r.amount;
                hero.Hp += r.amount;
                break;
            case RewardEffect.Lifesteal: hero.Card.lifesteal = r.amount; break;
            case RewardEffect.SecondChance: Perks.SecondChance = true; break;
            case RewardEffect.Sharpen: hero.Card.moves[move].bonus = r.amount; break;
            case RewardEffect.QuickHand: hero.Card.moves[move].cooldown = r.amount; break;
            case RewardEffect.Armor: Perks.Armor = r.amount; break;
            case RewardEffect.LastBreath: Perks.LastBreath = r.amount; break;
            case RewardEffect.GoldenDie: hero.DiceBonus = r.amount; hero.UpdateDice(); break;
            case RewardEffect.SharpEdge: hero.EdgeBonus = r.amount; hero.UpdateDice(); break;
            case RewardEffect.LoadedDie: hero.DiceFloor = r.amount; hero.UpdateDice(); break;
            case RewardEffect.LuckyNumber: Perks.Lucky = r.amount; break;
            case RewardEffect.DoubleDice: Perks.DoubleDiceTurns = r.amount; break;
            case RewardEffect.Reroll: Perks.Rerolls += r.amount; break;
            case RewardEffect.NewCard: Add(option.NewCard); break;
            case RewardEffect.BloodPact:
                foreach (var h in Team) h.Hp = Math.Max(1, h.Hp - Battle.Round(h.Hp * r.cost / 100f));
                Perks.Attack = r.amount;
                break;
        }
    }
}
