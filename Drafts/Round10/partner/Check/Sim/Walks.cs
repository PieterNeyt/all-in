using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using UnityEngine;

// What Unity calls by itself.
public static class Life
{
    static readonly Dictionary<(Type, string), MethodInfo> known = new Dictionary<(Type, string), MethodInfo>();
    static void Call(object who, string what)
    {
        if (who == null) return;
        if (!known.TryGetValue((who.GetType(), what), out MethodInfo method)) known[(who.GetType(), what)] = method = who.GetType().GetMethod(what, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
        method?.Invoke(who, null);
    }
    public static void Wake(object who) => Call(who, "Awake");
    public static void Start(object who) { Call(who, "OnEnable"); Call(who, "Start"); }
    public static void Update(object who) => Call(who, "Update");
    public static void Late(object who) => Call(who, "LateUpdate");
    public static Action Of(object who, string what) => (Action)Delegate.CreateDelegate(typeof(Action), who, who.GetType().GetMethod(what, BindingFlags.Instance | BindingFlags.NonPublic));
}

// Somebody who plays: strolls, runs, turns back, stands and looks, spins, stands in a doorway, walks backwards, and goes from room to room.
public class Leader
{
    enum What { Walk, Stand, Spin, Doorway, Through }

    readonly Player body;
    readonly World world;
    readonly System.Random dice;
    readonly List<Vector3> way = new List<Vector3>();
    What what = What.Stand;
    float left = 1.5f, turnTo, upTo, yawSpeed, untilGlance, glance, spin, turnsBackIn = -1f, waiting, pressed;
    bool isRunning, isBackwards;
    int port, stage;
    SimRoom room;
    public bool IsStanding => what == What.Stand;
    public string Doing => what + (isRunning ? " run" : "");

    public Leader(Player body, World world, System.Random dice) => (this.body, this.world, this.dice, room) = (body, world, dice, world.Here);

    float Between(float a, float b) => a + (b - a) * (float)dice.NextDouble();
    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    bool Somewhere(SimRoom inside, out Vector3 place)
    {
        for (int i = 0; i < 200; i++)
        {
            Vector3 local = new Vector3(Between(inside.Low.x, inside.High.x), dice.Next(3) == 0 ? 5.4f : 0f, Between(inside.Low.z, inside.High.z));
            if (inside.Ground.Stands(inside.Root.TransformPoint(local), 0.4f, out place)) return true;
        }
        place = Vector3.zero;
        return false;
    }

    void Choose()
    {
        way.Clear();
        (isRunning, isBackwards, turnsBackIn) = (dice.Next(100) < 35, false, -1f);
        Vector3 me = body.transform.position;
        int roll = dice.Next(100);
        if (roll < 34 && world.State.Port < 0)
        {
            // Through a door, now and then to stand in it.
            room = world.Here;
            var doors = Enumerable.Range(0, room.Ports.Count).Where(p => world.Leads(room.Number, p)).ToList();
            if (doors.Count > 0)
            {
                port = doors[dice.Next(doors.Count)];
                Transform at = room.Ports[port];
                if (room.Ground.Route(me, at.TransformPoint(0f, 0f, -1.9f), way)) { (what, stage, waiting) = (dice.Next(100) < 25 ? What.Doorway : What.Through, 0, 0f); return; }
                way.Clear();
            }
        }
        if (roll < 70)
        {
            if (Somewhere(room, out Vector3 to) && room.Ground.Route(me, to, way))
            {
                what = What.Walk;
                if (dice.Next(100) < 25) turnsBackIn = Between(0.6f, 2.5f);
                isBackwards = dice.Next(100) < 8;
                return;
            }
        }
        if (roll < 78) { (what, left, spin) = (What.Spin, Between(0.8f, 2f), dice.Next(2) == 0 ? 330f : -330f); return; }
        (what, left, turnTo, upTo) = (What.Stand, dice.Next(4) == 0 ? Between(6f, 12f) : Between(0.8f, 5f), body.transform.eulerAngles.y + Between(-120f, 120f), Between(-25f, 15f));
    }

    public void Step(float delta)
    {
        // Keep to the room the feet are in.
        if (world.State.Port < 0) room = world.Here;
        Vector3 me = body.transform.position;
        Vector2 steer = Vector2.zero;
        bool isWalking = false;
        left -= delta;
        while (way.Count > 0 && Flat(way[0] - me).magnitude < 0.22f) way.RemoveAt(0);
        switch (what)
        {
            case What.Stand:
                if (left <= 0f) Choose();
                break;
            case What.Spin:
                body.Look(new Vector2(spin * delta, 0f));
                turnTo = body.transform.eulerAngles.y;
                if (left <= 0f) Choose();
                break;
            case What.Walk:
                turnsBackIn -= delta;
                if (turnsBackIn < 0f && turnsBackIn > -delta * 1.5f && Somewhere(room, out Vector3 back))
                {
                    var other = new List<Vector3>();
                    if (room.Ground.Route(me, back, other)) { way.Clear(); way.AddRange(other); }
                }
                isWalking = true;
                break;
            case What.Through:
            case What.Doorway:
                PassDoor(delta, me, ref isWalking);
                break;
        }
        if (isWalking)
        {
            if (way.Count == 0) { Choose(); if (what == What.Walk || way.Count > 0) { } else { body.Move(Vector2.zero, false, false, delta); return; } }
            waiting = body.Speed.magnitude < 0.2f ? waiting + delta : 0f;
            if (waiting > 1.5f) { waiting = 0f; way.Clear(); (what, left) = (What.Stand, 0.5f); }
        }
        if (way.Count > 0 && isWalking)
        {
            Vector3 to = Flat(way[0] - me).normalized;
            untilGlance -= delta;
            if (untilGlance < 0f) (untilGlance, glance) = (Between(0.7f, 3f), dice.Next(3) == 0 ? Between(-60f, 60f) : 0f);
            turnTo = Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg + glance + (isBackwards ? 180f : 0f);
            Vector3 mine = body.transform.InverseTransformDirection(to);
            steer = new Vector2(mine.x, mine.z);
        }
        float now = body.transform.eulerAngles.y, up = body.State.Up;
        if (what != What.Spin) body.Look(new Vector2(Mathf.SmoothDampAngle(now, turnTo, ref yawSpeed, 0.09f, 700f, delta) - now, (upTo - up) * 4f * delta));
        body.Move(steer, isRunning, false, delta);
    }

    void PassDoor(float delta, Vector3 me, ref bool isWalking)
    {
        Transform at = room.Ports[port];
        if (stage == 0)
        {
            isWalking = way.Count > 0;
            if (Flat(at.TransformPoint(0f, 0f, -1.9f) - me).magnitude > 1.1f && way.Count > 0) return;
            // Like a hand on the door while walking up to it.
            if (world.State.Port < 0) world.Rules.Ask(room.Number, port);
            waiting += delta;
            pressed = waiting > 4f ? 0f : pressed;
            if (waiting > 4f || world.State.Port >= 0 && world.State.Port != port) { Choose(); return; }
            if (world.State.Port != port || !world.Front.Now.IsOpen || world.Front.Swung < 0.35f) { isWalking = false; return; }
            (stage, waiting) = (1, 0f);
            way.Clear();
            way.Add(at.TransformPoint(0f, 0f, what == What.Doorway ? Between(-0.7f, 0.5f) : 1.3f));
            left = Between(2f, 4f);
        }
        if (stage == 1)
        {
            isWalking = true;
            if (way.Count > 0) return;
            if (what == What.Doorway)
            {
                isWalking = false;
                if (left > 0f) return;
                way.Add(at.TransformPoint(0f, 0f, 1.3f));
                what = What.Through;
                isWalking = true;
                return;
            }
            stage = 2;
            room = world.Behind ?? world.Here;
            // Rarely to stand just behind it, mostly on into the room.
            if (dice.Next(100) < 30) { isWalking = false; (what, left, turnTo) = (What.Stand, Between(1f, 4f), body.transform.eulerAngles.y + Between(-90f, 90f)); return; }
            if (Somewhere(room, out Vector3 to) && room.Ground.Route(me, to, way)) { what = What.Walk; return; }
            isWalking = false;
            (what, left) = (What.Stand, 1f);
        }
    }
}

public static class Walks
{
    const float Tight = Chain.Length - Chain.Soft;

    static readonly string[] Sums = { "seconds", "tight", "drag", "far", "gap", "close", "moving", "movingGap", "behind", "front", "view", "sight", "stuck", "stuckLongest", "stops", "shakes", "turn", "faststill", "doors", "doorWait", "doorLate", "holds", "jumps", "seenJumps", "ms", "casts", "bytes", "points", "leaderStuck", "msMost", "hostSeen", "hostLooks", "back", "used", "atThings", "castsMost", "lag", "lagCount", "slow" };

    public static void Main(string[] args)
    {
        string[] lines = System.IO.File.ReadAllLines(args[0]);
        int walks = int.Parse(args[1]);
        if (args.Length > 3 && args[2] == "part") { Part(lines, int.Parse(args[3]), int.Parse(args[4]), walks); return; }
        if (args.Length > 2) { trace = int.Parse(args[2]); Part(lines, trace, 1, 1); return; }
        // Everything static in the scripts wants its own process.
        int many = Math.Max(1, Environment.ProcessorCount / 2);
        var parts = Enumerable.Range(0, many).Select(i => Process.Start(new ProcessStartInfo(Environment.ProcessPath, $"\"{Assembly.GetExecutingAssembly().Location}\" \"{args[0]}\" {walks} part {i} {many}") { RedirectStandardOutput = true })).ToList();
        var all = new Dictionary<string, double>();
        foreach (string text in parts.Select(p => p.StandardOutput.ReadToEndAsync()).ToArray().Select(t => t.Result))
            foreach (string line in text.Split('\n'))
            {
                string[] p = line.Trim().Split('=');
                if (p.Length == 2) { double v = double.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture); all.TryGetValue(p[0], out double was); all[p[0]] = p[0].EndsWith("Most") || p[0].EndsWith("Longest") ? Math.Max(was, v) : was + v; }
                else if (line.Trim() != "") Console.WriteLine(line.Trim());
            }
        double s = all["seconds"], minutes = s / 60.0;
        void Say(string what, FormattableString value) => Console.WriteLine($"{what,-62}{FormattableString.Invariant(value)}");
        Say("walks, minutes", $"{all["walks"]:0}, {minutes:0}");
        Say("chain tight, share of the time", $"{100 * all["tight"] / s:0.00} %");
        Say("  you lose of your speed while you walk", $"{100 * all["drag"] / all["moving"]:0.0} %");
        Say("  seconds in which you are held back by a third or more, per min", $"{all["slow"] / minutes:0.00}");
        Say("further than 2 m", $"{100 * all["far"] / s:0.00} %");
        Say("distance on average, while you walk", $"{all["gap"] / s:0.00} m, {all["movingGap"] / all["moving"]:0.00} m");
        Say("closer than 0.55 m", $"{100 * all["close"] / s:0.0} %");
        Say("in front of you within reach, while you walk", $"{100 * all["front"] / all["moving"]:0.0} %");
        Say("between you and what you stand and look at", $"{100 * all["view"] / Math.Max(1, s - all["moving"]):0.0} %");
        Say("more than a quarter turn beside your view", $"{100 * all["sight"] / s:0.0} %");
        Say("wants to walk and stands still, longest", $"{100 * all["stuck"] / s:0.00} %, {all["stuckLongest"]:0.0} s");
        Say("starts per minute", $"{all["stops"] / minutes:0.0}");
        Say("turns back within a second (shaking), per minute", $"{all["shakes"] / minutes:0.0}");
        Say("head turns faster than 240 degrees a second", $"{100 * all["turn"] / s:0.0} %");
        Say("doors gone through, held open by it alone (average, over 1 s)", $"{all["doors"]:0}, {all["doorWait"] / Math.Max(1, all["doors"]):0.00} s, {100 * all["doorLate"] / Math.Max(1, all["doors"]):0.0} %");
        Say("  after you: through the door this much later", $"{all["lag"] / Math.Max(1, all["lagCount"]):0.00} s");
        Say("put elsewhere per hour, while you could see it", $"{all["jumps"] / minutes * 60:0.0}, {all["seenJumps"] / minutes * 60:0.0}");
        Say("shows something by itself, per minute; touched", $"{all["points"] / minutes:0.00}, {all["used"]:0}");
        Say("host comes in sight: looks at him within 1.5 s", $"{all["hostSeen"]:0}, {100 * all["hostLooks"] / Math.Max(1, all["hostSeen"]):0} %");
        Say("cpu per frame here, casts per frame, most casts", $"{all["ms"] / (s * Rate):0.0000} ms, {all["casts"] / (s * Rate):0.0}, {all["castsMost"]:0}");
        Say("memory per frame", $"{all["bytes"] / (s * Rate):0.0} bytes");
    }

    // Which walks to look at: TELLS=1.
    static readonly bool tells = Environment.GetEnvironmentVariable("TELLS") != null;
    const int Rate = 60;
    const float Length = 60f;
    static int trace = -1;
    static readonly float from = float.Parse(Environment.GetEnvironmentVariable("FROM") ?? "0", System.Globalization.CultureInfo.InvariantCulture);

    // For looking at one walk: sim.sh 1 after <walk>, six seconds after FROM.
    static string Inside(Partner partner)
    {
        const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
        object walk = typeof(Partner).GetField("walk", Hidden)?.GetValue(partner);
        if (walk == null) return "";
        string text = "";
        if (walk.GetType().GetField("trail", Hidden)?.GetValue(walk) is System.Collections.Generic.List<Vector3> crumbs && crumbs.Count > 0) text += $"T{crumbs.Count}:{crumbs[0].x:0.00},{crumbs[0].y:0.00},{crumbs[0].z:0.00} ";
        foreach (string name in new[] { "chosen", "slot", "lane", "hasSpot", "stuck", "lost", "pastLeft" }) if (walk.GetType().GetField(name, Hidden)?.GetValue(walk) is object value) text += value is Vector2 v ? $"{v.x:0.0},{v.y:0.0} " : $"{name[0]}{value:0.0} ";
        return text + (walk.GetType().GetProperty("IsLeaving").GetValue(walk) is true ? "leaving" : "staying");
    }

    static void Part(string[] lines, int first, int step, int walks)
    {
        var world = new World(lines);
        var sums = Sums.ToDictionary(k => k, _ => 0.0);
        int done = 0;
        for (int i = first; i < (trace >= 0 ? first + 1 : walks); i += step)
        {
            try { Walk(world, i, sums); done++; }
            catch (Exception e) { Console.WriteLine($"walk {i}: {e}"); break; }
        }
        Console.WriteLine($"walks={done}");
        foreach (var p in sums) Console.WriteLine(FormattableString.Invariant($"{p.Key}={p.Value}"));
    }

    static Player NewBody(Speaker who)
    {
        var made = new GameObject(who.ToString());
        made.AddComponent<CharacterController>();
        var player = made.AddComponent<Player>();
        player.Who = who;
        player.Eye = new GameObject("Eye").transform;
        player.Eye.SetParent(made.transform, false);
        player.Hint = made.AddComponent<UnityEngine.UI.Text>();
        Life.Wake(player);
        return player;
    }

    static OwnBody Shown(Player player)
    {
        var shown = player.gameObject.AddComponent<OwnBody>();
        Transform Joint(float x, float y) { var t = new GameObject("Joint").transform; t.SetParent(player.transform, false); t.localPosition = new Vector3(x, y, 0f); return t; }
        (shown.Player, shown.Gait) = (player, new Gait { Walker = new Walker { transform = player.transform, Body = Joint(0f, 1f), Arms = new[] { new Walker.Limb { End = Joint(-0.3f, 0.8f), Lower = Joint(-0.3f, 1.1f) }, new Walker.Limb { End = Joint(0.3f, 0.8f), Lower = Joint(0.3f, 1.1f) } } } });
        return shown;
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    static void Walk(World world, int seed, Dictionary<string, double> sum)
    {
        UnityEngine.Object.Everything.RemoveAll(c => !(c is Door));
        var dice = new System.Random(seed * 7919 + 13);
        UnityEngine.Random.Dice = new System.Random(seed);
        int me = seed % 2, start = new[] { 0, 1, 2, 3, 4, 5, 8, 9, 11 }[seed / 2 % 9];
        Player[] bodies = { NewBody(Speaker.Driver), NewBody(Speaker.Nerd) };
        Player you = bodies[me], it = bodies[1 - me];
        Time.time = 0f;
        world.Begin(bodies, start, 18 + seed % 5);
        Vector3 at = Vector3.zero;
        SimRoom room = world.Here;
        foreach (Transform port in room.Ports) if (room.Ground.Stands(port.TransformPoint(0f, 0f, -1.6f), 0.45f, out at)) break;
        you.Place(at + Vector3.up * 0.03f, dice.Next(360), 0f);
        it.Place(at + Vector3.up * 0.03f + Quaternion.Euler(0f, dice.Next(360), 0f) * Vector3.forward * 0.3f, dice.Next(360), 0f);

        var chain = new GameObject("Chain").AddComponent<Chain>();
        (chain.Bodies, chain.Sound) = (new[] { Shown(bodies[0]), Shown(bodies[1]) }, chain.gameObject.AddComponent<AudioSource>());
        Life.Wake(chain);
        var curios = new GameObject("Curios").AddComponent<Curios>();
        curios.All = world.Things.ConvertAll(t => new Curios.Curio { At = t }).ToArray();
        curios.State.Used = new int[curios.All.Length];
        var partner = new GameObject("Partner").AddComponent<Partner>();
        (partner.Bodies, partner.Chain, partner.Me, partner.View) = (bodies, chain, me, partner.gameObject.AddComponent<Camera>());
        NetStage.Now = new NetStage { Bodies = bodies, Partner = partner, Chain = chain };
        Life.Start(partner);
        chain.Attach();
        FieldInfo loose = typeof(Chain).GetField("loose", BindingFlags.Instance | BindingFlags.NonPublic), sinceTug = typeof(Chain).GetField("sinceTug", BindingFlags.Instance | BindingFlags.NonPublic);
        var leader = new Leader(you, world, dice);
        Action step = Life.Of(partner, "Update");
        StoryState story = NetStage.Now.Story.State;

        float tightFor = 0f, closeFor = 0f, wasGap = 0f, delta = 1f / Rate, stuck = 0f, sinceTurn = 9f, hold = 0f, untilHost = 4f + dice.Next(10), sinceHost = 99f, hostClear = 0f, passedAt = -1f;
        bool wasGoing = false, isPassing = false, didLook = true, wasBeyond = false, isLate = false;
        var went = new Vector3[12];
        var watch = new Stopwatch();
        for (int frame = 0; frame < Length * Rate; frame++)
        {
            (Time.time, Time.deltaTime, Time.frameCount) = (Time.time + delta, delta, frame + seed * 100000);
            // The host stands far away for a while.
            untilHost -= delta;
            if (untilHost <= 0f)
            {
                untilHost = story.IsHostHere ? 10f + dice.Next(20) : 6f;
                if (!story.IsHostHere)
                    for (int i = 0; i < 40; i++)
                    {
                        SimRoom here = world.Here;
                        Vector3 local = new Vector3(here.Low.x + (here.High.x - here.Low.x) * (float)dice.NextDouble(), 0f, here.Low.z + (here.High.z - here.Low.z) * (float)dice.NextDouble());
                        if (!here.Ground.Stands(here.Root.TransformPoint(local), 0.4f, out Vector3 spot) || Flat(spot - it.transform.position).magnitude < 5f) continue;
                        (story.IsHostHere, story.HostAt) = (true, spot);
                        (hostClear, didLook) = (0f, true);
                        break;
                    }
                else story.IsHostHere = false;
            }

            Vector3 before = it.transform.position;
            float turnBefore = it.transform.eulerAngles.y;
            long casts = Physics.Casts, bytes = GC.GetAllocatedBytesForCurrentThread();
            watch.Restart();
            step();
            watch.Stop();
            if (frame > 60)
            {
                sum["ms"] += watch.Elapsed.TotalMilliseconds;
                sum["bytes"] += GC.GetAllocatedBytesForCurrentThread() - bytes;
                sum["casts"] += Physics.Casts - casts;
                sum["castsMost"] = Math.Max(sum["castsMost"], Physics.Casts - casts);
            }
            world.Tick(delta);
            leader.Step(delta);
            world.MoveDoors();
            loose.SetValue(chain, Mathf.MoveTowards((float)loose.GetValue(chain), 0f, 0.8f * delta));
            sinceTug.SetValue(chain, (float)sinceTug.GetValue(chain) + delta);

            // ---- What came of it
            Vector3 a = you.transform.position, b = it.transform.position, to = Flat(b - a), speed = it.Speed, yours = you.Speed;
            float gap = to.magnitude, wish = Flat(you.State.Wish).magnitude, ahead = Vector3.Angle(Flat(you.Eye.forward), to);
            bool isMoving = wish > 0.5f, isGoing = speed.magnitude > (wasGoing ? 0.15f : 0.45f);
            void Tell(string k, bool isTrue) { if (tells && isTrue) Console.WriteLine(FormattableString.Invariant($"{k} walk {seed} at {Time.time:0.0} in {world.Here.Name}, {leader.Doing}, {you.Who}")); }
            void Add(string k, double v) => sum[k] += v;
            Add("seconds", delta);
            Add("gap", gap * delta);
            if (gap > Tight) Add("tight", delta);
            tightFor = gap > Tight ? tightFor + delta : 0f;
            Tell("TIGHT", tightFor > 0.6f && tightFor - delta <= 0.6f);
            Tell("FAR", gap > 2f && wasGap <= 2f);
            wasGap = gap;
            if (gap > 2f) Add("far", delta);
            closeFor = gap < 0.55f ? closeFor + delta : 0f;
            Tell("CLOSE", closeFor > 0.4f && closeFor - delta <= 0.4f);
            if (gap < 0.55f) Add("close", delta);
            if (ahead > 90f) Add("sight", delta);
            if (isMoving)
            {
                Add("moving", delta);
                Add("movingGap", gap * delta);
                float held = gap > Tight ? 1f - Mathf.Clamp01(Vector3.Dot(yours, Flat(you.State.Wish).normalized) / wish) : 0f;
                Add("drag", held * delta);
                if (held > 0.33f) Add("slow", delta);
                if (gap < 1.4f && Vector3.Angle(Flat(you.State.Wish), to) < 30f && gap > 0.1f) Add("front", delta);
            }
            else if (gap < 1.6f && ahead < 25f) Add("view", delta);
            bool isStuck = gap > 1.2f && speed.magnitude < 0.12f && (isMoving || gap > Tight) || Flat(it.State.Wish).magnitude > 0.5f && speed.magnitude < 0.12f;
            stuck = isStuck ? stuck + delta : 0f;
            if (stuck > 0.3f) Add("stuck", delta);
            Tell("STUCK", stuck > 1f && stuck - delta <= 1f);
            sum["stuckLongest"] = Math.Max(sum["stuckLongest"], stuck);
            if (isGoing && !wasGoing) Add("stops", 1);
            wasGoing = isGoing;
            sinceTurn += delta;
            if (speed.magnitude > 0.4f)
            {
                if (sinceTurn > 0.2f && went[frame % 12].magnitude > 0.4f && Vector3.Angle(speed, went[frame % 12]) > 110f) { if (sinceTurn < 1f) Add("shakes", 1); Tell("SHAKE", sinceTurn < 1f); sinceTurn = 0f; }
            }
            went[frame % 12] = speed;
            if (Mathf.Abs(Mathf.DeltaAngle(turnBefore, it.transform.eulerAngles.y)) / delta > 240f) Add("turn", delta);
            if ((b - before).magnitude > 0.35f)
            {
                Add("jumps", 1);
                if (Sight.Sees(you.Eye, before) || Sight.Sees(you.Eye, b)) Add("seenJumps", 1);
            }

            // How long the door waits for the computer alone.
            Door front = world.Front;
            if (front != null && front.Now.IsOpen)
            {
                Transform port = world.Here.Ports[world.State.Port];
                float mine = port.InverseTransformPoint(a).z, its = port.InverseTransformPoint(b).z;
                if (mine > 0f && !wasBeyond) (isPassing, hold, passedAt, isLate) = (true, 0f, Time.time, false);
                wasBeyond = mine > 0f;
                if (isPassing && its > 0f && passedAt >= 0f) { Add("lag", Time.time - passedAt); Add("lagCount", 1); passedAt = -1f; }
                bool youIn = Mathf.Abs(mine) < 1.4f;
                if (isPassing && mine > 0f && !youIn && its < 1.35f) hold += delta;
            }
            else
            {
                if (isPassing) { Add("doors", 1); Add("doorWait", hold); if (hold > 1f) Add("doorLate", 1); Tell("DOOR", hold > 1f); }
                (isPassing, wasBeyond) = (false, false);
            }

            // The host.
            if (story.IsHostHere)
            {
                Vector3 head = story.HostAt + Vector3.up * 1.6f;
                bool isClear = !Physics.Linecast(it.Eye.position, head, out RaycastHit hit, 0, QueryTriggerInteraction.Ignore) || hit.collider is CharacterController;
                hostClear = isClear ? hostClear + delta : 0f;
                if (isClear && didLook && hostClear < delta * 1.5f && sinceHost > 14f) { Add("hostSeen", 1); (sinceHost, didLook) = (0f, false); }
                if (!didLook && sinceHost < 1.5f && Vector3.Angle(it.Eye.forward, head - it.Eye.position) < 20f) { Add("hostLooks", 1); didLook = true; }
            }
            sinceHost += delta;

            if (trace >= 0 && frame % 6 == 0 && Time.time > from && Time.time < from + 6f)
            {
                Vector3 local = world.Here.Root.InverseTransformPoint(b), mineLocal = world.Here.Root.InverseTransformPoint(a);
                Console.WriteLine(FormattableString.Invariant($"{Time.time:00.0} {world.Here.Name[..4]} {world.State.Port,2} {leader.Doing,-11} you {mineLocal} v{yours.magnitude:0.0} it {local} v{speed.magnitude:0.0} w{it.State.Wish.magnitude:0.0} gap {gap:0.00} {(stuck > 0.3f ? "STUCK" : "")} {Inside(partner)}"));
            }
        }
        sum["points"] += Pointing.Count;
        sum["used"] += curios.State.Used.Sum();
        Pointing.Count = 0;
    }
}
