using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// The doors as the player sees them in the night: every doorway from both sides, shut and half open, and one of them in moments.
//   bash AgentScripts/trial.sh Night SeeDoorsNight SeeDoorsNight.Run "[400, \"\"]" 440        every doorway
//   bash AgentScripts/trial.sh Night SeeDoorsNight SeeDoorsNight.Moments "[200, \"Clock room\", 1.0, 1.5]" 240   the door to that room, from 1.0 m, at 1.5 m high
// Pictures: Temp/Shots/night door *.png. Half open is checked: every wood of the old door is gone, and the leaves hang where they hung.
public static class SeeDoorsNight
{
    const string Folder = "Temp/Shots/", Kept = "Night kept by name";
    const float Far = 2.5f;

    static float end;
    static readonly List<string> lines = new List<string>();

    public static Task<string> Run(float seconds, string only) => InNight(seconds, async () =>
    {
        foreach ((int room, int port) in Doors())
        {
            int behind = House.Now.Behind(room, port, out int own);
            if (only != "" && !Name(room).Contains(only) && !Name(behind).Contains(only)) continue;
            await Side(room, port);
            await Side(behind, own);
        }
    });

    public static Task<string> Moments(float seconds, string to, float far, float high) => InNight(seconds, async () =>
    {
        (int room, int port) = Doors().SelectMany(d => new[] { d, (House.Now.Behind(d.room, d.port, out int own), own) }).First(d => Name(House.Now.Behind(d.Item1, d.Item2, out _)) == to);
        await Before(room, port, far, high);
        for (int i = 0; i < 3; i++)
        {
            await Take($"night moment {to} {i}");
            await Wait(1.2f);
        }
        House.Now.Open(room, port, true);
        Door door = House.Now.DoorOf(room, port);
        for (int i = 3; i < 9; i++)
        {
            await Until("the door to go on", () => door.Swung >= (i - 2) / 6f - 0.02f, 8f);
            Time.timeScale = 0f;
            await Take($"night moment {to} {i}");
            Time.timeScale = 1f;
        }
    });

    static async Task Side(int room, int port)
    {
        NightHands.State.Left = Night.Length;
        int behind = House.Now.Behind(room, port, out int own);
        Door door = House.Now.DoorOf(room, port), other = House.Now.DoorOf(behind, own);
        await Before(room, port, Far, 0f);
        House.Now.Open(room, port, false);
        await Until("the door to shut", () => door.IsShut && other.IsShut, 8f);
        await Wait(1.2f);
        string name = $"night door {Name(room)} to {Name(behind)}";
        await Take(name + " shut");
        House.Now.Open(room, port, true);
        await Until("half open", () => door.Swung >= 0.45f, 8f);
        Time.timeScale = 0f;
        await Take(name + " half");
        Time.timeScale = 1f;
        int skins = door.GetComponentsInChildren<MeshRenderer>().Count(r => r.enabled && !r.forceRenderingOff && r.sharedMaterial != null);
        lines.Add($"{Name(room),-20} {NightRing.PortName(room, port),-10} shows {Name(behind),-20} {skins} parts, creaks {door.Creaks[0].name}, thud {door.Thud.name}");
    }

    static async Task Before(int room, int port, float far, float high)
    {
        RoomSpot door = House.Now.PortOf(room, port);
        House.Now.Bring(new RoomSpot(room, door.At - Quaternion.Euler(0f, door.Turn, 0f) * Vector3.forward * far, door.Turn));
        await Wait(1f);
        if (high > 0f) NightHands.Mine.Eye.position = new Vector3(NightHands.Mine.Eye.position.x, NightHands.Mine.transform.position.y + high, NightHands.Mine.Eye.position.z);
    }

    static string Name(int room) => NightHands.Name(room);

    // Every doorway once, from one of its sides.
    static List<(int room, int port)> Doors()
    {
        var doors = new List<(int room, int port)>();
        for (int room = 0; room < House.Now.Rooms.Length; room++)
            for (int port = 0; House.Now.Rooms[room] != null && port < House.Ports(room); port++)
            {
                int behind = House.Now.Behind(room, port, out int own);
                if (behind == NightRing.Stone || House.Now.IsLocked(room, port) || doors.Contains((behind, own))) continue;
                doors.Add((room, port));
            }
        return doors;
    }

    static async Task<string> InNight(float seconds, Func<Task> look)
    {
        Directory.CreateDirectory(Folder);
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
            await look();
            lines.Add("DOORS SEEN");
        }
        catch (Exception e) { lines.Add($"STOPPED: {e.GetType().Name} {e.Message} {e.StackTrace?.Split('\n')[0].Trim()}"); }
        finally
        {
            Time.timeScale = 1f;
            if (hadSave) PlayerPrefs.SetString(Kept, save); else PlayerPrefs.DeleteKey(Kept);
            PlayerPrefs.Save();
        }
        string report = string.Join("\n", lines);
        File.WriteAllText(Folder + "night_doors.txt", report + "\n");
        return "\n" + report;
    }

    static async Task Take(string name)
    {
        await Awaitable.EndOfFrameAsync();
        Texture2D whole = ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Folder + name + ".png", whole.EncodeToPNG());
        UnityEngine.Object.Destroy(whole);
        await Frame();
    }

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
}
