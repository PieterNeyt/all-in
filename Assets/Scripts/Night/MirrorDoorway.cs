using UnityEngine;

// Puts the mirror door over the doorway from the last room of the road to the mirrored bedroom, and opens it once. The way back goes through an ordinary doorway: by then it is torn out.
// After House, which places the room, and after LastDayMood.
[DefaultExecutionOrder(49)]
public class MirrorDoorway : MonoBehaviour
{
    // Its back is against the stone arch, that far into the room.
    const float Arch = 0.668f;
    // In metres: how near it lives, how near the gas is drawn. Of the opening: when there is room to walk through.
    const float Lives = 14f, Smokes = 9f, Passes = 0.7f;
    const float BreathLoud = 0.7f;
    const int Gas = 26;

    static MirrorDoorway now;

    public MirrorDoor Door;
    // Between the leaves of flesh, until it is open.
    public Collider Shut;
    public MirrorHandle Handle;
    // Left and right, where a cell comes.
    public Collider[] Beside;
    public MirrorSelf Self;

    Renderer[] parts, leaves;
    Puffs gas;
    int room = NightRing.Stone, port;
    float opening;
    bool hasStared, hasTorn;

    bool IsOnRoad => room != NightRing.Stone;

    // It first looks at everybody, and then the door behind it may move.
    public static bool Holds(int room, int port) => now != null && now.IsOnRoad && room == now.room && port == now.port && now.opening < MirrorDoor.Tears;

    void Awake()
    {
        now = this;
        parts = Door.GetComponentsInChildren<Renderer>(true);
        gas = new Puffs(Gas, new Color(0.012f, 0.008f, 0.014f), 1f);
        Door.gameObject.SetActive(false);
    }

    void Start() => Mixer.Here.Prepare(new[] { "Mirror door breath", "Mirror door stares", "Mirror door tears" });

    void OnDestroy()
    {
        if (now == this) now = null;
        gas.Gone();
    }

    void LateUpdate()
    {
        LastDay day = LastDay.Now;
        bool isThere = day.IsUnderway && !day.IsWayBack && day.Road.Count > 1;
        if (isThere != IsOnRoad)
        {
            if (isThere) Hang(day.Road.Count - 2);
            else TakeOff();
        }
        if (!IsOnRoad) return;
        foreach (Renderer leaf in leaves) if (leaf != null) leaf.forceRenderingOff = true;
        bool isShown = House.Now.Rooms[room].IsShown;
        foreach (Renderer part in parts) part.forceRenderingOff = !isShown;
        Opens(day);
        Vector3 to = Crew.Now.View.transform.position - Door.transform.position;
        bool isNear = isShown && to.sqrMagnitude < Lives * Lives;
        if (isNear) Door.Show(Time.time, Time.deltaTime, Nearest(), opening);
        bool isHere = isNear && House.Now.Here == room;
        Self.Show(isHere, opening);
        Door.Behind.gameObject.SetActive(isHere);
        if (isHere && opening == 0f) Mixer.Here.Keep("Mirror door breath", Door.transform, BreathLoud);
        if (isHere && to.sqrMagnitude < Smokes * Smokes) gas.Draw(Crew.Now.View, room, Puff);
    }

    void Hang(int place)
    {
        (room, port) = (LastDay.Now.Road[place], LastDay.Now.PortTo(place));
        (opening, hasStared, hasTorn) = (0f, false, false);
        RoomSpot at = House.Now.PortOf(room, port);
        Quaternion inwards = Quaternion.Euler(0f, at.Turn + 180f, 0f);
        Door.transform.SetParent(House.Now.Rooms[room].transform, false);
        Door.transform.SetLocalPositionAndRotation(at.At + inwards * Vector3.forward * Arch, inwards);
        Door.gameObject.SetActive(true);
        Physics.SyncTransforms();
        for (int i = 0; i < 2; i++) Beside[i].enabled = false;
        for (int i = 0; i < 2; i++)
        {
            bool isFree = !Physics.CheckBox(Beside[i].transform.TransformPoint(0f, 1.4f, 0.12f), new Vector3(0.28f, 0.85f, 0.06f), Door.transform.rotation, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Door.Has(i, isFree);
            Beside[i].enabled = isFree;
        }
        Shut.enabled = true;
        House.Mark(Door, room);
        Door behind = System.Array.Find(House.Now.Doors, d => d.Room == room && d.Port == port).Door;
        Handle.Behind = behind;
        leaves = behind.GetComponentsInChildren<Renderer>(true);
    }

    void TakeOff()
    {
        foreach (Renderer leaf in leaves) if (leaf != null) leaf.forceRenderingOff = !House.Now.Rooms[room].IsShown;
        Self.Show(false, 0f);
        Door.gameObject.SetActive(false);
        room = NightRing.Stone;
    }

    // Once begun it goes on, also when somebody pulls the door shut behind it.
    void Opens(LastDay day)
    {
        if (!day.Is(EndStage.Road)) opening = MirrorDoor.Opening;
        else if (opening > 0f || House.Now.Line.IsOpen(room, port)) opening = Mathf.Min(opening + Time.deltaTime, MirrorDoor.Opening);
        Handle.IsOpening = opening > 0f;
        Shut.enabled = opening < MirrorDoor.Opening * Passes;
        if (opening >= MirrorDoor.Opening || House.Now.Here != room) return;
        if (opening > 0f && !hasStared)
        {
            hasStared = true;
            Mixer.Here.Hold(MirrorDoor.Tears + 1f);
            Mixer.Here.Play("Mirror door stares", Door.transform.position + Vector3.up * 1.5f, 0.8f);
        }
        if (opening >= MirrorDoor.Tears && !hasTorn)
        {
            hasTorn = true;
            Mixer.Here.Play("Mirror door tears", Door.transform.position + Vector3.up * 1.5f, 1f);
        }
    }

    Vector3 Nearest()
    {
        Vector3 from = Door.transform.position, best = Crew.Now.View.transform.position;
        float least = House.Now.Here == room ? (best - from).sqrMagnitude : float.PositiveInfinity;
        foreach (int body in Crew.Now.Playing)
        {
            if (body == Crew.Now.Me || Crew.Now.IsGone(body) || Crew.Now.At(body).Room != room) continue;
            Vector3 eye = House.Now.World(Crew.Now.At(body)) + Vector3.up * 1.6f;
            if ((eye - from).sqrMagnitude < least) (best, least) = (eye, (eye - from).sqrMagnitude);
        }
        return best;
    }

    static float Own(int i, float what) => FilmTrack.Own(i, what);

    // Out from under it, over the floor, and as a wave when it tears.
    (Vector3 at, float size, float strength) Puff(int i)
    {
        float lasts = 6f + 4f * Own(i, 1f), t = Mathf.Repeat(Time.time / lasts + Own(i, 2f), 1f), wave = Mathf.SmoothStep(0f, 1f, (opening - MirrorDoor.Tears) / 1.5f) * (1f - Mathf.SmoothStep(0f, 1f, (opening - 5f) / 2f));
        Vector3 at = new Vector3((Own(i, 3f) - 0.5f) * (1.5f + 1.6f * t), 0.1f + (0.12f + 0.5f * wave) * t, -0.05f + (1.5f + 1.7f * wave) * t);
        return (Door.transform.TransformPoint(at), 0.45f + 0.75f * t, Mathf.Sin(t * Mathf.PI) * (0.42f + 0.4f * wave));
    }
}
