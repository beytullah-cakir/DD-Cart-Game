using DG.Tweening;
using UnityEngine;
using UnityEngine.UIElements;

/// <summary>HP bar of a card or the boss. Losing HP drains the bar while the card shakes and flashes. A shield is a blue part after the HP.</summary>
public class HpBar
{
    const float DrainSeconds = 0.45f, TrailDelay = 0.3f, TrailSeconds = 0.55f;
    const float ShakePixels = 16f, FlashSeconds = 0.12f;
    const int ShakesPerSecond = 22;

    readonly VisualElement card, fill, trail, shieldFill;
    readonly Label text;
    readonly int max;
    int hp, shield;
    float shown, trailShown, shieldShown;
    Sequence tween;

    public HpBar(VisualElement card, VisualElement fill, VisualElement trail, Label text, int max)
    {
        this.card = card;
        this.fill = fill;
        this.trail = trail;
        shieldFill = fill.parent.Q(className: "shield-fill");
        this.text = text;
        this.max = max;
    }

    /// <summary>Shows the HP at once, without animation.</summary>
    public void Set(int value)
    {
        Stop();
        hp = value;
        shield = 0;
        shown = trailShown = value;
        shieldShown = 0;
        Draw();
    }

    /// <summary>Animates to the new HP and shield.</summary>
    public void Show(int value, int newShield = 0)
    {
        if (value == hp && newShield == shield) return;

        Stop();
        bool hurt = value < hp;
        hp = value;
        shield = newShield;
        tween = DOTween.Sequence();
        tween.Append(DOTween.To(() => shown, v => { shown = v; Draw(); }, value, DrainSeconds).SetEase(Ease.OutCubic));
        tween.Join(DOTween.To(() => shieldShown, v => { shieldShown = v; Draw(); }, newShield, DrainSeconds).SetEase(Ease.OutCubic));
        if (!hurt)
        {
            tween.AppendCallback(() => { trailShown = shown; Draw(); });
            return;
        }

        tween.Insert(TrailDelay, DOTween.To(() => trailShown, v => { trailShown = v; Draw(); }, value, TrailSeconds).SetEase(Ease.InOutQuad));
        var offset = Vector3.zero;
        float seconds = TrailDelay + TrailSeconds;
        tween.Insert(0, DOTween.Shake(() => offset, v => { offset = v; Move(v); }, seconds, ShakePixels, ShakesPerSecond));
        card.AddToClassList("flash");
        tween.InsertCallback(FlashSeconds, () => card.RemoveFromClassList("flash"));
        tween.OnComplete(() => Move(Vector3.zero));
    }

    /// <summary>Ends the running animation and puts the card back in place.</summary>
    public void Stop()
    {
        tween?.Kill();
        tween = null;
        card.RemoveFromClassList("flash");
        Move(Vector3.zero);
    }

    void Move(Vector3 offset)
    {
        card.style.translate = fill.parent.style.translate = new Translate(offset.x, offset.y);
    }

    void Draw()
    {
        // A shield that does not fit beside the HP shrinks the scale, so it shows on a full card too.
        float full = Mathf.Max(max, shown + shieldShown);
        text.text = $"{Mathf.RoundToInt(shown)} / {max}" + (shield > 0 ? $"   +{shield} kalkan" : "");
        fill.style.width = shieldFill.style.left = Length.Percent(100f * shown / full);
        shieldFill.style.width = Length.Percent(100f * shieldShown / full);
        trail.style.width = Length.Percent(100f * trailShown / full);
    }
}
