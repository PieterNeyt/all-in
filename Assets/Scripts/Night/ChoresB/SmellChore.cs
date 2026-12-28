using System;
using System.Linq;
using UnityEngine;

[Serializable]
public class SmellState : HeldState
{
    // Who has a bottle, which one, and how often somebody put his nose in it.
    public int Body = -1, Bottle, Sniffs;
    // Which bottle stands in every hole, or -1.
    public int[] Holes = new int[0];
    // How often one stood in the wrong hole, and in which the last time.
    public int Wrongs, WrongHole;
}

// The drug room, together: one smells a bottle and says what he sees, the other looks on the card where that one belongs. Alone the card hangs beside the bottles. In the last bottle is a friend.
[DefaultExecutionOrder(27)]
public class SmellChore : HeldChore<SmellState>
{
    // The handles are the bottles, and then the holes with their signs.
    public const int Bottles = 4, Signs = 5;
    // What the bottles show: the last one is the friend.
    const int Friend = 4;
    static readonly string[] Seen = { "Dancing bones", "Flying crow", "Spinning head", "Jumping chair", "Dead friend" };
    const float WrongHeard = 14f, Shows = 7f, Comes = 0.8f, Sniffing = 1.1f, Cloud = 2.2f;
    // From the eyes to what he sees, and to the bottle in his hand.
    const float Ahead = 1.7f, FriendAhead = 2f;
    static readonly Vector3 Carried = new Vector3(0.17f, -0.36f, 0.42f), AtNose = new Vector3(0.02f, -0.24f, 0.2f);
    // Of a card: what is written on it.
    const float Wide = 0.235f, Top = 0.15f, Row = 0.058f, Size = 0.0033f, SignHalf = 0.017f;

    // Where the bottles stand on the table and in the rack, and the bottles themselves.
    public Transform[] Places, Holes, Glasses;
    // What he sees: four things, and the four friends dead.
    public Transform[] Visions, Friends;
    // On the lectern and beside the bottles.
    public MeshFilter[] Cards;
    public GameObject NearCard;
    public ChoreDizzy Dizzy;
    public Material Mist;

    // What the bottles show in their order, and the sign of everything that can be seen.
    int[] shows, signs;
    int? dealtFor;
    int sniffs = -1, wrongs = -1, placed = -1;
    float sinceSniff = 100f, sinceWrong = 100f, sinceSmelled = 100f;
    ChoreMist cloud;
    Mesh written;

    protected override int Handles => 0;
    protected override Vector3 Stand(int handle) => InRoom(handle < Bottles ? Places[handle] : Holes[handle - Bottles]);

    void Awake() => cloud = new ChoreMist(Mist, 14);

    protected override void OnDestroy()
    {
        base.OnDestroy();
        cloud?.Gone();
        Destroy(written);
    }

    int Placed => State.Holes.Count(b => b >= 0);
    // What is in the bottle that somebody has now, or has to take next.
    int Vision => shows[Mathf.Min(Placed, Bottles - 1)];
    // For a trial.
    public int RightHole => signs[Vision];
    bool IsIn(int bottle) => Array.IndexOf(State.Holes, bottle) >= 0;

    // The same on every computer, another one every night.
    void Order()
    {
        if (dealtFor == Cast) return;
        dealtFor = Cast;
        System.Random chance = Dice();
        shows = Enumerable.Range(0, Friend).OrderBy(_ => chance.Next()).Take(Bottles - 1).Append(Friend).ToArray();
        signs = Enumerable.Range(0, Signs).OrderBy(_ => chance.Next()).ToArray();
        Write(Enumerable.Range(0, Signs).OrderBy(_ => chance.Next()).ToArray());
    }

    void Write(int[] rows)
    {
        var ink = new Ink(77);
        for (int i = 0; i < rows.Length; i++)
        {
            float y = Top - i * Row;
            ink.Write(Pen.Neat, Seen[rows[i]], new Vector2(-Wide / 2f, y), Size, Wide);
            var middle = new Vector2(Wide / 2f - SignHalf, y - Ink.TallMiddle * Size);
            foreach (Vector2[] stroke in BrewSigns.All[signs[rows[i]]])
                for (int k = 1; k < stroke.Length; k++) ink.Line(Pen.Host, middle + stroke[k - 1] * SignHalf, middle + stroke[k] * SignHalf, 0.0028f, 0.0005f);
        }
        written = ink.ToMesh(written);
        foreach (MeshFilter card in Cards) card.sharedMesh = written;
    }

    // ---- Where it is decided

    protected override void Begin(float much)
    {
        Order();
        State.Holes = Enumerable.Repeat(-1, Signs).ToArray();
        for (int i = 0; i < Mathf.RoundToInt(much * Bottles); i++) State.Holes[signs[shows[i]]] = i;
    }

    protected override void Did(HeldAsk ask, int body)
    {
        if (ask.Which < 0 || ask.Which >= Bottles + Signs || !CanWork(body, Stand(ask.Which), Reach)) return;
        if (ask.Which < Bottles)
        {
            if (State.Body >= 0 && State.Body != body || State.Body < 0 && IsIn(ask.Which)) return;
            if (State.Body < 0) (State.Body, State.Bottle) = (body, ask.Which);
            State.Sniffs++;
            return;
        }
        int hole = ask.Which - Bottles;
        if (State.Body != body || State.Holes[hole] >= 0) return;
        State.Body = -1;
        if (hole == RightHole)
        {
            State.Holes[hole] = State.Bottle;
            State.Much = Placed / (float)Bottles;
            return;
        }
        (State.Wrongs, State.WrongHole) = (State.Wrongs + 1, hole);
        Blunder(Stand(ask.Which), WrongHeard);
    }

    // Whoever is caught or walks out leaves it on the table.
    protected override void Go(float delta)
    {
        if (State.Body < 0 || CanWork(State.Body, Vector3.zero, float.PositiveInfinity)) return;
        State.Body = -1;
        Changed();
    }

    // ---- The hands of whoever plays here

    public override bool IsHeldAt(int handle) => false;
    public override void LetGo(int handle) { }

    public override string PromptOf(int handle)
    {
        if (!IsOpen || handle < Bottles && State.Body != Me && IsIn(handle)) return "";
        if (handle < Bottles) return State.Body < 0 ? Free("Smell the bottle") : State.Body == Me ? "Smell it again" : Prompts.No($"{NameOf(State.Body)} has a bottle");
        return State.Holes[handle - Bottles] >= 0 ? "" : State.Body == Me ? "Put it at this sign" : Prompts.No("First a bottle");
    }

    public override HandMove MoveOf(int handle) => handle < Bottles && State.Body != Me ? HandMove.Up : HandMove.None;

    public override void Use(int handle)
    {
        if (PromptOf(handle) is string prompt && (prompt == "" || Prompts.IsRefusal(prompt))) return;
        Say(HeldWish.Step, handle);
    }

    protected override void Handle(float delta)
    {
        if (State.Body == Me && sinceSmelled > Sniffing && sinceSmelled < Shows && Chores.Now.NeedsTwo(Chore.Task)) Tell("Say what you see", 0.3f);
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        if (State.IsOn) Order();
        (sinceSniff, sinceWrong, sinceSmelled) = (sinceSniff + delta, sinceWrong + delta, sinceSmelled + delta);
        if (sniffs >= 0 && State.Sniffs > sniffs)
        {
            sinceSniff = 0f;
            if (State.Body == Me) sinceSmelled = 0f;
            if (IsHeard && Crew.Now.IsPlaying(State.Body)) Sound("Bottle sniffed", Crew.Now.Bodies[State.Body].Eye.position, 0.7f);
        }
        sniffs = Counted(State.Sniffs);
        if (wrongs >= 0 && State.Wrongs > wrongs)
        {
            sinceWrong = 0f;
            Sound("Rack burps", Holes[State.WrongHole].position, 1f);
        }
        wrongs = Counted(State.Wrongs);
        int now = State.IsOn ? Placed : 0;
        if (placed >= 0 && now > placed) Sound("Bottle corked", Holes[0].position, 0.8f);
        placed = Counted(now);
        for (int i = 0; i < Bottles; i++)
        {
            Set(Glasses[i], State.IsOn);
            if (!State.IsOn || State.Body >= 0 && State.Bottle == i) continue;
            int hole = Array.IndexOf(State.Holes, i);
            Transform place = hole < 0 ? Places[i] : Holes[hole];
            Glasses[i].SetPositionAndRotation(Vector3.Lerp(Glasses[i].position, place.position, 1f - Mathf.Exp(-14f * delta)), place.rotation);
        }
        foreach (MeshFilter card in Cards) Set(card, IsOpen);
        bool isNear = IsOpen && !Chores.Now.NeedsTwo(Chore.Task);
        if (NearCard.activeSelf != isNear) NearCard.SetActive(isNear);
        Dream(delta);
        if (IsOpen && State.Body >= 0) Light.Show(0.4f, new Color(0.8f, 1f, 0.62f));
        if (sinceWrong < Cloud && Room.IsShown) cloud.Show(Chore.Room, Holes[State.WrongHole].position + Vector3.up * 0.15f, Vector3.up * 0.9f, 0.9f, Mathf.Sin(sinceWrong / Cloud * Mathf.PI), new Color(0.24f, 0.42f, 0.1f));
    }

    // Only for whoever smelled it.
    void Dream(float delta)
    {
        bool isMine = IsOpen && State.Body == Me && sinceSmelled > Comes && sinceSmelled < Shows;
        int vision = isMine ? Vision : -1, friend = OtherBody();
        if (IsOpen && State.Body == Me && sinceSmelled < Shows) Dizzy.Show(0.75f);
        Transform eye = Crew.Now.View.transform;
        Vector3 ahead = Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized;
        for (int i = 0; i < Visions.Length; i++)
        {
            bool comes = i == vision && !Visions[i].gameObject.activeSelf;
            Set(Visions[i], i == vision);
            if (i != vision) continue;
            (Vector3 off, Quaternion turn) = Moves(i, sinceSmelled);
            Quaternion facing = Quaternion.LookRotation(-ahead);
            Vector3 at = eye.position + ahead * Ahead + facing * off;
            // It swims along behind his eyes.
            Visions[i].SetPositionAndRotation(comes ? at : Vector3.Lerp(Visions[i].position, at, 1f - Mathf.Exp(-6f * delta)), facing * turn);
        }
        for (int i = 0; i < Friends.Length; i++)
        {
            bool isThere = vision == Friend && i == friend;
            if (isThere && !Friends[i].gameObject.activeSelf)
            {
                Vector3 feet = Crew.Now.Mine.transform.position + ahead * FriendAhead;
                Friends[i].SetPositionAndRotation(new Vector3(feet.x, Room.transform.position.y + 0.01f, feet.z), Quaternion.LookRotation(Quaternion.Euler(0f, 70f, 0f) * ahead));
                Sound("Whisper beside", eye.position - eye.forward * 0.6f, 0.8f);
            }
            Set(Friends[i], isThere);
        }
    }

    // Whoever plays along; alone it is one who is not even here.
    int OtherBody()
    {
        foreach (int body in Crew.Now.Playing) if (body != Me) return body;
        return (Me + 1) % Crew.Most;
    }

    static (Vector3 off, Quaternion turn) Moves(int vision, float t) => vision switch
    {
        0 => (new Vector3(0.12f * Mathf.Sin(t * 3.5f), 0.12f * Mathf.Abs(Mathf.Sin(t * 7f)), 0f), Quaternion.Euler(0f, 40f * Mathf.Sin(t * 3.5f), 14f * Mathf.Sin(t * 7f))),
        1 => (new Vector3(0.5f * Mathf.Cos(t * 3f), 0.28f * Mathf.Sin(t * 3f), 0f), Quaternion.Euler(0f, 90f, t * 3f * Mathf.Rad2Deg)),
        2 => (new Vector3(0f, 0.05f * Mathf.Sin(t * 2f), 0f), Quaternion.Euler(0f, t * 140f, 180f)),
        _ => (new Vector3(0.5f * Mathf.Sin(t * 1.4f), 0.26f * Mathf.Abs(Mathf.Sin(t * 5f)), 0f), Quaternion.Euler(16f * Mathf.Sin(t * 10f), 50f * Mathf.Sin(t * 1.4f), 0f)),
    };

    // In his right hand, and under his nose first. After everybody has moved.
    void LateUpdate()
    {
        if (!IsOpen || State.Body < 0 || !IsHeard || !Crew.Now.IsPlaying(State.Body) || Crew.Now.IsGone(State.Body)) return;
        Player who = Crew.Now.Bodies[State.Body];
        float nose = Mathf.SmoothStep(0f, 1f, Mathf.Min(sinceSniff / 0.25f, (Sniffing - sinceSniff) / 0.25f));
        Quaternion heading = Quaternion.Euler(0f, who.transform.eulerAngles.y, 0f);
        Transform glass = Glasses[State.Bottle];
        glass.SetPositionAndRotation(who.Eye.position + heading * Vector3.Lerp(Carried, AtNose, nose), heading * Quaternion.Euler(-18f * nose, 0f, 0f));
        ChoreHands.Now.Put(State.Body, 1, glass, new Vector3(0f, 0.06f, 0f), Around(Vector3.up, new Vector3(-0.6f, 0f, 0.8f)), true);
    }
}
