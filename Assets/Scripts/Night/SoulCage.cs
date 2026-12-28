using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class SoulState
{
    // What it said last, a place in SoulWords, and how often it said something.
    public int Says = -1, Said;
    // A bit for every body that has its hands on the cage.
    public int Hands;
    // How far the cage is, from 0 to 1, a quarter for every lock. How long somebody stood before it. And the seconds since it is open, below 0 while it is not.
    public float Worn, Waited, Free = -1f;
}

[Serializable]
public struct SoulAsk { public bool Holds; }

// The cage in the corner of the mirrored bedroom with the soul of Gerald in it. It talks; everybody who lives pulls at the same time, one lock after the other gives way, and it comes out. Then SoulFlight takes it along.
// After House, before the Mixer.
[DefaultExecutionOrder(23)]
public class SoulCage : Post<SoulState, SoulAsk>
{
    // Seconds: how long all of them pull, and how long it lasts from the last lock until it flies.
    public const float Takes = 8f, Lasts = 5.2f;
    public const int Locks = 4;
    // On the cage: where the middle of the soul is when it came out, and how much larger it is then.
    public const float Grown = 1.12f;
    public static readonly Vector3 Outside = new Vector3(0f, SoulPlace.Hips + 0.32f, 0.62f);
    // Metres: from here it talks to somebody instead of calling.
    const float Close = 4.2f;
    // What was won slips back this much a second, down to the last lock that gave way.
    const float Slips = 0.03f, Gravity = 9.8f, Bounces = 0.28f;
    // In degrees: how far a front bar goes aside, behind every lock and in the end.
    const float Gives = 5f, Opens = 92f;
    const float Bright = 2.6f, Brightest = 7f;
    public static readonly string[] Sounds = { "Soul speaks", "Soul under", "Soul strains", "Soul lock", "Soul bars", "Soul free", "Soul flies", "Soul enters", "Soul passes", "Soul shies" };

    public static SoulCage Now { get; private set; }

    // The room it hangs in, by number.
    public int Room = NightRing.Bedroom;
    // Everything that comes and goes with it, on the floor below the cage; what swings; and the parts, see SoulCageModel.
    public Transform All, Swing, Crown;
    public Transform[] Bars, Hoops, Padlocks, Wraps;
    public SoulBody Soul;

    protected override string Line => "soul";

    SoulWords words = new SoulWords();
    readonly float[] broke = new float[Locks];
    readonly Vector3[] lockAt = new Vector3[Locks], wrapAt = new Vector3[Locks];
    readonly Quaternion[] lockTurn = new Quaternion[Locks], wrapTurn = new Quaternion[Locks];
    SoulThreads threads;
    List<Plan.Syllable> syllables;
    float time, saying, off, hunger, pull, worn, strain, open, round;
    int said, line = -1, before;
    bool isHolding, wasFree;
    Vector3 tilt;

    static bool IsOn => LastDay.Now.Is(EndStage.Mirror);
    // It is there from the road on, and stays behind open and empty.
    static bool IsThere => LastDay.Now.State.Stage >= EndStage.Road;
    static bool HasSoul => LastDay.Now.State.Stage <= EndStage.Flight;
    public bool IsFree => State.Free >= 0f;

    static int Needed
    {
        get
        {
            int all = 0;
            foreach (int body in Crew.Now.Playing) if (!Night.Now.IsDead(body)) all |= 1 << body;
            return all;
        }
    }

    bool IsEverybody => Needed != 0 && (State.Hands & Needed) == Needed;

    void Awake()
    {
        Now = this;
        for (int i = 0; i < Locks; i++)
        {
            broke[i] = -1f;
            (lockAt[i], lockTurn[i]) = (Padlocks[i].localPosition, Padlocks[i].localRotation);
            if (i < Wraps.Length) (wrapAt[i], wrapTurn[i]) = (Wraps[i].localPosition, Wraps[i].localRotation);
        }
        threads = new SoulThreads(Soul.VeilLook.sharedMaterial, All);
        All.gameObject.SetActive(false);
    }

    void Start()
    {
        Mixer.Here.Prepare(Sounds);
        House.Mark(threads.Look, Room);
        Soul.Mark(Room, Room);
        Tune.Text("Night/Soul", () => $"{(line < 0 ? "" : SoulWords.Text(line))}\nworn {State.Worn:0.00}, hands {State.Hands}, waited {State.Waited:0}, free {State.Free:0.0}", this);
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;

    // ---- From SoulGrip

    public string Prompt => IsFree || !IsOn ? "" : State.Hands == 0 || IsEverybody ? "Pull the cage open" : isHolding ? $"Hold on. {Missing()} has to pull as well" : "Pull along";

    string Missing()
    {
        foreach (int body in Crew.Now.Playing) if (((Needed & ~State.Hands) >> body & 1) != 0 && body != Crew.Now.Me) return NetPlayer.NameOf(body);
        return "Everybody";
    }

    public void Hold(bool holds)
    {
        if (holds == isHolding) return;
        isHolding = holds;
        Ask(new SoulAsk { Holds = holds });
    }

    // ---- Where it is decided

    protected override void Judge(SoulAsk ask, int body)
    {
        State.Hands = ask.Holds ? State.Hands | 1 << body : State.Hands & ~(1 << body);
        Changed();
    }

    void Decide(float delta)
    {
        // The last day can begin again, and then it is shut once more.
        if (LastDay.Now.State.Stage <= EndStage.Road && State.Said > 0)
        {
            (State, words, before) = (new SoulState(), new SoulWords(), 0);
            Changed();
        }
        if (!IsOn) return;
        if (IsFree)
        {
            State.Free += delta;
            Changed();
            if (State.Free >= Lasts) LastDay.Now.Next(EndStage.Mirror);
            return;
        }
        // Whoever left or died lets go.
        State.Hands &= Needed;
        bool isAll = IsEverybody;
        int was = Mathf.FloorToInt(State.Worn * Locks);
        State.Worn = isAll ? Mathf.Min(1f, State.Worn + delta / Takes) : Mathf.Max(was / (float)Locks, State.Worn - Slips * delta);
        int now = Mathf.FloorToInt(State.Worn * Locks + 1e-4f);
        if (State.Worn >= 1f)
        {
            State.Free = 0f;
            Speak(words.Say(SoulWords.Mood.Free));
        }
        else if (now > was) Speak(words.Lock(now - 1));
        else if (before != 0 && State.Hands == 0 && State.Worn > 0.05f) Speak(words.Say(SoulWords.Mood.Drops));
        else Speak(words.Advance(delta, IsNear(), State.Hands != 0, isAll));
        (before, State.Waited) = (State.Hands, words.Waited);
        Changed();
    }

    void Speak(int next)
    {
        if (next < 0) return;
        State.Says = next;
        State.Said++;
    }

    bool IsNear()
    {
        Vector3 at = House.Now.Rooms[Room].transform.InverseTransformPoint(All.position);
        foreach (int body in Crew.Now.Playing)
        {
            RoomSpot spot = Crew.Now.At(body);
            if (spot.Room == Room && !Night.Now.IsDead(body) && new Vector2(spot.At.x - at.x, spot.At.z - at.z).magnitude < Close) return true;
        }
        return false;
    }

    // ---- On every computer

    protected override void Update()
    {
        if (Decides) Decide(Time.deltaTime);
        base.Update();
        if (!SoulFlight.IsOn)
        {
            if (All.gameObject.activeSelf != IsThere) All.gameObject.SetActive(IsThere);
            if (Soul.gameObject.activeSelf != HasSoul) Soul.gameObject.SetActive(HasSoul);
        }
        // Something else took his hands.
        if (isHolding && !Crew.Now.Mine.HasControl) Hold(false);
    }

    void LateUpdate()
    {
        if (!All.gameObject.activeSelf || SoulFlight.IsOn) return;
        float delta = Time.deltaTime;
        time += delta;
        Listen(delta);
        Move(delta);
        bool isSeen = House.Now.IsPlaced(Room) && House.Now.Rooms[Room].IsShown;
        if (!HasSoul) return;
        if (isSeen) Look(delta);
        Hear();
    }

    void Listen(float delta)
    {
        if (said != State.Said)
        {
            (said, line, saying) = (State.Said, State.Says, 0f);
            if (line < 0)
            {
                (syllables, hunger, off) = (null, 0f, 0f);
                return;
            }
            Line words = SoulWords.LineOf(line);
            syllables = Manner.Syllables(words);
            if (House.Now.Here == Room) NightWords.Now.Read(words, "GERALD'S SOUL", "#a6dcf2");
        }
        saying += delta;
        bool isTalking = syllables != null && saying < SoulWords.LineOf(line).Length;
        (open, round) = isTalking ? Plan.MouthOf(syllables, saying) : (0f, 0f);
        off = Mathf.MoveTowards(off, isTalking && SoulWords.IsOff(line) ? 1f : 0f, delta * (isTalking ? 0.7f : 0.35f));
        hunger = Mathf.MoveTowards(hunger, SoulWords.Hunger(State.Waited), delta * 0.2f);
    }

    // ---- The cage

    static float Ease(float from, float to, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));

    void Move(float delta)
    {
        pull = Mathf.MoveTowards(pull, IsFree ? 0f : IsEverybody ? 1f : State.Hands != 0 ? 0.3f : 0f, delta * 2.5f);
        worn = State.Said == 0 ? 0f : Mathf.MoveTowards(worn, State.Worn, delta * 0.5f);
        for (int i = 0; i < Locks; i++)
        {
            bool isBroken = State.Worn >= (i + 1f) / Locks - 1e-4f;
            if (!isBroken) broke[i] = -1f;
            else if (broke[i] < 0f)
            {
                broke[i] = 0f;
                strain = 1f;
                Mixer.Here.Play("Soul lock", Padlocks[i].position, 0.9f);
            }
            else broke[i] += delta;
            Fall(i);
        }
        strain = Mathf.MoveTowards(strain, 0f, delta * 1.6f);
        if (IsFree && !wasFree)
        {
            Mixer.Here.Play("Soul bars", Swing.position + Vector3.up, 1f);
            Mixer.Here.Play("Soul free", Swing.position + Vector3.up, 0.9f);
        }
        wasFree = IsFree;

        // It leans towards whoever pulls, and swings when a lock gives way.
        Vector3 wanted = Vector3.zero;
        int hands = 0;
        foreach (int body in Crew.Now.Playing)
        {
            if ((State.Hands >> body & 1) == 0) continue;
            wanted += All.InverseTransformDirection(Vector3.ProjectOnPlane(Crew.Now.Bodies[body].transform.position - All.position, Vector3.up).normalized);
            hands++;
        }
        tilt = Vector3.Lerp(tilt, hands == 0 ? Vector3.zero : wanted / hands, 1f - Mathf.Exp(-3f * delta));
        float shakes = pull * 0.25f + strain * 1.2f + 0.5f * Mathf.InverseLerp(0.75f, 1f, hunger) * (1f - pull) * Mathf.Max(0f, Mathf.Sin(time * 0.77f)), swings = 0.5f + 1.5f * strain;
        Swing.localRotation = Quaternion.Euler(tilt.z * -1.6f * pull + swings * Mathf.Sin(time * 1.13f) * 0.7f + shakes * 0.35f * Mathf.Sin(time * 37f), swings * Mathf.Sin(time * 0.31f), tilt.x * 1.6f * pull + swings * Mathf.Sin(time * 0.97f + 1f) * 0.6f + shakes * 0.35f * Mathf.Sin(time * 41f));

        float free = State.Free, aside = Aside(free);
        for (int i = 0; i < Bars.Length; i++)
        {
            float at = Mathf.DeltaAngle(0f, SoulPlace.BarAt(i)), side = Mathf.Sign(at), front = Mathf.Clamp01(1f - (Mathf.Abs(at) - 15f) / 90f);
            // Those in the middle go furthest, the ones at the back stay where they are and are crowded.
            float turn = side * (Gives * worn * Locks * front * front + aside * front);
            Bars[i].localRotation = Quaternion.Euler(0f, turn + shakes * 0.6f * Mathf.Sin(time * (43f + i) + i * 2f), 0f) * Quaternion.Euler(0f, 0f, shakes * 0.5f * Mathf.Sin(time * 39f + i));
        }
        for (int i = 0; i < Hoops.Length; i++)
        {
            float side = i % 2 == 0 ? -1f : 1f, given = broke[i / 2] < 0f ? 0f : 13f * (1f - Mathf.Exp(-9f * broke[i / 2]) * Mathf.Cos(30f * broke[i / 2]));
            Hoops[i].localRotation = Quaternion.Euler(0f, side * (given + aside * 0.8f), 0f);
        }
        float lifts = free < 0f ? 0f : Ease(0.05f, 0.4f, free);
        Crown.localPosition = Vector3.up * (0.05f * lifts);
        Crown.localRotation = Quaternion.Euler(0f, 0f, 5f * lifts * Mathf.Exp(-0.8f * Mathf.Max(0f, free)) * Mathf.Sin(6f * free));
    }

    // The bars are drawn aside like a curtain: with a jerk, and then all the way.
    static float Aside(float free) => free < 0f ? 0f : Opens * (0.22f * Ease(0f, 0.18f, free) + 0.78f * Ease(0.4f, 1.5f, free)) + 3f * Mathf.Exp(-3f * Mathf.Max(0f, free - 1.5f)) * Mathf.Sin(14f * Mathf.Max(0f, free - 1.5f));

    // A padlock springs off and falls to the floor; a chain slides down to the rim.
    void Fall(int i)
    {
        float t = Mathf.Max(0f, broke[i]);
        float side = i % 2 == 0 ? 1f : -1f, floor = -SoulPlace.Base + 0.06f, high = lockAt[i].y - floor, up = 0.9f;
        float lands = (up + Mathf.Sqrt(up * up + 2f * Gravity * high)) / Gravity, again = 2f * Bounces * lands;
        float y = t < lands ? lockAt[i].y + up * t - Gravity / 2f * t * t : floor + Mathf.Max(0f, (t - lands) * (again - (t - lands)) * Gravity / 2f), flew = Mathf.Min(t, lands + again * 0.8f);
        Padlocks[i].localPosition = new Vector3(lockAt[i].x + side * 0.22f * flew, y, lockAt[i].z + 0.5f * flew);
        Padlocks[i].localRotation = lockTurn[i] * Quaternion.Euler(-88f * Mathf.Clamp01(t / lands), side * 70f * flew, side * 340f * flew * Mathf.Clamp01(1f - (t - lands)));
        if (t >= lands && t - Time.deltaTime < lands && t > 0f) Mixer.Here.Play("Chain clink", Padlocks[i].position, 0.8f);
        if (i >= Wraps.Length) return;
        float slid = Mathf.Min(1f, Gravity / 2f * t * t / 0.9f);
        Wraps[i].localPosition = wrapAt[i] + Vector3.down * (slid * 0.55f);
        Wraps[i].localRotation = wrapTurn[i] * Quaternion.Euler(0f, side * 40f * slid, 0f);
        Wraps[i].localScale = new Vector3(1f + 0.1f * slid, Mathf.Lerp(1f, 0.12f, slid), 1f + 0.1f * slid);
    }

    // ---- The soul

    void Look(float delta)
    {
        Vector3 eye = NearestEye(), at = Soul.InWindow(eye);
        float free = State.Free, comes = free < 0f ? 0f : Ease(0.9f, 3f, free), swells = free < 0f ? 0f : Ease(0.1f, Settings.FewFlashes.IsOn ? 2.6f : 1.4f, free);
        Soul.transform.localPosition = Vector3.Lerp(new Vector3(0f, SoulPlace.Hips, 0f), Outside, comes) + Vector3.up * (0.02f * Mathf.Sin(time * 0.9f));
        Soul.transform.localScale = Vector3.one * Mathf.Lerp(1f, Grown, comes);
        // It does not hang from anything: the cage swings around it.
        (Soul.Seen, Soul.Veiled) = (1f, 0.75f + 0.25f * swells);
        Soul.Warm = Mathf.Lerp(0.35f + 0.15f * Mathf.Sin(time * 1.7f) + 0.3f * pull, 1.2f, swells);
        Soul.Body.Bright = Mathf.Lerp(Bright * (1f - 0.35f * off + 0.5f * pull + 0.25f * strain), Settings.FewFlashes.IsOn ? Brightest * 0.6f : Brightest, swells * (1f - 0.45f * Ease(1.6f, 3f, free)));
        Soul.Show(free < 0f ? SoulActs.Caged(time, at, hunger, off, pull, Gives * worn * Locks) : SoulActs.Freed(time, free, at), delta);
        Soul.Speak(Mathf.Max(open, 0.35f * pull + 0.5f * (free < 0f ? 0f : Ease(0.2f, 0.9f, free) * (1f - Ease(2f, 2.6f, free)))), round);
        Vector3 view = Crew.Now.View.transform.position;
        Soul.HangVeil(time, 0.62f + 0.5f * comes, view);
        threads.Show(this, State.Hands, pull, time, Soul.HeartPlace, view);
    }

    // At whoever is nearest; while it comes out, at all of them in turn.
    Vector3 NearestEye()
    {
        Vector3 best = All.TransformPoint(0f, 1.5f, 3f);
        float least = float.PositiveInfinity;
        int count = 0, turn = (int)(Mathf.Max(0f, State.Free - 2.2f) / 0.9f);
        foreach (int body in Crew.Now.Playing)
        {
            if (Night.Now.IsDead(body) || Crew.Now.At(body).Room != Room) continue;
            Vector3 eye = Crew.Now.Bodies[body].Eye.position;
            float far = IsFree ? Mathf.Abs(count - turn % Mathf.Max(1, Crew.Now.Playing.Count)) : (eye - All.position).sqrMagnitude;
            count++;
            if (far >= least) continue;
            (best, least) = (eye, far);
        }
        return best;
    }

    void Hear()
    {
        if (!House.Now.IsPlaced(Room)) return;
        float soft = Settings.JumpScares.IsOn ? 1f : 0.7f;
        // The whisper goes along with its mouth, so that it says exactly these words without a word in it.
        Mixer.Here.Keep("Soul speaks", Soul.Body.Head, (0.05f + 0.85f * open) * Mathf.Lerp(0.75f, 1f, hunger), 1f - 0.05f * off);
        Mixer.Here.Keep("Soul under", Soul.Body.Head, 0.3f * off * open * soft);
        Mixer.Here.Keep("Soul strains", Swing, pull * (IsEverybody ? 0.8f : 0.35f), 0.92f + 0.2f * worn);
    }
}
