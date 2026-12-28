using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public enum ToolWhat : byte { Torch, Goggles, Horn, Broom }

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
}

// Owner: gerald. What the torch, the goggles, the horn and the broom do. The key is the one to touch things with, when there is nothing to touch.
// After Bags, which puts the thing in the hand.
[DefaultExecutionOrder(28)]
public class Tools : Post<ToolsState, ToolAsk>
{
    public const float Beam = 10f, Battery = 160f, HornReach = 8f, Flees = 15f, BroomHeard = 12f, Staggers = 1f, Dazes = 2f, HornBlows = 2f;
    const float Again = 0.8f, SwingTime = 0.45f, Wide = 34f, Weak = 10f;
    static float TorchBright = 14f, NightLight = 2.5f;
    // What the goggles make of the picture. An asset, because URP leaves out of a build what no asset uses.
    public VolumeProfile Thermal;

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
    Volume thermal;

    Light eyes;
    int hits;
    bool isLooking;

    // Also seen by the hunter. Not with both arms full, and not by whoever lies in bed.
    public bool IsLit(int body) => Has(State.Lit, body) && CanUse(body) && Bags.Now.Has(body, Good.Torch) && !Visitors.IsDark(body);
    public bool IsWearing(int body) => Has(State.Worn, body) && CanUse(body) && Left(body) > 0f;
    // The fullest pair he has: seconds, 0 without one.
    static BagThing PairOf(int body)
    {
        BagThing best = null;
        foreach (BagThing thing in Bags.Now.State.Things) if (thing.Body == body && thing.What == Good.Goggles && (best == null || thing.Used < best.Used)) best = thing;
        return best;
    }
    public static float Left(int body) => PairOf(body) is BagThing pair ? Battery - pair.Used : 0f;

    static bool Has(int bits, int body) => (bits >> body & 1) != 0;

    public static bool CanUse(int body)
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
        thermal = new GameObject("Goggles").AddComponent<Volume>();
        thermal.transform.SetParent(transform, false);
        (thermal.isGlobal, thermal.priority, thermal.weight, thermal.sharedProfile) = (true, 40f, 0f, Thermal);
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

    static readonly Good[] things = { Good.Torch, Good.Goggles, Good.Horn, Good.Broom };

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
        }
        Changed();
    }

    void Blow(int body)
    {
        State.Blows[body]++;
        if (++Bags.Now.Holds(body).Used >= HornBlows) Bags.Now.Spend(body);
        if (Hunter.Now.IsAbout && Stretch.Between(Crew.Now.At(body), Hunter.Now.Where) <= HornReach) Hunter.Now.Scare(Flees);
        Minions.Now.Scare(Crew.Now.At(body), HornReach);
        Maid.Now.Scare(Crew.Now.At(body), HornReach);
    }

    void Swing(int body)
    {
        RoomSpot at = Crew.Now.At(body);
        State.Swings[body]++;
        Hunter.Now.Noise(at, BroomHeard);
        bool isHim = Hunter.Now.IsAbout && BroomRules.IsHit(at, Hunter.Now.Where);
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
        if (!me.HasControl || Hunter.Now.IsHidden(Crew.Now.Me) || what < 0) return;
        if (!Keys.Down(Do.Tool)) return;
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
        thermal.weight = Mathf.MoveTowards(thermal.weight, isLooking ? 1f : 0f, Time.deltaTime * 6f);
        (eyes.enabled, eyes.intensity) = (isLooking && !isWeak && !Bride.Now.IsDark, NightLight);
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
            Transform thing = isHere && Bags.Now.Held(body) == Good.Torch ? Bags.Now.InHand(body) : null;
            now.Swung = Mathf.Min(1f, now.Swung + Time.deltaTime / SwingTime);
            Shine(body, now, isHere, who, thing);
        }
    }

    // Whoever comes in later does not hear what is over.
    protected override void Heard(ToolsState before)
    {
        if (before != null) return;
        hits = State.Hits[Crew.Now.Me];
        for (int body = 0; body < Crew.Most; body++) (shown[body].Blows, shown[body].Swings, shown[body].Breaks) = (State.Blows[body], State.Swings[body], State.Breaks[body]);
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
        now.Light.enabled = isLit && isHere && !Bride.Now.IsDark;
        if (!now.Light.enabled) return;
        House.MarkLamp(now.Light, House.Now.DrawnIn(body));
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
