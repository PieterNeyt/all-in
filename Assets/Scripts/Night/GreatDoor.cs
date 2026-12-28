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
    const float Reach = 3.6f, Flying = 3.5f, Outside = -1.3f, Lingers = 3f, Wide = 104f, PorchHalf = 3f, PorchLong = 4f;
    // Seconds before the end that those inside are told.
    const float Warns = 15f;
    static readonly Color Moon = new Color(0.62f, 0.76f, 1f), Morning = new Color(1f, 0.78f, 0.5f);
    static readonly Vector3 MorningAt = new Vector3(0f, 2.6f, -1.6f);
    // Before the bang, inside and above it: from how far it begins and where it is whole, in metres.
    static readonly Vector3 GlowAt = new Vector3(0f, 3.2f, 1.4f);
    const float GlowFrom = 8f, GlowWhole = 4f, GlowRange = 7f, GlowBright = 6f;

    public static GreatDoor Now { get; private set; }
    public static bool IsBlown => Now.State.IsOpen;
    // The picture of the end is there, or on its way.
    public static bool IsEnd => Now != null && Now.State.IsOver;

    // By the scene builder: everything that ties it, the two leaves, what stops whoever walks, where the bomb stands, and the light of the bang.
    public Transform Ties, LeafL, LeafR, Bomb;
    public Collider Solid;
    // The ground outside and the walls around it, only while the door is open.
    public GameObject PorchSolid;
    public Sparks Sparks, FuseSparks;
    public Light Flash;

    (Color color, float range, Vector3 at) flash;
    Transform[] pieces;
    Vector3[] speeds, spins, thin;
    EndPage end;
    WalkOut walkOut;
    BangScene bang;
    float flown = Flying, left = Lingers;
    bool wasOpen, isLeaving;

    protected override string Line => "front";

    public string Prompt => State.IsOpen || State.Left >= 0f ? "" : Woods.IsOn ? Prompts.No("Not without the others") : BombRun.IsAt(Crew.Now.Me) && !BombRun.Now.IsStolen ? BombRun.Now.HangsHow : Prompts.No("It does not move. Not by hand");
    public bool IsHeld => BombRun.IsAt(Crew.Now.Me);
    public void Use(Player player) => BombRun.Now.Place();

    void Awake()
    {
        Now = this;
        bang = gameObject.AddComponent<BangScene>();
        flash = (Flash.color, Flash.range, Flash.transform.localPosition);
        pieces = new Transform[Ties.childCount];
        for (int i = 0; i < pieces.Length; i++) pieces[i] = Ties.GetChild(i);
        (speeds, spins, thin) = (new Vector3[pieces.Length], new Vector3[pieces.Length], Array.ConvertAll(pieces, Thin));
    }

    // The way a plank or a chain is thinnest, in its own directions: on the floor that one points up.
    static Vector3 Thin(Transform piece)
    {
        Vector3 size = piece.GetComponentInChildren<MeshFilter>().sharedMesh.bounds.size;
        return size.x < size.y && size.x < size.z ? Vector3.right : size.y < size.z ? Vector3.up : Vector3.forward;
    }

    public string KeptName => "front door";
    public string Keep() => JsonUtility.ToJson(new GreatDoorState { Caught = State.Caught, Coins = State.Coins });

    public void GiveBack(string words)
    {
        State = JsonUtility.FromJson<GreatDoorState>(words);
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

    // On the ground outside, between its walls.
    public bool HasOnPorch(Vector3 place)
    {
        Vector3 at = transform.InverseTransformPoint(place);
        return State.IsOpen && Mathf.Abs(at.x) < PorchHalf && at.z < 0.3f && at.z > -PorchLong && at.y is > -1f and < 4f;
    }

    // The same ground, in the hall.
    public Bounds Porch => new Bounds(transform.localPosition + new Vector3(0f, 2f, -PorchLong / 2f), new Vector3(2f * PorchHalf, 4f, PorchLong));

    // A place on the floor, just inside.
    public RoomSpot Inside => new RoomSpot(NightRing.Hall, House.Now.Rooms[NightRing.Hall].transform.InverseTransformPoint(transform.TransformPoint(0f, 0f, 0.7f)));

    // With the bomb in his arms, close enough to set it down.
    public bool CanLight(RoomSpot who) => !Woods.IsOn && !State.IsOpen && State.Left < 0f && who.Room == NightRing.Hall && Vector3.Distance(who.At, House.Now.Rooms[NightRing.Hall].transform.InverseTransformPoint(transform.position)) <= Reach;

    public void Light(float seconds)
    {
        State.Left = seconds;
        Changed();
    }

    protected override void Judge(GreatDoorAsk ask, int body) { }

    protected override void Update()
    {
        base.Update();
        if (LastDay.Now.IsWayBack) WalkOut.Prepare();
        bool isHere = House.Now.IsPlaced(NightRing.Hall);
        if (State.Left >= 0f)
        {
            State.Left = Mathf.Max(0f, State.Left - Time.deltaTime);
            if (isHere)
            {
                Mixer.Here.Keep("Fuse burns", Bomb, 0.8f);
                FuseSparks.Fly(Time.deltaTime);
            }
            if (Decides && State.Left == 0f)
            {
                (State.Left, State.IsOpen) = (-1f, true);
                BombRun.Now.Bang();
                Changed();
            }
        }
        if (State.IsOpen && !wasOpen) Bang(isHere);
        wasOpen = State.IsOpen;
        // It stands where the rooms behind the doors beside it are.
        bool isOutside = State.IsOpen && House.Now.Here == NightRing.Hall;
        if (PorchSolid.activeSelf != isOutside) PorchSolid.SetActive(isOutside);
        Fly(Time.deltaTime);
        if (!State.IsOver) Wait(Time.deltaTime);
        else Leave(Time.deltaTime);
    }

    void Bang(bool isHere)
    {
        Solid.enabled = false;
        flown = 0f;
        (Flash.color, Flash.range, Flash.transform.localPosition) = flash;
        for (int i = 0; i < pieces.Length; i++)
        {
            Vector3 way = pieces[i].position - Bomb.position + transform.forward * UnityEngine.Random.Range(0.6f, 2.4f);
            speeds[i] = way.normalized * UnityEngine.Random.Range(3f, 11f) + Vector3.up * UnityEngine.Random.Range(0f, 3f);
            spins[i] = UnityEngine.Random.insideUnitSphere * 540f;
        }
        Mixer.Here.Play("Great bang", isHere ? transform.position + Vector3.up * 1.5f : Crew.Now.Mine.Eye.position, isHere ? 1f : 0.35f).minDistance = 8f;
        if (!isHere) return;
        Sparks.Burst();
        bang.Begin(transform);
    }

    void Fly(float delta)
    {
        // First the bang, then the morning through the hole.
        bool isMorning = State.IsOpen && flown >= 0.5f;
        float glow = State.IsOpen || House.Now.Here != NightRing.Hall ? 0f : Mathf.InverseLerp(GlowFrom, GlowWhole, Vector3.Distance(Crew.Now.Mine.transform.position, transform.position));
        Flash.enabled = flown < 0.5f || isMorning || glow > 0f;
        if (glow > 0f) (Flash.color, Flash.range, Flash.intensity, Flash.transform.localPosition) = (Moon, GlowRange, GlowBright * glow, GlowAt);
        if (isMorning) (Flash.color, Flash.range, Flash.intensity, Flash.transform.localPosition) = (Morning, 16f, 30f * Mathf.Clamp01(flown - 0.5f), MorningAt);
        if (flown >= Flying) return;
        flown += delta;
        if (!isMorning) Flash.intensity = (Settings.FewFlashes.IsOn ? 20f : 60f) * Mathf.Pow(Mathf.Clamp01(1f - flown / 0.5f), 2f);
        for (int i = 0; i < pieces.Length; i++)
        {
            speeds[i] += Vector3.down * 9.81f * delta;
            pieces[i].position += speeds[i] * delta;
            pieces[i].Rotate(spins[i] * delta, Space.World);
            Bounds now = pieces[i].GetComponentInChildren<Renderer>().bounds;
            float below = transform.position.y - now.min.y;
            if (below < 0f) continue;
            pieces[i].position += Vector3.up * below;
            (speeds[i], spins[i]) = (new Vector3(speeds[i].x * 0.8f, 0f, speeds[i].z * 0.8f), Vector3.zero);
            // Still in the smoke, off the place where the hat comes down.
            Vector3 hat = transform.TransformPoint(LordLeap.HatLies), off = Vector3.ProjectOnPlane(now.center - hat, Vector3.up);
            now.Expand(0.5f);
            if (now.Contains(hat)) pieces[i].position += off.normalized * (3.5f * delta);
            // What stands on its end falls over.
            Vector3 way = pieces[i].TransformDirection(thin[i]);
            Quaternion over = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(way, way.y < 0f ? Vector3.down : Vector3.up), 1f - Mathf.Exp(-9f * delta));
            over.ToAngleAxis(out float angle, out Vector3 axis);
            pieces[i].RotateAround(now.center, axis, angle);
        }
        // Blown out of the lock, away from the hall.
        float wide = Wide * (1f - Mathf.Exp(-flown * 7f));
        (LeafL.localRotation, LeafR.localRotation) = (Quaternion.Euler(0f, wide, 0f), Quaternion.Euler(0f, -wide, 0f));
    }

    // Somebody is out, and the others are not. He can go back in for them.
    void Wait(float delta)
    {
        if (!State.IsOpen) return;
        int playing = 0, outside = 0, dead = 0;
        foreach (int body in Crew.Now.Playing)
        {
            if (Night.Now.IsDead(body))
            {
                dead |= 1 << body;
                continue;
            }
            playing |= 1 << body;
            if (IsOut(body)) outside |= 1 << body;
        }
        if (Decides && LastOut.Step(State, delta, playing, outside))
        {
            // Nobody waits for the dead, but the sheet names them.
            if (State.IsOver) State.There |= dead;
            Changed();
        }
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
        if (isOut) Crew.Now.Mine.Tell($"{late} {(State.Ends < Warns ? "Go back now, or leave without them." : "You are safe out here.")}");
        else if (State.Ends < Warns) Crew.Now.Mine.Tell("They are leaving without you.");
    }

    // ---- The end

    void Leave(float delta)
    {
        if (walkOut == null)
        {
            // Nothing is left to go on with.
            if (Decides) NightSave.Drop();
            walkOut = WalkOut.Open(State.Out);
        }
        if (end == null && walkOut.IsLast) end = EndPage.Open(State);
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
