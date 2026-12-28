using System.Collections.Generic;
using UnityEngine;

// The soul flies through the castle, past the demon and the cleaning lady, into the body of Gerald behind his window. One shot, on every computer at the same moment, and nobody goes anywhere for it:
// the view flies, House puts the rooms around the view (House.Film), and everybody stays standing where he freed it.
// After Hunter, Spectate and whoever else sets the view or the demon.
[DefaultExecutionOrder(49)]
public class SoulFlight : MonoBehaviour
{
    // Seconds: at the shortest and the longest, until it leaves, and how long one looks at the body it went into.
    const float Shortest = 16f, Longest = 20f, Waits = 1.1f, Stays = 2.9f, PerMetre = 0.16f;
    // The view: how long it takes to come loose from the own eyes, how many seconds it is behind, how many metres at the least and the most, and how much higher.
    const float Loosens = 1.7f, Behind = 0.5f, Nearest = 1.75f, Furthest = 3.1f, Over = 0.22f;
    // A door flies open this long before the soul is there. Only then House sets the room behind it.
    const float Opens = 1.15f;
    // How slowly it passes somebody, and over how many metres.
    const float Slow = 0.42f, SlowFor = 1.9f;
    const float Bright = 6.5f, Step = 0.12f;
    // The own clock is set to that of the host when it is further off than this.
    const float Off = 0.35f;

    static SoulFlight now;
    public static bool IsOn => now != null && now.isFlying;

    public SoulCage Cage;
    // Of agent maidlook. She is only there while the soul passes.
    public MaidLook Maid;

    SoulBody soul;
    SoulWay way;
    SoulWitness demon;
    // At every step of the way: when the soul is there.
    float[] when;
    readonly Vector3[] spine = new Vector3[SoulVeil.Points];
    readonly List<Renderer> unseen = new List<Renderer>();
    RoomSpot mine, maidAt;
    float since, lasts, maidPasses, maidTurn, zoom, roll;
    int gate;
    bool isFlying, hasMaid, hadControl, isIn, isSkipping;
    Quaternion looks;

    static Player Mine => Crew.Now.Mine;
    static Camera View => Crew.Now.View;

    public bool IsOver => isFlying && since >= lasts;
    public float Since => since;
    public float Lasts => lasts;
    float Arrives => lasts - Stays;

    void Awake() => now = this;

    void Start()
    {
        Maid.gameObject.SetActive(false);
        Tune.Text("Night/Soul flight", () => way == null ? "no way yet" : $"{way.Length:0} m through {string.Join(" ", way.Legs.ConvertAll(l => l.Room))}, {since:0.0} of {lasts:0.0} s", this);
    }

    void OnDestroy()
    {
        if (now == this) now = null;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => now = null;

    // Making the way takes a moment: already while they pull, one room in a frame.
    void Prepare()
    {
        if (way != null || Cage.State.Hands == 0 && !Cage.IsFree) return;
        for (int room = 0; room < House.Now.Rooms.Length; room++)
            if (House.Now.Rooms[room] != null && !House.Now.HasGround(room))
            {
                House.Now.Ground(room);
                return;
            }
        MakeWay();
    }

    void MakeWay()
    {
        Transform from = House.Now.Rooms[Cage.Room].transform, home = House.Now.Rooms[NightRing.Bedroom].transform, window = Shop.Now.transform;
        var starts = new RoomSpot(Cage.Room, from.InverseTransformPoint(Cage.All.TransformPoint(SoulCage.Outside)), Cage.All.eulerAngles.y - from.eulerAngles.y);
        way = new SoulWay(starts, new RoomSpot(NightRing.Bedroom, home.InverseTransformPoint(window.TransformPoint(0f, 0f, 1.75f))), home.InverseTransformPoint(window.TransformPoint(SoulPlace.GeraldHips + new Vector3(0f, 0.36f, 0f))));
        if (way.FindPlace(way.Length * 0.36f, 1.3f, 2.3f, out RoomSpot his, out float passes)) demon = new SoulWitness(his, passes);
        hasMaid = way.FindPlace(way.Length * 0.7f, 1.2f, 2.2f, out maidAt, out maidPasses);
        maidTurn = maidAt.Turn;

        when = new float[Mathf.CeilToInt(way.Length / Step) + 2];
        for (int i = 1; i < when.Length; i++) when[i] = when[i - 1] + Step / PaceAt(i * Step);
        lasts = Mathf.Clamp(Waits + Stays + way.Length * PerMetre, Shortest, Longest);
        float scale = (lasts - Waits - Stays) / when[when.Length - 1];
        for (int i = 0; i < when.Length; i++) when[i] = Waits + when[i] * scale;
    }

    // Slow out of the cage, slow past whoever stands there, and slower and slower before the window until it throws itself in.
    float PaceAt(float along)
    {
        float Dip(bool isThere, float at) => isThere ? 1f - (1f - Slow) * Mathf.Exp(-Mathf.Pow((along - at) / SlowFor, 2f)) : 1f;
        float leaves = Mathf.Lerp(0.3f, 1f, Mathf.SmoothStep(0f, 1f, along / 5f)), comes = Mathf.Lerp(0.34f, 1f, Mathf.SmoothStep(0f, 1f, (way.Window - along) / 3.5f));
        return leaves * comes * Dip(demon != null, demon == null ? 0f : demon.Passes) * Dip(hasMaid, maidPasses) * (along > way.Window ? 1.6f : 1f);
    }

    // How far the soul is at a moment.
    float Along(float at)
    {
        int low = 0, high = when.Length - 1;
        if (at <= when[0]) return 0f;
        if (at >= when[high]) return way.Length;
        while (high - low > 1)
        {
            int middle = (low + high) / 2;
            if (when[middle] <= at) low = middle;
            else high = middle;
        }
        return (low + Mathf.InverseLerp(when[low], when[high], at)) * Step;
    }

    float When(float along) => when[Mathf.Clamp(Mathf.RoundToInt(along / Step), 0, when.Length - 1)];

    // On every computer at the same moment, see LastDay.
    public void Begin()
    {
        if (isFlying) return;
        if (way == null) MakeWay();
        soul = Cage.Soul;
        (isFlying, isIn, isSkipping, since, gate, way.Seen) = (true, false, false, 0f, 0, 0);
        mine = Crew.Now.At(Crew.Now.Me);
        (hadControl, zoom, looks, roll) = (Mine.HasControl, View.fieldOfView, View.transform.rotation, 0f);
        House.Now.Fly(Cage.Room);
        Hide();
        soul.transform.SetParent(null, true);
        soul.Mark(-1, Cage.Room);
        SkipVote.Now.Begin((int)EndStage.Flight);
    }

    // The own body is never cut by a doorway, so it would be seen in every room.
    void Hide()
    {
        unseen.Clear();
        unseen.AddRange(Mine.GetComponentsInChildren<Renderer>(true));
        Transform held = Bags.Now.InHand(Crew.Now.Me);
        if (held != null) unseen.AddRange(held.GetComponentsInChildren<Renderer>(true));
        unseen.RemoveAll(part => part.forceRenderingOff);
        foreach (Renderer part in unseen) part.forceRenderingOff = true;
    }

    void Forget()
    {
        demon?.Leave();
        (way, when, demon) = (null, null, null);
    }

    // Back to where everybody still stands.
    void End()
    {
        isFlying = false;
        Forget();
        Maid.gameObject.SetActive(false);
        soul.transform.SetParent(Cage.All, false);
        soul.transform.SetLocalPositionAndRotation(Vector3.up * SoulPlace.Hips, Quaternion.identity);
        soul.transform.localScale = Vector3.one;
        soul.Mark(Cage.Room, Cage.Room);
        // SoulCage shows it again when the last day begins once more.
        soul.gameObject.SetActive(false);
        SkipVote.Now.End();
        foreach (Renderer part in unseen) if (part != null) part.forceRenderingOff = false;
        House.Now.Land();
        House.Now.Bring(mine);
        View.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        View.fieldOfView = zoom;
        if (hadControl) Mine.HasControl = true;
    }

    void Update()
    {
        bool isStage = LastDay.Now.Is(EndStage.Flight);
        if (!isFlying)
        {
            if (isStage) Begin();
            else if (LastDay.Now.Is(EndStage.Mirror)) Prepare();
            // The next time the rooms lie in another order.
            else if (way != null) Forget();
            return;
        }
        since += Time.deltaTime;
        if (isStage && !isSkipping && Mathf.Abs(LastDay.Now.Since - since) > Off) since = LastDay.Now.Since;
        // To the last picture: what comes after it begins there.
        if (SkipVote.Now.IsSkipped && !isSkipping) (isSkipping, since) = (true, Mathf.Max(since, lasts - 0.4f));
        if (IsOver && isStage && Session.Decides) LastDay.Now.Next(EndStage.Flight);
        // Also when the host was a little earlier.
        if (!LastDay.Now.Is(EndStage.Flight))
        {
            End();
            return;
        }
        // Whatever gives the control back halfway, such as a menu that shuts, gets it after the film.
        if (Mine.HasControl) (hadControl, Mine.HasControl) = (true, false);
        Stay();
        OpenDoors();
    }

    // The room where everybody stands is put elsewhere meanwhile, and the own body goes along.
    void Stay() => Mine.Place(House.Now.World(mine) + Vector3.up * 0.01f, mine.Turn + House.Now.Rooms[mine.Room].transform.eulerAngles.y, 0f);

    // House chooses the rooms around the view before anybody draws, so it has to know in time where that is.
    void OpenDoors()
    {
        for (; gate < way.Legs.Count - 1 && since > When(way.Legs[gate].Along) - Opens; gate++)
            Mixer.Here.Play("Soul passes", way.World(way.Legs[gate].Along), 0.6f);
        way.Seen = way.LegAt(Follower());
        var open = new List<int>();
        // Behind the view they shut again, all but the last one.
        for (int i = Mathf.Max(0, way.Seen - 1); i < gate; i++) open.AddRange(new[] { NightRing.DoorId(way.Legs[i].Room, way.Legs[i].Out), NightRing.DoorId(way.Legs[i + 1].Room, way.Legs[i + 1].In) });
        House.Now.Fly(way.Legs[way.Seen].Room, open.ToArray());
    }

    // How far the view is. It never passes the soul, and it stops before the window.
    float Follower()
    {
        float at = Along(since), far = Mathf.Clamp(at - Along(since - Behind), Nearest, Furthest);
        return Mathf.Clamp(at - far, 0f, way.Window - 0.1f);
    }

    void LateUpdate()
    {
        if (!isFlying) return;
        Stay();
        float delta = Time.deltaTime, at = Along(since);
        // Only in the first room, also when that is the one where it ends.
        Cage.All.gameObject.SetActive(way.Seen == 0);
        Fly(at, View.transform.position, delta);
        Pass(View.transform.position, delta);
        Look(at, delta);
        if (Hunter.Now.Look.gameObject.activeSelf) Hunter.Now.Look.gameObject.SetActive(false);
    }

    // ---- The soul

    static float Ease(float from, float to, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));

    // Twice it turns round on its way, looks whether everybody comes along, and beckons.
    float TurnsBack()
    {
        float One(float part)
        {
            float from = Mathf.Lerp(Waits, Arrives, part);
            return Ease(from, from + 0.5f, since) * (1f - Ease(from + 1.7f, from + 2.2f, since));
        }
        return Mathf.Max(One(0.14f), One(0.53f));
    }

    void Fly(float at, Vector3 view, float delta)
    {
        bool isSoft = Settings.FewFlashes.IsOn;
        Vector3 place = way.World(at), ahead = way.WayAt(at);
        float leaves = Ease(Waits * 0.3f, Waits + 0.9f, since), back = TurnsBack(), dives = Ease(Arrives - 0.95f, Arrives - 0.4f, since), goes = Ease(Arrives - 0.28f, Arrives, since);
        // It lies on the air, head first, and rolls over slowly.
        float turns = (Settings.CalmCamera.IsOn ? 0.5f : 1f) * 38f * Mathf.Sin(since * 0.9f) * (1f - back) * (1f - dives);
        Vector3 up = Vector3.Slerp(Vector3.up, (ahead + Vector3.up * 0.3f).normalized, leaves * (1f - 0.55f * back));
        Vector3 belly = Vector3.Slerp(Vector3.Slerp(Cage.All.forward, Quaternion.AngleAxis(turns, ahead) * Vector3.down, leaves), (view - place).normalized, back);
        Quaternion wanted = Quaternion.LookRotation(Vector3.ProjectOnPlane(belly, up).normalized, up);
        soul.transform.rotation = Quaternion.Slerp(soul.transform.rotation, wanted, 1f - Mathf.Exp(-7f * delta));
        // His hips are behind his head: the way goes through his chest.
        Vector3 sways = Vector3.Cross(ahead, Vector3.up).normalized * (0.12f * Mathf.Sin(since * 1.7f));
        soul.transform.position = place + sways * (leaves * (1f - dives)) - soul.transform.up * (0.36f * leaves);
        // Drawn out long and thin through the bars.
        soul.transform.localScale = Vector3.Scale(Vector3.one * Mathf.Lerp(SoulCage.Grown, 0.95f, leaves), new Vector3(1f - 0.72f * dives, 1f + 0.3f * dives, 1f - 0.72f * dives));
        // Once it is in, only its light is left, and that goes on beating in him.
        (soul.Seen, soul.Veiled) = (1f - goes, 1f);
        float beats = Mathf.Pow(Mathf.Max(0f, Mathf.Sin((since - Arrives) * 5.2f)), 6f), swells = Ease(Arrives - 0.3f, Arrives + (isSoft ? 0.9f : 0.35f), since);
        soul.Warm = Mathf.Lerp(0.8f, 1.2f, dives);
        soul.Body.Bright = Mathf.Lerp(Bright, Bright * (isSoft ? 0.45f : 0.75f) * (0.45f + 0.55f * beats), swells);
        soul.Mark(-1, way.RoomAt(at));
        soul.Show(SoulActs.Flies(since, soul.InWindow(view), back, dives), delta);
        soul.Speak(0.25f + 0.35f * back + 0.4f * dives, 0f);
        Trail(at, view);
        Mixer.Here.Keep("Soul flies", soul.transform, 0.85f * leaves * (1f - goes));
        Mixer.Here.Keep("Soul speaks", soul.Body.Head, 0.45f * back);
        if (isIn || since < Arrives - 0.1f) return;
        isIn = true;
        Mixer.Here.Play("Soul enters", place, 1f);
    }

    // On the way that it flew. Before that it hung straight down out of the cage.
    void Trail(float at, Vector3 view)
    {
        const float before = 0.3f, length = 3.2f;
        Vector3 off = soul.Body.Body.TransformPoint(0f, 0.06f, 0f) - way.World(Mathf.Max(0f, at - before));
        for (int k = 0; k < spine.Length; k++)
        {
            float d = k / (spine.Length - 1f) * length, along = at - before - d;
            Vector3 waves = new Vector3(Mathf.Sin(since * 1.4f - d * 2.1f), Mathf.Sin(since * 1.1f - d * 1.7f), Mathf.Cos(since * 1.2f - d * 1.9f)) * (0.1f * d / length);
            spine[k] = way.World(Mathf.Max(0f, along)) + Vector3.down * Mathf.Min(1.1f, Mathf.Max(0f, -along) * 0.6f) + waves + off * Mathf.Exp(-d * 3f);
        }
        soul.Veil.Show(spine, soul.transform.right, soul.Size, new Vector2(0.09f, 0.34f), since, view, 1f);
    }

    // ---- Whoever it passes

    void Pass(Vector3 view, float delta)
    {
        Vector3 place = soul.HeartPlace;
        demon?.Show(since - When(demon.Passes), place, view, delta);
        bool isSeen = hasMaid && House.Now.IsPlaced(maidAt.Room) && House.Now.Rooms[maidAt.Room].IsShown;
        if (Maid.gameObject.activeSelf != isSeen)
        {
            Maid.gameObject.SetActive(isSeen);
            House.Mark(Maid, maidAt.Room);
            House.MarkLamp(Maid.Lamp, maidAt.Room);
        }
        if (!isSeen) return;
        // Her mop stops, and she turns after it.
        float gone = since - When(maidPasses);
        Transform room = House.Now.Rooms[maidAt.Room].transform;
        Vector3 stands = House.Now.World(maidAt), to = room.InverseTransformDirection(place - stands);
        if (gone > -1.6f) maidTurn = Mathf.MoveTowardsAngle(maidTurn, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg, 95f * delta);
        Maid.Sees = gone > -1.6f ? place : null;
        Maid.Show(gone < -1.6f ? MaidPose.Mop : MaidPose.Stare, stands, room.eulerAngles.y + maidTurn, 0f);
    }

    // ---- The view

    void Look(float at, float delta)
    {
        bool isCalm = Settings.CalmCamera.IsOn;
        float along = Follower(), loose = Ease(0f, Loosens, since), comes = Ease(Arrives - 1.2f, Arrives, since);
        Vector3 place = Vector3.Lerp(Mine.Eye.position, way.World(along) + Vector3.up * (Over * (1f - comes)), loose);
        Vector3 target = Vector3.Lerp(soul.HeartPlace + way.WayAt(at) * 0.35f, Shop.Now.Gerald.Body.Head.position, comes);
        // For a moment one looks at whoever stands there and not at the soul.
        if (demon != null && demon.IsSeen) target = Vector3.Lerp(target, demon.HeadAt, 0.4f * SoulWitness.Nears(since - When(demon.Passes)));
        if (Maid.gameObject.activeSelf) target = Vector3.Lerp(target, House.Now.World(maidAt) + Vector3.up * 1.45f, 0.4f * SoulWitness.Nears(since - When(maidPasses)));
        looks = Quaternion.Slerp(looks, Quaternion.LookRotation(target - place), 1f - Mathf.Exp(-(isCalm ? 4.5f : 6.5f) * Mathf.Lerp(0.5f, 1f, loose) * delta));
        // It leans into the bends.
        float bend = Vector3.SignedAngle(way.WayAt(along), way.WayAt(along + 1.2f), Vector3.up);
        roll = Mathf.Lerp(roll, isCalm ? 0f : Mathf.Clamp(-bend * 0.22f, -9f, 9f) * loose * (1f - comes), 1f - Mathf.Exp(-3f * delta));
        View.transform.SetPositionAndRotation(place, looks * Quaternion.Euler(0f, 0f, roll));
        float quick = Mathf.Clamp01((at - Along(since - 0.2f)) / 0.2f / 9f);
        View.fieldOfView = Mathf.Lerp(Mathf.Lerp(zoom, 64f + (isCalm ? 0f : 13f * quick), loose), 46f, comes);
        Gasp();
    }

    // What came in throws him back. GeraldBody sets all of him again in the next frame.
    void Gasp()
    {
        float t = since - Arrives, thrown = Ease(-0.05f, 0.12f, t) * (1f - Ease(1.1f, 2.4f, t));
        if (thrown <= 0f) return;
        GeraldBody he = Shop.Now.Gerald.Body;
        float shakes = Mathf.Sin(t * 33f) * Mathf.Exp(-2f * Mathf.Max(0f, t));
        he.Body.localRotation *= Quaternion.Euler(-13f * thrown, 0f, 1.6f * shakes);
        he.Head.localRotation *= Quaternion.Euler(-24f * thrown, 3f * shakes, 0f);
        he.Face.Mouth.Show(thrown, 0f);
        he.Face.Skin.Show(thrown, thrown);
    }
}
