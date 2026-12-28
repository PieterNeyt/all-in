using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

// Measures in the real castle what lives there: rats, the demon at doors and cupboards, a whole escape out of the ropes, midnight, and what a player sees of him. AgentScripts/night-life.sh runs it.
public static class TryNightLife
{
    const string Log = "Temp/Shots/night_life.txt", Backup = "Night kept before the trial";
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

    // ---- Rats

    static readonly int[] ratRooms = { 3, 6, 10, 2 };

    public static Task<string> Rats(float seconds) => Play("life_", seconds, false, async hands =>
    {
        SmallLife life = SmallLife.Now;
        foreach (int room in new[] { 3, 6 })
            await hands.Step($"meetings in {NightHands.Name(room)}", async () =>
            {
                Him.Mood = HunterMood.Away;
                House.Now.Bring(NightHands.Inside(room));
                await hands.Frame();
                var calm = new Meets(life.NestOf(room), life.Rooms[room]);
                Time.captureDeltaTime = 1f / 30f;
                for (int f = 0; f < 3000; f++) await Quiet(hands, calm);
                var fleeing = new Meets(life.NestOf(room), life.Rooms[room]);
                foreach (int port in Doors(room))
                {
                    await Away(hands, 10f);
                    Stand(room, port);
                    for (int f = 0; f < 240; f++) await Quiet(hands, fleeing);
                }
                Time.captureDeltaTime = 0f;
                return $"100 s of quiet: {calm.Words()}; fleeing from {Doors(room).Count} doors: {fleeing.Words()}";
            });
        foreach (int room in ratRooms)
            await hands.Step($"another door of {NightHands.Name(room)}", async () =>
            {
                List<int> doors = Doors(room);
                if (doors.Count < 2) return "has one door";
                string said = "";
                House.Now.Bring(NightHands.Inside(room));
                Time.captureDeltaTime = 1f / 30f;
                foreach (float gap in new[] { 0f, 3f })
                {
                    await Away(hands, 10f);
                    Stand(room, doors[0]);
                    int first = await Warned(hands, room, 6f);
                    if (gap > 0f) await Away(hands, gap);
                    Stand(room, doors[1]);
                    int second = await Warned(hands, room, 4f);
                    await Away(hands, 2f);
                    Stand(room, doors[1]);
                    int same = await Warned(hands, room, 3f);
                    said += $"after {gap:0} s away: first door {first} rats, other door {second}, that door again after 2 s {same}; ";
                }
                Time.captureDeltaTime = 0f;
                return said;
            });
        Him.Mood = HunterMood.Away;
    });

    static List<int> Doors(int room) => Enumerable.Range(0, House.Ports(room)).Where(p => House.Now.Behind(room, p, out _) >= 0).ToList();

    static void Stand(int room, int port)
    {
        int behind = House.Now.Behind(room, port, out int own);
        (Him.At, Him.Mood) = (House.Now.PortOf(behind, own), HunterMood.Wanders);
    }

    static async Task Quiet(NightHands hands, Meets meets)
    {
        Night.Now.State.Left = 250f;
        await hands.Frame();
        meets?.Look();
    }

    static async Task Away(NightHands hands, float seconds)
    {
        Him.Mood = HunterMood.Away;
        for (float t = 0f; t < seconds; t += Time.captureDeltaTime) await Quiet(hands, null);
    }

    // How many different rats ran from him within this time. Not those that still run from before.
    static async Task<int> Warned(NightHands hands, int room, float seconds)
    {
        RatNest nest = SmallLife.Now.NestOf(room);
        var ran = new HashSet<int>();
        bool[] before = Array.ConvertAll(nest.Rats, r => r.IsOut && r.IsScared);
        for (float t = 0f; t < seconds; t += Time.captureDeltaTime)
        {
            await Quiet(hands, null);
            for (int i = 0; i < nest.Rats.Length; i++)
            {
                bool runs = nest.Rats[i].IsOut && nest.Rats[i].IsScared;
                if (runs && !before[i]) ran.Add(i);
                before[i] = runs;
            }
        }
        return ran.Count;
    }

    // Two bodies on the open floor in the same place.
    class Meets
    {
        const float Near = 0.35f, Through = 0.05f;
        readonly RatNest nest;
        readonly LifePlaces places;
        readonly Dictionary<(int, int), (float least, int frames)> on = new Dictionary<(int, int), (float, int)>();
        readonly List<(float least, int frames)> through = new List<(float, int)>();
        readonly Dictionary<int, Vector3> was = new Dictionary<int, Vector3>();
        int near;
        float fastest;

        public Meets(RatNest nest, LifePlaces places) => (this.nest, this.places) = (nest, places);

        bool IsInHole(Rat rat) => Array.Exists(places.Holes, h => Vector3.Dot(rat.At - h.Mouth, h.In) > -0.12f && (rat.At - h.Mouth).sqrMagnitude < 0.64f);

        public void Look()
        {
            for (int i = 0; i < nest.Rats.Length; i++)
            {
                Rat a = nest.Rats[i];
                if (a.IsOut && was.TryGetValue(i, out Vector3 before) && Time.deltaTime > 0f && !IsInHole(a)) fastest = Mathf.Max(fastest, (a.At - before).magnitude / Time.deltaTime);
                if (a.IsOut) was[i] = a.At;
                else was.Remove(i);
                for (int k = i + 1; k < nest.Rats.Length; k++)
                {
                    Rat b = nest.Rats[k];
                    float least = 9f;
                    if (a.IsOut && b.IsOut && a.Body != null && b.Body != null && !IsInHole(a) && !IsInHole(b))
                        for (int m = 0; m < 5; m++)
                            for (int n = 0; n < 5; n++) least = Mathf.Min(least, Flat(a.Body.Bones[m].position, b.Body.Bones[n].position));
                    if (least < Near)
                    {
                        if (!on.TryGetValue((i, k), out var one))
                        {
                            near++;
                            one = (9f, 0);
                        }
                        on[(i, k)] = (Mathf.Min(one.least, least), one.frames + (least < Through ? 1 : 0));
                    }
                    else if (on.Remove((i, k), out var gone) && gone.frames > 0) through.Add(gone);
                }
            }
        }

        public string Words() => $"{near} times near each other, {through.Count} times through each other{(through.Count == 0 ? "" : $" for {through.Average(t => t.frames) / 30f:0.00} s, least {through.Min(t => t.least) * 100f:0.0} cm between the middles")}, fastest {fastest:0.0} m/s";
    }

    // ---- His head at a leaf, after midnight

    static bool Trace, onlyDoors;

    public static Task<string> Doorways(float seconds)
    {
        onlyDoors = true;
        return Leaves(seconds);
    }

    // Every other frame of two cupboards.
    public static Task<string> Leaf2(float seconds)
    {
        Trace = true;
        return Leaves(seconds);
    }

    public static Task<string> Leaves(float seconds) => Play("leaf_", seconds, true, async hands =>
    {
        NightState night = Night.Now.State;
        House.Now.Bring(NightHands.Inside(ratRooms[0]));
        await hands.Until("him", () => Him.Mood != HunterMood.Away, 10f);
        foreach (int room in Enumerable.Range(0, House.Now.Rooms.Length)) if (House.Now.Rooms[room] != null) Night.Now.Unlock(room);
        Night.Now.enabled = false;
        DemonLook look = Hunter.Now.Look;
        DemonPart[] head = look.Parts.Where(p => p.Filter.transform.IsChildOf(look.Walker.Head)).ToArray();
        Tell($"parts of his head: {string.Join(", ", head.Select(p => p.Filter.name))}");
        var acts = Of<HunterActs>(Hunter.Now, "acts");
        var castle = Of<HunterCastle>(Hunter.Now, "castle");
        foreach ((string hour, NightPhase phase, float left) in new[] { ("after midnight", NightPhase.Demon, 0f), ("23:30", NightPhase.Out, 30f) })
        {
            void Hold()
            {
                (night.Phase, night.Left, night.IsDue, night.Turning) = (phase, left, false, 0f);
                Put(Rules, "calm", 1000f);
            }
            int places = 0;
            float worst = 0f;
            for (int room = 0; room < House.Now.Rooms.Length; room++)
            {
                if (House.Now.Rooms[room] == null || room == NightHands.Home || onlyDoors) continue;
                foreach (HunterPlace place in castle.Places(room))
                {
                    HidePlace hide = castle.HideOf(place.Code);
                    if (hide.Leaf == null) continue;
                    RoomSpot from;
                    try { from = NightHands.FreeAt(room, place.Front + (place.Front - place.Middle).normalized * 2.2f); }
                    catch (NightHands.Trouble) { continue; }
                    House.Now.Bring(NightHands.Inside(room));
                    await hands.Frame();
                    Him.At = from;
                    Call(Rules, "Wander");
                    // Until he is drawn where he is.
                    for (float t = Time.time + 1.2f; Time.time < t;)
                    {
                        Hold();
                        Put(Rules, "pause", 1f);
                        await hands.Frame();
                    }
                    Put(Rules, "pause", 0f);
                    Call(Rules, "Enter", HunterMood.Searches, -1);
                    var list = Of<List<HunterPlace>>(Rules, "toSearch");
                    list.Clear();
                    list.Add(place);
                    var leaf = new Leaf(hide.Leaf);
                    float begun = Time.time, waits = -1f;
                    bool hasShot = false;
                    while (Time.time - begun < 12f)
                    {
                        Hold();
                        await hands.Frame();
                        if (Him.Mood == HunterMood.Waits && waits < 0f) waits = Time.time;
                        if (waits > 0f && Him.Mood != HunterMood.Waits && Time.time - waits > 4.5f) break;
                        if (!look.gameObject.activeInHierarchy) continue;
                        leaf.Look(look, head, $"{Him.Mood} {acts.Act.Does}{(Him.IsOpening ? " (opening)" : "")}", waits < 0f ? -1f : Time.time - waits, acts.Ahead);
                        if (hasShot || waits < 0f || Time.time - waits < 1.2f) continue;
                        hasShot = true;
                        Shoot(look, $"leaf_{hour.Replace(' ', '_').Replace(':', '_')}_{places:00}");
                    }
                    if (Trace) foreach (string line in leaf.Trace.Where((l, n) => n % 2 == 0)) Tell(line);
                    places++;
                    if (Trace && places == 2) return;
                    worst = Mathf.Max(worst, leaf.Worst);
                    Tell($"  {hour}, {NightHands.Name(room)} {hide.name}{(waits < 0f ? " (never got there)" : "")}: {leaf.Words()}");
                }
            }
            Tell($"{hour}: {places} cupboards, deepest {worst * 100f:0} cm");
            // Doors, on foot from room to room.
            float deepest = 0f;
            int doors = 0;
            for (int room = 0; room < House.Now.Rooms.Length; room++)
            {
                if (House.Now.Rooms[room] == null || room == NightHands.Home) continue;
                foreach (int port in Doors(room))
                {
                    int behind = House.Now.Behind(room, port, out int own);
                    if (behind == NightHands.Home || House.Now.IsLocked(room, port)) continue;
                    House.Now.Bring(NightHands.Inside(room));
                    House.Now.Open(room, port, false);
                    await hands.Frame();
                    RoomSpot at = House.Now.PortOf(room, port), beyond = House.Now.PortOf(behind, own);
                    try { Him.At = NightHands.FreeAt(room, at.At - Quaternion.Euler(0f, at.Turn, 0f) * Vector3.forward * 3f); }
                    catch (NightHands.Trouble) { continue; }
                    Call(Rules, "Wander");
                    for (float from = Time.time; Time.time < from + 3.5f && (Time.time < from + 1.5f || !House.Now.DoorOf(room, port).IsShut);)
                    {
                        Hold();
                        Put(Rules, "pause", 1f);
                        await hands.Frame();
                    }
                    Put(Rules, "pause", 0f);
                    Call(Rules, "Go", new RoomSpot(behind, beyond.At - Quaternion.Euler(0f, beyond.Turn, 0f) * Vector3.forward * 1.3f));
                    Leaf[] leaves = House.Now.DoorOf(room, port).Leaves.Select(l => new Leaf(l)).ToArray();
                    for (float t = Time.time + 7f; Time.time < t && Him.At.Room == room;)
                    {
                        Hold();
                        await hands.Frame();
                        if (look.gameObject.activeInHierarchy && Him.At.Room == room) foreach (Leaf leaf in leaves) leaf.Look(look, head, $"{Him.Mood} {acts.Act.Does}{(Him.IsAtDoor ? " (at the door)" : "")}", 0f, acts.Ahead);
                    }
                    doors++;
                    Leaf deep = leaves.OrderByDescending(l => l.Worst).First();
                    deepest = Mathf.Max(deepest, deep.Worst);
                    if (deep.Worst <= 0.03f) continue;
                    Tell($"  {hour}, {NightHands.Name(room)} {NightRing.PortName(room, port)}: {deep.Words()}");
                    if (doors <= 6) foreach (string line in deep.Trace.Where(l => !l.Contains("deep 0,0"))) Tell("      " + line);
                }
            }
            Tell($"{hour}: {doors} doors, deepest {deepest * 100f:0} cm");
        }
    });

    // How far something of him is past the front of this leaf, seen from where he stands.
    class Leaf
    {
        readonly Transform leaf;
        readonly Bounds box;
        readonly int thin;
        float deepFor;
        string when = "";
        public float Worst;
        public readonly List<string> Trace = new List<string>();

        public Leaf(Transform leaf)
        {
            this.leaf = leaf;
            bool isFirst = true;
            foreach (BoxCollider one in leaf.GetComponentsInChildren<BoxCollider>())
                for (int i = 0; i < 8; i++)
                {
                    Vector3 corner = leaf.InverseTransformPoint(one.transform.TransformPoint(one.center + Vector3.Scale(one.size / 2f, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1))));
                    if (isFirst) box = new Bounds(corner, Vector3.zero);
                    isFirst = false;
                    box.Encapsulate(corner);
                }
            if (isFirst)
                foreach (MeshFilter one in leaf.GetComponentsInChildren<MeshFilter>())
                    foreach (Vector3 point in one.sharedMesh.vertices)
                    {
                        Vector3 corner = leaf.InverseTransformPoint(one.transform.TransformPoint(point));
                        if (isFirst) box = new Bounds(corner, Vector3.zero);
                        isFirst = false;
                        box.Encapsulate(corner);
                    }
            thin = box.size.x < box.size.z ? 0 : 2;
        }

        public void Look(DemonLook look, DemonPart[] parts, string now, float since, float ahead)
        {
            int wide = 2 - thin;
            float side = Mathf.Sign(leaf.InverseTransformPoint(look.transform.position)[thin] - box.center[thin]), deep = 0f;
            string which = "";
            foreach (DemonPart part in parts)
            {
                Matrix4x4 to = leaf.worldToLocalMatrix * part.Filter.transform.localToWorldMatrix;
                int count = part.Shut[0].vertexCount - part.Roots.Length;
                for (int i = 0; i < count; i += 2)
                {
                    Vector3 at = to.MultiplyPoint3x4(part.At(i));
                    if (at.y < box.min.y || at.y > box.max.y || at[wide] < box.min[wide] || at[wide] > box.max[wide]) continue;
                    float past = box.extents[thin] - (at[thin] - box.center[thin]) * side;
                    if (past > deep && past < 1f) (deep, which) = (past, part.Filter.name);
                }
            }
            if (deep > 0.02f) deepFor += Time.deltaTime;
            Trace.Add($"{since:0.00} {now} ahead {ahead:0.00} leaf {leaf.localEulerAngles.y:0} side {side} root {leaf.InverseTransformPoint(look.transform.position):0.00} head {leaf.InverseTransformPoint(look.Walker.Head.position):0.00} deep {deep:0.00} {which}");
            if (deep > Worst) (Worst, when) = (deep, $"{which} at {now}, {since:0.00} s after he came, drawn {ahead:0.00} m ahead");
        }

        public string Words() => Worst <= 0f ? "never in it" : $"{Worst * 100f:0} cm in it, {deepFor:0.00} s deeper than 2 cm, worst {when}";
    }

    // ---- Pictures

    static Camera eye;

    static void Shoot(DemonLook look, string name)
    {
        Transform at = look.transform;
        Vector3 middle = at.position + Vector3.up * 1.4f, best = middle;
        float most = 0f;
        foreach (float turn in new[] { 80f, -80f, 110f, -110f, 50f, -50f, 150f })
        {
            Vector3 way = at.rotation * Quaternion.Euler(-4f, turn, 0f) * Vector3.forward;
            float free = Physics.Raycast(middle, way, out RaycastHit hit, 2.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.distance - 0.2f : 2.4f;
            if (free > most + 0.3f) (most, best) = (free, middle + way * free);
        }
        Texture2D picture = See(best, middle, 48f, 480, 400);
        File.WriteAllBytes($"Temp/Shots/{name}.png", picture.EncodeToPNG());
        Object.Destroy(picture);
    }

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

    // ---- Midnight, in one go

    public static Task<string> Midnight(float seconds) => ToMidnight(seconds, false);

    // In a game that has seen the film: only the scream.
    public static Task<string> LaterMidnight(float seconds) => ToMidnight(seconds, true);

    static Task<string> ToMidnight(float seconds, bool hasTurned) => Play("midnight_", seconds, true, async hands =>
    {
        NightState night = Night.Now.State;
        night.HasTurned = hasTurned;
        await hands.Until("him", () => Him.Mood != HunterMood.Away, 10f);
        int room = House.Now.Way(NightHands.Home, ratRooms[1]).Count > 0 ? ratRooms[1] : NightRing.Hall;
        House.Now.Bring(NightHands.Inside(room));
        night.Left = 16f;
        // Only that he does not have somebody just before midnight.
        Put(Rules, "calm", 16f);
        AudioSource cry = GameObject.Find("Scream of the hour").GetComponent<AudioSource>();
        float begun = Time.realtimeSinceStartup, turned = -1f, over = -1f, cried = -1f, nextShot = 0f, met = -1f, caught = -1f, worst = 0f;
        int shots = 0;
        string last = "";
        float Since() => Time.realtimeSinceStartup - begun;
        Task run = null;
        while (Since() < 100f && night.Phase != NightPhase.Home)
        {
            await Task.Yield();
            if (Since() > 1f) worst = Mathf.Max(worst, Time.unscaledDeltaTime);
            if (turned < 0f && Night.Now.IsTurning) (turned, nextShot) = (Since(), 0f);
            if ((turned >= 0f || hasTurned) && over < 0f && !Night.Now.IsTurning && night.Phase == NightPhase.Demon && !night.IsDue) (over, nextShot) = (Since(), Since() + 0.3f);
            if (cried < 0f && over >= 0f && cry.isPlaying) cried = Since();
            if (caught < 0f && Him.Mood == HunterMood.Drags) caught = Since();
            if (met < 0f && over >= 0f && Him.At.Room == NightHands.Here) met = Since();
            string now = $"{night.Phase}{(Night.Now.IsTurning ? " film" : "")} {Him.Mood}, he in {NightHands.Name(Him.At.Room)}, player in {NightHands.Name(NightHands.Here)}, control {NightHands.Mine.HasControl}, looks {Night.Now.Looks:0.00}";
            if (now != last) Tell($"  {Since(),5:0.0} s: {last = now}");
            if (Since() >= nextShot && shots < 28)
            {
                nextShot = Since() + (turned >= 0f && over < 0f ? 1.1f : caught >= 0f ? 0.8f : 2.5f);
                ScreenCapture.CaptureScreenshot($"Temp/Shots/midnight_{shots++:00}.png");
            }
            // Three seconds to look, and then home.
            if (over >= 0f && Since() > over + 3f && run == null) run = GoHome(hands);
        }
        float ended = Since();
        await hands.Step("film, scream, demon", () =>
        {
            hands.Must(turned >= 0f != hasTurned, hasTurned ? "the film came again" : "no film");
            hands.Must(over >= 0f, "the film did not end");
            hands.Must(cried >= 0f, "he did not scream after the film");
            hands.Must(night.Phase == NightPhase.Home, $"the night did not end: {night.Phase}");
            return Task.FromResult($"film from {turned:0.0} to {over:0.0} s, scream at {cried:0.0} s with volume {cry.volume:0.00}, in the same room at {met:0.0} s, caught at {caught:0.0} s, night over at {ended:0.0} s, worst frame {worst * 1000f:0} ms, {shots} pictures");
        });
    });

    static async Task GoHome(NightHands hands)
    {
        try
        {
            await hands.Go(NightHands.Home);
            Tell("  the player is home");
            await hands.ClickDoor(NightHands.Home, Night.Now.DoorOut);
        }
        catch (Exception e) { Tell("  the way home ended: " + e.Message); }
    }

    // ---- What a player sees of him

    class Seen
    {
        float all, drawn, open, view, hunted, huntedView, on, off = 9f;
        int times;
        readonly List<float> lasts = new List<float>(), first = new List<float>();

        public void Add(float delta, bool isDrawn, bool isOpen, bool isView, bool isHunted, float far)
        {
            all += delta;
            if (isDrawn) drawn += delta;
            if (isOpen) open += delta;
            if (isHunted) hunted += delta;
            if (!isView)
            {
                off += delta;
                return;
            }
            view += delta;
            if (isHunted) huntedView += delta;
            if (off > 1f)
            {
                (times, on) = (times + 1, 0f);
                first.Add(far);
                lasts.Add(0f);
            }
            (on, off) = (on + delta, 0f);
            lasts[^1] = on;
        }

        public string Words()
        {
            float Part(float x) => 100f * x / Mathf.Max(1f, all);
            float Middle(List<float> of) => of.Count == 0 ? 0f : of.OrderBy(x => x).ElementAt(of.Count / 2);
            return $"{all:0} s outside: his room drawn {Part(drawn):0.0}%, nothing in between {Part(open):0.0}%, really in view {Part(view):0.0}% (hunting {Part(huntedView):0.0}, else {Part(view - huntedView):0.0}), hunted {Part(hunted):0.0}%; seen {times} times, every {all / Mathf.Max(1, times):0} s, for {Middle(lasts):0.0} s (middle), {lasts.Count(l => l > 5f)} longer than 5 s, first at {Middle(first):0.0} m (middle)";
        }
    }

    public static Task<string> Sight(float seconds) => Play("sight_", seconds, true, async hands =>
    {
        NightState night = Night.Now.State;
        var byPart = new[] { new Seen(), new Seen(), new Seen() };
        var all = new Seen();
        var mind = new System.Random(4);
        int escapes = 0, taken = 0, rounds = 0;
        bool isOn = true;
        Time.captureDeltaTime = 1f / 24f;
        async Task Watch()
        {
            while (isOn && NightHands.IsPlaying)
            {
                await Task.Yield();
                if (night.Phase != NightPhase.Out) continue;
                // The same evening again: the clock and nothing else.
                if (night.Left < 4f) (night.Left, rounds) = (Night.Length, rounds + 1);
                bool isHunted = Him.Mood == HunterMood.Hunts, isDrawn = Hunter.Now.Look.gameObject.activeInHierarchy;
                float far = isDrawn ? Flat(NightHands.Mine.transform.position, Hunter.Now.Look.transform.position) : 99f;
                if (NightHands.Here != NightHands.Home)
                {
                    Eyes(out bool isOpen, out bool isView);
                    all.Add(Time.deltaTime, isDrawn, isOpen, isView, isHunted, far);
                    byPart[Mathf.Clamp((int)(Night.Now.Danger * 3f), 0, 2)].Add(Time.deltaTime, isDrawn, isOpen, isView, isHunted, far);
                }
                // Somebody who plays gets away more often than not; these hands cannot.
                if (!(isHunted && far < 1.9f) && Him.Mood != HunterMood.Drags) continue;
                if (Him.Mood == HunterMood.Drags) taken++;
                escapes++;
                int[] rooms = Enumerable.Range(0, House.Now.Rooms.Length).Where(r => House.Now.Rooms[r] != null && r != NightHands.Home && House.Now.Way(Him.At.Room, r).Count > 2).ToArray();
                if (rooms.Length > 0) House.Now.Bring(NightHands.Inside(rooms[mind.Next(rooms.Length)]));
                Call(Rules, "Leaves");
            }
        }
        Task watch = Watch();
        var skip = new HashSet<int>();
        float end = NightHands.Clock + seconds - 50f;
        while (NightHands.Clock < end)
        {
            try
            {
                BagThing thing = NightHands.Nearest(t => Goods.Of(t.What).Size != Size.Large && !skip.Contains(t.Id));
                if (thing != null && mind.Next(4) > 0)
                {
                    skip.Add(thing.Id);
                    if (NightHands.Mines.Count > 1) Bags.Now.DropAll(NightHands.Me);
                    await hands.Take(thing.Id);
                }
                else
                {
                    int[] rooms = Enumerable.Range(0, House.Now.Rooms.Length).Where(r => House.Now.Rooms[r] != null && r != NightHands.Home && r != NightHands.Here && House.Now.Way(NightHands.Here, r).Count > 0).ToArray();
                    await hands.Go(rooms[mind.Next(rooms.Length)]);
                }
                // Looks around him, not only where he goes.
                float turn = mind.Next(2) == 0 ? 150f : -150f;
                for (float t = 0f; t < 1.2f; t += Time.deltaTime)
                {
                    NightHands.Mine.Look(new Vector2(turn * Time.deltaTime, 0f));
                    await hands.Frame();
                }
                if (skip.Count > 25) skip.Clear();
            }
            catch (NightHands.Trouble) { await hands.Frame(); }
        }
        isOn = false;
        await watch;
        Tell("all: " + all.Words());
        for (int i = 0; i < 3; i++) Tell($"part {i + 1} of 3 of the night: {byPart[i].Words()}");
        Tell($"{rounds} evenings over, got away {escapes} times, of which taken {taken}");
    });

    // Head, chest, hips, knees and hands of him: is there one with nothing in between, and is one of those on the screen.
    static void Eyes(out bool isOpen, out bool isView)
    {
        (isOpen, isView) = (false, false);
        DemonLook look = Hunter.Now.Look;
        if (!look.gameObject.activeInHierarchy) return;
        Camera view = Crew.Now.View;
        Vector3 from = view.transform.position;
        Walker him = look.Walker;
        foreach (Vector3 at in new[] { him.Head.position + him.Head.up * 0.15f, look.Chest.position, him.Body.position, him.Legs[0].Lower.position, him.Legs[1].Lower.position, him.Arms[0].End.position, him.Arms[1].End.position })
        {
            Vector3 way = at - from;
            bool isFree = true;
            foreach (RaycastHit hit in Physics.RaycastAll(from, way, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) isFree &= hit.collider is CharacterController || hit.transform.IsChildOf(look.transform) || hit.transform.IsChildOf(NightHands.Mine.transform);
            if (!isFree) continue;
            isOpen = true;
            Vector3 screen = view.WorldToViewportPoint(at);
            if (screen.z > 0f && screen.x is > 0f and < 1f && screen.y is > 0f and < 1f) isView = true;
        }
    }
}
