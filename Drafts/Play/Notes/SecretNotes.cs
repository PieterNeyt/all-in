using System;
using UnityEngine;
using UnityEngine.InputSystem;

public enum NoteAct : byte { Rang, Opened, Shut }

[Serializable]
public struct NoteAsk
{
    public NoteAct What;
}

// Now and then the host slips one of the two a small paper, and the other one does not know. N looks at it again.
// The computer that decides sends each paper only to the computer it is for. After Carrying, so that the paper is on top.
[DefaultExecutionOrder(29)]
public class SecretNotes : Post<NoteState, NoteAsk>
{
    // Not made yet: a paper that is pushed into a hand.
    const string PaperSound = "Rug lifted";
    const float Reads = 9f, Appears = 0.35f, BellNear = 14f, DoorNear = 9f, Glows = 25f;
    static float Aside = -0.13f, Down = 0.1f, Ahead = 0.34f;

    public Transform Sheet; // read from -z, 0.11 wide and 0.15 high
    public Fixed Castle;
    public Bell Bell;
    public Material Clay;

    NoteRules rules;
    readonly NoteBody[] now = new NoteBody[2];
    readonly NoteCounter[] counters = { new NoteCounter(), new NoteCounter() };
    readonly int[] rings = new int[2], opened = new int[2], shut = new int[2], tugs = new int[2];
    readonly float[] rang = new float[2];
    Room[] rooms;
    Story story;
    MeshFilter ink;
    Light glow;
    float left, shownFor, glowing;
    int shownNumber = -1;
    NoteEnd shownEnd;
    bool isOpen, hasExplained;

    protected override string Line => "notes";

    // Whose paper it is, is a secret as well.
    protected override NoteState ForGuest => new NoteState { Slips = { [0] = Me == 0 ? new NoteSlip() : State.Slips[0], [1] = Me == 1 ? new NoteSlip() : State.Slips[1] } };

    NoteSlip Mine => State.Slips[Me];

    void Awake()
    {
        rooms = Rooms.Of(Castle);
        story = FindAnyObjectByType<Story>();
        ink = new GameObject("Ink").AddComponent<MeshFilter>();
        ink.transform.SetParent(Sheet, false);
        ink.transform.localPosition = Vector3.back * 0.0012f;
        var look = ink.gameObject.AddComponent<MeshRenderer>();
        (look.sharedMaterial, look.shadowCastingMode) = (Clay, UnityEngine.Rendering.ShadowCastingMode.Off);
        glow = new GameObject("Glow").AddComponent<Light>();
        glow.transform.SetParent(transform, false);
        (glow.type, glow.color, glow.range, glow.shadows, glow.enabled) = (LightType.Point, new Color(1f, 0.72f, 0.42f), 5f, LightShadows.None, false);
        Sheet.gameObject.SetActive(false);
    }

    void Start()
    {
        rules = new NoteRules(State, Environment.TickCount);
        StoryLinks.Done += Hear;
        Stage.Chain.Tugged += Feel;
        foreach (Door door in Stage.Doors) door.Changed += See;
        Tune.Slider("Notes/Soonest (s)", () => NoteRules.Soonest, v => NoteRules.Soonest = v, 1f, 600f);
        Tune.Slider("Notes/Latest (s)", () => NoteRules.Latest, v => NoteRules.Latest = v, 1f, 900f);
        Tune.Slider("Notes/Aside (m)", () => Aside, v => Aside = v, -0.4f, 0.4f);
        Tune.Slider("Notes/Below the eyes (m)", () => Down, v => Down = v, -0.2f, 0.4f);
        Tune.Slider("Notes/Away from the eyes (m)", () => Ahead, v => Ahead = v, 0.2f, 0.7f);
        Tune.Button("Notes/A note for me", () => GiveTo(Me), this);
        Tune.Button("Notes/A note for the other", () => GiveTo(1 - Me), this);
    }

    void GiveTo(int body)
    {
        if (Decides && rules.Holder < 0 && rules.Give(body, Moment(body))) Changed();
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        StoryLinks.Done -= Hear;
        Destroy(ink.sharedMesh);
    }

    // A bell is only heard on the computer of whoever rings it.
    void Hear(Act act)
    {
        if (act != Act.RangBell) return;
        if (Decides) Ring(Nearest(Bell.transform.position));
        else Ask(new NoteAsk { What = NoteAct.Rang });
    }

    void Feel(Player who) => tugs[Array.IndexOf(Stage.Bodies, who)]++;

    // Doors tell everybody. Whoever stands closest did it.
    void See(Door door)
    {
        int who = Nearest(door.transform.position);
        // Too far away: a friend of the computer, or the story.
        if ((Stage.Bodies[who].transform.position - door.transform.position).magnitude > 4f) return;
        if (door.Now.IsOpen) opened[who]++;
        else if (door.ShutsAfter <= 0f || IsAt(who, door)) shut[who]++;
    }

    // A door that falls shut by itself was shut by nobody.
    bool IsAt(int who, Door door) => Vector3.Angle(Stage.Bodies[who].Eye.forward, door.transform.position + Vector3.up * 1.3f - Stage.Bodies[who].Eye.position) < 50f;

    int Nearest(Vector3 place) => (Stage.Bodies[0].transform.position - place).sqrMagnitude < (Stage.Bodies[1].transform.position - place).sqrMagnitude ? 0 : 1;

    // The same ring can come in twice when the story passes it on as well.
    void Ring(int body)
    {
        if (Time.time - rang[body] < 0.25f) return;
        rang[body] = Time.time;
        rings[body]++;
    }

    protected override void Judge(NoteAsk ask, int body)
    {
        if (ask.What == NoteAct.Rang) Ring(body);
    }

    protected override void Update()
    {
        base.Update();
        if (Decides && Time.deltaTime > 0f) Decide(Time.deltaTime);
        if (Stage.Me.HasControl && Mine.Number > 0 && Keyboard.current.nKey.wasPressedThisFrame) (isOpen, left) = (!isOpen, float.PositiveInfinity);
    }

    void Decide(float delta)
    {
        for (int i = 0; i < 2; i++) Watch(i, delta);
        bool isQuiet = story != null && (story.State.IsHeld || story.State.Chapter < Chapter.Upstairs) || !Stage.Me.HasControl;
        if (rules.Step(Moment(0), Moment(1), IsAlone ? Me : -1, isQuiet, delta)) Changed();
    }

    void Watch(int i, float delta)
    {
        Player me = Stage.Bodies[i], friend = Stage.Bodies[1 - i];
        Vector3 host = story != null ? story.State.HostAt + Vector3.up * 1.6f : Vector3.zero;
        now[i] = new NoteBody
        {
            Speed = me.Speed.magnitude, Forward = Vector3.Dot(me.Speed, me.transform.forward), Turn = me.transform.eulerAngles.y, Up = me.State.Up, IsLow = me.Crouched > 0.6f, InAir = me.InAir,
            IsAtFriend = IsLooking(me, friend.Eye.position, 14f), IsAtHost = IsHostHere && IsLooking(me, host, 16f),
            Rings = rings[i], Tugs = tugs[i], Opened = opened[i], Shut = shut[i],
        };
        counters[i].Go(ref now[i], Rooms.At(rooms, me.transform.position), delta);
    }

    bool IsHostHere => story != null && story.State.IsHostHere;

    static bool IsLooking(Player who, Vector3 at, float within) => Vector3.Angle(who.Eye.forward, at - who.Eye.position) < within;

    NoteMoment Moment(int i)
    {
        Player me = Stage.Bodies[i], friend = Stage.Bodies[1 - i];
        Vector3 to = friend.transform.position - me.transform.position;
        float apart = to.magnitude;
        to.y = 0f;
        return new NoteMoment
        {
            Me = now[i], Friend = now[1 - i], Apart = apart, BehindFriend = Vector3.Angle(friend.transform.forward, to), AwayFromFriend = Vector3.Angle(me.transform.forward, to),
            IsAlone = IsAlone, IsTied = Stage.Chain.IsOn, IsHostHere = IsHostHere, IsBellNear = (Bell.transform.position - me.transform.position).magnitude < BellNear,
            IsDoorNear = Array.Exists(Stage.Doors, d => !d.Now.IsLocked && (d.transform.position - me.transform.position).magnitude < DoorNear),
        };
    }

    void LateUpdate()
    {
        NoteSlip slip = Mine;
        if (slip.Number != shownNumber || slip.End != shownEnd)
        {
            bool isNew = slip.Number > 0 && shownNumber >= 0;
            (shownNumber, shownEnd) = (slip.Number, slip.End);
            if (isNew) Bring(slip);
        }
        left -= Time.deltaTime;
        if (left <= 0f || !Stage.Me.HasControl) isOpen = false;
        shownFor = Mathf.MoveTowards(shownFor, isOpen ? 1f : 0f, Time.deltaTime / Appears);
        if (Sheet.gameObject.activeSelf != shownFor > 0f) Sheet.gameObject.SetActive(shownFor > 0f);
        if (shownFor > 0f) Hold();
        if (glowing > 0f) Glow();
    }

    void Bring(NoteSlip slip)
    {
        (isOpen, left) = (true, Reads);
        Player me = Stage.Me;
        Vector3 behind = me.Eye.position - me.Eye.forward * 0.4f;
        string words = slip.End == NoteEnd.Obeyed ? NoteRules.Thanks[slip.Answer] : slip.End == NoteEnd.Refused ? NoteRules.Pities[slip.Answer] : NoteTask.All[slip.Task].Words;
        var written = new Ink(slip.Number * 7 + (int)slip.End);
        const float size = 0.00095f, wide = 0.092f;
        float high = Ink.Lines(words, wide / size).Count * Ink.LineHigh * size;
        written.Write(Pen.Host, words, new Vector2(-wide / 2f, high / 2f + 0.012f), size, wide, true);
        if (slip.End == NoteEnd.Open) written.Write(Pen.Faded, "Only for you.", new Vector2(-wide / 2f, -0.056f), size * 0.7f, wide, true);
        ink.sharedMesh = written.ToMesh(ink.sharedMesh);
        Mixer.Here.Play(PaperSound, behind, 0.45f).pitch = 1.9f;
        if (slip.End == NoteEnd.Open && !hasExplained)
        {
            hasExplained = true;
            Tell("N  look at the note again", 6f);
        }
        if (slip.End == NoteEnd.Obeyed) Thank(slip.Answer, behind);
        if (slip.End == NoteEnd.Refused) Regret(slip.Answer, behind);
    }

    // Small, and only for who earned it.
    void Thank(int which, Vector3 behind)
    {
        glowing = Glows;
        if (which % 2 == 0) Mixer.Here.Play("Bell", behind + Stage.Me.transform.right * 6f, 0.25f).pitch = 1.3f;
    }

    // Nothing that can hurt anybody or stop a game: something close by that the friend does not hear.
    void Regret(int which, Vector3 behind)
    {
        string[] sounds = { "Host close", "Barrel knock", "Breath", "Far steps", "Heartbeat" };
        Mixer.Here.Play(sounds[which], behind, 0.7f);
    }

    void Glow()
    {
        glowing -= Time.deltaTime;
        glow.enabled = glowing > 0f;
        glow.transform.position = Stage.Me.Eye.position + Stage.Me.transform.forward * 0.6f + Vector3.down * 0.3f;
        glow.intensity = 1.1f * Mathf.Clamp01(glowing / 6f) * Mathf.Clamp01((Glows - glowing) / 2f) * (0.93f + 0.07f * Mathf.PerlinNoise(Time.time * 6f, 0f));
    }

    // In the left hand, coming up from below.
    void Hold()
    {
        Transform eye = Stage.Me.Eye;
        float t = Mathf.SmoothStep(0f, 1f, shownFor);
        Vector3 place = eye.TransformPoint(new Vector3(Aside, -Down - (1f - t) * 0.3f, Ahead));
        Sheet.SetPositionAndRotation(place, Quaternion.LookRotation(place - eye.position, eye.up) * Quaternion.Euler(0f, 0f, 4f));
        Stage.Chain.Bodies[Me].Gait.Walker.Hand(0, Sheet.TransformPoint(-0.01f, -0.085f, 0.015f), 0.7f);
    }
}
