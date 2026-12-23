using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Random = UnityEngine.Random;

// Don't look away in the great hall. The host runs the rules; both computers show what comes out of them.
// After the players and the partner have moved.
[DefaultExecutionOrder(5)]
public class HuntGame : MonoBehaviour, IHuntWorld
{
    const float MostUnseen = 0.4f, HookHigh = 2.35f, HangTurn = 65f, MouseSpeed = 0.09f, FullDark = 0.93f, MoonDark = 0.04f, Stroke = 1.6f;
    static readonly Color Green = new Color(0.35f, 1f, 0.4f);
    static readonly Vector3 Freed = new Vector3(2.25f, 0f, 24f);
    static float FaceFar = 0.5f, ScareSeconds = 0.18f, TinkleFar = 5f, GlowPower = 90f;

    public NetStage Stage;
    public Midnight Clock;
    public Gait Host;
    // As many as there are keys, always in the same order.
    public Transform[] KeyModels, Portraits;
    public Transform Candle, Flame, Camera, Bell;
    public Light[] Moons;

    public HuntState State = new HuntState { Hung = -1, Taken = -1 };
    public HuntSpot[] Keys { get; private set; }
    // 0 is the nerd, 1 the big one.
    public int Me { get; private set; }
    public bool IsAlone => Stage.Partner.enabled;
    public string Prompt { get; private set; } = "";
    // From 0 to 1, for the lids on this screen.
    public float Shut { get; private set; }

    readonly Player[] players = new Player[2];
    readonly HuntBody[] bodies = new HuntBody[2];
    readonly HuntWish[] wishes = new HuntWish[2];
    readonly HuntBuddy buddy = new HuntBuddy();
    readonly Collider[] inside = new Collider[16];
    readonly RaycastHit[] below = new RaycastHit[16];
    HuntRules rules;
    HuntScreen screen;
    HuntState shown;
    Lines.Entry[] lines;
    AudioSource breath;
    Light candleLight, flash, beam, faceLight;
    Quaternion[] hung;
    float[] moonlight;
    Vector3 hostAt;
    float unseen, tinkle, closeCall, buddyTurn, buddyUp, sinceOver, sinceTaken, ownBlink, shaking, lastPortrait = -1f;
    int pose = -1, wasHung = -1, struck;
    bool wasEating, isTakenShown, wasAway;

    void Start()
    {
        for (int i = 0; i < 2; i++) players[i] = Array.Find(Stage.Bodies, b => b.Who == (i == 0 ? Speaker.Nerd : Speaker.Driver));
        lines = Lines.Read(Resources.Load<TextAsset>("hunt").text);
        hung = Array.ConvertAll(Portraits, p => p.localRotation);
        moonlight = Array.ConvertAll(Moons, m => m.intensity);
        candleLight = NewLight("Candle in the hand", LightType.Point, new Color(1f, 0.74f, 0.42f), 6f);
        flash = NewLight("Flash", LightType.Point, Color.white, 16f);
        beam = NewLight("Painted eyes", LightType.Spot, new Color(1f, 0.93f, 0.62f), 26f);
        (beam.spotAngle, beam.innerSpotAngle) = (17f, 6f);
        faceLight = NewLight("On his face", LightType.Point, new Color(1f, 0.6f, 0.34f), 1.6f);
        breath = Mixer.Here.Loop("Breath", Host.transform, 0.85f);
        // The chain of the last scene is not here, and nobody walks before the first round.
        foreach (Player player in players) player.HasControl = false;
        if (Session.Decides)
        {
            Physics.SyncTransforms();
            rules = new HuntRules(this, new HuntGround(this, HuntRules.Starts[0]), (uint)Environment.TickCount);
            State = rules.Now;
        }
        Stage.Chain.Tugged += who => rules?.Tug(who == players[0] ? 0 : 1);
        screen = gameObject.AddComponent<HuntScreen>();
        screen.Game = this;
        AddTuning();
    }

    Light NewLight(string name, LightType type, Color color, float range)
    {
        var light = new GameObject(name).AddComponent<Light>();
        light.transform.SetParent(transform, false);
        (light.type, light.color, light.range, light.intensity) = (type, color, range, 0f);
        return light;
    }

    void AddTuning()
    {
        Tune.Slider("Hunt/Seconds in an hour", () => HuntRules.HourLength, v => HuntRules.HourLength = v, 10f, 120f);
        Tune.Slider("Hunt/Dark at a stroke (s)", () => HuntRules.OutTime, v => HuntRules.OutTime = v, 0f, 6f);
        Tune.Slider("Hunt/A broken rule costs (s)", () => HuntRules.Penalty, v => HuntRules.Penalty = v, 0f, 60f);
        Tune.Slider("Hunt/Eyes/Shut after (s)", () => HuntRules.BlinkAfter, v => HuntRules.BlinkAfter = v, 3f, 40f);
        Tune.Slider("Hunt/Eyes/Shut by themselves for (s)", () => HuntRules.ForcedBlink, v => HuntRules.ForcedBlink = v, 0f, 2f);
        Tune.Slider("Hunt/Eyes/A blink you choose (s)", () => HuntRules.ChosenBlink, v => HuntRules.ChosenBlink = v, 0f, 2f);
        Tune.Slider("Hunt/Host/Strolls", () => HuntRules.Stroll, v => HuntRules.Stroll = v, 0f, 5f);
        Tune.Slider("Hunt/Host/Hurries", () => HuntRules.Hurry, v => HuntRules.Hurry = v, 0f, 8f);
        Tune.Slider("Hunt/Host/Faster every hour", () => HuntRules.PerHour, v => HuntRules.PerHour = v, 0f, 0.5f);
        Tune.Slider("Hunt/Host/Faster in the dark", () => HuntRules.InTheDark, v => HuntRules.InTheDark = v, 1f, 5f);
        Tune.Slider("Hunt/Host/Notices you at (m)", () => HuntRules.NoticesAt, v => HuntRules.NoticesAt = v, 0f, 20f);
        Tune.Slider("Hunt/Host/Time to turn around (s)", () => HuntRules.CatchTime, v => HuntRules.CatchTime = v, 0f, 3f);
        Tune.Slider("Hunt/Host/Rests after a catch (s)", () => HuntRules.RestTime, v => HuntRules.RestTime = v, 0f, 30f);
        Tune.Slider("Hunt/Hook/Seconds", () => HuntRules.HangTime, v => HuntRules.HangTime = v, 10f, 180f);
        Tune.Slider("Hunt/Hook/Taking down (s)", () => HuntRules.FreeTime, v => HuntRules.FreeTime = v, 0.2f, 10f);
        Tune.Slider("Hunt/Hook/Rattle once in (s)", () => HuntRules.RattleRest, v => HuntRules.RattleRest = v, 1f, 60f);
        Tune.Slider("Hunt/Hook/Shine", () => GlowPower, v => GlowPower = v, 0f, 400f);
        Tune.Slider("Hunt/Things/Candle burns (s)", () => HuntRules.CandleTime, v => HuntRules.CandleTime = v, 5f, 200f);
        Tune.Slider("Hunt/Things/Candle keeps him at (m)", () => HuntRules.CandleFar, v => HuntRules.CandleFar = v, 0f, 10f);
        Tune.Slider("Hunt/Things/Flash holds him (s)", () => HuntRules.FreezeTime, v => HuntRules.FreezeTime = v, 0f, 20f);
        Tune.Slider("Hunt/Things/Bell calls him (s)", () => HuntRules.BellTime, v => HuntRules.BellTime = v, 0f, 30f);
        Tune.Slider("Hunt/Things/A key is heard from (m)", () => TinkleFar, v => TinkleFar = v, 0f, 20f);
        Tune.Slider("Hunt/Caught/Face at (m)", () => FaceFar, v => FaceFar = v, 0.2f, 2f);
        Tune.Slider("Hunt/Partner/Slowest to look (s)", () => HuntBuddy.SlowestToLook, v => HuntBuddy.SlowestToLook = v, 0.4f, 10f);
        Tune.Slider("Hunt/Partner/Looks at most (s)", () => HuntBuddy.LongestLook, v => HuntBuddy.LongestLook = v, 0.5f, 20f);
        Tune.Slider("Hunt/Partner/Dreams at most (s)", () => HuntBuddy.Distracted, v => HuntBuddy.Distracted = v, 0.6f, 20f);
        Tune.Text("Hunt/Now", () => $"{State.Phase}, round {State.Round}, {State.Left:0} s, {HuntRules.ChangeOf(State.Seed)}, he is {(State.IsAlert ? "after you" : "strolling")}", this);
        Tune.Button("Hunt/Skip an hour", () => { if (rules != null) rules.Now.Left = Mathf.Max(1f, rules.Now.Left - HuntRules.HourLength); }, this);
        Tune.Button("Hunt/Find all keys", () => { if (rules != null) rules.Now.Found = (1 << HuntRules.KeyCount) - 1; }, this);
    }

    // ---- Playing

    void Update()
    {
        float delta = Time.deltaTime;
        if (delta <= 0f) return;
        Me = Stage.Me == players[0] ? 0 : 1;
        // Alone you are always the one who can still walk.
        if (IsAlone && State.Phase == HuntPhase.Playing && State.Hung == Me)
        {
            Stage.Partner.Change();
            Me = 1 - Me;
        }
        bool isAwake = Cursor.lockState == CursorLockMode.Locked;
        if (isAwake) ReadKeys(delta);
        else wishes[Me].Use = wishes[Me].Glows = false;
        for (int i = 0; i < 2; i++) bodies[i] = Read(players[i]);

        if (rules != null) Decide(delta);
        else if (HuntNet.Now != null)
        {
            HuntNet.Now.Ask(wishes[Me]);
            // Nothing came yet.
            if (HuntNet.Now.State.Round > 0) State = HuntNet.Now.State;
        }
        if (Keys == null || State.Seed != shown.Seed) Keys = HuntRules.Choose(State.Seed);
        if (State.Round != shown.Round) BeginRound();
        if (isAwake) players[Me].HasControl = State.Phase is HuntPhase.Playing or HuntPhase.Caught && State.Hung != Me && State.Taken != Me;
        HoldBodies();
        React();
        shown = State;
    }

    void Decide(float delta)
    {
        int other = 1 - Me;
        if (IsAlone) wishes[other] = buddy.Step(rules, this, other, wishes[other], delta);
        else if (HuntNet.Now != null) wishes[other] = HuntNet.Now.Guest;
        rules.Step(bodies, wishes, delta);
        State = rules.Now;
        if (HuntNet.Now != null) HuntNet.Now.State = State;
        if (IsAlone) TurnBuddy(other, delta);

        Chain chain = Stage.Chain;
        bool isTied = State.Phase is HuntPhase.Playing or HuntPhase.Caught && State.Hung < 0;
        if (!isTied && chain.IsOn) chain.Release();
        if (isTied && !chain.IsOn && Vector3.Distance(players[0].transform.position, players[1].transform.position) < Chain.Length) chain.Attach();
    }

    static HuntBody Read(Player player) => new HuntBody { Place = player.transform.position, Eye = player.Eye.position, Look = player.Eye.forward, IsLow = player.Crouched > 0.5f, InAir = player.InAir };

    void ReadKeys(float delta)
    {
        Keyboard keys = Keyboard.current;
        Mouse mouse = Mouse.current;
        ref HuntWish wish = ref wishes[Me];
        bool isHeld = keys.eKey.isPressed || mouse.leftButton.isPressed;
        ownBlink -= delta;
        (wish.Use, wish.Glows) = (isHeld, isHeld);
        if (State.Phase is HuntPhase.Ready or HuntPhase.Over)
        {
            if (keys.spaceKey.wasPressedThisFrame) wish.Starts++;
            return;
        }
        if (State.Hung == Me)
        {
            int step = (keys.rightArrowKey.wasPressedThisFrame || keys.dKey.wasPressedThisFrame ? 1 : 0) - (keys.leftArrowKey.wasPressedThisFrame || keys.aKey.wasPressedThisFrame ? 1 : 0);
            wish.Portrait = (byte)((wish.Portrait + step + HuntRules.Portraits.Length) % HuntRules.Portraits.Length);
            if (keys.fKey.wasPressedThisFrame) wish.Rattles++;
            // Upside down the mouse follows the picture.
            float way = HuntRules.ChangeOf(State.Seed) == HuntChange.UpsideDown ? -1f : 1f;
            players[Me].Look(Vector2.Scale(mouse.delta.ReadValue(), Settings.Mouse) * (MouseSpeed * way));
            return;
        }
        if (keys.fKey.wasPressedThisFrame) wish.Items++;
        if (!keys.qKey.wasPressedThisFrame) return;
        wish.Blinks++;
        // Your own lids do not wait for the other computer.
        if (HuntRules.Of(ref State, Me).Dry > HuntRules.Tired) ownBlink = HuntRules.ChosenBlink;
    }

    // Only the head turns: Partner decides where it walks.
    void TurnBuddy(int other, float delta)
    {
        Player body = players[other];
        float turn = body.transform.eulerAngles.y, up = body.State.Up;
        if (buddy.LookAt is Vector3 to)
        {
            Vector3 way = to - (State.Hung == other ? HuntRules.Portraits[State.Portrait].place : body.Eye.position);
            buddyTurn = Mathf.MoveTowardsAngle(buddyTurn, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 320f * delta);
            buddyUp = Mathf.MoveTowards(buddyUp, Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg, 200f * delta);
            body.Look(new Vector2(Mathf.DeltaAngle(turn, buddyTurn), buddyUp - up));
        }
        else (buddyTurn, buddyUp) = (turn, up);
    }

    bool IsMine(int i) => i == Me || IsAlone;

    void BeginRound()
    {
        for (int i = 0; i < 2; i++) if (IsMine(i)) players[i].Place(HuntRules.Starts[i], 0f, 0f);
        // On the other computer it can be tied already.
        if (!Stage.Chain.IsOn) Stage.Chain.Clear();
        (wasHung, sinceOver, struck, hostAt, pose, unseen) = (-1, 0f, 0, Vector3.down * 50f, -1, 1f);
        bool isUpsideDown = HuntRules.ChangeOf(State.Seed) == HuntChange.UpsideDown;
        for (int i = 0; i < Portraits.Length; i++) Portraits[i].localRotation = hung[i] * Quaternion.Euler(0f, 0f, isUpsideDown ? 180f : 0f);
        var chance = new HuntChance(State.Seed);
        for (int k = 0; k < Keys.Length; k++) KeyModels[k].SetPositionAndRotation(Keys[k].Place, Quaternion.Euler(0f, chance.Between(0f, 360f), 0f));
        Mixer.Here.Piece();
    }

    // Whoever hangs is held in place by the computer that plays the body.
    void HoldBodies()
    {
        int now = State.Phase == HuntPhase.Over && State.End != HuntEnd.Forgotten ? -1 : State.Hung;
        if (now != wasHung && wasHung >= 0 && now < 0 && IsMine(wasHung)) players[wasHung].Place(Freed, -90f, 0f);
        if (now >= 0 && IsMine(now))
        {
            Player body = players[now];
            // The computer partner picks for itself.
            int which = now == Me ? wishes[Me].Portrait : State.Portrait;
            float middle = HuntRules.Portraits[which].turn, turn = body.transform.eulerAngles.y, up = body.State.Up;
            if (now == Me && (now != wasHung || which != lastPortrait)) (turn, up) = (middle, -8f);
            (lastPortrait, turn) = (which, middle + Mathf.Clamp(Mathf.DeltaAngle(middle, turn), -HangTurn, HangTurn));
            body.Place(new Vector3(HuntRules.Hook.x, HookHigh - body.Physique.Tall, HuntRules.Hook.z), turn, Mathf.Clamp(up, -60f, 40f));
        }
        wasHung = now;
    }

    // ---- What is new since the last frame

    void React()
    {
        Mixer mixer = Mixer.Here;
        // Somebody who comes in halfway does not hear everything at once.
        if (State.Round != shown.Round)
        {
            shown = State;
            shown.Said--;
        }
        Vector3 eye = players[Me].Eye.position;
        if (State.Said != shown.Said && State.Phase != HuntPhase.Ready) Say();
        if (State.Strokes != shown.Strokes) Clock.Voice.PlayOneShot(Clock.Strike);
        if (State.Flashes != shown.Flashes)
        {
            flash.transform.position = State.Camera.Holder >= 0 ? players[State.Camera.Holder].Eye.position + players[State.Camera.Holder].Eye.forward * 0.4f : State.Camera.Place;
            flash.intensity = 260f;
            mixer.Play("Camera flash", flash.transform.position);
        }
        if (State.Rings != shown.Rings) mixer.Play("Bell", shown.RingsIn > 0f ? State.Bell.Place : HuntRules.DeskBell);
        if (State.Broken != shown.Broken) mixer.Play("Iron maiden shuts", Clock.transform.position, 0.8f);
        if (State.Rattles != shown.Rattles)
        {
            mixer.Play("Cage rattles", Portraits[State.Portrait].position);
            shaking = 0.9f;
        }
        for (int k = 0; k < Keys.Length; k++) if ((State.Found & ~shown.Found & 1 << k) != 0) mixer.Play("Key picked up", Keys[k].Place);
        if (State.Locks != shown.Locks) mixer.Play("Door lock", HuntRules.Door);
        if (State.IsLit != shown.IsLit) mixer.Play("Blink", Candle.position, 0.4f);
        if (State.Grabs != shown.Grabs)
        {
            sinceTaken = 0f;
            if (State.Taken == Me) mixer.Frighten("Scare jumps", 0f);
            else mixer.Play("Muffled scream", players[1 - Me].Eye.position);
        }
        if (State.Hung >= 0 && shown.Hung < 0)
        {
            mixer.Play("Hook rail", HuntRules.Hook + Vector3.up * 2f);
            mixer.Play("Body dragged", HuntRules.Hook, 0.7f);
        }
        if (State.Hung < 0 && shown.Hung >= 0 && State.Phase == HuntPhase.Playing) mixer.Play("Let loose", HuntRules.Hook);
        HuntPlayer me = HuntRules.Of(ref State, Me), was = HuntRules.Of(ref shown, Me);
        if (me.Shut > 0f && was.Shut <= 0f) mixer.Play("Blink", eye, 0.5f);
        if (State.Phase == HuntPhase.Over && shown.Phase != HuntPhase.Over) mixer.Sting(State.End == HuntEnd.Free ? "Music won" : "Music lost");

        float delta = Time.deltaTime, far = Vector3.Distance(State.HostAt, eye);
        bool isOn = State.Phase == HuntPhase.Playing, isHanging = State.Hung == Me;
        mixer.Danger = State.Phase == HuntPhase.Caught ? 1f : !isOn ? 0f : isHanging ? 0.6f : Mathf.Clamp01(Mathf.InverseLerp(16f, 3f, far) * 0.8f + (State.IsAlert ? 0.2f : 0f));
        breath.mute = !isOn;
        closeCall -= delta;
        if (isOn && !isHanging && far < 2.2f && closeCall <= 0f && !HasInPicture(State.HostAt))
        {
            closeCall = 7f;
            mixer.Play("Host close", State.HostAt + Vector3.up * 1.8f);
        }
        if (isOn && State.IsEating && !shown.IsEating) mixer.Play("Bone cracks", State.HostAt + Vector3.up * 1.6f);
        tinkle -= delta;
        if (!isOn || tinkle > 0f) return;
        tinkle = Random.Range(2.5f, 5f);
        if (State.IsEating) mixer.Play("Wet slap", State.HostAt + Vector3.up * 1.6f, 0.7f);
        for (int k = 0; k < Keys.Length; k++)
            if ((State.Found & 1 << k) == 0 && !isHanging && Vector3.Distance(Keys[k].Place, eye) < TinkleFar) mixer.Play("Cutlery", Keys[k].Place, 0.14f);
    }

    void Say()
    {
        string group = $"hunt.{State.Say}".ToLowerInvariant();
        Lines.Entry entry = Array.Find(lines, l => l.Group == group);
        if (entry == null) throw new KeyNotFoundException($"No line in hunt.json for {group}");
        int variant = State.Variant % entry.Ways;
        Voice.Of(entry.Who).Say(entry, variant, 1f);
        screen.Read(entry.Say(variant));
    }

    public Line Review()
    {
        Lines.Entry entry = Array.Find(lines, l => l.id == $"hunt.review.{State.Stars}");
        return entry.Say(State.Variant % entry.Ways);
    }

    // ---- Everything that is seen, after the bodies and the clock

    void LateUpdate()
    {
        float delta = Time.deltaTime;
        if (delta <= 0f) return;
        HuntPlayer me = HuntRules.Of(ref State, Me);
        bool isBlinking = (me.Shut > 0f || ownBlink > 0f) && State.Hung != Me && State.Phase == HuntPhase.Playing;
        Shut = Mathf.MoveTowards(Shut, isBlinking ? 1f : 0f, delta / 0.07f);
        ShowLight(delta);
        ShowPortraits(delta);
        ShowThings();
        ShowHost(delta);
        ShowView(delta);
        Prompt = State.Phase == HuntPhase.Playing ? HuntRules.Near(ref State, Keys, Me, Read(players[Me])).words : "";
        screen.Show();
    }

    void ShowLight(float delta)
    {
        float before = sinceOver;
        if (State.Phase == HuntPhase.Over) sinceOver += delta;
        bool isMidnight = State.Phase == HuntPhase.Over && State.End == HuntEnd.Midnight;
        // One minute on the clock is one second here.
        Clock.Show(isMidnight ? sinceOver : State.Phase == HuntPhase.Ready ? -HuntRules.Hours * 3600f : -State.Left / HuntRules.HourLength * 3600f);
        if (isMidnight)
        {
            if (sinceOver >= struck * Stroke && struck < 12)
            {
                struck++;
                Clock.Voice.PlayOneShot(Clock.Strike);
            }
            bool Passes(float moment) => before < moment && sinceOver >= moment;
            if (Passes(21.7f)) Clock.Voice.PlayOneShot(Clock.Gears);
            if (Passes(27.6f)) Clock.Voice.PlayOneShot(Clock.Laugh);
            return;
        }
        HuntChange change = HuntRules.ChangeOf(State.Seed);
        // Out at once, and back one by one.
        float into = State.Phase == HuntPhase.Playing && State.Out > 0f ? HuntRules.OutTime - State.Out : 99f;
        for (int i = 0; i < Clock.Lamps.Length; i++)
        {
            Light lamp = Clock.Lamps[i];
            float back = Mathf.SmoothStep(0f, 1f, (into - HuntRules.OutTime + 0.5f - i % 5 * 0.08f) / 0.12f);
            lamp.intensity *= (into > 90f ? 1f : back) * (change == HuntChange.DarkSide && lamp.transform.position.x < -3f ? 0.05f : 1f);
            if (change == HuntChange.Green) lamp.color = Color.Lerp(lamp.color, Green, 0.7f);
        }
        float light = into > 90f ? 1f : Mathf.SmoothStep(0f, 1f, (into - HuntRules.OutTime + 0.5f) / 0.5f);
        Clock.FaceLight.intensity *= light;
        for (int i = 0; i < Moons.Length; i++) Moons[i].intensity = moonlight[i] * Mathf.Lerp(MoonDark, 1f, light);
        Shader.SetGlobalFloat("_Dimmed", FullDark * (1f - light));
    }

    Quaternion PortraitLook()
    {
        // The body on the hook turns, the painted eyes go along.
        Vector3 look = players[State.Hung].Eye.eulerAngles;
        float roll = HuntRules.ChangeOf(State.Seed) == HuntChange.UpsideDown ? 180f : 0f;
        return Quaternion.Euler(look.x, look.y, roll);
    }

    Vector3 PortraitEye(int which) => HuntRules.Portraits[which].place + Quaternion.Euler(0f, HuntRules.Portraits[which].turn, 0f) * Vector3.forward * 0.28f;

    void ShowPortraits(float delta)
    {
        shaking = Mathf.Max(0f, shaking - delta);
        bool isUpsideDown = HuntRules.ChangeOf(State.Seed) == HuntChange.UpsideDown;
        for (int i = 0; i < Portraits.Length; i++)
        {
            float swing = i == State.Portrait ? Mathf.Sin(shaking * 55f) * shaking * 9f : 0f;
            Portraits[i].localRotation = hung[i] * Quaternion.Euler(0f, 0f, (isUpsideDown ? 180f : 0f) + swing);
        }
        bool isOn = State.Hung >= 0 && State.IsGlowing;
        beam.intensity = Mathf.MoveTowards(beam.intensity, isOn ? GlowPower : 0f, delta * GlowPower * 5f);
        if (isOn) beam.transform.SetPositionAndRotation(PortraitEye(State.Portrait), PortraitLook());
    }

    void ShowThings()
    {
        for (int k = 0; k < Keys.Length; k++)
        {
            // What lies under something is only there while somebody holds it up.
            bool isOpen = Keys[k].Kind != HuntKind.Held || State.Nerd.Doing == HuntUse.Key && State.Nerd.Which == k || State.Big.Doing == HuntUse.Key && State.Big.Which == k;
            KeyModels[k].gameObject.SetActive(State.Phase != HuntPhase.Ready && isOpen && (State.Found & 1 << k) == 0);
        }
        Put(Candle, State.Candle);
        Put(Camera, State.Camera);
        Put(Bell, State.Bell);
        Flame.gameObject.SetActive(State.IsLit);
        float lick = Mathf.PerlinNoise(Time.time * 6f, 3f), left = State.Burns / HuntRules.CandleTime;
        Flame.localScale = new Vector3(1f, 0.8f + lick * 0.4f, 1f);
        // It gets smaller, so you see it end.
        candleLight.intensity = State.IsLit ? Mathf.Lerp(2.5f, 7f, left) * (0.85f + lick * 0.3f) : 0f;
        candleLight.transform.position = Flame.position + Vector3.up * 0.06f;
        flash.intensity *= Mathf.Exp(-14f * Time.deltaTime);
    }

    void Put(Transform thing, HuntThing now)
    {
        if (now.Holder < 0)
        {
            thing.SetPositionAndRotation(now.Place, Quaternion.identity);
            return;
        }
        Transform eye = players[now.Holder].Eye;
        bool isMine = now.Holder == Me;
        float turn = eye.eulerAngles.y;
        Vector3 place = isMine ? eye.TransformPoint(0.24f, -0.27f, 0.5f) : eye.position + Quaternion.Euler(0f, turn, 0f) * new Vector3(0.24f, -0.42f, 0.36f);
        thing.SetPositionAndRotation(place, Quaternion.Euler(0f, turn, 0f));
    }

    // Whether this screen would show it if he moved now.
    bool HasInPicture(Vector3 place) => Shut < 0.9f && State.Out <= 0f && Sight.Sees(Stage.View.transform, place);

    void ShowHost(float delta)
    {
        if (State.Phase == HuntPhase.Ready)
        {
            // Not switched off, because his voice sits on him.
            Host.transform.position = Vector3.down * 50f;
            return;
        }
        sinceTaken += delta;
        bool isTaken = State.Phase == HuntPhase.Caught && State.Taken == Me;
        faceLight.intensity = 0f;
        if (isTaken)
        {
            ShowFace();
            isTakenShown = true;
            return;
        }
        bool isNew = hostAt != State.HostAt || pose != State.Pose || wasEating != State.IsEating || isTakenShown;
        if (!isNew) return;
        // Nobody ever sees him move: he waits until you look away, and otherwise he is simply somewhere else.
        unseen += delta;
        bool canMove = isTakenShown || !HasInPicture(hostAt) && !HasInPicture(State.HostAt) || unseen > MostUnseen;
        if (!canMove) return;
        (hostAt, pose, wasEating, isTakenShown, unseen) = (State.HostAt, State.Pose, State.IsEating, false, 0f);
        Pose();
    }

    // Twelve ways of standing, all of them a little wrong.
    void Pose()
    {
        Walker body = Host.Walker;
        var chance = new HuntChance((uint)pose * 31u + 7u);
        Quaternion heading = Quaternion.Euler(0f, State.HostTurn, 0f);
        Vector3 right = heading * Vector3.right, ahead = heading * Vector3.forward;
        float step = chance.Between(-0.16f, 0.16f);
        Host.transform.SetPositionAndRotation(hostAt, heading);
        body.Stand(hostAt, heading, hostAt + right * body.Apart(0) + ahead * step, hostAt + right * body.Apart(1) - ahead * step, Quaternion.Euler(chance.Between(-3f, State.IsAlert ? 24f : 9f), chance.Between(-14f, 14f), chance.Between(-7f, 7f)));
        int kind = wasEating ? 4 : chance.Below(4);
        for (int i = 0; i < 2; i++)
        {
            Vector3 shoulder = body.Arms[i].Upper.position, side = right * (i == 0 ? -1f : 1f);
            Vector3 hand = kind switch
            {
                1 => shoulder + ahead * 0.52f - Vector3.up * 0.12f - side * 0.06f,
                2 when i == 1 => body.Head.position + ahead * 0.3f + side * 0.22f + Vector3.up * 0.12f,
                3 => body.Head.position + ahead * 0.17f + side * 0.1f - Vector3.up * 0.02f,
                4 => body.Head.position + ahead * 0.2f + side * 0.06f - Vector3.up * 0.06f,
                _ => body.Hanging(i),
            };
            body.Hand(i, hand, 0.5f);
        }
        int prey = State.Hung >= 0 ? 1 - State.Hung : Vector3.Distance(players[0].transform.position, hostAt) < Vector3.Distance(players[1].transform.position, hostAt) ? 0 : 1;
        Vector3 to = players[prey].Eye.position - body.Head.position;
        float across = Mathf.Clamp(Vector3.SignedAngle(ahead, new Vector3(to.x, 0f, to.z), Vector3.up), -65f, 65f);
        float down = Mathf.Clamp(-Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg, -35f, 45f);
        body.Head.rotation = heading * Quaternion.Euler(wasEating ? 35f : down, across, chance.Between(-22f, 22f));
        Host.Face.Mouth.Show(wasEating ? 0.7f : 0f, 0f);
        Host.Face.Skin.Show(wasEating ? 0.7f : 0f, 0f);
    }

    // As close as he can get, at your height. His feet are not in the picture.
    void ShowFace()
    {
        Walker body = Host.Walker;
        Transform eye = players[Me].Eye;
        float t = Mathf.Clamp01(sinceTaken / ScareSeconds), late = Mathf.Clamp01((sinceTaken - 0.7f) / 1.2f);
        // First you are turned to him, then he comes even closer.
        Vector3 way = State.HostAt - players[Me].transform.position;
        way = new Vector3(way.x, 0f, way.z).normalized;
        if (way == Vector3.zero) way = players[Me].transform.forward;
        float turn = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, now = players[Me].transform.eulerAngles.y, up = players[Me].State.Up;
        players[Me].Look(new Vector2(Mathf.DeltaAngle(now, turn), -up) * t);
        Quaternion heading = Quaternion.LookRotation(-way);
        float shake = Settings.CalmCamera.IsOn ? 0f : Mathf.Exp(-sinceTaken * 5f) * 0.03f;
        Vector3 face = eye.position + way * Mathf.Lerp(FaceFar, FaceFar * 0.62f, late) + Vector3.up * (Mathf.Sin(sinceTaken * 90f) * shake - 0.1f);
        body.Stand(Vector3.zero, heading, heading * Vector3.right * body.Apart(0), heading * Vector3.right * body.Apart(1), Quaternion.Euler(6f, 0f, 0f));
        body.transform.position += face - body.Head.position;
        for (int i = 0; i < 2; i++) body.Hand(i, eye.position + way * 0.12f + heading * Vector3.right * (i == 0 ? -0.3f : 0.3f) - Vector3.up * 0.12f, 0.9f);
        body.Head.rotation = heading * Quaternion.Euler(0f, 0f, Mathf.Lerp(0f, 28f, late));
        float open = Mathf.Lerp(1f, 0.15f, late);
        Host.Face.Mouth.Show(open, 0f);
        Host.Face.Skin.Show(open, 0f);
        faceLight.transform.position = eye.position + way * 0.1f + Vector3.up * 0.25f;
        faceLight.intensity = 1.6f;
    }

    void ShowView(float delta)
    {
        Transform view = Stage.View.transform;
        bool isAway = State.Hung == Me && State.Phase != HuntPhase.Over;
        if (isAway) view.SetPositionAndRotation(PortraitEye(wishes[Me].Portrait), PortraitLook());
        else if (wasAway) view.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        wasAway = isAway;
    }

    // ---- What the rules ask of the hall

    static bool IsPerson(Collider thing) => thing is CharacterController;

    void IHuntWorld.Floors(float x, float z, List<float> heights)
    {
        int count = Physics.RaycastNonAlloc(new Vector3(x, 13f, z), Vector3.down, below, 14f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++)
        {
            float high = below[i].point.y;
            if (!IsPerson(below[i].collider) && !heights.Exists(h => Mathf.Abs(h - high) < 0.1f)) heights.Add(high);
        }
    }

    bool IHuntWorld.HasRoom(Vector3 place)
    {
        int count = Physics.OverlapCapsuleNonAlloc(place + Vector3.up * 0.75f, place + Vector3.up * 1.6f, 0.3f, inside, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++) if (!IsPerson(inside[i])) return false;
        return true;
    }

    bool IHuntWorld.IsClear(Vector3 from, Vector3 to) => !Physics.Linecast(from + Vector3.up, to + Vector3.up, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || IsPerson(hit.collider);

    bool IHuntWorld.Sees(int player, Vector3 place) => Sight.Sees(players[player].Eye, place);
}
