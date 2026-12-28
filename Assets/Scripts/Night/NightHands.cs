#if UNITY_EDITOR || ALLIN_TOUR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.LowLevel;

// Hands and feet for the tests of the nights: walks, looks and clicks with the player of this computer, and tells every step with OK or WRONG.
// Not in the game of the players. Used by AgentScripts/TryNightLoop.cs in the editor and by NightTour in the test build.
public class NightHands
{
    // Something did not go as it should; the next step is tried anyway.
    public class Trouble : Exception
    {
        public Trouble(string words) : base(words) { }
    }

    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    const float Corner = 0.25f, StuckAfter = 1.2f, Closer = 0.1f, Fallen = 1.5f, BehindLeaf = 0.7f, Around = 0.35f, LooksFor = 0.8f, Keeps = 10f;
    const int Tries = 3, Places = 5;
    // How far from a thing he would like to stand, the best first.
    static readonly float[] Rings = { 1.1f, 0.8f, 1.4f, 1.7f, 2f, 0.55f };

    readonly string shots;
    readonly Action<string> tell;
    readonly float end;
    readonly List<string> bad = new List<string>();
    readonly Queue<string> console = new Queue<string>();
    int pictures;

    // Metres that a hand may be beside what it holds.
    const float HandOff = 0.03f;

    public int Wrongs { get; private set; }

    public static int Me => Crew.Now.Me;
    public static Player Mine => Crew.Now.Mine;
    public static int Here => House.Now.Here;
    public static int Home => Night.Now.Bedroom;
    public static NightState State => Night.Now.State;
    public static bool IsPlaying => Crew.Now != null && House.Now != null && Night.Now != null && Bags.Now != null && Shop.Now != null && Crew.Now.IsIn && !Passage.IsShut;
    // Seconds, without those of the film of his change.
    public static float Clock => Time.realtimeSinceStartup - stood;
    static float stood;
    static int counted;
    static bool IsTaken => Hunter.Now.HoldsMe;

    // Shots is the beginning of the name of every picture. After so many seconds everything stops.
    public NightHands(string shots, float seconds, Action<string> tell)
    {
        (this.shots, this.tell, end) = (shots, tell, Clock + seconds);
        Application.logMessageReceived += Listen;
        // Nobody at the door while something else is tried: TryVisitors lets them in again.
        if (Visitors.Now != null) Visitors.Now.enabled = false;
    }

    public void LetGo()
    {
        Application.logMessageReceived -= Listen;
        if (Visitors.Now != null) Visitors.Now.enabled = true;
        _ = SetKeys(new KeyboardState());
    }

    void Listen(string words, string _, LogType type)
    {
        if (type != LogType.Log && type != LogType.Warning) console.Enqueue(words.Split('\n')[0]);
    }

    // ---- Steps

    // What comes back is what was seen. Errors in the console make a step wrong too.
    public async Task<bool> Step(string name, Func<Task<string>> what)
    {
        bad.Clear();
        if (ChoreHands.Now != null) ChoreHands.Now.Forget();
        string seen = "";
        bool isOver = false;
        try { seen = await what(); }
        catch (Trouble e) { bad.Add(e.Message); }
        catch (TimeoutException e)
        {
            isOver = true;
            bad.Add(e.Message);
        }
        catch (Exception e) { bad.Add($"{e.GetType().Name} {e.Message} {e.StackTrace?.Split('\n')[0].Trim()}"); }
        if (ChoreHands.Now != null && ChoreHands.Now.Missed > HandOff) seen += $" [hands {ChoreHands.Now.Missed:0.00} m off: {ChoreHands.Now.MissedAt}]";
        bad.AddRange(console.Distinct().Take(3).Select(error => "console: " + error));
        console.Clear();
        bool isRight = bad.Count == 0;
        if (!isRight) Wrongs++;
        tell($"{(isRight ? "OK   " : "WRONG")} {name}: {string.Join("; ", bad.Append(seen).Where(s => s != ""))}");
        if (isOver) throw new TimeoutException("out of time");
        return isRight;
    }

    public void Must(bool isSo, string otherwise)
    {
        if (!isSo) bad.Add(otherwise);
    }

    public void Shoot(string name) => ScreenCapture.CaptureScreenshot($"{shots}{pictures++:00}_{name.Replace(' ', '_')}.png");

    // Reads what the witch book wants and does it, from the fire to the brew.
    public async Task Cook()
    {
        while (!Ritual.Now.State.HasBrew)
        {
            int step = Ritual.Now.State.Step, what = Ritual.Now.State.Recipe[step];
            bool IsOn() => Ritual.Now.State.HasBrew || Ritual.Now.State.Step == step + 1;
            if (what == KettleRules.Stir)
            {
                await Says(Kettle.Now);
                try
                {
                    await Down(Do.Use);
                    await Until("stirred", IsOn, 12f);
                }
                finally { await Up(); }
            }
            else
            {
                await Click(Kettle.Now.ShelfOf((Good)what).GetComponent<Ingredient>());
                await Until($"the {(Good)what} in his hand", () => Bags.Now.Held(Me) == (Good)what, 2f);
                await Click(Kettle.Now);
                await Until($"the {(Good)what} in the kettle", IsOn, 2f);
            }
            await Until("it swallowed", () => Ritual.Now.State.Settles <= 0f, 2f);
        }
    }

    // ---- Time

    public async Task Frame()
    {
        await Task.Yield();
        // A computer that hangs gives the game only a part of that time, so nothing is late then.
        if (counted != Time.frameCount) stood += Mathf.Max(0f, Time.unscaledDeltaTime - Time.maximumDeltaTime);
        counted = Time.frameCount;
        if (Night.Now != null && Night.Now.IsTurning)
        {
            float begun = Time.realtimeSinceStartup;
            while (Night.Now != null && Night.Now.IsTurning) await Task.Yield();
            // The control comes back at the end of a frame.
            await Task.Yield();
            stood += Time.realtimeSinceStartup - begun;
        }
        if (Clock > end) throw new TimeoutException("the time of the whole trial is over");
        if (IsPlaying) Catch();
    }

    // Through the floor: told, and put back in the room.
    void Catch()
    {
        RoomSpot at = At;
        if (at.At.y > House.Now.Rooms[at.Room].Bounds.min.y - Fallen) return;
        bad.Add($"FELL through the floor of {Name(at.Room)} at {at.At:0.0}");
        House.Now.Bring(Inside(at.Room));
    }

    public async Task Wait(float seconds)
    {
        for (float t = Clock + seconds; Clock < t;) await Frame();
    }

    public async Task Until(string what, Func<bool> isSo, float seconds)
    {
        for (float t = Clock + seconds; !isSo();)
        {
            if (Clock > t) throw new Trouble($"waited {seconds:0} s for {what}");
            await Frame();
        }
    }

    // ---- Where

    public static string Name(int room) => House.Now.Rooms[room].Name;
    static string NameOf(int room, int port) => $"{Name(room)} {NightRing.PortName(room, port)}";
    public static RoomSpot At => Crew.Now.At(Me);
    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    static Vector3 Outward(RoomSpot door) => Quaternion.Euler(0f, door.Turn, 0f) * Vector3.forward;

    // A step inside the door to the hall, or in the hall inside that of the bedroom.
    public static RoomSpot Inside(int room) => Before(room, NightRing.Front(room), 1.4f);

    public static RoomSpot Before(int room, int port, float far)
    {
        RoomSpot door = House.Now.PortOf(room, port);
        return new RoomSpot(room, door.At - Outward(door) * far, door.Turn + 180f);
    }

    // Floor that is free, a little away from his feet.
    public static RoomSpot Beside()
    {
        RoomSpot me = At;
        for (int i = 0; i < 16; i++)
            if (House.Now.Ground(me.Room).Stands(me.At + Quaternion.Euler(0f, me.Turn + i * 22.5f, 0f) * Vector3.forward * 1.3f, 0.5f, out Vector3 floor)) return new RoomSpot(me.Room, floor);
        throw new Trouble($"no free floor around {me.At:0.0} in {Name(me.Room)}");
    }

    // ---- Feet

    // Within the room where he is, around the furniture.
    public async Task WalkTo(RoomSpot goal, float near)
    {
        if (!await Walk(goal, near)) throw new Trouble($"stuck in {Name(goal.Room)} at {At.At:0.00} on the way to {goal.At:0.00}");
    }

    // False when he gets stuck.
    async Task<bool> Walk(RoomSpot goal, float near)
    {
        if (Here != goal.Room) throw new Trouble($"he is in {Name(Here)} and not in {Name(goal.Room)}");
        for (int i = 0; i < Tries; i++)
        {
            var way = new List<Vector3>();
            if (!House.Now.Ground(goal.Room).Route(At.At, goal.At, way)) throw new Trouble($"no way in {Name(goal.Room)} from {At.At:0.0} to {goal.At:0.0}");
            bool isThere = true;
            for (int k = 0; k < way.Count && isThere; k++)
            {
                Vector3 to = House.Now.World(new RoomSpot(goal.Room, way[k]));
                // A door has two of them.
                for (int past = 0; past < 2 && isThere && PastLeaf(to) is Vector3 end; past++) isThere = await Straight(end, Corner);
                isThere = isThere && await Straight(to, k == way.Count - 1 ? near : Corner);
            }
            if (isThere) return true;
            await StepBack(i % 2 == 0 ? 0.7f : -0.7f);
        }
        return false;
    }

    // The map of a room does not know open leaves. Beyond the end of the first one that is in the way, or null.
    static Vector3? PastLeaf(Vector3 to)
    {
        Vector3 from = Mine.transform.position;
        Vector3? best = null;
        for (int port = 0; port < House.Ports(Here); port++)
        {
            Door door = House.Now.DoorOf(Here, port);
            if (door.Swung <= 0f) continue;
            for (int i = 0; i < door.Leaves.Length; i++)
            {
                Vector3 hinge = door.Leaves[i].position, along = Flat(door.EndOf(i) - hinge), beyond = hinge + along + along.normalized * 0.65f;
                if (!Crosses(from, to, hinge, hinge + along + along.normalized * Around)) continue;
                if (best == null || Flat(beyond - from).magnitude < Flat(best.Value - from).magnitude) best = beyond;
            }
        }
        return best;
    }

    // Seen from above.
    static bool Crosses(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
    {
        float Side(Vector3 p, Vector3 q, Vector3 r) => (q.x - p.x) * (r.z - p.z) - (q.z - p.z) * (r.x - p.x);
        return Side(a, b, c) * Side(a, b, d) < 0f && Side(c, d, a) * Side(c, d, b) < 0f;
    }

    // The stare and the scares take the control for a moment and give it back.
    async Task Control()
    {
        for (float t = Clock + Keeps; !Mine.HasControl;)
        {
            if (IsTaken || Clock > t) throw new Trouble("he can do nothing: the game keeps the control");
            await Frame();
        }
    }

    // With the control he also listens to the keyboard, that nobody touches, and stops every frame.
    async Task Drive(Func<bool> walk)
    {
        await Control();
        Mine.HasControl = false;
        try
        {
            while (walk())
            {
                await Frame();
                if (IsTaken) throw new Trouble("he was taken on the way");
            }
        }
        finally
        {
            if (IsPlaying && !IsTaken) Mine.HasControl = true;
        }
    }

    // Backwards and aside, as people do when they are stuck.
    Task StepBack(float aside)
    {
        float until = Clock + 0.4f;
        return Drive(() =>
        {
            Mine.Move(new Vector2(aside, -0.7f), false, false, Time.deltaTime);
            return Clock < until;
        });
    }

    // As fast as he can. The own room stands still, so a place in the world stays right, also through a door. False when he gets no closer.
    public async Task<bool> Straight(Vector3 to, float near)
    {
        float least = float.PositiveInfinity, since = Clock;
        bool isThere = false;
        BagThing large = Mines.Find(t => t.Slot == BagRules.Arms);
        LootThing load = large == null ? null : UnityEngine.Object.FindObjectsByType<LootThing>().First(t => t.Id == large.Id);
        await Drive(() =>
        {
            Vector3 off = Flat(to - Mine.transform.position);
            isThere = off.magnitude <= near;
            if (off.magnitude < least - Closer) (least, since) = (off.magnitude, Clock);
            // Slipped on a wet floor, and up again by himself.
            if (Mine.Seated > 0f) since = Clock;
            if (isThere || Clock - since > StuckAfter) return false;
            LookAt(Mine.Eye.position + off.normalized * 5f);
            float aside = load == null ? 0f : Aside(load, large.What);
            Mine.Move(aside == 0f ? Vector2.up * Mathf.Clamp(off.magnitude * 1.6f, 0.35f, 1f) : new Vector2(aside, 0.2f), true, false, Time.deltaTime);
            return true;
        });
        return isThere;
    }

    // Something large bumps before he does, see Embrace.Press. He steps to the side where it fits: 1 for right, 0 when there is nothing before it or no way past.
    static float Aside(LootThing load, Good what)
    {
        Transform me = Mine.transform;
        Vector3 size = load.Bounds.size, middle = me.position + Vector3.up * (Grips.Low(load, what, Mine.Eye.position.y - me.position.y) + size.y / 2f);
        float needs = Grips.Far(Mine.Physique.Radius, load.Bounds) + size.z / 2f;
        bool Fits(float side) => !Physics.BoxCast(middle + me.right * side, new Vector3(size.x * 0.45f, size.y * 0.42f, 0.02f), me.forward, me.rotation, needs, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        if (Fits(0f)) return 0f;
        for (float side = 0.25f; side <= 1f; side += 0.25f)
        {
            if (Fits(side)) return 1f;
            if (Fits(-side)) return -1f;
        }
        return 0f;
    }

    // Opens the door when it is shut, and walks through it.
    public async Task Through(int room, int port)
    {
        int behind = House.Now.Behind(room, port, out _);
        // First to the door: one that was open falls shut when nobody is near. Something large in the arms stops him up to 1.6 m before it.
        await WalkTo(Before(room, port, 1.1f), 0.55f);
        for (int i = 0; i < Tries && !House.Now.IsDoorOpen(room, port); i++)
        {
            await ClickDoor(room, port);
            for (float t = Clock + 1.5f; !House.Now.IsDoorOpen(room, port) && Clock < t;) await Frame();
        }
        if (!House.Now.IsDoorOpen(room, port)) throw new Trouble($"the door {NameOf(room, port)} does not open after {Tries} clicks");
        await WalkTo(Before(room, port, 1.1f), 0.3f);
        await Until("the leaves to turn", () => House.Now.DoorOf(room, port).Swung > 0.8f, 7f);
        RoomSpot door = House.Now.PortOf(room, port);
        if (!await Straight(House.Now.World(new RoomSpot(room, door.At + Outward(door) * 1.4f)), 0.3f)) throw new Trouble($"stopped in the doorway {NameOf(room, port)} at {At.At:0.00}");
        // House looks after everybody has moved.
        await Frame();
        await Frame();
        if (Here != behind) throw new Trouble($"behind {NameOf(room, port)} is {Name(Here)} and not {Name(behind)}");
    }

    // Along both sides of the long table, through every door of it that leads to an open room and back, and to the hall.
    public async Task<string> WalkDining()
    {
        await Go(NightRing.Dining);
        foreach (float side in new[] { -1f, 1f }) await WalkTo(FreeAt(NightRing.Dining, new Vector3(side * 2.6f, 0f, 1f)), 0.3f);
        Shoot("Dining middle");
        string said = "";
        int ways = 0;
        for (int port = 0; port < NightRing.Ports(NightRing.Dining); port++)
        {
            if (House.Now.IsLocked(NightRing.Dining, port)) continue;
            ways++;
            await Through(NightRing.Dining, port);
            said += $"{NightRing.PortName(NightRing.Dining, port)} leads to {Name(Here)}, ";
            await Go(NightRing.Dining);
        }
        Must(ways >= 2, $"the dining hall has {ways} doors to use");
        await Go(NightRing.Hall);
        return said + "and back in the hall";
    }

    // The nearest floor where he can stand.
    public static RoomSpot FreeAt(int room, Vector3 place)
    {
        for (float far = 0f; far < 3f; far += 0.25f)
            for (int i = 0; i < 16; i++)
                if (House.Now.Ground(room).Stands(place + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * far, Around, out Vector3 floor)) return new RoomSpot(room, floor);
        throw new Trouble($"no free floor around {place:0.0} in {Name(room)}");
    }

    // To any room, door after door.
    public async Task Go(int room)
    {
        while (Here != room)
        {
            List<(int room, int port)> way = House.Now.Way(Here, room);
            if (way.Count == 0) throw new Trouble($"no way from {Name(Here)} to {Name(room)}");
            await Through(way[0].room, way[0].port);
        }
    }

    // ---- Eyes and hands

    public static void LookAt(Vector3 place)
    {
        Vector3 way = place - Mine.Eye.position;
        float turn = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, up = Mathf.Atan2(way.y, Flat(way).magnitude) * Mathf.Rad2Deg;
        Mine.Look(new Vector2(Mathf.DeltaAngle(Mine.transform.eulerAngles.y, turn), up - Mine.State.Up));
    }

    // Private in Player, only read: what the game itself says that is touched when somebody clicks now.
    static IUsable Aimed => (IUsable)(typeof(Player).GetField("aimed", Hidden) ?? throw new Exception("Player has no aimed any more: change NightHands.")).GetValue(Mine);

    static IUsable UsableOf(Collider solid) => solid.GetComponentInParent<IUsable>();

    // Places from which it can be seen and touched, the easiest first.
    static List<RoomSpot> StandsFor(Collider solid, Vector3 middle)
    {
        Transform room = House.Now.Rooms[Here].transform;
        NpcGround ground = House.Now.Ground(Here);
        Vector3 inside = room.InverseTransformPoint(middle), from = At.At;
        var found = new List<(float worth, RoomSpot spot)>();
        foreach (float far in Rings)
            for (int i = 0; i < 16; i++)
                for (float down = 0f; down < TouchRules.Above; down += 0.75f)
                {
                    Vector3 place = inside + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * far + Vector3.down * down;
                    if (!ground.Stands(place, Around, out Vector3 floor) || !TouchRules.IsInReach(floor, inside)) continue;
                    if (!IsInSight(room.TransformPoint(floor) + Vector3.up * Mine.EyeHeight, middle, solid)) continue;
                    found.Add((Mathf.Abs(far - Rings[0]) * 2f + Flat(floor - from).magnitude * 0.15f, new RoomSpot(Here, floor)));
                    break;
                }
        var way = new List<Vector3>();
        return found.OrderBy(f => f.worth).Select(f => f.spot).Where(s => ground.Route(from, s.At, way)).Take(Places).ToList();
    }

    static bool IsInSight(Vector3 eye, Vector3 place, Collider solid)
    {
        Vector3 way = place - eye;
        foreach (RaycastHit hit in Physics.RaycastAll(eye, way, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            if (!(hit.collider is CharacterController) && !ReferenceEquals(UsableOf(hit.collider), UsableOf(solid)) && ((solid is CharacterController ? solid.bounds.ClosestPoint(hit.point) : solid.ClosestPoint(hit.point)) - hit.point).magnitude > TouchRules.Lies) return false;
        return true;
    }

    // Seen from the solid: its middle, and halfway to both ends for when the middle is behind something.
    static IEnumerable<Vector3> PlacesOn(Collider solid)
    {
        Vector3 middle = solid.transform.InverseTransformPoint(solid.bounds.center);
        yield return middle;
        if (!(solid is BoxCollider box)) yield break;
        Vector3 size = box.size, along = size.x > size.y && size.x > size.z ? Vector3.right * size.x : size.y > size.z ? Vector3.up * size.y : Vector3.forward * size.z;
        yield return middle - along / 4f;
        yield return middle + along / 4f;
    }

    async Task<bool> Aims(Collider solid, Vector3 place, Func<IUsable, bool> isIt)
    {
        int held = 0;
        await Control();
        for (float t = Clock + LooksFor; Clock < t;)
        {
            LookAt(solid.transform.TransformPoint(place));
            await Frame();
            held = Aimed != null && isIt(Aimed) ? held + 1 : 0;
            if (held == 3) return true;
        }
        return false;
    }

    // Walks to where it can be touched and looks at it, until the game itself says that a click is for that.
    async Task<IUsable> Reach(string what, Func<IUsable, bool> isIt, Collider[] solids)
    {
        solids = Array.FindAll(solids, s => s.enabled && s.gameObject.activeInHierarchy);
        if (solids.Length == 0) throw new Trouble($"{what} has nothing solid to click on");
        string instead = "nothing";
        int stood = 0;
        foreach (Collider solid in solids)
            foreach (Vector3 place in PlacesOn(solid))
            {
                if (TouchRules.IsInReach(Mine.transform.position, solid.transform.TransformPoint(place)) && await Aims(solid, place, isIt)) return Aimed;
                List<RoomSpot> stands = StandsFor(solid, solid.transform.TransformPoint(place));
                foreach (RoomSpot spot in stands)
                {
                    stood++;
                    // A wide body, or one with something big in its arms, cannot stand everywhere: then from as near as it gets.
                    await Walk(spot, 0.12f);
                    if (await Aims(solid, place, isIt)) return Aimed;
                    instead = $"{(Aimed == null ? "nothing" : $"{Aimed.GetType().Name} \"{Prompts.Words(Aimed.Prompt)}\"")}; {WhyNot(solid, place, spot)}";
                }
            }
        Shoot($"cannot touch {what}");
        await Frame();
        throw new Trouble($"cannot touch {what} from any of {stood} places, a click is for {instead}");
    }

    static string WhyNot(Collider solid, Vector3 place, RoomSpot spot)
    {
        Transform room = House.Now.Rooms[Here].transform;
        string dot = Physics.Raycast(Mine.Eye.position, Mine.Eye.forward, out RaycastHit hit, 5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? $"{hit.collider.name} of {hit.collider.transform.root.name} at {hit.distance:0.00} m" : "nothing";
        return $"in {Name(Here)} he stands at {At.At:0.00} and wanted {spot.At:0.00}, it is at {room.InverseTransformPoint(solid.transform.TransformPoint(place)):0.00} and says \"{UsableOf(solid)?.Prompt}\", the dot is on {dot}";
    }

    // The same as pressing the key: Player.Begin does nothing else for a thing that needs one click. Gives the words that stood below the dot.
    async Task<string> Click(string what, Func<IUsable, bool> isIt, Collider[] solids)
    {
        IUsable thing = await Reach(what, isIt, solids);
        string prompt = thing.Prompt;
        if (Prompts.IsRefusal(prompt)) throw new Trouble($"{what} says \"{Prompts.Words(prompt)}\"");
        thing.Use(Mine);
        return prompt;
    }

    public Task<string> Click(MonoBehaviour thing) => Click(thing.name, u => ReferenceEquals(u, thing) || u is Grip grip && grip.Of == thing, SolidsOf(thing));

    // Goes there and looks at it. Gives what stands below the dot, also when it cannot be done.
    public async Task<string> Says(MonoBehaviour thing) => (await Reach(thing.name, u => ReferenceEquals(u, thing) || u is Grip grip && grip.Of == thing, SolidsOf(thing))).Prompt;

    // ---- The keyboard, for what the game only reads itself

    static Key KeyOf(Do what)
    {
        var buttons = (ButtonControl[])(typeof(Keys).GetMethod("ButtonsOf", BindingFlags.Static | BindingFlags.NonPublic) ?? throw new Exception("Keys has no ButtonsOf any more: change NightHands.")).Invoke(null, new object[] { what });
        return buttons.OfType<KeyControl>().FirstOrDefault()?.keyCode ?? throw new Trouble($"{Keys.NameOf(what)} has no key on the keyboard");
    }

    // The state itself and no event: events do not come through while the window is not in front.
    async Task SetKeys(KeyboardState keys)
    {
        bool isGiven = false;
        void Give()
        {
            if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
            InputSystem.onAfterUpdate -= Give;
            InputState.Change(Keyboard.current, keys, InputUpdateType.Dynamic);
            isGiven = true;
        }
        InputSystem.onAfterUpdate += Give;
        await Until("the keyboard", () => isGiven, 1f);
        await Frame();
    }

    // Stays down until Up.
    public async Task Down(Do what)
    {
        await Control();
        await SetKeys(new KeyboardState(KeyOf(what)));
        await Until($"the key for {Keys.NameOf(what)} to reach the game", () => Keys.Held(what), 0.5f);
    }

    public Task Up() => SetKeys(new KeyboardState());

    // While the first one stays down.
    public Task Also(Do held, Do what) => SetKeys(new KeyboardState(KeyOf(held), KeyOf(what)));

    // Left and right in turn, like whoever hangs there and takes it easy. Gives how many seconds it took.
    public async Task<float> PullLoose()
    {
        if (!NightTied.IsHung(Me)) throw new Trouble("he hangs nowhere");
        float from = Clock;
        try
        {
            for (bool isLeft = true; Night.Now.IsTied(Me); isLeft = !isLeft)
            {
                if (Clock > from + 30f) throw new Trouble("he does not get himself loose within 30 s");
                await Down(isLeft ? Do.Left : Do.Right);
                await Wait(0.8f);
            }
        }
        finally { await Up(); }
        return Clock - from;
    }

    public async Task Push(Do what)
    {
        await Down(what);
        await Up();
    }

    // Its own ones, or those of a lid that hangs elsewhere in the room.
    static Collider[] SolidsOf(MonoBehaviour thing)
    {
        Collider[] own = thing.GetComponentsInChildren<Collider>().Where(c => ReferenceEquals(UsableOf(c), thing)).ToArray();
        return own.Length > 0 ? own : House.Now.Rooms[Here].GetComponentsInChildren<Grip>().Where(g => g.Of == thing).SelectMany(g => g.GetComponentsInChildren<Collider>()).ToArray();
    }

    // Both rooms have a door of their own in the same hole; either will do.
    public Task<string> ClickDoor(int room, int port)
    {
        int behind = House.Now.Behind(room, port, out int own);
        Door[] doors = { House.Now.DoorOf(room, port), House.Now.DoorOf(behind, own) };
        return Click($"the door {NameOf(room, port)}", u => Array.Exists(doors, d => ReferenceEquals(u, d)), doors.SelectMany(d => d.Leaves).SelectMany(l => l.GetComponentsInChildren<Collider>()).ToArray());
    }

    // The first press is enough for TiedRope, until somebody lets go: so this is a key that stays down.
    public async Task Untie(int body)
    {
        if (!NightTied.IsHung(body)) throw new Trouble($"body {body} hangs nowhere");
        await Go(NightTied.Now.HookOf(body).Room);
        await Click(NightTied.Now.Ropes[body]);
        // Real seconds, and a frame that hangs gives the game only a third of one.
        float longest = 0f;
        await Until("the ropes to come off", () =>
        {
            longest = Mathf.Max(longest, Time.unscaledDeltaTime);
            return !Night.Now.IsTied(body);
        }, 12f);
        Debug.Log($"NIGHT longest frame while the ropes came off: {longest * 1000f:0} ms");
    }

    // ---- Loot

    public static BagThing Thing(int id) => Bags.Now.State.Things.Find(t => t.Id == id);
    public static List<BagThing> Mines => Bags.Now.State.Things.FindAll(t => t.Body == Me);

    static Stash StashOf(BagThing thing) => thing.Place == 0 ? null : House.Now.Rooms[thing.At.Room].GetComponentsInChildren<Stash>(true).First(s => s.Number == thing.Place);
    public static bool IsShutIn(BagThing thing) => StashOf(thing) is Stash stash && stash.Lid != null;

    // Loot outside the bedroom, the fewest doors and metres away first.
    public static BagThing Nearest(Func<BagThing, bool> isRight)
    {
        RoomSpot me = At;
        return Bags.Now.State.Things.Where(t => !t.IsCarried && Goods.IsLoot(t.What) && t.What != Good.Coffin && t.At.Room != Home && (t.At.Room == me.Room || House.Now.Way(me.Room, t.At.Room).Count > 0) && isRight(t))
            .OrderBy(t => House.Now.Way(me.Room, t.At.Room).Count).ThenBy(t => t.At.Room).ThenBy(t => t.At.Room == me.Room ? (t.At.At - me.At).sqrMagnitude : 0f).FirstOrDefault();
    }

    // Goes there, opens what it lies in and takes it.
    public async Task<string> Take(int id)
    {
        BagThing thing = Thing(id);
        await Go(thing.At.Room);
        Stash stash = StashOf(thing);
        string name = Goods.Of(thing.What).Name, from = stash == null ? "" : $" from place {stash.Number} ({stash.Kind})";
        if (stash != null && stash.Lid != null && !stash.IsOpen)
        {
            await Click(stash);
            await Until("the lid to open", () => stash.IsOpen, 2f);
            await Wait(0.6f);
        }
        LootThing seen = UnityEngine.Object.FindObjectsByType<LootThing>().FirstOrDefault(t => t.Id == id) ?? throw new Trouble($"the {name} is nowhere to be seen");
        await ShutBefore(seen.transform.position);
        await Click($"the {name}{from}", u => ReferenceEquals(u, seen), seen.GetComponents<Collider>());
        await Until($"the {name} to be in his hands", () => Thing(id).Body == Me, 2f);
        // It bites once: pick it up again.
        if (LifeRules.WillBite(thing))
        {
            await Until($"the {name} to bite", () => Thing(id).HasBitten, 3f);
            await Wait(0.8f);
            return await Take(id);
        }
        await Wait(0.3f);
        return name + from;
    }

    // An open leaf hides what lies behind it, and then a click is for the door. That of the bedroom ends the night.
    async Task ShutBefore(Vector3 thing)
    {
        int room = Here;
        for (int port = 0; port < House.Ports(room); port++)
        {
            Door door = House.Now.DoorOf(room, port);
            if (!House.Now.IsDoorOpen(room, port) || room == Home || House.Now.Behind(room, port, out _) == Home) continue;
            if (!Enumerable.Range(0, door.Leaves.Length).Any(i => IsBeside(door.Leaves[i].position, door.EndOf(i), thing))) continue;
            await ClickDoor(room, port);
            await Until("the door before it to shut", () => door.IsShut, 10f);
        }
    }

    static bool IsBeside(Vector3 hinge, Vector3 end, Vector3 thing)
    {
        Vector3 along = Flat(end - hinge), to = Flat(thing - hinge);
        return (to - along * Mathf.Clamp01(Vector3.Dot(to, along) / along.sqrMagnitude)).magnitude < BehindLeaf;
    }

    // The question that the keys 1, 2 and 3 ask. Without a keyboard there is no public way.
    static void Choose(int slot) => (typeof(Post<BagsState, BagsAsk>).GetMethod("Ask", Hidden) ?? throw new Exception("Post has no Ask any more: change NightHands.")).Invoke(Bags.Now, new object[] { new BagsAsk { What = BagWish.Choose, Which = slot } });

    // Opens the shop, sells one thing and shuts it again.
    public async Task<string> Sell(int id)
    {
        BagThing thing = Thing(id);
        int before = State.Money, coins = BagRules.WorthOf(thing);
        await Click(UnityEngine.Object.FindAnyObjectByType<GeraldFace>());
        await Until("the shop to open", () => ShopPage.IsOpen, 2f);
        Shop.Now.Sell(id);
        await Until("the coins", () => State.Money != before, 10f);
        UnityEngine.Object.FindAnyObjectByType<ShopPage>().Back();
        await Until("the shop to shut", () => !ShopPage.IsOpen && Mine.HasControl, 2f);
        Must(State.Money == before + coins, $"{Goods.Of(thing.What).Name} gave {State.Money - before} coins and not {coins}");
        Must(Thing(id) == null, "what was sold is still there");
        return $"{Goods.Of(thing.What).Name} for {State.Money - before}";
    }

    // ---- What is seen

    // Once around on the spot.
    public async Task<string> LookAround(string picture)
    {
        await Wait(0.5f);
        float begun = Clock, worst = 0f;
        int frames = Time.frameCount;
        while (Clock - begun < 2f)
        {
            Mine.Look(new Vector2(180f * Time.unscaledDeltaTime, 0f));
            await Frame();
            worst = Mathf.Max(worst, Time.unscaledDeltaTime);
        }
        float fps = (Time.frameCount - frames) / (Clock - begun);
        Shoot(picture);
        await Wait(0.2f);
        return $"{fps:0} fps, worst frame {worst * 1000f:0} ms, {House.Now.Rooms.Count(r => r != null && r.IsShown)} rooms drawn";
    }

    // Through every door that is not locked, with a look in every room. A door that does not work is told, and then he is put behind it.
    public async Task Tour()
    {
        House house = House.Now;
        var doors = new List<(int room, int port)>();
        for (int room = 0; room < house.Rooms.Length; room++)
            for (int port = 0; house.Rooms[room] != null && port < House.Ports(room); port++)
                if (!house.IsLocked(room, port) && room != Home && house.Behind(room, port, out _) != Home) doors.Add((room, port));
        var seen = new HashSet<int> { Here };
        await Step($"in {Name(Here)}", () => LookAround(Name(Here)));
        while (doors.Count > 0)
        {
            (int room, int port) = doors.OrderBy(d => house.Way(Here, d.room).Count).ThenBy(d => seen.Contains(house.Behind(d.room, d.port, out _))).First();
            int behind = house.Behind(room, port, out int own);
            bool isNew = seen.Add(behind);
            await Step($"door {NameOf(room, port)} to {Name(behind)}", async () =>
            {
                await Go(room);
                await Through(room, port);
                return isNew ? await LookAround(Name(behind)) : "through";
            });
            if (Here != behind) house.Bring(Inside(behind));
            doors.Remove((room, port));
            doors.Remove((behind, own));
        }
    }
}
#endif
