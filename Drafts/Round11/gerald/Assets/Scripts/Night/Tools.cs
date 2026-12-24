using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public enum ToolWhat : byte { Torch, Goggles, Horn, Broom }

[Serializable]
public struct ToolAsk
{
    public ToolWhat What;
}

[Serializable]
public class ToolsState
{
    // A bit for every body: whose torch burns, and who looks through goggles.
    public int Lit, Worn;
    // Seconds of battery that are gone tonight, of all goggles together.
    public float Used;
    public int Night;
    // Only go up: how often everybody blew, swung, and was hit; and all horns together.
    public int[] Blows = new int[Crew.Most], Swings = new int[Crew.Most], Hits = new int[Crew.Most], Breaks = new int[Crew.Most];
    public int Blown;
}

// Owner: gerald. What the torch, the goggles, the horn and the broom do. The key is the one to touch things with, when there is nothing to touch.
// After Bags, which puts the thing in the hand.
[DefaultExecutionOrder(28)]
public class Tools : Post<ToolsState, ToolAsk>
{
    public const float Beam = 10f, Battery = 90f, HornReach = 8f, Flees = 15f, BroomHeard = 12f, Staggers = 1f, Dazes = 2f;
    const float Again = 0.8f, SwingTime = 0.45f, Wide = 34f, Weak = 10f;
    static float TorchBright = 14f, NightLight = 2.5f, NightExposure = 1.6f;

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
    readonly bool[] hasUsed = new bool[4];
    Volume green;
    VolumeProfile greenProfile;
    Light eyes;
    int hits;
    bool isLooking;

    // Also seen by the hunter. Not with both arms full, and not by whoever lies in bed.
    public bool IsLit(int body) => Has(State.Lit, body) && CanUse(body) && Bags.Now.Has(body, Good.Torch);
    public bool IsWearing(int body) => Has(State.Worn, body) && CanUse(body) && Bags.Now.Has(body, Good.Goggles) && Left > 0f;
    float Left => Battery * Mathf.Max(1, Pairs) - State.Used;
    static int Pairs => Bags.Now.State.Things.FindAll(t => t.What == Good.Goggles).Count;

    static bool Has(int bits, int body) => (bits >> body & 1) != 0;

    static bool CanUse(int body)
    {
        HunterState hunter = Hunter.Now.State;
        return !Bags.Now.IsLaden(body) && !Night.Now.IsTied(body) && !(hunter.Mood == HunterMood.Drags && hunter.Prey == body);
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
        greenProfile = ScriptableObject.CreateInstance<VolumeProfile>();
        (green.isGlobal, green.priority, green.weight, green.sharedProfile) = (true, 40f, 0f, greenProfile);
        var color = greenProfile.Add<ColorAdjustments>();
        color.saturation.Override(-100f);
        color.colorFilter.Override(new Color(0.28f, 1f, 0.34f));
        color.postExposure.Override(NightExposure);
        var ring = greenProfile.Add<Vignette>();
        ring.intensity.Override(0.52f);
        ring.smoothness.Override(0.35f);
        var grain = greenProfile.Add<FilmGrain>();
        grain.intensity.Override(0.8f);
        grain.response.Override(0.3f);
        eyes = new GameObject("Goggles light").AddComponent<Light>();
        eyes.transform.SetParent(transform, false);
        (eyes.type, eyes.range, eyes.color, eyes.shadows, eyes.enabled) = (LightType.Point, 14f, Color.white, LightShadows.None, false);
    }

    void Start()
    {
        Tune.Slider("Gerald/Torch bright", () => TorchBright, v => TorchBright = v, 0f, 80f);
        Tune.Slider("Gerald/Goggles light", () => NightLight, v => NightLight = v, 0f, 20f);
        Tune.Slider("Gerald/Goggles exposure", () => NightExposure, v => NightExposure = v, 0f, 5f);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        Destroy(greenProfile);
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
                State.Lit ^= 1 << body;
                break;
            case ToolWhat.Goggles:
                State.Worn ^= 1 << body;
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
        // Two times for every horn, whoever has it.
        if (++State.Blown % 2 == 0) Bags.Now.Spend(body);
        if (Hunter.Now.State.Mood != HunterMood.Away && Stretch.Between(Crew.Now.At(body), Hunter.Now.State.At) <= HornReach) Hunter.Now.Scare(Flees);
    }

    void Swing(int body)
    {
        RoomSpot at = Crew.Now.At(body);
        State.Swings[body]++;
        Hunter.Now.Noise(at, BroomHeard);
        if (Hunter.Now.State.Mood != HunterMood.Away && BroomRules.IsHit(at, Hunter.Now.State.At))
        {
            Hunter.Now.Daze(Dazes);
            Bags.Now.Spend(body);
            State.Breaks[body]++;
            return;
        }
        foreach (int other in Crew.Now.Playing) if (other != body && BroomRules.IsHit(at, Crew.Now.At(other))) State.Hits[other]++;
    }

    void Decide()
    {
        if (State.Night != Night.Now.State.Number)
        {
            (State.Night, State.Used) = (Night.Now.State.Number, 0f);
            Changed();
        }
        float before = Left;
        foreach (int body in Crew.Now.Playing) if (IsWearing(body)) State.Used += Time.deltaTime;
        // The others count along by themselves; empty is empty for everybody.
        if (before > 0f && Left <= 0f)
        {
            State.Worn = 0;
            Changed();
        }
    }

    // ---- Every computer ----

    protected override void Update()
    {
        base.Update();
        if (Decides) Decide();
        else foreach (int body in Crew.Now.Playing) if (IsWearing(body)) State.Used += Time.deltaTime;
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
        if (!me.HasControl || what < 0 || me.About != "" && me.About != "way") return;
        if (!hasUsed[what]) me.Tell(Prompts.Key(Do.Use) + (what == 0 ? " Light" : what == 1 ? " Put them on" : what == 2 ? " Blow" : " Hit"));
        if (!Keys.Down(Do.Use)) return;
        hasUsed[what] = true;
        Ask(new ToolAsk { What = (ToolWhat)what });
    }

    // Only on this computer: what the goggles show.
    void See()
    {
        bool isLooking = IsWearing(Crew.Now.Me);
        Transform eye = Crew.Now.Mine.Eye;
        if (isLooking != this.isLooking) Mixer.Here.Play("Goggles whine", eye.position, 0.3f);
        this.isLooking = isLooking;
        // The last seconds it goes on and off.
        bool isWeak = isLooking && Left < Weak && Mathf.PerlinNoise(Time.time * 7f, 3f) > 0.35f + 0.05f * Left;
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
            if (thing != null && held >= Good.Torch) Hold(held, thing, who, now.Swung);
            Shine(body, now, isHere, who, held == Good.Torch ? thing : null);
        }
    }

    void Hear(int body, Shown now, bool isHere, Player who)
    {
        Vector3 mouth = who.Eye.position;
        if (now.Blows != State.Blows[body] && isHere) Mixer.Here.Play("Horn blows", mouth, 1f);
        if (now.Swings != State.Swings[body])
        {
            now.Swung = 0f;
            if (isHere) Mixer.Here.Play("Broom swishes", mouth, 0.7f);
        }
        if (now.Breaks != State.Breaks[body] && isHere) Mixer.Here.Play("Broom breaks", mouth + who.transform.forward, 1f);
        (now.Blows, now.Swings, now.Breaks) = (State.Blows[body], State.Swings[body], State.Breaks[body]);
    }

    // Bags lets everything look at whoever holds it. A tool points the other way, and turns around where the hand has it.
    static void Hold(Good held, Transform thing, Player who, float swung)
    {
        Bounds size = thing.GetComponent<LootThing>().Bounds;
        float half = size.extents.z, up = Mathf.Clamp(who.State.Up, -60f, 60f);
        Quaternion heading = Quaternion.Euler(0f, who.transform.eulerAngles.y, 0f), turn = heading * Quaternion.Euler(-up, 0f, 0f);
        Vector3 hand = thing.position + thing.rotation * size.center - heading * Vector3.forward * half;
        if (held == Good.Broom) turn = heading * Quaternion.Euler(BroomRules.Pitch(swung), 0f, 0f) * Quaternion.Euler(0f, BroomRules.Aside(swung), 0f);
        // The paper stands up, so that one can read it.
        if (held == Good.Spell) turn = heading * Quaternion.Euler(-62f, 0f, 0f);
        // The broom is held a hand below its end.
        thing.SetPositionAndRotation(hand + turn * (Vector3.forward * (held == Good.Broom ? half - 0.35f : half) - size.center), turn);
    }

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
