using System;
using System.Collections.Generic;
using System.Linq;

/// <summary>A player card during a battle.</summary>
public class Fighter
{
    public readonly CardData Data;
    /// <summary>Turns left before each move can be used again.</summary>
    public readonly int[] Wait;
    public int Hp, Shield;
    /// <summary>Turns the card cannot be played.</summary>
    public int Blocked;
    /// <summary>Curse marks on the card.</summary>
    public int Marks;
    /// <summary>Turns before the hourglass on the card breaks, 0 for none.</summary>
    public int Hourglass;
    /// <summary>What the card's next attack is multiplied by.</summary>
    public int Focus = 1;
    internal bool Thorns;
    internal int HourglassDamage, Pawned, LastMove = -1;
    public bool Alive => Hp > 0;

    public Fighter(CardData data, int hp)
    {
        Data = data;
        Hp = hp;
        Wait = new int[data.moves.Length];
    }
}

/// <summary>Rules of one battle: hidden boss intent, player move, d20, boss move. No UI.</summary>
public class Battle
{
    /// <summary>Faces on the die.</summary>
    public const int Faces = 20;

    public readonly Fighter[] Cards;
    public readonly BossData Boss;
    public int BossHp { get; private set; }
    public int Turn { get; private set; } = 1;
    /// <summary>The move the boss plans for this turn. Hidden from the player.</summary>
    public BossMove Intent { get; private set; }
    /// <summary>Card the intent targets, or -1 for every card.</summary>
    public int IntentTarget { get; private set; }
    /// <summary>The move the boss really made in its last turn.</summary>
    public BossMove LastMove { get; private set; }
    /// <summary>What else happened in the last player move or boss turn, for the player.</summary>
    public readonly List<string> Notes = new List<string>();

    /// <summary>Durability left on the tower shield.</summary>
    public int ShieldHp { get; private set; }
    /// <summary>Turns the boss stays without its tower shield.</summary>
    public int OpenTurns { get; private set; }
    /// <summary>Shield the boss copied from the player, gone after the next player move.</summary>
    public int CopiedShield { get; private set; }
    /// <summary>The boss's visible d20: this turn's bet, or the roll of its last move. 0 for none.</summary>
    public int BossRoll { get; private set; }
    /// <summary>True when this turn's bet also decides the big bet.</summary>
    public bool BigBet => bigBet != null;
    /// <summary>HP of the glass twin, 0 for none.</summary>
    public int TwinHp { get; private set; }
    /// <summary>Hours left before midnight.</summary>
    public int HoursLeft { get; private set; }
    /// <summary>True once the mask is broken and the boss hits harder.</summary>
    public bool Raging { get; private set; }
    /// <summary>The only card that deals full damage this turn, or -1.</summary>
    public int DuelCard => duelTurns > 0 && Cards[duelCard].Alive ? duelCard : -1;

    /// <summary>Damage the poison deals each turn.</summary>
    public int PoisonDamage { get; private set; }
    /// <summary>Turns the boss stays poisoned.</summary>
    public int PoisonTurns { get; private set; }
    /// <summary>Percent added to the team's next attack.</summary>
    public int HuntBonus { get; private set; }
    /// <summary>Card that draws the boss's single-target hits this turn, or -1.</summary>
    public int Pull => pull >= 0 && Cards[pull].Alive ? pull : -1;
    /// <summary>Turns before the next meteor lands, this one excluded. -1 for none.</summary>
    public int MeteorIn => meteors.Count == 0 ? -1 : meteors[0].turn - Turn;

    public bool Won => BossHp <= 0;
    public bool Lost => !Won && (Cards.All(c => !c.Alive) || Boss.clockHours > 0 && HoursLeft <= 0);
    public bool Over => Won || Lost;

    /// <summary>The die that lost when two were rolled, 0 for none.</summary>
    public int LowerRoll { get; private set; }

    readonly Random rng;
    readonly Perks perks;
    int damageTaken; // HP the boss lost this turn
    int played = -1, playedPower, playedRoll;
    MoveKind playedKind;
    int duelCard, duelTurns, noRegen, twinDamage;
    bool molted;
    BossMove bigBet;
    readonly Dictionary<BossMove, int> uses = new Dictionary<BossMove, int>();
    readonly List<(int turn, int power, int card)> meteors = new List<(int turn, int power, int card)>();
    int pull = -1, nextPull = -1, weakened, poisoner;
    int[] lost;

    /// <summary>Without HP every card starts full, without perks no team reward works.</summary>
    public Battle(CardData[] cards, BossData boss, Random rng, int[] hp = null, Perks perks = null)
    {
        this.rng = rng;
        this.perks = perks ?? new Perks();
        Boss = boss;
        BossHp = boss.maxHp;
        ShieldHp = boss.shieldHp;
        HoursLeft = boss.clockHours;
        Cards = cards.Select((c, i) => new Fighter(c, hp == null ? c.maxHp : hp[i])).ToArray();
        StartTurn();
    }

    /// <summary>The player's roll. In the first turns a reward may roll two dice and keep the higher one.</summary>
    public int Roll()
    {
        int roll = RollDie();
        LowerRoll = 0;
        if (Turn > perks.DoubleDiceTurns) return roll;
        int second = RollDie();
        LowerRoll = Math.Min(roll, second);
        return Math.Max(roll, second);
    }

    int RollDie() => rng.Next(1, Faces + 1);

    /// <summary>The roll that counts for a card: curse marks lower it, never below 1.</summary>
    public int Counted(int card, int roll) => Math.Max(1, roll - Boss.markPenalty * Cards[card].Marks);

    public bool CanPlay(int card, int move) => !Over && Cards[card].Alive && Cards[card].Blocked == 0 && Cards[card].Wait[move] == 0
        && (Cards[card].Data.moves[move].effect != MoveEffect.BloodPrice || Cards[card].Hp > Cards[card].Data.moves[move].amount);

    /// <summary>True when the card has at least one move ready.</summary>
    public bool CanAct(int card) => Enumerable.Range(0, Cards[card].Wait.Length).Any(m => CanPlay(card, m));

    /// <summary>Power of a move right now for a counted roll, with every bonus of the card and the team.</summary>
    public int Power(int card, int move, int counted)
    {
        var c = Cards[card];
        var m = c.Data.moves[move];
        bool raised = m.effect == MoveEffect.PoisonedBonus && PoisonTurns > 0 || m.effect == MoveEffect.LastStand && c.Hp * 2 < c.Data.maxHp;
        int power = c.Data.Rolled((raised ? m.amount : m.power) * Boost(c, m, counted), counted);
        return m.effect == MoveEffect.DoubleStrike && counted >= m.amount ? power * 2 : power;
    }

    /// <summary>The second number of a move for a counted roll: its heal, its weakening or its raised power.</summary>
    public int Side(int card, int move, int counted)
    {
        var c = Cards[card];
        var m = c.Data.moves[move];
        bool isPower = m.effect == MoveEffect.PoisonedBonus || m.effect == MoveEffect.LastStand;
        return c.Data.Rolled(m.amount * (isPower ? Boost(c, m, counted) : Lucky(counted)), counted);
    }

    int Lucky(int counted) => counted == Faces ? perks.Lucky : 1;

    float Boost(Fighter c, MoveData m, int counted)
    {
        float boost = (1 + m.bonus / 100f) * Lucky(counted);
        if (m.IsShield) boost *= 1 + perks.Armor / 100f;
        if (m.kind != MoveKind.Damage) return boost;
        if (c.Hp * 2 < c.Data.maxHp) boost *= 1 + perks.LastBreath / 100f;
        return boost * c.Focus * (1 + HuntBonus / 100f) * (1 + perks.Attack / 100f);
    }

    /// <summary>Applies a move with the given roll and returns its real power.</summary>
    public int Play(int card, int move, int target, int roll)
    {
        var c = Cards[card];
        var data = c.Data;
        var m = data.moves[move];
        int counted = Counted(card, roll);
        int power = Power(card, move, counted);
        int side = m.kind == MoveKind.Hex ? power : Side(card, move, counted);
        Notes.Clear();
        if (roll >= Boss.cleanseRoll) c.Marks = 0;
        c.Hourglass = 0;
        switch (m.kind)
        {
            case MoveKind.Damage:
                c.Focus = 1;
                HuntBonus = 0;
                power = Dueled(card, power);
                if (m.effect == MoveEffect.Meteor) meteors.Add((Turn + m.turns, power, card));
                else power = Strike(power, card);
                break;
            case MoveKind.Shield: Cards[m.NeedsTarget ? target : card].Shield += power; break;
            case MoveKind.Heal: Restore(Cards[target], power); break;
            case MoveKind.ShieldAll: foreach (var x in Cards.Where(x => x.Alive)) x.Shield += power; break;
        }
        switch (m.effect)
        {
            case MoveEffect.Thorns: c.Thorns = true; break;
            case MoveEffect.LifeArrow:
                Restore(Cards.Where(x => x.Alive).OrderByDescending(x => x.Data.maxHp - x.Hp).ThenByDescending(x => x.Marks).First(), side);
                Notes.Add($"En yaralı karta {side} can");
                break;
            case MoveEffect.Weaken:
                weakened = side;
                Notes.Add($"Boss bu tur {side} az vurur");
                break;
            case MoveEffect.HunterMark: HuntBonus = m.amount; break;
            case MoveEffect.DoubleStrike: if (counted >= m.amount) Notes.Add("İki kez vurdu"); break;
            case MoveEffect.Taunt: nextPull = target; break;
            case MoveEffect.Focus: c.Focus = m.amount; break;
            case MoveEffect.Poison:
                PoisonDamage = power = Dueled(card, power);
                PoisonTurns = m.turns;
                poisoner = card;
                break;
            case MoveEffect.BloodPrice: c.Hp -= m.amount; break;
            case MoveEffect.Challenge: pull = card; break;
        }
        played = card;
        playedRoll = roll;
        playedPower = m.effect == MoveEffect.Meteor ? 0 : power; // nothing has landed yet to copy
        playedKind = m.kind;
        c.LastMove = move;
        int cooldown = m.cooldown;
        if (cooldown > 0) c.Wait[move] = cooldown + 1; // +1: this turn's own tick
        return power;
    }

    /// <summary>Boss makes its move, shields expire, effects and cooldowns tick. Returns damage taken per card.</summary>
    public int[] BossTurn()
    {
        lost = new int[Cards.Length];
        Notes.Clear();
        LandLateDamage();
        CopiedShield = 0;

        if (!Won && Boss.moltHeal > 0 && !molted && BossHp * 2 < Boss.maxHp)
        {
            molted = true;
            HealBoss(Boss.moltHeal);
            PoisonTurns = HuntBonus = 0;
            Notes.Add($"Deri değiştirdi, +{Boss.moltHeal} can");
        }
        if (!Won) SettleBets();
        if (!Over)
        {
            // A move picked at the start of the turn may no longer be possible.
            var move = Possible(Intent) ? Intent : Boss.moves.First(Possible);
            uses[move] = uses.TryGetValue(move, out int n) ? n + 1 : 1;
            LastMove = move;
            Do(move);
            if (!Won && TwinHp > 0 && AnyAlive()) Hit(Pull >= 0 ? Pull : RandomAlive(), twinDamage);
            if (!Won) BreakHourglasses();
        }
        EndTurn();
        return lost;
    }

    bool Possible(BossMove m)
    {
        if (m.maxUses > 0 && uses.TryGetValue(m, out int n) && n >= m.maxUses) return false;
        switch (m.effect)
        {
            case BossEffect.ShieldThrow: return OpenTurns == 0;
            case BossEffect.DoubleOrNothing: return LastMove != m;
            case BossEffect.Restock: return LastMove != m && BossHp < Boss.maxHp;
            case BossEffect.Twin: return TwinHp == 0;
            case BossEffect.BurstMarks: return Cards.Where(c => c.Alive).Sum(c => c.Marks) >= 2;
            case BossEffect.ClockForward: return HoursLeft - 1 - m.amount > 0;
            default: return true;
        }
    }

    void Do(BossMove m)
    {
        float scale = 1;
        if (Boss.dieMax > 0)
        {
            BossRoll = RollDie();
            scale = Boss.dieMin + (Boss.dieMax - Boss.dieMin) * (BossRoll - 1) / (Faces - 1);
        }
        if (m.effect == BossEffect.Champion)
        {
            m = Boss.champions[rng.Next(Boss.champions.Length)];
            Notes.Add(m.title);
        }
        int rage = Raging ? Boss.rageFactor : 1;
        int damage = Round(m.damage * scale) * rage;
        // The planned target may have died in the big bet.
        int target = Pull >= 0 ? Pull : IntentTarget >= 0 && Cards[IntentTarget].Alive ? IntentTarget : RandomAlive();
        var card = Cards[target];

        switch (m.effect)
        {
            case BossEffect.Stun:
                if (Hit(target, damage) > 0 && Block(target, m.turns)) Notes.Add("Kart sersemledi");
                break;
            case BossEffect.ShieldThrow:
                Hit(target, damage);
                OpenTurns = Math.Max(OpenTurns, m.turns + 1); // thorns may have just broken the shield
                Notes.Add("Kalkanı elinden çıktı");
                break;
            case BossEffect.Duel:
                Hit(target, damage);
                duelCard = target;
                duelTurns = m.turns + 1;
                break;
            case BossEffect.Disarm:
                Hit(target, damage);
                if (card.Alive && card.LastMove >= 0 && Cards.Count(c => c.Alive) > 1)
                {
                    card.Wait[card.LastMove] = Math.Max(card.Wait[card.LastMove], m.turns + 1);
                    Notes.Add($"{card.Data.moves[card.LastMove].title} kilitlendi");
                }
                break;
            case BossEffect.Bet:
                Notes.Add(BetWon ? "Bahsi kazandın" : "Bahsi kaybettin");
                Hit(target, BetWon ? m.amount : damage);
                break;
            case BossEffect.Pawn:
                card.Pawned = Hit(target, damage, 1);
                break;
            case BossEffect.DoubleOrNothing:
                bigBet = m;
                Notes.Add("Büyük bahis sonraki tur");
                break;
            case BossEffect.Drain:
                HealBoss(Hit(target, damage) / rage);
                break;
            case BossEffect.StopRegen:
                HitAll(damage);
                noRegen = m.turns;
                break;
            case BossEffect.Mimic:
                bool copiesHit = played >= 0 && playedKind == MoveKind.Damage;
                Hit(target, copiesHit ? Math.Max(damage, playedPower) : damage);
                if (played < 0 || copiesHit || playedKind == MoveKind.Hex) break;
                if (playedKind == MoveKind.Heal) HealBoss(playedPower);
                else CopiedShield = playedPower;
                break;
            case BossEffect.Twin:
                TwinHp = m.amount;
                twinDamage = damage;
                Notes.Add("Camdan bir kopya çıktı");
                break;
            case BossEffect.Prison:
                if (Pull < 0 && played >= 0 && Cards[played].Alive) target = played;
                Hit(target, damage);
                if (Block(target, m.turns)) Notes.Add("Kart aynaya hapsoldu");
                break;
            case BossEffect.Curse:
                foreach (int i in m.hitsAll ? Alive() : new[] { target })
                {
                    Hit(i, damage);
                    if (Cards[i].Alive) Cards[i].Marks = Math.Min(Boss.maxMarks, Cards[i].Marks + m.amount);
                }
                break;
            case BossEffect.BurstMarks:
                foreach (int i in Alive())
                {
                    Hit(i, damage * Cards[i].Marks);
                    Cards[i].Marks = 0;
                }
                break;
            case BossEffect.ClockSpear:
                Hit(target, damage + m.amount * (Boss.clockHours - HoursLeft));
                break;
            case BossEffect.ClockForward:
                Hit(target, damage);
                HoursLeft -= m.amount;
                break;
            case BossEffect.Hourglass:
                Hit(target, damage);
                if (!card.Alive || card.Hourglass > 0) break;
                card.Hourglass = m.turns + 1;
                card.HourglassDamage = m.amount;
                break;
            case BossEffect.Rake:
                if (Pull < 0) target = Alive().OrderBy(i => Cards[i].Hp).First();
                Hit(target, damage);
                if (!Cards[target].Alive) HealBoss(m.amount);
                break;
            case BossEffect.Restock:
                HealBoss(Round(m.amount * scale));
                break;
            default:
                if (m.hitsAll) HitAll(damage);
                else Hit(target, damage);
                break;
        }
    }

    // Meteors and poison come after the player's move and before the boss's.
    void LandLateDamage()
    {
        foreach (var meteor in meteors.Where(x => x.turn <= Turn)) Notes.Add($"Meteor düştü, {Strike(meteor.power, meteor.card)} hasar");
        meteors.RemoveAll(x => x.turn <= Turn);
        if (Won || PoisonTurns == 0) return;
        PoisonTurns--;
        Notes.Add($"Zehir {Strike(PoisonDamage, poisoner)} vurdu");
    }

    bool BetWon => playedRoll >= BossRoll;

    void SettleBets()
    {
        if (!Boss.openBet) return;
        foreach (var c in Cards.Where(c => c.Pawned > 0))
        {
            if (!BetWon) HealBoss(c.Pawned);
            else if (c.Alive) c.Hp = Math.Min(c.Data.maxHp, c.Hp + c.Pawned);
            Notes.Add(!BetWon ? "Rehin Kumarbaz'da kaldı" : c.Alive ? "Rehin geri döndü" : "Rehin yandı");
            c.Pawned = 0;
        }
        if (bigBet == null) return;
        Notes.Add(BetWon ? "Büyük bahsi kazandın" : "Büyük bahsi kaybettin");
        if (BetWon) HurtBoss(bigBet.amount);
        else HitAll(bigBet.damage);
        bigBet = null;
    }

    void BreakHourglasses()
    {
        foreach (int i in Alive())
        {
            var c = Cards[i];
            if (c.Hourglass == 0 || --c.Hourglass > 0) continue;
            Hit(i, c.HourglassDamage);
            Notes.Add("Kum saati doldu");
        }
    }

    void EndTurn()
    {
        if (!Won && Boss.regen > 0 && noRegen == 0 && damageTaken < Boss.regenStopDamage) HealBoss(Boss.regen);
        if (noRegen > 0) noRegen--;
        if (Boss.clockHours > 0) HoursLeft = Math.Min(Boss.clockHours, HoursLeft - (damageTaken >= Boss.rewindDamage ? 0 : 1));
        if (duelTurns > 0) duelTurns--;
        if (OpenTurns > 0 && --OpenTurns == 0 && ShieldHp == 0) ShieldHp = Boss.shieldHp;
        foreach (var c in Cards)
        {
            c.Shield = 0;
            c.Thorns = false;
            if (c.Blocked > 0) c.Blocked--;
            for (int m = 0; m < c.Wait.Length; m++) if (c.Wait[m] > 0) c.Wait[m]--;
        }
        weakened = 0;
        pull = nextPull;
        nextPull = -1;
        Turn++;
        if (Over) return;
        // The player must always have a move: free every card when the last free one is gone.
        if (!Alive().Any(CanAct)) foreach (var c in Cards) c.Blocked = 0;
        if (!Alive().Any(CanAct)) foreach (var c in Cards) Array.Clear(c.Wait, 0, c.Wait.Length);
        StartTurn();
    }

    void StartTurn()
    {
        damageTaken = 0;
        played = -1;
        if (Boss.openBet) BossRoll = RollDie();
        int pick = rng.Next(Boss.moves.Sum(m => m.weight));
        Intent = Boss.moves.First(m => (pick -= m.weight) < 0);
        IntentTarget = Intent.hitsAll ? -1 : RandomAlive();
    }

    int Dueled(int card, int power) => DuelCard >= 0 && DuelCard != card ? Round(power * .5f) : power;

    /// <summary>Damage from the player's side: twin, tower shield and copied shield take it before the boss. A card may heal by it.</summary>
    int Strike(int power, int by)
    {
        if (OpenTurns > 0) power = Round(power * (1 + Boss.openBonus));
        int left = power;
        int twin = Math.Min(TwinHp, left);
        TwinHp -= twin;
        left -= twin;
        int copied = Math.Min(CopiedShield, left);
        CopiedShield -= copied;
        left -= copied;
        if (OpenTurns == 0 && ShieldHp > 0)
        {
            int tower = Math.Min(ShieldHp, left);
            ShieldHp -= tower;
            left -= tower;
            if (ShieldHp == 0) OpenTurns = Boss.shieldBrokenTurns + 1; // +1: this turn's own tick
        }
        HurtBoss(left);
        var c = Cards[by];
        if (c.Alive) c.Hp = Math.Min(c.Data.maxHp, c.Hp + Round(power * c.Data.lifesteal / 100f));
        return power;
    }

    void HurtBoss(int damage)
    {
        damage = Math.Min(BossHp, damage);
        BossHp -= damage;
        damageTaken += damage;
        if (Boss.rageFactor > 0 && BossHp * 2 <= Boss.maxHp) Raging = true;
    }

    // A boss killed by thorns in its own turn stays dead.
    void HealBoss(int amount)
    {
        if (!Won) BossHp = Math.Min(Boss.maxHp, BossHp + amount);
    }

    // Healing also lifts one curse mark.
    static void Restore(Fighter c, int amount)
    {
        c.Hp = Math.Min(c.Data.maxHp, c.Hp + amount);
        c.Marks = Math.Max(0, c.Marks - 1);
    }

    // Returns the HP lost. The card keeps at least the given HP.
    int Hit(int i, int damage, int keep = 0)
    {
        var c = Cards[i];
        damage = Math.Max(0, damage - weakened);
        int blocked = Math.Min(c.Shield, damage);
        c.Shield -= blocked;
        int loss = Math.Min(c.Hp - keep, damage - blocked);
        if (perks.SecondChance && c.Alive && loss >= c.Hp)
        {
            perks.SecondChance = false;
            loss = c.Hp - 1;
            Notes.Add($"İkinci Şans: {c.Data.title} 1 canla ayakta");
        }
        c.Hp -= loss;
        lost[i] += loss;
        if (c.Thorns && blocked > 0 && !Won) Notes.Add($"Dikenler {Strike(blocked, i)} vurdu");
        return loss;
    }

    void HitAll(int damage)
    {
        foreach (int i in Alive()) Hit(i, damage);
    }

    // The last card the player could use next turn is never blocked.
    bool Block(int i, int turns)
    {
        if (!Cards[i].Alive || !Alive().Any(x => x != i && Cards[x].Blocked <= 1)) return false;
        Cards[i].Blocked = turns + 1; // +1: this turn's own tick
        return true;
    }

    internal static int Round(float value) => (int)Math.Floor(value + .5f);

    bool AnyAlive() => Cards.Any(c => c.Alive);

    int[] Alive() => Enumerable.Range(0, Cards.Length).Where(i => Cards[i].Alive).ToArray();

    int RandomAlive()
    {
        var alive = Alive();
        return alive[rng.Next(alive.Length)];
    }
}
