using UnityEngine;

// He cannot keep them: at the end of the throat a muscle holds everybody back, it squeezes, he gags, and one after the other they fly out over his tongue into the mud. The first seconds of the Silence, through your own eyes.
// After WoodsThroat, because it takes over his flesh and his jaw for so long.
public class WoodsSpew : WoodsPart
{
    // Along z: how far anybody can crawl, where the muscle is, and from where the way out goes up.
    public const float Waits = -2.6f;
    public const float Gate = -1.3f, GateHigh = 0.7f;
    // Seconds in the Silence: he gags, how long a flight takes, how long after each other they go, and when everything is shut.
    public const float Gags = 1.3f, Flies = 1.05f, Apart = 0.35f, Shut = 4.1f;
    // After the flight: until you slid to a stop, until you get up, and until you stand.
    const float Slides = 0.5f, Lies = 0.65f, Rises = 0.75f;
    const float Pressed = -2f, Lips = 1.2f, LipsHigh = 0.82f, Throws = 0.65f, Lands = 4.3f, SlidesFar = 0.6f, Lying = 0.22f, Beside = 0.95f, Behind = 0.3f;
    // Degrees.
    const float Rolls = 16f, NoseDown = 34f;
    // How far his jaw drops below wide open, and how hard the flesh presses.
    const float Drops = 0.25f, Tight = 0.75f;
    static readonly int Gulp = Shader.PropertyToID("_WoodsGulp"), EyeId = Shader.PropertyToID("_WoodsEye");

    public WoodsThroat Throat;
    public SkinnedMeshRenderer Muscle;
    // Behind the muscle, and out of his open mouth over the ground.
    public Light Glow, Spill;

    WoodsSlime slime;
    float glow, spill, wait = -1f;
    Vector3 from, lands;
    bool isMine, hasGone, hasLanded;

    static Player Mine => Crew.Now.Mine;
    static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);

    void Awake()
    {
        (glow, spill) = (Glow.intensity, Spill.intensity);
        slime = new WoodsSlime(transform);
    }

    // How far his mouth stands open: he retches twice before it comes, and shuts it behind the last one.
    public static float Open(float since)
    {
        float retches = 0.14f * (Bell(since - 0.55f) + Bell(since - 0.95f));
        return Mathf.Clamp01(retches + Ease((since - Gags + 0.1f) / 0.22f) * (1f - Ease((since - 3.25f) / (Shut - 3.25f))));
    }

    static float Bell(float t) => Mathf.Exp(-t * t * 120f);

    public override void Show(WoodsMoment now)
    {
        bool isSpitting = now.Stage == WoodsStage.Silence && now.Since < Shut;
        ShowFlesh(now, isSpitting);
        if (now.Stage == WoodsStage.Throat && Woods.Now.PlaceOf(Crew.Now.Me) >= 0) Remember();
        if (now.Stage == WoodsStage.Silence && !hasGone && wait >= 0f) Take();
        if (isMine && now.Stage != WoodsStage.Silence) GiveBack();
        if (isMine) Fly(now);
        slime.Show(hasGone && now.Stage == WoodsStage.Silence ? now.Since - wait - Gags - 0.12f : -1f, now.Calm);
    }

    public override void Leave()
    {
        GiveBack();
        (hasGone, hasLanded, wait) = (false, false, -1f);
        Muscle.gameObject.SetActive(false);
        Glow.enabled = Spill.enabled = false;
        slime?.Show(-1f, 0f);
    }

    // ---- His flesh

    void ShowFlesh(WoodsMoment now, bool isSpitting)
    {
        bool isThere = now.Stage == WoodsStage.Throat || isSpitting;
        if (Muscle.gameObject.activeSelf != isThere) Muscle.gameObject.SetActive(isThere);
        Glow.enabled = isThere;
        Spill.enabled = isSpitting;
        if (!isThere) return;
        float open = isSpitting ? Open(now.Since) : 0f, trembles = 0.05f * now.Calm * Mathf.Sin(now.Since * 31f) * (isSpitting ? 1f - open : 0.35f);
        Muscle.SetBlendShapeWeight(0, 100f * Mathf.Clamp01(open + 0.05f + 0.04f * Mathf.Sin(now.Since * 2.7f) + trembles));
        Glow.intensity = glow * (0.75f + 0.25f * Mathf.Sin(now.Since * 5.4f)) * (1f - 0.7f * open);
        Spill.intensity = spill * open;
        if (!isSpitting) return;
        Throat.Jaw.localPosition += Vector3.down * (Drops * open);
        // The wave stays right behind you and goes along: it shuts, and that is what pushes.
        float squeeze = Tight * Mathf.Lerp(0.5f, 1f, now.Calm) * Ease(now.Since / 0.4f) * (1f - Ease((now.Since - 2.4f) / 0.6f));
        Shader.SetGlobalVector(Gulp, new Vector4(Mathf.Min(now.Eye.z - 1f, Gate - 1.6f), squeeze, Mathf.Repeat(now.Since, 1.15f), WoodsTimes.Throat + now.Since));
        Throat.Near.intensity *= 1f - Ease((now.Eye.z - Lips) / 2f);
    }

    // ---- Your own body

    void Remember()
    {
        from = transform.InverseTransformPoint(Mine.transform.position);
        int place = Woods.Now.PlaceOf(Crew.Now.Me), count = Woods.Now.RootCount;
        wait = place * Apart;
        // Alone he falls in the middle of the pool.
        lands = new Vector3(count == 1 ? 0.35f : (place - (count - 1) / 2f) * Beside, 0f, Lands + 0.5f * (place % 2));
    }

    void Take()
    {
        (isMine, hasGone, hasLanded, Mine.HasControl) = (true, true, false, false);
        Mixer.Here.Play("Woods gulp", Mine.transform.position, 1f);
    }

    void GiveBack()
    {
        if (!isMine) return;
        isMine = false;
        Mine.EyeAt = null;
        Mine.HasControl = !Night.Now.IsDead(Crew.Now.Me) && !Hunter.Now.HoldsMe;
    }

    void Fly(WoodsMoment now)
    {
        float since = now.Since, flies = since - Gags - wait, lies = flies - Flies;
        Vector3 eye = EyeAt(since, flies, lies);
        // Which way he looks: into the slit, up at the trees, into the mud, and then slowly at where he is.
        float t = Mathf.Clamp01(flies / Flies), up = flies < 0f ? 2f : Mathf.Lerp(2f, 14f, Ease(t * 2.2f)) - (14f + NoseDown) * Ease((t - 0.55f) / 0.45f) * Mathf.Lerp(0.5f, 1f, now.Calm);
        float roll = Rolls * now.Calm * Mathf.Sin(Mathf.PI * t) * (lands.x < 0f ? 1f : -1f);
        if (flies < 0f) eye += new Vector3(Mathf.PerlinNoise1D(since * 17f) - 0.5f, Mathf.PerlinNoise1D(since * 19f + 5f) - 0.5f, 0f) * (0.035f * now.Calm);
        if (flies >= 0f && flies - now.Delta < 0f) Mixer.Here.Play("Woods spits", transform.TransformPoint(eye), 1f);
        if (lies >= 0f && !hasLanded)
        {
            hasLanded = true;
            Mixer.Here.Play("Woods wet", transform.TransformPoint(eye), 1f);
        }
        float turn = transform.eulerAngles.y;
        if (lies < Lies)
        {
            if (lies > 0f) up = Mathf.Lerp(up, 4f, Ease(lies / Lies)) + 5f * now.Calm * Mathf.Exp(-9f * lies) * Mathf.Sin(lies * 26f);
            Mine.EyeAt = transform.TransformPoint(eye);
            Mine.Place(transform.TransformPoint(new Vector3(eye.x, Mathf.Max(0.03f, eye.y - 0.5f), eye.z - Behind)), turn, up);
            Mine.Eye.rotation *= Quaternion.Euler(0f, 0f, roll);
            Shader.SetGlobalVector(EyeId, eye);
            return;
        }
        // On his own feet again: the body stands up by itself, and his eyes come along more slowly.
        float stands = Ease((lies - Lies) / Rises);
        Vector3 place = Mine.transform.position;
        Mine.EyeAt = Vector3.Lerp(transform.TransformPoint(eye), place + Vector3.up * Mine.EyeHeight, stands);
        Mine.Move(Vector2.zero, false, false, now.Delta);
        if (stands >= 1f) GiveBack();
    }

    // One line through the middle of everything that opens.
    Vector3 EyeAt(float since, float flies, float lies)
    {
        Vector3 start = new Vector3(from.x, 0.55f, from.z), pressed = new Vector3(0.4f * from.x, 0.66f, Pressed);
        // Pushed in three jerks.
        if (flies < 0f) return Vector3.Lerp(start, pressed, (Ease(since / 0.4f) + Ease((since - 0.42f) / 0.35f) + Ease((since - 0.82f) / 0.35f)) / 3f);
        float t = Mathf.Clamp01(flies / Flies), z = Mathf.Lerp(Pressed, lands.z, Mathf.Pow(t, 1.25f));
        float slid = SlidesFar * (1f - Mathf.Pow(1f - Mathf.Clamp01(lies / Slides), 2f));
        if (z < Lips) return new Vector3(pressed.x * (1f - Ease((z - Pressed) / (Gate - 0.3f - Pressed))), Mathf.Lerp(pressed.y, LipsHigh, Ease((z - Pressed) / 2.2f)), z);
        float beyond = z - Lips, all = lands.z - Lips, falls = (LipsHigh - Lying + Throws * all) / (all * all);
        return new Vector3(lands.x * beyond / all, LipsHigh + Throws * beyond - falls * beyond * beyond, z + slid);
    }
}
