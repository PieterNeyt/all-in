using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

// Plays the kitchen and the comfort room as the big one, with the computer as the thin one. Whoever is caught is helped, and then it goes on. Scene Below.
public static class TryBelow
{
    const string Name = "below", Home = "Below";

    class Caught : System.Exception { }

    static BelowGame game;
    static readonly List<Vector3> way = new List<Vector3>();
    static BelowStep shown;
    static bool isHelping;
    static int caught;

    static BelowState Now => game.State;
    static Vector3 Thin => NetStage.Now.Bodies[BelowLook.Thin].transform.position;
    static Vector3 Host => game.Story.HostBody.position + Vector3.up * 1.6f;
    static Vector3 At(int place) => BelowMap.Places[place];

    static string Told() => $"step {Now.Step}, key {Now.HasKey}, cleaver {Now.CleaverBy}, cold by {Now.ColdBy} open {Now.Cold:0.0}, shut in {Now.IsShutIn}, plate {Now.IsPlateDown}, A {Now.IsPulledA} B {Now.IsPulledB} press {Now.Press:0.0}, occupied {Now.IsOccupied}, lid {Now.IsLidShut}, "
        + $"coming {Now.IsComing}, host here {game.Story.State.IsHostHere} does {Now.Work} at {Host:F1}, alarm {Now.Alarm}, bound {Now.Bound[0].By} {Now.Bound[1].By}, computer goes to {(game.Rules == null ? "-" : game.Rules.Errand.ToString())}, caught {caught} times";

    static bool IsUp(int body) => Now.Bound[body].By == BelowHold.None && NetStage.Now.Hurts[body].CanStand;

    static void Watch()
    {
        if (!isHelping && !IsGone && game != null && game.Rules != null && !(IsUp(0) && IsUp(1))) throw new Caught();
    }

    static async Task Play()
    {
        (game, isHelping, caught, shown) = (null, false, 0, BelowStep.Gone);
        await Until("the kitchen begins", 25f, () => (game = Object.FindAnyObjectByType<BelowGame>()) != null && game.Rules != null && NetStage.Now != null && Me.HasControl);
        while (!IsGone && Now.Step != BelowStep.Gone)
        {
            bool isCaught = false;
            try
            {
                if (Now.Step != shown)
                {
                    shown = Now.Step;
                    await Shot("step " + shown);
                }
                await Next();
            }
            catch (Caught)
            {
                isCaught = true;
            }
            if (!isCaught) continue;
            isHelping = true;
            caught++;
            await Help();
            isHelping = false;
        }
        await Until("scene Escape", 15f, () => SceneNow == "Escape");
    }

    // One piece of the way, worked out from the state alone, so that it can begin again after somebody was caught.
    static Task Next()
    {
        isLow = false;
        switch (Now.Step)
        {
            case BelowStep.Kitchen: return Now.CleaverBy < 0 ? Cleaver() : !Now.HasKey ? Key() : Unlock();
            case BelowStep.Tool: return Tool();
            case BelowStep.First: return First();
            case BelowStep.Second: return Second();
            case BelowStep.Maiden: return Now.IsLidShut ? Hide() : Lid();
            default: return Out();
        }
    }

    // Behind his back, while he stirs.
    static async Task Cleaver()
    {
        await Go("the south side of the block", BelowMap.BlockSouth);
        await Walk("the block", new Vector3(-0.9f, 0f, -1.35f));
        await Until("he does not chop", 25f, () => Now.Work != BelowWork.Chop, () => Host);
        await Use("the cleaver", Thing(BelowUse.Cleaver), "Borrow the cleaver");
        await Until("I have the cleaver", 1f, () => Now.CleaverBy == BelowLook.Big);
        await Shot("the cleaver, and he", Host);
    }

    static async Task Key()
    {
        await Go("the cold door", BelowMap.ColdDoor);
        await Use("the cold door", Thing(BelowUse.Cold), "Hold it open");
        await Until("I hold the cold door", 1f, () => Now.ColdBy == BelowLook.Big);
        await Pause(1.5f);
        await Shot("the cold store is open", Thing(BelowUse.Key).transform.position);
        await Until("the thin one takes the key", 30f, () => Now.HasKey || Now.ColdBy != BelowLook.Big, () => Thin + Vector3.up * 1.4f);
        if (!Now.HasKey) return;
        await Shot("he has the key", Thin + Vector3.up * 1.4f);
        await Until("the thin one comes out of the cold", 15f, () => !BelowLook.IsInCold(Thin) || Now.ColdBy != BelowLook.Big, () => Thin + Vector3.up * 1.4f);
    }

    static async Task Unlock()
    {
        await Go("the door to the comfort room", BelowMap.NextDoor);
        await Use("the door to the comfort room", Thing(BelowUse.Door), "Unlock");
        await Until("step Tool", 1f, () => Now.Step == BelowStep.Tool);
    }

    static async Task Tool()
    {
        if (!Now.IsShutIn)
        {
            await Until("the door to the comfort room swings open", 12f, () => game.Story.ComfortDoor.Swung > 0.9f, () => At(BelowMap.In) + Vector3.up * 1.5f);
            await Walk("inside the comfort room", At(BelowMap.In));
            await Walk("the corner of the comfort room", At(BelowMap.Corner));
            await Until("both are in and it is shut", 25f, () => Now.IsShutIn, () => At(BelowMap.In) + Vector3.up * 1.5f);
            await Shot("shut in", At(BelowMap.Centre) + Vector3.up * 1.5f);
        }
        await Go("the wall with the tools", BelowMap.Tool);
        await Use("the empty hook", Thing(BelowUse.Tool), "Hang it back");
        await Until("step First", 1f, () => Now.Step == BelowStep.First);
    }

    static async Task First()
    {
        await Cross(true);
        await Walk("the plate", At(BelowMap.Plate) + new Vector3(-0.15f, 0f, 0.25f), within: 0.2f);
        await Until("the plate goes down", 1f, () => Now.IsPlateDown);
        await Shot("on the plate", At(BelowMap.Alcove) + Vector3.up * 1.2f);
        await Until("the thin one pulls lever A", 40f, () => Now.IsPulledA, () => At(BelowMap.Alcove) + Vector3.up * 1.2f);
        await Shot("lever A is down, the press comes", At(BelowMap.LeverA) + Vector3.up * 1.5f);
        await Use("lever B", Thing(BelowUse.LeverB), "Pull");
        await Until("step Second", 1f, () => Now.Step == BelowStep.Second);
    }

    static async Task Second()
    {
        await Cross(false);
        await Go("before the press", BelowMap.Alcove);
        await Until("the press is down", 12f, () => Now.Press >= 1f);
        isLow = true;
        await Pause(0.7f);
        await Walk("lever A below the press", At(BelowMap.LeverA), within: 0.3f);
        await Shot("below the press", At(BelowMap.LeverA) + new Vector3(0.7f, 1f, 0f));
        await Until("the thin one waits at lever B", 40f, () => Flat(Thin, At(BelowMap.LeverB)) < 0.55f);
        await Pause(0.8f);
        for (int i = 0; i < 3 && Now.Step == BelowStep.Second; i++)
        {
            await Use("lever A", Thing(BelowUse.LeverA), "Pull");
            for (float t = Time.time + 4f; Time.time < t && Now.IsPulledA;) await Frame();
        }
        await Until("both levers together, step Maiden", 1f, () => Now.Step == BelowStep.Maiden);
    }

    static async Task Lid()
    {
        if (BelowMap.Nearest(Me.transform.position) == BelowMap.LeverA)
        {
            isLow = true;
            await Walk("out from below the press", At(BelowMap.Alcove));
            isLow = false;
        }
        await Go("the maiden", BelowMap.Maiden);
        await Until("the thin one steps into the maiden", 35f, () => Now.IsOccupied, () => At(BelowMap.InMaiden) + Vector3.up * 1.4f);
        await Shot("he stands in the maiden", At(BelowMap.InMaiden) + Vector3.up * 1.4f);
        await Use("the lid", Thing(BelowUse.Lid), "Shut it");
        await Until("the lid is shut", 1f, () => Now.IsLidShut);
    }

    static async Task Hide()
    {
        await Go("behind the desk", BelowMap.BehindDesk, true);
        isLow = true;
        await Pause(1f);
        Note($"hidden behind the desk: {game.Rules.IsHidden(BelowLook.Big)}");
        await Until("the host comes for the maiden", 25f, () => game.Story.State.IsHostHere || !Now.IsLidShut, () => At(BelowMap.Maiden) + Vector3.up * 1.4f);
        await Pause(3f);
        await Shot("he visits, seen from behind the desk", Host);
        await Until("the host leaves again", 90f, () => !Now.IsLidShut, () => Host);
    }

    static async Task Out()
    {
        await Go("the door out", BelowMap.Out);
        await Until("the door out swings open", 12f, () => game.Story.OutDoor.Swung > 0.9f, () => game.Story.OutDoor.transform.position + Vector3.up * 1.5f);
        await Shot("the way out", game.Story.OutDoor.transform.position + Vector3.up * 1.5f);
        await Walk("through the door out", new Vector3(BelowMap.Comfort.x + 8.2f, 0f, At(BelowMap.Out).z), within: 0.1f, isEnough: () => Now.Step == BelowStep.Gone);
        await Until("step Gone", 15f, () => IsGone || Now.Step == BelowStep.Gone);
    }

    // Past the blade, at a moment that leaves time for the whole way over.
    static async Task Cross(bool isThere)
    {
        float blade = BelowMap.Comfort.z + 3.2f;
        Vector3 from = At(isThere ? BelowMap.BladeFrom : BelowMap.BladeTo), to = At(isThere ? BelowMap.BladeTo : BelowMap.BladeFrom), middle = new Vector3(from.x, 0f, blade);
        // East of the alcove, the far side of the blade is where the plate is.
        bool isFar = Me.transform.position.z > blade && Me.transform.position.x > from.x - 3.2f;
        if (isFar == isThere) return;
        if (isThere) await Go("before the blade", BelowMap.BladeFrom);
        else await Walk("before the blade", from);
        await Shot("before the blade", middle + Vector3.up * 1.2f);
        await Face(to + Vector3.up * 1.4f);
        bool isFree()
        {
            for (float ahead = 0.15f; ahead < 1.3f; ahead += 0.05f) if (BelowLook.IsStruck(Now.Clock + ahead, middle, Me.Physique.Radius + 0.15f)) return false;
            return true;
        }
        await Until("the blade leaves time to pass", 12f, isFree);
        int cuts = Now.Cuts;
        await Walk("past the blade", to, true, 0.35f);
        if (Now.Cuts > cuts) Note($"the blade cut {Now.Cuts - cuts} times");
    }

    // The game gives me the body that can still walk. That one helps the other, and then I go back into the big one.
    static async Task Help()
    {
        isLow = false;
        await Shot($"caught: {Now.Bound[0].By} {Now.Bound[1].By}, hurt {NetStage.Now.Hurts[0].State.Now} {NetStage.Now.Hurts[1].State.Now}");
        for (float t = Time.time + 75f; !(IsUp(0) && IsUp(1));)
        {
            if (Time.time > t) throw new Hung("helping the one who hangs or lies, 75 s");
            await Frame();
            int me = System.Array.IndexOf(NetStage.Now.Bodies, Me), other = 1 - me;
            if (!IsUp(me) || !Me.HasControl || NetStage.Now.Hurts[other].State.Now == HurtState.Phase.Down) continue;
            Transform body = NetStage.Now.Bodies[other].transform;
            bool isRack = Now.Bound[other].By == BelowHold.Rack;
            if (Flat(Me.transform.position, body.position) > 1.7f)
            {
                // What hangs moves on, so one piece of the way at a time.
                BelowMap.Find(Me.transform.position, isRack ? BelowMap.Wheel : BelowMap.Nearest(body.position), way);
                way.RemoveAll(p => Flat(p, Me.transform.position) < 0.4f);
                await Walk("the one who needs help", way.Count > 0 ? way[0] : body.position, true, 0.35f, () => IsUp(other) || Flat(Me.transform.position, body.position) < 1.4f);
            }
            if (!IsUp(other)) await Loosen(body, isRack);
        }
        await Shot("both are up again", NetStage.Now.Other.Eye.position);
        if (NetStage.Now.Bodies[BelowLook.Big] != Me) NetStage.Now.Partner.Change();
        await Until("control as the big one", 3f, () => Me == NetStage.Now.Bodies[BelowLook.Big] && Me.HasControl);
    }

    // Whatever of the other one, of the rack or of the chair can be touched from here.
    static async Task Loosen(Transform body, bool isRack)
    {
        var things = new List<Component> { body.GetComponent<BelowFriend>() };
        if (isRack) things.AddRange(System.Array.FindAll(Object.FindObjectsByType<BelowThing>(), t => t.What == BelowUse.Free));
        else things.AddRange(Object.FindObjectsByType<BelowSeat>());
        foreach (Component thing in things)
        {
            if (thing == null) continue;
            foreach (Vector3 at in Aims(thing))
            {
                if (Vector3.Distance(at, Me.Eye.position) > Arm + 0.6f) continue;
                await Face(at);
                if (IsGone || Aimed() != thing) continue;
                touch.Invoke(Me, new object[] { false });
                if (Me.Hint.text == "" || Me.Hint.text == "Too high") continue;
                Note($"helps: \"{Me.Hint.text}\"");
                touch.Invoke(Me, new object[] { true });
                await Pause(0.5f);
                return;
            }
        }
    }

    static async Task Go(string what, int place, bool runs = false)
    {
        BelowMap.Find(Me.transform.position, place, way);
        await Follow(what, new List<Vector3>(way), runs);
    }

    static BelowThing Thing(BelowUse what)
    {
        BelowThing best = null;
        foreach (BelowThing thing in Object.FindObjectsByType<BelowThing>(FindObjectsInactive.Include))
            if (thing.What == what && (best == null || (thing.transform.position - Me.transform.position).sqrMagnitude < (best.transform.position - Me.transform.position).sqrMagnitude)) best = thing;
        return best != null ? best : throw new Hung("no thing for " + what);
    }

    // ---- Playing by hand: the same in TryNight, TryCellar and TryBelow, because each of them is run on its own

    class Hung : System.Exception
    {
        public Hung(string where) : base(where) { }
    }

    // Under four minutes in real time.
    const float Limit = 230f, Arm = 2.2f;
    static readonly MethodInfo touch = typeof(Player).GetMethod("Touch", BindingFlags.Instance | BindingFlags.NonPublic);

    static StringBuilder log;
    static Player walked;
    static int shots;
    static float began;
    static bool isLow;

    static Player Me => NetStage.Now.Me;
    static string SceneNow => SceneManager.GetActiveScene().name;
    static bool IsGone => NetStage.Now == null || SceneNow != Home;
    static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
    static void Note(string words) => log.AppendLine($"{Time.realtimeSinceStartup - began:0} s: {words}");

    public static async Task<string> Run()
    {
        (log, walked, shots, began, isLow) = (new StringBuilder(), null, 0, Time.realtimeSinceStartup, false);
        try
        {
            await Play();
            Note("played to the end, now in " + SceneNow);
        }
        catch (System.Exception wrong)
        {
            Note(wrong is Hung ? "HUNG at: " + wrong.Message : "ERROR " + wrong);
            Note(Everything());
            Picture("where it stopped");
            for (int i = 0; i < 3; i++) await Task.Yield();
        }
        if (walked != null) walked.enabled = true;
        return log.ToString();
    }

    static string Everything()
    {
        if (IsGone) return "in " + SceneNow;
        string body(Player p) => $"{p.Who} at {p.transform.position:F2} turned {p.transform.eulerAngles.y:0}, control {p.HasControl}, seated {p.Seated:0.0}, hurt {(p.Hurt == null ? "-" : p.Hurt.State.Now.ToString())}";
        return $"{body(Me)}, dot says \"{Me.Hint.text}\"; {body(NetStage.Now.Other)}; {Told()}";
    }

    static void Picture(string words)
    {
        Note($"{Name}_{shots:00}: {words}");
        ScreenCapture.CaptureScreenshot($"Temp/Shots/{Name}_{shots++:00}.png");
    }

    static async Task Shot(string words, Vector3? at = null)
    {
        if (at != null) await Face(at.Value);
        Picture(words);
        // Taken at the end of a frame.
        await Frame();
        await Frame();
    }

    // Every wait goes through here. The keyboard of the played body is off, so that it is moved once a frame.
    static async Task Frame(Vector2 steer = default, bool runs = false)
    {
        await Task.Yield();
        if (Time.realtimeSinceStartup - began > Limit) throw new Hung($"the {Limit:0} s for the whole trial are over");
        Player now = NetStage.Now == null ? null : NetStage.Now.Me;
        if (now != walked)
        {
            if (walked != null) walked.enabled = true;
            walked = now;
            if (walked != null) walked.enabled = false;
        }
        if (now == null) return;
        Watch();
        if (now.HasControl) now.Move(steer, runs, isLow, Time.deltaTime);
    }

    static async Task Pause(float seconds, System.Func<Vector3> at = null)
    {
        for (float t = Time.time + seconds; Time.time < t && !IsGone;)
        {
            if (at != null) Turn(at(), 120f);
            await Frame();
        }
    }

    static async Task Until(string what, float seconds, System.Func<bool> isDone, System.Func<Vector3> at = null)
    {
        for (float t = Time.time + seconds; !isDone();)
        {
            if (Time.time > t) throw new Hung($"{what}, waited {seconds:0} s");
            if (at != null && !IsGone) Turn(at(), 120f);
            await Frame();
        }
    }

    // True when it already looks there.
    static bool Turn(Vector3 at, float speed = 280f)
    {
        Player me = Me;
        if (!me.HasControl) return false;
        Vector3 way = at - me.Eye.position;
        float side = Mathf.DeltaAngle(me.transform.eulerAngles.y, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
        float up = Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg - me.State.Up, most = speed * Time.deltaTime;
        me.Look(new Vector2(Mathf.Clamp(side, -most, most), Mathf.Clamp(up, -most, most)));
        return Mathf.Abs(side) + Mathf.Abs(up) < 1f;
    }

    static async Task Face(Vector3 at)
    {
        for (float t = Time.time + 1.5f; Time.time < t && !IsGone && !Turn(at);) await Frame();
    }

    static async Task Walk(string what, Vector3 to, bool runs = false, float within = 0.25f, System.Func<bool> isEnough = null)
    {
        float until = Time.time + Flat(to, Me.transform.position) * (isLow ? 1.7f : 0.9f) + 10f, sinceMoved = 0f;
        Vector3 last = Me.transform.position;
        int asides = 0;
        while (!IsGone && (isEnough == null || !isEnough()))
        {
            Vector3 way = to - Me.transform.position;
            way.y = 0f;
            if (way.magnitude < within) return;
            if (Time.time > until) throw new Hung($"walking to {what} {to:F2}, still {way.magnitude:0.0} m away, before it is {Ahead(way)}");
            if (way.magnitude > 0.5f) Turn(new Vector3(to.x, Me.Eye.position.y, to.z));
            Vector3 own = Me.transform.InverseTransformDirection(way.normalized) * Mathf.Clamp01(way.magnitude * 2f + 0.2f);
            await Frame(new Vector2(own.x, own.z), runs);
            if (IsGone) return;
            sinceMoved = Me.HasControl ? sinceMoved + Time.deltaTime : 0f;
            if (Flat(last, Me.transform.position) > 0.25f) (last, sinceMoved) = (Me.transform.position, 0f);
            if (sinceMoved < 1.6f) continue;
            if (++asides > 4) throw new Hung($"walking to {what} {to:F2}, stuck {way.magnitude:0.0} m before it on {Ahead(way)}");
            Note($"stuck on the way to {what} at {Me.transform.position:F2} on {Ahead(way)}, steps aside");
            for (float t = Time.time + 0.6f; Time.time < t && !IsGone;) await Frame(new Vector2(asides % 2 == 0 ? -1f : 1f, -0.3f));
            sinceMoved = 0f;
        }
    }

    static async Task Follow(string what, List<Vector3> way, bool runs = false)
    {
        for (int i = 0; i < way.Count; i++) await Walk($"{what} ({i + 1} of {way.Count})", way[i], runs, i < way.Count - 1 ? 0.35f : 0.25f);
    }

    static string Ahead(Vector3 way)
    {
        for (float high = 0.4f; high < 1.6f; high += 0.5f)
            if (Physics.SphereCast(Me.transform.position + Vector3.up * high, 0.2f, way.normalized, out RaycastHit hit, 1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return $"{hit.collider.name} of {hit.collider.transform.root.name}";
        return "nothing";
    }

    static Component Aimed() => Physics.Raycast(Me.Eye.position, Me.Eye.forward, out RaycastHit hit, Arm, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.collider.GetComponentInParent<IUsable>() as Component : null;

    // The middle of everything of it that can be touched, and a few points around it.
    static List<Vector3> Aims(Component thing)
    {
        var all = new List<Vector3>();
        foreach (Collider part in thing.GetComponentsInChildren<Collider>())
        {
            if (!part.enabled || part.isTrigger || part.GetComponentInParent<IUsable>() as Component != thing) continue;
            Bounds box = part.bounds;
            foreach (Vector3 off in new[] { Vector3.zero, Vector3.up, Vector3.down, Vector3.right, Vector3.left, Vector3.forward, Vector3.back }) all.Add(box.center + Vector3.Scale(box.extents, off) * 0.7f);
        }
        return all;
    }

    // Looks at it, waits until the dot says the right words, and presses.
    static async Task Use(string what, Component thing, string words = null, float seconds = 8f)
    {
        string seen = "nothing";
        for (float t = Time.time + seconds; Time.time < t;)
        {
            await Frame();
            if (IsGone) return;
            foreach (Vector3 at in Aims(thing))
            {
                await Face(at);
                if (IsGone) return;
                Component hit = Aimed();
                if (hit == null) continue;
                touch.Invoke(Me, new object[] { false });
                seen = $"{hit.name} \"{Me.Hint.text}\"";
                if (hit != thing || words != null && Me.Hint.text != words) continue;
                Note($"{what}: \"{Me.Hint.text}\"");
                touch.Invoke(Me, new object[] { true });
                await Frame();
                await Frame();
                return;
            }
        }
        throw new Hung($"{what}: wanted {(words == null ? "anything" : $"\"{words}\"")} on {thing.name}, {Aims(thing).Count} points to touch, last seen {seen}, {seconds:0} s");
    }
}
