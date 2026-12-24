using System;
using UnityEngine;

// What the dinner looks and sounds like on this computer: compares what is with what was, and moves the things there.
[DefaultExecutionOrder(5)]
public class DinnerShow : MonoBehaviour
{
    const float LidOpen = -78f, TipBack = -52f, TipTime = 2.2f, Away = 1.7f, CardLies = 0.081f, CardLarge = 1.8f, Ajar = 9f, WideAjar = 52f, FifthRide = 2.2f;
    // How far the chandelier comes down: low enough for the shortest arm, just above the candles on the table.
    const float DropBy = 1.4f, Sways = 2.2f, Hangs = 15f, NudgeTime = 2.4f;
    static readonly Vector3 BackFeet = new Vector3(0f, 0f, -0.33f);

    public DinnerTable Table;
    public Transform Clock;
    // Chair and sign together; the place cards in the same order.
    public Transform[] Chairs, PlaceCards;
    // The four cards to lay, and the lids they are under.
    public Transform[] Cards, Covers, LidPlates;
    // On the plates of the big one, the nerd, the tourist and the bro.
    public Transform[] MealCovers, Meats;
    public Renderer[] Soot;
    public Transform Chandelier;
    // The sign beside every guest of the chandelier, and what all signs look like: the castle picks other chairs every evening.
    public MeshFilter[] BoardSigns;
    public Collider[] Touches;
    public Mesh[] SignMeshes;
    // One candlestick after the other.
    public Transform[] Candles;
    public Transform HostPlates, Snorer, Board, Cord, FifthBoard, FifthCover, FifthKey, HostCard;
    public GameObject[] HiddenVents;
    // On the back of every chair.
    public GameObject[] LitSigns;
    public Transform[] Helmets;
    public Door FriendsDoor;
    public BoxCollider CrackSlab;

    struct Moving
    {
        public Vector3 Rest;
        public Quaternion Turn;
    }

    const float Upright = 0.5f, HalfChair = 0.39f;

    Moving[] chairs, plates;
    Collider[][] solids;
    CharacterController[] people;
    bool[] loose;
    Vector3 board, cord, fifth, chandelier;
    Quaternion hangs;
    Quaternion[] boards;
    float[] tips, slides, gaps, helmetTurn, helmetWish;
    float untilHelmet = 12f, breath, sinceStrike = 1000f, crack, fifthOut, cordPulled, turned, tipping, sinceDrop, sinceNudge = 100f;
    int near = -1;

    DinnerState State => Table.State;
    static Transform View => NetStage.Now.View.transform;
    static float Soft(float speed) => 1f - Mathf.Exp(-speed * Time.deltaTime);

    void Awake()
    {
        chairs = Array.ConvertAll(Chairs, c => new Moving { Rest = c.localPosition, Turn = c.localRotation });
        (solids, loose) = (Array.ConvertAll(Chairs, c => c.GetComponentsInChildren<Collider>()), new bool[Chairs.Length]);
        plates = new Moving[HostPlates.childCount];
        for (int i = 0; i < plates.Length; i++)
        {
            Transform plate = HostPlates.GetChild(i);
            plates[i] = new Moving { Rest = plate.localPosition };
            plate.gameObject.SetActive(false);
        }
        (tips, slides, gaps, helmetTurn, helmetWish) = (new float[Chairs.Length], new float[Chairs.Length], new float[Chairs.Length], new float[Helmets.Length], new float[Helmets.Length]);
        (board, cord, fifth) = (Board.localPosition, Cord.localPosition, FifthBoard.localPosition);
        (chandelier, hangs) = (Chandelier.localPosition, Chandelier.localRotation);
        boards = Array.ConvertAll(Touches, t => t.transform.parent.localRotation);
        foreach (GameObject part in HiddenVents) part.SetActive(false);
        Table.Told += Tell;
    }

    void OnDestroy() => Table.Told -= Tell;

    static void Play(string name, Vector3 place, float loudness = 1f) => Mixer.Here.Play(name, place, loudness);

    // Only what just happened makes a sound.
    void Tell(DinnerState before)
    {
        DinnerState now = State;
        for (int i = 0; i < BoardSigns.Length; i++) BoardSigns[i].sharedMesh = SignMeshes[now.Right[Array.IndexOf(DinnerRules.GuestOf, i % 4)]];
        if (before == null)
        {
            (sinceDrop, sinceNudge) = (Hangs - 0.5f, 100f);
            for (int i = 0; i < Soot.Length; i++) Soot[i].enabled = (now.Wiped & 1 << i) == 0;
            (turned, fifthOut, crack) = (now.IsFifthOut ? 1f : 0f, now.IsFifthOut ? 1f : 0f, now.Crack == 2 ? WideAjar : now.Crack == 1 ? Ajar : 84f);
            CrackSlab.enabled = now.Crack > 0;
            return;
        }
        if (now.Strokes > before.Strokes) Play("Clock strike", Clock.position);
        if (now.AreMealsOpen && !before.AreMealsOpen) foreach (Transform cover in MealCovers) Play("Dome lifted", cover.position, 0.6f);
        for (int i = 0; i < 2; i++) if (now.Bites[i] > before.Bites[i]) Play("Cutlery", Meats[i].position, 0.8f);
        if (now.Stacked > before.Stacked)
        {
            Play("Plate", HostPlates.position);
            Play("Door lock", now.Stacked switch { 1 => new Vector3(0f, 1.2f, -15.8f), 2 => new Vector3(-8.8f, 1.2f, -7.8f), 3 => new Vector3(8.8f, 1.2f, 5.4f), _ => new Vector3(0f, 1.2f, -40f) });
        }
        for (int i = 0; i < 4; i++)
        {
            if (now.Lids[i] && !before.Lids[i]) Play("Dome lifted", Covers[i].position);
            if (now.Cards[i] != before.Cards[i] && now.Cards[i] != DinnerState.UnderLid) Play("Plate", CardPlace(i).position, 0.25f);
        }
        for (int i = 0; i < Soot.Length; i++)
        {
            if ((now.Wiped & ~before.Wiped & 1 << i) == 0) continue;
            Soot[i].enabled = false;
            Play("Dust trickle", Soot[i].transform.position);
        }
        if (now.Tips > before.Tips)
        {
            tipping = TipTime;
            Play("Creak", Chairs[now.Tipped].position);
        }
        if (now.IsDropped && !before.IsDropped)
        {
            sinceDrop = 0f;
            Play("Chandelier drops", Chandelier.position + Vector3.down * 6f);
            Play("Armours rattle", Helmets[0].position);
        }
        if (now.Nudges > before.Nudges)
        {
            sinceNudge = 0f;
            Play(now.Nudged == DinnerPart.Lid ? "Cutlery" : "Creak", PlaceOfNudge);
        }
        if (now.Mistakes > before.Mistakes) Play("Blink", Candles[Mathf.Min(now.Mistakes - 1, Candles.Length - 1)].position, 0.6f);
        if (now.IsFifthOut && !before.IsFifthOut)
        {
            Play("Castle moves", Chairs[0].position);
            foreach (int i in new[] { 1, 6, 9, 14 }) Play("Creak", Chairs[i].position);
        }
        if (now.Shoves > before.Shoves) Play("Sideboard pushed", Board.position);
        if (now.Rings > before.Rings) Play("Bell cord", Cord.position);
        if (now.Pulls > before.Pulls)
        {

            Play("Bell cord", Cord.position);
        }
        if (now.IsFifthOpen != before.IsFifthOpen) Play(now.IsFifthOpen ? "Dome lifted" : "Lid shuts", FifthCover.position);
        if (now.HasKey && !before.HasKey) Play("Key picked up", FifthKey.position);
        if (now.Crack != before.Crack) CrackSlab.enabled = now.Crack > 0;
        if (now.Crack == 1 && before.Crack == 0) FriendsDoor.Widest = crack = Ajar;
        if (now.Crack == 2 && before.Crack == 1) Play("Creak", CrackSlab.transform.position, 0.7f);
        if (now.Hints > before.Hints) Table.Show(now.Hint, now.HintLasts);
    }

    void Update()
    {
        float delta = Time.deltaTime;
        sinceNudge += delta;
        MoveChandelier(delta);
        MoveChairs(delta);
        MoveCards();
        TurnHelmets(delta);
        Breathe();

        for (int i = 0; i < Covers.Length; i++)
        {
            float shivers = Mathf.Abs(Shiver(DinnerPart.Lid, i));
            Lift(Covers[i], State.Lids[i] ? 1f : 0.15f * shivers, State.Lids[i] || shivers == 0f ? 4f : 25f);
        }
        foreach (Transform cover in MealCovers) Lift(cover, State.AreMealsOpen ? 1f : 0f);
        // Without a hand on the cord it is already on its way down.
        Lift(FifthCover, !State.IsFifthOpen ? 0f : State.IsPulled || State.HasKey ? 1f : 0.5f);
        for (int i = 0; i < 2; i++) Shrink(Meats[i], State.AreMealsOpen ? 1f - State.Bites[i] / (float)DinnerRules.Bites : 1f);
        for (int i = 0; i < plates.Length; i++) HostPlates.GetChild(i).gameObject.SetActive(i < State.Stacked);
        for (int i = 0; i < Candles.Length; i++) Candles[i].gameObject.SetActive(State.Mistakes <= i);
        for (int i = 0; i < LitSigns.Length; i++) LitSigns[i].SetActive((State.Signs & 1 << i) != 0);

        FifthKey.gameObject.SetActive(!State.HasKey);

        fifthOut = Mathf.MoveTowards(fifthOut, State.IsFifthOut ? 1f : 0f, delta / FifthRide);
        // From below the end of the table: first out, then up.
        FifthBoard.gameObject.SetActive(fifthOut > 0f);
        FifthBoard.localPosition = fifth + Vector3.forward * (0.75f * (1f - Mathf.SmoothStep(0f, 1f, fifthOut / 0.55f))) + Vector3.down * (0.48f * (1f - Mathf.SmoothStep(0f, 1f, (fifthOut - 0.5f) / 0.5f)));
        Board.localPosition = Vector3.Lerp(Board.localPosition, board + Vector3.forward * (Away * State.Board), Soft(7f));
        // Until the sideboard is gone nobody can reach it.
        cordPulled = Mathf.MoveTowards(cordPulled, State.IsPulled ? 1f : 0f, delta / 0.25f);
        Cord.localPosition = cord + Vector3.down * (0.16f * Mathf.SmoothStep(0f, 1f, cordPulled));
        MoveCrack();
    }

    // Falls through its chain, stops with a blow and swings out.
    void MoveChandelier(float delta)
    {
        // Hands find a board, but nobody bumps into it.
        foreach (Collider touch in Touches) foreach (CharacterController person in People) if (person.enabled) Physics.IgnoreCollision(touch, person);
        sinceDrop += delta;
        // Still again: nothing to move.
        if (sinceDrop > Hangs && sinceNudge > NudgeTime + 0.5f) return;
        float falls = Mathf.Sqrt(DropBy / 4.9f), after = sinceDrop - falls, sways = after < 0f || after > Hangs - 1.5f ? 0f : Sways * Mathf.Exp(-0.35f * after);
        Chandelier.localPosition = chandelier + Vector3.down * (State.IsDropped ? Mathf.Min(DropBy, 4.9f * sinceDrop * sinceDrop) : 0f);
        Chandelier.localRotation = Quaternion.Euler(Mathf.Sin(after * 1.2f) * sways, 0f, Mathf.Sin(after * 1.2f) * 0.5f * sways) * hangs;
        for (int i = 0; i < boards.Length; i++) Touches[i].transform.parent.localRotation = boards[i] * Quaternion.Euler(14f * Shiver(DinnerPart.Board, i % 4), 0f, 0f);
    }

    // From -1 to 1 for whatever moves to be noticed, 0 for all the rest.
    float Shiver(DinnerPart part, int which) => sinceNudge < NudgeTime && State.Nudged == part && State.NudgedWhich == which ? Mathf.Sin(sinceNudge * 24f) * (1f - sinceNudge / NudgeTime) : 0f;

    public Vector3 PlaceOfNudge => State.Nudged switch
    {
        DinnerPart.Lid => Covers[State.NudgedWhich].position,
        DinnerPart.Board => Soot[State.NudgedWhich].transform.position,
        _ => Chairs[State.NudgedWhich].position + Vector3.up,
    };

    // From 0 to 1.
    static void Lift(Transform cover, float open, float speed = 4f) => cover.localRotation = Quaternion.Slerp(cover.localRotation, Quaternion.Euler(LidOpen * open, 0f, 0f), Soft(speed));

    static void Shrink(Transform meat, float size)
    {
        meat.localScale = Vector3.Lerp(meat.localScale, Vector3.one * Mathf.Max(0.001f, size), Soft(8f));
    }

    // Where the chair stands when it is upright.
    bool IsSomebodyAt(int chair)
    {
        Matrix4x4 at = (Chairs[chair].parent.localToWorldMatrix * Matrix4x4.TRS(chairs[chair].Rest, chairs[chair].Turn, Vector3.one)).inverse;
        foreach (Player player in NetStage.Now.Bodies)
        {
            Vector3 off = at.MultiplyPoint3x4(player.transform.position);
            float room = HalfChair + player.Physique.Radius;
            if (Mathf.Abs(off.x) < room && Mathf.Abs(off.z) < room) return true;
        }
        return false;
    }

    CharacterController[] People => people ??= Array.ConvertAll(NetStage.Now.Bodies, b => b.GetComponent<CharacterController>());

    // Eyes and hands still find it. Every frame, because a body that is put somewhere forgets it.
    void Loosen(int chair, bool isLoose)
    {
        if (!isLoose && !loose[chair]) return;
        loose[chair] = isLoose;
        foreach (CharacterController person in People)
            if (person.enabled) foreach (Collider solid in solids[chair]) if (solid.enabled) Physics.IgnoreCollision(solid, person, isLoose);
    }

    void MoveChairs(float delta)
    {
        tipping -= delta;
        bool isTurned = State.IsFifthOut;
        turned = Mathf.MoveTowards(turned, isTurned ? 1f : 0f, delta / 1.6f);
        Vector3 me = NetStage.Now.Me.transform.position;
        int closest = -1;
        for (int i = 0; i < Chairs.Length; i++)
        {
            bool isTaken = Array.IndexOf(State.Seats, i) >= 0 || DinnerRules.IsFriends(i);
            // It does not come back onto somebody, and as long as it moves it lets everybody through.
            bool isFilled = !isTaken && IsSomebodyAt(i);
            tips[i] = Mathf.Lerp(tips[i], !isTaken && (i == State.Tipped && tipping > 0f || tips[i] < -Upright && isFilled) ? TipBack : 0f, Soft(6f));
            Loosen(i, !isTaken && (tips[i] < -Upright || turned > 0f && turned < 1f || loose[i] && isFilled));
            // A chair makes room for whoever comes past, and shivers when it knows better.
            gaps[i] = Mathf.Lerp(gaps[i], slides[i], Soft(5f));
            // Only empty ones turn away from the table, all together and for everybody to see.
            Quaternion turn = chairs[i].Turn * Quaternion.Euler(0f, isTaken ? 0f : 180f * Mathf.SmoothStep(0f, 1f, turned), 0f), tip = Quaternion.Euler(tips[i], 0f, 5f * (Shiver(DinnerPart.Chair, i) + Shiver(DinnerPart.Lay, i)));
            Chairs[i].localRotation = turn * tip;
            Chairs[i].localPosition = chairs[i].Rest + chairs[i].Turn * Vector3.back * gaps[i] + turn * (BackFeet - tip * BackFeet);
            Vector3 off = Chairs[i].position - me;
            if (!isTaken && new Vector2(off.x, off.z).sqrMagnitude < 1.2f) closest = i;
        }
        if (closest >= 0 && closest != near && State.Step >= DinnerStep.Table && slides[closest] < 0.05f && State.Seats[Array.IndexOf(NetStage.Now.Bodies, NetStage.Now.Me)] < 0)
        {
            slides[closest] += 0.012f;
            Play("Creak", Chairs[closest].position, 0.25f);
        }
        near = closest;
    }

    Transform CardPlace(int card) => State.Cards[card] >= 0 ? PlaceCards[State.Cards[card]] : LidPlates[Array.IndexOf(State.Under, card)];

    void MoveCards()
    {
        for (int i = 0; i < Cards.Length; i++)
        {
            int where = State.Cards[i];
            Transform card = Cards[i];
            if (where <= DinnerState.InHand)
            {
                Player holder = NetStage.Now.Bodies[DinnerState.InHand - where];
                Transform eye = holder == NetStage.Now.Me ? View : holder.Eye;
                Vector3 place = eye.position + eye.forward * 0.42f + eye.right * 0.14f - eye.up * 0.15f;
                card.SetPositionAndRotation(Vector3.Lerp(card.position, place, Soft(30f)), Quaternion.LookRotation(place - eye.position, eye.up));
                card.localScale = Vector3.Lerp(card.localScale, Vector3.one, Soft(12f));
                card.gameObject.SetActive(true);
                continue;
            }
            Transform at = CardPlace(i);
            bool isLaid = where >= 0;
            card.localScale = Vector3.Lerp(card.localScale, Vector3.one * CardLarge, Soft(12f));
            card.gameObject.SetActive(isLaid || State.Lids[Array.IndexOf(State.Under, i)]);
            // Read from the chair, or from the side of the table that has a lid open.
            Quaternion turn = isLaid ? at.rotation * Quaternion.Euler(0f, 180f, 0f) : Quaternion.LookRotation(Vector3.ProjectOnPlane(at.position - View.position, Vector3.up) + Vector3.down * 0.7f);
            card.SetPositionAndRotation(Vector3.Lerp(card.position, at.position + Vector3.up * (isLaid ? CardLies : 0.115f), Soft(12f)), turn);
        }
        for (int i = 0; i < PlaceCards.Length; i++) PlaceCards[i].gameObject.SetActive(Array.IndexOf(State.Cards, i) < 0);
        HostCard.gameObject.SetActive(State.HostSeat == DinnerState.HeadOfTable || State.HostSeat < 0);
    }

    // Now and then one of the armours looks at you. You only hear it.
    void TurnHelmets(float delta)
    {
        untilHelmet -= delta;
        if (untilHelmet <= 0f)
        {
            untilHelmet = UnityEngine.Random.Range(10f, 25f);
            int i = UnityEngine.Random.Range(0, Helmets.Length);
            Vector3 way = Helmets[i].parent.InverseTransformDirection(View.position - Helmets[i].position);
            float wish = Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -75f, 75f);
            if (!IsInSight(Helmets[i].position) && Mathf.Abs(wish - helmetTurn[i]) > 12f)
            {
                helmetWish[i] = wish;
                Play("Helmet turns", Helmets[i].position, 0.5f);
            }
        }
        for (int i = 0; i < Helmets.Length; i++)
        {
            if (helmetTurn[i] == helmetWish[i] || IsInSight(Helmets[i].position)) continue;
            helmetTurn[i] = Mathf.MoveTowards(helmetTurn[i], helmetWish[i], 160f * delta);
            Helmets[i].localRotation = Quaternion.Euler(0f, helmetTurn[i], 0f);
        }
    }

    static bool IsInSight(Vector3 place) => Vector3.Angle(View.forward, place - View.position) < 62f;

    // The lid on the last plate goes up and down like a chest, until the photo.
    void Breathe()
    {
        breath += Time.deltaTime;
        // Every guest that sits makes it sleep deeper.
        int deep = State.CountRight();
        float up = State.IsSnoring ? 0.5f - 0.5f * Mathf.Cos(breath * 1.5f) : 0f;
        Snorer.localRotation = Quaternion.Euler(-(3.2f + 1.3f * deep) * up, 0f, 0f);
        if (State.IsSnoring && (View.position - Snorer.position).magnitude < 3.2f + deep) Mixer.Here.Keep("Breath", Snorer, 0.7f + 0.1f * deep);
    }

    void MoveCrack()
    {
        if (State.Crack == 0) return;
        float wanted = State.Crack == 2 ? WideAjar : Ajar;
        if (FriendsDoor.Now.IsOpen && Mathf.Abs(crack - wanted) > 0.1f)
        {
            crack = Mathf.Lerp(Mathf.Min(crack, WideAjar), wanted, Soft(2.5f));
            FriendsDoor.Widest = crack;
            FriendsDoor.Show(FriendsDoor.Now, true);
        }
    }
}
