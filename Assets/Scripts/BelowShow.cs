using UnityEngine;

// Everything of the kitchen and the comfort room that moves or sounds, worked out from the state on both computers.
// After HostActor, because his hand holds the ladle and the cleaver.
[DefaultExecutionOrder(15)]
public class BelowShow : MonoBehaviour
{
    const float StripHalf = 0.7f, StripTurn = 62f, StripZ = 1.2f, LidOpen = -105f, ColdOpen = -100f, LeverUp = -12f, LeverDown = 100f, PlateDeep = 0.035f, BedLong = 0.35f;
    // The blade passes this long after its sound begins. The host takes steps of this length.
    const float BladePasses = 0.7f, Stride = 0.68f, Jump = 1.5f;
    static readonly Vector3 InHand = new Vector3(0.24f, -0.27f, 0.5f);

    public BelowGame Game;
    public Below Story;
    public HostActor Actor;
    // What the host looks at on this computer: ahead of him, or you.
    public Transform Gaze;
    // What hangs on the rail, in the order of the hooks.
    public Transform[] Hung;
    // Of the way out of the cold store and of the way back in.
    public Transform[] StripsOut, StripsIn;
    public Transform Blade, Press, Lid, ColdDoor, ArmA, ArmB, Plate, RackWheel, BedEnd, BellButton, Key, Cleaver, CleaverHook, Range, Waiter, DeskBell, Exit;
    // Of the cold door. Only solid when it is nearly shut, so that it pushes nobody aside.
    public Collider ColdSolid;
    // Only the room you are in throws shadows.
    public Light[] KitchenShadows, ComfortShadows;
    public Bleeding BladeBlood, PressBlood;

    Transform[] shapes;
    Quaternion[] offs, stripRests;
    BelowState shown = new BelowState();
    Vector3 cleaverRest, bedRest, plateRest, pressRest, buttonRest;
    Quaternion cleaverTurn;
    AudioSource hum;
    float railLong, untilChop, untilDrop, wheel, pressed, bladeSide, chop, untilChalk, walked;
    Vector3 hostWas;
    int beginnings;
    bool isHumming;

    void Start()
    {
        railLong = BelowLook.Length(Game.Rail);
        (offs, shapes) = (new Quaternion[Hung.Length], new Transform[Hung.Length]);
        for (int i = 0; i < Hung.Length; i++)
        {
            BelowLook.HookAt(Game.Rail, railLong, i, 0f, out Vector3 along);
            offs[i] = Quaternion.Inverse(Quaternion.LookRotation(along)) * Hung[i].rotation;
            shapes[i] = Hung[i].Find("Shape");
        }
        stripRests = new Quaternion[StripsOut.Length];
        for (int i = 0; i < stripRests.Length; i++) stripRests[i] = StripsOut[i].localRotation;
        (cleaverRest, cleaverTurn) = (Cleaver.position, Cleaver.rotation);
        (bedRest, plateRest, pressRest, buttonRest) = (BedEnd.localPosition, Plate.localPosition, Press.localPosition, BellButton.localPosition);
        Mixer.Here.Loop("Cauldron", Range, 0.7f);
        Mixer.Here.Loop("Hook rail", Hung[0], 0.3f);
    }

    // Before HostActor turns his head in this frame.
    void Update()
    {
        BelowState now = Game.State;
        Transform body = Actor.Gait.transform, eye = Actor.Gait.Walker.Head;
        float off = now.Work == BelowWork.Listen ? Mathf.Sin(Time.time * 0.9f) * 55f : 0f, high = now.Work == BelowWork.Peek ? 1.2f : 1.75f;
        bool knows = now.Work == BelowWork.Stare || now.Alarm >= 3 || Story.State.Step >= (int)BelowStep.Out;
        Vector3 ahead = body.position + Quaternion.Euler(0f, off, 0f) * body.forward * 3f + Vector3.up * high;
        Gaze.position = knows ? NetStage.Now.View.transform.position : Vector3.MoveTowards(Gaze.position, ahead, 5f * Time.deltaTime);
        // Lost: put back in front of him.
        if ((Gaze.position - eye.position).sqrMagnitude > 100f) Gaze.position = ahead;
        Sound(now);
        Copy(now);
    }

    void LateUpdate()
    {
        float delta = Time.deltaTime;
        if (delta <= 0f) return;
        BelowState now = Game.State;
        if (!now.IsShutIn) ShowKitchen(now, delta);
        if (now.Step > BelowStep.Kitchen) ShowComfort(now, delta);
        ShowCleaver(now, delta);
        bool isIn = now.IsShutIn;
        foreach (Light lamp in KitchenShadows) lamp.shadows = isIn ? LightShadows.None : LightShadows.Soft;
        foreach (Light lamp in ComfortShadows) lamp.shadows = isIn ? LightShadows.Soft : LightShadows.None;
    }

    // ---- The kitchen

    void ShowKitchen(BelowState now, float delta)
    {
        float isOut = 9f, isIn = 9f;
        for (int i = 0; i < Hung.Length; i++)
        {
            Vector3 at = BelowLook.HookAt(Game.Rail, railLong, i, now.Clock, out Vector3 along);
            Hung[i].SetPositionAndRotation(at, Quaternion.LookRotation(along) * offs[i]);
            if (shapes[i] == null) continue;
            // They sway a little, each at its own pace.
            shapes[i].localRotation = Quaternion.Euler(Mathf.Sin(now.Clock * 1.7f + i * 2.1f) * 2.2f, 0f, Mathf.Sin(now.Clock * 1.3f + i) * 1.6f);
            if (Mathf.Abs(at.z - StripZ) > StripHalf) continue;
            if (at.x < 5.6f) isOut = Mathf.Abs(at.z - StripZ);
            else isIn = Mathf.Abs(at.z - StripZ);
        }
        Part(StripsOut, 1f, isOut);
        Part(StripsIn, -1f, isIn);
        ColdDoor.localRotation = Quaternion.Euler(0f, ColdOpen * Mathf.SmoothStep(0f, 1f, now.Cold), 0f);
        ColdSolid.enabled = now.Cold < 0.3f;
        Key.gameObject.SetActive(!now.HasKey);
        Key.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 1.1f) * 6f);
    }

    void Part(Transform[] strips, float way, float near)
    {
        float open = near > StripHalf ? 0f : Mathf.SmoothStep(1f, 0f, near / StripHalf);
        for (int i = 0; i < strips.Length; i++) strips[i].localRotation = Quaternion.Euler(way * open * (StripTurn - i % 3 * 7f), 0f, 0f) * stripRests[i];
    }

    void ShowCleaver(BelowState now, float delta)
    {
        Walker host = Actor.Gait.Walker;
        if (now.Work == BelowWork.Stir && !Game.State.IsShutIn)
        {
            float at = Time.time * 2.4f;
            host.Hand(1, host.transform.position + host.transform.forward * 0.62f + Vector3.up * 1.28f + new Vector3(Mathf.Cos(at), 0f, Mathf.Sin(at)) * 0.13f, 0.6f);
        }
        if (now.CleaverBy == BelowLook.Wall) Cleaver.SetPositionAndRotation(CleaverHook.position, CleaverHook.rotation);
        else if (now.CleaverBy != BelowLook.Nobody)
        {
            Player holder = NetStage.Now.Bodies[now.CleaverBy];
            float turn = holder.transform.eulerAngles.y;
            Vector3 place = holder == NetStage.Now.Me ? holder.Eye.TransformPoint(InHand) : holder.Eye.position + Quaternion.Euler(0f, turn, 0f) * new Vector3(0.26f, -0.6f, 0.32f);
            Cleaver.SetPositionAndRotation(place, Quaternion.Euler(0f, turn, 0f) * Quaternion.Euler(-70f, 0f, 90f));
        }
        else if (now.Work == BelowWork.Chop)
        {
            // Slowly up, quickly down.
            chop = Mathf.MoveTowards(chop, 1f, delta / 0.9f);
            float up = chop < 0.8f ? Mathf.SmoothStep(0f, 1f, chop / 0.8f) : 1f - Mathf.InverseLerp(0.8f, 0.95f, chop);
            Cleaver.SetPositionAndRotation(cleaverRest + Vector3.up * (up * 0.34f), cleaverTurn * Quaternion.Euler(-35f * up, 0f, 0f));
            host.Hand(1, Cleaver.position + Vector3.up * 0.05f, 0.5f);
        }
        else Cleaver.SetPositionAndRotation(cleaverRest, cleaverTurn);
    }

    // ---- The comfort room

    void ShowComfort(BelowState now, float delta)
    {
        Blade.localRotation = Quaternion.Euler(0f, 0f, BelowLook.BladeAngle(now.Clock));
        Press.localPosition = pressRest + Vector3.down * (BelowLook.PressDown * now.Press);
        Lid.localRotation = Quaternion.Euler(0f, LidOpen * (1f - Mathf.SmoothStep(0f, 1f, now.Lid)), 0f);
        ArmA.localRotation = Quaternion.Euler(Mathf.Lerp(LeverUp, LeverDown, now.A), 0f, 0f);
        ArmB.localRotation = Quaternion.Euler(Mathf.Lerp(LeverUp, LeverDown, now.B), 0f, 0f);
        Plate.localPosition = Vector3.MoveTowards(Plate.localPosition, plateRest + Vector3.down * (now.IsPlateDown ? PlateDeep : 0f), 0.15f * delta);
        pressed = Mathf.MoveTowards(pressed, 0f, delta * 3f);
        BellButton.localPosition = buttonRest + Vector3.down * (0.012f * pressed);
        BelowBound lying = now.Bound[0].By == BelowHold.Rack ? now.Bound[0] : now.Bound[1].By == BelowHold.Rack ? now.Bound[1] : null;
        // Tighter by itself, back by hand.
        float tight = lying == null ? 0f : 1f - lying.Left / BelowRules.RackSeconds, wanted = lying == null ? 0f : tight * 200f - (BelowLook.AllStraps - lying.Straps) * 90f;
        wheel = Mathf.MoveTowards(wheel, wanted, 120f * delta);
        RackWheel.localRotation = Quaternion.Euler(0f, 0f, wheel);
        BedEnd.localPosition = bedRest + Vector3.right * (BedLong * tight);
    }

    // ---- What is heard, by what is different

    void Sound(BelowState now)
    {
        Mixer mixer = Mixer.Here;
        if (beginnings != Game.Beginnings)
        {
            beginnings = Game.Beginnings;
            Copy(now);
        }
        if (now.Rings != shown.Rings) mixer.Play("Bell", Waiter.position);
        if (now.DeskRings != shown.DeskRings)
        {
            mixer.Play("Bell", DeskBell.position);
            pressed = 1f;
        }
        for (int i = 0; i < 2; i++)
        {
            Vector3 at = NetStage.Now.Bodies[i].Eye.position;
            BelowBound bound = now.Bound[i], was = shown.Bound[i];
            if (bound.By != was.By && bound.By == BelowHold.Rail) mixer.Play("Body dragged", at);
            if (bound.By != was.By && bound.By == BelowHold.Rack) mixer.Play("Chain tied", at);
            if (bound.By != was.By && bound.By != BelowHold.None) mixer.Sting("Music caught");
            if (bound.By == BelowHold.None && was.By != BelowHold.None) mixer.Play("Let loose", at + Vector3.down);
            if (bound.Straps < was.Straps && was.By == BelowHold.Rail) mixer.Play("Cage rattles", at);
            if (bound.Straps < was.Straps && was.By == BelowHold.Rack) mixer.Play("Chain clink", at);
        }
        if (now.Stretches != shown.Stretches)
        {
            mixer.Play("Rack wheel", RackWheel.position);
            mixer.Play("Bone cracks", BedEnd.position);
        }
        if (now.Cuts != shown.Cuts)
        {
            mixer.Play("Wet slap", BladeBlood.transform.position);
            if (Session.Decides) BladeBlood.Begin();
        }
        if (now.Crushes != shown.Crushes)
        {
            mixer.Play("Wet slap", PressBlood.transform.position);
            if (Session.Decides) PressBlood.Begin();
        }
        if (now.Clunks != shown.Clunks && now.Step > BelowStep.Kitchen) mixer.Play("Door lock", now.Step == BelowStep.Tool ? NetStage.Now.Me.Eye.position : Exit.position + Vector3.up * 1.4f);
        if (now.IsComing && !shown.IsComing) mixer.Play("Steps come down", BelowMap.Places[BelowMap.DeskSide] + Vector3.up);
        if (now.ColdBy >= 0 && shown.ColdBy < 0) mixer.Play("Cold door opens", ColdDoor.position + Vector3.up * 1.2f);
        if (now.Cold == 0f && shown.Cold > 0f) mixer.Play("Cold door shuts", ColdDoor.position + Vector3.up * 1.2f);
        if (now.HasKey && !shown.HasKey) mixer.Play("Key picked up", Key.position);
        if (now.CleaverBy != shown.CleaverBy) mixer.Play("Cutlery", Cleaver.position);
        if (now.IsPulledA != shown.IsPulledA) mixer.Play(now.IsPulledA ? "Lever pulled" : "Lever falls back", ArmA.position);
        if (now.IsPulledB != shown.IsPulledB) mixer.Play(now.IsPulledB ? "Lever pulled" : "Lever falls back", ArmB.position);
        if (now.IsPlateDown && !shown.IsPlateDown) mixer.Play("Slab sinks", Plate.position);
        // The lower it is, the harder it has to work.
        if (now.Press != shown.Press && now.Press > 0f && now.Press < 1f) mixer.Keep("Press turns", Press, 0.9f, now.Press > shown.Press ? 0.9f + 0.35f * now.Press : 1.35f);
        if (now.Press == 1f && shown.Press < 1f) mixer.Play("Press lands", Press.position);
        if (now.Lid > 0f && shown.Lid == 0f) mixer.Play("Lid shuts", Lid.position + Vector3.up);
        if (now.Lid < 1f && shown.Lid == 1f) mixer.Play("Lid opens", Lid.position + Vector3.up);
        if (now.Alarm == 4 && shown.Alarm < 4) mixer.Play("Host close", Actor.Gait.Walker.Head.position);
        // Early enough to be heard when it passes, and not after.
        float side = Mathf.Sign(BelowLook.BladeAngle(now.Clock + BladePasses));
        if (side != bladeSide && now.IsShutIn) mixer.Play("Blade swings", BelowMap.Places[BelowMap.BladeFrom] + new Vector3(0f, 0.8f, 1.3f));
        bladeSide = side;
        Hum(now, mixer);
        Walk(mixer);
        if (!now.IsShutIn) Cook(now, mixer);
    }

    // Whoever hides has to hear where he goes.
    void Walk(Mixer mixer)
    {
        Vector3 at = Actor.Gait.transform.position;
        float moved = Vector3.Distance(at, hostWas);
        hostWas = at;
        // Put somewhere else in the dark.
        if (!Story.State.IsHostHere || moved > Jump) return;
        walked += moved;
        if (walked < Stride) return;
        walked = 0f;
        mixer.Play("Host step", at);
    }

    // As long as he thinks he is alone. When it stops, he does not.
    void Hum(BelowState now, Mixer mixer)
    {
        bool isListening = now.Alarm >= 2 || now.Work == BelowWork.Listen || now.Work == BelowWork.Stare || now.Work == BelowWork.Peek && now.Step == BelowStep.Maiden;
        bool hums = Story.State.IsHostHere && !isListening;
        if (hums && !isHumming) hum = mixer.Loop("Music host", Actor.Gait.Walker.Head, 0.5f);
        if (!hums && isHumming) hum.Stop();
        isHumming = hums;
    }

    void Cook(BelowState now, Mixer mixer)
    {
        if (now.Work == BelowWork.Chop && now.CleaverBy < 0 && chop >= 1f)
        {
            chop = 0f;
            mixer.Play("Bone cracks", cleaverRest, 0.6f);
            if (Random.value < 0.4f) mixer.Play("Wet slap", cleaverRest, 0.5f);
        }
        untilChalk -= Time.deltaTime;
        if (now.Work == BelowWork.Write && untilChalk <= 0f)
        {
            untilChalk = Random.Range(1.5f, 2.6f);
            mixer.Play("Chalk writes", Actor.Gait.Walker.Head.position + Actor.Gait.transform.forward * 0.5f);
        }
        untilDrop -= Time.deltaTime;
        if (untilDrop > 0f) return;
        untilDrop = Random.Range(2f, 5f);
        mixer.Play("Blood drip", Hung[Random.Range(0, Hung.Length)].position + Vector3.down * 3.4f, 0.5f);
        if (now.Work == BelowWork.Stir) mixer.Play("Cutlery", Range.position, 0.15f);
    }

    // The state is one object that goes on changing, so what was shown is written down.
    void Copy(BelowState now)
    {
        (shown.Rings, shown.DeskRings, shown.Stretches, shown.Cuts, shown.Crushes, shown.Clunks, shown.Alarm) = (now.Rings, now.DeskRings, now.Stretches, now.Cuts, now.Crushes, now.Clunks, now.Alarm);
        shown.IsPlateDown = now.IsPlateDown;
        (shown.IsComing, shown.ColdBy, shown.Cold, shown.HasKey, shown.CleaverBy, shown.IsPulledA, shown.IsPulledB, shown.Press, shown.Lid) = (now.IsComing, now.ColdBy, now.Cold, now.HasKey, now.CleaverBy, now.IsPulledA, now.IsPulledB, now.Press, now.Lid);
        for (int i = 0; i < 2; i++) (shown.Bound[i].By, shown.Bound[i].Straps) = (now.Bound[i].By, now.Bound[i].Straps);
    }
}
