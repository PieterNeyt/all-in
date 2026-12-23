import {edit} from './e.mjs';
edit('Assets/Scripts/GalleryGame.cs',[
[`Hang, Stand }`,`Hang, Stand, Rip, Raise, Blow }`],
[`    public GalleryWish What;
}

// The portrait gallery, a game of standing still: fetch three photos from under the cloth and hang them in the empty frame, while the portraits look away now and then.`,
`    public GalleryWish What;
    public int Which;
}

// The portrait gallery, a game of standing still: three photos in three places, and the portraits stare at the next one. Bring them to the empty frame while they look away now and then.`],
[`    public const int Cloth = 0, Picture = 1, Frame = 2, Yellow = 3;`,`    public const int Cloth = 0, Picture = 1, Frame = 2, Yellow = 3, Carpet = 4, Candles = 5, Bench = 6, Sitter = 10;
    const float BeforeFrame = 2.2f, Stillness = 0.25f, OffWall = 0.16f, StaysOut = 5f, PokedFor = 3f;`],
[`    public Transform[] Eyes;`,`    public Transform[] Eyes;
    // Which of the sitters hang low enough, as places in Eyes; the photo below the corner of the carpet; two who come to the supper.
    public int[] Low;
    public Transform BelowCarpet;
    public GameObject[] Late;
    public Light Candle;`],
[`    bool wasWarned;

    public override bool IsDone => State.Hung == GalleryRules.Photos;
    protected override int Progress => State.Hung * 3 + (State.Carrier`,`    bool wasWarned, wasPosed;
    LiftRug corner;
    Vector3[] sitterRests;
    float poked, blownFor, candleFull;
    int tugs, touches;

    public override bool IsDone => State.IsPosed;
    protected override int Progress => State.Hung * 3 + (State.IsPosed ? 3 : 0) + (State.Carrier`],
[`        full = Array.ConvertAll(Lights, l => l.intensity);
`,`        full = Array.ConvertAll(Lights, l => l.intensity);
        candleFull = Candle.intensity;
        sitterRests = Array.ConvertAll(Eyes, e => e.parent.localPosition);
        corner = Array.Find(Room.GetComponentsInChildren<LiftRug>(true), r => r.name == "Runner corner");
        foreach (GameObject guest in Late) guest.SetActive(false);
`],
[`new GalleryRules(State, Environment.TickCount);`,`new GalleryRules(State, Environment.TickCount, Low);`],
[`        if (handle == Yellow || IsDone) return "";
        if (handle == Frame) return State.Carrier < 0 ?`,`        if (handle == Bench) return "Feel the cushion";
        if (handle == Candles) return State.IsBlown ? "" : "Blow them out";
        if (handle >= Sitter) return OfSitter(handle - Sitter);
        if (handle == Yellow || IsDone) return "";
        if (handle == Carpet) return State.Hung == GalleryRules.Carpet && State.Carrier < 0 ? "Pull at the photo, both at once" : "";
        if (handle == Frame && State.Hung == GalleryRules.Photos) return "";
        if (handle == Frame) return State.Carrier < 0 ?`],
[`        if (State.Carrier >= 0) return "";
        if (handle == Picture)`,`        if (State.Carrier >= 0 || State.Hung != GalleryRules.Cloth) return "";
        if (handle == Picture)`],
[`    public override void Use(int handle)
    {
        if (handle == Yellow || IsDone) return;
        if (handle == Frame && State.Carrier < 0) StandIn();`,`    string OfSitter(int which)
    {
        if (IsDone || State.Carrier >= 0) return "";
        // Three of them do not mind before that.
        if (State.Hung != GalleryRules.Portrait) return Array.IndexOf(Low, which) % 5 == 0 ? "Poke it" : "";
        if (State.Lifter == Me) return which == State.Target ? "Hang it back" : "";
        if (State.Lifter >= 0) return which == State.Target ? "Reach behind it" : "";
        return Me == Strong ? "Take it off the wall" : "Too heavy for you";
    }

    public override void Use(int handle)
    {
        if (PromptOf(handle) == "") return;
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
        if (handle == Frame && State.Carrier < 0) StandIn();`],
[`    protected override void Judge(GalleryAsk ask, int body)
    {
        if (rules == null) return;`,`    void UseSitter(int which)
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
        if (rules == null) return;`],
[`        else if (ask.What == GalleryWish.Take) isRight = rules.Take(body);`,`        else if (ask.What == GalleryWish.Take) isRight = rules.Take(body);
        else if (ask.What == GalleryWish.Raise) isRight = rules.Lift(body, body == Thin, ask.Which);
        else if (ask.What == GalleryWish.Rip) isRight = rules.Rip(body, Strong) && (!IsAlone || State.Carrier >= 0 || rules.Rip(1 - body, Strong));
        else if (ask.What == GalleryWish.Blow) isRight = State.IsBlown = true;`],
[`            if (Apart(IsComputer(i) ? Me : i, Sheet) > FarFromEasel && rules.Drop(i)) Changed();
        }`,`            if (Apart(IsComputer(i) ? Me : i, Held) > FarFromEasel && rules.Drop(i)) Changed();
        }
        if (rules.Pose(Poses(0) && Poses(1), delta) || IsDone && !wasPosed) Changed();
        // Behind your back somebody lights them again.
        blownFor = State.IsBlown && IsUnseen(Candle.transform.position) ? blownFor + delta : 0f;
        if (blownFor > StaysOut)
        {
            State.IsBlown = false;
            Changed();
        }`],
[`    bool HelpOut()
    {
        if (Me`,`    // What is held up now.
    Transform Held => State.Hung == GalleryRules.Portrait ? Eyes[State.Target].parent : Sheet;

    bool Poses(int body) => IsComputer(body) || Apart(body, FrameRoot) < BeforeFrame && BodyOf(body).Speed.magnitude < Stillness && Looks(BodyOf(body), FrameRoot.position + Vector3.up * 1.5f, 40f);

    bool HelpOut()
    {
        if (State.Hung == GalleryRules.Portrait && State.Carrier < 0) return Me == Strong ? State.Lifter == Me && rules.Take(Thin) : Apart(Me, Held) < AtEasel && rules.Lift(Strong, false, State.Target);
        if (Me`],
[`        return Apart(Me, Sheet) < AtEasel && rules`,`        return State.Hung == GalleryRules.Cloth && Apart(Me, Sheet) < AtEasel && rules`],
[`        if (State.Carrier >= 0) return "To the empty frame. Stand still when they look.";
`,`        if (State.Carrier >= 0) return "To the empty frame. Stand still when they look.";
        if (State.Hung == GalleryRules.Photos) return "They want you two in it. Stand before the frame together and hold still.";
        if (State.Hung == GalleryRules.Carpet) return corner.IsUp ? "It is stuck. Pull at the same moment. Count together." : "They all stare at one corner of the carpet. Lift it.";
        if (State.Hung == GalleryRules.Portrait) return State.Lifter == Me ? "Hold it. Your friend can reach behind it." : State.Lifter >= 0 ? "Reach behind the portrait that he holds." : "They all stare at one portrait. The strong one takes it off the wall.";
`],
[`return State.Hung > 0 ? "There are more photos under the cloth." : "Something is under`,`return "Something is under`],
[`        framed -= delta;
        lifted = Mathf.MoveTowards(lifted, State.Lifter >= 0 ?`,`        framed -= delta;
        poked -= delta;
        lifted = Mathf.MoveTowards(lifted, State.Lifter >= 0 && State.Hung == GalleryRules.Cloth ?`],
[`        Look(delta);
        Carry();`,`        Look(delta);
        Answer(delta);
        Carry();`],
[`    // Straight ahead, or at whoever plays here.`,`    // What pulls, is lifted, goes out or takes its picture.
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
            Vector3 goes = sitterRests[Low[i]] + sitter.localRotation * Vector3.forward * off;
            if (sitter.localPosition != goes) sitter.localPosition = Vector3.MoveTowards(sitter.localPosition, goes, delta * 0.5f);
        }
        Candle.intensity = Mathf.MoveTowards(Candle.intensity, State.IsBlown ? 0f : candleFull, delta * candleFull * 3f);
        BelowCarpet.gameObject.SetActive(State.Hung == GalleryRules.Carpet && State.Carrier < 0 && corner.IsUp);
        // The two empty chairs at the supper are taken, one for every photo after the first.
        for (int i = 0; i < Late.Length; i++)
            if (!Late[i].activeSelf && State.Hung > 1 + i / 2 && (IsCatchingUp || IsUnseen(Late[i].transform.position))) Late[i].SetActive(true);
        if (State.IsPosed && !wasPosed)
        {
            Sound("Camera flash", FrameRoot.position + Vector3.up * 1.6f);
            if (!IsCatchingUp) Mixer.Here.Sting("Music won");
            if (Decides) Moments.Tell(Moment.StaredAt, Speaker.Nerd);
        }
        wasPosed = State.IsPosed;
    }

    // They look at whoever plays here when they watch, and otherwise at the next photo. The one that hides it looks innocent.
    Vector3? Stare(int sitter)
    {
        if (State.IsWatching || State.IsPosing || poked > 0f) return Stage.Me.Eye.position;
        if (State.Carrier >= 0 || IsDone) return null;
        if (State.Hung == GalleryRules.Carpet) return BelowCarpet.position;
        return State.Hung == GalleryRules.Portrait && sitter != State.Target ? Eyes[State.Target].position : (Vector3?)null;
    }

    // Straight ahead, or at something.`],
[`        float before = looks;
        looks = Mathf.MoveTowards(looks, State.IsWatching ? 1f : 0f, delta / EyeTime);
        if (looks == 0f && before == 0f) return;
        for (int i = 0; i < Eyes.Length; i++)
        {
            Vector3 way = Eyes[i].parent.InverseTransformPoint(Stage.Me.Eye.position) - eyeRests[i];
            Vector2 side = new Vector2(way.x, way.y) / Mathf.Max(0.5f, Mathf.Abs(way.z)) * EyeWay;
            Eyes[i].localPosition = eyeRests[i] + (Vector3)Vector2.ClampMagnitude(side, EyeWay) * looks;
        }`,`        for (int i = 0; i < Eyes.Length; i++)
        {
            Vector3 goes = eyeRests[i];
            if (Stare(i) is Vector3 at)
            {
                Vector3 way = Eyes[i].parent.InverseTransformPoint(at) - eyeRests[i];
                goes += (Vector3)Vector2.ClampMagnitude(new Vector2(way.x, way.y) / Mathf.Max(0.5f, Mathf.Abs(way.z)) * EyeWay, EyeWay);
            }
            if (Eyes[i].localPosition != goes) Eyes[i].localPosition = Vector3.MoveTowards(Eyes[i].localPosition, goes, EyeWay * delta / EyeTime);
        }`],
[`    float lifted, looks, framed,`,`    float lifted, framed,`],
[`            else (photo.localPosition, photo.localRotation) = (photoRest, photoTurn);
        }`,`            else if (i == GalleryRules.Cloth) (photo.localPosition, photo.localRotation) = (photoRest, photoTurn);
            // The one below the carpet is a thing of its own; the last one hangs behind a back.
            else if (i == GalleryRules.Carpet) photo.gameObject.SetActive(false);
            else
            {
                Transform sitter = Eyes[State.Target].parent;
                photo.gameObject.SetActive(State.Lifter >= 0);
                photo.SetPositionAndRotation(sitter.TransformPoint(0f, -0.62f, 0.02f), Quaternion.LookRotation(-sitter.up, sitter.forward));
            }
        }`],
[`State.IsWarned ? 0.45f :`,`State.IsWarned || State.IsPosing ? 0.45f :`],
[`        if (State.Carrier >= 0) (State.Hung, State.Carrier) = (State.Hung + 1, -1);
        else if (!IsDone)`,`        if (State.Carrier >= 0) (State.Hung, State.Carrier) = (State.Hung + 1, -1);
        else if (State.Hung == GalleryRules.Photos) State.IsPosed = true;
        else if (!IsDone)`],
]);
