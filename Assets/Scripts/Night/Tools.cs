using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public enum ToolWhat : byte { Torch, Goggles, Horn, Broom, Bell }

[Serializable]
public struct ToolAsk
{
    public ToolWhat What;
    // Torch and goggles. Not "the other way", because on a slow line somebody presses twice.
    public bool IsOn;
}

[Serializable]
public class ToolsState
{
    // A bit for every body: whose torch burns, and who looks through goggles.
    public int Lit, Worn;
    public int Night;
    // Only go up: how often everybody blew, swung, and was hit.
    public int[] Blows = new int[Crew.Most], Swings = new int[Crew.Most], Hits = new int[Crew.Most], Breaks = new int[Crew.Most];
    // Only go up: how often a bell was shaken, and he fell over a rope. Ringer is who shook the last one.
    public int Rings, Trips;
    public int Ringer;
}

// Owner: gerald. What the torch, the goggles, the horn and the broom do. The key is the one to touch things with, when there is nothing to touch.
// After Bags, which puts the thing in the hand.
[DefaultExecutionOrder(28)]
public class Tools : Post<ToolsState, ToolAsk>
{
    public const float Beam = 10f, Battery = 90f, HornReach = 8f, Flees = 15f, BroomHeard = 12f, Staggers = 1f, Dazes = 2f, HornBlows = 2f, RopeDazes = 5f, BellHeard = 10f;
    const float Again = 0.8f, SwingTime = 0.45f, Wide = 34f, Weak = 10f;
    static float TorchBright = 14f, NightLight = 2.5f;
    // What the goggles make of the picture. An asset, because URP leaves out of a build what no asset uses.
    public VolumeProfile Green;
    // Of one metre along y, from a hand to a hand.
    public Transform Strung;

    public static Tools Now { get; private set; }

    protected override string Line => "tools";

    class Shown
    {
        public Light Light;
        public int Blows, Swings, Breaks;
        public float Swung = 1f, Dark, UntilDark;
        public bool IsLit;
    }

    readonly Shown[] shown = new Shown[Crew.Most];
    readonly float[] ready = new float[Crew.Most];
    readonly bool[] hasUsed = new bool[5];
    Volume green;

    Light eyes;
    int hits, rings, trips, strungRoom = -1;
    bool isLooking, isTight;

    // Also seen by the hunter. Not with both arms full, and not by whoever lies in bed.
    public bool IsLit(int body) => Has(State.Lit, body) && CanUse(body) && Bags.Now.Has(body, Good.Torch);
    public bool IsWearing(int body) => Has(State.Worn, body) && CanUse(body) && Left(body) > 0f;
    // The fullest pair he has: seconds, 0 without one.
    static BagThing PairOf(int body)
    {
        BagThing best = null;
        foreach (BagThing thing in Bags.Now.State.Things) if (thing.Body == body && thing.What == Good.Goggles && (best == null || thing.Used < best.Used)) best = thing;
        return best;
    }
    static float Left(int body) => PairOf(body) is BagThing pair ? Battery - pair.Used : 0f;

    static bool Has(int bits, int body) => (bits >> body & 1) != 0;

    static bool CanUse(int body)
    {
        return !Bags.Now.IsLaden(body) && Night.Now.IsLoose(body) && !Hunter.Now.Drags(body);
    }

    void Awake()
    {
        Now = this;
        for (int i = 0; i < shown.Length; i++)
        {
            var light = new GameObject("Torch light").AddComponent<Light>();
            light.transform.SetParent(transform, false);
            (light.type, light.range, light.spotAngle, light.innerSpotAngle, light.color, light.shadows, light.enabled) = (LightType.Spot, Beam, Wide, 9f, new Color(0.74f, 0.86f, 1f), LightShadows.None, false);
            shown[i] = new Shown { Light = light };
        }
        green = new GameObject("Goggles").AddComponent<Volume>();
        green.transform.SetParent(transform, false);
        (green.isGlobal, green.priority, green.weight, green.sharedProfile) = (true, 40f, 0f, Green);
        eyes = new GameObject("Goggles light").AddComponent<Light>();
        eyes.transform.SetParent(transform, false);
        (eyes.type, eyes.range, eyes.color, eyes.shadows, eyes.enabled) = (LightType.Point, 14f, Color.white, LightShadows.None, false);
    }

    void Start()
    {
        Tune.Slider("Gerald/Torch bright", () => TorchBright, v => TorchBright = v, 0f, 80f);
        Tune.Slider("Gerald/Goggles light", () => NightLight, v => NightLight = v, 0f, 20f);

    }

    protected override void OnDestroy()
    {
        base.OnDestroy();

        if (Now == this) Now = null;
    }

    // ---- Where it is decided ----

    static readonly Good[] things = { Good.Torch, Good.Goggles, Good.Horn, Good.Broom, Good.Bell };

    protected override void Judge(ToolAsk ask, int body)
    {
        if (!CanUse(body) || Bags.Now.Held(body) != things[(int)ask.What] || Time.time < ready[body]) return;
        switch (ask.What)
        {
            case ToolWhat.Torch:
                State.Lit = ask.IsOn ? State.Lit | 1 << body : State.Lit & ~(1 << body);
                break;
            case ToolWhat.Goggles:
                if (Left(body) <= 0f) return;
                State.Worn = ask.IsOn ? State.Worn | 1 << body : State.Worn & ~(1 << body);
                break;
            case ToolWhat.Horn:
                ready[body] = Time.time + Again;
                Blow(body);
                break;
            case ToolWhat.Broom:
                ready[body] = Time.time + Again;
                Swing(body);
                break;
            case ToolWhat.Bell:
                ready[body] = Time.time + Again;
                Shake(body);
                break;
        }
        Changed();
    }

    void Blow(int body)
    {
        State.Blows[body]++;
        if (++Bags.Now.Holds(body).Used >= HornBlows) Bags.Now.Spend(body);
        if (Hunter.Now.State.Mood != HunterMood.Away && Stretch.Between(Crew.Now.At(body), Hunter.Now.State.At) <= HornReach) Hunter.Now.Scare(Flees);
        Minions.Now.Scare(Crew.Now.At(body), HornReach);
    }

    // The one in the hand is silent. All others ring, wherever they are.
    void Shake(int body)
    {
        State.Ringer = body;
        State.Rings++;
        foreach (BagThing bell in Others(body)) Hunter.Now.Noise(bell.IsCarried ? Crew.Now.At(bell.Body) : bell.At, BellHeard);
    }

    static List<BagThing> Others(int body) => Bags.Now.State.Things.FindAll(t => t.What == Good.Bell && t.Body != body);

    // Two people who each hold an end, with the rope tight between them.
    bool IsStrung(out int one, out int other)
    {
        (one, other) = (-1, -1);
        foreach (int body in Crew.Now.Playing)
        {
            if (Bags.Now.Held(body) != Good.Rope || !CanUse(body)) continue;
            if (one >= 0 && RopeRules.IsTight(Crew.Now.At(one), Crew.Now.At(body)))
            {
                other = body;
                return true;
            }
            if (one < 0) one = body;
        }
        return false;
    }

    void Trip()
    {
        HunterState he = Hunter.Now.State;
        if (he.Mood is HunterMood.Away or HunterMood.Stares || he.Dazed > 0f || !IsStrung(out int one, out int other) || !RopeRules.Trips(Crew.Now.At(one), Crew.Now.At(other), he.At)) return;
        Hunter.Now.Daze(RopeDazes);
        Bags.Now.Spend(one);
        Bags.Now.Spend(other);
        State.Trips++;
        Changed();
    }

    void Swing(int body)
    {
        RoomSpot at = Crew.Now.At(body);
        State.Swings[body]++;
        Hunter.Now.Noise(at, BroomHeard);
        bool isHim = Hunter.Now.State.Mood != HunterMood.Away && BroomRules.IsHit(at, Hunter.Now.State.At);
        if (isHim) Hunter.Now.Daze(Dazes);
        if (Minions.Now.Hit(at) || isHim)
        {
            Bags.Now.Spend(body);
            State.Breaks[body]++;
            return;
        }
        foreach (int other in Crew.Now.Playing) if (other != body && !Night.Now.IsDead(other) && BroomRules.IsHit(at, Crew.Now.At(other)))
        {
            State.Hits[other]++;
            Bags.Now.Fumble(other);
        }
    }

    void Decide()
    {
        if (State.Night != Night.Now.State.Number)
        {
            State.Night = Night.Now.State.Number;
            Bags.Now.Charge();
            Changed();
        }
        Trip();
        Drain();
        // What somebody lost, gave away or used up is off when somebody has it again.
        int lit = State.Lit, worn = State.Worn;
        for (int body = 0; body < Crew.Most; body++)
        {
            if (!Bags.Now.Has(body, Good.Torch)) State.Lit &= ~(1 << body);
            if (Left(body) <= 0f) State.Worn &= ~(1 << body);
        }
        if (lit != State.Lit || worn != State.Worn) Changed();
    }

    // The others count along by themselves.
    void Drain()
    {
        foreach (int body in Crew.Now.Playing) if (IsWearing(body)) PairOf(body).Used += Time.deltaTime;
    }

    // ---- Every computer ----

    protected override void Update()
    {
        base.Update();
        if (Decides) Decide();
        else Drain();
        Press();
        if (State.Hits[Crew.Now.Me] != hits)
        {
            hits = State.Hits[Crew.Now.Me];
            Crew.Now.Mine.Stagger(Staggers);
        }
        See();
    }

    void Press()
    {
        Player me = Crew.Now.Mine;
        int what = Array.IndexOf(things, Bags.Now.Held(Crew.Now.Me));
        if (me.HasControl && me.About == "" && Bags.Now.Held(Crew.Now.Me) == Good.Rope) me.Tell(isTight ? "Hold it tight. He falls over it" : "A friend holds the other end");
        if (!me.HasControl || Hunter.Now.IsHidden(Crew.Now.Me) || what < 0 || me.About != "" && me.About != "way") return;
        if (!hasUsed[what]) me.Tell(Prompts.Key(Do.Use) + (what == 0 ? " Light" : what == 1 ? " Put them on" : what == 2 ? " Blow" : what == 3 ? " Hit" : " Ring the other one"));
        if (!Keys.Down(Do.Use)) return;
        hasUsed[what] = true;
        Ask(new ToolAsk { What = (ToolWhat)what, IsOn = !(what == 0 ? IsLit(Crew.Now.Me) : IsWearing(Crew.Now.Me)) });
    }

    // Only on this computer: what the goggles show.
    void See()
    {
        bool isLooking = IsWearing(Crew.Now.Me);
        Transform eye = Crew.Now.Mine.Eye;
        if (isLooking != this.isLooking) Mixer.Here.Play("Goggles whine", eye.position, 0.3f);
        this.isLooking = isLooking;
        // The last seconds it goes on and off.
        bool isWeak = isLooking && Left(Crew.Now.Me) < Weak && Mathf.PerlinNoise(Time.time * 7f, 3f) > 0.35f + 0.05f * Left(Crew.Now.Me);
        green.weight = Mathf.MoveTowards(green.weight, isLooking ? 1f : 0f, Time.deltaTime * 6f);
        (eyes.enabled, eyes.intensity) = (isLooking && !isWeak, NightLight);
        eyes.transform.position = eye.position;
    }

    void LateUpdate()
    {
        for (int body = 0; body < Crew.Most; body++)
        {
            Shown now = shown[body];
            RoomSpot at = Crew.Now.At(body);
            Player who = Crew.Now.Bodies[body];
            bool isHere = Crew.Now.IsPlaying(body) && who.gameObject.activeInHierarchy && House.Now.IsPlaced(at.Room);
            Hear(body, now, isHere, who);
            Transform thing = isHere ? Bags.Now.InHand(body) : null;
            Good held = Bags.Now.Held(body);
            now.Swung = Mathf.Min(1f, now.Swung + Time.deltaTime / SwingTime);

            Shine(body, now, isHere, who, held == Good.Torch ? thing : null);
        }
        ShowRope();
        HearBells();
    }

    void ShowRope()
    {
        bool isStrung = IsStrung(out int one, out int other);
        Transform from = isStrung ? Bags.Now.InHand(one) : null, to = isStrung ? Bags.Now.InHand(other) : null;
        bool isSeen = from != null && to != null;
        if (Strung.gameObject.activeSelf != isSeen) Strung.gameObject.SetActive(isSeen);
        if (isStrung && !isTight && isSeen) Mixer.Here.Play("Rope creaks", from.position, 0.6f);
        isTight = isStrung;
        if (trips != State.Trips && House.Now.IsPlaced(Hunter.Now.State.At.Room)) Mixer.Here.Play("Rope snaps", House.Now.World(Hunter.Now.State.At) + Vector3.up * 0.5f, 1f);
        trips = State.Trips;
        if (!isSeen) return;
        // Where the hands are is where the coils hang.
        Vector3 a = from.TransformPoint(0f, 0.03f, 0.13f), b = to.TransformPoint(0f, 0.03f, 0.13f);
        Strung.SetPositionAndRotation(a, Quaternion.FromToRotation(Vector3.up, b - a));
        Strung.localScale = new Vector3(1f, (b - a).magnitude, 1f);
        int room = Crew.Now.At(one).Room;
        if (strungRoom != room) House.Mark(Strung, room);
        strungRoom = room;
    }

    // Whoever comes in later does not hear what is over.
    protected override void Heard(ToolsState before)
    {
        if (before != null) return;
        (hits, rings, trips) = (State.Hits[Crew.Now.Me], State.Rings, State.Trips);
        for (int body = 0; body < Crew.Most; body++) (shown[body].Blows, shown[body].Swings, shown[body].Breaks) = (State.Blows[body], State.Swings[body], State.Breaks[body]);
    }

    void HearBells()
    {
        if (rings == State.Rings) return;
        rings = State.Rings;
        foreach (BagThing bell in Others(State.Ringer))
        {
            RoomSpot at = bell.IsCarried ? Crew.Now.At(bell.Body) : bell.At;
            if (House.Now.IsPlaced(at.Room)) Mixer.Here.Play("Little bell", House.Now.World(at) + Vector3.up * (bell.IsCarried ? 1f : 0f), 0.8f).minDistance = 3f;
        }
        // Only the strap and the loose tongue.
        if (State.Ringer == Crew.Now.Me) Mixer.Here.Play("Torch clicks", Crew.Now.Mine.Eye.position, 0.3f);
    }

    void Hear(int body, Shown now, bool isHere, Player who)
    {
        Vector3 mouth = who.Eye.position;
        if (now.Blows != State.Blows[body] && isHere) Mixer.Here.Play("Horn blows", mouth, 0.55f).minDistance = 5f;
        if (now.Swings != State.Swings[body])
        {
            now.Swung = 0f;
            if (isHere) Mixer.Here.Play("Broom swishes", mouth, 0.7f);
        }
        if (now.Breaks != State.Breaks[body] && isHere) Mixer.Here.Play("Broom breaks", mouth + who.transform.forward, 1f);
        (now.Blows, now.Swings, now.Breaks) = (State.Blows[body], State.Swings[body], State.Breaks[body]);
    }

    // How the broom stands in the hand, for Bags.
    public Quaternion SwingOf(int body) => Quaternion.Euler(BroomRules.Pitch(shown[body].Swung), 0f, 0f) * Quaternion.Euler(0f, BroomRules.Aside(shown[body].Swung), 0f);

    void Shine(int body, Shown now, bool isHere, Player who, Transform thing)
    {
        bool isLit = IsLit(body);
        if (isLit != now.IsLit && isHere) Mixer.Here.Play("Torch clicks", who.Eye.position, 0.3f);
        now.IsLit = isLit;
        now.Light.enabled = isLit && isHere;
        if (!now.Light.enabled) return;
        float delta = Time.deltaTime;
        // Now and then it gives up for a moment.
        if ((now.UntilDark -= delta) <= 0f) (now.UntilDark, now.Dark) = (UnityEngine.Random.Range(5f, 22f), UnityEngine.Random.Range(0.12f, 0.5f));
        now.Dark -= delta;
        now.Light.intensity = TorchBright * (now.Dark > 0f && Mathf.PerlinNoise(Time.time * 22f, body) < 0.62f ? 0.06f : 0.94f + 0.06f * Mathf.PerlinNoise(Time.time * 9f, body));
        Transform eye = who.Eye;
        Vector3 from, way;
        if (thing != null)
        {
            from = thing.position + thing.forward * 0.15f + thing.up * 0.034f;
            // Where he looks, not beside it.
            way = eye.position + eye.forward * 7f - from;
        }
        else (from, way) = (who.transform.TransformPoint(0.2f, 0.95f, 0.22f), who.transform.TransformDirection(0f, -0.14f, 1f));
        now.Light.transform.SetPositionAndRotation(from, Quaternion.LookRotation(way));
    }
}
