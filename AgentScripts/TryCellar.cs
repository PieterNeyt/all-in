using System.Collections.Generic;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

// Plays the whole cellar as the big one, with the computer as the nerd: crate, tongs, lever, lamp, three junctions, once to the left. Scene Cellar.
public static class TryCellar
{
    const string Name = "cellar", Home = "Cellar";

    static CellarGame game;
    static readonly List<Vector3> way = new List<Vector3>();

    static CellarState Now => game.State;
    static Vector3 Nerd => NetStage.Now.Bodies[CellarMap.Nerd].transform.position;

    static string Told() => $"step {Now.Step}, crate {Now.Crate:0.00}, tongs {Now.HasTongs}, squeezed by {Now.SqueezedBy}, lever {Now.IsLeverPulled}, lamp {Now.LampBy}, book shut {Now.IsBookShut}, read {Now.IsRead}, lefts {Now.Lefts}, Gerald {Now.Gerald} at {Now.GeraldAt}, "
        + $"tunnel of me {CellarMap.TunnelOf(Me.transform.position)}, of the nerd {CellarMap.TunnelOf(Nerd)}, he wants {(game.Rules == null ? "-" : game.Rules.Errand.ToString())}, tunnel door open {game.Story.TunnelDoor.Now.IsOpen}";

    static void Watch() { }

    static async Task Play()
    {
        await Until("the cellar begins", 20f, () => (game = Object.FindAnyObjectByType<CellarGame>()) != null && game.Rules != null && NetStage.Now != null);
        await Until("control", 15f, () => Me.HasControl);
        CellarThing crate = Thing(CellarUse.Crate);
        await Shot("awake on the chain", crate.transform.position);

        await Walk("beside the crate", new Vector3(-6.3f, 0f, -5.05f), within: 0.3f);
        for (int i = 0; i < 20 && Now.Crate < 1f; i++)
        {
            float before = Now.Crate;
            await Use("the crate", crate, "Push", 10f);
            await Pause(0.7f);
            if (Now.Crate == before) Note($"push {i + 1} did nothing, crate {before:0.00}, nerd at {Nerd:F1}");
        }
        await Until("the crate is under the tongs", 1f, () => Now.Crate >= 1f);
        await Shot("the crate is there", crate.transform.position);
        await Until("the nerd climbs and takes the tongs", 25f, () => Now.HasTongs, () => Nerd + Vector3.up * 1.4f);
        await Shot("he has the tongs", Nerd + Vector3.up);
        await Until("the nerd is off the crate", 8f, () => Nerd.y < 0.2f);
        for (int i = 0; i < 4 && Now.Step < CellarStep.Loose; i++)
        {
            await Use("the tongs", Thing(CellarUse.Squeeze), null, 10f);
            await Pause(2f);
        }
        await Until("the chain is cut", 2f, () => Now.Step >= CellarStep.Loose);
        await Shot("loose", Nerd + Vector3.up * 1.2f);

        await Until("the nerd goes through the bars and pulls the lever", 40f, () => Now.Step >= CellarStep.Book, () => Nerd + Vector3.up * 1.4f);
        await Shot("the lever is pulled", CellarMap.Places[CellarMap.DoorOut] + Vector3.up * 1.2f);
        await Pause(2.5f);
        await Go("the lamp", CellarMap.Lamp);
        await Use("the lamp", Thing(CellarUse.Lamp), "Hold the light");
        await Until("I hold the lamp", 1f, () => Now.LampBy == CellarMap.Big);
        await Shot("the lamp shines into the second cell", CellarMap.Places[CellarMap.Reader] + Vector3.up * 1.2f);
        await Until("the nerd reads the book", 40f, () => Now.IsRead, () => CellarMap.Places[CellarMap.Reader] + Vector3.up * 1.2f);
        await Shot("read", game.Story.TunnelDoor.transform.position + Vector3.up * 1.3f);
        await Until("the door to the tunnels opens", 15f, () => game.Story.TunnelDoor.Swung > 0.95f, () => game.Story.TunnelDoor.transform.position + Vector3.up * 1.3f);
        await Go("the passage", CellarMap.Passage);

        for (int i = 0; i < CellarMap.Tunnels; i++) await Tunnel(i);
        await Until("both are at the last door, step Gone", 30f, () => IsGone || Now.Step == CellarStep.Gone, () => Nerd + Vector3.up * 1.4f);
        await Until("scene Below", 30f, () => SceneNow == "Below");
    }

    static async Task Tunnel(int i)
    {
        Vector3 at(float x, float z, float y = 0f) => CellarMap.World(i, new Vector3(x, y, z));
        string name = $"tunnel {i + 1}";
        await Walk(name + ", the way in", at(CellarMap.InX, -5.5f), within: 0.35f);
        await Walk(name + ", the junction", at(CellarMap.InX, CellarMap.MiddleZ), within: 0.35f);
        await Until($"step {CellarStep.First + i}", 2f, () => Now.Step >= CellarStep.First + i);
        await Shot(name + ", left", at(-4f, CellarMap.MiddleZ, 1.4f));
        if (i == 0)
        {
            int lefts = Now.Lefts;
            await Walk("the table on the left", at(-8.4f, CellarMap.MiddleZ), true);
            await Shot("deep in the left corridor", at(-12f, CellarMap.MiddleZ, 1.2f));
            Vector3 before = Me.transform.position;
            await Face(at(4f, CellarMap.MiddleZ, 1.4f));
            await Until("a left more is counted", 2f, () => Now.Lefts > lefts);
            Note($"turned around, put back {Flat(before, Me.transform.position):0.0} m, should be {CellarMap.Back}");
            await Shot("turned around");
            await Walk("back at the junction", at(CellarMap.InX, CellarMap.MiddleZ), true, 0.4f);
        }
        else
        {
            var gerald = Object.FindAnyObjectByType<Gerald>(FindObjectsInactive.Include);
            await Until($"Gerald bars the left of {name}", 12f, () => Now.Gerald == GeraldDoes.Bars && Now.GeraldAt == i, () => gerald.transform.position);
            await Shot("Gerald is in the way", gerald.transform.position);
        }
        bool isLast = i == CellarMap.Tunnels - 1;
        await Walk(name + ", the corner on the right", at(CellarMap.OutX, CellarMap.MiddleZ), within: 0.35f);
        await Shot(name + ", around the corner", at(CellarMap.OutX, 5f, 1.4f));
        if (isLast) Note($"tugged is {Now.Tugged}, should be {CellarMap.Big}");
        await Walk(name + ", the way out", at(CellarMap.OutX, isLast ? 4.8f : 5.8f), within: 0.35f);
    }

    static async Task Go(string what, int place)
    {
        if (!CellarMap.Find(Me.transform.position, place, CellarMap.Big, Now.IsLeverPulled, way)) throw new Hung($"no way on the map from {Me.transform.position:F2} to {what}");
        await Follow(what, new List<Vector3>(way));
    }

    static CellarThing Thing(CellarUse what)
    {
        CellarThing thing = System.Array.Find(Object.FindObjectsByType<CellarThing>(FindObjectsInactive.Include), t => t.What == what);
        return thing != null ? thing : throw new Hung("no thing for " + what);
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
