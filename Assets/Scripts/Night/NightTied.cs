using UnityEngine;

// Whoever was caught hangs upside down on a hook or tied to a cross in some room: looks around, calls and squirms, until he gets himself loose or a friend does, see Knots. The others find him by ear. On every computer from Night.Now.State alone; each computer only moves its own body.
// After Crew has placed the others, before the bodies follow.
[DefaultExecutionOrder(-25)]
public class NightTied : MonoBehaviour
{
    // How far the neck goes, in degrees. And in metres: this close to the hook he is lifted from where he lies, without a blink.
    const float Aside = 60f, Up = 40f, Down = 45f, Near = 3f;
    // For the ears of friends, the demon hears none of this. How many times as far his voice goes, how near a groan is as loud as it gets, how it dies out through other rooms, and what a shut door leaves of it.
    public const float VoiceCarries = 3f;
    const float Groans = 4f, Halves = 9f, DoorLeaves = 0.6f, Listens = 0.3f;
    // Of his voice: what a door leaves besides how dull it gets, and how dull it can get, as in Ways. Words stay words.
    const float DoorLeavesVoice = 0.75f, DoorDulls = 0.4f, Dullest = 0.8f;

    // How a friend who hangs in another room is heard: out of the doorway in this room that leads to him.
    public readonly struct Call
    {
        public readonly Vector3 From;
        public readonly float Left;
        readonly float length, behind;

        public Call(Vector3 from, float length, int shut) => (From, this.length, Left, behind) = (from, length, Mathf.Pow(DoorLeavesVoice, shut), Mathf.Min(shut * DoorDulls, Dullest));

        public Ways.Way To(Vector3 ear) => new Ways.Way { From = From, Length = (From - ear).magnitude + length, Behind = behind };
    }

    public static NightTied Now { get; private set; }

    // In all rooms; NightState.Hook says who hangs where. Every one is a child of its room, and that can stand somewhere else at any moment.
    public Hook[] Hooks;
    // In the bedroom, by number of the body: where the head lies in the morning, looking at the feet; and beside the bed, where somebody is after the night.
    public Transform[] Heads, Beside;
    // By number of the body: what he is tied with, that a friend can take hold of. Goes along to his hook.
    public TiedRope[] Ropes;

    // How far the chain of whoever plays here is turned, see TiedMan.
    [System.NonSerialized] public float Turned;
    // Where he looks from there: x to his right and y up, as he sees it himself.
    public Vector2 Look { get; private set; }
    // The view of whoever plays here, just before he was lifted.
    public Pose Saw { get; private set; }

    readonly Hook[] on = new Hook[Crew.Most];
    readonly Stance[] was = { new Stance(), new Stance(), new Stance(), new Stance() };
    readonly Walker[] walkers = new Walker[Crew.Most];
    float faces, untilListen;
    int listenedIn = -1;
    // In seconds, how long each hangs there.
    readonly float[] hung = new float[Crew.Most];
    // Of whoever hangs in another room: the doorway that leads to him, how many metres are behind it and through how many shut doors. No metres: no way.
    readonly (Vector3 from, float length, int shut)[] ways = new (Vector3, float, int)[Crew.Most];

    static Player Mine => Crew.Now.Mine;

    void Awake() => Now = this;

    void Start()
    {
        for (int i = 0; i < Crew.Most; i++) walkers[i] = Crew.Now.Bodies[i].GetComponentInChildren<Walker>(true);
        Mixer.Here.Prepare(new[] { "Hung groans", "Rope creaks" });
    }

    void OnDestroy()
    {
        if (Now == this) Now = null;
    }

    // ---- For everybody

    // Can still be helped: not while he is killed there.
    public static bool IsHung(int body) => Night.Now.IsTied(body) && !LastBlow.Now.Has(body);
    // Where he is shown, until the last blow is over. Null when he does not hang.
    public Hook Shown(int body) => on[body];
    public Hook HookOf(int body) => Hooks[Night.Now.State.Hook[body]];
    // On the floor below him.
    public RoomSpot SpotOf(int body)
    {
        Hook hook = HookOf(body);
        Transform room = House.Now.Rooms[hook.Room].transform;
        return new RoomSpot(hook.Room, room.InverseTransformPoint(hook.transform.position), Mathf.DeltaAngle(room.eulerAngles.y, hook.transform.eulerAngles.y));
    }

    public float Hung(int body) => hung[body];
    // How he held himself just before he was lifted.
    public Stance Was(int body) => was[body];

    // ---- Every frame

    void Update()
    {
        if (on[Crew.Now.Me] == null) Saw = new Pose(Mine.Eye.position, Mine.Eye.rotation);
        for (int i = 0; i < Crew.Most; i++)
        {
            if (on[i] == null && Crew.Now.Bodies[i].gameObject.activeSelf) was[i].Read(walkers[i]);
            // Only on a hook he is killed as he hangs; from a cross he is taken first.
            Hook hook = Night.Now.IsTied(i) || on[i] != null && LastBlow.Now.Has(i) ? HookOf(i) : null;
            if (hook != null && hook.IsCross && LastBlow.Now.Has(i)) hook = null;
            if (hook == on[i]) continue;
            on[i] = hook;
            if (hook != null) Hang(i, hook);
            else LetGo(i);
        }
        Listen();
        // The night ended while he was somewhere else, dead or alive.
        if (Night.Now.State.Phase == NightPhase.Home && !Night.Now.IsDead(Crew.Now.Me) && (House.Now.Here != Night.Now.Bedroom || Minions.Now.Has(Crew.Now.Me))) WakeUp();
    }

    // ---- By ear

    void Listen()
    {
        untilListen -= Time.deltaTime;
        // Out of another door as soon as he walks through one.
        bool isDue = untilListen <= 0f || listenedIn != House.Now.Here;
        if (isDue) (untilListen, listenedIn) = (Listens, House.Now.Here);
        for (int i = 0; i < Crew.Most; i++)
        {
            if (!IsHung(i))
            {
                (hung[i], ways[i]) = (0f, default);
                continue;
            }
            if (isDue || hung[i] == 0f) ways[i] = HookOf(i).Room != House.Now.Here && House.Now.Hear(SpotOf(i), out Vector3 from, out float length, out int shut) ? (from, length, shut) : default;
            float before = hung[i];
            hung[i] += Time.deltaTime;
            // At the moment that he squirms, and once in between.
            if (TiedBody.Begins(before, hung[i], 0f) && Crew.Now.Loudness(i) == 0f) Sound(i, "Hung groans", 0.8f, Crew.Now.Bodies[i].Physique.Pitch);
            if (TiedBody.Begins(before, hung[i], 0.15f) || TiedBody.Begins(before, hung[i], 0.6f)) Sound(i, "Rope creaks", 0.7f, 0.85f);
        }
    }

    // In another room it comes out of the doorway that leads to him, as his voice does.
    void Sound(int body, string name, float loud, float pitch)
    {
        Hook hook = HookOf(body);
        (Vector3 from, float length, int shut) = ways[body];
        bool isHere = hook.Room == House.Now.Here;
        if (!isHere && length == 0f) return;
        AudioSource source = Mixer.Here.Play(name, isHere ? hook.transform.position + Vector3.up : from, body == Crew.Now.Me ? loud / 2f : isHere ? loud : loud * Halves / (Halves + length) * Mathf.Pow(DoorLeaves, shut));
        (source.pitch, source.minDistance) = (pitch, Groans);
    }

    // For TalkVoice. Nothing when he hangs in this room.
    public Call? CallOf(int body) => ways[body].length > 0f ? new Call(ways[body].from, ways[body].length, ways[body].shut) : null;

    // ---- Up and down

    void Hang(int body, Hook hook)
    {
        Player who = Crew.Now.Bodies[body];
        Mixer.Here.Play(hook.IsCross ? "Rope creaks" : "Hook sways", hook.Ring.position, 0.8f);
        (who.Seated, who.IsTied) = (who.EyeHeight, true);
        if (body != Crew.Now.Me)
        {
            if (Crew.Now.IsIn) NetNotice.Show($"{NetPlayer.NameOf(body)} hangs somewhere. Listen.");
            return;
        }
        if ((who.transform.position - hook.transform.position).magnitude > Near) NightEyes.Now.Blink();
        House.Now.Bring(SpotOf(body));
        (Look, Turned, faces) = (Vector2.zero, 0f, hook.transform.eulerAngles.y);
    }

    void LetGo(int body)
    {
        bool isMine = body == Crew.Now.Me, isHome = Night.Now.State.Phase == NightPhase.Home;
        // Whoever plays here comes down first, see TiedPoses.
        if (isMine && !isHome && Night.Now.IsLoose(body)) return;
        Free(Crew.Now.Bodies[body]);
        if (isMine && isHome && !Night.Now.IsDead(body)) WakeUp();
    }

    static void Free(Player who) => (who.Seated, who.IsTied, who.EyeAt) = (0f, false, null);

    void WakeUp()
    {
        Transform spot = Beside[Crew.Now.Me];
        Transform room = House.Now.Rooms[Night.Now.Bedroom].transform;
        Free(Mine);
        NightEyes.Now.Blink();
        House.Now.Bring(new RoomSpot(Night.Now.Bedroom, room.InverseTransformPoint(spot.position), Mathf.DeltaAngle(room.eulerAngles.y, spot.eulerAngles.y)));
    }

    // After the mouse has turned him. He stays on the floor below the hook or at his cross, and the neck only goes so far.
    void LateUpdate()
    {
        Hook hook = on[Crew.Now.Me];
        if (hook == null) return;
        Look = new Vector2(Mathf.Clamp(Mathf.DeltaAngle(faces, Mine.transform.eulerAngles.y), -Aside, Aside), Mathf.Clamp(Mine.State.Up, -Down, Up));
        faces = FacesOf(hook, Turned);
        Mine.Place(hook.IsCross ? hook.Top.TransformPoint(CrossBody.Feet(walkers[Crew.Now.Me])) : hook.transform.position + Vector3.up * Freeing.OnFloor, faces + Look.x, Look.y);
    }

    // The turn of a body that hangs is the mirror of where it looks, because to him right is left. Like this the others see him look at the same thing, however far the chain is turned there.
    static float FacesOf(Hook hook, float turned) => hook.transform.eulerAngles.y - turned;

    // Of somebody else, for whom the chain here is turned this far.
    public Vector2 LookOf(int body, Hook hook, float turned)
    {
        BodyState state = Crew.Now.Bodies[body].State;
        return new Vector2(Mathf.Clamp(Mathf.DeltaAngle(FacesOf(hook, turned), state.Turn), -Aside, Aside), Mathf.Clamp(state.Up, -Down, Up));
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
