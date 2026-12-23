using System;
using UnityEngine;

public enum GalleryWish : byte { Lift, Drop, Take, Hang, Stand, Rip, Raise, Blow }

[Serializable]
public struct GalleryAsk
{
    public GalleryWish What;
    public int Which;
}

// The portrait gallery, a game of standing still: three photos in three places, and the portraits stare at the next one. Bring them to the empty frame while they look away now and then. "Don't move. Don't MOVE."
[DefaultExecutionOrder(-25)]
public class GalleryGame : RoomGame<GalleryState, GalleryAsk>
{
    public const int Cloth = 0, Picture = 1, Frame = 2, Yellow = 3, Carpet = 4, Candles = 5, Bench = 6, Sitter = 10;
    const float BeforeFrame = 2.2f, Stillness = 0.25f, OffWall = 0.16f, StaysOut = 5f, PokedFor = 3f;
    const float FarFromEasel = 2.6f, AtEasel = 1.6f, AtFrame = 1.7f, EyeWay = 0.012f, EyeTime = 0.18f, FramedFor = 1f, SheetUp = 0.55f, HangsHigh = 1.95f, Below = 0.3f, FrameLow = 0.42f, ComputerWaits = 1.2f;

    public Transform Sheet, FrameRoot;
    public Transform[] Photos;
    public Transform[] Eyes;
    // Which of the sitters hang low enough, as places in Eyes; the photo below the corner of the carpet; two who come to the supper.
    public int[] Low;
    public Transform BelowCarpet;
    public GameObject[] Late;
    public Light Candle;
    public GameObject Reserved, Plate;
    // They go out one by one.
    public Light[] Lights;

    GalleryRules rules;
    Vector3 sheetRest, photoRest;
    Quaternion photoTurn;
    Vector3[] eyeRests;
    float[] full;
    float lifted, framed, waits, dip;
    int times, hung;
    bool wasWarned, wasPosed;
    LiftRug corner;
    Vector3[] sitterRests;
    float poked, blownFor, candleFull;
    int tugs, touches;

    public override bool IsDone => State.IsPosed;
    protected override int Progress => State.Hung * 3 + (State.IsPosed ? 3 : 0) + (State.Carrier >= 0 ? 2 : State.Lifter >= 0 ? 1 : 0);
    protected override int Fails => State.Caught + State.Wrong;

    void Awake()
    {
        (sheetRest, photoRest, photoTurn) = (Sheet.localPosition, Photos[0].localPosition, Photos[0].localRotation);
        eyeRests = Array.ConvertAll(Eyes, e => e.localPosition);
        full = Array.ConvertAll(Lights, l => l.intensity);
        candleFull = Candle.intensity;
        sitterRests = Array.ConvertAll(Eyes, e => e.parent.localPosition);
        corner = Array.Find(Room.GetComponentsInChildren<LiftRug>(true), r => r.name == "Runner corner");
        foreach (GameObject guest in Late) guest.SetActive(false);
    }

    protected override void Start()
    {
        base.Start();
        if (Decides) rules = new GalleryRules(State, Environment.TickCount, Low);
    }

    public override string PromptOf(int handle)
    {
        if (handle == Yellow) Friend(Strong, "rooms.gallery.yellow");
        if (handle == Bench) return "Feel the cushion";
        if (handle == Candles) return State.IsBlown ? "" : "Blow them out";
        if (handle >= Sitter) return OfSitter(handle - Sitter);
        if (handle == Yellow || IsDone) return "";
        if (handle == Carpet) return State.Hung == GalleryRules.Carpet && State.Carrier < 0 ? "Pull at the photo, both at once" : "";
        if (handle == Frame && State.Hung == GalleryRules.Photos) return "";
        if (handle == Frame) return State.Carrier < 0 ? framed > 0f ? "" : "Stand in it" : Me == Thin ? "Hang it up" : Prompts.Other("Only the tall one can hang it");
        if (State.Carrier >= 0 || State.Hung != GalleryRules.Cloth) return "";
        if (handle == Picture) return State.Lifter >= 0 && State.Lifter != Me ? "Take the photo" : "";
        return State.Lifter == Me ? "Let go of the cloth" : State.Lifter >= 0 ? "" : Me == Thin ? "Hold up the cloth" : Prompts.Other("Only the tall one can hold this up");
    }

    string OfSitter(int which)
    {
        if (IsDone || State.Carrier >= 0) return "";
        // Three of them do not mind before that.
        if (State.Hung != GalleryRules.Portrait) return Array.IndexOf(Low, which) % 5 == 0 ? "Poke it" : "";
        if (State.Lifter == Me) return which == State.Target ? "Hang it back" : "";
        if (State.Lifter >= 0) return which == State.Target ? "Reach behind it" : "";
        return Me == Strong ? "Take it off the wall" : Prompts.Other("Only the big one can lift this");
    }

    public override void Use(int handle)
    {
        string prompt = PromptOf(handle);
        if (prompt == "" || handle >= Carpet && Prompts.IsRefusal(prompt)) return;
        if (handle == Bench)
        {
            Tell("Still warm. On one side.", 3f);
            return;
        }
        if (handle == Candles)
        {
            Ask(new GalleryAsk { What = GalleryWish.Blow });
            return;
        }
        if (handle >= Sitter)
        {
            UseSitter(handle - Sitter);
            return;
        }
        if (handle == Carpet)
        {
            Ask(new GalleryAsk { What = GalleryWish.Rip });
            return;
        }
        if (handle == Yellow || IsDone) return;
        if (handle == Frame && State.Carrier < 0) StandIn();
        else Ask(new GalleryAsk { What = handle == Frame ? GalleryWish.Hang : handle == Picture ? GalleryWish.Take : State.Lifter == Me ? GalleryWish.Drop : GalleryWish.Lift });
    }

    void UseSitter(int which)
    {
        if (State.Hung != GalleryRules.Portrait)
        {
            poked = PokedFor;
            Sound("Breath", Eyes[which].position, 0.6f, 1.5f);
        }
        else if (State.Lifter == Me) Ask(new GalleryAsk { What = GalleryWish.Drop });
        else if (State.Lifter >= 0) Ask(new GalleryAsk { What = GalleryWish.Take });
        else Ask(new GalleryAsk { What = GalleryWish.Raise, Which = which });
    }

    protected override void Judge(GalleryAsk ask, int body)
    {
        if (rules == null) return;
        waits = 0f;
        bool isRight = false;
        if (ask.What == GalleryWish.Stand) Host("rooms.gallery.host");
        else if (ask.What == GalleryWish.Lift) isRight = rules.Lift(body, body == Thin);
        else if (ask.What == GalleryWish.Drop) isRight = rules.Drop(body);
        else if (ask.What == GalleryWish.Take) isRight = rules.Take(body);
        else if (ask.What == GalleryWish.Raise) isRight = rules.Lift(body, body == Thin, ask.Which);
        else if (ask.What == GalleryWish.Rip) isRight = rules.Rip(body, Strong) && (!IsAlone || State.Carrier >= 0 || rules.Rip(1 - body, Strong));
        else if (ask.What == GalleryWish.Blow) isRight = State.IsBlown = true;
        else isRight = rules.Hang(body == Thin);
        if (isRight) Changed();
    }

    protected override void Decide(float delta)
    {
        float fastest = 0f;
        // The creak before they look has to be heard.
        if (State.Carrier >= 0) RoomTalk.Work();
        for (int i = 0; i < 2; i++)
        {
            if (!IsComputer(i)) fastest = Mathf.Max(fastest, BodyOf(i).Speed.magnitude);
            if (Apart(IsComputer(i) ? Me : i, Held) > FarFromEasel && rules.Drop(i)) Changed();
        }
        if (rules.Pose(Poses(0) && Poses(1), delta) || IsDone && !wasPosed) Changed();
        // Behind your back somebody lights them again.
        blownFor = State.IsBlown && IsUnseen(Candle.transform.position) ? blownFor + delta : 0f;
        if (blownFor > StaysOut)
        {
            State.IsBlown = false;
            Changed();
        }
        if (IsAnybodyHere && rules.Step(delta, fastest)) Changed();
        waits += delta;
        if (!IsAlone || waits < ComputerWaits) return;
        waits = 0f;
        if (HelpOut()) Changed();
    }

    // What is held up now.
    Transform Held => State.Hung == GalleryRules.Portrait ? Eyes[State.Target].parent : Sheet;

    bool Poses(int body) => IsComputer(body) || Apart(body, FrameRoot) < BeforeFrame && BodyOf(body).Speed.magnitude < Stillness && Looks(BodyOf(body), FrameRoot.position + Vector3.up * 1.5f, 40f);

    bool HelpOut()
    {
        if (State.Hung == GalleryRules.Portrait && State.Carrier < 0) return Me == Strong ? State.Lifter == Me && rules.Take(Thin) : Apart(Me, Held) < AtEasel && rules.Lift(Strong, false, State.Target);
        if (Me == Thin) return State.Lifter == Me && rules.Take(Strong);
        if (State.Carrier >= 0) return Apart(Me, FrameRoot) < AtFrame && rules.Hang(true);
        return State.Hung == GalleryRules.Cloth && Apart(Me, Sheet) < AtEasel && rules.Lift(Thin, true);
    }

    Vector3 Spot(Transform thing) => Room.transform.InverseTransformPoint(thing.position);
    float Apart(int body, Transform thing) => Flat(At(BodyOf(body)), Spot(thing));

    // For one second you are the picture.
    void StandIn()
    {
        framed = FramedFor;
        Sound("Camera flash", FrameRoot.position, 0.7f);
        Ask(new GalleryAsk { What = GalleryWish.Stand });
    }

    protected override Vector3? Seat(int body) => body == Me && framed > 0f ? Room.transform.InverseTransformPoint(FrameRoot.TransformPoint(0f, FrameLow, 0.3f)) : (Vector3?)null;

    protected override string Hint(Player me)
    {
        if (State.Carrier >= 0) return "To the empty frame. Stand still when they look.";
        if (State.Hung == GalleryRules.Photos) return "They want you two in it. Stand before the frame together and hold still.";
        if (State.Hung == GalleryRules.Carpet) return corner.IsUp ? "It is stuck. Pull at the same moment. Count together." : "They all stare at one corner of the carpet. Lift it.";
        if (State.Hung == GalleryRules.Portrait) return State.Lifter == Me ? "Hold it. Your friend can reach behind it." : State.Lifter >= 0 ? "Reach behind the portrait that he holds." : "They all stare at one portrait. The strong one takes it off the wall.";
        if (State.Lifter == Me) return "Hold it up. Your friend can get under it.";
        if (State.Lifter >= 0) return "Get down and take what is under the cloth.";
        return "Something is under the cloth at the end. One lifts, one takes.";
    }

    protected override void Show(float delta)
    {
        framed -= delta;
        poked -= delta;
        lifted = Mathf.MoveTowards(lifted, State.Lifter >= 0 && State.Hung == GalleryRules.Cloth ? 1f : 0f, delta * 2f);
        Sheet.localPosition = sheetRest + Vector3.up * (SheetUp * Mathf.SmoothStep(0f, 1f, lifted));
        Look(delta);
        Answer(delta);
        Carry();
        Dim(delta);
        if (State.Times > times) Sound("Far laugh", World(new Vector3(0f, 3f, At(Stage.Me).z)), 0.8f, 1.2f);
        times = State.Times;
        if (IsUnseen(FrameRoot.position + Vector3.up * 1.5f)) Fit();
    }

    // What pulls, is lifted, goes out or takes its picture.
    void Answer(float delta)
    {
        if (State.Tugs > tugs) Sound("Rug lifted", BelowCarpet.position, 0.9f, State.Hung == GalleryRules.Carpet && State.Carrier < 0 ? 1.6f : 0.8f);
        tugs = State.Tugs;
        if (State.Touches > touches)
        {
            bool isWrong = State.Touched != State.Target;
            Sound(isWrong ? "Breath behind" : "Canvas creaks", Eyes[State.Touched].position);
            if (isWrong) poked = PokedFor;
        }
        touches = State.Touches;
        for (int i = 0; i < Low.Length; i++)
        {
            Transform sitter = Eyes[Low[i]].parent;
            float off = Low[i] == State.Target && State.Hung == GalleryRules.Portrait && State.Lifter >= 0 ? OffWall : 0f;
            // After enough wrong ones it cannot keep still.
            if (Low[i] == State.Target && off == 0f && State.Hung == GalleryRules.Portrait && State.Wrong >= GalleryRules.Patience && Mathf.Repeat(Time.time, 4f) < 0.5f) off = 0.03f * Mathf.Abs(Mathf.Sin(Time.time * 25f));
            Vector3 goes = sitterRests[Low[i]] + sitter.localRotation * Vector3.forward * off;
            if (sitter.localPosition != goes) sitter.localPosition = Vector3.MoveTowards(sitter.localPosition, goes, delta * 0.5f);
        }
        Candle.intensity = Mathf.MoveTowards(Candle.intensity, State.IsBlown ? 0f : candleFull, delta * candleFull * 3f);
        BelowCarpet.gameObject.SetActive(State.Hung == GalleryRules.Carpet && State.Carrier < 0 && corner.IsUp);
        // The empty chair at each supper is taken after the second and the third photo.
        for (int i = 0; i < Late.Length; i++)
            if (!Late[i].activeSelf && State.Hung > 1 + i && (IsCatchingUp || IsUnseen(Late[i].transform.position))) Late[i].SetActive(true);
        if (State.IsPosed && !wasPosed)
        {
            Sound("Camera flash", FrameRoot.position + Vector3.up * 1.6f);
            if (!IsCatchingUp) Mixer.Here.Sting("Music won");
            if (Decides) Moments.Tell(Moment.StaredAt, Speaker.Nerd);
        }
        wasPosed = State.IsPosed;
        Reserved.SetActive(!IsDone);
        Plate.SetActive(IsDone);
    }

    // They look at whoever plays here when they watch, and otherwise at the next photo. The one that hides it looks innocent.
    Vector3? Stare(int sitter)
    {
        if (State.IsWatching || State.IsPosing || poked > 0f) return Stage.Me.Eye.position;
        if (State.Carrier >= 0 || IsDone) return null;
        if (State.Hung == GalleryRules.Carpet) return BelowCarpet.position;
        return State.Hung == GalleryRules.Portrait && sitter != State.Target ? Eyes[State.Target].position : (Vector3?)null;
    }

    // Straight ahead, or at something.
    void Look(float delta)
    {
        if (State.IsWarned && !wasWarned) Sound("Creak", Stage.Me.Eye.position + Vector3.up, 0.7f, 0.8f);
        wasWarned = State.IsWarned;
        for (int i = 0; i < Eyes.Length; i++)
        {
            Vector3 goes = eyeRests[i];
            if (Stare(i) is Vector3 at)
            {
                Vector3 way = Eyes[i].parent.InverseTransformPoint(at) - eyeRests[i];
                goes += (Vector3)Vector2.ClampMagnitude(new Vector2(way.x, way.y) / Mathf.Max(0.5f, Mathf.Abs(way.z)) * EyeWay, EyeWay);
            }
            if (Eyes[i].localPosition != goes) Eyes[i].localPosition = Vector3.MoveTowards(Eyes[i].localPosition, goes, EyeWay * delta / EyeTime);
        }
    }

    // The ones that hang, the one that is carried, and the next one under the cloth.
    void Carry()
    {
        for (int i = 0; i < Photos.Length; i++)
        {
            Transform photo = Photos[i];
            photo.gameObject.SetActive(i <= State.Hung);
            if (i < State.Hung) photo.SetPositionAndRotation(FrameRoot.TransformPoint(0f, HangsHigh - Below * i, 0.08f), Quaternion.LookRotation(-FrameRoot.up, FrameRoot.forward));
            else if (i == State.Hung && State.Carrier >= 0)
            {
                Transform eye = BodyOf(State.Carrier).Eye;
                photo.SetPositionAndRotation(eye.TransformPoint(0.22f, -0.24f, 0.45f), Quaternion.LookRotation(-eye.up, -eye.forward));
            }
            else if (i == GalleryRules.Cloth) (photo.localPosition, photo.localRotation) = (photoRest, photoTurn);
            // The one below the carpet is a thing of its own; the last one hangs behind a back.
            else if (i == GalleryRules.Carpet) photo.gameObject.SetActive(false);
            else
            {
                Transform sitter = Eyes[State.Target].parent;
                photo.gameObject.SetActive(State.Lifter >= 0);
                photo.SetPositionAndRotation(sitter.TransformPoint(0f, -0.62f, 0.02f), Quaternion.LookRotation(-sitter.up, sitter.forward));
            }
        }
        if (hung == State.Hung) return;
        hung = State.Hung;
        Sound("Hook rail", Photos[hung - 1].position);
        if (Decides && !IsCatchingUp) RoomTalk.Tell("carried");
    }

    // They sink when the eyes come, and every time you moved one stays out.
    void Dim(float delta)
    {
        dip = Mathf.MoveTowards(dip, State.IsWarned || State.IsPosing ? 0.45f : State.IsWatching ? 0.25f : 0f, delta * 2.5f);
        for (int i = 0; i < Lights.Length; i++) Lights[i].intensity = i < State.Caught ? 0f : full[i] * (1f - dip);
    }

    // It is always exactly as high as whoever stands closest.
    void Fit()
    {
        Player near = Apart(0, FrameRoot) < Apart(1, FrameRoot) ? BodyOf(0) : BodyOf(1);
        FrameRoot.localScale = new Vector3(1f, IsDone ? 1f : near.Physique.Tall / BodyOf(Thin).Physique.Tall, 1f);
    }

    protected override void Skip()
    {
        if (State.Carrier >= 0) (State.Hung, State.Carrier) = (State.Hung + 1, -1);
        else if (State.Hung == GalleryRules.Photos) State.IsPosed = true;
        else if (!IsDone) (State.Carrier, State.Lifter) = (Strong, -1);
    }
}
