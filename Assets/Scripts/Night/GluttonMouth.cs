using System;
using UnityEngine;

// The Glutton breathes, chews and drools, and eats, spits and sleeps when GluttonFeed says so. His face follows from one time, so every computer shows the same; only the slime goes its own way.
public class GluttonMouth : MonoBehaviour
{
    // Of the mesh, in this order.
    public enum Shape { Jaw, Left, Stretch, Upper, Lower, Sneer, Funnel, Close, Press, Rear, Gape }

    // A place on his face, and where every shape takes it.
    [Serializable]
    public struct Place
    {
        public Vector3 At;
        public Vector3[] Moves;
    }

    // What he does besides being hungry. Meal: seconds since something was thrown at him. Full: seconds since he had enough, and Shut: since he shut his mouth behind everybody; below 0 when he had or did not.
    public struct Doing
    {
        public float Meal, Full, Shut;
        public bool IsBad;
        public static readonly Doing Nothing = new Doing { Meal = Long, Full = -1f, Shut = -1f };
    }

    // A pose of his face at a moment.
    public class Key
    {
        public float At;
        public float[] Pose;
        public Key(float at, float[] pose) => (At, Pose) = (at, pose);
    }

    public const float Round = 9f;
    // Of a meal: when it is in, how long he is busy with something good or bad, when he lets the bad thing go, and when the lump in his gullet comes and is gone.
    public const float Shuts = 0.62f, Eats = 3.6f, Spits = 3f, LetsGo = 1.98f, LumpFrom = 2.85f, LumpTo = 5.1f;
    const float Breath = 4.5f, ChewFrom = 4.7f, ChewEvery = 0.78f, SwallowAt = 7.35f, Long = 1000f, Swallows = 2.5f, Gags = 1.45f, Sleeps = 3f, Screams = 0.5f, Snaps = 0.3f, Carries = 4f;
    // After he had enough: from when his jaw lies on the floor.
    public const float Gapes = 5.4f;
    const int Chews = 3, Beats = 8, Tears = 5;
    static readonly float[] MealChews = { 1.1f, 1.7f, 2.25f };

    public static float[] Pose(float jaw, float left, float stretch, float upper, float lower, float sneer, float funnel, float close, float press, float rear, float gape = 0f) => new[] { jaw, left, stretch, upper, lower, sneer, funnel, close, press, rear, gape };
    public static readonly float[] Open = Pose(1f, 0f, 0.3f, 0.95f, 0.85f, 1f, 0f, 0f, 0f, 1f), Shut = Pose(0.06f, 0f, 0.1f, 0.1f, 0.05f, 0.35f, 0.15f, 0.05f, 0.2f, -0.2f), Gulp = Pose(0.1f, 0f, 0.1f, 0.03f, 0.03f, 0.25f, 0f, 0f, 0.15f, -0.4f),
        Sick = Pose(0.1f, 0.4f, 0.5f, 0.5f, 0f, 1f, 0.15f, 0f, 0.4f, 0.5f), SickToo = Pose(0.16f, -0.4f, 0.4f, 0.6f, 0.1f, 1f, 0.05f, 0f, 0.3f, 0.7f), Heave = Pose(1f, 0f, 0.1f, 0.6f, 0.95f, 0.8f, 0.45f, 0f, 0f, -0.3f),
        Belch = Pose(0.75f, 0f, 0.05f, 0.35f, 0.5f, 0.5f, 0.5f, 0f, 0f, 0.7f), Sinks = Pose(0.4f, 0f, 0.05f, 0.2f, 0.3f, 0.15f, 0.1f, 0f, 0f, 0.1f), Asleep = Pose(0.07f, 0f, 0f, 0f, 0.03f, 0f, 0.05f, 0.03f, 0f, -0.15f),
        Scream = Pose(1f, 0f, 0.25f, 1f, 1f, 1f, 0.25f, 0f, 0f, 1f), Way = Pose(1f, 0f, 0.2f, 0.9f, 0.6f, 0.8f, 0f, 0f, 0f, 0.9f, 1f);
    public static float[] Bite(float way) => Pose(0.65f, 0.5f * way, 0.25f, 0.6f, 0.5f, 0.7f, 0f, 0f, 0f, 0.3f);

    static readonly Key[]
        Tasty = { new Key(0.2f, Open), new Key(0.56f, Open), new Key(0.68f, Shut), new Key(0.92f, Bite(1f)), new Key(1.22f, Shut), new Key(1.5f, Bite(-0.8f)), new Key(1.8f, Shut), new Key(2.05f, Bite(0.6f)), new Key(2.35f, Shut), new Key(2.6f, Gulp), new Key(3.3f, Gulp) },
        Nasty = { new Key(0.2f, Open), new Key(0.56f, Open), new Key(0.68f, Shut), new Key(0.92f, Bite(1f)), new Key(1.2f, Shut), new Key(1.45f, Sick), new Key(1.62f, SickToo), new Key(1.8f, Sick), new Key(1.96f, Heave), new Key(2.35f, Heave), new Key(2.7f, Shut) },
        Enough = { new Key(0f, Gulp), new Key(0.25f, Belch), new Key(1f, Belch), new Key(1.5f, Sinks), new Key(Sleeps, Asleep) },
        Opening = { new Key(0f, Gulp), new Key(0.3f, Gulp), new Key(Screams, Scream), new Key(2.5f, Scream), new Key(Gapes, Way) };

    public SkinnedMeshRenderer Face;
    public Transform Roots;
    public Place[] Ends;
    public GluttonSlime Slime;
    public GluttonStone Stone;

    [NonSerialized] public Doing Now = Doing.Nothing;
    // How bright the cracks are, and how large the lump is that he swallows.
    [NonSerialized] public float Share, Lump = 1f;
    // What a film makes of his face, and how far it is. After the last key he goes on by himself. Null without a film.
    [NonSerialized] public Key[] Film;
    [NonSerialized] public float FilmAt;

    readonly float[] now = new float[11], act = new float[11];
    Room room;
    float last, lastMeal = Long, lastFull = -1f, lastShut = -1f;

    // The same on every computer.
    static float Clock => (float)(GeraldSenses.Clock % Round);
    bool IsAwake => Now.Full < 0f;
    bool IsAsleep => Now.Shut >= 0f;

    void Start()
    {
        room = GetComponentInParent<Room>();
        last = Clock;
        if (Mixer.Here != null) Mixer.Here.Prepare(new[] { "Glutton breathes in", "Glutton breathes out", "Glutton chews", "Glutton stretches", "Glutton drips", "Glutton heart", "Glutton swallows", "Glutton gags", "Glutton burps", "Glutton snores", "Glutton screams" });
        Slime.Landed = at => { if (Mixer.Here != null && IsHeard) Mixer.Here.Play("Glutton drips", transform.TransformPoint(at), 0.5f); };
    }

    void OnDestroy() => Stone.Forget();

    void LateUpdate()
    {
        float time = Clock;
        if (room == null || room.IsShown)
        {
            Show(time, Now, Time.deltaTime);
            Stone.Swallow(Now.IsBad || Now.Meal < LumpFrom || Now.Meal > LumpTo ? -1f : (Now.Meal - LumpFrom) / (LumpTo - LumpFrom), Lump);
            Stone.Glow(Share, 0.5f + 0.5f * Mathf.Sin(time * 2f * Mathf.PI / Breath));
        }
        else Stone.Lamp.enabled = false;
        if (Mixer.Here != null) Sound(time);
        (last, lastMeal, lastFull, lastShut) = (time, Now.Meal, Now.Full, Now.Shut);
    }

    void Sound(float time)
    {
        if (Now.Meal < (Now.IsBad ? Spits : Eats)) Meal();
        else if (IsAwake) Hunger(time);
        if (!IsAwake && !IsAsleep) Gape(time);
        if (IsAsleep)
        {
            if (lastShut < 0.05f && Now.Shut >= 0.05f && Now.Shut < 1f) Say("Glutton burps", 1f);
            if (Film == null && Now.Shut > Sleeps - 0.5f && (Passed(time, 0.05f) || Passed(time, Breath))) Say("Glutton snores", 0.9f);
        }
        for (int i = 0; i < Beats; i += IsAsleep ? 2 : 1) if (Passed(time, (i + 0.2f) * Round / Beats)) Near("Glutton heart", 0.6f);
    }

    // He screams, and then something tears with every hand that his jaw goes down.
    void Gape(float time)
    {
        if (lastFull < Screams && Now.Full >= Screams && Now.Full < Gapes) Say("Glutton screams", 1f);
        for (int i = 0; i < Tears; i++)
        {
            float when = Mathf.Lerp(2.6f, Gapes - 0.3f, i / (Tears - 1f));
            if (lastFull < when && Now.Full >= when && Now.Full < Gapes) Near("Glutton stretches", 1f);
        }
        if (Now.Full < Gapes) return;
        if (Passed(time, 0.05f)) Near("Glutton breathes in", 0.9f);
        if (Passed(time, Breath / 2f)) Say("Glutton breathes out", 1f);
    }

    void Meal()
    {
        bool IsNow(float when) => lastMeal < when && Now.Meal >= when || lastMeal > Now.Meal && Now.Meal >= when;
        if (IsNow(0f)) Near("Glutton stretches", 0.8f);
        if (IsNow(Shuts)) Say("Glutton chews", 1f);
        if (Now.IsBad)
        {
            if (IsNow(Gags)) Say("Glutton gags", 1f);
            return;
        }
        foreach (float chew in MealChews) if (IsNow(chew)) Say("Glutton chews", 1f);
        if (IsNow(Swallows)) Say("Glutton swallows", 1f);
    }

    void Hunger(float time)
    {
        if (Passed(time, 0.05f)) Near("Glutton breathes in", 0.8f);
        if (Passed(time, Breath / 2f)) Say("Glutton breathes out", 1f);
        // What was left of his breath comes after the swallow.
        if (Passed(time, SwallowAt + 0.8f)) Near("Glutton breathes out", 0.5f);
        if (Passed(time, ChewFrom - 0.1f) || Passed(time, SwallowAt + 0.6f)) Near("Glutton stretches", 0.7f);
        for (int i = 0; i < Chews; i++) if (Passed(time, ChewFrom + (i + 0.35f) * ChewEvery)) Say("Glutton chews", 0.9f);
        if (Passed(time, SwallowAt)) Say("Glutton swallows", 1f);
    }

    Vector3 Inside => transform.TransformPoint(On(Ends[0]));

    // Never through a wall or a shut door: he has to be found by chance.
    public bool IsHeard => room == null || House.Now == null || House.Now.Here == NightRing.Glutton || room.IsShown && House.Now.IsJoined(NightRing.Glutton, House.Now.Here);

    void Near(string sound, float loud)
    {
        if (IsHeard) Mixer.Here.Play(sound, Inside, loud);
    }

    void Say(string sound, float loud)
    {
        if (IsHeard) Mixer.Here.Play(sound, Inside, loud).minDistance = Carries;
    }

    bool Passed(float time, float when) => (last <= time ? last < when && time >= when : last < when || time >= when);

    void Set(Shape shape, float part) => now[(int)shape] = part;

    public void Show(float time, float delta) => Show(time, Doing.Nothing, delta);

    public void Show(float time, Doing doing, float delta)
    {
        Hungry(time);
        float busy = doing.IsBad ? Spits : Eats;
        if (doing.Meal < busy)
        {
            Take(doing.IsBad ? Nasty : Tasty, doing.Meal);
            Blend(Mathf.SmoothStep(0f, 1f, doing.Meal / 0.18f) * Mathf.SmoothStep(0f, 1f, (busy - doing.Meal) / 0.4f));
        }
        float turn = Mathf.Repeat(time, Breath) / Breath, air = turn < 0.45f ? Mathf.SmoothStep(0f, 1f, turn / 0.45f) : Mathf.SmoothStep(1f, 0f, (turn - 0.45f) / 0.45f);
        if (doing.Full >= 0f)
        {
            Take(Opening, doing.Full);
            // His whole head shakes along, and the jaw that lies there goes on breathing.
            float screams = Mathf.Clamp01((doing.Full - Screams) * 5f) * Mathf.Clamp01((2.8f - doing.Full) * 3f), open = act[(int)Shape.Gape];
            act[(int)Shape.Left] += 0.12f * screams * Mathf.Sin(doing.Full * 23f);
            act[(int)Shape.Jaw] -= 0.08f * screams * Mathf.Abs(Mathf.Sin(doing.Full * 31f));
            act[(int)Shape.Rear] -= 0.35f * open * air;
            act[(int)Shape.Stretch] += 0.15f * open * air;
            Blend(Mathf.SmoothStep(0f, 1f, doing.Full / 0.18f));
        }
        float asleep = Mathf.SmoothStep(0f, 1f, (doing.Shut - 1f) / (Sleeps - 1f));
        if (doing.Shut >= 0f)
        {
            Take(Enough, doing.Shut);
            // His lips flap while it goes out.
            float flaps = turn > 0.5f ? air * Mathf.Sin(time * 34f) : 0f, shakes = Mathf.Clamp01(1f - Mathf.Abs(doing.Shut - 0.65f) / 0.45f) * Mathf.Sin(doing.Shut * 41f);
            act[(int)Shape.Jaw] += asleep * 0.13f * air + 0.06f * shakes;
            act[(int)Shape.Upper] += asleep * 0.07f * (1f + flaps) * air;
            act[(int)Shape.Funnel] += asleep * 0.12f * (1f - air) + 0.12f * shakes;
            act[(int)Shape.Rear] += asleep * 0.3f * air;
            Blend(Mathf.SmoothStep(0f, 1f, doing.Shut / Snaps));
        }
        if (Film != null)
        {
            Take(Film, FilmAt);
            Blend(1f - Mathf.SmoothStep(0f, 1f, FilmAt - Film[Film.Length - 1].At));
        }
        for (int i = 0; i < now.Length; i++) Face.SetBlendShapeWeight(i, now[i] * 100f);
        // His heart, in what he grew into the wall. Half as fast in his sleep.
        float Beat(int beats) => Mathf.Pow(Mathf.Max(0f, Mathf.Sin(time * 2f * Mathf.PI * beats / Round)), 6f);
        Roots.localScale = new Vector3(1f, 1f, 1f + 0.22f * Mathf.Lerp(Beat(Beats), Beat(Beats / 2), asleep));
        Slime.Show(delta, i => On(Ends[i]));
    }

    void Take(Key[] keys, float time)
    {
        int next = Array.FindIndex(keys, k => k.At > time);
        Key to = keys[next < 0 ? keys.Length - 1 : next], from = keys[next < 0 ? keys.Length - 1 : Mathf.Max(0, next - 1)];
        float part = to.At > from.At ? Mathf.SmoothStep(0f, 1f, (time - from.At) / (to.At - from.At)) : 0f;
        for (int i = 0; i < act.Length; i++) act[i] = Mathf.Lerp(from.Pose[i], to.Pose[i], part);
    }

    void Blend(float much)
    {
        for (int i = 0; i < now.Length; i++) now[i] = Mathf.Lerp(now[i], act[i], much);
    }

    void Hungry(float time)
    {
        float air = 0.5f - 0.5f * Mathf.Cos(time * 2f * Mathf.PI / Breath), chews = Hump(time, ChewFrom, ChewFrom + Chews * ChewEvery), gulp = Hump(time, SwallowAt - 0.2f, SwallowAt + 0.75f), busy = Mathf.Max(chews, gulp);
        // Down fast, up slowly, and grinding aside while it is shut, like a cow.
        float bite = Mathf.Max(0f, time - ChewFrom) / ChewEvery, turn = Mathf.Repeat(bite, 1f), apart = turn < 0.35f ? Mathf.SmoothStep(0f, 1f, turn / 0.35f) : Mathf.SmoothStep(1f, 0f, (turn - 0.35f) / 0.5f);
        float grinds = chews * Mathf.Sin(turn * 2f * Mathf.PI) * (Mathf.FloorToInt(bite) % 2 == 0 ? 1f : -0.7f), shut = chews * (1f - apart);
        Set(Shape.Jaw, Mathf.Lerp(Mathf.Lerp(Mathf.Lerp(0.8f, 1f, air), Mathf.Lerp(0.14f, 0.7f, apart), chews), 0.1f, gulp));
        Set(Shape.Left, 0.55f * grinds + 0.05f * Mathf.Sin(time * 2f * Mathf.PI / Round));
        Set(Shape.Stretch, Mathf.Lerp(0.18f + 0.12f * air, 0.1f + 0.15f * apart, busy));
        Set(Shape.Upper, Mathf.Lerp(0.75f + 0.2f * air, 0.12f + 0.5f * apart, busy) * (1f - 0.8f * gulp));
        Set(Shape.Lower, Mathf.Lerp(0.65f, 0.1f + 0.45f * apart, busy) * (1f - 0.8f * gulp));
        Set(Shape.Sneer, Mathf.Lerp(0.75f + 0.25f * air, 0.3f + 0.4f * apart, busy));
        Set(Shape.Funnel, 0.22f * shut);
        Set(Shape.Close, 0.05f * shut);
        Set(Shape.Press, 0.15f * Mathf.Max(shut, gulp));
        Set(Shape.Gape, 0f);
        Set(Shape.Rear, Mathf.Lerp(0.1f + 0.9f * air, 0.35f * apart - 0.25f, chews) - 0.4f * gulp);
    }

    Vector3 On(Place place)
    {
        Vector3 at = place.At;
        for (int i = 0; i < now.Length; i++) at += place.Moves[i] * now[i];
        return at;
    }

    // From 0 up to 1 and back again between two moments.
    static float Hump(float time, float from, float to) => Mathf.SmoothStep(0f, 1f, (time - from) / 0.3f) * Mathf.SmoothStep(0f, 1f, (to - time) / 0.3f);
}
