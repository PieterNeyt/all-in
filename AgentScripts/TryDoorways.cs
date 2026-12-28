using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Unity.Profiling;
using UnityEngine;

// Walks through every door of the castle in both directions and measures what a player could notice of it: long frames, garbage, and a picture that changes at once.
//   bash AgentScripts/trial.sh Night TryDoorways TryDoorways.Run "[540, \"\"]" 580          every door
//   bash AgentScripts/trial.sh Night TryDoorways TryDoorways.Run "[120, \"Hall Under\"]" 160   only the doors of which the name has these words
// Before and after a change: the same door names, the second run of each, at 1920x1080. Table: Temp/Shots/doorways.txt. Without the hunter, and without the door of the bedroom.
// still: two pictures of the same place, the noise of the picture itself. opens: the first frame of the door, with the leaves still shut.
// step: two centimetres before the threshold. cross: the same two centimetres over it. Opens has to look like still, and cross like step.
public static class TryDoorways
{
    const string Log = "Temp/Shots/doorways.txt", Kept = "Night kept by name";
    // Metres a second, metres before and behind a door, and frames until the picture is at rest.
    const float Pace = 3f, Far = 2.2f, Beyond = 1.8f, Near = 0.03f, Little = 0.01f;
    const int Rest = 20, Skips = 4;
    // Of 255: from here on a pixel really changed.
    const float Changed = 6f;

    // Of a part of the walk: the longest frame, the most garbage and the most time to put the solid parts in their new places.
    struct Cost
    {
        public float Longest, Middle, Garbage, Sync, Late;
        public override string ToString() => $"{Middle,5:0.0} {Longest,6:0.0} {Garbage,6:0} {Sync,5:0.0} {Late,5:0.0}";
    }

    static readonly List<string> lines = new List<string>();
    static float end;

    public static async Task<string> Run(float seconds, string only)
    {
        Directory.CreateDirectory("Temp/Shots");
        lines.Clear();
        end = Time.realtimeSinceStartup + seconds;
        string save = PlayerPrefs.GetString(Kept, "");
        bool hadSave = PlayerPrefs.HasKey(Kept);
        try
        {
            await Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 40f);
            await Wait(2f);
            Hunter.Now.enabled = false;
            foreach (Locks.Kind kind in Locks.All) Night.Now.Unlock(kind.Room);
            Night.Now.Look(NightHands.State.KeyPlace);
            Night.Now.TakeKey();
            await Until("the key", () => NightHands.State.HasKey, 3f);
            House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
            await Until("the clock to run", () => NightHands.State.Phase == NightPhase.Out, 12f);
            NightHands.Mine.HasControl = false;
            lines.Add($"{Screen.width}x{Screen.height}, {QualitySettings.names[QualitySettings.GetQualityLevel()]}, vsync {QualitySettings.vSyncCount}, {SystemInfo.graphicsDeviceName}, {(Application.isEditor ? "editor" : "built game")}");
            lines.Add("Milliseconds: middle and longest frame; KB of garbage in the worst frame; ms of SyncTransforms and of all LateUpdates in the worst frame. Pictures: mean change of 255, and how many percent of the pixels changed.");
            lines.Add($"{"door",-44} | {"opening",-31} | {"walking through",-31} | {"looking back",-31} | {"still",-12} | {"opens",-12} | {"step",-12} | {"cross",-12} | light");
            foreach ((int room, int port) in Doors())
            {
                int behind = House.Now.Behind(room, port, out int own);
                if (only != "" && !Name(room, port).Contains(only) && !Name(behind, own).Contains(only)) continue;
                await Measure(room, port);
                await Measure(behind, own);
            }
            lines.Add("DOORWAYS DONE");
        }
        catch (Exception e) { lines.Add($"STOPPED: {e.GetType().Name} {e.Message}"); }
        finally
        {
            Time.timeScale = 1f;
            // The end of a night would have kept this trial over the game of the player.
            if (hadSave) PlayerPrefs.SetString(Kept, save); else PlayerPrefs.DeleteKey(Kept);
            PlayerPrefs.Save();
        }
        string report = string.Join("\n", lines) + "\n";
        File.WriteAllText(Log, report);
        return "\n" + report;
    }

    // Every doorway once, from one of its sides.
    static List<(int room, int port)> Doors()
    {
        var doors = new List<(int room, int port)>();
        for (int room = 0; room < House.Now.Rooms.Length; room++)
            for (int port = 0; House.Now.Rooms[room] != null && port < House.Ports(room); port++)
            {
                int behind = House.Now.Behind(room, port, out int own);
                if (behind == NightRing.Stone || House.Now.IsLocked(room, port) || room == NightHands.Home || behind == NightHands.Home || doors.Contains((behind, own))) continue;
                doors.Add((room, port));
            }
        return doors;
    }

    static string Name(int room, int port) => $"{NightHands.Name(room)} {NightRing.PortName(room, port)}";

    static async Task Measure(int room, int port)
    {
        // All doors take longer than one night.
        NightHands.State.Left = Night.Length;
        int behind = House.Now.Behind(room, port, out int own);
        Door door = House.Now.DoorOf(room, port), other = House.Now.DoorOf(behind, own);
        string name = $"{Name(room, port)} > {NightHands.Name(behind)}";

        // First out of the doorway: it does not shut on anybody.
        await Before(room, port);
        await Shut(room, port, door, other);
        await Wait(1f);
        House.Now.Open(room, port, true);
        Cost opening = await Record(() => door.Swung < 0.99f);
        (Vector3 sill, Vector3 way, float turn) = Sill(room, port);
        float past = -Far;
        Cost walking = await Record(() =>
        {
            past += Pace * Time.deltaTime;
            Put(sill, way, turn, past);
            return past < Beyond;
        });
        if (House.Now.Here != behind) lines.Add($"WRONG {name}: he is in {NightHands.Name(House.Now.Here)}");
        float turned = 0f;
        Cost back = await Record(() =>
        {
            turned += 300f * Time.deltaTime;
            NightHands.Mine.Look(new Vector2(300f * Time.deltaTime, 0f));
            return turned < 180f;
        });

        await Before(room, port);
        await Shut(room, port, door, other);
        await Wait(1f);
        Time.timeScale = 0f;
        await Settle();
        Color32[] first = await Picture(), second = await Picture();
        House.Now.Open(room, port, true);
        Color32[] third = await Picture();
        string still = Change(first, second), opens = Change(second, third);
        Time.timeScale = 1f;
        await Until("the door to open", () => door.Swung >= 0.99f, 8f);
        Put(sill, way, turn, -Near);
        // The lamps with a shadow are chosen four times a second and take their time.
        await Wait(1.5f);
        Time.timeScale = 0f;
        Put(sill, way, turn, -Near);
        await Settle();
        first = await Picture();
        Put(sill, way, turn, -Little);
        second = await Picture();
        if (House.Now.Here != room) lines.Add($"WRONG {name}: over the threshold too early");
        Put(sill, way, turn, Little);
        third = await Picture();
        if (House.Now.Here != behind) lines.Add($"WRONG {name}: not over the threshold");
        Time.timeScale = 1f;
        lines.Add($"{name,-44} | {opening} | {walking} | {back} | {still} | {opens} | {Change(first, second)} | {Change(second, third)} | {Bright(second):0.0} > {Bright(third):0.0}");
        File.WriteAllText(Log, string.Join("\n", lines) + "\n");
    }

    static async Task Before(int room, int port)
    {
        RoomSpot door = House.Now.PortOf(room, port);
        House.Now.Bring(new RoomSpot(room, door.At - Quaternion.Euler(0f, door.Turn, 0f) * Vector3.forward * Far, door.Turn));
        await Wait(1f);
    }

    static async Task Shut(int room, int port, Door door, Door other)
    {
        House.Now.Open(room, port, false);
        await Until("the door to shut", () => door.IsShut && other.IsShut, 8f);
    }

    // The middle of the threshold in the world, the way out and the turn of whoever goes there. The room he leaves stays where it is.
    static (Vector3 sill, Vector3 way, float turn) Sill(int room, int port)
    {
        RoomSpot door = House.Now.PortOf(room, port);
        float turn = House.Now.Rooms[room].transform.eulerAngles.y + door.Turn;
        return (House.Now.World(door), Quaternion.Euler(0f, turn, 0f) * Vector3.forward, turn);
    }

    static void Put(Vector3 sill, Vector3 way, float turn, float past) => NightHands.Mine.Place(sill + way * past + Vector3.up * 0.03f, turn, 0f);

    // ---- Time

    static async Task Frame()
    {
        int now = Time.frameCount;
        while (Time.frameCount == now) await Task.Yield();
        if (Time.realtimeSinceStartup > end) throw new TimeoutException("the time of the trial is over");
    }

    static async Task Wait(float seconds)
    {
        for (float until = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < until;) await Frame();
    }

    static async Task Settle()
    {
        for (int i = 0; i < Rest; i++) await Frame();
    }

    static async Task Until(string what, Func<bool> isSo, float seconds)
    {
        for (float until = Time.realtimeSinceStartup + seconds; !isSo();)
        {
            if (Time.realtimeSinceStartup > until) throw new TimeoutException("waited for " + what);
            await Frame();
        }
    }

    // As long as it goes on, and two frames more: what a frame cost is only known in the next one.
    static async Task<Cost> Record(Func<bool> goesOn)
    {
        using ProfilerRecorder garbage = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame"), sync = ProfilerRecorder.StartNew(new ProfilerMarker("Physics.SyncTransforms")), late = ProfilerRecorder.StartNew(new ProfilerMarker("LateBehaviourUpdate"));
        var frames = new List<float>();
        var worst = new Cost();
        for (int left = 2; left > 0;)
        {
            if (!goesOn()) left--;
            await Frame();
            frames.Add(Time.unscaledDeltaTime * 1000f);
            (worst.Garbage, worst.Sync, worst.Late) = (Mathf.Max(worst.Garbage, garbage.LastValue / 1024f), Mathf.Max(worst.Sync, sync.LastValue * 1e-6f), Mathf.Max(worst.Late, late.LastValue * 1e-6f));
        }
        frames.Sort();
        (worst.Middle, worst.Longest) = (frames[frames.Count / 2], frames[frames.Count - 1]);
        return worst;
    }

    // ---- Pictures

    // The whole screen at the end of this frame, one in so many pixels. Back at the beginning of the next.
    static async Task<Color32[]> Picture()
    {
        await Awaitable.EndOfFrameAsync();
        Texture2D whole = ScreenCapture.CaptureScreenshotAsTexture();
        Color32[] all = whole.GetPixels32();
        int wide = whole.width, high = whole.height;
        UnityEngine.Object.Destroy(whole);
        var few = new List<Color32>(all.Length / (Skips * Skips));
        for (int y = 0; y < high; y += Skips)
            for (int x = 0; x < wide; x += Skips) few.Add(all[y * wide + x]);
        await Frame();
        return few.ToArray();
    }

    static string Change(Color32[] a, Color32[] b)
    {
        float sum = 0f;
        int changed = 0;
        for (int i = 0; i < a.Length; i++)
        {
            float off = (Mathf.Abs(a[i].r - b[i].r) + Mathf.Abs(a[i].g - b[i].g) + Mathf.Abs(a[i].b - b[i].b)) / 3f;
            sum += off;
            if (off > Changed) changed++;
        }
        return $"{sum / a.Length,5:0.00} {100f * changed / a.Length,5:0.0}%";
    }

    static float Bright(Color32[] picture) => (float)picture.Average(p => (p.r + p.g + p.b) / 3.0);
}
