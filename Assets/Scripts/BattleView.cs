using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>Shows a <see cref="Battle"/> and sends the player's choices to it.</summary>
[RequireComponent(typeof(UIDocument))]
public class BattleView : MonoBehaviour
{
    enum Phase { Pick, Target, Busy, End }

    [SerializeField] CardData[] cards;
    [Tooltip("Fought in this order. Beating the last one ends the game.")]
    [SerializeField] BossData[] bosses;
    [SerializeField] D20 die;
    [SerializeField] float readSeconds = 1.2f;

    Battle battle;
    Phase phase;
    int card = -1, move = -1, tip = -1, runs, stage;
    int[] lost; // damage each card took in the last boss turn
    VisualElement root;
    VisualElement[] slots;
    Button[] actions;
    HpBar bossBar;
    HpBar[] bars;

    BossData Boss => bosses[stage];
    bool Finished => battle.Won && stage == bosses.Length - 1;

    void OnEnable()
    {
        root = GetComponent<UIDocument>().rootVisualElement;
        root.pickingMode = PickingMode.Ignore;
        slots = root.Query(className: "slot").ToList().ToArray();
        actions = root.Query<Button>(className: "action").ToList().ToArray();
        bars = slots.Select((s, i) => new HpBar(s.Q("card"), s.Q("fill"), s.Q("trail"), s.Q<Label>("hp"), cards[i].maxHp)).ToArray();
        for (int i = 0; i < slots.Length; i++)
        {
            int index = i;
            slots[i].Q<Button>("card").clicked += () => PickCard(index);
            slots[i].Q("card").style.backgroundImage = cards[i].art;
        }
        for (int i = 0; i < actions.Length; i++)
        {
            int index = i;
            actions[i].clicked += () => PickMove(index);
        }
        // On the row, not on the buttons: a waiting move is disabled and gets no events of its own.
        root.Q("actions").RegisterCallback<PointerOverEvent>(e => ShowTip(Array.FindIndex(actions, a => a == e.target || a.Contains((VisualElement)e.target))));
        root.Q("actions").RegisterCallback<PointerOutEvent>(_ => ShowTip(-1));
        root.Q<Button>("restart").clicked += Continue;
        NewRun();
    }

    void OnDisable()
    {
        bossBar?.Stop();
        foreach (var bar in bars) bar.Stop();
    }

    void Continue()
    {
        if (!battle.Won || Finished) { NewRun(); return; }
        stage++;
        StartBattle();
    }

    void NewRun()
    {
        runs++;
        stage = 0;
        StartBattle();
    }

    // Every battle starts with full HP and no cooldowns.
    void StartBattle()
    {
        StopAllCoroutines();
        root.Q("boss").style.backgroundImage = Boss.art;
        root.Q<Label>("boss-name").text = Boss.title;
        root.Q<Label>("boss-rule").text = Boss.rule;
        bossBar?.Stop();
        bossBar = new HpBar(root.Q("boss"), root.Q("boss-fill"), root.Q("boss-trail"), root.Q<Label>("boss-hp"), Boss.maxHp);
        battle = new Battle(cards, Boss, new System.Random());
        card = move = -1;
        lost = new int[cards.Length];
        phase = Phase.Pick;
        bossBar.Set(battle.BossHp);
        for (int i = 0; i < bars.Length; i++) bars[i].Set(battle.Cards[i].Hp);
        Say("Bir kart seç");
        Log($"BAŞLADI {Boss.name}");
        Refresh();
    }

    void PickCard(int index)
    {
        if (!battle.Cards[index].Alive) return;
        if (phase == Phase.Pick && !battle.CanAct(index)) { Say("Bu kart bu tur oynanamaz"); return; }
        if (phase == Phase.Target) StartCoroutine(Resolve(index));
        else if (phase == Phase.Pick) { card = index; Say("Bir hamle seç"); Refresh(); }
    }

    void PickMove(int index)
    {
        if (phase != Phase.Pick && phase != Phase.Target || card < 0 || !battle.CanPlay(card, index)) return;
        move = index;
        if (cards[card].moves[index].NeedsTarget)
        {
            phase = Phase.Target;
            Say("Hedef kartı seç");
            Refresh();
        }
        else StartCoroutine(Resolve(card));
    }

    IEnumerator Resolve(int target)
    {
        var data = cards[card].moves[move];
        phase = Phase.Busy;
        lost = new int[cards.Length];
        Say(data.title + "...");
        Refresh();

        int roll = battle.Roll();
        yield return die.RollTo(roll);
        int counted = battle.Counted(card, roll);
        int power = battle.Play(card, move, target, roll);
        string unit = data.kind == MoveKind.Damage ? "hasar" : data.kind == MoveKind.Heal ? "iyileştirme" : "kalkan";
        Say($"{data.title}: {power} {unit}", $"x{cards[card].Multiplier(counted):0.00}");
        Log($"tur {battle.Turn} | {cards[card].name} | {data.title} | zar {roll} | {power}");
        // The move is done: the hand goes back to its resting state. A clicked button keeps its focus border otherwise.
        card = -1;
        root.focusController.focusedElement?.Blur();
        Refresh();
        yield return new WaitForSeconds(readSeconds);

        if (!battle.Over)
        {
            int turn = battle.Turn;
            lost = battle.BossTurn();
            // There is no new move when the big bet already ended the battle.
            string attack = battle.Won ? "Büyük bahis" : battle.LastMove.title;
            string notes = string.Concat(battle.Notes.Select(n => ". " + n));
            Say($"{attack}: " + (lost.Sum() == 0 ? "hasar yok" : $"{lost.Sum()} hasar aldın") + notes);
            Log($"tur {turn} | boss | {attack} | {lost.Sum()}{notes}");
            phase = battle.Over ? Phase.End : Phase.Pick;
        }
        if (battle.Over)
        {
            phase = Phase.End;
            Say(Finished ? "Salonun Sahibi yenildi. Oyun bitti!" : battle.Won ? $"{Boss.title} yenildi!" : battle.Cards.Any(c => c.Alive) ? "Gece yarısı oldu, kaybettin" : "Kaybettin");
            root.Q<Button>("restart").text = battle.Won && !Finished ? "Sıradaki boss" : "Yeni koşu";
            Log($"{(battle.Won ? "KAZANDI" : "KAYBETTİ")} {Boss.name} | tur {battle.Turn} | boss canı {battle.BossHp}");
        }
        Refresh();
        yield return new WaitForSeconds(readSeconds);

        // The next move takes longer than this wait, so its own damage marks are never cleared here.
        lost = new int[cards.Length];
        Refresh();
    }

    void Say(string message, string multiplier = "")
    {
        root.Q<Label>("message").text = message;
        root.Q<Label>("multiplier").text = multiplier;
    }

    void Refresh()
    {
        bool choosing = phase == Phase.Pick || phase == Phase.Target;
        root.Q<Label>("turn").text = $"Boss {stage + 1}/{bosses.Length}, tur {battle.Turn}";
        root.Q<Label>("boss-state").text = BossState();
        bossBar.Show(battle.BossHp);

        for (int i = 0; i < slots.Length; i++)
        {
            var c = battle.Cards[i];
            var button = slots[i].Q("card");
            button.SetEnabled(true);
            button.EnableInClassList("dead", !c.Alive);
            button.EnableInClassList("hit", lost[i] > 0);
            button.EnableInClassList("choosable", phase == Phase.Target && c.Alive);
            button.EnableInClassList("selected", phase != Phase.Target && i == card);
            slots[i].EnableInClassList("raised", c.Alive && (phase == Phase.Target || i == card && phase != Phase.End));
            slots[i].EnableInClassList("dimmed", phase != Phase.Target && (card >= 0 && i != card || c.Blocked > 0));
            slots[i].EnableInClassList("fallen", !c.Alive);
            slots[i].Q<Label>("lost").text = lost[i] > 0 ? $"-{lost[i]}" : "";
            slots[i].Q<Label>("state").text = CardState(i);
            bars[i].Show(c.Hp, c.Shield > 0 ? $"   +{c.Shield} kalkan" : "");
        }

        // The middle of the table shows the move cards while choosing, then the die, then the restart button.
        if (choosing || phase == Phase.End) die.Hide();
        root.Q("actions").EnableInClassList("away", card < 0 || !choosing);
        root.Q("restart").EnableInClassList("away", phase != Phase.End);
        ShowTip(tip);
        if (card < 0) return;
        for (int m = 0; m < actions.Length; m++)
        {
            var data = cards[card].moves[m];
            int wait = battle.Cards[card].Wait[m];
            actions[m].Q<Label>("title").text = data.title;
            actions[m].Q(className: "action-icon").style.backgroundImage = data.icon != null ? new StyleBackground(data.icon) : new StyleBackground(StyleKeyword.Null);
            actions[m].Q<Label>("range").text = Range(m);
            actions[m].Q<Label>("wait").text = wait > 0 ? $"{wait} tur sonra" : data.cooldown > 0 ? $"bekleme {data.cooldown}" : "";
            actions[m].SetEnabled(choosing && battle.CanPlay(card, m));
            actions[m].EnableInClassList("selected", phase == Phase.Target && m == move);
            foreach (MoveKind kind in Enum.GetValues(typeof(MoveKind)))
                actions[m].EnableInClassList(kind.ToString().ToLowerInvariant(), data.kind == kind);
        }
    }

    string Range(int m) => $"{cards[card].Power(m, 1)} - {cards[card].Power(m, battle.Counted(card, Battle.Faces))}";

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
        if (c.Pawned > 0) lines.Add($"Rehin: {c.Pawned} can");
        if (c.Marks > 0) lines.Add($"Damga: {c.Marks}");
        if (c.Hourglass > 0) lines.Add($"Kum saati: {c.Hourglass} tur");
        return string.Join("\n", lines);
    }

    void ShowTip(int index)
    {
        tip = index;
        bool show = tip >= 0 && card >= 0 && (phase == Phase.Pick || phase == Phase.Target);
        root.Q("tip").EnableInClassList("away", !show);
        if (!show) return;
        root.Q<Label>("tip-text").text = Describe(tip);
    }

    string Describe(int index)
    {
        var data = cards[card].moves[index];
        string range = Range(index);
        string effect = data.kind switch
        {
            MoveKind.Damage => $"Boss'a {range} hasar verir.",
            MoveKind.Shield => $"Seçtiğin karta {range} kalkan verir. Kalkan bu turki boss hasarını azaltır, tur sonunda silinir.",
            MoveKind.Heal => $"Seçtiğin kartın canını {range} artırır. Can, kartın en yüksek canını geçmez.",
            _ => $"Yaşayan tüm kartlara {range} kalkan verir. Kalkan bu turki boss hasarını azaltır, tur sonunda silinir.",
        };
        int wait = battle.Cards[card].Wait[index];
        string cooldown = wait > 0 ? $" {wait} tur sonra yeniden hazır." : data.cooldown > 0 ? $" Kullandıktan sonra {data.cooldown} tur bekler." : "";
        return $"{data.title}: {effect} Zar yüksek gelirse etkisi artar.{cooldown}";
    }

    // Playtest record beside the built game: shows who starts a second run unprompted.
    void Log(string line)
    {
        if (Application.isEditor) return;
        File.AppendAllText(Path.Combine(Application.dataPath, "..", "playlog.txt"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} | koşu {runs} | {line}\n");
    }
}
