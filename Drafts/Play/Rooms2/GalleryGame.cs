using System;
using UnityEngine;

public enum GalleryWish : byte { Lift, Drop, Take, Hang, Stand }

public struct GalleryAsk
{
    public GalleryWish What;
}

// The portrait gallery, a game of standing still: fetch three photos from under the cloth and hang them in the empty frame, while the portraits look away now and then. "Don't move. Don't MOVE."
[DefaultExecutionOrder(-25)]
public class GalleryGame : RoomGame<GalleryState, GalleryAsk>
{
    public const int Cloth = 0, Picture = 1, Frame = 2, Yellow = 3;
    const float FarFromEasel = 2.6f, AtEasel = 1.6f, AtFrame = 1.7f, EyeWay = 0.012f, EyeTime = 0.18f, FramedFor = 1f, SheetUp = 0.55f, HangsHigh = 1.95f, Below = 0.3f, FrameLow = 0.42f, ComputerWaits = 1.2f;

    public Transform Sheet, FrameRoot;
    public Transform[] Photos;
    public Transform[] Eyes;
    public GameObject Reserved, Plate;
    // They go out one by one.
    public Light[] Lights;

    GalleryRules rules;
    Vector3 sheetRest, photoRest;
    Quaternion photoTurn;
    Vector3[] eyeRests;
    float[] full;
    float lifted, looks, framed, waits, dip;
    int times, hung;
    bool wasWarned;

    public override bool IsDone => State.Hung == GalleryRules.Photos;
    protected override int Progress => State.Hung * 3 + (State.Carrier >= 0 ? 2 : State.Lifter >= 0 ? 1 : 0);

    void Awake()
    {
        (sheetRest, photoRest, photoTurn) = (Sheet.localPosition, Photos[0].localPosition, Photos[0].localRotation);
        eyeRests = Array.ConvertAll(Eyes, e => e.localPosition);
        full = Array.ConvertAll(Lights, l => l.intensity);
    }

    protected override void Start()
    {
        base.Start();
        if (Decides) rules = new GalleryRules(State, Environment.TickCount);
    }

    public override string PromptOf(int handle)
    {
        if (handle == Yellow) Friend(Strong, "rooms.gallery.yellow");
        if (handle == Yellow || IsDone) return "";
        if (handle == Frame) return State.Carrier < 0 ? framed > 0f ? "" : "Stand in it" : Me == Thin ? "Hang it up" : "Too high to hang it";
        if (State.Carrier >= 0) return "";
        if (handle == Picture) return State.Lifter >= 0 && State.Lifter != Me ? "Take the photo" : "";
        return State.Lifter == Me ? "Let go of the cloth" : State.Lifter >= 0 ? "" : Me == Thin ? "Hold up the cloth" : "Somebody taller has to hold it up";
    }

    public override void Use(int handle)
    {
        if (handle == Yellow || IsDone) return;
        if (handle == Frame && State.Carrier < 0) StandIn();
        else Ask(new GalleryAsk { What = handle == Frame ? GalleryWish.Hang : handle == Picture ? GalleryWish.Take : State.Lifter == Me ? GalleryWish.Drop : GalleryWish.Lift });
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
        else isRight = rules.Hang(body == Thin);
        if (isRight) Changed();
    }

    protected override void Decide(float delta)
    {
        float fastest = 0f;
        for (int i = 0; i < 2; i++)
        {
            if (!IsComputer(i)) fastest = Mathf.Max(fastest, BodyOf(i).Speed.magnitude);
            if (Apart(i, Sheet) > FarFromEasel && rules.Drop(i)) Changed();
        }
        if (IsAnybodyHere && rules.Step(delta, fastest)) Changed();
        waits += delta;
        if (!IsAlone || waits < ComputerWaits) return;
        waits = 0f;
        if (HelpOut()) Changed();
    }

    bool HelpOut()
    {
        if (Me == Thin) return State.Lifter == Me && rules.Take(Strong);
        if (State.Carrier >= 0) return Apart(Me, FrameRoot) < AtFrame && rules.Hang(true);
        return Apart(Me, Sheet) < AtEasel && rules.Lift(Thin, true);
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
        if (State.Lifter == Me) return "Hold it up. Your friend can get under it.";
        if (State.Lifter >= 0) return "Get down and take what is under the cloth.";
        return State.Hung > 0 ? "There are more photos under the cloth." : "Something is under the cloth at the end. One lifts, one takes.";
    }

    protected override void Show(float delta)
    {
        framed -= delta;
        lifted = Mathf.MoveTowards(lifted, State.Lifter >= 0 ? 1f : 0f, delta * 2f);
        Sheet.localPosition = sheetRest + Vector3.up * (SheetUp * Mathf.SmoothStep(0f, 1f, lifted));
        Look(delta);
        Carry();
        Dim(delta);
        if (State.Times > times) Sound("Far laugh", World(new Vector3(0f, 3f, At(Stage.Me).z)), 0.8f, 1.2f);
        times = State.Times;
        if (IsUnseen(FrameRoot.position + Vector3.up * 1.5f)) Fit();
    }

    // Straight ahead, or at whoever plays here.
    void Look(float delta)
    {
        if (State.IsWarned && !wasWarned) Sound("Creak", Stage.Me.Eye.position + Vector3.up, 0.7f, 0.8f);
        wasWarned = State.IsWarned;
        float before = looks;
        looks = Mathf.MoveTowards(looks, State.IsWatching ? 1f : 0f, delta / EyeTime);
        if (looks == 0f && before == 0f) return;
        for (int i = 0; i < Eyes.Length; i++)
        {
            Vector3 way = Eyes[i].parent.InverseTransformPoint(Stage.Me.Eye.position) - eyeRests[i];
            Vector2 side = new Vector2(way.x, way.y) / Mathf.Max(0.5f, Mathf.Abs(way.z)) * EyeWay;
            Eyes[i].localPosition = eyeRests[i] + (Vector3)Vector2.ClampMagnitude(side, EyeWay) * looks;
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
            else (photo.localPosition, photo.localRotation) = (photoRest, photoTurn);
        }
        if (hung == State.Hung) return;
        hung = State.Hung;
        Sound("Hook rail", Photos[hung - 1].position);
        Reserved.SetActive(!IsDone);
        Plate.SetActive(IsDone);
    }

    // They sink when the eyes come, and every time you moved one stays out.
    void Dim(float delta)
    {
        dip = Mathf.MoveTowards(dip, State.IsWarned ? 0.45f : State.IsWatching ? 0.25f : 0f, delta * 2.5f);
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
        else if (!IsDone) (State.Carrier, State.Lifter) = (Strong, -1);
    }
}
