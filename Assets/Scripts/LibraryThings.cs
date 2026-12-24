using System;
using UnityEngine;

[Serializable]
public class LibraryThingsState
{
    // The books that are out of the shelves, one bit each, and the night they fell in.
    public int Fallen, Night;
    public bool IsOpen;
    // How far the ladder has rolled from where it stood.
    public float Ladder;
}

[Serializable]
public struct LibraryTouch
{
    public int Which;
}

// What there is to touch at the shelves of the library, for both the same: a few books that fall out once a night, a ladder that rolls, and a case with something behind it.
public class LibraryThings : Post<LibraryThingsState, LibraryTouch>, IHandled
{
    public const int CaseHandle = 0, LadderHandle = 1, FirstBook = 10;
    const float CaseTurn = 72f, CaseTime = 2.2f, FallTime = 0.75f, Slides = 0.3f, SlidesOut = 0.2f, LandsOut = 0.55f, Thick = 0.035f;
    // How far it can be heard, in metres.
    const float Loud = 6f;
    const float Roll = 0.9f, RollSpeed = 1.1f, LeastLadder = -3.8f, MostLadder = 1.4f;

    public Transform Case, Ladder;
    public Collider CaseSolid, LadderSolid;
    // They look into the room. Beside each: how high its floor is.
    public Transform[] Books;
    public float[] Floors;

    Quaternion caseRest;
    Vector3 ladderRest;
    Vector3[] rests;
    Quaternion[] turns;
    float[] fallen;
    float opened, rolled;
    bool isCaseLoose, isLadderLoose;

    protected override string Line => "library";

    void Awake()
    {
        CaseSolid.transform.SetParent(Case, true);
        LadderSolid.transform.SetParent(Ladder, true);
        (caseRest, ladderRest) = (Case.localRotation, Ladder.localPosition);
        rests = Array.ConvertAll(Books, b => b.localPosition);
        turns = Array.ConvertAll(Books, b => b.localRotation);
        fallen = new float[Books.Length];
    }

    bool IsOut(int book) => (State.Fallen & 1 << book) != 0;

    public string PromptOf(int handle)
    {
        if (handle == CaseHandle) return State.IsOpen ? "" : "Pull the shelf open";
        if (handle == LadderHandle) return "Push the ladder";
        return IsOut(handle - FirstBook) ? "" : "Pull out the book";
    }

    public bool IsHeldAt(int handle) => false;

    public void LetGo(int handle) { }

    // As with Post.Me: the old castle has no Crew.
    static Player[] Bodies => Crew.Now != null ? Crew.Now.Bodies : Stage.Bodies;

    public void Use(int handle)
    {
        if (PromptOf(handle) == "") return;
        Ask(new LibraryTouch { Which = handle });
        Transform moved = handle == CaseHandle ? Case : handle == LadderHandle ? Ladder : Books[handle - FirstBook];
        if (Hunter.Now != null) Hunter.Now.Noise(House.Now.SpotOf(moved.position), Loud);
    }

    protected override void Judge(LibraryTouch ask, int body)
    {
        if (ask.Which == CaseHandle) State.IsOpen = true;
        // The body of a guest does not stand here when the library does not.
        else if (ask.Which == LadderHandle) Push(Crew.Now != null ? House.Now.World(Crew.Now.At(body)) : Bodies[body].transform.position);
        else State.Fallen |= 1 << ask.Which - FirstBook;
        Changed();
    }

    // Away from whoever pushes, and at the end of the rail back again.
    void Push(Vector3 who)
    {
        float way = Ladder.InverseTransformPoint(who).x > 0f ? -Roll : Roll;
        if (State.Ladder + way < LeastLadder || State.Ladder + way > MostLadder) way = -way;
        State.Ladder += way;
    }

    // Whoever comes in later finds it as it is.
    protected override void Heard(LibraryThingsState before)
    {
        if (before != null) return;
        for (int i = 0; i < fallen.Length; i++) if (IsOut(i)) (fallen[i], Books[i].localPosition, Books[i].localRotation) = (1f, Falls(i, 1f), Turns(i, 1f));
        (opened, rolled) = (State.IsOpen ? 1f : 0f, State.Ladder);
        Pose();
    }

    protected override void Update()
    {
        base.Update();
        if (Decides && Night.Now != null && State.Night != Night.Now.State.Number)
        {
            (State.Night, State.Fallen, State.IsOpen, State.Ladder) = (Night.Now.State.Number, 0, false, 0f);
            Changed();
        }
        float delta = Time.deltaTime, wasOpened = opened, wasRolled = rolled;
        opened = Mathf.MoveTowards(opened, State.IsOpen ? 1f : 0f, delta / CaseTime);
        rolled = Mathf.MoveTowards(rolled, State.Ladder, delta * RollSpeed);
        if (wasOpened == 0f && opened > 0f) Mixer.Here.Play("Sideboard pushed", Case.position);
        if (rolled != wasRolled && !isLadderLoose) Mixer.Here.Play("Rack wheel", Ladder.position, 0.6f);
        if (opened != wasOpened || rolled != wasRolled) Pose();
        LetThrough(CaseSolid, ref isCaseLoose, opened != wasOpened);
        LetThrough(LadderSolid, ref isLadderLoose, rolled != wasRolled);
        for (int i = 0; i < Books.Length; i++)
        {
            if (IsOut(i) && fallen[i] < 1f) Fall(i, delta);
            // Somebody put it back.
            else if (!IsOut(i) && fallen[i] > 0f) (fallen[i], Books[i].localPosition, Books[i].localRotation) = (0f, rests[i], turns[i]);
        }
    }

    void Pose()
    {
        Case.localRotation = caseRest * Quaternion.Euler(0f, CaseTurn * Mathf.SmoothStep(0f, 1f, opened), 0f);
        Ladder.localPosition = ladderRest + Ladder.localRotation * Vector3.right * rolled;
    }

    // As with a door: what moves would catch people.
    static void LetThrough(Collider solid, ref bool isLoose, bool isMoving)
    {
        if (isLoose == isMoving) return;
        isLoose = isMoving;
        foreach (Player body in Bodies)
            if (body.TryGetComponent(out CharacterController person) && person.enabled) Physics.IgnoreCollision(solid, person, isMoving);
    }

    void Fall(int book, float delta)
    {
        fallen[book] = Mathf.Min(1f, fallen[book] + delta / FallTime);
        (Books[book].localPosition, Books[book].localRotation) = (Falls(book, fallen[book]), Turns(book, fallen[book]));
        if (fallen[book] == 1f) Mixer.Here.Play("Door shuts", Books[book].position, 0.6f).pitch = 1.5f;
    }

    // First out of the shelf, then down, and it stays where it lies.
    Vector3 Falls(int book, float t)
    {
        Vector3 rest = rests[book], ahead = turns[book] * Vector3.forward;
        float drop = Mathf.InverseLerp(Slides, 1f, t);
        rest += ahead * (t < Slides ? SlidesOut * t / Slides : Mathf.Lerp(SlidesOut, LandsOut, drop));
        rest.y = Mathf.Lerp(rest.y, Floors[book] + Thick, drop * drop);
        return rest;
    }

    Quaternion Turns(int book, float t) => turns[book] * Quaternion.Slerp(Quaternion.identity, Quaternion.Euler(0f, 35f - book * 25f, 90f), Mathf.InverseLerp(Slides, 1f, t));
}
