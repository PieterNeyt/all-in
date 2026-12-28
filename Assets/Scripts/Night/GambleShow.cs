using System.Collections.Generic;
using UnityEngine;

// How the pit boss looks at you: who he looks at, how he sits, what his hands do when they do not work, his mouth and his lamps. On every computer by itself from the state of GambleTable.
// After NightClock, that gives every lamp and the bounced light their strength.
[DefaultExecutionOrder(45)]
public class GambleShow : MonoBehaviour
{
    // Seconds since the house closed: the cards are turned, the lamps go out one by one, whoever is here is put at the door, and there is light again.
    const float FirstOut = 2.6f, OutEvery = 0.45f, Away = 4.3f, BackAt = 4.9f;
    // What is left of the light when he holds his breath, and when the house is closed.
    const float Hushed = 0.1f, Closed = 0.3f;
    // Seconds since he heard the demon: his finger is up, and the lamp is out.
    const float Finger = 0.45f, Blown = 1f;
    const float High = 0.95f, Shuts = 27f, Eats = 46f, SmokeLong = 11f;
    const int Smoke = 9;
    const string Name = "THE PIT BOSS", Colour = "#9cc4a0";

    public GambleTable Table;
    public GambleProps Props;
    public Room Room;
    public Transform Figure;
    // Over the bones, the skulls and the wheel.
    public Light[] Lamps;

    PitBossBody body;
    Puffs smoke;
    System.Func<int, (Vector3, float, float)> puff;
    RoomLight bounced;
    UnityEngine.UI.Image night;
    List<Plan.Syllable> syllables;
    readonly float[] power = { 1f, 1f, 1f };
    float saying, spoken, sinceFear = 60f, sinceCalm = 60f, creeps, looming, weight, still = 1f, untilTilt, tilt, haste;
    int said = -1;
    Color[] own;
    GambleFear fear;
    bool wasShut, isPut, hasLooked;
    Vector3 looks;
    Habit habit;
    float doing = 60f, untilHabit = 6f;
    int drums;

    // What he does while nobody lays anything.
    enum Habit { Drums, Tie, Beckons, Wipes, Rubs, Cracks }
    const int Habits = 6;
    const float HabitLong = 3.4f;

    GambleState State => Table.State;
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static float In(float from, float to, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));

    void Awake()
    {
        body = new PitBossBody(Figure);
        Props.Begin(Table, body);
        own = System.Array.ConvertAll(Lamps, l => l.color);
        (smoke, puff, bounced) = (new Puffs(Smoke, new Color(0.34f, 0.36f, 0.3f), 0.5f), Puff, Room.GetComponent<RoomLight>());
    }

    void OnDestroy() => smoke.Gone();

    void LateUpdate()
    {
        if (!Table.IsKnown) return;
        float delta = Time.deltaTime;
        Follow(delta);
        bool isPlaced = House.Now.IsPlaced(Table.Number), isThere = !LastDay.Now.IsUnderway;
        if (Figure.gameObject.activeSelf != isThere) Figure.gameObject.SetActive(isThere);
        if (State.IsShut && !isPut && Table.Since > Away) PutAtDoor();
        if (!isPlaced || !Room.IsShown) return;
        if (isThere) Pose(delta);
        Props.Place(delta);
        Shine(delta);
        if (isThere) smoke.Draw(Crew.Now.View, Table.Number, puff);
    }

    // What changed since the last frame, also when nobody sees it.
    void Follow(float delta)
    {
        if (State.IsShut != wasShut)
        {
            // Whoever comes in when it is over long ago is not put anywhere.
            (wasShut, isPut) = (State.IsShut, State.IsShut && Table.Since > Away);
        }
        // What happened before he came in is not told again.
        if (said < 0) (said, fear) = (State.Said, State.Fear);
        if (State.Fear != fear)
        {
            if (fear == GambleFear.None) sinceFear = 0f;
            if (State.Fear == GambleFear.None) sinceCalm = 0f;
            fear = State.Fear;
        }
        (sinceFear, sinceCalm, saying) = (sinceFear + delta, sinceCalm + delta, saying + delta);
        if (said == State.Said) return;
        said = State.Said;
        if (said == 0) return;
        Line line = GambleWords.LineOf(State.Says);
        (syllables, saying, spoken) = (Manner.Syllables(line), 0f, line.Length);
        if (!House.Now.IsPlaced(Table.Number)) return;
        Mixer.Here.Play(GambleWords.ClipOf(State.Says), body.Head.position, 0.9f * Settings.Characters.Value / 10f);
        if (House.Now.Here == Table.Number) NightWords.Now.Read(line, Name, Colour);
    }

    // ---- How he sits

    Vector3 EyeOf(int who) => transform.InverseTransformPoint(who == Crew.Now.Me ? Crew.Now.View.transform.position : RoomBody.InWorld(Crew.Now.StateOf(who), Table.Number).Place + Vector3.up * Crew.Now.Bodies[who].EyeHeight);

    // Whoever is on turn, or else whoever is nearest. Nobody: the two at the small table.
    int Looked()
    {
        int best = -1;
        float near = float.PositiveInfinity;
        for (int who = 0; who < Crew.Most; who++)
        {
            if (!Crew.Now.IsPlaying(who) || Crew.Now.IsGone(who) || Crew.Now.At(who).Room != Table.Number) continue;
            if (who == State.Turn) return who;
            float far = EyeOf(who).sqrMagnitude;
            if (far < near) (best, near) = (who, far);
        }
        return best;
    }

    static Vector3 HeadOver(GambleGame game) => game == GambleGame.Bones ? V(1.1f, 1.84f, -0.62f) : game == GambleGame.Wheel ? V(-0.85f, 1.86f, -0.62f) : V(0f, 1.86f, -0.66f);

    void Pose(float delta)
    {
        int who = Looked();
        Vector3 eye = who < 0 ? transform.InverseTransformPoint(Room.transform.TransformPoint(V(-4.5f, 1f, 3.5f))) : EyeOf(who);
        bool isAfraid = State.Fear != GambleFear.None, isBowed = State.Fear == GambleFear.Here;
        // The better it goes for you, the nearer he comes.
        creeps = Mathf.MoveTowards(creeps, Mathf.Clamp01(State.Net / (float)GambleRules.Ceiling), delta * 0.15f);
        still = Mathf.MoveTowards(still, isAfraid ? 0f : 1f, delta * 2.5f);
        weight += delta * still;
        float breath = still * 0.011f * Mathf.Sin(weight * 1.05f), sways = Mathf.Sin(weight * 0.23f) + 0.5f * Mathf.Sin(weight * 0.41f + 1f);
        // Now and then his head falls to the other side, slowly.
        if ((untilTilt -= delta * still) < 0f) (untilTilt, tilt) = (3.5f + 5f * Mathf.PerlinNoise1D(weight * 3.1f), 26f * (Mathf.PerlinNoise1D(weight * 7.7f + 5f) - 0.5f));

        (body.Lean, body.Roll, body.Twist, body.Tilt, body.Nod, body.Speed, body.Turns) = (6f, 1.6f * sways * still, 2.5f * Mathf.Sin(weight * 0.17f) * still, tilt * still, 0f, 3.2f, 5f);
        // Whoever comes to the table has him above it.
        float near = who < 0 ? 0f : Mathf.InverseLerp(3f, 1.6f, eye.z);
        body.Lean += 7f * near;
        (body.HeadAt, looks) = (Vector3.Lerp(V(0.05f * sways, 2.34f, -1.2f), V(0.05f * sways + 0.1f * Mathf.Clamp(eye.x, -2f, 2f), 2.02f, -0.85f), near), eye);
        if (State.Step != GambleStep.Open) (body.HeadAt, body.Lean, body.Twist) = (HeadOver(State.Game), 17f, HeadOver(State.Game).x * -7f);
        for (int i = 0; i < PitBossBody.Arms; i++) Rest(i, who >= 0);
        if (State.Step == GambleStep.Laid || State.Step == GambleStep.Runs) Tap(Table.Since);
        Fidget(delta, who >= 0);
        Props.AskHands(delta);
        float hunger = Props.Hunger;
        if (hunger > 0f) (body.HeadAt, body.Tilt) = (Vector3.Lerp(body.HeadAt, HeadOver(State.Game) + V(0f, -0.28f, 0.1f), Mathf.Clamp01(hunger)), 0f);
        if (Table.IsInspecting) Doubts(Table.Since);
        else if (hunger <= 0f && State.Step == GambleStep.Shows && Table.IsTold) Answers(Table.Since - Table.LaterFor);
        if (State.IsShut) Close(eye);
        // Three times, for his landlord.
        if (State.IsShut) foreach (float at in bells) if (Table.Since > GambleTable.RingsAt + at && Table.Since - delta <= GambleTable.RingsAt + at) Mixer.Here.Play("Bell", transform.TransformPoint(body.HeadAt));
        if (isAfraid) Hush(isBowed);
        if (!hasLooked) (body.LooksAt, hasLooked) = (looks, true);
        body.LooksAt = looks;
        float words = syllables != null && saying < spoken ? Plan.MouthOf(syllables, saying).open : 0f;
        body.Jaw = isBowed ? 0f : Mathf.Max(Shuts * words, Eats * hunger) + (State.IsShut && Table.Since > BackAt ? 7f : 1.5f * still * (1f + Mathf.Sin(weight * 1.05f)));
        if (hunger <= 0f && Table.IsTold && Table.IsMocked) Laughs(Table.Since - Table.LaterFor);
        Looms(eye, delta);
        body.Put(delta, breath);
    }

    // Flat on the felt, between the slates. They come closer when you win, and drum when nobody does anything.
    void Rest(int arm, bool isWatched)
    {
        float side = arm % 2 == 0 ? -1f : 1f, near = 0.34f * creeps;
        bool isLong = arm < 2, isIdle = State.Step is GambleStep.Open or GambleStep.Laid or GambleStep.Points && State.Fear == GambleFear.None;
        Vector3 wrist = isLong ? V(side * 1.24f, High + 0.13f, -0.5f + near) : V(side * 0.72f, High + 0.13f, -0.62f + near * 0.8f), fingers = Quaternion.Euler(8f, side * (isLong ? 14f : 6f), 0f) * Vector3.forward;
        bool isDrumming = isIdle && isWatched && habit == Habit.Drums && doing < HabitLong && drums == arm;
        body.Hands[arm] = new PitBossBody.Hand { Grip = wrist + fingers * 0.3f + Vector3.down * 0.135f, Fingers = fingers, Palm = Vector3.down, Pole = isLong ? V(side, 0.6f, -0.5f) : Props.Elbow(arm), Shut = 0.07f + 0.05f * Mathf.Sin(weight * 0.7f + arm), Drums = isDrumming ? 1f : 0f, Speed = 5.5f };
    }

    // A bow for who wins, and for who loses a head that goes back or aside. Not the same every round.
    void Answers(float since)
    {
        float does = Mathf.Sin(Mathf.PI * Mathf.Clamp01(since / 1.8f)), side = State.Round % 2 == 0 ? 1f : -1f;
        if (State.Gain > 0) (body.Nod, body.Tilt) = ((12f + 4f * (State.Round % 3)) * does, 6f * side * does);
        else (body.Nod, body.Tilt) = (State.Round % 3 == 0 ? -14f * does : 6f * does, 20f * side * does);
    }

    // At whoever had the wrong one, with his whole head.
    void Laughs(float since)
    {
        float does = In(0f, 0.2f, since) * (1f - In(2.1f, 2.6f, since)), shakes = Mathf.Sin(since * 26f);
        (body.Nod, body.Tilt, body.Turns) = (-16f * does + 5f * does * shakes, 9f * does * Mathf.Sin(since * 7f), 20f);
        body.Jaw = Mathf.Max(body.Jaw, does * (22f + 13f * shakes));
        if (since >= 0f && since - Time.deltaTime < 0f) Mixer.Here.Play("Book laughs", transform.TransformPoint(body.HeadAt)).pitch = 0.7f;
    }

    // In the dark he comes to you, and when there is light again he is still there.
    void Looms(Vector3 eye, float delta)
    {
        looming = Mathf.MoveTowards(looming, Props.Darkness > 0.5f && Settings.JumpScares.IsOn ? 1f : 0f, delta * (Props.Darkness > 0.5f ? 3f : 0.9f));
        if (looming <= 0f) return;
        float near = Mathf.SmoothStep(0f, 1f, looming);
        body.HeadAt = Vector3.Lerp(body.HeadAt, V(Mathf.Clamp(eye.x, -1f, 1f), Mathf.Clamp(eye.y + 0.18f, 1.6f, 2f), Mathf.Min(eye.z - 0.75f, 0.6f)), near);
        (body.Speed, body.Jaw) = (9f, Mathf.Max(body.Jaw, 16f * near));
    }

    // At the chip, and once he has bitten it at you: slowly no, with his head low.
    void Doubts(float since)
    {
        if (Props.ChipSeen is Vector3 chip)
        {
            (looks, body.Tilt) = (chip, 14f * In(1f, 1.5f, since));
            return;
        }
        float no = In(3.2f, 3.5f, since) * (1f - In(4.3f, 4.6f, since));
        looks += Vector3.right * (0.5f * no * Mathf.Sin((since - 3.2f) * 8f));
        body.Lean += 8f * no;
    }

    // Now and then something of his own, and never the same twice in a row.
    void Fidget(float delta, bool isWatched)
    {
        doing += delta;
        bool isFree = State.Step == GambleStep.Open && State.Fear == GambleFear.None && !State.IsShut && isWatched && Props.IsFree;
        if (!isFree && habit != Habit.Drums) doing = HabitLong;
        if (isFree && doing > HabitLong && (untilHabit -= delta) < 0f)
        {
            (habit, doing, untilHabit) = ((Habit)(((int)habit + Random.Range(1, Habits)) % Habits), 0f, Random.Range(2.5f, 9f));
            drums = Random.Range(0, PitBossBody.Arms);
        }
        if (doing >= HabitLong) return;
        float t = doing / HabitLong, does = Mathf.Sin(Mathf.PI * t);
        // Around his short arms, and not through them.
        float before = 1f - In(0.1f, 0.22f, t) * (1f - In(0.72f, 0.82f, t));
        switch (habit)
        {
            case Habit.Tie when t < 0.85f:
                // Both sides of his bow tie, and his chin up.
                foreach (int arm in longs) body.Hands[arm] = new PitBossBody.Hand { Grip = body.Tie + V((arm == 0 ? -0.19f : 0.19f) + 0.012f * Mathf.Sin(doing * 9f), 0f, 0.1f) + V(0f, -0.15f, 0.4f) * before, Fingers = V(arm == 0 ? 0.45f : -0.45f, 0.9f, -0.15f).normalized, Palm = V(0f, 0.1f, -1f), Pole = V(arm == 0 ? -1f : 1f, 0.5f, 0.1f), Shut = 0.3f, Speed = 6f };
                body.Nod = -12f * does;
                break;
            case Habit.Beckons when t < 0.85f:
                // Come closer.
                body.Hands[1] = new PitBossBody.Hand { Grip = V(0.95f, 1.5f, 0.05f), Fingers = V(-0.25f, 0.35f, 0.9f).normalized, Palm = V(-0.1f, 1f, -0.3f), Pole = V(1f, 0.6f, -0.2f), Shut = 0.25f + 0.35f * Mathf.Max(0f, Mathf.Sin(doing * 6f)), Speed = 6f };
                body.Tilt = 12f * does;
                break;
            case Habit.Beckons when t < 0.95f:
                // Turned around above the table.
                Props.Over(1, V(1.1f, High + 0.35f, -0.1f), 0.1f, 6f);
                break;
            case Habit.Wipes when t < 0.9f:
                Props.Over(0, V(-0.98f + 0.2f * Mathf.Sin(doing * 3.6f), High + 0.03f, 0.05f + 0.1f * Mathf.Cos(doing * 3.6f)), 0f, 9f);
                body.Nod = 10f * does;
                break;
            case Habit.Rubs when t < 0.9f:
                foreach (int arm in longs) body.Hands[arm] = new PitBossBody.Hand { Grip = V(arm == 0 ? -0.03f : 0.03f, 1.52f + (arm == 0 ? 0.05f : -0.05f) * Mathf.Sin(doing * 7f), -0.28f) + V(0f, 0.12f, 0.2f) * before, Fingers = V(arm == 0 ? 0.3f : -0.3f, 0.95f, 0.1f).normalized, Palm = V(arm == 0 ? 1f : -1f, 0.3f, 0f), Pole = V(arm == 0 ? -1f : 1f, 0.6f, -0.5f), Shut = 0f, Speed = 8f };
                break;
            case Habit.Cracks:
                // His neck, to one side and to the other.
                (body.Tilt, body.Turns) = (38f * (t < 0.45f ? In(0.05f, 0.2f, t) : t < 0.8f ? -In(0.5f, 0.6f, t) : 0f), 9f);
                break;
        }
    }
    static readonly int[] longs = { 0, 1 };

    // Two knocks on the wood: no more bets.
    void Tap(float since)
    {
        if (State.Step != GambleStep.Runs || since > 0.75f) return;
        int arm = State.Game == GambleGame.Wheel ? 1 : State.Game == GambleGame.Bones ? 3 : 1;
        PitBossBody.Hand hand = body.Hands[arm];
        hand.Grip += Vector3.up * (0.09f * Mathf.Abs(Mathf.Sin(since * Mathf.PI / 0.3f)));
        (hand.Shut, hand.Speed) = (0.5f, 18f);
        body.Hands[arm] = hand;
        foreach (float at in knocks) if (since > at && since - Time.deltaTime <= at) Mixer.Here.Play("Gamble knock", transform.TransformPoint(hand.Grip), 0.8f);
    }
    static readonly float[] bells = { 0f, 0.6f, 1.2f };
    static readonly float[] knocks = { 0.3f, 0.6f };

    // He hears him first: a finger up, his head to that door, one hand on the lamp and the other two over what lies on the table. When he is here: nothing moves any more.
    void Hush(bool isBowed)
    {
        Vector3 from = transform.InverseTransformPoint(Room.transform.TransformPoint(State.From)) + Vector3.up * 1.7f;
        (body.Lean, body.Roll, body.Twist, body.Tilt, body.Turns) = (isBowed ? 30f : 4f, 0f, 0f, 0f, isBowed ? 2.5f : 7f);
        body.HeadAt = isBowed ? V(0f, 1.72f, -0.75f) : V(0.05f, 2.02f, -0.95f);
        looks = isBowed ? V(0f, 0.6f, 0.4f) : from;
        for (int i = 0; i < PitBossBody.Arms; i++) Rest(i, false);
        Vector3 coins = Props.Coins;
        if (State.Stake > 0) for (int arm = State.Game == GambleGame.Skulls ? 3 : 2; arm < 4; arm++) Props.Over(arm, V(Mathf.Clamp(coins.x, -1.2f, 1.2f) + (arm == 2 ? -0.17f : 0.17f), High + 0.1f, State.Game == GambleGame.Skulls ? 0.25f : Mathf.Min(coins.z, 0.15f)), 0.3f, 7f);
        if (isBowed) return;
        body.Hands[0] = new PitBossBody.Hand { Grip = V(-0.3f, 2.1f, -0.38f), Fingers = V(0.04f, 1f, 0.1f).normalized, Palm = V(0.2f, 0f, 1f), Pole = V(-1f, -0.2f, 0.1f), Shut = 0f, Counts = true, Speed = 6f };
        if (sinceFear > Finger && sinceFear < Blown + 0.35f) body.Hands[1] = new PitBossBody.Hand { Grip = V(0.12f, 2.66f, -0.1f), Fingers = V(-0.3f, 0.75f, 0.6f).normalized, Palm = V(-0.5f, -0.4f, 0.6f), Pole = V(1f, -0.3f, 0f), Shut = sinceFear < Blown - 0.1f ? 0.15f : 0.5f, Speed = 7f };
    }

    // Far over the table, and he does not look away any more.
    void Close(Vector3 eye)
    {
        if (Table.Since < Away - 0.8f) return;
        (body.Lean, body.Twist, body.Speed, body.Turns) = (36f, 0f, 4f, 9f);
        body.HeadAt = V(Mathf.Clamp(eye.x * 0.35f, -1.3f, 1.3f), 1.78f, 0.75f);
        for (int arm = 0; arm < PitBossBody.Arms; arm++)
        {
            float side = arm % 2 == 0 ? -1f : 1f;
            Props.Over(arm, V(side * (arm < 2 ? 1.25f : 0.5f), High + 0.05f, 0.52f), 0.62f, 5f);
        }
    }

    // In the dark: everybody who was in the room stands before the way out again.
    void PutAtDoor()
    {
        isPut = true;
        Crew crew = Crew.Now;
        if (crew.At(crew.Me).Room != Table.Number || !crew.Mine.HasControl || crew.IsGone(crew.Me) || Hunter.Now.IsHidden(crew.Me) || Maid.Now.Has(crew.Me) || Ducts.Now.Holds(crew.Me) || Trips.Now.IsTripping(crew.Me)) return;
        NightEyes.Now.Blink();
        House.Now.Bring(new RoomSpot(Table.Number, V(crew.Me * 0.7f - 1.05f, 0f, -4.5f), 0f));
        Mixer.Here.Play("Gamble put out", crew.View.transform.position, 0.8f);
    }

    // ---- His lamps

    void Shine(float delta)
    {
        float sum = 0f;
        for (int i = 0; i < Lamps.Length; i++)
        {
            float wanted = 1f, speed = 1.4f;
            // He gives them back one after the other.
            if (State.Fear == GambleFear.None && sinceCalm < 0.3f + 0.25f * i) wanted = power[i];
            if (State.Fear != GambleFear.None && sinceFear > Blown + 0.12f * Mathf.Abs(i - 1)) (wanted, speed) = (Hushed, 14f);
            if (State.IsShut && Table.Since > FirstOut + OutEvery * Order(i)) (wanted, speed) = (Table.Since < BackAt ? 0f : Closed, Table.Since < BackAt ? 20f : 0.35f);
            float before = power[i];
            power[i] = Mathf.MoveTowards(before, wanted, delta * speed);
            if (before > 0.6f && power[i] <= 0.6f) Mixer.Here.Play("Gamble lamp out", Lamps[i].transform.position, 0.8f);
            float now = power[i] * (1f - Props.Darkness);
            // Not the strength: NightClock only creeps back to its own.
            Lamps[i].color = own[i] * now;
            sum += now;
        }
        bounced.Power *= Mathf.Lerp(0.12f, 1f, sum / Lamps.Length);
        // Also what shines from elsewhere. Whoever thought of goggles or a torch sees him shuffle.
        float black = IsLightened ? 0f : Props.Darkness;
        if (night == null && black > 0f) night = Paper.Block("Dark", Paper.Screen("Gamble dark", -50).transform, Vector2.zero, Vector2.one * 9000f, Color.black);
        if (night == null) return;
        night.enabled = black > 0f;
        night.color = new Color(0f, 0f, 0f, 0.985f * black);
    }

    // His own goggles, or the torch of anybody in here.
    bool IsLightened
    {
        get
        {
            if (Tools.Now.IsWearing(Crew.Now.Me)) return true;
            for (int body = 0; body < Crew.Most; body++) if (Crew.Now.IsPlaying(body) && Crew.Now.At(body).Room == Table.Number && Tools.Now.IsLit(body)) return true;
            return false;
        }
    }

    // The middle one last.
    static int Order(int lamp) => lamp == 1 ? 2 : lamp / 2;

    // Under the lamps, where somebody still smokes.
    (Vector3 at, float size, float strength) Puff(int i)
    {
        float t = Mathf.Repeat(Time.time / SmokeLong + i / (float)Smoke, 1f), own = Mathf.Sin(i * 12.9f) * 43.7f, x = (i % 3 - 1) * 1.9f + 0.4f * Mathf.Sin(own);
        Vector3 at = V(x + 0.35f * Mathf.Sin(t * 5f + own), 1.5f + 1.3f * t, 0.1f + 0.45f * Mathf.Cos(own + t * 3f));
        return (transform.TransformPoint(at), 0.7f + 1.1f * t, 0.055f * Mathf.Sin(Mathf.PI * t) * power[i % 3]);
    }
}
