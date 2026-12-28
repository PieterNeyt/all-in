using UnityEngine;

// Whoever sits in her cart: his body in it on every computer, and on his own also his eyes and his way out of it. Also what a friend takes hold of.
public class MaidRider : MonoBehaviour, IUsable
{
    // Seconds that it takes to be put in it, how far he can look round, how far the stick goes before it counts, and between two messages.
    const float Lifted = 0.5f, Aside = 110f, UpAndDown = 50f, Tilted = 0.5f, Often = 0.12f, Leans = 5f;
    const int BarWide = 12;

    readonly Stance was = new Stance(), sits = new Stance(), now = new Stance();
    readonly KnotPull pull = new KnotPull();
    Player player;
    Walker walker;
    Face face;
    Vector3 eyeWas;
    float since, leans, owed, told, untilTell, mine;

    public bool IsIn { get; private set; }
    bool IsMine => player == Crew.Now.Mine;
    int Body => (int)player.Who;

    void Awake()
    {
        player = GetComponent<Player>();
        (walker, face) = (player.GetComponentInChildren<Walker>(true), player.GetComponentInChildren<Face>(true));
    }

    public string Prompt => IsIn && !IsMine && Maid.Now.Has(Body) ? "Pull them out" : "";
    public bool IsHeld => true;
    public void Use(Player friend) => Maid.Now.Pull(Body);
    public void LetGo(Player friend) => Maid.Now.LetGo();

    public void Ride(Transform seat, float floor, float delta)
    {
        if (!IsIn) Begin();
        since += delta;
        leans = Mathf.MoveTowards(leans, IsMine ? pull.At : Maid.Now.State.Leans, Leans * delta);
        float lifted = Mathf.SmoothStep(0f, 1f, since / Lifted);
        MaidBody.Sit(sits, walker, seat, leans);
        now.Mix(was, sits, lifted);
        if (IsMine) Look(seat, floor, lifted);
        if (!player.gameObject.activeSelf) return;
        now.Put(walker);
        now.Ease(walker);
        Seen.Face(walker, face, player.Eye.rotation);
    }

    void Begin()
    {
        (IsIn, since, leans, owed, told, mine) = (true, 0f, 0f, 0f, 0f, 0f);
        was.Read(walker);
        eyeWas = player.Eye.position;
        pull.Stop();
        if (!IsMine) return;
        Trips.Now.Wake();
        player.IsTied = true;
        Mixer.Here.Play("Cloth slides", player.transform.position, 0.8f);
    }

    // The neck stays his own; the cart takes the rest of him along, also when it tips.
    void Look(Transform seat, float floor, float lifted)
    {
        float ahead = Mathf.Atan2(seat.forward.x, seat.forward.z) * Mathf.Rad2Deg, aside = Mathf.Clamp(Mathf.DeltaAngle(ahead, player.transform.eulerAngles.y), -Aside, Aside);
        Vector3 eye = Vector3.Lerp(eyeWas, Freeing.Eye(sits, walker), lifted);
        player.Seated = Mathf.Max(0.1f, eye.y - floor);
        player.EyeAt = eye;
        player.Place(new Vector3(eye.x, floor, eye.z), ahead + aside, Mathf.Clamp(player.State.Up, -UpAndDown, UpAndDown));
        if (Settings.CalmCamera.IsOn) return;
        Quaternion flat = Quaternion.Euler(0f, ahead, 0f), tips = Quaternion.Slerp(Quaternion.identity, seat.rotation * Quaternion.Inverse(flat), 0.6f);
        player.Eye.rotation = tips * Quaternion.AngleAxis(-7f * leans, flat * Vector3.forward) * player.Eye.rotation;
    }

    // Left and right in turn, not fast: whoever cannot hammer on keys gets out as well.
    public void Struggle(float delta)
    {
        if (!player.HasControl) return;
        pull.Step(delta, Keys.Walk.x < -Tilted ? -1 : Keys.Walk.x > Tilted ? 1 : 0);
        float times = pull.Gained / KnotPull.Each;
        owed += times;
        mine = Mathf.Max(mine + times, Maid.Now.State.Rocked);
        if (times > 0f) Mixer.Here.Play("Wood knock", player.transform.position, 0.6f);
        int full = Mathf.Clamp(Mathf.RoundToInt(BarWide * mine / MaidNumbers.Rocks), 0, BarWide);
        player.Tell($"{Prompts.Key(Do.Left)}{Prompts.Key(Do.Right)} Rock the cart left and right  [{new string('|', full)}{new string('.', BarWide - full)}]{(Night.Now.HasLooseFriend(Body) ? "  or call a friend" : "")}");
        untilTell -= delta;
        if (untilTell > 0f || owed == 0f && Mathf.Abs(pull.At - told) < 0.01f) return;
        Maid.Now.Rock(owed, pull.At);
        (owed, told, untilTell) = (0f, pull.At, Often);
    }

    // Lands is null when somebody else has him now, or the night is over.
    public void GetOut(RoomSpot? lands)
    {
        IsIn = false;
        if (!IsMine) return;
        player.EyeAt = null;
        // Whoever has him now has put his eyes where they belong already.
        if (!Hunter.Now.Drags(Body) && !LastBlow.Now.Has(Body) && !Night.Now.IsTied(Body)) player.Seated = 0f;
        // Whoever hangs already is tied for another reason.
        if (!Night.Now.IsTied(Body)) player.IsTied = false;
        if (lands is RoomSpot at) House.Now.Bring(at);
    }
}
