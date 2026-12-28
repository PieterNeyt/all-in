using UnityEngine;

// Everything the porter does with his hands and his head: a few ways to come, to wait, to take a case, to give and to go. Only looks at the numbers it gets, so that it can be tried without playing.
// Everything in the space of the desk, see PorterBody.
public class PorterMoves
{
    public const int Comings = 3, Goings = 3, Takings = 3, Waits = 6;
    public const float Here = 3.5f, Gone = 3.5f;
    // His fingers hang this far below his wrist: he stands on the tips of them.
    const float Top = 1.05f, Stands = Top + 0.056f, Deep = -2.75f, Below = -1.8f, Peeks = -1.05f, Slot = 5f;
    // Seconds after he was given a case that he knows enough about it, by the way he looks: he listens to it, shakes it or smells at it.
    static readonly float[] Looks = { 2.4f, 2.3f, 2.5f };
    // Seconds after that: it hangs behind his desk, he lets it go, and it is gone.
    const float Lifts = 0.95f, Swings = 1.75f, LetsGo = 2.3f, Falls = 0.7f;

    // Visits and cases so far: they choose the way he does it.
    public int Visit, Paid;
    // What he was given, and where the middle of it was in the arms of whoever brought it, in the space of the desk.
    public LuggageKind Case;
    public Vector3 From;
    public ChoreGift Gift;
    public bool IsHere;
    // Seconds since he came or went, got the case and told the tasks.
    public float Since, SincePaid = 99f, SinceTold = 99f, Now;
    // From 0 to 1: how far he came nearer unseen, and how much he wants what somebody has.
    public float Nearer, Wants;
    // In the world.
    public Vector3 Eye;

    readonly PorterBody body;
    float tilt;

    // Where the case is now, in the space of the desk, as long as he has it.
    public bool HasCase => SincePaid < BelowAt(Paid);
    public Vector3 CaseAt { get; private set; }
    public Quaternion CaseTurn { get; private set; } = Quaternion.identity;

    public PorterMoves(PorterBody body) => this.body = body;

    public static float LooksUntil(int paid) => Looks[paid % Takings];
    public static float ShakesAt(int paid) => paid % Takings == 1 ? 1.15f : -1f;
    public static float SmellsAt(int paid) => paid % Takings == 2 ? 1.2f : -1f;
    // It is through the floor, it stands with the others, he gives something for it, and he is ready for the next one.
    public static float BelowAt(int paid) => LooksUntil(paid) + LetsGo + Falls;
    public static float StandsAt(int paid) => BelowAt(paid) + 0.55f;
    public static float GivenAt(int paid) => BelowAt(paid) + 1.4f;
    public static float RestedAt(int paid) => BelowAt(paid) + 2.4f;
    public int Coming => Visit % Comings;
    int Going => Visit / 2 % Goings;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static float Smooth(float from, float to, float now) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, now));
    static float Between(float from, float to, float now, float blend) => Smooth(from, from + blend, now) * (1f - Smooth(to - blend, to, now));
    static float Own(int i) => Mathf.Repeat(Mathf.Sin(i * 12.9f + 4.1f) * 437.5f, 1f);

    // Another one than the last time.
    public static int WaitOf(int slot) => (slot * 5 + (int)(Own(slot / Waits) * Waits)) % Waits;

    public void Pose(float delta)
    {
        float paid = Smooth(0f, 0.3f, SincePaid) * (1f - Smooth(RestedAt(Paid) - 0.4f, RestedAt(Paid), SincePaid));
        body.Lean = Mathf.SmoothStep(0f, 1f, Mathf.Max(Nearer, Wants * 0.8f));
        (body.Twist, body.LooksAt, body.HeadUp, body.Raised) = (0f, Eye, 1f, 0f);
        (listens, smells) = (0f, 0f);
        float hangs = IsHere ? 50f * (Own(Mathf.FloorToInt(Now / 3.7f)) - 0.5f) : 40f;
        if (IsHere) Come();
        else Go();
        for (int i = 0; i < 2; i++) Rest(i);
        if (IsHere)
        {
            float quiet = (1f - Wants) * (1f - paid) * Smooth(Here, Here + 0.4f, Since) * Smooth(4f, 4.4f, SinceTold);
            if (quiet > 0f) hangs = Mathf.Lerp(hangs, Wait(quiet), quiet);
            if (SinceTold < 4f) Point(Between(0.2f, 4f, SinceTold, 0.55f));
            if (Wants > 0f) Beg(Mathf.SmoothStep(0f, 1f, Wants) * (1f - paid));
            if (SincePaid < RestedAt(Paid)) hangs = Take(hangs, paid);
        }
        tilt = Mathf.MoveTowards(tilt, hangs, delta * (IsHere ? 200f : 110f));
        body.Tilt = tilt;
        body.Put();
        // The hands that belong to his face go where it is now.
        if (IsHere && AtFace()) body.Put();
    }

    // ---- To come and to go

    void Come()
    {
        if (Coming == 2)
        {
            // First only his eyes come over the edge.
            body.Down = Since < 1.4f ? Mathf.Lerp(Deep, Peeks, Smooth(0.35f, 1.1f, Since)) : Mathf.Lerp(Peeks, 0f, Smooth(2.5f, 3.2f, Since));
            return;
        }
        body.Down = Since < 1.2f ? Mathf.Lerp(Deep, Below, Smooth(0.35f, 0.9f, Since)) : Mathf.Lerp(Below, 0f, Smooth(1.6f, 2.9f, Since));
        // With his chin on his chest, or with his face to the wall.
        float turned = Mathf.InverseLerp(2.98f, 3.1f, Since);
        if (Coming == 0) body.HeadUp = turned;
        else body.Twist = 180f * (1f - turned);
    }

    void Go()
    {
        if (Going == 2)
        {
            // Something pulls him down, in three goes.
            body.Down = Mathf.Lerp(0f, -0.35f, Smooth(0.7f, 0.85f, Since)) + Mathf.Lerp(0f, -0.5f, Smooth(1.2f, 1.35f, Since)) + Mathf.Lerp(0f, Deep + 0.85f, Smooth(1.8f, 2.9f, Since));
            return;
        }
        body.Down = Since < 2.4f ? Mathf.Lerp(0f, Below, Smooth(0.9f, 2.1f, Since)) : Mathf.Lerp(Below, Deep, Smooth(2.5f, 2.95f, Since));
    }

    // When a hand is on the desk, for the sounds too.
    public float Lands(int i) => Coming == 2 ? (i == 1 ? 1.3f : 2.1f) : 1.05f + 0.35f * i;
    public float Leaves(int i) => (Going == 2 ? 1.6f : 2.15f) + 0.25f * i;
    public bool Rings => Coming == 2;
    public const float RingsAt = 1.95f;

    static readonly Vector3 Flat = new Vector3(0f, 0.09f, 1f).normalized, FlatPalm = new Vector3(0f, -1f, 0.09f).normalized;

    // On the desk. Behind the edge they go straight up, and only then over it.
    void Rest(int i)
    {
        float side = i == 0 ? -1f : 1f, on = IsHere ? Smooth(Lands(i) - 0.3f, Lands(i) + 0.05f, Since) : 1f - Smooth(Leaves(i), Leaves(i) + 0.35f, Since);
        Vector3 away = V(side * 0.3f, body.Down + 1.05f, -0.86f), over = V(side * 0.36f, Top + 0.22f, -0.72f), desk = V(side * 0.42f, Stands, -0.46f);
        float up = Smooth(0f, 0.55f, on), down = Smooth(0.5f, 1f, on);
        body.Wrists[i] = Vector3.Lerp(Vector3.Lerp(away, over, up), desk, down) + Vector3.up * (0.07f * Mathf.Sin(down * Mathf.PI));
        Quaternion inwards = Quaternion.Euler(0f, side * -8f, 0f);
        body.Fingers[i] = inwards * Vector3.Slerp(Vector3.up, Flat, down);
        body.Palms[i] = inwards * Vector3.Slerp(Vector3.forward, FlatPalm, down);
        if (!IsHere && Going == 1 && i == 1) Wave();
        if (IsHere && Rings && i == 1) Ring();
    }

    // Goodbye, until his arm is gone too.
    void Wave()
    {
        float much = Between(0.1f, 2f, Since, 0.5f), sways = 16f * Mathf.Sin(Since * 7f);
        Hand(1, V(0.52f, 1.95f + body.Down * 0.6f, -0.62f), Quaternion.Euler(0f, 0f, sways) * Vector3.up, Vector3.forward, much);
    }

    // Over the desk to the bell of the guests.
    void Ring()
    {
        float much = Between(1.3f, 2.5f, Since, 0.4f), dips = Between(RingsAt - 0.12f, RingsAt + 0.12f, Since, 0.1f);
        Hand(1, V(0.62f, 1.33f - 0.035f * dips, -0.12f) + Vector3.up * (0.12f * Mathf.Sin(much * Mathf.PI)), V(0.48f, -0.2f - 0.1f * dips, 0.85f), Vector3.down, much);
    }

    // ---- To wait

    // How his head hangs meanwhile.
    float Wait(float much)
    {
        int slot = Mathf.FloorToInt(Now / Slot);
        float at = Now - slot * Slot, does = much * Between(0.3f, Slot - 0.3f, at, 0.6f), hangs = 24f * (Own(slot) - 0.5f);
        switch (WaitOf(slot))
        {
            case 0:
                // Three times the nails, one after another.
                float taps = at % 1.5f < 0.9f ? 8f * Mathf.Max(0f, Mathf.Sin(at * 14f)) : 0f;
                Hand(0, body.Wrists[0] + V(0f, 0.012f, 0f), Quaternion.Euler(-taps, 0f, 0f) * body.Fingers[0], Quaternion.Euler(-taps, 0f, 0f) * body.Palms[0], does);
                return hangs;
            case 1:
                // His head sinks to his shoulder and snaps to the other one.
                return at < 2.6f ? Mathf.Lerp(0f, 38f, Smooth(0.4f, 2.4f, at)) : Mathf.Lerp(-34f, 0f, Smooth(3.6f, 4.8f, at));
            case 2:
                // A nail along the names in the book.
                float line = Mathf.Repeat(at * 0.8f, 1f), row = Mathf.Floor(at * 0.8f) * 0.02f;
                Hand(1, V(0.52f - 0.2f * Smooth(0f, 0.75f, line) * (1f - Smooth(0.8f, 1f, line)), 1.44f, -0.24f + row) + Vector3.up * (0.12f * Mathf.Sin(does * Mathf.PI)), V(0f, -0.55f, 0.83f), V(0f, -0.83f, -0.55f), does);
                Look(V(0.35f, Top, 0.14f), does);
                return 14f;
            case 3:
                // Wipes his desk, round and round.
                float round = at * 2.6f;
                Hand(0, V(-0.42f + 0.16f * Mathf.Cos(round), Stands, -0.3f + 0.1f * Mathf.Sin(round)), Quaternion.Euler(0f, 6f, 0f) * Flat, FlatPalm, does);
                Look(V(-0.42f, Top, -0.05f), does * (at < 3.2f ? 1f : 1f - Smooth(3.2f, 3.5f, at)));
                return -10f;
            case 4:
                // Rubs his hands, slowly.
                float rubs = 0.045f * Mathf.Sin(at * 3.4f);
                Hand(0, V(-0.105f, 1.42f, -0.3f + rubs), V(0f, 0.3f, 1f), Vector3.right, does);
                Hand(1, V(0.105f, 1.42f, -0.3f - rubs), V(0f, 0.3f, 1f), Vector3.left, does);
                return 18f * Mathf.Sin(at * 0.9f);
            default:
                pats = does;
                pat = 0.03f * Mathf.Abs(Mathf.Sin(at * 5f)) * (at is > 1.4f and < 3.2f ? 1f : 0f);
                return -12f;
        }
    }

    float pats, pat;

    // Over his shoulder, to the board beside the door. He keeps looking at whoever stands there.
    void Point(float much)
    {
        Vector3 way = V(-0.8f, 0.06f, -0.5f).normalized;
        Hand(0, V(-0.95f, 1.85f, -0.95f), way, Vector3.Cross(Vector3.Cross(way, Vector3.down), way), much);
    }

    // ---- A case, and what it is worth

    // Both arms out for it, and with the fingers of both he calls it nearer.
    void Beg(float much)
    {
        if (much <= 0f) return;
        float calls = Paid % Takings == 2 ? 16f * Mathf.Max(0f, Mathf.Sin(Now * 5f)) : 3f * Mathf.Sin(Now * 2f);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            Quaternion turn = Quaternion.Euler(-calls, 0f, 0f);
            Hand(i, V(Lays + side * 0.44f, 1.36f, 0.08f), turn * Vector3.forward, turn * V(-side, 0.9f, 0f), much);
        }
    }

    // The middle of where a case is laid on the desk: beside the book.
    const float Lays = -0.45f;
    // Of the case: half its size as it lies now, half its height as it stands, and its middle.
    Vector3 half, middle, desk;
    float tall;

    float Take(float hangs, float paid)
    {
        if (!HasCase) return Give(SincePaid - BelowAt(Paid) + 0.8f, hangs);
        float knows = LooksUntil(Paid), after = SincePaid - knows, lays = 1f - Smooth(0f, 0.35f, after);
        body.Lean = Mathf.Lerp(body.Lean, 0.8f * (1f - Smooth(Lifts, Swings, after)), paid);
        tall = Case.Size.y / 2f;
        half = Case.Lies ? V(Case.Size.x, Case.Size.z, Case.Size.y) / 2f : Case.Size / 2f;
        Quaternion flat = Case.Lies ? Quaternion.Euler(-90f, 0f, 0f) : Quaternion.identity;
        // First up, and only then over the edge.
        desk = V(Lays, Top + half.y + 0.008f, 0.2f);
        middle = Vector3.Lerp(From, V(From.x, Mathf.Max(From.y, desk.y + 0.06f), Mathf.Max(From.z, 0.6f + half.z)), Smooth(0f, 0.25f, SincePaid));
        middle = Vector3.Lerp(middle, V(desk.x, middle.y, desk.z), Smooth(0.2f, 0.5f, SincePaid));
        middle.y = Mathf.Lerp(middle.y, desk.y, Smooth(0.45f, 0.6f, SincePaid));
        CaseTurn = Quaternion.Slerp(Quaternion.identity, flat, Smooth(0f, 0.28f, SincePaid));
        float looks = Smooth(0.75f, 1.15f, SincePaid) * lays;
        switch (Paid % Takings)
        {
            case 0:
                listens = Smooth(0.75f, 1.25f, SincePaid) * lays;
                hangs = Mathf.Lerp(hangs, 78f, looks);
                break;
            case 1:
                // Twice, and then he waits for what it says.
                float shakes = Between(1.1f, 1.45f, SincePaid, 0.1f) + Between(1.6f, 1.95f, SincePaid, 0.1f), wild = Mathf.Sin(SincePaid * 44f);
                middle += V(0.035f * wild * shakes, 0.28f * looks + 0.02f * shakes * Mathf.Sin(SincePaid * 57f), 0f);
                CaseTurn = Quaternion.Euler(0f, 0f, 4f * wild * shakes) * CaseTurn;
                Look(middle, looks);
                hangs = Mathf.Lerp(hangs, SincePaid > 1.95f ? -30f : 8f, looks);
                break;
            default:
                smells = Smooth(0.75f, 1.25f, SincePaid) * lays;
                Look(middle + V(0f, half.y, 0f), looks);
                hangs = Mathf.Lerp(hangs, 0f, looks);
                break;
        }
        if (listens == 0f && smells == 0f) Carry(after);
        body.Down = -0.55f * Between(Swings, LetsGo + Falls, after, 0.55f);
        return hangs;
    }

    float listens, smells;

    // Both hands at its sides, and then the left one alone at its handle: over the edge of the desk, behind it, and down.
    void Carry(float after)
    {
        float apart = 0.13f * (1f - Smooth(0.5f, 0.75f, SincePaid) * (1f - Smooth(0.3f, 0.5f, after))), there = Smooth(0f, 0.3f, SincePaid), falls = Mathf.Max(0f, after - LetsGo);
        Vector3 fingers = V(0f, -0.28f, 1f).normalized;
        Vector3 spot = Vector3.Lerp(desk, middle, Smooth(0.35f, 0.6f, SincePaid));
        Vector3 Beside(float side) => spot + V(side * (Case.Held + 0.095f + apart), Case.Lies ? 0f : -0.2f * half.y, Case.Lies ? -0.1f : -0.04f) - fingers * 0.15f;
        Vector3 left = Beside(-1f), palm = Vector3.right;
        Hand(1, Beside(1f), fingers, Vector3.left, there * (1f - Smooth(0.45f, 0.95f, after)));
        // Over the book, on the way there and back.
        body.Wrists[1].y += 0.05f * Between(0f, 0.45f, SincePaid, 0.12f) + 0.12f * Between(0.45f, 0.95f, after, 0.25f);
        if (after > 0f)
        {
            float wide = (Case.Lies ? Case.Size.x : Case.Size.z) / 2f, takes = Smooth(0.4f, 0.9f, after);
            // As narrow as it can be beside him.
            CaseTurn = Quaternion.Slerp(CaseTurn, Case.Lies ? Quaternion.identity : Quaternion.Euler(0f, -90f, 0f), Smooth(Lifts + 0.05f, Swings - 0.2f, after));
            middle.x = Mathf.Lerp(middle.x, -0.52f - wide, Smooth(Lifts, Swings - 0.3f, after));
            middle.y = Mathf.Lerp(middle.y, Top + 0.08f + tall, Smooth(Lifts, Swings - 0.35f, after));
            middle.z = Mathf.Lerp(middle.z, -0.87f, Smooth(Lifts + 0.3f, Swings, after));
            middle.y = Mathf.Lerp(middle.y, 0.72f - tall, Smooth(Swings, LetsGo, after));
            // Around its edge to the handle, and there it stays.
            left = Vector3.Lerp(left, middle + CaseTurn * V(0f, tall + 0.06f, -0.1f), takes) + V(-0.25f, 0.2f, 0f) * Mathf.Sin(takes * Mathf.PI) + Vector3.up * (0.012f * Between(0.4f, 1.3f, after, 0.3f));
            fingers = Vector3.Slerp(fingers, CaseTurn * Vector3.forward, takes);
            palm = Vector3.Slerp(palm, CaseTurn * Vector3.down, takes);
            // A tall one comes higher than his shoulder: then his elbow goes up beside his head.
            if (Case.Lies) body.Raised = Smooth(Lifts, Swings - 0.4f, after) * (1f - Smooth(Swings + 0.1f, LetsGo, after));
            // Empty: up behind the desk before it goes over it.
            left.y += 0.62f * Smooth(0f, 0.35f, falls);
            middle.y -= 12f * falls * falls;
        }
        Hand(0, left, fingers, palm, there * (1f - Smooth(0.3f, Falls, falls)));
        CaseAt = middle - CaseTurn * V(0f, tall, 0f);
    }

    float Give(float after, float hangs)
    {
        const float Lays = 2.2f;
        float does = Between(0.8f, 3.15f, after, 0.5f);
        switch (Gift)
        {
            case ChoreGift.Coins:
                // A closed hand over the edge that turns open.
                float turns = Smooth(1.7f, Lays, after) * 180f;
                Hand(1, V(0.14f, 1.32f, 0.08f), Vector3.forward, Quaternion.Euler(0f, 0f, -turns) * Vector3.down, does);
                return -20f;
            case ChoreGift.Door:
                // A key that is not there, in a lock that is not there.
                float key = 150f * Smooth(1.6f, Lays, after);
                Hand(0, V(-0.3f, 1.5f, -0.15f), V(0.1f, 0.05f, 1f), Quaternion.Euler(0f, 0f, -key) * Vector3.right, does);
                return 24f;
            case ChoreGift.Calm:
                hushes = does;
                return 8f;
            default:
                // From below his desk, over it, and off again.
                float under = Between(0.8f, 1.65f, after, 0.35f), over = Between(1.4f, 3.1f, after, 0.45f), lifts = 0.14f * Smooth(Lays, Lays + 0.4f, after);
                Hand(0, V(-0.4f, 1.0f, -0.82f) + Vector3.up * (0.5f * Mathf.Sin(under * Mathf.PI)), V(-0.2f, -0.2f, 0.2f), Vector3.back, under * (1f - over));
                // Off the desk before his fingers go down.
                body.Wrists[0].y += 0.05f * Between(0.8f, 1.15f, after, 0.1f);
                Hand(0, V(-0.55f, 1.5f + lifts + 0.25f * Mathf.Sin(over * Mathf.PI), -0.2f), V(-0.65f, -0.35f, 0.65f), V(-0.2f, -1f, -0.3f), over);
                Look(V(-0.85f, Top, 0f), does);
                return -16f;
        }
    }

    float hushes;

    // ---- Hands at his own face: at places of his head, which stands already. Gives whether there are any.
    bool AtFace()
    {
        bool isAny = false;
        void Hold(int i, Vector3 thing, Vector3 fingers, Vector3 palm, float much, float around = 0f)
        {
            if (much <= 0f) return;
            (fingers, palm) = (Turned(fingers.normalized), Turned(palm));
            palm = Vector3.ProjectOnPlane(palm, fingers).normalized;
            Hand(i, body.InDesk(body.Head.TransformPoint(thing)) - fingers * 0.15f - palm * 0.05f + Vector3.right * (around * Mathf.Sin(much * Mathf.PI)), fingers, palm, much);
            isAny = true;
        }
        Vector3 Turned(Vector3 way) => body.InDesk(body.Head.TransformPoint(way)) - body.InDesk(body.Head.position);

        if (listens > 0f || smells > 0f)
        {
            Vector3 head = body.InDesk(body.Head.position);
            // Under his ear, or along his nose from one end to the other.
            Vector3 ear = V(head.x - 0.1f - half.x, head.y - 0.14f - half.y, head.z - 0.1f + half.z), nose = V(head.x + (0.5f - Smooth(1.2f, LooksUntil(Paid), SincePaid)) * half.x, head.y - 0.15f - half.y, head.z + 0.06f + half.z);
            middle = Vector3.Lerp(middle, listens > 0f ? ear : nose, Mathf.Max(listens, smells));
            Carry(SincePaid - LooksUntil(Paid));
            isAny = true;
        }
        Hold(1, V(0.02f, 0.13f, 0.2f), V(-0.12f, 1f, 0.12f), V(-0.25f, 0f, -1f), hushes);
        // His cap, straight again.
        Hold(1, V(-0.02f, 0.47f + pat, -0.01f), V(-1f, 0.12f, 0.1f), Vector3.down, pats, 0.35f);
        (pats, hushes) = (0f, 0f);
        return isAny;
    }

    // ----

    void Look(Vector3 at, float much) => body.LooksAt = Vector3.Lerp(body.LooksAt, body.InWorld(at), much);

    void Hand(int i, Vector3 wrist, Vector3 fingers, Vector3 palm, float much)
    {
        if (much <= 0f) return;
        body.Wrists[i] = Vector3.Lerp(body.Wrists[i], wrist, much);
        body.Fingers[i] = Vector3.Slerp(body.Fingers[i], fingers.normalized, much).normalized;
        body.Palms[i] = Vector3.ProjectOnPlane(Vector3.Slerp(body.Palms[i], palm.normalized, much), body.Fingers[i]).normalized;
    }
}
