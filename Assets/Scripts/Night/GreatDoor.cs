using System;
using UnityEngine;

[Serializable]
public class GreatDoorState
{
    // Seconds until the bang; below 0 when nothing burns.
    public float Left = -1f;
    public bool IsOpen;
    // Seconds that whoever is out still waits; below 0 when nobody is out. See LastOut.
    public float Ends = -1f;
    // The end: who played, and who of them got out, a bit for every body.
    public bool IsOver;
    public int There, Out;
    // Over all nights: how often he caught each body, and what Gerald paid.
    public int[] Caught = new int[Crew.Most];
    public int Coins;
    // The host goes back to the menu, and without him there is no castle.
    public bool IsGone;
}

[Serializable]
public struct GreatDoorAsk
{
    public int Nothing;
}

// Owner: gerald. The front door of the hall, tied up beyond reason. Origin on the floor in the middle of it, z into the hall.
public class GreatDoor : Post<GreatDoorState, GreatDoorAsk>, IUsable, IKept
{
    const float Fuse = 5f, Reach = 3.2f, Knocks = 9f, Flying = 3.5f, Outside = -1.3f, Lingers = 3f, Wide = 104f;
    // Seconds after the bang that he screams, and seconds before the end that those inside are told.
    const float Screams = 1.1f, Warns = 15f;
    // Seconds after the bang that he is at the door, wherever he was: right behind whoever runs at once. And up to how many metres his scream is whole: the hall.
    const float Chases = 2.5f, Carries = 30f;
    static readonly Color Moon = new Color(0.62f, 0.76f, 1f);
    static readonly Vector3 MoonAt = new Vector3(0f, 2.6f, -1.6f);
    // Before the bang, inside and above it: from how far it begins and where it is whole, in metres.
    static readonly Vector3 GlowAt = new Vector3(0f, 3.2f, 1.4f);
    const float GlowFrom = 8f, GlowWhole = 4f, GlowRange = 7f, GlowBright = 6f;

    public static GreatDoor Now { get; private set; }
    public static bool IsBlown => Now.State.IsOpen;
    // The picture of the end is there, or on its way.
    public static bool IsEnd => Now != null && Now.State.IsOver;

    // By the scene builder: everything that ties it, the two leaves, what stops whoever walks, the bundle, and the light of the bang.
    public Transform Ties, LeafL, LeafR, Bundle;
    public Collider Solid;
    public Sparks Sparks, FuseSparks;
    public Light Flash;

    (Color color, float range, Vector3 at) flash;
    Transform[] pieces;
    Vector3[] speeds, spins;
    EndPage end;
    float flown = Flying, sinceBang = 100f, left = Lingers;
    bool wasOpen, wasBurning, isLeaving;

    protected override string Line => "front";

    public string Prompt => State.IsOpen || State.Left >= 0f ? "" : Bags.Now.Held(Crew.Now.Me) == Good.Dynamite ? "Light the fuse" : Prompts.No(Bags.Now.Has(Crew.Now.Me, Good.Dynamite) ? "Take the dynamite in your hand" : "It does not move. Not by hand");
    public void Use(Player player) => Ask(new GreatDoorAsk());

    void Awake()
    {
        Now = this;
        flash = (Flash.color, Flash.range, Flash.transform.localPosition);
        pieces = new Transform[Ties.childCount];
        for (int i = 0; i < pieces.Length; i++) pieces[i] = Ties.GetChild(i);
        (speeds, spins) = (new Vector3[pieces.Length], new Vector3[pieces.Length]);
    }

    public string KeptName => "front door";
    public string Keep() => JsonUtility.ToJson(new GreatDoorState { IsOpen = State.IsOpen || State.Left >= 0f, Caught = State.Caught, Coins = State.Coins });

    public void GiveBack(string words)
    {
        State = JsonUtility.FromJson<GreatDoorState>(words);
        if (State.IsOpen) StandOpen();
        Changed();
    }

    protected override void Heard(GreatDoorState before)
    {
        if (before == null && State.IsOpen) StandOpen();
    }

    // Blown out before whoever plays here came in: no bang.
    void StandOpen()
    {
        (wasOpen, Solid.enabled) = (true, false);
        (LeafL.localRotation, LeafR.localRotation) = (Quaternion.Euler(0f, Wide, 0f), Quaternion.Euler(0f, -Wide, 0f));
        Ties.gameObject.SetActive(false);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    // ---- Only where it is decided

    public void CountCatch(int body)
    {
        State.Caught[body]++;
        Changed();
    }

    public void CountCoins(int coins)
    {
        State.Coins += coins;
        Changed();
    }

    // Past the doorway. There he does not come.
    public bool IsOut(int body)
    {
        RoomSpot at = Crew.Now.At(body);
        return State.IsOpen && at.Room == NightRing.Hall && !Night.Now.IsTied(body) && transform.InverseTransformPoint(House.Now.World(at)).z < Outside;
    }

    // A place on the floor, just inside.
    public RoomSpot Inside => new RoomSpot(NightRing.Hall, House.Now.Rooms[NightRing.Hall].transform.InverseTransformPoint(transform.TransformPoint(0f, 0f, 0.7f)));
    public void CallHim(float danger) => Hunter.Now.Call(Inside, danger);

    protected override void Judge(GreatDoorAsk ask, int body)
    {
        RoomSpot at = Crew.Now.At(body);
        if (Night.Now.IsTurning || State.IsOpen || State.Left >= 0f || at.Room != NightRing.Hall || Bags.Now.Held(body) != Good.Dynamite) return;
        if (Vector3.Distance(at.At, House.Now.Rooms[NightRing.Hall].transform.InverseTransformPoint(transform.position)) > Reach) return;
        Bags.Now.Spend(body);
        State.Left = Fuse;
        Hunter.Now.CallWithin(Inside, Night.Now.Danger, Fuse + Chases);
        Changed();
    }

    protected override void Update()
    {
        base.Update();
        bool isHere = House.Now.IsPlaced(NightRing.Hall);
        Hurry(Time.deltaTime);
        // Before the sparks: they hang on it.
        if (Bundle.gameObject.activeSelf != State.Left >= 0f) Bundle.gameObject.SetActive(State.Left >= 0f);
        if (State.Left >= 0f)
        {
            State.Left = Mathf.Max(0f, State.Left - Time.deltaTime);
            if (isHere)
            {
                Mixer.Here.Keep("Fuse burns", Bundle, 0.8f);
                FuseSparks.Fly(Time.deltaTime);
            }
            if (Decides && State.Left == 0f)
            {
                (State.Left, State.IsOpen) = (-1f, true);
                // Time is up now, whatever the clock said.
                CallHim(1f);
                Changed();
            }
        }
        if (State.Left >= 0f && !wasBurning) Cry();
        wasBurning = State.Left >= 0f;
        if (State.IsOpen && !wasOpen) Bang(isHere);
        wasOpen = State.IsOpen;
        Fly(Time.deltaTime);
        Scream(Time.deltaTime);
        if (!State.IsOver) Wait(Time.deltaTime);
        else Leave(Time.deltaTime);
    }

    // The clock runs out with the fuse, and with the door open every night is over at once. The lamps and he himself follow the clock.
    void Hurry(float delta)
    {
        if (State.Left >= 0f) Night.Now.Rush(Night.Now.State.Left * Mathf.Clamp01(delta / Mathf.Max(State.Left, 0.001f)));
        else if (State.IsOpen) Night.Now.Rush(Night.Length * delta);
    }

    void Bang(bool isHere)
    {
        Solid.enabled = false;
        (flown, sinceBang) = (0f, 0f);
        (Flash.color, Flash.range, Flash.transform.localPosition) = flash;
        for (int i = 0; i < pieces.Length; i++)
        {
            Vector3 way = pieces[i].position - Bundle.position + transform.forward * UnityEngine.Random.Range(0.6f, 2.4f);
            speeds[i] = way.normalized * UnityEngine.Random.Range(3f, 11f) + Vector3.up * UnityEngine.Random.Range(0f, 3f);
            spins[i] = UnityEngine.Random.insideUnitSphere * 540f;
        }
        Mixer.Here.Play("Great bang", isHere ? transform.position + Vector3.up * 1.5f : Crew.Now.Mine.Eye.position, isHere ? 1f : 0.35f).minDistance = 8f;
        if (!isHere) return;
        Sparks.Burst();
        Player me = Crew.Now.Mine;
        Vector3 away = me.transform.position - transform.position;
        away.y = 0f;
        if (away.magnitude > Knocks) return;
        me.Stagger(1f);
        me.Nudge(away.normalized * Mathf.Lerp(5f, 1f, away.magnitude / Knocks));
    }

    void Fly(float delta)
    {
        // First the bang, then the moon through the hole: with all lamps out that is the way.
        bool isMoon = State.IsOpen && flown >= 0.5f;
        float glow = State.IsOpen || House.Now.Here != NightRing.Hall ? 0f : Mathf.InverseLerp(GlowFrom, GlowWhole, Vector3.Distance(Crew.Now.Mine.transform.position, transform.position));
        Flash.enabled = flown < 0.5f || isMoon || glow > 0f;
        if (glow > 0f) (Flash.color, Flash.range, Flash.intensity, Flash.transform.localPosition) = (Moon, GlowRange, GlowBright * glow, GlowAt);
        if (isMoon) (Flash.color, Flash.range, Flash.intensity, Flash.transform.localPosition) = (Moon, 13f, 14f * Mathf.Clamp01(flown - 0.5f), MoonAt);
        if (flown >= Flying) return;
        flown += delta;
        if (!isMoon) Flash.intensity = 60f * Mathf.Pow(Mathf.Clamp01(1f - flown / 0.5f), 2f);
        for (int i = 0; i < pieces.Length; i++)
        {
            speeds[i] += Vector3.down * 9.81f * delta;
            pieces[i].position += speeds[i] * delta;
            pieces[i].Rotate(spins[i] * delta, Space.World);
            if (pieces[i].position.y < transform.position.y + 0.06f && speeds[i].y < 0f) (speeds[i], spins[i]) = (new Vector3(speeds[i].x * 0.4f, -speeds[i].y * 0.2f, speeds[i].z * 0.4f), spins[i] * 0.3f);
        }
        // Blown out of the lock, away from the hall.
        float wide = Wide * (1f - Mathf.Exp(-flown * 7f));
        (LeafL.localRotation, LeafR.localRotation) = (Quaternion.Euler(0f, wide, 0f), Quaternion.Euler(0f, -wide, 0f));
        if (flown >= Flying) Ties.gameObject.SetActive(false);
    }

    // As soon as it burns, and again once the bang is over.
    void Scream(float delta)
    {
        float before = sinceBang;
        sinceBang += delta;
        if (before < Screams && sinceBang >= Screams) Cry();
    }

    // Out of the door he comes in by.
    static void Cry()
    {
        if (Hunter.Now.HasMe || !House.Now.Hear(Hunter.Now.State.At, out Vector3 from, out _, out _)) return;
        Mixer.Here.Play("Demon screams", from + Vector3.up * 2f, Settings.JumpScares.IsOn ? 1f : 0.4f).minDistance = Carries;
    }

    // Somebody is out, and the others are not. He can go back in for them.
    void Wait(float delta)
    {
        if (!State.IsOpen) return;
        int playing = 0, outside = 0;
        foreach (int body in Crew.Now.Playing)
        {
            if (Night.Now.IsDead(body)) continue;
            playing |= 1 << body;
            if (IsOut(body)) outside |= 1 << body;
        }
        if (Decides && LastOut.Step(State, delta, playing, outside)) Changed();
        else if (!Decides && State.Ends >= 0f) State.Ends -= delta;
        if (State.Ends >= 0f && !State.IsOver) Advise(playing & ~outside, NightRules.Has(outside, Crew.Now.Me));
    }

    void Advise(int inside, bool isOut)
    {
        // Heard before the last one was seen to come out.
        if (inside == 0) return;
        int who = 0;
        while (!NightRules.Has(inside, who)) who++;
        string late = Night.Now.IsTied(who) ? $"{NetPlayer.NameOf(who)} still hangs somewhere." : $"{NetPlayer.NameOf(who)} is still inside.";
        if (isOut) Crew.Now.Mine.Tell($"{late} {(State.Ends < Warns ? "Go back now, or leave without them." : "He does not come out here.")}");
        else if (State.Ends < Warns) Crew.Now.Mine.Tell("They are leaving without you.");
    }

    // ---- The end

    void Leave(float delta)
    {
        if (end == null)
        {
            // Nothing is left to go on with.
            if (Decides) NightSave.Drop();
            end = EndPage.Open(State);
        }
        Mixer.Here.Hold(1f);
        if (State.IsGone && !Decides) Home();
        if (!isLeaving || !Decides || !State.IsGone) return;
        // The others leave by themselves first, or they read that the castle is gone.
        left -= delta;
        if (NetPlayer.Everybody.Count > 1 && left > 0f) return;
        enabled = false;
        Session.Home();
    }

    // Back to the menu: a guest alone, the host with everybody.
    public void Home()
    {
        if (isLeaving) return;
        isLeaving = true;
        if (Decides)
        {
            State.IsGone = true;
            Changed();
            return;
        }
        enabled = false;
        Session.Home();
    }

    // Only where it is decided. Alone at once a new castle; together first to the gate, with everybody still there.
    public void Again()
    {
        if (isLeaving) return;
        isLeaving = true;
        NightSave.Choose(false);
        if (Session.IsTogether) NetWorld.Now.Forget(-1);
        Session.Go(Session.IsTogether ? Session.Menu : NightSave.Scene);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
