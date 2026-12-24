using System;
using UnityEngine;

// How the game after dinner looks and sounds on this computer: he stands up, laughs in the doorway and slams the door;
// then everything that shows how far the table is. After DinnerShow and DinnerPoses, on top of what those two did.
[DefaultExecutionOrder(33)]
public class DinnerNight : MonoBehaviour
{
    const float RisesFor = 1.7f, SeatHigh = 0.74f, ChairBack = 0.45f, BackAfter = 1.9f, Shakes = 0.9f, Hops = 0.62f, DustFalls = 2f, Bucks = 0.9f, Refuses = 0.45f, Slides = 1.1f, Compares = 6f;
    static float TablePower = 45f, FifthPower = 60f, PlacePower = 1.6f, SlamShake = 3.2f;

    public DinnerTable Table;
    public Gait Host;
    public Door HallDoor;
    // Nobody comes past him while the door is open.
    public BoxCollider Guard;
    public Light[] Lamps;
    public RoomLight Bounce;
    public Transform HostChair, Dust;
    // Jump up when the door slams.
    public Transform[] Loose;
    public Transform[] Chairs, Helmets, PlaceCards, Cards, LidPlates;
    // The candle beside a card that lies right; in the order of the cards.
    public Transform[] PlaceFlames;
    public Light TableLight, FifthLight;
    // After a mistake: on the sign of that chair and on the guest of that card, so that both can be compared.
    public Light[] WrongLights;
    public Transform[] ChairSigns, Boards;

    float[] full, hops;
    Vector3[] places;
    Quaternion[] seatTurns, helmets;
    readonly float[] sinceRight = { 100f, 100f, 100f, 100f };
    Vector3 hostChair;
    float since = 100f, sinceBang = 100f, sinceWrong = 100f, sinceOut = 100f, light = 1f, shiver;
    int locks, refused = -1, drawnUntil;
    bool isLaughing, isShaking, isAnswered;

    // Unpacked at the start, because nothing may stutter when he laughs and slams the door.
    public static readonly string[] Sounds = { "Throne scrapes", "Host laughs", "Hall door slams", "Armours rattle", "Cutlery", "Pip shrieks", "Door lock", "Host behind the door once", "Host behind the door twice", "Host behind the door again", "Castle moves", "Blink", "Chandelier drops" };
    static readonly string[] Answers = { "Host behind the door once", "Host behind the door twice", "Host behind the door again" };
    // The fourth mistake, or he sits down before your eyes: for a second nothing burns.
    bool IsOut => sinceOut < 1.2f || State.Mistakes == 4 && sinceWrong > DinnerLaugh.Answers && sinceWrong < DinnerLaugh.Answers + 1.2f;

    DinnerState State => Table.State;
    static Transform View => NetStage.Now.View.transform;

    void Awake()
    {
        full = Array.ConvertAll(Lamps, l => l.intensity);
        places = Array.ConvertAll(Loose, t => t.localPosition);
        hops = Array.ConvertAll(Loose, _ => UnityEngine.Random.Range(0.05f, 0.16f));
        seatTurns = Array.ConvertAll(Chairs, c => c.localRotation);
        helmets = new Quaternion[Helmets.Length];
        hostChair = HostChair.localPosition;
        Table.Told += Tell;
    }

    void Start()
    {
        Mixer.Here.Prepare(Sounds);
        // The dust is drawn under the floor for a few frames, so that the slam is not the first time.
        drawnUntil = Time.frameCount + 6;
        Tune.Slider("Dinner/Light on the table", () => TablePower, v => TablePower = v, 0f, 300f, this);
        Tune.Slider("Dinner/Light on the fifth place", () => FifthPower, v => FifthPower = v, 0f, 300f, this);
        Tune.Slider("Dinner/Light of a card that lies right", () => PlacePower, v => PlacePower = v, 0f, 10f, this);
        Tune.Slider("Dinner/Slam shakes (degrees)", () => SlamShake, v => SlamShake = v, 0f, 10f, this);
    }

    void OnDestroy() => Table.Told -= Tell;

    static AudioSource Play(string name, Vector3 place, float loudness = 1f) => Mixer.Here.Play(name, place, loudness);

    void Tell(DinnerState before)
    {
        DinnerState now = State;
        // At once: where he sits is read from his chair.
        if (now.HostSeat == DinnerState.HeadOfTable) HostChair.localPosition = hostChair;
        if (before == null)
        {
            (since, sinceBang, sinceWrong, locks) = (100f, 100f, 100f, 2);
            for (int i = 0; i < 4; i++) sinceRight[i] = 100f;
            StopLaughing();
            return;
        }
        if (now.Play != before.Play)
        {
            since = 0f;
            if (now.Play == DinnerPlay.Rises) Play("Throne scrapes", HostChair.position);
            if (now.Play == DinnerPlay.Laughs)
            {
                // Everywhere at once: nobody may miss it, wherever they stand.
                Mixer.Here.Sting("Host laughs");
                for (int i = 0; i < Helmets.Length; i++) helmets[i] = Helmets[i].localRotation;
                isLaughing = true;
            }
            if (now.Play == DinnerPlay.Slams) (sinceBang, locks) = (-1f, 0);
        }
        int lies = now.CountRight();
        for (int i = 0; i < 4; i++)
        {
            int seat = now.Right[i];
            if (now.Cards[i] != seat || before.Cards[i] == seat || now.Step != DinnerStep.Puzzle) continue;
            sinceRight[i] = 0f;
            // One tone higher for every guest that sits.
            Play("Bell", PlaceCards[seat].position, 0.7f).pitch = 0.8f + 0.13f * lies;
        }
        if (now.Mistakes > before.Mistakes)
        {
            (sinceWrong, isAnswered) = (0f, false);
            refused = Array.FindIndex(before.Cards, c => c <= DinnerState.InHand && now.Cards[Array.IndexOf(before.Cards, c)] == DinnerState.UnderLid);
            Play("Wood knock", Chairs[now.Refused].position);
            Play("Creak", Chairs[now.Refused].position).pitch = 0.6f;
        }
        if (now.Outs > before.Outs)
        {
            sinceOut = 0f;
            Play("Blink", HostChair.position + Vector3.up);
        }
        if (now.IsFifthOpen && !before.IsFifthOpen) Play("Bell", FifthLight.transform.position).pitch = 0.6f;
    }

    void Update()
    {
        float delta = Time.deltaTime;
        (since, sinceWrong, sinceOut) = (since + delta, sinceWrong + delta, sinceOut + delta);
        if (State.Play == DinnerPlay.Slams) Slam(delta);
        else sinceBang += delta;
        Guard.enabled = State.Play > DinnerPlay.None && State.Play < DinnerPlay.On && !(State.Play == DinnerPlay.Slams && HallDoor.IsShut);
        Shine(delta);
        bool isPushed = State.Play > DinnerPlay.None && State.HostSeat != DinnerState.HeadOfTable;
        HostChair.localPosition = Vector3.Lerp(HostChair.localPosition, hostChair + Vector3.forward * (isPushed ? ChairBack : 0f), 1f - Mathf.Exp(-5f * delta));
        MoveChairs(delta);
        if (sinceWrong < Refuses + Slides && refused >= 0) SlideBack(Cards[refused], PlaceCards[State.Refused], LidPlates[Array.IndexOf(State.Under, refused)]);
        Compare();
        if (!isAnswered && sinceWrong > DinnerLaugh.Answers) Answer();
        Jump();
        Rattle();
    }

    // Both signs beat together, long enough to look from one to the other.
    void Compare()
    {
        bool isOn = sinceWrong < Compares && refused >= 0 && !IsOut;
        float beat = isOn ? 0.5f - 0.5f * Mathf.Cos(sinceWrong * 6f) : 0f;
        for (int i = 0; i < ChairSigns.Length; i++) ChairSigns[i].localScale = Vector3.one * (isOn && i == State.Refused ? 1f + 0.35f * beat : 1f);
        foreach (Light lamp in WrongLights) lamp.enabled = isOn;
        if (!isOn) return;
        int guest = DinnerRules.GuestOf[refused];
        // Every guest hangs there twice: the one that is closest.
        Transform one = Boards[guest], two = Boards[guest + 4], board = (one.position - View.position).sqrMagnitude < (two.position - View.position).sqrMagnitude ? one : two;
        WrongLights[0].transform.position = ChairSigns[State.Refused].position - ChairSigns[State.Refused].forward * 0.45f;
        WrongLights[1].transform.position = board.position + Vector3.down * 0.27f + (View.position - board.position).normalized * 0.55f;
        foreach (Light lamp in WrongLights) lamp.intensity = PlacePower * (0.6f + 2.4f * beat);
    }

    // It lies there for a moment, and then goes home over the table.
    void SlideBack(Transform card, Transform place, Transform lid)
    {
        float t = Mathf.SmoothStep(0f, 1f, (sinceWrong - Refuses) / Slides);
        card.position = Vector3.Lerp(place.position, lid.position, t) + Vector3.up * (0.05f + 0.04f * t);
        card.rotation = Quaternion.Slerp(place.rotation * Quaternion.Euler(0f, 180f, 0f), card.rotation, t);
    }

    // From the side of the door, and never so far that somebody misses it.
    void Answer()
    {
        isAnswered = true;
        if (State.Mistakes == 0) return;
        if (State.Mistakes == 4)
        {
            sinceBang = 0f;
            Mixer.Here.Sting("Hall door slams");
            return;
        }
        Vector3 door = HallDoor.transform.position + Vector3.up * 1.6f;
        Play(Answers[State.Mistakes - 1], Vector3.MoveTowards(View.position, door, 9f - 2f * State.Mistakes));
    }

    // The door of this computer goes when its own state says so. The blow comes when it is really shut.
    void Slam(float delta)
    {
        if (sinceBang < 0f)
        {
            if (!HallDoor.IsShut)
            {
                HallDoor.Hurry();
                return;
            }
            sinceBang = 0f;
            Mixer.Here.Sting("Hall door slams");
            foreach (int i in new[] { 1, 6, 11, 14 }) Play("Cutlery", Chairs[i].position + Vector3.up, 0.8f);
            Play("Armours rattle", Helmets[0].position);
            Dust.gameObject.SetActive(true);
            return;
        }
        float before = sinceBang;
        sinceBang += delta;
        if (before < 0.35f && sinceBang >= 0.35f) Play("Pip shrieks", Chairs[DinnerRules.SeatOfTourist].position + Vector3.up * 1.1f);
        // Twice around.
        if (locks >= 2 || sinceBang < 1.5f + 0.7f * locks) return;
        locks++;
        Play("Door lock", HallDoor.transform.position + new Vector3(0f, 1.2f, 1f));
    }

    // All lamps of the hall go up and down together, and their flames with them (Flicker).
    void Shine(float delta)
    {
        float wanted = 1f, speed = 0.8f;
        if (isLaughing) (wanted, speed) = (1f - 0.7f * DinnerLaugh.Strength(since) * Mathf.PerlinNoise(Time.time * 9f, 2f), 12f);
        if (State.Play == DinnerPlay.Slams && sinceBang >= 0f && sinceBang < BackAfter) (wanted, speed) = (0.16f, 14f);
        if (sinceWrong < 5f) speed = 3f;
        if (IsOut) (wanted, speed) = (0f, 14f);
        light = Mathf.MoveTowards(light, wanted, speed * delta);
        for (int i = 0; i < Lamps.Length; i++) Lamps[i].intensity = full[i] * light;
        Bounce.Power = light;
        TableLight.intensity = Mathf.MoveTowards(TableLight.intensity, State.Play == DinnerPlay.On && State.Step == DinnerStep.Puzzle ? TablePower : 0f, TablePower * 0.8f * delta);
        FifthLight.intensity = Mathf.MoveTowards(FifthLight.intensity, !State.IsFifthOut || State.Step > DinnerStep.Reward ? 0f : State.IsFifthOpen ? FifthPower * 1.8f : FifthPower, FifthPower * 0.9f * delta);
        if (IsOut) (TableLight.intensity, FifthLight.intensity) = (0f, 0f);
    }

    // Somebody takes the right chair, and nobody sees who it is. The wrong chair bucks.
    void MoveChairs(float delta)
    {
        for (int i = 0; i < 4; i++)
        {
            int seat = State.Right[i];
            bool isRight = State.IsRight(i);
            float t = sinceRight[i] += delta;
            PlaceFlames[i].gameObject.SetActive(isRight && !IsOut);
            if (!isRight) continue;
            PlaceFlames[i].position = PlaceCards[seat].position + Vector3.forward * 0.24f;
            PlaceFlames[i].GetComponentInChildren<Light>().intensity = PlacePower * Mathf.Clamp01(t) * (0.8f + 0.4f * Mathf.PerlinNoise(Time.time * 5f, i * 7f));
            if (!State.IsFifthOut) Chairs[seat].localPosition += seatTurns[seat] * Vector3.forward * (0.12f * Mathf.SmoothStep(0f, 1f, (t - 0.6f) / 0.4f) - 0.3f * Mathf.Sin(Mathf.Clamp01(t / 0.7f) * Mathf.PI));
        }
        if (sinceWrong > Bucks || State.Refused < 0) return;
        float left = 1f - sinceWrong / Bucks;
        Transform wrong = Chairs[State.Refused];
        wrong.localRotation *= Quaternion.Euler(Mathf.Sin(sinceWrong * 38f) * 16f * left, 0f, Mathf.Sin(sinceWrong * 29f) * 6f * left);
        wrong.localPosition += Vector3.up * (0.12f * Mathf.Abs(Mathf.Sin(sinceWrong * 19f)) * left);
    }

    void Jump()
    {
        // Once high and once a little.
        float t = Mathf.Max(0f, sinceBang) / Hops, high = t >= 1f ? 0f : t < 0.62f ? Mathf.Sin(t / 0.62f * Mathf.PI) : 0.25f * Mathf.Sin((t - 0.62f) / 0.38f * Mathf.PI);
        for (int i = 0; i < Loose.Length; i++) Loose[i].localPosition = places[i] + Vector3.up * (hops[i] * high);
        if (!Dust.gameObject.activeSelf) return;
        float fallen = Mathf.Max(0f, sinceBang) / DustFalls;
        Dust.localPosition = Vector3.up * Mathf.Lerp(6f, -5f, fallen * fallen);
        if (fallen >= 1f && Time.frameCount > drawnUntil) Dust.gameObject.SetActive(false);
    }

    void Rattle()
    {
        if (!isLaughing) return;
        if (State.Play != DinnerPlay.Laughs || since >= DinnerLaugh.Length)
        {
            StopLaughing();
            return;
        }
        float much = DinnerLaugh.Strength(since);
        for (int i = 0; i < Helmets.Length; i++) Helmets[i].localRotation = helmets[i] * Quaternion.Euler(Mathf.Sin(since * 47f + i) * 5f * much, Mathf.Sin(since * 39f + i * 2f) * 9f * much, 0f);
        if ((shiver -= Time.deltaTime) > 0f || much < 0.4f) return;
        shiver = 0.9f;
        Play("Armours rattle", Helmets[UnityEngine.Random.Range(0, Helmets.Length)].position, much);
    }

    void StopLaughing()
    {
        if (!isLaughing) return;
        isLaughing = false;
        for (int i = 0; i < Helmets.Length; i++) Helmets[i].localRotation = helmets[i];
        Host.Face.Mouth.Show(0f, 0f);
        Host.Face.Skin.Show(0f, 0f);
    }

    void LateUpdate()
    {
        if (Host.gameObject.activeInHierarchy)
        {
            if (State.Play == DinnerPlay.Rises && since < RisesFor) Rise(Host.Walker, Mathf.SmoothStep(0f, 1f, since / RisesFor));
            if (isLaughing) Laugh(Host.Walker);
        }
        Shake();
    }

    // Gait has him on his feet already; until then he comes up from the seat.
    void Rise(Walker walker, float up)
    {
        Vector3 forward = walker.transform.forward, stands = walker.Body.position, sits = walker.transform.position - forward * 0.42f;
        sits.y = SeatHigh;
        var feet = new[] { walker.Legs[0].End.position, walker.Legs[1].End.position };
        walker.Body.position = Vector3.Lerp(sits, stands, up);
        for (int i = 0; i < 2; i++) walker.Legs[i].Reach(feet[i], forward + Vector3.up, forward);
    }

    // First behind his hand. Then the head goes back, the shoulders go along and the arms go wide.
    void Laugh(Walker walker)
    {
        float much = DinnerLaugh.Strength(since), beat = DinnerLaugh.Beat(since), wide = Mathf.SmoothStep(0f, 1f, (much - 0.35f) / 0.6f);
        Vector3 right = walker.transform.right, forward = walker.transform.forward;
        walker.Body.position += Vector3.up * (0.035f * beat);
        walker.Body.rotation = Quaternion.AngleAxis(-13f * much + 4f * beat, right) * walker.Body.rotation;
        walker.Head.rotation = Quaternion.AngleAxis(-34f * wide + 8f * beat, right) * walker.Head.rotation;
        for (int i = 0; i < 2; i++)
        {
            Vector3 low = walker.Arms[i].End.position;
            if (i == 1) low = Vector3.Lerp(low, walker.Head.position + forward * 0.2f, Mathf.Clamp01(since / 0.35f));
            Vector3 high = walker.Arms[i].Upper.position + right * (i == 0 ? -0.5f : 0.5f) + Vector3.up * (0.22f + 0.1f * beat) + forward * 0.16f;
            walker.Hand(i, Vector3.Lerp(low, high, wide), 0.6f);
        }
        Host.Face.Mouth.Show(Mathf.Clamp01(0.25f * wide + beat * 1.1f), 0f);
        Host.Face.Skin.Show(beat, 0.6f * much);
    }

    // Only the camera, not the eyes of the body: nobody walks askew because of it.
    void Shake()
    {
        float much = sinceBang >= 0f && sinceBang < Shakes ? Mathf.Exp(-4.5f * sinceBang) * SlamShake : isLaughing ? 0.3f * DinnerLaugh.Beat(since) * DinnerLaugh.Strength(since) : 0f;
        if (Settings.CalmCamera.IsOn) much *= 0.15f;
        if (much <= 0f && !isShaking) return;
        isShaking = much > 0f;
        View.localRotation = isShaking ? Quaternion.Euler(Mathf.Sin(Time.time * 71f) * much, Mathf.Sin(Time.time * 53f) * much * 0.6f, Mathf.Sin(Time.time * 61f) * much * 0.7f) : Quaternion.identity;
    }
}
