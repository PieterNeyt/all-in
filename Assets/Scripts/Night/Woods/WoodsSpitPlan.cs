// When everybody comes out of the Glutton, in seconds of the film. Bodies are bits by number: first whoever lives, one after the other, then he chews, and whoever was too late comes last.
public readonly struct WoodsSpitPlan
{
    const float First = 3f, Gap = 0.5f, Chews = 1.7f, After = 4.6f;

    readonly int living, late;

    public WoodsSpitPlan(int inside, int lost) => (living, late) = (inside & ~lost, inside & lost);

    public bool HasLate => late != 0;
    public float ChewsFrom => First + WoodsRules.Count(living) * Gap;
    public float FirstOut => living != 0 ? First : ChewsFrom + Chews;
    public float LastOut => HasLate ? ChewsFrom + Chews + (WoodsRules.Count(late) - 1) * Gap : ChewsFrom - Gap;
    public float Lasts => LastOut + After;

    public bool IsLate(int body) => (late >> body & 1) != 0;
    public float OutAt(int body) => IsLate(body) ? ChewsFrom + Chews + WoodsRules.PlaceOf(late, body) * Gap : First + WoodsRules.PlaceOf(living, body) * Gap;
}
