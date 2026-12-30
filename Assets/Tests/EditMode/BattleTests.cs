using System;
using System.Collections.Generic;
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
    public void Describe_ShowsTheHouseDieRangeAndTheRage()
    {
        var boss = AssetDatabase.LoadAssetAtPath<BossData>("Assets/Data/HouseMaster.asset");
        StringAssert.Contains(" 11-21 hasar", boss.Describe(boss.moves[0], false));
        StringAssert.Contains(" 22-42 hasar", boss.Describe(boss.moves[0], true));
    }

    [Test]
    public void Describe_CoversEveryEffect([Values] BossEffect effect)
    {
        var boss = ScriptableObject.CreateInstance<BossData>();
        boss.champions = new BossMove[0];
        Assert.IsNotEmpty(boss.Describe(Boss(effect), false));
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
        b.Play(0, 0, 0, 20); b.Play(0, 0, 0, 20); b.Play(0, 0, 0, 20); // room for both heals
        var used = Enumerable.Range(0, 6).Select(_ => { b.BossTurn(); return b.LastMove.effect == BossEffect.Restock; }).ToArray();
        CollectionAssert.AreEqual(new[] { true, false, true, false, false, false }, used);
    }

    [Test]
    public void Restock_WaitsUntilTheBossIsHurt()
    {
        var b = BossBattle(Boss(BossEffect.Hit), d => { d.moves = new[] { Boss(BossEffect.Hit), Boss(BossEffect.Restock, 0, 20) }; d.moves[0].weight = 0; });
        b.BossTurn();
        Assert.AreEqual(BossEffect.Hit, b.LastMove.effect);
        b.Play(0, 0, 0, 1);
        b.BossTurn();
        Assert.AreEqual(BossEffect.Restock, b.LastMove.effect);
        Assert.AreEqual(100, b.BossHp);
    }

    // --- Card powers. Same dice: roll 1 is half of the base, roll 20 is double.

    static MoveData Power(MoveKind kind, int power, MoveEffect effect, int amount = 0, int turns = 0, int cooldown = 0) =>
        new MoveData { title = effect.ToString(), kind = kind, power = power, effect = effect, amount = amount, turns = turns, cooldown = cooldown };

    // Two cards of 100 HP with the given power, a plain attack of 10 and a plain shield of 10. The boss has 1000 HP.
    static Battle PowerBattle(MoveData power, int bossDamage = 0, bool hitsAll = false, Action<BossData> rule = null)
    {
        var boss = ScriptableObject.CreateInstance<BossData>();
        boss.maxHp = 1000;
        boss.moves = new[] { new BossMove { title = "hit", damage = bossDamage, hitsAll = hitsAll } };
        rule?.Invoke(boss);
        var card = Card(100, power, Move(MoveKind.Damage, 10), Move(MoveKind.Shield, 10));
        return new Battle(new[] { card, card }, boss, new System.Random(1));
    }

    static int Lost(Battle b) => 1000 - b.BossHp;

    [Test]
    public void Thorns_ReturnWhatTheShieldBlocks()
    {
        var b = PowerBattle(Power(MoveKind.Shield, 14, MoveEffect.Thorns), 20, true);
        b.Play(0, 0, 1, 20); // 28 shield on itself, whatever the target says
        CollectionAssert.AreEqual(new[] { 0, 20 }, b.BossTurn());
        Assert.AreEqual(20, Lost(b));
        b.Play(1, 2, 0, 20); // a plain shield returns nothing
        b.BossTurn();
        Assert.AreEqual(20, Lost(b));
    }

    [Test]
    public void Thorns_BossTheyKillStaysDead()
    {
        var b = PowerBattle(Power(MoveKind.Shield, 14, MoveEffect.Thorns), 0, false, d => { d.maxHp = 10; d.regen = 50; d.moves = new[] { Boss(BossEffect.Drain, 40) }; });
        while (!b.Over) { b.Play(0, 0, 0, 20); b.BossTurn(); }
        Assert.IsTrue(b.Won);
        Assert.AreEqual(0, b.BossHp);
    }

    [Test]
    public void LifeArrow_HurtsTheBossAndHealsTheMostWounded()
    {
        var b = PowerBattle(Power(MoveKind.Damage, 7, MoveEffect.LifeArrow, 7));
        b.Cards[0].Hp = 90;
        b.Cards[1].Hp = 50;
        b.Cards[1].Marks = 1;
        b.Play(0, 0, 0, 20);
        Assert.AreEqual(14, Lost(b));
        Assert.AreEqual(90, b.Cards[0].Hp);
        Assert.AreEqual(64, b.Cards[1].Hp);
        Assert.AreEqual(0, b.Cards[1].Marks);
    }

    [Test]
    public void Weaken_LowersTheHitOnEveryCardForOneTurn()
    {
        var b = PowerBattle(Power(MoveKind.Hex, 10, MoveEffect.Weaken, 10), 24, true);
        b.Play(0, 0, 0, 20);
        CollectionAssert.AreEqual(new[] { 4, 4 }, b.BossTurn());
        CollectionAssert.AreEqual(new[] { 24, 24 }, b.BossTurn());
        Assert.AreEqual(0, Lost(b));
    }

    [Test]
    public void HunterMark_RaisesOneAttackOfTheTeam()
    {
        var b = PowerBattle(Power(MoveKind.Damage, 5, MoveEffect.HunterMark, 50));
        Assert.AreEqual(10, b.Play(0, 0, 0, 20));
        b.BossTurn();
        b.Play(1, 2, 0, 20); // a shield does not use it up
        Assert.AreEqual(30, b.Play(1, 1, 0, 20));
        Assert.AreEqual(20, b.Play(1, 1, 0, 20));
    }

    [Test]
    public void DoubleStrike_HitsTwiceFromTheGivenRoll()
    {
        var b = PowerBattle(Power(MoveKind.Damage, 9, MoveEffect.DoubleStrike, 16));
        Assert.AreEqual(b.Cards[0].Data.Power(0, 15), b.Play(0, 0, 0, 15));
        Assert.AreEqual(2 * b.Cards[0].Data.Power(0, 16), b.Play(0, 0, 0, 16));
    }

    [Test]
    public void Taunt_SendsTheNextTurnsHitToTheChosenCard()
    {
        for (int target = 0; target < 2; target++)
        {
            var b = PowerBattle(Power(MoveKind.Damage, 6, MoveEffect.Taunt), 5);
            Assert.IsTrue(b.Cards[0].Data.moves[0].NeedsTarget);
            b.Play(0, 0, target, 1);
            Assert.AreEqual(-1, b.Pull);
            b.BossTurn();
            Assert.AreEqual(target, b.Pull);
            Assert.AreEqual(5, b.BossTurn()[target]);
            Assert.AreEqual(-1, b.Pull);
        }
    }

    [Test]
    public void Taunt_EndsWhenTheChosenCardDies()
    {
        var b = PowerBattle(Power(MoveKind.Damage, 6, MoveEffect.Taunt), 5);
        b.Play(0, 0, 1, 1);
        b.BossTurn();
        b.Cards[1].Hp = 0;
        Assert.AreEqual(-1, b.Pull);
        Assert.AreEqual(5, b.BossTurn()[0]);
    }

    [Test]
    public void Challenge_DrawsThisTurnsHitEvenOverATaunt()
    {
        var b = PowerBattle(Power(MoveKind.Damage, 6, MoveEffect.Taunt), 5);
        b.Cards[1].Data.moves[1] = Power(MoveKind.Damage, 9, MoveEffect.Challenge); // both cards share the data
        b.Play(0, 0, 0, 1);
        b.BossTurn();
        b.Play(1, 1, 0, 1);
        Assert.AreEqual(5, b.BossTurn()[1]);
        b = PowerBattle(Power(MoveKind.Damage, 9, MoveEffect.Challenge), 5, true);
        b.Play(1, 0, 0, 1);
        CollectionAssert.AreEqual(new[] { 5, 5 }, b.BossTurn());
    }

    [Test]
    public void Pull_AlsoMovesRakeAndPrison()
    {
        var b = PowerBattle(Power(MoveKind.Damage, 9, MoveEffect.Challenge), 0, false, d => d.moves = new[] { Boss(BossEffect.Rake, 10) });
        b.Cards[1].Hp = 5;
        b.Play(0, 0, 0, 1);
        Assert.AreEqual(10, b.BossTurn()[0]);

        b = PowerBattle(Power(MoveKind.Damage, 6, MoveEffect.Taunt), 0, false, d => d.moves = new[] { Boss(BossEffect.Prison, 10, turns: 1) });
        b.Play(0, 0, 1, 1); // the first prison takes the played card
        Assert.AreEqual(10, b.BossTurn()[0]);
        b.Play(1, 1, 0, 1);
        b.BossTurn();
        b.Play(0, 0, 1, 1);
        b.BossTurn();
        b.Play(1, 1, 0, 1);
        Assert.AreEqual(10, b.BossTurn()[1]);
    }

    [Test]
    public void Focus_DoublesTheCardsOwnNextAttackAndDoesNotStack()
    {
        var b = PowerBattle(Power(MoveKind.Shield, 6, MoveEffect.Focus, 2));
        b.Play(0, 0, 1, 20);
        Assert.AreEqual(12, b.Cards[0].Shield);
        b.Play(0, 0, 1, 20);
        Assert.AreEqual(20, b.Play(1, 1, 0, 20));
        Assert.AreEqual(40, b.Play(0, 1, 0, 20));
        Assert.AreEqual(20, b.Play(0, 1, 0, 20));
    }

    [Test]
    public void Focus_MultipliesWithTheHunterMark()
    {
        var b = PowerBattle(Power(MoveKind.Shield, 6, MoveEffect.Focus, 2));
        b.Cards[0].Data.moves[2] = Power(MoveKind.Damage, 5, MoveEffect.HunterMark, 50);
        b.Play(1, 2, 0, 1);
        b.Play(0, 0, 0, 1);
        Assert.AreEqual(60, b.Play(0, 1, 0, 20));
    }

    [Test]
    public void Meteor_LandsTwoTurnsLaterWithTheBonusOfTheCastEvenIfTheMageDied()
    {
        var b = PowerBattle(Power(MoveKind.Damage, 24, MoveEffect.Meteor, 0, 2));
        b.Cards[0].Data.moves[2] = Power(MoveKind.Damage, 0, MoveEffect.HunterMark, 50);
        b.Play(1, 2, 0, 1);
        Assert.AreEqual(72, b.Play(0, 0, 0, 20));
        Assert.AreEqual(0, b.HuntBonus);
        b.BossTurn();
        b.BossTurn();
        Assert.AreEqual(0, Lost(b));
        b.Cards[0].Hp = 0;
        b.BossTurn();
        Assert.AreEqual(72, Lost(b));
        Assert.AreEqual(-1, b.MeteorIn);
    }

    [Test]
    public void Poison_HitsThreeTimesDoesNotStackAndLeavesTheHunterMark()
    {
        var b = PowerBattle(Power(MoveKind.Hex, 5, MoveEffect.Poison, 0, 3));
        b.Cards[0].Data.moves[2] = Power(MoveKind.Damage, 0, MoveEffect.HunterMark, 50);
        b.Play(1, 2, 0, 1);
        b.Play(0, 0, 0, 20);
        Assert.AreEqual(50, b.HuntBonus);
        b.BossTurn();
        Assert.AreEqual(10, Lost(b));
        b.Play(0, 0, 0, 20);
        for (int i = 0; i < 5; i++) b.BossTurn();
        Assert.AreEqual(40, Lost(b));
    }

    [Test]
    public void Poison_IsWashedOffByTheMoltAndCountsAgainstRegeneration()
    {
        var b = PowerBattle(Power(MoveKind.Hex, 5, MoveEffect.Poison, 0, 3), 0, false, d => { d.maxHp = 100; d.regen = 8; d.regenStopDamage = 10; });
        b.Play(0, 0, 0, 20);
        b.BossTurn();
        Assert.AreEqual(90, b.BossHp);

        b = PowerBattle(Power(MoveKind.Hex, 5, MoveEffect.Poison, 0, 3), 0, false, d => { d.maxHp = 15; d.moltHeal = 5; });
        b.Play(0, 0, 0, 20);
        b.BossTurn(); // 5, molts to 10
        b.BossTurn();
        Assert.AreEqual(10, b.BossHp);
        Assert.AreEqual(0, b.PoisonTurns);
    }

    [Test]
    public void PoisonedBonus_NeedsAPoisonedBoss()
    {
        var b = PowerBattle(Power(MoveKind.Damage, 8, MoveEffect.PoisonedBonus, 14));
        b.Cards[0].Data.moves[2] = Power(MoveKind.Hex, 5, MoveEffect.Poison, 0, 3);
        Assert.AreEqual(16, b.Play(0, 0, 0, 20));
        b.Play(0, 2, 0, 1);
        Assert.AreEqual(28, b.Play(0, 0, 0, 20));
    }

    [Test]
    public void BloodPrice_CostsHpAndNeverTheLast()
    {
        var b = PowerBattle(Power(MoveKind.Damage, 20, MoveEffect.BloodPrice, 8));
        Assert.AreEqual(40, b.Play(0, 0, 0, 20));
        Assert.AreEqual(92, b.Cards[0].Hp);
        b.Cards[0].Hp = 8;
        Assert.IsFalse(b.CanPlay(0, 0));
        b.Cards[0].Hp = 9;
        Assert.IsTrue(b.CanPlay(0, 0));
    }

    [Test]
    public void LastStand_IsStrongerBelowHalfHp()
    {
        var b = PowerBattle(Power(MoveKind.Damage, 14, MoveEffect.LastStand, 28));
        b.Cards[0].Hp = 50;
        Assert.AreEqual(28, b.Play(0, 0, 0, 20));
        b.Cards[0].Hp = 49;
        Assert.AreEqual(56, b.Play(0, 0, 0, 20));
    }

    [Test]
    public void Mimic_CopiesNoHexAndNoMeteorInTheAir()
    {
        foreach (var power in new[] { Power(MoveKind.Hex, 50, MoveEffect.Poison, 0, 3), Power(MoveKind.Damage, 50, MoveEffect.Meteor, 0, 2) })
        {
            var b = PowerBattle(power, 0, false, d => d.moves = new[] { Boss(BossEffect.Mimic, 16) });
            b.Play(0, 0, 0, 20);
            Assert.AreEqual(16, b.BossTurn().Sum());
            Assert.AreEqual(0, b.CopiedShield);
        }
    }

    // Lowest and highest value of every power, as written in design/gdd/character-powers.md.
    [TestCase("Knight", 60, "10-16", "11-18", "16-26")]
    [TestCase("Elf", 45, "4-11", "3-8", "3-8")]
    [TestCase("Jester", 40, "2-36", "4-42", "1-13")]
    [TestCase("Mage", 35, "5-22", "2-11", "10-43")]
    [TestCase("Witch", 40, "4-13", "3-8", "5-16")]
    [TestCase("Barbarian", 55, "10-32", "5-14", "7-22")]
    public void Characters_MatchTheDesign(string name, int hp, params string[] ranges)
    {
        var card = Load(name);
        Assert.IsNotNull(card.art);
        Assert.IsNotEmpty(card.title);
        Assert.AreEqual(hp, card.maxHp);
        Assert.IsTrue(card.moves.Any(m => m.cooldown == 0 && m.kind == MoveKind.Damage && m.effect != MoveEffect.BloodPrice));
        var b = new Battle(new[] { card }, AssetDatabase.LoadAssetAtPath<BossData>("Assets/Data/StoneGolem.asset"), new System.Random(1));
        CollectionAssert.AreEqual(ranges, Enumerable.Range(0, 3).Select(m => $"{b.Power(0, m, 1)}-{b.Power(0, m, 20)}"));
    }

    static readonly string[] Characters = { "Knight", "Elf", "Jester", "Mage", "Witch", "Barbarian" };

    static CardData Load(string name) => AssetDatabase.LoadAssetAtPath<CardData>($"Assets/Data/{name}.asset");

    // The 20 teams of three, in turn.
    static CardData[] Team(int number)
    {
        var teams = (from a in Enumerable.Range(0, 6) from b in Enumerable.Range(a + 1, 5 - a) from c in Enumerable.Range(b + 1, 5 - b) select new[] { a, b, c }).ToArray();
        return teams[number % teams.Length].Select(i => Load(Characters[i])).ToArray();
    }

    // Every real boss, random play: always ends, HP stays in range, the player can always move.
    [Test]
    public void RealBosses_RandomPlayNeverGetsStuck([ValueSource(nameof(Bosses))] string name)
    {
        var teams = Enumerable.Range(0, 20).Select(Team).ToArray();
        var boss = AssetDatabase.LoadAssetAtPath<BossData>($"Assets/Data/{name}.asset");
        Assert.IsNotNull(boss.art);
        for (int seed = 0; seed < 300; seed++)
        {
            var rng = new System.Random(seed);
            var b = new Battle(teams[seed % 20], boss, rng);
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

    // Balance guard on the real assets: a whole run can be finished but is hard, and choices beat pure attacking and luck.
    [Test]
    public void Balance_SensiblePlayerFinishesSomeRuns()
    {
        float smart = Finished((b, m) => true, true), attack = Finished((b, m) => m.kind == MoveKind.Damage, true), random = Finished((b, m) => true, false);
        TestContext.WriteLine($"finished runs: look-ahead {smart:P1}, attack only {attack:P1}, random {random:P1}");
        Assert.That(smart, Is.InRange(.1f, .2f));
        Assert.Greater(smart, attack);
        Assert.Less(random, .01f);
    }

    // Part of the runs that beat all eight bosses, with sensible rewards.
    static float Finished(Func<Battle, MoveData, bool> allowed, bool think, int runs = 1000)
    {
        var bosses = Bosses.Select(n => AssetDatabase.LoadAssetAtPath<BossData>($"Assets/Data/{n}.asset")).ToArray();
        int finished = 0;
        for (int seed = 0; seed < runs; seed++)
        {
            var rng = new System.Random(seed);
            var run = new Run(Rules, Characters.Select(Load).ToArray(), rng);
            while (run.Team.Count < Rules.teamSize) run.Add(run.Candidates(1)[0]);
            for (int stage = 0; stage < bosses.Length; stage++)
            {
                var b = run.Fight(bosses[stage]);
                PlayOut(b, rng, allowed, think, null, run.Perks);
                if (!b.Won) break;
                if (stage == bosses.Length - 1) finished++;
                else
                {
                    run.Recover(b);
                    TakeSensible(run, run.Options(), rng);
                }
            }
        }
        return (float)finished / runs;
    }

    // Takes a new card first, a full heal below 60% team HP, else any reward.
    static void TakeSensible(Run run, RewardOption[] options, System.Random rng)
    {
        bool hurt = run.Team.Sum(h => h.Hp) < .6f * run.Team.Sum(h => h.Card.maxHp);
        var best = options.FirstOrDefault(o => o.Reward.effect == RewardEffect.NewCard)
            ?? options.FirstOrDefault(o => hurt && o.Reward.effect == RewardEffect.FullHeal);
        TakeRandom(run, best == null ? options : new[] { best }, rng);
    }

    // Numbers only: shows how hard each boss is for every team of three at full HP, and how often each power is the best pick.
    [Test]
    public void Balance_ReportWinRatePerBoss()
    {
        var used = new Dictionary<string, int>();
        var wins = new Dictionary<string, List<bool>>();
        foreach (var name in Bosses)
            TestContext.WriteLine($"{name}: look-ahead {WinRate((b, m) => true, true, name, 200, used, wins):P0}, attack only {WinRate((b, m) => m.kind == MoveKind.Damage, true, name, 200):P0}");
        foreach (var c in Characters.Select(Load))
        {
            float all = c.moves.Sum(m => used.GetValueOrDefault(m.title));
            TestContext.WriteLine($"{c.title}, wins {wins[c.title].Average(w => w ? 1 : 0):P0}: " + string.Join(", ", c.moves.Select(m => $"{m.title} {used.GetValueOrDefault(m.title) / all:P0}")));
        }
    }

    static float WinRate(Func<Battle, MoveData, bool> allowed, bool think, string bossName = "StoneGolem", int runs = 600,
        Dictionary<string, int> used = null, Dictionary<string, List<bool>> winsWith = null)
    {
        var teams = Enumerable.Range(0, 20).Select(Team).ToArray();
        var boss = AssetDatabase.LoadAssetAtPath<BossData>($"Assets/Data/{bossName}.asset");
        int wins = 0;
        for (int seed = 0; seed < runs; seed++)
        {
            var rng = new System.Random(seed);
            var cards = teams[seed % 20];
            var b = new Battle(cards, boss, rng);
            PlayOut(b, rng, allowed, think, used);
            if (b.Won) wins++;
            if (winsWith == null) continue;
            foreach (var c in cards)
            {
                if (!winsWith.ContainsKey(c.title)) winsWith[c.title] = new List<bool>();
                winsWith[c.title].Add(b.Won);
            }
        }
        return (float)wins / runs;
    }

    static void PlayOut(Battle b, System.Random rng, Func<Battle, MoveData, bool> allowed, bool think, Dictionary<string, int> used = null, Perks perks = null)
    {
        MoveData Data(int c, int m) => b.Cards[c].Data.moves[m];
        while (!b.Over && b.Turn < 200)
        {
            var all = (from c in Enumerable.Range(0, b.Cards.Length)
                       from m in Enumerable.Range(0, 3)
                       where b.CanPlay(c, m)
                       from t in Enumerable.Range(0, Data(c, m).NeedsTarget ? b.Cards.Length : 1)
                       where !Data(c, m).NeedsTarget || b.Cards[t].Alive
                       select (c, m, t)).ToList();
            var options = all.Where(o => allowed(b, Data(o.c, o.m))).DefaultIfEmpty(all[0]).ToList();
            var (card, move, target) = think
                ? options.OrderByDescending(o => Enumerable.Range(1, 20).Average(r => Score(b, o.c, o.m, o.t, r))).First()
                : options[rng.Next(options.Count)];
            if (used != null) used[Data(card, move).title] = used.GetValueOrDefault(Data(card, move).title) + 1;
            int roll = b.Roll();
            while (perks != null && perks.Rerolls > 0 && roll <= 5)
            {
                perks.Rerolls--;
                roll = b.Roll();
            }
            b.Play(card, move, target, roll);
            if (!b.Over) b.BossTurn();
        }
    }

    // The player cannot see the intent, so damage is weighed over every attack and target. Special boss rules are ignored.
    static double Score(Battle b, int card, int move, int target, int roll)
    {
        var played = b.Cards[card];
        var data = played.Data.moves[move];
        int p = b.Power(card, move, roll), side = data.kind == MoveKind.Hex ? p : b.Side(card, move, roll);
        bool meteor = data.effect == MoveEffect.Meteor;
        if (data.kind == MoveKind.Damage && !meteor && p >= b.BossHp) return 1000;

        // What the move is worth in damage, late damage a little less.
        double dealt = data.kind == MoveKind.Damage ? p * (meteor ? .9 : 1) : 0;
        if (data.effect == MoveEffect.Poison) dealt = p * data.turns * .9 - b.PoisonDamage * b.PoisonTurns;
        // Bonuses that wait for a later attack are worth that attack's average gain.
        if (data.effect == MoveEffect.HunterMark) dealt += 15 * data.amount / 100.0;
        if (data.effect == MoveEffect.Focus && played.Focus == 1) dealt += played.Data.moves.Where(m => m.kind == MoveKind.Damage).Max(m => m.power) * (data.amount - 1);
        double score = dealt - b.BossHp - (data.cooldown > 0 ? 3 : 0);

        int weaker = data.effect == MoveEffect.Weaken ? side : 0;
        int pulled = data.effect == MoveEffect.Challenge ? card : b.Pull;
        int mostHurt = Enumerable.Range(0, b.Cards.Length).Where(i => b.Cards[i].Alive).OrderByDescending(i => b.Cards[i].Data.maxHp - b.Cards[i].Hp).First();
        if (data.effect == MoveEffect.Taunt && b.Cards[target].Hp == b.Cards.Max(x => x.Hp)) score += 3;
        int alive = b.Cards.Count(x => x.Alive);
        double total = b.Boss.moves.Sum(x => x.weight);
        for (int i = 0; i < b.Cards.Length; i++)
        {
            var c = b.Cards[i];
            if (!c.Alive) continue;
            int heal = data.kind == MoveKind.Heal && target == i ? p : data.effect == MoveEffect.LifeArrow && mostHurt == i ? side : 0;
            int hp = Math.Min(c.Data.maxHp, c.Hp + heal) - (data.effect == MoveEffect.BloodPrice && card == i ? data.amount : 0);
            bool shielded = data.kind == MoveKind.ShieldAll || data.kind == MoveKind.Shield && (data.NeedsTarget ? target : card) == i;
            foreach (var attack in b.Boss.moves)
            {
                double hitChance = attack.hitsAll ? 1 : pulled >= 0 ? (pulled == i ? 1 : 0) : 1.0 / alive;
                int hit = Math.Max(0, attack.damage - weaker), blocked = shielded ? Math.Min(p, hit) : 0;
                int after = hp - hit + blocked;
                double chance = attack.weight / total;
                score += chance * (hitChance * (after > 0 ? after + 15 : 0) + (1 - hitChance) * (hp + 15));
                if (data.effect == MoveEffect.Thorns) score += chance * hitChance * blocked;
            }
        }
        return score;
    }

    // --- Runs and rewards, on the real reward pool. Cards: 100 HP, attack 10, shield 10, heal 10 with cooldown 2.

    static RunData Rules => AssetDatabase.LoadAssetAtPath<RunData>("Assets/Data/Run.asset");

    static RewardOption Reward(RewardEffect effect) => new RewardOption { Reward = Rules.rewards.Single(r => r.effect == effect) };

    static CardData SixDice()
    {
        var c = Card(100, Move(MoveKind.Damage, 10), Move(MoveKind.Shield, 10), Move(MoveKind.Heal, 10, 2));
        c.diceCurve = new[] { .5f, .6f, 1f, 1f, 1.5f, 2f };
        return c;
    }

    static Run NewRun(int seed = 1)
    {
        var run = new Run(Rules, Enumerable.Range(0, 6).Select(_ => SixDice()).ToArray(), new System.Random(seed));
        while (run.Team.Count < Rules.teamSize) run.Add(run.Candidates(1)[0]);
        return run;
    }

    static BossData Dummy(int damage = 0)
    {
        var boss = ScriptableObject.CreateInstance<BossData>();
        boss.maxHp = 1000;
        boss.moves = new[] { new BossMove { title = "hit", damage = damage, hitsAll = true } };
        return boss;
    }

    [Test]
    public void Run_OffersThreeNewCharactersEachTime()
    {
        var run = new Run(Rules, Characters.Select(Load).ToArray(), new System.Random(1));
        for (int i = 0; i < 3; i++)
        {
            var offer = run.Candidates(3);
            Assert.AreEqual(3, offer.Distinct().Count());
            CollectionAssert.IsEmpty(offer.Intersect(run.Team.Select(h => h.Source)));
            run.Add(offer[0]);
        }
    }

    [Test]
    public void Recover_GivesThirtyPercentCarriesDamageAndRevives()
    {
        var run = NewRun();
        var b = run.Fight(Dummy());
        b.Cards[0].Hp = 33;
        b.Cards[1].Hp = 0;
        b.Cards[2].Hp = 90;
        run.Recover(b);
        CollectionAssert.AreEqual(new[] { 63, 30, 100 }, run.Team.Select(h => h.Hp));
        CollectionAssert.AreEqual(new[] { 63, 30, 100 }, run.Fight(Dummy()).Cards.Select(c => c.Hp));
    }

    [Test]
    public void Pool_HasEveryRewardOnceWithItsText()
    {
        CollectionAssert.AreEquivalent(Enum.GetValues(typeof(RewardEffect)), Rules.rewards.Select(r => r.effect));
        foreach (var r in Rules.rewards) Assert.IsNotEmpty(new RewardOption { Reward = r }.Text + r.title);
        CollectionAssert.AreEqual(new[] { 4, 4, 6, 2 }, Enumerable.Range(0, 4).Select(k => Rules.rewards.Count(r => (int)r.kind == k)));
    }

    [Test]
    public void Options_AreThreeUsefulOnesWithHealthForAWholeRun()
    {
        for (int seed = 0; seed < 300; seed++)
        {
            var rng = new System.Random(seed);
            var run = new Run(Rules, Characters.Select(Load).ToArray(), rng);
            while (run.Team.Count < 3) run.Add(run.Candidates(1)[0]);
            for (int stage = 0; stage < 7; stage++)
            {
                var options = run.Options();
                Assert.AreEqual(3, options.Length);
                Assert.AreEqual(1, options.Count(o => o.Reward.kind == RewardKind.Health));
                TakeRandom(run, options, rng);
                Assert.That(run.Team.Count, Is.InRange(3, 5));
                foreach (var h in run.Team) Assert.That(h.Hp, Is.InRange(1, h.Card.maxHp));
            }
        }
    }

    static RewardOption TakeRandom(Run run, RewardOption[] options, System.Random rng)
    {
        var option = options[rng.Next(options.Length)];
        var targets = (from c in Enumerable.Range(0, run.Team.Count) from m in Enumerable.Range(0, 3)
                       where run.Fits(option.Reward, c) && (!option.Reward.NeedsMove || run.Fits(option.Reward, c, m)) select (c, m)).ToArray();
        var (card, move) = option.Reward.NeedsCard ? targets[rng.Next(targets.Length)] : (-1, -1);
        run.Take(option, card, move);
        return option;
    }

    [Test]
    public void Rewards_NeverRepeatOnTheSameTarget()
    {
        foreach (var r in Rules.rewards.Where(r => r.effect != RewardEffect.FullHeal && r.effect != RewardEffect.NewCard))
        {
            var run = NewRun();
            int move = r.effect == RewardEffect.QuickHand ? 2 : 0;
            run.Take(new RewardOption { Reward = r }, 0, move);
            if (!r.NeedsCard) Assert.IsFalse(run.Fits(r), r.title);
            else if (r.NeedsMove) Assert.IsFalse(run.Fits(r, 0, move), r.title);
            else Assert.IsFalse(run.Fits(r, 0), r.title);
            if (r.NeedsCard && r.effect != RewardEffect.LoadedDie) Assert.IsTrue(run.Fits(r, 1), r.title);
        }
    }

    [Test]
    public void Rewards_WithoutUseAreNotOffered()
    {
        var run = NewRun();
        Assert.IsFalse(run.Fits(Reward(RewardEffect.FullHeal).Reward));
        Assert.IsFalse(run.Fits(Reward(RewardEffect.QuickHand).Reward, 0, 0)); // no cooldown
        run = new Run(Rules, Characters.Select(Load).ToArray(), new System.Random(1));
        run.Add(Load("Knight"));
        Assert.IsFalse(run.Fits(Reward(RewardEffect.LoadedDie).Reward)); // lowest is 0.8 already
        run = new Run(Rules, Characters.Select(Load).ToArray(), new System.Random(1));
        run.Add(Load("Witch"));
        Assert.IsFalse(run.Fits(Reward(RewardEffect.Armor).Reward)); // no shield move
    }

    [Test]
    public void FullHeal_FillsEveryCard()
    {
        var run = NewRun();
        foreach (var h in run.Team) h.Hp = 10;
        run.Take(Reward(RewardEffect.FullHeal));
        Assert.IsTrue(run.Team.All(h => h.Hp == 100));
        run.Team[0].Hp = 5;
        Assert.IsTrue(run.Fits(Reward(RewardEffect.FullHeal).Reward));
    }

    [Test]
    public void Toughness_RaisesMaxAndHpOfOneCardOnly()
    {
        var run = NewRun();
        run.Team[0].Hp = 50;
        run.Take(Reward(RewardEffect.Toughness), 0);
        Assert.AreEqual((65, 115), (run.Team[0].Hp, run.Team[0].Card.maxHp));
        Assert.AreEqual(100, run.Team[1].Card.maxHp);
        Assert.AreEqual(100, run.Team[0].Source.maxHp);
    }

    [Test]
    public void Lifesteal_HealsTheAttackerByAFifth()
    {
        var run = NewRun();
        foreach (var h in run.Team) h.Hp = 50;
        run.Take(Reward(RewardEffect.Lifesteal), 0);
        var b = run.Fight(Dummy());
        b.Play(0, 0, 0, 20); // 20 damage
        b.Play(1, 0, 0, 20);
        CollectionAssert.AreEqual(new[] { 54, 50, 50 }, b.Cards.Select(c => c.Hp));
    }

    [Test]
    public void Lifesteal_AlsoWorksForPoisonAndMeteor()
    {
        foreach (var power in new[] { Power(MoveKind.Hex, 10, MoveEffect.Poison, 0, 1), Power(MoveKind.Damage, 10, MoveEffect.Meteor) })
        {
            var run = NewRun();
            run.Team[0].Card.moves[0] = power;
            run.Team[0].Hp = 50;
            run.Take(Reward(RewardEffect.Lifesteal), 0);
            var b = run.Fight(Dummy());
            b.Play(0, 0, 0, 20);
            Assert.AreEqual(50, b.Cards[0].Hp);
            b.BossTurn();
            Assert.AreEqual(54, b.Cards[0].Hp);
        }
    }

    [Test]
    public void SecondChance_SavesOnlyTheFirstCardOfTheRun()
    {
        var run = NewRun();
        run.Take(Reward(RewardEffect.SecondChance));
        CollectionAssert.AreEqual(new[] { 1, 0, 0 }, FightOnce());
        Assert.IsFalse(run.Perks.SecondChance);
        CollectionAssert.AreEqual(new[] { 0, 0, 0 }, FightOnce());

        int[] FightOnce()
        {
            var b = run.Fight(Dummy(500));
            b.BossTurn();
            return b.Cards.Select(c => c.Hp).ToArray();
        }
    }

    [Test]
    public void Sharpen_RaisesOneMoveAndRoundsLast()
    {
        var run = NewRun();
        run.Take(Reward(RewardEffect.Sharpen), 0, 0);
        var b = run.Fight(Dummy());
        Assert.AreEqual(25, b.Power(0, 0, 20));
        Assert.AreEqual(20, b.Power(0, 1, 20));
        Assert.AreEqual(20, b.Power(1, 0, 20));
        Assert.AreEqual(6, b.Power(0, 0, 1)); // 10 x 1.25 x 0.5 = 6.25
    }

    [Test]
    public void Sharpen_WorksOnAHex()
    {
        var run = NewRun();
        run.Team[0].Card.moves[0] = Power(MoveKind.Hex, 10, MoveEffect.Weaken, 10);
        run.Take(Reward(RewardEffect.Sharpen), 0, 0);
        var b = run.Fight(Dummy(30));
        b.Play(0, 0, 0, 20);
        CollectionAssert.AreEqual(new[] { 5, 5, 5 }, b.BossTurn());
    }

    [Test]
    public void QuickHand_CutsTheCooldownToOneTurn()
    {
        var run = NewRun();
        run.Take(Reward(RewardEffect.QuickHand), 0, 2);
        var b = run.Fight(Dummy());
        b.Play(0, 2, 0, 1);
        b.BossTurn(); Assert.IsFalse(b.CanPlay(0, 2));
        b.BossTurn(); Assert.IsTrue(b.CanPlay(0, 2));
    }

    [Test]
    public void Armor_RaisesShieldsOnly()
    {
        var run = NewRun();
        run.Take(Reward(RewardEffect.Armor));
        var b = run.Fight(Dummy());
        CollectionAssert.AreEqual(new[] { 20, 28, 20 }, Enumerable.Range(0, 3).Select(m => b.Power(0, m, 20)));
    }

    [Test]
    public void LastBreath_NeedsLessThanHalfHp()
    {
        var run = NewRun();
        run.Take(Reward(RewardEffect.LastBreath));
        run.Team[0].Hp = 49;
        run.Team[1].Hp = 50;
        var b = run.Fight(Dummy());
        Assert.AreEqual(26, b.Power(0, 0, 20));
        Assert.AreEqual(20, b.Power(0, 1, 20));
        Assert.AreEqual(20, b.Power(1, 0, 20));
    }

    [Test]
    public void DiceRewards_ChangeTheCurveInAnyOrder()
    {
        var effects = new[] { RewardEffect.GoldenDie, RewardEffect.SharpEdge, RewardEffect.LoadedDie };
        var expected = new[] { new[] { .6f, .72f, 1.2f, 1.2f, 1.8f, 2.4f }, new[] { .5f, .6f, 1f, 1f, 2.25f, 3f }, new[] { .8f, .8f, 1f, 1f, 1.5f, 2f } };
        for (int i = 0; i < 3; i++) Same(expected[i], effects[i]);
        var all = new[] { .96f, .96f, 1.2f, 1.2f, 2.7f, 3.6f };
        Same(all, effects);
        Same(all, effects.Reverse().ToArray());

        void Same(float[] curve, params RewardEffect[] rewards)
        {
            var run = NewRun();
            foreach (var r in rewards) run.Take(Reward(r), 0);
            for (int i = 0; i < 6; i++) Assert.AreEqual(curve[i], run.Team[0].Card.diceCurve[i], 1e-4f);
            Assert.AreEqual(.5f, run.Team[1].Card.diceCurve[0]);
            Assert.AreEqual(.5f, run.Team[0].Source.diceCurve[0]);
        }
    }

    [Test]
    public void LuckyNumber_DoublesATwentyOnly()
    {
        var run = NewRun();
        run.Take(Reward(RewardEffect.LuckyNumber));
        var b = run.Fight(Dummy());
        Assert.AreEqual(40, b.Power(0, 0, 20));
        Assert.AreEqual(run.Team[0].Card.Power(0, 19), b.Power(0, 0, 19));
    }

    [Test]
    public void DoubleDice_KeepsTheHigherInTheFirstTwoTurns()
    {
        var run = NewRun();
        run.Take(Reward(RewardEffect.DoubleDice));
        var b = run.Fight(Dummy());
        for (int turn = 1; turn <= 3; turn++)
        {
            for (int i = 0; i < 50; i++)
            {
                int roll = b.Roll();
                Assert.That(b.LowerRoll, turn <= 2 ? Is.InRange(1, roll) : Is.EqualTo(0));
            }
            b.BossTurn();
        }
    }

    [Test]
    public void Reroll_GivesTwoTokens()
    {
        var run = NewRun();
        run.Take(Reward(RewardEffect.Reroll));
        Assert.AreEqual(2, run.Perks.Rerolls);
    }

    [Test]
    public void NewCard_JoinsAtFullHpUntilTheTeamIsFive()
    {
        var run = NewRun();
        var option = Reward(RewardEffect.NewCard);
        for (int size = 4; size <= 5; size++)
        {
            Assert.IsTrue(run.Fits(option.Reward));
            option.NewCard = run.Candidates(1)[0];
            run.Take(option);
            Assert.AreEqual(size, run.Fight(Dummy()).Cards.Length);
            Assert.AreEqual(100, run.Team.Last().Hp);
        }
        Assert.IsFalse(run.Fits(option.Reward));
    }

    [Test]
    public void BloodPact_CostsAFifthNeverKillsAndRaisesAttacks()
    {
        var run = NewRun();
        run.Team[1].Hp = 1;
        run.Take(Reward(RewardEffect.BloodPact));
        CollectionAssert.AreEqual(new[] { 80, 1, 80 }, run.Team.Select(h => h.Hp));
        var b = run.Fight(Dummy());
        CollectionAssert.AreEqual(new[] { 23, 20, 20 }, Enumerable.Range(0, 3).Select(m => b.Power(0, m, 20)));
    }

    // The example of design/gdd/run-rewards.md: 42 becomes 108, and 216 with the lucky number.
    [Test]
    public void Rewards_MultiplyLikeTheDesignExample()
    {
        var run = new Run(Rules, Characters.Select(Load).ToArray(), new System.Random(1));
        run.Add(Load("Jester"));
        int move = Array.FindIndex(run.Team[0].Card.moves, m => m.title == "Büyük Numara");
        Assert.AreEqual(42, run.Fight(Dummy()).Power(0, move, 20));
        foreach (var e in new[] { RewardEffect.Sharpen, RewardEffect.GoldenDie, RewardEffect.SharpEdge, RewardEffect.BloodPact }) run.Take(Reward(e), 0, move);
        Assert.AreEqual(108, run.Fight(Dummy()).Power(0, move, 20));
        run.Take(Reward(RewardEffect.LuckyNumber));
        Assert.AreEqual(216, run.Fight(Dummy()).Power(0, move, 20));
    }

    // Numbers only: whole runs with random teams and random rewards, and how far a run gets with each reward.
    [Test]
    public void Balance_ReportWholeRuns()
    {
        const int runs = 1000;
        var bosses = Bosses.Select(n => AssetDatabase.LoadAssetAtPath<BossData>($"Assets/Data/{n}.asset")).ToArray();
        foreach (bool rewards in new[] { false, true })
        {
            var reached = new int[9];
            // Early rewards only: a reward seen late says the run was already good.
            var after = new Dictionary<string, List<int>>();
            for (int seed = 0; seed < runs; seed++)
            {
                var rng = new System.Random(seed);
                var run = new Run(Rules, Characters.Select(Load).ToArray(), rng);
                while (run.Team.Count < 3) run.Add(run.Candidates(1)[0]);
                string first = null;
                int stage = 0;
                for (; stage < 8; stage++)
                {
                    reached[stage]++;
                    var b = run.Fight(bosses[stage]);
                    PlayOut(b, rng, (_, m) => true, true, null, run.Perks);
                    if (!b.Won) break;
                    if (stage == 7) continue;
                    run.Recover(b);
                    if (!rewards) continue;
                    var taken = TakeRandom(run, run.Options(), rng);
                    first ??= taken.Reward.title;
                }
                if (stage == 8) reached[8]++;
                if (first == null) continue;
                if (!after.ContainsKey(first)) after[first] = new List<int>();
                after[first].Add(stage);
            }
            TestContext.WriteLine($"{(rewards ? "random rewards" : "no rewards")}: finished {reached[8] / (float)runs:P1}, bosses beaten {reached.Skip(1).Sum() / (float)runs:0.00}");
            for (int i = 0; i < 8; i++) TestContext.WriteLine($"  {Bosses[i]}: reached {reached[i]}, won {(reached[i] == 0 ? 0 : reached[i + 1] / (float)reached[i]):P0}");
            foreach (var p in after.OrderByDescending(p => p.Value.Average())) TestContext.WriteLine($"  first reward {p.Key}: {p.Value.Average():0.00} bosses, {p.Value.Count} runs");
        }
    }
}
