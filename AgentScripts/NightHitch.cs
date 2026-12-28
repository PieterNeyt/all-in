using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Unity.Profiling;
using UnityEngine;

// The twenty longest frames of two walks through all rooms, and what happened in them. Everything is drawn for the first time in walk 1, so what is long only there needs a warm-up.
//   bash AgentScripts/trial.sh Night NightHitch NightHitch.Walk "[270, false]" 290      without the warm-up
//   bash AgentScripts/trial.sh Night NightHitch NightHitch.Walk "[270, true]" 290       after the warm-up; walk 1 has to look like walk 2
// Shaders that were compiled once stay in Library, so throw away the first run and compare the second of each.
// Everything: Temp/Shots/night_hitch.txt. Without the hunter. In the editor shaders are compiled too, so there walk 1 is slower than in the built game.
public static class NightHitch
{
    const string Log = "Temp/Shots/night_hitch.txt", Kept = "Night kept by name";
    const int Longest = 20;
    // Milliseconds from which a frame is seen as a hitch.
    const float Long = 33f;

    // What Unity itself measures, in milliseconds. What it does not know under that name says 0.
    static readonly string[] Markers = { "EditorLoop", "BehaviourUpdate", "LateBehaviourUpdate", "Physics.SyncTransforms", "Shader.CreateGPUProgram", "Shader.CompileGPUProgram", "CreateGraphicsPipelineImpl", "Mesh.CreateMesh", "Texture.AwakeFromLoad", "Instantiate", "GC.Collect", "Gfx.WaitForPresentOnGfxThread" };

    class Moment
    {
        public string Part, What;
        public float Took;
    }

    static readonly List<Moment> frames = new List<Moment>();
    static readonly List<string> events = new List<string>();
    static string part = "";
    static float end;
    static bool isOver;
    static string warmed;

    public static async Task<string> Walk(float seconds, bool warms)
    {
        Directory.CreateDirectory("Temp/Shots");
        frames.Clear();
        events.Clear();
        warmed = "none";
        (part, isOver, end) = ("begin", false, Time.realtimeSinceStartup + seconds);
        string stopped = "", save = PlayerPrefs.GetString(Kept, "");
        bool hadSave = PlayerPrefs.HasKey(Kept);
        Task recording = null;
        try
        {
            await Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 40f);
            await Wait(2f);
            Hunter.Now.enabled = false;
            House.Now.DoorMoved += Tell;
            recording = Record();
            if (warms) await Warm();
            part = "begin";
            foreach (Locks.Kind kind in Locks.All) Night.Now.Unlock(kind.Room);
            Night.Now.Look(NightHands.State.KeyPlace);
            Night.Now.TakeKey();
            await Until("the key", () => NightHands.State.HasKey, 3f);
            part = "stare";
            House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
            await Until("the clock to run", () => NightHands.State.Phase == NightPhase.Out, 12f);
            House.Now.Bring(NightHands.Inside(NightRing.Hall));
            part = "walk 1";
            await Around();
            part = "walk 2";
            await Around();
            part = "caught";
            Night.Now.Tie(NightHands.Me);
            await Until("the night to be over", () => NightHands.State.Phase == NightPhase.Home, 5f);
            await Wait(2f);
        }
        catch (Exception e) { stopped = $"STOPPED in {part}: {e.GetType().Name} {e.Message}\n"; }
        finally
        {
            isOver = true;
            if (House.Now != null) House.Now.DoorMoved -= Tell;
            if (recording != null) await recording;
            // The end of the night has kept this trial over the game of the player.
            if (hadSave) PlayerPrefs.SetString(Kept, save); else PlayerPrefs.DeleteKey(Kept);
            PlayerPrefs.Save();
        }
        string report = stopped + Report();
        File.WriteAllText(Log, report);
        return "\n" + report;
    }

    // What Passage does behind its cover, without the limit of time. The Editor would draw something else as long as a shader is not compiled, so here it waits for them.
    static async Task Warm()
    {
        part = "warm-up";
        bool wasLate = UnityEditor.ShaderUtil.allowAsyncCompilation;
        UnityEditor.ShaderUtil.allowAsyncCompilation = false;
        Warmup.Forget();
        try { for (IEnumerator warm = Warmup.Run(60f); warm.MoveNext();) await Frame(); }
        finally { UnityEditor.ShaderUtil.allowAsyncCompilation = wasLate; }
        warmed = Warmup.Last;
    }

    static void Tell(int room, int port, bool isOpen) => events.Add($"door {(isOpen ? "opens" : "shuts")}: {NightHands.Name(room)} {NightRing.PortName(room, port)}");

    // Through every door that leads somewhere, once, with a look around behind it.
    static async Task Around()
    {
        House house = House.Now;
        var doors = new List<(int room, int port)>();
        for (int room = 0; room < house.Rooms.Length; room++)
            for (int port = 0; house.Rooms[room] != null && port < House.Ports(room); port++)
            {
                int behind = house.Behind(room, port, out int own);
                if (behind != NightRing.Stone && !house.IsLocked(room, port) && room != NightHands.Home && behind != NightHands.Home && !doors.Contains((behind, own))) doors.Add((room, port));
            }
        foreach ((int room, int port) in doors)
        {
            // Two walks take longer than one night.
            NightHands.State.Left = Night.Length;
            int behind = house.Behind(room, port, out int own);
            house.Bring(Before(room, port, true));
            await Wait(0.3f);
            house.Open(room, port, true);
            await Until("the door to open", () => house.DoorOf(room, port).Swung > 0.9f, 8f);
            house.Bring(Before(behind, own, false));
            for (float until = Time.realtimeSinceStartup + 1.5f; Time.realtimeSinceStartup < until;)
            {
                NightHands.Mine.Look(new Vector2(300f * Time.unscaledDeltaTime, 0f));
                await Frame();
            }
            house.Open(room, port, false);
            await Until("the door to shut", () => house.DoorOf(room, port).IsShut, 8f);
        }
    }

    static RoomSpot Before(int room, int port, bool looksOut)
    {
        RoomSpot door = House.Now.PortOf(room, port);
        return new RoomSpot(room, door.At - Quaternion.Euler(0f, door.Turn, 0f) * Vector3.forward * 1.4f, door.Turn + (looksOut ? 0f : 180f));
    }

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

    static async Task Until(string what, Func<bool> isSo, float seconds)
    {
        for (float until = Time.realtimeSinceStartup + seconds; !isSo();)
        {
            if (Time.realtimeSinceStartup > until) throw new TimeoutException("waited for " + what);
            await Frame();
        }
    }

    // ---- Every frame

    static async Task Record()
    {
        ProfilerRecorder[] costs = Array.ConvertAll(Markers, name => ProfilerRecorder.StartNew(new ProfilerMarker(name)));
        ProfilerRecorder garbage = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "GC Allocated In Frame");
        AudioClip[] clips = Mixer.Here.Clips;
        bool[] unpacked = Array.ConvertAll(clips, c => c.loadState == AudioDataLoadState.Loaded), shown = new bool[House.Now.Rooms.Length], drawn = new bool[shown.Length];
        for (int i = 0; i < shown.Length; i++) shown[i] = drawn[i] = House.Now.Rooms[i] != null && House.Now.Rooms[i].IsShown;
        int here = House.Now.Here, things = Bags.Now.State.Things.Count, collected = GC.CollectionCount(0);
        NightPhase phase = NightHands.State.Phase;
        string before = "";
        try
        {
            // Out of the frame in which this was made.
            await Task.Yield();
            while (!isOver && House.Now != null)
            {
                await Task.Yield();
                for (int i = 0; i < shown.Length; i++)
                {
                    bool isShown = House.Now.Rooms[i] != null && House.Now.Rooms[i].IsShown;
                    if (isShown != shown[i]) events.Add($"{House.Now.Rooms[i].Name} {(isShown ? drawn[i] ? "shown" : "SHOWN FOR THE FIRST TIME" : "hidden")}");
                    shown[i] = isShown;
                    drawn[i] |= isShown;
                }
                for (int i = 0; i < clips.Length; i++)
                {
                    if (unpacked[i] || clips[i].loadState != AudioDataLoadState.Loaded) continue;
                    unpacked[i] = true;
                    events.Add($"sound unpacked: {clips[i].name} {clips[i].length:0.0} s");
                }
                if (here != House.Now.Here) events.Add($"he is in {NightHands.Name(here = House.Now.Here)}");
                if (phase != NightHands.State.Phase) events.Add($"phase {phase = NightHands.State.Phase}");
                if (things != Bags.Now.State.Things.Count) events.Add($"{things} things became {things = Bags.Now.State.Things.Count}");
                if (collected != GC.CollectionCount(0)) events.Add($"garbage collected ({collected = GC.CollectionCount(0)})");
                string now = string.Join(", ", events);
                events.Clear();
                // The time is that of the frame before this one: what was seen then, and at the end of it, belongs to it.
                string cost = string.Join(", ", costs.Select((c, i) => (ms: c.LastValue * 1e-6f, name: Markers[i])).Where(c => c.ms >= 1f).OrderByDescending(c => c.ms).Select(c => $"{c.name} {c.ms:0}"));
                frames.Add(new Moment { Part = part, Took = Time.unscaledDeltaTime * 1000f, What = $"{(before == "" && now == "" ? "nothing new, looks around" : string.Join(" | ", new[] { before, now }.Where(s => s != "")))}  [{cost}; garbage {garbage.LastValue / 1024f:0} KB]" });
                before = now;
            }
        }
        finally
        {
            foreach (ProfilerRecorder cost in costs) cost.Dispose();
            garbage.Dispose();
        }
    }

    static string Report()
    {
        if (frames.Count == 0) return "no frames\n";
        var lines = new List<string> { $"{Screen.width}x{Screen.height}, {QualitySettings.names[QualitySettings.GetQualityLevel()]}, vsync {QualitySettings.vSyncCount}, {SystemInfo.graphicsDeviceType}, {SystemInfo.graphicsDeviceName}, {(Application.isEditor ? "editor" : "built game")}, warm-up: {warmed}" };
        foreach (var group in frames.GroupBy(f => f.Part))
        {
            float[] all = group.Select(f => f.Took).OrderBy(t => t).ToArray();
            lines.Add($"{group.Key,-8} {all.Length,6} frames, middle {all[all.Length / 2],5:0.0} ms, 99% below {all[all.Length * 99 / 100],5:0.0}, longest {all[all.Length - 1],6:0.0}, {all.Count(t => t > Long)} above {Long:0} ms");
        }
        lines.AddRange(frames.OrderByDescending(f => f.Took).Take(Longest).Select(f => $"{f.Took,6:0.0} ms  {f.Part,-7} {f.What}"));
        lines.Add("HITCH DONE");
        return string.Join("\n", lines) + "\n";
    }
}
