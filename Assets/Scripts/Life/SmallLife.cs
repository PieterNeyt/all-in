using System;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;

// Rats, moths and a spider in the rooms that are seen. Every computer has its own; only that the rats run from him, and from which side, is the same for all, because it follows from where he is.
// After the players, the House and the Hunter.
[DefaultExecutionOrder(44)]
public class SmallLife : MonoBehaviour
{
    const float Film = 4f, Unseen = 8f, NewFor = 1.2f, Slowest = 0.05f, FootFor = 0.33f;
    // Never louder than he is.
    const float SqueakLoud = 0.16f, FeetLoud = 0.13f, GnawLoud = 0.1f;

    public static SmallLife Now { get; private set; }

    // By number of the room; null where there is none.
    public LifePlaces[] Rooms;
    public RatBody[] Bodies;
    public Material Clay;
    public Mesh Moth, Spider, Legs, Thread;

    RatNest[] nests;
    Moths[] moths;
    readonly Spider spider = new Spider();
    float[] unseen;
    readonly RatFright[] people = new RatFright[Crew.Most];
    readonly int[] wasIn = { -1, -1, -1, -1 };
    readonly float[] since = new float[Crew.Most];
    readonly Matrix4x4[] flying = new Matrix4x4[Moths.PerFlame * Moths.MostFlames], one = new Matrix4x4[1];
    int spiderRoom = -1;
    float untilFeet, untilGnaw, untilSqueak;

    public RatNest NestOf(int room) => nests[room];
    public Spider Hanging => spider;

    void Awake()
    {
        Now = this;
        nests = Array.ConvertAll(Rooms, r => r == null ? null : new RatNest(r));
        moths = Array.ConvertAll(Rooms, r => r == null ? null : new Moths(r));
        unseen = new float[Rooms.Length];
        Array.Fill(unseen, Unseen);
        foreach (RatBody body in Bodies) body.LetGo();
    }

    void OnDestroy()
    {
        if (Now == this) Now = null;
    }

    void Start()
    {
        Mixer.Here.Prepare(new[] { "Rat squeaks", "Rat feet", "Rat gnaws" });
        Tune.Text("Night/Small life", () => $"{Array.FindAll(Bodies, b => b.gameObject.activeSelf).Length} rats out, {(nests[House.Now.Here].IsAlarmed ? "fled from him" : "calm")}, spider {(spider.IsThere ? "there" : "away")}", this);
    }

    void LateUpdate()
    {
        Transform view = Crew.Now.View.transform;
        // In a film, and at the end of a trip, the eyes are somewhere else.
        bool isHere = (view.position - Crew.Now.Mine.transform.position).sqrMagnitude < Film * Film;
        float delta = Mathf.Min(Time.deltaTime, Slowest);
        for (int body = 0; body < Crew.Most; body++) Follow(body, delta);
        for (int i = 0; i < Rooms.Length; i++)
        {
            if (Rooms[i] == null) continue;
            if (isHere && House.Now.Rooms[i].IsShown) Live(i, view, delta);
            else Rest(i, delta);
        }
    }

    void Follow(int body, float delta)
    {
        int room = !Crew.Now.IsPlaying(body) ? -1 : body == Crew.Now.Me ? House.Now.Here : Crew.Now.At(body).Room;
        since[body] = room == wasIn[body] ? since[body] + delta : 0f;
        wasIn[body] = room;
    }

    void Rest(int room, float delta)
    {
        if (unseen[room] == 0f)
        {
            nests[room].Clear();
            LetGo(room);
        }
        unseen[room] += delta;
        if (spiderRoom == room) spiderRoom = -1;
    }

    void LetGo(int room)
    {
        foreach (Rat rat in nests[room].Rats) Give(rat);
    }

    static void Give(Rat rat)
    {
        if (rat.Body == null) return;
        rat.Body.LetGo();
        rat.Body = null;
    }

    // Where he is behind, when he is near enough to one of the doors; the middle of the doorway, in this room.
    static Vector3? DoorOfHim(int room, out bool isIn)
    {
        HunterState him = Hunter.Now.State;
        isIn = him.Mood != HunterMood.Away && him.At.Room == room;
        if (him.Mood == HunterMood.Away || isIn) return null;
        // As near as the flames feel him.
        float smells = FeelRules.Reach(Night.Now.Danger);
        for (int port = 0; port < House.Ports(room); port++)
            if (House.Now.Behind(room, port, out int own) == him.At.Room && (House.Now.PortOf(him.At.Room, own).At - him.At.At).sqrMagnitude < smells * smells) return House.Now.PortOf(room, port).At;
        return null;
    }

    void Live(int room, Transform view, float delta)
    {
        Transform inside = House.Now.Rooms[room].transform;
        Vector3 eye = inside.InverseTransformPoint(view.position);
        int count = 0;
        for (int body = 0; body < Crew.Most; body++)
        {
            if (wasIn[body] != room) continue;
            Vector3 speed = Crew.Now.Bodies[body].Speed;
            speed.y = 0f;
            people[count++] = new RatFright { At = inside.InverseTransformPoint(Crew.Now.Bodies[body].transform.position), Speed = speed.magnitude, IsNew = since[body] < NewFor };
        }
        Vector3? door = DoorOfHim(room, out bool isIn);
        RatNest nest = nests[room];
        if (unseen[room] >= Unseen && door == null && !isIn && !nest.IsAlarmed && Random.value < 0.7f) nest.Surprise(eye);
        unseen[room] = 0f;
        nest.Move(delta, people, count, eye, door, isIn);
        bool isQuiet = nest.IsAlarmed || isIn || Dread.Now.IsHushed;
        ShowRats(room, nest, inside, count, delta, isQuiet);

        Vector3? him = isIn ? Hunter.Now.State.At.At : null;
        int flies = moths[room].Fill(inside.localToWorldMatrix, eye, him, delta, flying, 0);
        if (flies > 0) Draw(Moth, room, flying, flies, inside.TransformPoint(House.Now.Rooms[room].Bounds.center), House.Now.Rooms[room].Bounds.size.magnitude);
        if (room == House.Now.Here) Hang(room, inside, eye, inside.InverseTransformDirection(view.forward), delta, isQuiet);
    }

    void ShowRats(int room, RatNest nest, Transform inside, int count, float delta, bool isQuiet)
    {
        (untilFeet, untilGnaw, untilSqueak) = (untilFeet - delta, untilGnaw - delta, untilSqueak - delta);
        for (int i = 0; i < nest.Rats.Length; i++)
        {
            Rat rat = nest.Rats[i];
            if (!rat.IsOut)
            {
                Give(rat);
                continue;
            }
            if (rat.Body == null)
            {
                rat.Body = Free();
                if (rat.Body == null) continue;
                rat.Body.Take(rat, room, 1.1f + 0.07f * ((i * 3 + room) % 5), inside);
            }
            rat.Body.Show(rat, delta, inside, Shoe(rat.At, count));
            if (isQuiet) continue;
            if (rat.IsScared && rat.Speed > 1.5f && untilFeet <= 0f) Sound("Rat feet", rat, inside, FeetLoud, out untilFeet, 0.4f);
            else if (rat.Does == RatDoes.Gnaws && untilGnaw <= 0f) Sound("Rat gnaws", rat, inside, GnawLoud, out untilGnaw, Random.Range(1.2f, 2.6f));
            if (nest.HasSqueak && untilSqueak <= 0f) Sound("Rat squeaks", rat, inside, SqueakLoud, out untilSqueak, Random.Range(4f, 9f));
        }
    }

    static void Sound(string name, Rat rat, Transform inside, float loudness, out float until, float wait)
    {
        AudioSource source = Mixer.Here.Play(name, inside.TransformPoint(rat.At), loudness * Random.Range(0.8f, 1f));
        (source.pitch, source.minDistance) = (Random.Range(0.92f, 1.1f), 1.5f);
        until = wait;
    }

    RatBody Free()
    {
        foreach (RatBody body in Bodies) if (!body.gameObject.activeSelf) return body;
        return null;
    }

    // The toes of whoever it runs into.
    Vector3? Shoe(Vector3 at, int count)
    {
        for (int i = 0; i < count; i++) if ((people[i].At - at).sqrMagnitude < FootFor * FootFor) return people[i].At;
        return null;
    }

    void Hang(int room, Transform inside, Vector3 eye, Vector3 ahead, float delta, bool isQuiet)
    {
        if (spiderRoom != room) spider.Clear();
        spiderRoom = room;
        if (isQuiet && !spider.IsThere) return;
        spider.Move(Rooms[room], eye, ahead, delta);
        if (!spider.IsThere) return;
        spider.Fill(inside.localToWorldMatrix, out Matrix4x4 body, out Matrix4x4 legs, out Matrix4x4 thread);
        DrawOne(Spider, room, body);
        DrawOne(Legs, room, legs);
        DrawOne(Thread, room, thread);
    }

    void DrawOne(Mesh mesh, int room, Matrix4x4 place)
    {
        one[0] = place;
        Draw(mesh, room, one, 1, place.GetColumn(3), 12f);
    }

    void Draw(Mesh mesh, int room, Matrix4x4[] places, int count, Vector3 middle, float wide) =>
        Graphics.RenderMeshInstanced(new RenderParams(Clay) { rendererShaderUserValue = (uint)(room + 1), worldBounds = new Bounds(middle, Vector3.one * wide), shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true }, mesh, 0, places, count);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
