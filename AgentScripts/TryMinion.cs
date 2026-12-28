using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.LowLevel;
using Object = UnityEngine.Object;

// Taken by the demon, dragged to a hook by a minion, hung up and loose again, in the real castle, measured and with pictures: bash AgentScripts/trial.sh Night TryMinion TryMinion.Routes "[900]" 960. Also Others, Eyes, Own and Free.
public static class TryMinion
{
    const string Log = "Temp/Shots/minion.txt", Backup = "Night kept before the trial";
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    static HunterState Him => Hunter.Now.State;
    static void Tell(string line) => File.AppendAllText(Log, line + "\n");
    static T Of<T>(object from, string name) => (T)(from.GetType().GetField(name, Hidden) ?? throw new Exception($"no {name} in {from.GetType().Name}")).GetValue(from);
    static void Put(object to, string name, object value) => (to.GetType().GetField(name, Hidden) ?? throw new Exception($"no {name} in {to.GetType().Name}")).SetValue(to, value);
    static object Call(object on, string name, params object[] with) => (on.GetType().GetMethod(name, Hidden) ?? throw new Exception($"no {name} in {on.GetType().Name}")).Invoke(on, with);
    static HunterRules Rules => Of<HunterRules>(Hunter.Now, "rules");
    static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;
    static string SaveKey => (string)typeof(NightSave).GetField("Key", BindingFlags.Static | BindingFlags.NonPublic).GetRawConstantValue();

    static async Task<string> Play(string pictures, float seconds, bool hasHunter, Func<NightHands, Task> play)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        if (!PlayerPrefs.HasKey(Backup)) PlayerPrefs.SetString(Backup, PlayerPrefs.GetString(SaveKey, ""));
        PlayerPrefs.Save();
        float loud = AudioListener.volume;
        AudioListener.volume = 0f;
        var hands = new NightHands("Temp/Shots/" + pictures, seconds, Tell);
        try
        {
            await hands.Step("begin", async () =>
            {
                await hands.Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 40f);
                Application.runInBackground = true;
                Hunter.Now.enabled = hasHunter;
                Night.Now.State.HasKey = true;
                House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
                await hands.Until("the night", () => Night.Now.State.Phase == NightPhase.Out, 20f);
                return "out";
            });
            await play(hands);
        }
        catch (TimeoutException) { Tell("STOPPED: not everything was tried"); }
        catch (Exception e) { Tell("STOPPED " + e); }
        finally
        {
            (Time.captureDeltaTime, AudioListener.volume) = (0f, loud);
            hands.LetGo();
            string words = PlayerPrefs.GetString(Backup);
            if (words == "") PlayerPrefs.DeleteKey(SaveKey);
            else PlayerPrefs.SetString(SaveKey, words);
            PlayerPrefs.DeleteKey(Backup);
            PlayerPrefs.Save();
        }
        Tell(hands.Wrongs == 0 ? "NO ERRORS" : $"{hands.Wrongs} WRONG");
        return "\n" + File.ReadAllText(Log);
    }

    static Camera eye;

    static Texture2D See(Vector3 from, Vector3 to, float zoom, int wide, int high)
    {
        if (eye == null)
        {
            eye = new GameObject("eye of the trial").AddComponent<Camera>();
            eye.CopyFrom(Crew.Now.View);
            (eye.enabled, eye.nearClipPlane) = (false, 0.03f);
            var lamp = new GameObject("lamp of the trial").AddComponent<Light>();
            lamp.transform.SetParent(eye.transform, false);
            lamp.transform.localPosition = new Vector3(0.3f, 0.3f, 0f);
            (lamp.type, lamp.range, lamp.intensity, lamp.enabled) = (LightType.Point, 6f, 2f, false);
        }
        Light light = eye.GetComponentInChildren<Light>();
        eye.fieldOfView = zoom;
        eye.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
        light.enabled = true;
        Texture2D picture = Render(eye, wide, high);
        light.enabled = false;
        return picture;
    }

    static Texture2D Render(Camera from, int wide, int high)
    {
        var target = RenderTexture.GetTemporary(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        RenderTexture was = from.targetTexture;
        from.targetTexture = target;
        from.Render();
        from.targetTexture = was;
        RenderTexture.active = target;
        var copy = new Texture2D(wide, high, TextureFormat.RGB24, false);
        copy.ReadPixels(new Rect(0, 0, wide, high), 0, 0);
        RenderTexture.active = null;
        RenderTexture.ReleaseTemporary(target);
        return copy;
    }

    static void Sheet(List<Texture2D> pictures, int across, string name)
    {
        if (pictures.Count == 0) return;
        int wide = pictures[0].width, high = pictures[0].height, rows = (pictures.Count + across - 1) / across;
        var all = new Texture2D(wide * across, high * rows, TextureFormat.RGB24, false);
        for (int i = 0; i < pictures.Count; i++) all.SetPixels32(i % across * wide, (rows - 1 - i / across) * high, wide, high, pictures[i].GetPixels32());
        File.WriteAllBytes($"Temp/Shots/{name}.png", all.EncodeToPNG());
        foreach (Texture2D one in pictures) Object.Destroy(one);
        pictures.Clear();
    }

    // ---- From the demon to the hook and away again

    static Dictionary<int, BodyState> far;

    // The others, as if each played on another computer.
    static async Task Frame(NightHands hands)
    {
        var playing = Of<List<int>>(Crew.Now, "playing");
        foreach ((int body, BodyState state) in far)
        {
            if (!playing.Contains(body)) playing.Add(body);
            Crew.Now.Hear((ulong)(990 + body), body, new Moved { At = Time.unscaledTime, Scene = Crew.Now.gameObject.scene.buildIndex, Room = farRoom, Body = state, Him = new RoomSpot(-1, Vector3.zero) });
        }
        Night.Now.State.Left = Mathf.Max(Night.Now.State.Left, 200f);
        await hands.Frame();
    }

    static int farRoom;

    static async Task Wait(NightHands hands, Func<bool> until, float most, string what)
    {
        for (float t = Time.time + most; !until(); await Frame(hands)) if (Time.time > t) throw new NightHands.Trouble($"{what}: not within {most} s");
    }

    static void Catch(int body)
    {
        RoomSpot him = Crew.Now.At(body);
        // With the last one the demon kills him there, and nobody rides.
        Night.Now.State.Lives[body] = NightRules.Lives;
        int turn = 0;
        Vector3 floor;
        while (!House.Now.Ground(him.Room).Stands(him.At + Quaternion.Euler(0f, turn, 0f) * Vector3.forward, 0.35f, out floor)) if ((turn += 20) > 360) throw new NightHands.Trouble("no floor for the demon");
        Hunter.Now.State.At = new RoomSpot(him.Room, floor, turn + 180f);
        Call(Rules, "Grab", body);
    }

    static MinionRide RideOf(int body) => Minions.Now.State.Rides.Find(r => r.Body == body);
    static float Since(int body) => RideOf(body)?.Since ?? -99f;

    static Transform Shown(int body) { var all = (System.Array)Of<object>(Minions.Now, "shown"); object one = all.GetValue(body); return one == null ? null : (Transform)one.GetType().GetField("Minion").GetValue(one); }

    public static Task<string> Others(float seconds) => Play("minion_", seconds, true, async hands =>
    {
        int me = NightHands.Me;
        int[] others = Enumerable.Range(0, Crew.Most).Where(b => b != me).ToArray();
        var tied = Object.FindAnyObjectByType<NightTied>();
        (far, farRoom) = (new Dictionary<int, BodyState>(), NightRing.Hall);
        House.Now.Bring(NightHands.Inside(NightRing.Hall));
        Object.FindAnyObjectByType<NameTags>().enabled = false;
        for (int i = 0; i < 20; i++) await Frame(hands);
        Vector3 here = NightHands.At.At;
        Tell($"I am {Crew.Now.Bodies[me].GetComponentInChildren<Walker>(true).Who}, at {here}");
        foreach (int body in others) far[body] = new BodyState { Place = here + new Vector3(1.5f * body - 2f, 0f, -2.5f), Turn = 0f };
        for (int i = 0; i < 40; i++) await Frame(hands);
        foreach (int body in others)
        {
            string who = Crew.Now.Bodies[body].GetComponentInChildren<Walker>(true).Who.ToString();
            await hands.Step(who, async () =>
            {
                Catch(body);
                float[] when = { 0.55f, 0.95f, 1.3f, 1.46f, 1.55f, 1.65f, 1.8f, 2.0f, 2.3f, 2.6f, 2.9f, 3.2f };
                var sheet = new List<Texture2D>();
                await Wait(hands, () =>
                {
                    float since = Since(body);
                    if (since > 0f && Hunter.Now.State.Scared <= 0f) Hunter.Now.Scare(200f);
                    Transform it = since > 0f ? Shown(body) : null;
                    if (it != null && sheet.Count < when.Length && since > when[sheet.Count])
                    {
                        Vector3 side = it.right * (sheet.Count % 2 == 0 ? -1f : 1f);
                        if (since < 1.5f) side = -it.right;
                        sheet.Add(See(it.position + side * 1.5f + Vector3.up * 0.9f + it.forward * (since < 1.5f ? 0.9f : -0.5f), it.position + Vector3.up * 0.4f - it.forward * (since < 1.5f ? -0.3f : 0.4f), 62f, 560, 420));
                    }
                    if (since > 3.4f && House.Now.Here != RideOf(body).At().Room) House.Now.Bring(NightHands.Inside(RideOf(body).At().Room));
                    return Night.Now.IsTied(body);
                }, 60f, "the hook");
                Hook hook = tied.HookOf(body);
                far[body] = new BodyState { Place = hook.transform.localPosition, Turn = 90f };
                farRoom = hook.Room;
                float begun = Time.time;
                foreach (float at in new[] { 0.12f, 0.24f, 0.5f, 0.9f, 1.15f, 1.4f, 1.8f, 2.25f })
                {
                    while (Time.time - begun < at) await Frame(hands);
                    sheet.Add(See(hook.transform.TransformPoint(0.7f, 1.7f, 2.3f), hook.transform.position + Vector3.up * 1.3f, 70f, 560, 420));
                }
                Sheet(sheet, 4, "minion_" + who);
                farRoom = NightRing.Hall;
                House.Now.Bring(NightHands.Inside(NightRing.Hall));
                for (float t = Time.time + 0.7f; Time.time < t;) await Frame(hands);
                return "tied";
            });
        }
        far.Clear();
    });

    // What the others see when they are dragged: their own head is left out, as the game does for whoever plays.
    public static Task<string> Eyes(float seconds) => Play("minion_", seconds, true, async hands =>
    {
        int me = NightHands.Me;
        int[] others = Enumerable.Range(0, Crew.Most).Where(b => b != me).ToArray();
        (far, farRoom) = (new Dictionary<int, BodyState>(), NightRing.Hall);
        House.Now.Bring(NightHands.Inside(NightRing.Hall));
        Object.FindAnyObjectByType<NameTags>().enabled = false;
        for (int i = 0; i < 20; i++) await Frame(hands);
        Vector3 here = NightHands.At.At;
        var sheet = new List<Texture2D>();
        FieldInfo gore = typeof(Setting).GetField("value", Hidden);
        object was = gore.GetValue(Settings.Gore);
        foreach (int body in others) far[body] = new BodyState { Place = here + new Vector3(1.5f * body - 2f, 0f, -2.5f), Turn = 0f };
        for (int i = 0; i < 40; i++) await Frame(hands);
        foreach (int body in others)
        {
            Walker him = Crew.Now.Bodies[body].GetComponentInChildren<Walker>(true);
            await hands.Step("eyes " + him.Who, async () =>
            {
                gore.SetValue(Settings.Gore, body == others[2] ? 0 : 1);
                Catch(body);
                float[] when = { 1.3f, 1.8f, 2.3f, 2.8f };
                int taken = 0;
                await Wait(hands, () =>
                {
                    float since = Since(body);
                    if (since > 0f && Hunter.Now.State.Scared <= 0f) Hunter.Now.Scare(200f);
                    Transform it = since > 0f ? Shown(body) : null;
                    if (it != null && taken < when.Length && since > when[taken])
                    {
                        taken++;
                        MinionRide ride = RideOf(body);
                        Vector3 eyes = House.Now.World(ride.Along(ride.Holder - ride.Reach)) + Vector3.up * DragPose.Sees(him), on = Vector3.ProjectOnPlane(it.position - eyes, Vector3.up).normalized;
                        Vector3 size = him.Head.localScale;
                        him.Head.localScale = Vector3.one * 0.001f;
                        sheet.Add(See(eyes, eyes + on - Vector3.up * Mathf.Tan(13f * Mathf.Deg2Rad), 70f, 560, 420));
                        him.Head.localScale = size;
                    }
                    return since > 3f;
                }, 20f, "the ride");
                Hunter.Now.LetGo(body);
                for (float t = Time.time + 2f; Time.time < t;) await Frame(hands);
                return "seen";
            });
        }
        gore.SetValue(Settings.Gore, was);
        Sheet(sheet, 4, "minion_eyes");
        far.Clear();
    });

    public static Task<string> Own(float seconds) => Play("minion_", seconds, true, async hands =>
    {
        int me = NightHands.Me;
        far = new Dictionary<int, BodyState>();
        string who = Crew.Now.Bodies[me].GetComponentInChildren<Walker>(true).Who.ToString();
        int away = Enumerable.Range(1, House.Now.Rooms.Length - 1).Where(r => House.Now.Rooms[r] != null && r != Night.Now.Bedroom).OrderByDescending(r => House.Now.Way(r, Night.Now.Bedroom).Count).First();
        await hands.Step("own " + who, async () =>
        {
            House.Now.Bring(NightHands.Inside(away));
            await hands.Wait(1f);
            Catch(me);
            float[] when = { 0.7f, 0.97f, 1.3f, 1.47f, 1.6f, 1.8f, 2.4f, 3f, 3.5f, 4f, 5f, 6f };
            var (sheet, outside) = (new List<Texture2D>(), new List<Texture2D>());
            float next = 1.55f, worst = 0f, worstAt = 0f, fell = 0f, high = 0f;
            await Wait(hands, () =>
            {
                float since = Since(me);
                // How much faster or slower his eyes go up or down than a frame ago: what is felt as shaking.
                float now = Crew.Now.View.transform.position.y, falls = Time.deltaTime > 0f ? (now - high) / Time.deltaTime : fell;
                if (since > 2f && since < RideOf(me).Ends && Mathf.Abs(falls - fell) > worst) (worst, worstAt) = (Mathf.Abs(falls - fell), since);
                (high, fell) = (now, falls);
                if (since > 0f && Hunter.Now.State.Scared <= 0f) Hunter.Now.Scare(100f);
                if (sheet.Count < when.Length && since > when[sheet.Count]) sheet.Add(Render(Crew.Now.View, 560, 420));
                Transform it = since > 0f ? Shown(me) : null;
                if (it != null && outside.Count < 16 && since > next)
                {
                    next += outside.Count < 6 ? 0.12f : 0.45f;
                    outside.Add(See(it.position + it.right * (outside.Count % 2 == 0 ? -1.3f : 1.3f) + Vector3.up * 0.9f + it.forward * (outside.Count % 3 == 0 ? 0.8f : -0.4f), it.position + Vector3.up * 0.4f - it.forward * 0.3f, 66f, 560, 420));
                }
                return Night.Now.IsTied(me);
            }, 60f, "the hook");
            float begun = Time.time;
            foreach (float at in new[] { 0.3f, 0.6f, 1.15f, 1.5f })
            {
                while (Time.time - begun < at) await Frame(hands);
                sheet.Add(Render(Crew.Now.View, 560, 420));
            }
            Sheet(sheet, 4, "minion_own_" + who);
            Sheet(outside, 4, "minion_ride_" + who);
            return $"hangs; the speed of his eyes up and down changed at most {worst:F2} m/s in a frame, at {worstAt:F1} s";
        });
    });

    public static Task<string> Free(float seconds) => Play("minion_", seconds, true, async hands =>
    {
        int me = NightHands.Me;
        far = new Dictionary<int, BodyState>();
        await hands.Step("release", async () =>
        {
            House.Now.Bring(NightHands.Inside(NightRing.Hall));
            await hands.Wait(1f);
            Catch(me);
            await Wait(hands, () => Since(me) > 1.9f, 8f, "the ride");
            Transform it = Shown(me);
            Hunter.Now.Scare(100f);
            Minions.Now.Scare(Crew.Now.At(me), Tools.HornReach);
            float begun = Time.time;
            var sheet = new List<Texture2D>();
            foreach (float at in new[] { 0.05f, 0.15f, 0.3f, 0.45f, 0.6f, 0.7f, 0.8f, 0.95f })
            {
                while (Time.time - begun < at) await Frame(hands);
                if (it != null) sheet.Add(See(it.position - it.right * 1.4f + Vector3.up * 0.9f + it.forward * 0.9f, it.position + Vector3.up * 0.45f, 62f, 560, 420));
            }
            Sheet(sheet, 4, "minion_free");
            await hands.Wait(0.5f);
            IsFree(hands);
            return "free";
        });
        await hands.Step("dropped", async () =>
        {
            Catch(me);
            await Wait(hands, () => Since(me) > 4f, 12f, "the ride");
            Hunter.Now.Scare(100f);
            Minions.Now.Drop(me);
            await hands.Wait(1.5f);
            hands.Must(!Minions.Now.Has(me), "still on the ride");
            IsFree(hands);
            return "free";
        });
    });

    static void IsFree(NightHands hands)
    {
        hands.Must(!Hunter.Now.HoldsMe && NightHands.Mine.HasControl && NightHands.Mine.Seated == 0f, "not free");
        RoomSpot at = NightHands.At;
        hands.Must(House.Now.Ground(at.Room).Stands(at.At, 0.2f, out _), $"no free floor in {NightHands.Name(at.Room)} at {at.At}");
    }

    // ---- Every way to every hook

    // In metres: between two places that are measured, and what still counts as lying against something.
    const float Step = 0.15f, Touches = 0.03f;

    static CapsuleCollider probe;
    static readonly Collider[] near = new Collider[64];

    class Worst
    {
        public float Deep, Sunk;
        public string In = "", Where = "", SunkAt = "";
        public int Places, Hits, Blind, Stuck, Unplaced;
    }

    // From the door of every room, and from below each of its hooks, to every hook elsewhere. A room between the same two places is measured once.
    public static Task<string> Routes(float seconds) => Play("minion_", seconds, false, async hands =>
    {
        NightState state = Night.Now.State;
        foreach (int room in state.Order.Where(r => r >= 0)) Night.Now.Unlock(room);
        Hook[] hooks = NightTied.Now.Hooks;
        int[] rooms = Enumerable.Range(0, House.Now.Rooms.Length).Where(r => House.Now.Rooms[r] != null && (r == NightRing.Hall || House.Now.Way(NightRing.Hall, r).Count > 0)).ToArray();
        foreach (int room in rooms)
            for (int port = 0; port < House.Ports(room); port++)
                if (House.Now.Behind(room, port, out _) >= 0 && !House.Now.IsLocked(room, port)) House.Now.Open(room, port, true);
        int[] bodies = Enumerable.Range(0, Crew.Most).Where(b => b != NightHands.Me).ToArray();
        Walker[] walkers = bodies.Select(b => Crew.Now.Bodies[b].GetComponentInChildren<Walker>(true)).ToArray();
        float reach = bodies.Max(b => Reach(b));
        Tell($"{rooms.Length} rooms, {hooks.Length} hooks, bodies {string.Join(" ", walkers.Select(w => w.Who))}");

        var parts = new List<(int room, MinionRide ride, float from, float to)>();
        await hands.Step("ways", async () =>
        {
            var known = new HashSet<string>();
            int ways = 0;
            float longest = 0f, fastest = 0f;
            foreach (int room in rooms)
            {
                IEnumerable<RoomSpot> starts = hooks.Where(h => h.Room == room).Select(h => new RoomSpot(room, h.transform.localPosition)).Prepend(NightHands.Inside(room));
                foreach (RoomSpot start in starts)
                    foreach (Hook hook in hooks.Where(h => h.Room != room && rooms.Contains(h.Room)))
                    {
                        MinionRide ride;
                        try { ride = new MinionRide { Way = DragWay.To(start, hook), Reach = reach }; }
                        catch (InvalidOperationException e) { hands.Must(false, e.Message); continue; }
                        ways++;
                        (longest, fastest) = (Mathf.Max(longest, ride.Length), Mathf.Max(fastest, ride.Pace));
                        float lasts = ride.Ends - MinionRide.Grabs, before = Flat(ride.Way[ride.Way.Count - 1].At, hook.transform.localPosition);
                        if (lasts < 6f || ride.Hangs > 15f) Tell($"  {lasts:F1} s to {hook.transform.localPosition} in {NightHands.Name(hook.Room)}");
                        if (before > 0.7f) Tell($"  ends {before:F2} m from the hook at {hook.transform.localPosition} in {NightHands.Name(hook.Room)}");
                        for (int first = 0, last; first < ride.Way.Count; first = last + 1)
                        {
                            for (last = first; last + 1 < ride.Way.Count && ride.Way[last + 1].Room == ride.Way[first].Room;) last++;
                            RoomSpot a = ride.Way[first], b = ride.Way[last];
                            if (known.Add($"{a.Room} {a.At:F1} {b.At:F1}")) parts.Add((a.Room, ride, Mathf.Max(ride.Reach, ride.Upto(first)), ride.Upto(last)));
                        }
                        if (ways % 10 == 0) await hands.Frame();
                    }
            }
            return $"{ways}, the longest {longest:F0} m, the fastest {fastest:F1} m/s, {parts.Count} different parts";
        });

        probe = new GameObject("probe of the trial").AddComponent<CapsuleCollider>();
        (probe.isTrigger, probe.gameObject.layer) = (true, 2);
        foreach (var room in parts.GroupBy(p => p.room))
            await hands.Step(NightHands.Name(room.Key), async () =>
            {
                House.Now.Bring(NightHands.Inside(room.Key));
                await hands.Wait(1.5f);
                var worst = new Worst();
                foreach (var part in room)
                {
                    for (float at = part.from; at <= part.to; at += Step)
                        for (int i = 0; i < bodies.Length; i++) Measure(worst, part.ride, at, bodies[i], walkers[i]);
                    await hands.Frame();
                }
                string said = $"{room.Count()} parts, {worst.Places} places; {worst.Hits} times in something, deepest {worst.Deep:F2} m {worst.In} {worst.Where}; below the floor {worst.Sunk:F2} m {worst.SunkAt}; eyes in something {worst.Blind}; no floor to be dropped on {worst.Stuck}; next room not there {worst.Unplaced}";
                if (worst.Deep < 0.12f && worst.Sunk < 0.08f && worst.Blind == 0 && worst.Stuck == 0 && worst.Unplaced == 0) return said;
                throw new NightHands.Trouble(said);
            });
        Object.Destroy(probe.gameObject);
    });

    static float Reach(int body) => DragPose.Reach(Crew.Now.Bodies[body].GetComponentInChildren<Walker>(true), Crew.Now.Bodies[body].EyeHeight, DragPose.ByMinion);

    // The body and the minion as Minions.Trail puts them, with the minion this far on the way.
    static void Measure(Worst worst, MinionRide ride, float at, int body, Walker him)
    {
        float tall = Crew.Now.Bodies[body].EyeHeight, headAt = at - Reach(body), back = Girth.Back(him);
        RoomSpot lies = ride.Along(headAt), below = ride.Along(headAt + DragPose.Trunk(him, tall)), stands = ride.Along(at), free = ride.Along(at - 1.1f);
        if (!House.Now.IsPlaced(lies.Room) || !House.Now.IsPlaced(below.Room) || !House.Now.IsPlaced(stands.Room))
        {
            worst.Unplaced++;
            return;
        }
        worst.Places++;
        Vector3 head = House.Now.World(lies), hip = House.Now.World(below), holder = House.Now.World(stands), held = DragPose.Held(holder, hip, 0f);
        held.y = House.Now.World(ride.Along(at - DragPose.HeldNear)).y + DragPose.ByMinion;
        DragPose.Trail(him, head, hip, held, headAt);

        string where = $"{him.Who} in {NightHands.Name(lies.Room)} at {lies.At:F1}";
        Vector3 off = Vector3.up * (back + 0.02f), aside = Vector3.Cross(Vector3.up, DragPose.Flat(hip - head));
        foreach (float side in new[] { -1f, 0f, 1f })
        {
            Vector3 beside = aside * (side * Mathf.Max(0f, Girth.Side(him, 0.3f) - back));
            Hit(worst, head + off + beside, hip + off + beside, back, "trunk", where);
        }
        foreach (Walker.Limb leg in him.Legs)
        {
            Hit(worst, leg.Upper.position, leg.Lower.position, 0.08f, "thigh", where);
            Hit(worst, leg.Lower.position, leg.End.position, 0.05f, "shin", where);
        }
        foreach (Walker.Limb arm in him.Arms)
        {
            Hit(worst, arm.Upper.position, arm.Lower.position, 0.05f, "arm", where);
            Hit(worst, arm.Lower.position, arm.End.position, 0.04f, "hand", where);
        }
        Hit(worst, holder + Vector3.up * 0.3f, holder + Vector3.up * 0.7f, 0.2f, "minion", where);

        for (int i = 0; i <= 4; i++)
        {
            RoomSpot floor = ride.Along(headAt + DragPose.Trunk(him, tall) * i / 4f);
            float sunk = House.Now.World(new RoomSpot(floor.Room, DragWay.Floor(floor.Room, floor.At))).y - Mathf.Lerp(head.y, hip.y, i / 4f);
            if (sunk > worst.Sunk) (worst.Sunk, worst.SunkAt) = (sunk, where);
        }
        if (Physics.CheckSphere(head + Vector3.up * DragPose.Sees(him), Crew.Now.View.nearClipPlane * 1.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) worst.Blind++;
        if (!House.Now.Ground(free.Room).Stands(free.At, 0.2f, out _)) worst.Stuck++;
    }

    static void Hit(Worst worst, Vector3 from, Vector3 to, float wide, string what, string where)
    {
        int count = Physics.OverlapCapsuleNonAlloc(from, to, wide, near, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        if (count == 0) return;
        (probe.radius, probe.height) = (wide, (to - from).magnitude + 2f * wide);
        Quaternion turn = Quaternion.FromToRotation(Vector3.up, to - from);
        for (int i = 0; i < count; i++)
        {
            Collider thing = near[i];
            if (thing is CharacterController || !Physics.ComputePenetration(probe, (from + to) / 2f, turn, thing, thing.transform.position, thing.transform.rotation, out _, out float deep) || deep < Touches) continue;
            worst.Hits++;
            if (deep > worst.Deep) (worst.Deep, worst.In, worst.Where) = (deep, $"{what} in {thing.name}", where);
        }
    }

    static bool Save(Texture2D picture, string name)
    {
        Sheet(new List<Texture2D> { picture }, 1, name);
        return true;
    }
}
