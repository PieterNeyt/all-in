using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// What the web of rooms costs and looks like in the hall: frame times with 0 to 4 doors open while he turns around, and pictures of every door shut, half open and open. Table: Temp/Shots/hall_doors.txt
//   bash AgentScripts/trial.sh Night TryHallDoors TryHallDoors.Run "[true]" 200
public static class TryHallDoors
{
    const string Log = "Temp/Shots/hall_doors.txt";
    // Frames slower than 60 a second.
    const float Slow = 16.67f;
    static float end;

    public static async Task<string> Run(bool withPictures)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        end = Time.realtimeSinceStartup + 190f;
        try
        {
            while (!NightHands.IsPlaying || !NightHands.Mine.HasControl) await Frame();
            await Wait(2f);
            Hunter.Now.enabled = false;
            foreach (Locks.Kind kind in Locks.All) Night.Now.Unlock(kind.Room);
            NightHands.Mine.HasControl = false;
            NightHands.State.Left = Night.Length;
            var doors = new List<int>();
            for (int port = 0; port < House.Ports(NightRing.Hall); port++)
            {
                int behind = House.Now.Behind(NightRing.Hall, port, out _);
                if (behind != NightRing.Stone && behind != NightRing.Bedroom && behind != NightRing.Ritual && behind != NightRing.Dining) doors.Add(port);
            }
            Tell($"{Screen.width}x{Screen.height}, {QualitySettings.names[QualitySettings.GetQualityLevel()]}, vsync {QualitySettings.vSyncCount}, order {string.Join(" ", NightHands.State.Order)}");
            Tell("doors of the hall: " + string.Join(", ", doors.Select(p => $"{NightRing.PortName(0, p)} > {NightHands.Name(House.Now.Behind(0, p, out _))}")));
            House.Now.Bring(new RoomSpot(NightRing.Hall, new Vector3(0f, 0f, 9f), 180f));
            await Wait(2f);
            Tell("open: middle, 99 of 100 and longest frame in ms, slower than 60 a second, graphics and main thread");
            for (int round = 0; round < 2; round++)
                for (int open = 0; open <= doors.Count; open++) Tell($"{open}: {await Turn(doors.Take(open).ToList())}");
            foreach (int port in doors) House.Now.Open(NightRing.Hall, port, false);
            await Wait(1.5f);
            if (withPictures) foreach (int port in doors) await Shoot(port);
            Tell("HALL DOORS DONE");
        }
        catch (Exception e) { Tell($"STOPPED {e.GetType().Name}: {e.Message} {e.StackTrace?.Split('\n')[0].Trim()}"); }
        return "\n" + File.ReadAllText(Log);
    }

    static async Task<string> Turn(List<int> open)
    {
        foreach (int port in open) House.Now.Open(NightRing.Hall, port, true);
        await Wait(1.5f);
        List<float> frames = new List<float>(), gpu = new List<float>(), main = new List<float>();
        var one = new FrameTiming[1];
        for (float turned = 0f; turned < 360f;)
        {
            // Left alone they fall shut.
            foreach (int port in open) if (!House.Now.IsDoorOpen(NightRing.Hall, port)) House.Now.Open(NightRing.Hall, port, true);
            float step = 90f * Time.unscaledDeltaTime;
            turned += step;
            NightHands.Mine.Look(new Vector2(step, 0f));
            FrameTimingManager.CaptureFrameTimings();
            await Frame();
            frames.Add(Time.unscaledDeltaTime * 1000f);
            if (FrameTimingManager.GetLatestTimings(1, one) == 0) continue;
            gpu.Add((float)one[0].gpuFrameTime);
            main.Add((float)one[0].cpuMainThreadFrameTime);
        }
        int slow = frames.Count(f => f > Slow);
        frames.Sort();
        return $"{Of(frames, 0.5f),5:0.0} {Of(frames, 0.99f),5:0.0} {frames[frames.Count - 1],5:0.0}   {slow} of {frames.Count}   {Of(gpu.OrderBy(v => v).ToList(), 0.5f):0.0} {Of(main.OrderBy(v => v).ToList(), 0.5f):0.0}";
    }

    static float Of(List<float> all, float share) => all.Count == 0 ? 0f : all[Mathf.Min(all.Count - 1, (int)(all.Count * share))];

    static async Task Shoot(int port)
    {
        Place(port, 4.5f, 0f);
        await Wait(1f);
        await Picture($"{port}_shut");
        Door door = House.Now.DoorOf(NightRing.Hall, port);
        House.Now.Open(NightRing.Hall, port, true);
        while (door.Swung < 0.4f) await Frame();
        Time.timeScale = 0f;
        await Picture($"{port}_half");
        Time.timeScale = 1f;
        await Wait(1.5f);
        await Picture($"{port}_open");
        Place(port, 2f, 0f);
        await Wait(0.6f);
        await Picture($"{port}_near");
        // From inside, back to the hall.
        int behind = House.Now.Behind(NightRing.Hall, port, out int own);
        RoomSpot spot = House.Now.PortOf(behind, own);
        House.Now.Bring(new RoomSpot(behind, spot.At - Quaternion.Euler(0f, spot.Turn, 0f) * Vector3.forward * 3.5f, spot.Turn));
        await Wait(1f);
        await Picture($"{port}_back");
        House.Now.Open(NightRing.Hall, port, false);
        await Wait(1.2f);
    }

    static void Place(int port, float far, float aside)
    {
        RoomSpot door = House.Now.PortOf(NightRing.Hall, port);
        Quaternion turn = Quaternion.Euler(0f, door.Turn, 0f);
        House.Now.Bring(new RoomSpot(NightRing.Hall, door.At - turn * new Vector3(aside, 0f, far), door.Turn));
    }

    static async Task Picture(string name)
    {
        ScreenCapture.CaptureScreenshot($"Temp/Shots/hd_{name}.png");
        await Frame();
        await Frame();
    }

    static void Tell(string line) => File.AppendAllText(Log, line + "\n");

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
}
