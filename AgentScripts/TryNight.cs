using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

// Plays the last part of the dinner on foot, alone with the body of the computer: through the corridors, goodnight, to bed, the dream, on to the cellar. Scene Dinner.
public static class TryNight
{
    const string Name = "night", Home = "Dinner";

    static Dinner dinner;

    static DinnerStep Step => (DinnerStep)dinner.State.Step;
    static DinnerState Now => dinner.Table.State;
    static Door Corridor => dinner.WayDoors[1];
    static Door Bedroom => dinner.WayDoors[3];

    static string Told() => $"step {Step}, held {dinner.State.IsHeld}, quiet {dinner.IsQuiet}, seats {Now.Seats[0]} {Now.Seats[1]}, crack {Now.Crack}, weary {Now.Weary:0.0}, dream {Now.Scene}, "
        + $"door of the friends open {dinner.FriendsDoor.Now.IsOpen} swung {dinner.FriendsDoor.Swung:0.00} somebody in it {dinner.FriendsDoor.IsSomebodyIn()}, tourist {dinner.Tourist.transform.position:F1}, bro {dinner.Bro.transform.position:F1}";

    static void Watch() { }

    static async Task Play()
    {
        await Until("the dinner begins", 20f, () => (dinner = Object.FindAnyObjectByType<Dinner>()) != null && dinner.Table.Rules != null && NetStage.Now != null);
        await Pause(4f);
        dinner.Jump(DinnerStep.WayBack);
        await Pause(2.5f);
        await Until("control with the key at the door of the hall", 12f, () => Me.HasControl && !dinner.HallDoor.Now.IsLocked);
        await Shot("way back, at the door of the hall", dinner.HallDoor.transform.position + Vector3.up * 1.4f);

        await Through("the door of the hall", dinner.HallDoor);
        Vector3 face = dinner.Aunt.position;
        await Walk("the portrait of the aunt", OnLine(dinner.HallDoor, Corridor, face), isEnough: () => (Me.transform.position - face).magnitude < 2.8f);
        await Shot("at the aunt", face);
        await Pause(5f, () => face);
        await Through("the door in the corridor", Corridor);

        Vector3 middle = OnLine(Corridor, Bedroom, dinner.BroAtDoor.position), back = (Corridor.transform.position - Bedroom.transform.position).normalized;
        await Walk("the friends at their door", middle + back * 1.8f);
        await Until("step Goodnight", 30f, () => Step >= DinnerStep.Goodnight);
        await Pause(3f, () => dinner.Bro.transform.position + Vector3.up * 1.6f);
        await Shot("goodnight", dinner.Bro.transform.position + Vector3.up * 1.6f);
        await Until("the friends are in, their door is shut and step Sleep comes", 80f, () => Step >= DinnerStep.Sleep, () => dinner.FriendsDoor.transform.position + Vector3.up * 1.5f);
        await Shot("sleep", dinner.FriendsDoor.transform.position + Vector3.up * 1.5f);

        Vector3 door = dinner.FriendsDoor.transform.position;
        // Nobody has to look, so the night goes on without it.
        try
        {
            await Walk("the crack", door + (middle - door).normalized * 1.3f, within: 0.4f);
            await Until("the door of the friends stands on a crack", 10f, () => dinner.FriendsDoor.Swung > 0f);
            await Use("the crack", Thing(DinnerUse.Crack), "Look inside");
            await Pause(1.5f);
        }
        catch (Hung wrong)
        {
            Note("NOT DONE: " + wrong.Message);
        }
        Note($"crack is {Now.Crack}, should be 2");
        await Shot("at the crack");

        await Walk("the middle of the corridor", middle);
        await Through("the door of the bedroom", Bedroom);
        DinnerThing bed = Thing(DinnerUse.BedLeft);
        await Shot("the bedroom", bed.transform.position);
        await Walk("the end of the bed", bed.transform.parent.TransformPoint(new Vector3(-0.6f, 0f, 0.95f)));
        await Use("the bed", bed, "Lie down");
        await Until("the bed takes me", 4f, () => System.Array.Exists(Now.Seats, s => s >= 0));
        await Pause(2f);
        await Shot("in bed");
        await Until("both in bed", 50f, () => Now.Seats[0] >= 0 && Now.Seats[1] >= 0);
        await Until("step Drugged", 40f, () => Step >= DinnerStep.Drugged);
        for (int i = 0; i < DinnerScreen.SceneTimes.Length; i++)
        {
            int part = i;
            await Until($"part {part} of the dream", 25f, () => IsGone || Now.Scene >= part);
            if (IsGone) break;
            await Pause(1.2f);
            if (!IsGone) await Shot("dream " + part);
        }
        await Until("scene Cellar", 30f, () => SceneNow == "Cellar");
    }

    static DinnerThing Thing(DinnerUse kind)
    {
        DinnerThing thing = System.Array.Find(Object.FindObjectsByType<DinnerThing>(FindObjectsInactive.Include), t => t.Kind == kind);
        return thing != null ? thing : throw new Hung("no thing for " + kind);
    }

    // The place in the middle of the corridor between two doors that is closest to something.
    static Vector3 OnLine(Door from, Door to, Vector3 at)
    {
        Vector3 a = from.transform.position, way = to.transform.position - a, off = at - a;
        way.y = off.y = 0f;
        return a + Vector3.Project(off, way);
    }

    static async Task Through(string what, Door door)
    {
        Vector3 at = door.transform.position, way = door.transform.forward * Mathf.Sign(Vector3.Dot(door.transform.forward, at - Me.transform.position));
        await Walk(what, at - way * 1.4f);
        if (!door.Now.IsOpen) await Use(what, door, "Open");
        await Until(what + " swings open", 12f, () => door.Swung > 0.95f, () => at + Vector3.up * 1.5f);
        await Walk("behind " + what, at + way * 1.4f);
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
