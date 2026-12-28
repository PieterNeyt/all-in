using System.Collections.Generic;
using UnityEngine;

// What is seen and heard of the tricks of the freed Gerald (LordTricks): what he throws, what comes down, the dark, his way over the ceiling, the money, and who is hurt. On every computer, by what LordHunt hears.
// After LordHunt and before LastDayMood.
[DefaultExecutionOrder(45)]
public class LordActs : MonoBehaviour
{
    const int Puffed = 14, Clouds = 5;
    // In seconds: how long what fell lies there, until the lamps are out and on again, also for whoever wants few flashes, and how long a cloud hangs.
    const float Remains = 16f, Sinks = 1.5f, GoesOut = 0.45f, Slowly = 1.3f, ComesBack = 1.6f, Hangs = 2.6f;
    const float ThumpsEvery = 0.24f, SniffsEvery = 1.7f, CreaksUntil = 1.5f, LumpFalls = 0.3f, ArcHigh = 0.7f, Spins = 500f, Felt = 9f, HoldsBack = 0.45f, ThrowsMoney = 3.5f, HintFrom = 12f;
    static readonly Color Grey = new Color(0.34f, 0.32f, 0.29f);
    static readonly string[] Sounds = { "Lord lifts", "Lord hurls", "Furniture breaks", "Ceiling creaks", "Ceiling gives", "Ceiling falls", "Chain snaps", "Chandelier falls", "Cabinet tips", "Cabinet falls", "Lamps blown out", "Lord sniffs", "Lord overhead", "Lord lands", "Money falls" };

    public static LordActs Now { get; private set; }

    // By the scene builder.
    public GameObject Chair, Planks, Lump, Rubble, Money;

    class Cloud
    {
        public Puffs Puffs;
        public Vector3 At;
        public int Room;
        public float Since = 99f, Size;
        // It trickles down from here instead of rising.
        public float From;
    }

    readonly Cloud[] clouds = new Cloud[Clouds];
    readonly HashSet<LordMood> told = new HashSet<LordMood>();
    readonly int[] hits = new int[Crew.Most];
    RoomThing chair, planks, lump, rubble, money;
    BoxCollider wall;
    float since, planksFor, rubbleFor, untilThump, untilSniff, ceiling, free;
    int tricks, picked, nextCloud;
    bool hasLetGo, hasStruck, hasLanded, wasOn, isHinted;
    LordMood mood;
    Vector3 thrownFrom;

    // From 0 to 1, for LastDayMood.
    public float Dark { get; private set; }
    // How far off the floor he is on his way through the ceiling; below 0 when he is above it.
    public float High { get; private set; }
    // The piece of the ceiling that he has hold of.
    public Vector3? Loose { get; private set; }

    static LordState State => LordHunt.Now.State;

    void Awake() => Now = this;

    void Start()
    {
        Mixer.Here.Prepare(Sounds);
        for (int i = 0; i < Clouds; i++) clouds[i] = new Cloud { Puffs = new Puffs(Puffed, Grey, 0.5f) };
        (chair, planks, lump, rubble, money) = (new RoomThing(Chair, transform), new RoomThing(Planks, transform), new RoomThing(Lump, transform), new RoomThing(Rubble, transform), new RoomThing(Money, transform));
        wall = new GameObject("In the doorway").AddComponent<BoxCollider>();
        wall.transform.SetParent(transform, false);
        (wall.size, wall.center, wall.enabled) = (new Vector3(1.3f, 2.2f, 0.4f), Vector3.up * 1.1f, false);
    }

    void OnDestroy()
    {
        foreach (Cloud cloud in clouds) cloud?.Puffs.Gone();
        if (Now == this) Now = null;
    }

    void LateUpdate()
    {
        float delta = Time.deltaTime;
        bool isOn = LordHunt.IsOn;
        if (isOn != wasOn)
        {
            told.Clear();
            (wasOn, tricks, picked, mood, High, isHinted) = (isOn, State.Tricks, State.Picked, LordMood.Away, 0f, false);
            System.Array.Copy(State.Hits, hits, hits.Length);
        }
        bool isNew = isOn && (State.Mood != mood || State.Tricks != tricks);
        // The host tells it a few times a second; in between it goes on here.
        since = isNew || Mathf.Abs(State.Since - since) > 0.25f ? State.Since : since + delta;
        if (isNew) Begin();
        Hurl();
        Bring();
        Hush(delta);
        Climb(delta);
        Lie(delta);
        if (isOn) Hurt();
        if (isOn) Offer(delta);
        foreach (Cloud cloud in clouds) if ((cloud.Since += delta) <= Hangs) Drift(cloud);
    }

    void Begin()
    {
        (mood, tricks, hasLetGo, hasStruck, hasLanded, untilThump, untilSniff) = (State.Mood, State.Tricks, false, false, false, 0f, 0f);
        if (mood is LordMood.Hurls or LordMood.Brings or LordMood.Hushes or LordMood.Climbs && since > 1f) return;
        switch (mood)
        {
            case LordMood.Hurls: Say("Lord lifts", 1f); Teach("He throws what he finds. Step aside when he lets go!"); break;
            case LordMood.Brings: ceiling = CeilingAt(State.Aim); Sound("Ceiling creaks", State.Aim, ceiling, 1f); Trickle(State.Aim, ceiling); Teach("Dust from the ceiling! Do not stand under it."); break;
            case LordMood.Hushes: Say("Lamps blown out", 1f); Teach("He listens in the dark. Stand still and be quiet!"); break;
            case LordMood.Pinned: Say("Demon growls", 1f); break;
            case LordMood.Climbs: ceiling = CeilingAt(LordHunt.Now.At); Say("Lord lifts", 0.7f); break;
            case LordMood.Blocks: Teach(Session.IsTogether ? "He blocks the door. Shout, shine in his face or throw coins!" : "He blocks the door. Shine in his face, drop something or throw coins!"); break;
        }
    }

    // Once in every chase.
    void Teach(string words)
    {
        if (told.Add(mood)) NetNotice.Show(words);
    }

    // ---- The furniture

    void Hurl()
    {
        bool isOn = mood == LordMood.Hurls && since < LordRules.Strikes && Lord.Now.gameObject.activeSelf;
        if (!isOn) chair.Hide();
        if (mood != LordMood.Hurls) return;
        RoomSpot his = LordHunt.Now.At;
        if (isOn && since < LordRules.LetsGo)
        {
            // From beside his feet into his hands.
            Vector3 hands = (Lord.Now.HandAt(0) + Lord.Now.HandAt(1)) / 2f;
            float up = Mathf.SmoothStep(0f, 1f, since / 0.35f);
            chair.Show(his, 0f, Quaternion.Euler(150f * up, 20f, 0f));
            thrownFrom = Vector3.Lerp(House.Now.World(his) + chair.Turn * new Vector3(0f, 0.1f, 0.8f), hands + Vector3.up * 0.25f, up);
            chair.Root.position = thrownFrom;
        }
        else if (isOn && House.Now.IsPlaced(State.Aim.Room))
        {
            if (!hasLetGo) Say("Lord hurls", 1f);
            hasLetGo = true;
            float t = (since - LordRules.LetsGo) / (LordRules.Strikes - LordRules.LetsGo);
            chair.Show(State.Aim, 0f, Quaternion.Euler(150f + Spins * t, 20f + 60f * t, 0f));
            chair.Root.position = Vector3.Lerp(thrownFrom, House.Now.World(State.Aim) + Vector3.up * 0.4f, t) + Vector3.up * (ArcHigh * 4f * t * (1f - t));
        }
        if (since < LordRules.Strikes || hasStruck) return;
        hasStruck = true;
        planksFor = Remains;
        planks.Show(State.Aim, 0f, Quaternion.identity);
        Strike("Furniture breaks", 0.7f);
    }

    // ---- The ceiling

    void Bring()
    {
        Loose = null;
        if (mood != LordMood.Brings || !House.Now.IsPlaced(State.Aim.Room))
        {
            lump.Hide();
            return;
        }
        float falls = Mathf.Clamp01((since - LordRules.Cracks + LumpFalls) / LumpFalls);
        if (falls < 1f)
        {
            // First it hangs down and shakes, so that whoever looks up sees which piece.
            float sags = Mathf.Clamp01(since / CreaksUntil), high = Mathf.Lerp(ceiling + 0.12f - 0.3f * sags, 0.2f, falls * falls);
            lump.Show(State.Aim, high, Quaternion.Euler(5f * sags * Mathf.Sin(since * 13f), 0f, 7f * sags + 20f * falls));
            Loose = House.Now.World(State.Aim) + Vector3.up * high;
            return;
        }
        lump.Hide();
        if (hasStruck) return;
        hasStruck = true;
        rubbleFor = Remains;
        rubble.Show(State.Aim, 0f, Quaternion.identity);
        Strike("Ceiling falls", 1f);
    }

    void Strike(string sound, float size)
    {
        Sound(sound, State.Aim, 0.4f, 1f);
        if (!House.Now.IsPlaced(State.Aim.Room)) return;
        Vector3 at = House.Now.World(State.Aim);
        Dust(at, State.Aim.Room, size);
        Shake(at, Felt);
    }

    // What lies there sinks away when nobody looks at it any more.
    void Lie(float delta)
    {
        (planksFor, rubbleFor) = (planksFor - delta, rubbleFor - delta);
        Lie(planks, planksFor);
        Lie(rubble, rubbleFor);
        if (mood == LordMood.Picks) money.Show(State.Aim, 0f, Quaternion.identity);
        else money.Hide();
    }

    static void Lie(RoomThing thing, float left)
    {
        if (left > 0f) thing.Show(thing.At, -0.4f * (1f - Mathf.Clamp01(left / Sinks)), Quaternion.identity);
        else thing.Hide();
    }

    // ---- The dark

    void Hush(float delta)
    {
        bool isDark = mood == LordMood.Hushes && since > LordRules.Blows * 0.7f;
        Dark = Mathf.MoveTowards(Dark, isDark ? 1f : 0f, delta / (!isDark ? ComesBack : Settings.FewFlashes.IsOn ? Slowly : GoesOut));
        if (mood != LordMood.Hushes || since < LordRules.Blows || (untilSniff -= delta) > 0f) return;
        untilSniff = SniffsEvery;
        Say("Lord sniffs", 1f);
    }

    // ---- Over their heads

    void Climb(float delta)
    {
        bool isBlocking = mood == LordMood.Blocks && House.Now.IsPlaced(LordHunt.Now.At.Room);
        if (isBlocking) wall.transform.SetPositionAndRotation(House.Now.World(LordHunt.Now.At), House.Now.Rooms[LordHunt.Now.At.Room].transform.rotation * Quaternion.Euler(0f, LordHunt.Now.At.Turn, 0f));
        if (wall.enabled != isBlocking) wall.enabled = isBlocking;
        if (mood != LordMood.Climbs)
        {
            High = 0f;
            return;
        }
        float lands = State.Lasts - LordRules.Down;
        if (since < LordRules.Up) High = ceiling * Mathf.Pow(Mathf.Clamp01((since - 0.15f) / (LordRules.Up - 0.15f)), 2f);
        else if (since < lands) Creep(delta);
        else
        {
            if (!hasStruck) ceiling = CeilingAt(State.Aim);
            hasStruck = true;
            float part = Mathf.Clamp01((since - lands) / (LordRules.Down * 0.7f));
            High = ceiling * (1f - part * part);
            if (part < 1f || hasLanded) return;
            hasLanded = true;
            Say("Lord lands", 1f);
            if (!House.Now.IsPlaced(State.Aim.Room)) return;
            Dust(House.Now.World(State.Aim), State.Aim.Room, 0.7f);
            Shake(House.Now.World(State.Aim), Felt);
        }
    }

    void Creep(float delta)
    {
        High = -1f;
        if ((untilThump -= delta) > 0f) return;
        untilThump = ThumpsEvery * Random.Range(0.8f, 1.3f);
        RoomSpot at = LordHunt.Now.At;
        float high = CeilingAt(at);
        Sound("Lord overhead", at, high, 1f);
        if (House.Now.IsPlaced(at.Room)) Trickle(at, high);
    }

    // ---- The money

    void Offer(float delta)
    {
        if (picked != State.Picked)
        {
            picked = State.Picked;
            Sound("Money falls", State.Aim, 0.1f, 1f);
        }
        Player me = Crew.Now.Mine;
        int mine = Crew.Now.Me;
        bool isFree = me.HasControl && !BombRun.Now.Holds(mine) && Bags.Now.Held(mine) == Good.None && Night.Now.IsLoose(mine) && !LordHunt.Now.IsDown(mine) && Night.Now.State.Money >= LordHunt.Handful;
        // Letting go of the bomb is the same key.
        free = isFree ? free + delta : 0f;
        if (free < HoldsBack) return;
        if (!isHinted && House.Now.IsPlaced(LordHunt.Now.At.Room) && (House.Now.World(LordHunt.Now.At) - me.transform.position).magnitude < HintFrom) me.Tell($"{Prompts.Key(Do.Put)} Throw {LordHunt.Handful} coins: he has to pick them up");
        if (!Keys.Down(Do.Put)) return;
        isHinted = true;
        RoomSpot at = Crew.Now.At(mine), there = new RoomSpot(at.Room, at.At + Quaternion.Euler(0f, at.Turn, 0f) * Vector3.forward * ThrowsMoney);
        if (!House.Now.Ground(at.Room).Stands(there.At, 0.3f, out Vector3 floor)) floor = at.At;
        LordHunt.Now.Scatter(new RoomSpot(at.Room, floor));
    }

    // ---- Who is hurt

    void Hurt()
    {
        for (int body = 0; body < Crew.Most; body++)
        {
            if (hits[body] == State.Hits[body]) continue;
            hits[body] = State.Hits[body];
            if (body != Crew.Now.Me) continue;
            Crew.Now.Mine.Stagger(0.6f);
            NetNotice.Show(LordHunt.Now.CatchesOf(body) == State.Lives - 1 ? "You are badly hurt. If he takes you now, he kills you." : "That hit you. Stay away from his hands.");
        }
    }

    // ---- Small things that LordPieces uses too

    // Above that place, in metres from its floor.
    public static float CeilingAt(RoomSpot at)
    {
        const float usual = 3.6f, least = 2.6f;
        if (!House.Now.IsPlaced(at.Room)) return usual;
        return Physics.Raycast(House.Now.World(at) + Vector3.up * 2.2f, Vector3.up, out RaycastHit hit, 9f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? Mathf.Max(least, hit.distance + 2.2f) : usual;
    }

    static void Say(string name, float loud) => Sound(name, LordHunt.Now.At, 1.6f, loud);
    static void Sound(string name, RoomSpot at, float high, float loud)
    {
        if (!Settings.JumpScares.IsOn) loud *= 0.6f;
        if (House.Now.IsPlaced(at.Room)) Mixer.Here.Play(name, House.Now.World(at) + Vector3.up * high, loud).minDistance = 5f;
        else FarSound.Play(name, at, loud);
    }

    // The floor gives a jolt to whoever stands near.
    public void Shake(Vector3 at, float reach)
    {
        float near = 1f - (Crew.Now.Mine.transform.position - at).magnitude / reach;
        if (near > 0f && !Settings.CalmCamera.IsOn && Settings.JumpScares.IsOn) Crew.Now.Mine.Nudge(Vector3.up * 0.01f * near);
    }

    public void Dust(Vector3 at, int room, float size) => Start(at, room, size, 0f);
    void Trickle(RoomSpot at, float high)
    {
        if (House.Now.IsPlaced(at.Room)) Start(House.Now.World(at), at.Room, 0.5f, high);
    }

    void Start(Vector3 at, int room, float size, float from)
    {
        Cloud cloud = clouds[nextCloud++ % Clouds];
        (cloud.At, cloud.Room, cloud.Size, cloud.From, cloud.Since) = (at, room, size, from, 0f);
    }

    void Drift(Cloud cloud)
    {
        float t = cloud.Since / Hangs, grows = 1f - Mathf.Pow(1f - t, 3f), fades = (1f - t) * Mathf.Clamp01(cloud.Since * 9f);
        cloud.Puffs.Draw(Crew.Now.View, cloud.Room, i =>
        {
            Vector3 way = Quaternion.Euler(0f, i * 137f, 0f) * Vector3.forward;
            float own = (i * 0.618f) % 1f;
            if (cloud.From == 0f) return (cloud.At + way * (0.3f + 1.7f * cloud.Size * grows * (0.5f + own)) + Vector3.up * (0.2f + (0.4f + 0.9f * own) * cloud.Size * grows), (0.5f + 1.3f * grows) * cloud.Size, 0.55f * fades);
            // Thin threads of plaster, one after the other.
            float falls = Mathf.Clamp01(cloud.Since * 1.5f - own * 1.6f);
            return (cloud.At + way * (0.45f * own) + Vector3.up * cloud.From * (1f - falls * falls), 0.18f + 0.3f * falls, falls is > 0f and < 1f ? 0.5f : 0f);
        });
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
