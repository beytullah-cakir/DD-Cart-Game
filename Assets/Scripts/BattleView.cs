using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>Shows a <see cref="Battle"/> and sends the player's choices to it.</summary>
[RequireComponent(typeof(UIDocument))]
public class BattleView : MonoBehaviour
{
    enum Phase { Draft, Pick, Target, Busy, End, Reward }

    const float OffScreen = 1100, FlySeconds = 0.45f, FlyGap = 0.1f;

    [Tooltip("Every character a run can offer.")]
    [SerializeField] CardData[] cards;
    [Tooltip("Fought in this order. Beating the last one ends the game.")]
    [SerializeField] BossData[] bosses;
    [SerializeField] RunData runData;
    [SerializeField] D20 die;
    [SerializeField] float readSeconds = 1.2f;
    [Tooltip("Characters per second when a boss speaks.")]
    [SerializeField] float speechSpeed = 35;

    Run run;
    CardData[] hand; // the cards on screen: three offers, or the team
    Battle battle;
    Phase phase;
    int card = -1, move = -1, tip = -1, runs, stage;
    Tween fly;
    int[] lost; // damage each card took in the last boss turn
    VisualElement root;
    VisualElement[] slots;
    Button[] actions, rewardButtons;
    RewardOption[] options;
    int picked = -1; // the reward waiting for its card or move
    bool speechClicked;
    bool? reroll; // the player's answer, null while waiting
    HpBar bossBar;
    HpBar[] bars = new HpBar[0];

    BossData Boss => bosses[stage];
    bool Finished => battle.Won && stage == bosses.Length - 1;

    void OnEnable()
    {
        root = GetComponent<UIDocument>().rootVisualElement;
        root.pickingMode = PickingMode.Ignore;
        slots = root.Query(className: "slot").ToList().ToArray();
        actions = root.Query<Button>(className: "action").ToList().ToArray();
        for (int i = 0; i < slots.Length; i++)
        {
            int index = i;
            slots[i].Q<Button>("card").clicked += () => PickCard(index);
        }
        for (int i = 0; i < actions.Length; i++)
        {
            int index = i;
            actions[i].clicked += () => PickMove(index);
        }
        rewardButtons = root.Query<Button>(className: "reward").ToList().ToArray();
        for (int i = 0; i < rewardButtons.Length; i++)
        {
            int index = i;
            rewardButtons[i].clicked += () => PickReward(index);
        }
        root.Q<Button>("reroll").clicked += () => reroll = true;
        root.Q<Button>("keep").clicked += () => reroll = false;
        // On the row, not on the buttons: a waiting move is disabled and gets no events of its own.
        root.Q("actions").RegisterCallback<PointerOverEvent>(e => ShowTip(Array.FindIndex(actions, a => a == e.target || a.Contains((VisualElement)e.target))));
        root.Q("actions").RegisterCallback<PointerOutEvent>(_ => ShowTip(-1));
        root.Q("boss").RegisterCallback<PointerEnterEvent>(_ => root.Q("boss-tip").RemoveFromClassList("away"));
        root.Q("boss").RegisterCallback<PointerLeaveEvent>(_ => root.Q("boss-tip").AddToClassList("away"));
        root.Q<Button>("speech").clicked += () => speechClicked = true;
        root.Q<Button>("restart").clicked += NewRun;
        NewRun();
    }

    void OnDisable()
    {
        fly?.Kill();
        bossBar?.Stop();
        foreach (var bar in bars) bar.Stop();
    }

    void NextBoss()
    {
        run.Recover(battle);
        stage++;
        OfferRewards();
    }

    void NewRun()
    {
        runs++;
        stage = 0;
        run = new Run(runData, cards, new System.Random());
        Offer();
    }

    // The offers sit in a battle that is never played, so the screen shows them like any hand.
    void Offer()
    {
        Deal(new Battle(run.Candidates(3), Boss, new System.Random()));
        Stage("draft");
        phase = Phase.Draft;
        Say($"Takımını kur, {run.Team.Count + 1}/{runData.teamSize}: bir kart seç" + (run.Team.Count > 0 ? $". Takımında: {string.Join(", ", run.Team.Select(h => h.Card.title))}" : ""));
        Refresh();
        FlyIn(slots.Take(hand.Length), -OffScreen);
    }

    // Dark table for "draft" or "reward-stage", no small boss yet for "speaking", the battle for "".
    void Stage(string name)
    {
        foreach (var s in new[] { "draft", "reward-stage", "speaking" }) root.Q("screen").EnableInClassList(s, s == name);
        root.Q("curtain").pickingMode = name == "" ? PickingMode.Ignore : PickingMode.Position;
    }

    // Moves "top", because the hover styles already animate "translate".
    void Slide(IEnumerable<VisualElement> elements, Func<VisualElement, float> from, Func<VisualElement, float> to, Ease ease)
    {
        fly?.Complete();
        var all = DOTween.Sequence();
        int i = 0;
        foreach (var e in elements)
        {
            float y = from(e);
            e.style.top = y;
            all.Insert(i++ * FlyGap, DOTween.To(() => y, v => { y = v; e.style.top = v; }, to(e), FlySeconds).SetEase(ease));
        }
        fly = all;
    }

    void FlyIn(IEnumerable<VisualElement> elements, float from) => Slide(elements, _ => from, _ => 0, Ease.OutCubic);

    // The chosen one goes down to the player, the others go back up.
    IEnumerator FlyOut(IEnumerable<VisualElement> elements, VisualElement chosen, Action then)
    {
        phase = Phase.Busy;
        root.focusController.focusedElement?.Blur();
        Say("");
        Refresh();
        Slide(elements, _ => 0, e => e == chosen ? OffScreen : -OffScreen, Ease.InCubic);
        yield return fly.WaitForCompletion();
        then();
    }

    // The next boss is dealt already, so its name can be shown and the hand has its new HP.
    void OfferRewards()
    {
        options = run.Options();
        picked = -1;
        Deal(run.Fight(Boss));
        Stage("reward-stage");
        phase = Phase.Reward;
        Say($"Kartların toparlandı. Bir ödül seç. Sıradaki boss: {Boss.title}");
        Refresh();
        FlyIn(rewardButtons.Take(options.Length), -OffScreen);
    }

    void PickReward(int index)
    {
        if (phase != Phase.Reward) return;
        var reward = options[index].Reward;
        picked = index;
        if (!reward.NeedsCard) { TakeReward(); return; }
        Say($"{reward.title}: hangi karta?");
        Refresh();
    }

    // Without a picked reward a click only shows the moves of the card, a second click closes them.
    void PickRewardCard(int index)
    {
        if (picked >= 0 && !run.Fits(options[picked].Reward, index)) { Say("Bu ödül o karta verilemez"); return; }
        if (picked >= 0 && !options[picked].Reward.NeedsMove) { TakeReward(index); return; }
        card = index == card ? -1 : index;
        if (card < 0) picked = -1;
        Say(card < 0 ? "Bir ödül seç" : (picked >= 0 ? $"{options[picked].Reward.title}: hangi güce? " : "") + "Ödüllere dönmek için karta tekrar tıkla");
        Refresh();
    }

    void TakeReward(int target = -1, int targetMove = -1)
    {
        int known = run.Team.Count;
        run.Take(options[picked], target, targetMove);
        Log($"ÖDÜL {options[picked].Reward.title}" + (target >= 0 ? $" | {hand[target].name}" : "") + (targetMove >= 0 ? $" | {hand[target].moves[targetMove].title}" : ""));
        card = -1;
        StartCoroutine(FlyOut(rewardButtons.Take(options.Length), rewardButtons[picked], () => StartBattle(known)));
    }

    // Cards that are not on the table yet fly in from below.
    void StartBattle(int known)
    {
        Deal(run.Fight(Boss));
        Stage("speaking");
        FlyIn(slots.Take(hand.Length).Skip(known), OffScreen);
        Log($"BAŞLADI {Boss.name} | {string.Join(", ", hand.Select(c => c.name))}");
        StartCoroutine(Speech());
    }

    // The boss threatens the team, then the first turn starts. One click shows the whole text, the next one closes it.
    IEnumerator Speech()
    {
        phase = Phase.Busy;
        Say("");
        Refresh();
        yield return fly.WaitForCompletion();

        var speech = root.Q<Button>("speech");
        var text = root.Q<Label>("speech-text");
        root.Q("speech-boss").style.backgroundImage = Boss.art;
        root.Q<Label>("speech-name").text = Boss.title;
        root.Q("speech-next").visible = false;
        speech.RemoveFromClassList("away");
        speech.Focus();
        speechClicked = false;
        for (float shown = 0; shown < Boss.speech.Length && !speechClicked; shown += Time.deltaTime * speechSpeed)
        {
            // The rest is there but clear, so a word never jumps to the next line while it is written.
            text.text = Boss.speech.Insert((int)shown, "<alpha=#00>");
            yield return null;
        }
        text.text = Boss.speech;
        root.Q("speech-next").visible = true;
        speechClicked = false;
        yield return new WaitUntil(() => speechClicked);

        root.Q("speech-next").style.visibility = StyleKeyword.Null;
        speech.Blur();
        speech.AddToClassList("away");
        Stage("");
        phase = Phase.Pick;
        Say("Bir kart seç");
        Refresh();
    }

    void Deal(Battle dealt)
    {
        StopAllCoroutines();
        battle = dealt;
        hand = battle.Cards.Select(c => c.Data).ToArray();
        root.Q("boss").style.backgroundImage = Boss.art;
        root.Q<Label>("boss-name").text = Boss.title;
        root.Q<Label>("boss-rule").text = Boss.rule;
        bossBar?.Stop();
        bossBar = new HpBar(root.Q("boss"), root.Q("boss-fill"), root.Q("boss-trail"), root.Q<Label>("boss-hp"), Boss.maxHp);
        card = move = -1;
        lost = new int[hand.Length];
        bossBar.Set(battle.BossHp);
        foreach (var bar in bars) bar.Stop();
        bars = hand.Select((c, i) => new HpBar(slots[i].Q("card"), slots[i].Q("fill"), slots[i].Q("trail"), slots[i].Q<Label>("hp"), c.maxHp)).ToArray();
        for (int i = 0; i < slots.Length; i++)
        {
            slots[i].style.display = i < hand.Length ? DisplayStyle.Flex : DisplayStyle.None;
            if (i >= hand.Length) continue;
            slots[i].Q("card").style.backgroundImage = hand[i].art;
            bars[i].Set(battle.Cards[i].Hp);
        }
    }

    void PickCard(int index)
    {
        if (phase == Phase.Draft) { Draft(index); return; }
        if (phase == Phase.Reward) { PickRewardCard(index); return; }
        if (!battle.Cards[index].Alive) return;
        if (phase == Phase.Pick && !battle.CanAct(index)) { Say("Bu kart bu tur oynanamaz"); return; }
        if (phase == Phase.Target) StartCoroutine(Resolve(index));
        else if (phase == Phase.Pick) { card = index; Say("Bir hamle seç"); Refresh(); }
    }

    // The first click shows the moves of an offer, the second one takes it.
    void Draft(int index)
    {
        if (index != card)
        {
            card = index;
            Say($"{hand[index].title}: almak için karta tekrar tıkla");
            Refresh();
            return;
        }
        run.Add(hand[index]);
        StartCoroutine(FlyOut(slots.Take(hand.Length), slots[index], () =>
        {
            if (run.Team.Count < runData.teamSize) Offer();
            else StartBattle(0);
        }));
    }

    void PickMove(int index)
    {
        if (phase == Phase.Reward)
        {
            if (picked >= 0 && card >= 0 && run.Fits(options[picked].Reward, card, index)) TakeReward(card, index);
            return;
        }
        if (phase != Phase.Pick && phase != Phase.Target || card < 0 || !battle.CanPlay(card, index)) return;
        move = index;
        if (hand[card].moves[index].NeedsTarget)
        {
            phase = Phase.Target;
            Say(hand[card].moves[index].effect == MoveEffect.Taunt ? "Boss sonraki tur hangi karta vursun?" : "Hedef kartı seç");
            Refresh();
        }
        else StartCoroutine(Resolve(card));
    }

    IEnumerator Resolve(int target)
    {
        var data = hand[card].moves[move];
        phase = Phase.Busy;
        lost = new int[hand.Length];
        Say(data.title + "...");
        Refresh();

        int roll = battle.Roll();
        yield return die.RollTo(roll);
        while (run.Perks.Rerolls > 0)
        {
            reroll = null;
            Say($"Zar {roll}{Lower()}: güç {battle.Power(card, move, battle.Counted(card, roll))}. Yeniden atılsın mı?");
            root.Q<Button>("reroll").text = $"Yeniden at ({run.Perks.Rerolls})";
            ShowReroll(true);
            yield return new WaitUntil(() => reroll != null);
            ShowReroll(false);
            if (reroll == false) break;
            run.Perks.Rerolls--;
            Say(data.title + "...");
            roll = battle.Roll();
            yield return die.RollTo(roll);
        }
        string lower = Lower();
        int counted = battle.Counted(card, roll);
        int power = battle.Play(card, move, target, roll);
        string unit = data.effect switch
        {
            MoveEffect.Meteor => $"hasar, {data.turns} tur sonra düşecek",
            MoveEffect.Poison => $"zehir, {data.turns} tur",
            _ => data.kind switch { MoveKind.Damage => "hasar", MoveKind.Heal => "iyileştirme", MoveKind.Hex => "zayıflatma", _ => "kalkan" },
        };
        Say($"{data.title}: {power} {unit}" + lower + Notes(), $"x{hand[card].Multiplier(counted):0.00}");
        Log($"tur {battle.Turn} | {hand[card].name} | {data.title} | zar {roll} | {power}");
        // The move is done: the hand goes back to its resting state. A clicked button keeps its focus border otherwise.
        card = -1;
        root.focusController.focusedElement?.Blur();
        Refresh();
        yield return new WaitForSeconds(readSeconds);

        if (!battle.Over)
        {
            int turn = battle.Turn;
            lost = battle.BossTurn();
            // A boss beaten in its own turn may not have moved; the notes tell what beat it.
            string attack = battle.Won ? "Boss vuramadan" : battle.LastMove.title;
            string notes = Notes();
            Say($"{attack}: " + (lost.Sum() == 0 ? "hasar yok" : $"{lost.Sum()} hasar aldın") + notes);
            Log($"tur {turn} | boss | {attack} | {lost.Sum()}{notes}");
            phase = battle.Over ? Phase.End : Phase.Pick;
        }
        if (battle.Over)
        {
            phase = Phase.End;
            Say(Finished ? "Salonun Sahibi yenildi. Oyun bitti!" : battle.Won ? $"{Boss.title} yenildi!" : battle.Cards.Any(c => c.Alive) ? "Gece yarısı oldu, kaybettin" : "Kaybettin");
            Log($"{(battle.Won ? "KAZANDI" : "KAYBETTİ")} {Boss.name} | tur {battle.Turn} | boss canı {battle.BossHp}");
        }
        Refresh();
        yield return new WaitForSeconds(readSeconds);
        if (battle.Won && !Finished) { NextBoss(); yield break; }

        // The next move takes longer than this wait, so its own damage marks are never cleared here.
        lost = new int[hand.Length];
        Refresh();
    }

    void ShowReroll(bool show)
    {
        root.Q("reroll").EnableInClassList("away", !show);
        root.Q("keep").EnableInClassList("away", !show);
    }

    string Lower() => battle.LowerRoll > 0 ? $" (çift zar, diğeri {battle.LowerRoll})" : "";

    string Notes() => string.Concat(battle.Notes.Select(n => ". " + n));

    void Say(string message, string multiplier = "")
    {
        root.Q<Label>("message").text = message;
        root.Q<Label>("multiplier").text = multiplier;
    }

    void Refresh()
    {
        bool choosing = phase == Phase.Draft || phase == Phase.Pick || phase == Phase.Target || phase == Phase.Reward;
        var reward = phase == Phase.Reward && picked >= 0 ? options[picked].Reward : null;
        root.Q<Label>("turn").text = $"Boss {stage + 1}/{bosses.Length}, tur {battle.Turn}";
        root.Q<Label>("boss-state").text = BossState();
        bossBar.Show(battle.BossHp);
        root.Q<Label>("boss-tip-text").text = string.Join("\n", Boss.moves.Select(m => $"<color=#7A1A16>{m.title}:</color> {Boss.Describe(m, battle.Raging)}"));

        for (int i = 0; i < hand.Length; i++)
        {
            var c = battle.Cards[i];
            bool fits = reward != null && run.Fits(reward, i);
            var button = slots[i].Q("card");
            button.SetEnabled(true);
            button.EnableInClassList("dead", !c.Alive);
            button.EnableInClassList("hit", lost[i] > 0);
            button.EnableInClassList("choosable", phase == Phase.Target && c.Alive || fits && i != card);
            button.EnableInClassList("selected", phase != Phase.Target && i == card);
            slots[i].EnableInClassList("raised", c.Alive && (phase == Phase.Target || i == card && phase != Phase.End));
            slots[i].EnableInClassList("dimmed", phase != Phase.Target && (card >= 0 && i != card && !fits || c.Blocked > 0 || reward != null && !fits));
            slots[i].EnableInClassList("fallen", !c.Alive);
            slots[i].Q<Label>("lost").text = lost[i] > 0 ? $"-{lost[i]}" : "";
            slots[i].Q<Label>("state").text = CardState(i);
            bars[i].Show(c.Hp, c.Shield);
        }

        // The middle of the table shows the move cards while choosing, then the die, then the restart button.
        if (choosing || phase == Phase.End) die.Hide();
        root.Q("actions").EnableInClassList("away", card < 0 || !choosing);
        root.Q("restart").EnableInClassList("away", phase != Phase.End || battle.Won && !Finished);
        bool rewards = root.Q("screen").ClassListContains("reward-stage");
        root.Q("screen").EnableInClassList("inspecting", card >= 0);
        root.Q("rewards").EnableInClassList("away", !rewards || card >= 0);
        for (int i = 0; rewards && i < rewardButtons.Length; i++)
        {
            rewardButtons[i].style.display = i < options.Length ? DisplayStyle.Flex : DisplayStyle.None;
            if (i >= options.Length) continue;
            rewardButtons[i].EnableInClassList("selected", i == picked);
            rewardButtons[i].Q<Label>("kind").text = options[i].Reward.kind switch { RewardKind.Health => "Can", RewardKind.Power => "Güç", RewardKind.Dice => "Zar", _ => "Özel" };
            rewardButtons[i].Q<Label>("title").text = options[i].Reward.title;
            rewardButtons[i].Q<Label>("text").text = options[i].Text;
        }
        ShowTip(tip);
        if (card < 0) return;
        for (int m = 0; m < actions.Length; m++)
        {
            var data = hand[card].moves[m];
            int wait = battle.Cards[card].Wait[m];
            actions[m].Q<Label>("title").text = data.title;
            actions[m].Q(className: "action-icon").style.backgroundImage = data.icon != null ? new StyleBackground(data.icon) : new StyleBackground(StyleKeyword.Null);
            actions[m].Q<Label>("range").text = Range(m);
            actions[m].Q<Label>("wait").text = wait > 0 ? $"{wait} tur sonra" : data.cooldown > 0 ? $"bekleme {data.cooldown}" : "";
            actions[m].SetEnabled(phase == Phase.Reward ? reward != null && run.Fits(reward, card, m) : choosing && battle.CanPlay(card, m));
            actions[m].EnableInClassList("selected", phase == Phase.Target && m == move);
            foreach (MoveKind kind in Enum.GetValues(typeof(MoveKind)))
                actions[m].EnableInClassList(kind.ToString().ToLowerInvariant(), data.kind == kind);
        }
    }

    string Range(int m) => $"{battle.Power(card, m, 1)} - {battle.Power(card, m, battle.Counted(card, Battle.Faces))}";

    // What the player must know about the boss's special rule right now.
    string BossState()
    {
        var lines = new List<string>();
        if (battle.Over) return "";
        if (Boss.openBet) lines.Add($"{(battle.BigBet ? "Büyük bahis" : "Bahis")}: {battle.BossRoll}. Kazanmak için {battle.BossRoll}+ at");
        if (battle.OpenTurns > 0) lines.Add($"Kalkansız: {battle.OpenTurns} tur");
        else if (battle.ShieldHp > 0) lines.Add($"Kalkan: {battle.ShieldHp}");
        if (battle.DuelCard >= 0) lines.Add("Düello: diğer kartlar yarım vurur");
        if (battle.CopiedShield > 0) lines.Add($"Çaldığı kalkan: {battle.CopiedShield}");
        if (battle.PoisonTurns > 0) lines.Add($"Zehirli: {battle.PoisonTurns} tur, tur başına {battle.PoisonDamage}");
        if (battle.MeteorIn >= 0) lines.Add(battle.MeteorIn == 0 ? "Meteor bu tur düşecek" : $"Meteor {battle.MeteorIn} tur sonra düşecek");
        if (battle.HuntBonus > 0) lines.Add($"Avcı İşareti: sonraki saldırın +%{battle.HuntBonus}");
        if (battle.TwinHp > 0) lines.Add($"Cam kopya: {battle.TwinHp} can");
        if (Boss.clockHours > 0) lines.Add($"Gece yarısına {battle.HoursLeft} saat");
        if (Boss.dieMax > 0 && battle.BossRoll > 0) lines.Add($"Son zarı: {battle.BossRoll}");
        if (battle.Raging) lines.Add($"Maske kırık: hasarı x{Boss.rageFactor}");
        return string.Join("\n", lines);
    }

    string CardState(int index)
    {
        var c = battle.Cards[index];
        var lines = new List<string>();
        if (!c.Alive || battle.Over) return "";
        if (c.Blocked > 0) lines.Add($"Oynanamaz: {c.Blocked} tur");
        if (battle.DuelCard == index) lines.Add("Düello");
        if (battle.Pull == index) lines.Add("Boss'u üstüne çekiyor");
        if (c.Focus > 1) lines.Add($"Odaklandı: x{c.Focus}");
        if (c.Pawned > 0) lines.Add($"Rehin: {c.Pawned} can");
        if (c.Marks > 0) lines.Add($"Damga: {c.Marks}");
        if (c.Hourglass > 0) lines.Add($"Kum saati: {c.Hourglass} tur");
        return string.Join("\n", lines);
    }

    void ShowTip(int index)
    {
        tip = index;
        bool show = tip >= 0 && card >= 0 && (phase != Phase.Busy && phase != Phase.End);
        root.Q("tip").EnableInClassList("away", !show);
        if (!show) return;
        root.Q<Label>("tip-text").text = Describe(tip);
    }

    string Describe(int index)
    {
        var data = hand[card].moves[index];
        string range = Range(index);
        string side = $"{battle.Side(card, index, 1)} - {battle.Side(card, index, battle.Counted(card, Battle.Faces))}";
        string effect = data.effect switch
        {
            MoveEffect.Thorns => $"Kendine {range} kalkan alır. Kalkanın bu tur engellediği hasar boss'a geri döner.",
            MoveEffect.LifeArrow => $"Boss'a {range} hasar verir, en yaralı kartını {side} iyileştirir.",
            MoveEffect.Weaken when data.kind == MoveKind.Hex => $"Boss'un bu turki her vuruşu {range} azalır.",
            MoveEffect.Weaken => $"Boss'a {range} hasar verir. Boss'un bu turki her vuruşu {side} azalır.",
            MoveEffect.HunterMark => $"Boss'a {range} hasar verir. Takımın sonraki saldırısı %{data.amount} güçlenir.",
            MoveEffect.DoubleStrike => $"Boss'a {range} hasar verir. Zar {data.amount} veya üstüyse iki kez vurur.",
            MoveEffect.Taunt => $"Boss'a {range} hasar verir. Boss'un sonraki turdaki tek hedefli vuruşu seçtiğin karta gelir.",
            MoveEffect.Focus => $"Kendine {range} kalkan alır. Bu kartın sonraki saldırısı {data.amount} kat vurur, birikmez.",
            MoveEffect.Meteor => $"{data.turns} tur sonra boss'a {range} hasar verir. Kart ölse de düşer.",
            MoveEffect.PoisonedBonus => $"Boss'a {range} hasar verir. Boss zehirliyse {side}.",
            MoveEffect.Poison => $"Boss'a bu tur dahil {data.turns} tur boyunca {range} hasar verir. Birikmez, tekrar atılırsa yenilenir.",
            MoveEffect.BloodPrice => $"Kendi canından {data.amount} öder, boss'a {range} hasar verir. Canı {data.amount} veya altındaysa kullanılamaz.",
            MoveEffect.Challenge => $"Boss'a {range} hasar verir. Boss'un bu turki tek hedefli vuruşu bu karta gelir.",
            MoveEffect.LastStand => $"Boss'a {range} hasar verir. Kartın canı yarının altındaysa {side}.",
            _ => Describe(data.kind, range),
        };
        int wait = battle.Cards[card].Wait[index];
        string cooldown = wait > 0 ? $" {wait} tur sonra yeniden hazır." : data.cooldown > 0 ? $" Kullandıktan sonra {data.cooldown} tur bekler." : "";
        return $"{data.title}: {effect} Zar yüksek gelirse etkisi artar.{cooldown}";
    }

    static string Describe(MoveKind kind, string range) => kind switch
    {
        MoveKind.Damage => $"Boss'a {range} hasar verir.",
        MoveKind.Shield => $"Seçtiğin karta {range} kalkan verir. Kalkan bu turki boss hasarını azaltır, tur sonunda silinir.",
        MoveKind.Heal => $"Seçtiğin kartın canını {range} artırır. Can, kartın en yüksek canını geçmez.",
        _ => $"Yaşayan tüm kartlara {range} kalkan verir. Kalkan bu turki boss hasarını azaltır, tur sonunda silinir.",
    };

    // Playtest record beside the built game: shows who starts a second run unprompted.
    void Log(string line)
    {
        if (Application.isEditor) return;
        File.AppendAllText(Path.Combine(Application.dataPath, "..", "playlog.txt"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | koşu {runs} | {line}\n");
    }
}
