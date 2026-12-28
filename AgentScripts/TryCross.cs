using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;

// Where the long frame on a threshold comes from: walks back and forth through the doors of the hall and tells the costly parts of the longest frame. Table: Temp/Shots/cross.txt
//   bash AgentScripts/trial.sh Night TryCross TryCross.Run "[]" 120
public static class TryCross
{
    const string Log = "Temp/Shots/cross.txt";
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
    static float end;

    public static async Task<string> Run()
    {
        File.WriteAllText(Log, "");
        end = Time.realtimeSinceStartup + 110f;
        try
        {
            while (!NightHands.IsPlaying || !NightHands.Mine.HasControl) await Frame();
            for (int i = 0; i < 120; i++) await Frame();
            Hunter.Now.enabled = false;
            foreach (Locks.Kind kind in Locks.All) Night.Now.Unlock(kind.Room);
            NightHands.Mine.HasControl = false;
            NightHands.State.Left = Night.Length;
            var known = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(known);
            HashSet<string> scripts = UnityEngine.Object.FindObjectsByType<MonoBehaviour>().Where(m => m.GetType().Assembly == typeof(House).Assembly).Select(m => m.GetType().Name).ToHashSet();
            string[] names = known.Select(ProfilerRecorderHandle.GetDescription).Where(d => d.UnitType == ProfilerMarkerDataUnit.TimeNanoseconds && (d.Name.StartsWith("Physics.") || d.Name.StartsWith("Gfx.") || d.Name.StartsWith("GC") || d.Name.Contains("Pipeline") || d.Name.Contains("Shader") || d.Name.Contains("Cull") || d.Name.Contains("Loop") || d.Name.EndsWith("Update") || d.Name.Contains("[Invoke]") && scripts.Contains(d.Name.Split('.')[0]))).Select(d => d.Name).Distinct().ToArray();
            ProfilerRecorder[] all = names.Select(n => new ProfilerRecorder(n, 1, ProfilerRecorderOptions.SumAllSamplesInFrame | ProfilerRecorderOptions.WrapAroundWhenCapacityReached | ProfilerRecorderOptions.StartImmediately)).ToArray();
            MethodInfo arrange = typeof(House).GetMethod("Arrange", Hidden);
            for (int port = 0; port < House.Ports(NightRing.Hall); port++)
            {
                int behind = House.Now.Behind(NightRing.Hall, port, out int own);
                if (behind == NightRing.Stone || behind == NightRing.Bedroom) continue;
                for (int round = 0; round < 2; round++)
                {
                    await Walk(NightRing.Hall, port, all, names, round);
                    await Walk(behind, own, all, names, round);
                }
            }
            foreach (ProfilerRecorder one in all) one.Dispose();
            File.AppendAllText(Log, "CROSS DONE\n");
        }
        catch (Exception e) { File.AppendAllText(Log, $"STOPPED {e.GetType().Name}: {e.Message}\n"); }
        return "\n" + File.ReadAllText(Log);
    }

    static async Task Walk(int room, int port, ProfilerRecorder[] all, string[] names, int round)
    {
        RoomSpot door = House.Now.PortOf(room, port);
        House.Now.Bring(new RoomSpot(room, door.At - Quaternion.Euler(0f, door.Turn, 0f) * Vector3.forward * 1.2f, door.Turn));
        House.Now.Open(room, port, true);
        for (float until = Time.realtimeSinceStartup + 1.5f; Time.realtimeSinceStartup < until;) await Frame();
        float turn = House.Now.Rooms[room].transform.eulerAngles.y + door.Turn;
        Vector3 sill = House.Now.World(door), way = Quaternion.Euler(0f, turn, 0f) * Vector3.forward;
        float longest = 0f, middle = 0f;
        int count = 0;
        string worst = "";
        bool isOver = false;
        for (float past = -1.2f; past < 1.2f;)
        {
            past += 3f * Time.deltaTime;
            NightHands.Mine.Place(sill + way * past + Vector3.up * 0.03f, turn, 0f);
            await Frame();
            // The recorders tell of the frame before, as deltaTime does.
            float took = Time.unscaledDeltaTime * 1000f;
            middle += took;
            count++;
            if (took <= longest) continue;
            longest = took;
            isOver = past > 0f;
            worst = string.Join(", ", names.Select((name, i) => (name, time: all[i].Valid ? all[i].LastValue / 1e6f : 0f)).Where(p => p.time > 0.8f).OrderByDescending(p => p.time).Take(14).Select(p => $"{p.name} {p.time:0.0}"));
        }
        File.AppendAllText(Log, $"{NightHands.Name(room)} > {NightRing.PortName(room, port)}, round {round}: average {middle / count:0.0}, longest {longest:0.0} {(isOver ? "after" : "before")} the threshold: {worst}\n");
    }

    static async Task Frame()
    {
        int now = Time.frameCount;
        while (Time.frameCount == now) await Task.Yield();
        if (Time.realtimeSinceStartup > end) throw new TimeoutException("out of time");
    }
}
