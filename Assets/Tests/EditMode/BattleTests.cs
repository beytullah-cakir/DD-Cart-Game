using System;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

public class BattleTests
{
    static CardData Card(int hp, params MoveData[] moves)
    {
        var c = ScriptableObject.CreateInstance<CardData>();
        c.maxHp = hp;
        c.diceCurve = new[] { .5f, 1f, 2f };
        c.moves = moves;
        return c;
    }

    static MoveData Move(MoveKind kind, int power, int cooldown = 0) =>
        new MoveData { title = kind.ToString(), kind = kind, power = power, cooldown = cooldown };

    static Battle NewBattle(int bossDamage, bool hitsAll)
    {
        var boss = ScriptableObject.CreateInstance<BossData>();
        boss.maxHp = 100;
        boss.moves = new[] { new BossMove { title = "hit", damage = bossDamage, hitsAll = hitsAll } };
        var card = Card(30, Move(MoveKind.Damage, 10, 2), Move(MoveKind.Shield, 10), Move(MoveKind.Heal, 10), Move(MoveKind.ShieldAll, 10));
        return new Battle(new[] { card, card }, boss, new System.Random(1));
    }

    [Test]
    public void Multiplier_FollowsCurveFromLowestToHighestRoll()
    {
        var c = Card(1, Move(MoveKind.Damage, 10));
        Assert.AreEqual(.5f, c.Multiplier(1), 1e-4f);
        Assert.AreEqual(2f, c.Multiplier(20), 1e-4f);
        Assert.AreEqual(20, c.Power(0, 20));
        for (int r = 2; r <= 20; r++) Assert.Greater(c.Multiplier(r), c.Multiplier(r - 1));
    }

    [Test]
    public void Damage_LowersBossAndStartsCooldown()
    {
        var b = NewBattle(0, true);
        b.Play(0, 0, 0, 20);
        Assert.AreEqual(80, b.BossHp);
        b.BossTurn(); Assert.IsFalse(b.CanPlay(0, 0));
        b.BossTurn(); Assert.IsFalse(b.CanPlay(0, 0));
        b.BossTurn(); Assert.IsTrue(b.CanPlay(0, 0));
    }

    [Test]
    public void Shield_AbsorbsDamageThenExpires()
    {
        var b = NewBattle(25, true);
        b.Play(1, 1, 0, 20);
        CollectionAssert.AreEqual(new[] { 5, 25 }, b.BossTurn());
        Assert.AreEqual(0, b.Cards[0].Shield);
    }

    [Test]
    public void Heal_StopsAtMaxHp()
    {
        var b = NewBattle(5, true);
        b.BossTurn();
        b.Play(1, 2, 0, 20);
        Assert.AreEqual(30, b.Cards[0].Hp);
        Assert.AreEqual(25, b.Cards[1].Hp);
    }

    [Test]
    public void SingleTargetIntent_HitsOnlyTheShownCard()
    {
        var b = NewBattle(7, false);
        int target = b.IntentTarget;
        var lost = b.BossTurn();
        Assert.AreEqual(7, lost[target]);
        Assert.AreEqual(0, lost[1 - target]);
    }

    [Test]
    public void AllCardsDown_LosesTheRun()
    {
        var b = NewBattle(99, true);
        b.BossTurn();
        Assert.IsTrue(b.Lost && b.Over && !b.Won);
    }

    [Test]
    public void D20_OppositeFacesSumTo21AndEveryNumberCanFaceThePlayer()
    {
        for (int n = 1; n <= 20; n++)
        {
            Assert.AreEqual(-1f, Vector3.Dot(D20.Normal(n), D20.Normal(21 - n)), 1e-3f);
            Assert.AreEqual(-1f, (D20.Facing(n) * D20.Normal(n)).z, 1e-3f);
        }
    }

    // --- Boss rules. Cards deal 10 x (0.5 to 2): roll 1 is 5, roll 20 is 20.

    static readonly string[] Bosses = { "StoneGolem", "ShieldKnight", "Gambler", "RegeneratingBeast", "Mirror", "CurseBringer", "Clockmaker", "HouseMaster" };

    static Battle BossBattle(BossMove move, Action<BossData> rule = null, int cardCount = 2, int cardHp = 100)
    {
        var boss = ScriptableObject.CreateInstance<BossData>();
        boss.maxHp = 100;
        boss.moves = new[] { move };
        rule?.Invoke(boss);
        var card = Card(cardHp, Move(MoveKind.Damage, 10), Move(MoveKind.Shield, 10), Move(MoveKind.Heal, 10));
        return new Battle(Enumerable.Repeat(card, cardCount).ToArray(), boss, new System.Random(1));
    }

    static BossMove Boss(BossEffect effect, int damage = 0, int amount = 0, int turns = 0) =>
        new BossMove { title = effect.ToString(), effect = effect, damage = damage, amount = amount, turns = turns };

    [Test]
    public void Stun_BlocksTheCardForOneTurnUnlessFullyShielded()
    {
        var b = BossBattle(Boss(BossEffect.Stun, 8, turns: 1));
        int t = b.IntentTarget;
        b.BossTurn();
        Assert.IsFalse(b.CanAct(t));
        Assert.IsTrue(b.CanAct(1 - t));

        b = BossBattle(Boss(BossEffect.Stun, 8, turns: 1));
        t = b.IntentTarget;
        b.Play(0, 1, t, 20);
        b.BossTurn();
        Assert.IsTrue(b.CanAct(t));
    }

    [Test]
    public void Stun_NeverBlocksTheLastCard()
    {
        var b = BossBattle(Boss(BossEffect.Stun, 8, turns: 1), cardCount: 1);
        b.BossTurn();
        Assert.IsTrue(b.CanAct(0));
    }

    [Test]
    public void TowerShield_AbsorbsThenLeavesBossOpenForTwoTurns()
    {
        var b = BossBattle(Boss(BossEffect.Hit), d => { d.shieldHp = 30; d.shieldBrokenTurns = 2; d.openBonus = .5f; });
        b.Play(0, 0, 0, 20); b.BossTurn();
        Assert.AreEqual(100, b.BossHp);
        Assert.AreEqual(10, b.ShieldHp);
        b.Play(0, 0, 0, 20); b.BossTurn(); // breaks, 10 goes through
        Assert.AreEqual(90, b.BossHp);
        b.Play(0, 0, 0, 20); b.BossTurn();
        b.Play(0, 0, 0, 20); b.BossTurn();
        Assert.AreEqual(30, b.BossHp);
        Assert.AreEqual(30, b.ShieldHp);
        b.Play(0, 0, 0, 20);
        Assert.AreEqual(30, b.BossHp);
    }

    [Test]
    public void Duel_HalvesTheOtherCardsForOneTurn()
    {
        var b = BossBattle(Boss(BossEffect.Duel, 1, turns: 1));
        int t = b.IntentTarget;
        b.BossTurn();
        Assert.AreEqual(10, b.Play(1 - t, 0, 0, 20));
        Assert.AreEqual(20, b.Play(t, 0, 0, 20));
    }

    [Test]
    public void Disarm_LocksTheLastMoveForTwoTurns()
    {
        var b = BossBattle(Boss(BossEffect.Disarm, 1, turns: 2));
        int t = b.IntentTarget;
        b.Play(t, 0, 0, 20);
        b.BossTurn();
        Assert.IsFalse(b.CanPlay(t, 0));
        Assert.IsTrue(b.CanPlay(t, 1));
        Assert.AreEqual(2, b.Cards[t].Wait[0]);
    }

    [Test]
    public void Bet_ComparesThePlayersRollWithTheVisibleBossRoll()
    {
        var b = BossBattle(Boss(BossEffect.Bet, 30, 10), d => d.openBet = true);
        Assert.That(b.BossRoll, Is.InRange(1, 20));
        b.Play(0, 1, 1 - b.IntentTarget, b.BossRoll);
        Assert.AreEqual(10, b.BossTurn().Sum());
        while (b.BossRoll == 1) { b.Play(0, 0, 0, 1); b.BossTurn(); }
        b.Play(0, 1, 1 - b.IntentTarget, b.BossRoll - 1);
        Assert.AreEqual(30, b.BossTurn().Sum());
    }

    [Test]
    public void Pawn_KeepsOneHpAndComesBackWhenTheNextBetIsWon()
    {
        var b = BossBattle(Boss(BossEffect.Pawn, 14), d => d.openBet = true, 1, 10);
        b.BossTurn();
        Assert.AreEqual(1, b.Cards[0].Hp);
        b.Play(0, 1, 0, 20); // wins any bet, and its shield stops the second pawn
        b.BossTurn();
        Assert.AreEqual(10, b.Cards[0].Hp);
    }

    [Test]
    public void DoubleOrNothing_SettlesNextTurnAndNeverRepeats()
    {
        var b = BossBattle(Boss(BossEffect.Bet), d => { d.openBet = true; d.moves = new[] { Boss(BossEffect.Bet), Boss(BossEffect.DoubleOrNothing, 14, 20) }; d.moves[0].weight = 0; });
        b.Play(0, 1, 0, 20);
        Assert.AreEqual(0, b.BossTurn().Sum());
        Assert.IsTrue(b.BigBet);
        b.Play(0, 1, 0, 20);
        b.BossTurn();
        Assert.AreEqual(80, b.BossHp);
        Assert.AreEqual(BossEffect.Bet, b.LastMove.effect);
        Assert.IsFalse(b.BigBet);
    }

    [Test]
    public void OpenWound_HealsUnlessHurtEnoughAndMoltsOnce()
    {
        var b = BossBattle(Boss(BossEffect.Hit), d => { d.regen = 8; d.regenStopDamage = 15; d.moltHeal = 25; });
        b.Play(0, 0, 0, 20); b.BossTurn();
        Assert.AreEqual(80, b.BossHp);
        b.Play(0, 0, 0, 1); b.BossTurn();
        Assert.AreEqual(83, b.BossHp);
        b.Play(0, 0, 0, 20); b.BossTurn();
        b.Play(0, 0, 0, 20); b.BossTurn(); // 43, molts to 68
        Assert.AreEqual(68, b.BossHp);
        b.Play(0, 0, 0, 20); b.BossTurn();
        Assert.AreEqual(48, b.BossHp);
    }

    [Test]
    public void Drain_HealsTheBossByTheHpLost()
    {
        var b = BossBattle(Boss(BossEffect.Drain, 20));
        b.Play(0, 0, 0, 20);
        b.Play(0, 0, 0, 20);
        b.Play(0, 1, b.IntentTarget, 1); // 5 shield
        b.BossTurn();
        Assert.AreEqual(75, b.BossHp);
    }

    [Test]
    public void Mimic_CopiesAnAttackOrTakesTheShield()
    {
        var b = BossBattle(Boss(BossEffect.Mimic, 16));
        b.Play(0, 0, 0, 20);
        Assert.AreEqual(20, b.BossTurn().Sum());
        b.Play(0, 1, 1 - b.IntentTarget, 20);
        Assert.AreEqual(16, b.BossTurn().Sum());
        Assert.AreEqual(20, b.CopiedShield);
        b.Play(0, 0, 0, 20);
        Assert.AreEqual(80, b.BossHp);
    }

    [Test]
    public void Twin_HitsEveryTurnAndTakesAttacksFirst()
    {
        var b = BossBattle(Boss(BossEffect.Hit), d => { d.moves = new[] { Boss(BossEffect.Hit), Boss(BossEffect.Twin, 14, 25) }; d.moves[0].weight = 0; });
        Assert.AreEqual(14, b.BossTurn().Sum());
        b.Play(0, 0, 0, 20);
        Assert.AreEqual(100, b.BossHp);
        Assert.AreEqual(5, b.TwinHp);
        Assert.AreEqual(14, b.BossTurn().Sum());
        b.Play(0, 0, 0, 20);
        Assert.AreEqual(85, b.BossHp);
        Assert.AreEqual(0, b.TwinHp);
    }

    [Test]
    public void Prison_HoldsThePlayedCardForTwoTurns()
    {
        var b = BossBattle(Boss(BossEffect.Prison, 26, turns: 2));
        b.Play(1, 0, 0, 1);
        Assert.AreEqual(26, b.BossTurn()[1]);
        Assert.IsFalse(b.CanAct(1));
        b.Play(0, 0, 0, 1);
        b.BossTurn(); // the last free card is only hit
        Assert.IsTrue(b.CanAct(0));
        Assert.IsFalse(b.CanAct(1));
        b.Play(0, 0, 0, 1);
        b.BossTurn();
        Assert.IsTrue(b.CanAct(1));
    }

    [Test]
    public void BlockedCards_AreFreedWhenTheOnlyFreeCardDies()
    {
        var b = BossBattle(Boss(BossEffect.Prison, 26, turns: 9));
        b.Play(1, 0, 0, 1);
        b.BossTurn();
        b.Cards[0].Hp = 1;
        b.Play(0, 0, 0, 1);
        b.BossTurn();
        Assert.IsFalse(b.Cards[0].Alive);
        Assert.IsTrue(b.CanAct(1));
    }

    [Test]
    public void CurseMarks_LowerTheRollClearOnHighRollsAndBurst()
    {
        void Marks(BossData d) { d.markPenalty = 3; d.maxMarks = 3; d.cleanseRoll = 15; }
        var b = BossBattle(Boss(BossEffect.Curse, 0, 1), Marks, 1);
        for (int i = 0; i < 4; i++) b.BossTurn();
        Assert.AreEqual(3, b.Cards[0].Marks);
        Assert.AreEqual(5, b.Counted(0, 14));
        Assert.AreEqual(1, b.Counted(0, 4));
        b.Play(0, 2, 0, 1);
        Assert.AreEqual(2, b.Cards[0].Marks);
        b.Play(0, 0, 0, 15);
        Assert.AreEqual(0, b.Cards[0].Marks);

        b = BossBattle(Boss(BossEffect.Hit), d => { Marks(d); d.moves = new[] { Boss(BossEffect.Curse, 0, 1), Boss(BossEffect.BurstMarks, 10) }; d.moves[0].weight = 0; }, 1);
        b.BossTurn(); b.BossTurn(); // under 2 marks the burst becomes a curse
        Assert.AreEqual(2, b.Cards[0].Marks);
        Assert.AreEqual(20, b.BossTurn().Sum());
        Assert.AreEqual(0, b.Cards[0].Marks);
    }

    [Test]
    public void Midnight_LosesTheRunAndBigDamageHoldsTheClock()
    {
        var b = BossBattle(Boss(BossEffect.ClockSpear, 1, 2), d => { d.clockHours = 3; d.rewindDamage = 20; });
        Assert.AreEqual(1, b.BossTurn().Sum());
        Assert.AreEqual(2, b.HoursLeft);
        b.Play(0, 0, 0, 20);
        Assert.AreEqual(3, b.BossTurn().Sum());
        Assert.AreEqual(2, b.HoursLeft);
        b.BossTurn();
        Assert.IsFalse(b.Over);
        b.BossTurn();
        Assert.IsTrue(b.Lost);
    }

    [Test]
    public void ClockForward_NeverBringsMidnight()
    {
        var b = BossBattle(Boss(BossEffect.Hit), d => { d.clockHours = 4; d.rewindDamage = 20; d.moves = new[] { Boss(BossEffect.Hit), Boss(BossEffect.ClockForward, 0, 1) }; d.moves[0].weight = 0; });
        b.BossTurn();
        Assert.AreEqual(2, b.HoursLeft);
        b.BossTurn();
        Assert.AreEqual(1, b.HoursLeft);
        Assert.AreEqual(BossEffect.Hit, b.LastMove.effect);
    }

    [Test]
    public void Hourglass_BreaksAfterTwoTurnsUnlessTheCardIsPlayed()
    {
        var b = BossBattle(Boss(BossEffect.Hourglass, 10, 30, 2), cardCount: 1);
        Assert.AreEqual(10, b.BossTurn().Sum());
        Assert.AreEqual(2, b.Cards[0].Hourglass);
        Assert.AreEqual(10, b.BossTurn().Sum());
        Assert.AreEqual(40, b.BossTurn().Sum());
        b.BossTurn();
        b.Play(0, 0, 0, 1);
        Assert.AreEqual(0, b.Cards[0].Hourglass);
    }

    [Test]
    public void House_RollsForPowerAndHitsTwiceAsHardFromHalfHp()
    {
        var b = BossBattle(Boss(BossEffect.Rake, 10, 20), d => { d.dieMin = d.dieMax = 1; d.rageFactor = 2; });
        b.Cards[1].Hp = 50;
        Assert.AreEqual(10, b.BossTurn()[1]);
        Assert.That(b.BossRoll, Is.InRange(1, 20));
        b.Play(0, 0, 0, 20); b.Play(0, 0, 0, 20); b.Play(0, 0, 0, 20);
        Assert.IsTrue(b.Raging);
        Assert.AreEqual(20, b.BossTurn()[1]);
        Assert.AreEqual(20, b.BossTurn()[1]); // dies, boss heals 20
        Assert.AreEqual(60, b.BossHp);
        Assert.IsTrue(b.Raging);
    }

    [Test]
    public void Restock_StopsAfterItsUsesAndNeverRepeats()
    {
        var b = BossBattle(Boss(BossEffect.Hit), d => { d.moves = new[] { Boss(BossEffect.Hit), Boss(BossEffect.Restock, 0, 20) }; d.moves[0].weight = 0; d.moves[1].maxUses = 2; });
        var used = Enumerable.Range(0, 6).Select(_ => { b.BossTurn(); return b.LastMove.effect == BossEffect.Restock; }).ToArray();
        CollectionAssert.AreEqual(new[] { true, false, true, false, false, false }, used);
    }

    // Every real boss, random play: always ends, HP stays in range, the player can always move.
    [Test]
    public void RealBosses_RandomPlayNeverGetsStuck([ValueSource(nameof(Bosses))] string name)
    {
        var cards = new[] { "Guardian", "Trickster", "Healer" }.Select(n => AssetDatabase.LoadAssetAtPath<CardData>($"Assets/Data/{n}.asset")).ToArray();
        var boss = AssetDatabase.LoadAssetAtPath<BossData>($"Assets/Data/{name}.asset");
        Assert.IsNotNull(boss.art);
        for (int seed = 0; seed < 300; seed++)
        {
            var rng = new System.Random(seed);
            var b = new Battle(cards, boss, rng);
            while (!b.Over)
            {
                Assert.Less(b.Turn, 500);
                var all = Enumerable.Range(0, 9).Where(i => b.CanPlay(i / 3, i % 3)).ToArray();
                Assert.IsNotEmpty(all);
                int pick = all[rng.Next(all.Length)];
                var alive = Enumerable.Range(0, 3).Where(i => b.Cards[i].Alive).ToArray();
                b.Play(pick / 3, pick % 3, alive[rng.Next(alive.Length)], b.Roll());
                if (!b.Over) b.BossTurn();
                Assert.That(b.BossHp, Is.InRange(0, boss.maxHp));
                foreach (var c in b.Cards) Assert.That(c.Hp, Is.InRange(0, c.Data.maxHp));
            }
        }
    }

    // Balance guard on the real card and boss assets: choices must beat pure attacking and luck.
    [Test]
    public void Balance_LookAheadPlayerBeatsSimpleStyles()
    {
        float smart = WinRate((b, m) => true, true), attack = WinRate((b, m) => m.kind == MoveKind.Damage, true), random = WinRate((b, m) => true, false);
        TestContext.WriteLine($"look-ahead {smart:P0}, attack only {attack:P0}, random {random:P0}");
        Assert.That(smart, Is.InRange(.45f, .8f));
        Assert.Greater(smart, attack + .1f);
        Assert.Less(random, .1f);
    }

    // Numbers only: shows how hard each boss is for today's three cards at full HP.
    [Test]
    public void Balance_ReportWinRatePerBoss()
    {
        foreach (var name in Bosses)
            TestContext.WriteLine($"{name}: look-ahead {WinRate((b, m) => true, true, name, 200):P0}, attack only {WinRate((b, m) => m.kind == MoveKind.Damage, true, name, 200):P0}");
    }

    static float WinRate(Func<Battle, MoveData, bool> allowed, bool think, string bossName = "StoneGolem", int runs = 600)
    {
        var cards = new[] { "Guardian", "Trickster", "Healer" }.Select(n => AssetDatabase.LoadAssetAtPath<CardData>($"Assets/Data/{n}.asset")).ToArray();
        var boss = AssetDatabase.LoadAssetAtPath<BossData>($"Assets/Data/{bossName}.asset");
        int wins = 0;
        for (int seed = 0; seed < runs; seed++)
        {
            var rng = new System.Random(seed);
            var b = new Battle(cards, boss, rng);
            while (!b.Over && b.Turn < 200)
            {
                var all = (from c in Enumerable.Range(0, 3)
                           from m in Enumerable.Range(0, 3)
                           where b.CanPlay(c, m)
                           from t in Enumerable.Range(0, cards[c].moves[m].NeedsTarget ? 3 : 1)
                           where !cards[c].moves[m].NeedsTarget || b.Cards[t].Alive
                           select (c, m, t)).ToList();
                var options = all.Where(o => allowed(b, cards[o.c].moves[o.m])).DefaultIfEmpty(all[0]).ToList();
                var (card, move, target) = think
                    ? options.OrderByDescending(o => Enumerable.Range(1, 20).Average(r => Score(b, o.c, o.m, o.t, r))).First()
                    : options[rng.Next(options.Count)];
                b.Play(card, move, target, b.Roll());
                if (!b.Over) b.BossTurn();
            }
            if (b.Won) wins++;
        }
        return (float)wins / runs;
    }

    // The player cannot see the intent, so damage is weighed over every attack and target.
    static double Score(Battle b, int card, int move, int target, int roll)
    {
        var data = b.Cards[card].Data.moves[move];
        int p = b.Cards[card].Data.Power(move, roll);
        int bossHp = b.BossHp - (data.kind == MoveKind.Damage ? p : 0);
        if (bossHp <= 0) return 1000;
        double score = -bossHp - (data.cooldown > 0 ? 3 : 0);
        for (int i = 0; i < b.Cards.Length; i++)
        {
            var c = b.Cards[i];
            if (!c.Alive) continue;
            int hp = c.Hp + (data.kind == MoveKind.Heal && target == i ? Math.Min(p, c.Data.maxHp - c.Hp) : 0);
            int shield = data.kind == MoveKind.ShieldAll || data.kind == MoveKind.Shield && target == i ? p : 0;
            int alive = b.Cards.Count(x => x.Alive);
            double total = b.Boss.moves.Sum(x => x.weight);
            foreach (var attack in b.Boss.moves)
            {
                double hitChance = attack.hitsAll ? 1 : 1.0 / alive;
                int after = hp - Math.Max(0, attack.damage - shield);
                score += attack.weight / total * (hitChance * (after > 0 ? after + 15 : 0) + (1 - hitChance) * (hp + 15));
            }
        }
        return score;
    }
}
