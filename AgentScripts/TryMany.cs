using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// The night with 60 made-up rooms: copies of the real ones with only their walls, lamps and doors. Does it load, does every doorway show the right room, and what does it cost.
// First, not playing: unity command --project-path . script run --file AgentScripts/TryMany.cs --entry TryMany.Build --args "[60]"
// Then: bash AgentScripts/trial.sh Menu TryMany TryMany.Run "[60]" 300        and with [0] the night as it is. Pictures: Temp/Shots/many_*.png
public static class TryMany
{
    const string ScenePath = "Assets/Scenes/Many.unity";
    static readonly Type[] kept = { typeof(Room), typeof(RoomLight), typeof(Door), typeof(UnityEngine.Rendering.Universal.UniversalAdditionalLightData) };

    // Three doors, so that every copy fits everywhere the real one does.
    static int[] Models => Enumerable.Range(2, NightRooms.All.Length - 2).Where(r => !NightRooms.All[r].Has(RoomIs.Fixed | RoomIs.Locked | RoomIs.End)).ToArray();
    static NightRoom Copy(int i, NightRoom real) => new NightRoom($"{real.Name} {i + 1}", real.Ports, real.Is, real.Up, real.Down);

    public static string Build(int count)
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Night.unity");
        House house = Object.FindAnyObjectByType<House>();
        int first = house.Rooms.Length;
        int[] models = Models;
        var rooms = house.Rooms.ToList();
        var doors = house.Doors.ToList();
        for (int i = 0; i < count; i++)
        {
            int model = models[i % models.Length], number = first + i;
            Room real = house.Rooms[model], copy = Object.Instantiate(real);
            copy.name = copy.Name = Copy(i, NightRooms.All[model]).Name;
            copy.transform.position = Vector3.down * (1000f + 100f * number);
            foreach (House.RoomDoor door in house.Doors.Where(d => d.Room == model)) doors.Add(new House.RoomDoor { Room = number, Port = door.Port, Door = Same(door.Door, real, copy), Dark = Same(door.Dark.transform, real, copy).gameObject, Bricks = Same(door.Bricks.transform, real, copy).gameObject });
            // Twice: some only go when what needs them is gone.
            for (int k = 0; k < 2; k++) foreach (MonoBehaviour part in copy.GetComponentsInChildren<MonoBehaviour>(true)) if (part != null && !kept.Contains(part.GetType())) Object.DestroyImmediate(part);
            rooms.Add(copy);
        }
        (house.Rooms, house.Doors) = (rooms.ToArray(), doors.ToArray());
        EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), ScenePath);
        return $"{house.Rooms.Length} rooms, {house.Doors.Length} doors";
    }

    static T Same<T>(T part, Room from, Room to) where T : Component => to.GetComponentsInChildren<T>(true)[Array.IndexOf(from.GetComponentsInChildren<T>(true), part)];

    public static async Task<string> Run(int count)
    {
        var told = new List<string>();
        var hands = new NightHands($"Temp/Shots/many_{count}_", 280f, _ => { });
        try
        {
            int[] models = Models;
            NightRooms.Try(NightRooms.All.Concat(Enumerable.Range(0, count).Select(i => Copy(i, NightRooms.All[models[i % models.Length]]))).ToArray());
            NightSave.Choose(false);
            float began = Time.realtimeSinceStartup;
            await EditorSceneManager.LoadSceneAsyncInPlayMode(count == 0 ? "Assets/Scenes/Night.unity" : ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
            told.Add($"{House.Now.Rooms.Count(r => r != null)} rooms, loaded in {Time.realtimeSinceStartup - began:0.0} s");
            await hands.Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 60f);
            await hands.Wait(2f);
            told.Add($"playing after {Time.realtimeSinceStartup - began:0.0} s, memory {Profiler.GetTotalAllocatedMemoryLong() / 1048576} MB, graphics {Profiler.GetAllocatedMemoryForGraphicsDriver() / 1048576} MB");
            Hunter.Now.enabled = false;
            NightState state = NightHands.State;
            (state.HasKey, state.Phase, state.Left) = (true, NightPhase.Out, 900f);
            var seen = new HashSet<int>();
            var times = new List<float>();
            double longest = 0;
            int most = 0, wrong = 0;
            for (uint seed = 1; seed <= 6; seed++)
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                state.Order = House.Now.Deal(seed * 7919u, state.Opened);
                longest = Math.Max(longest, watch.Elapsed.TotalMilliseconds);
                int[] rooms = Enumerable.Range(2, NightRing.Most - 2).Where(r => House.Now.Rooms[r] != null && NightRing.IsOpened(state.Opened, r) && NightRing.IsThere(state.Order, r)).ToArray();
                foreach (int room in rooms.OrderBy(r => seen.Contains(r) ? 1 : 0).Take(6))
                {
                    seen.Add(room);
                    House.Now.Bring(NightHands.Inside(room));
                    for (int port = 0; port < House.Ports(room); port++) House.Now.Open(room, port, true);
                    await hands.Wait(1f);
                    int[] stand = Enumerable.Range(0, NightRing.Most).Where(House.Now.IsPlaced).ToArray();
                    most = Math.Max(most, stand.Length);
                    if (stand.Select(Doorway.SlotOf).Distinct().Count() != stand.Length || stand.Any(r => Doorway.SlotOf(r) < Doorway.First)) wrong++;
                    for (int i = 0; i < 20; i++)
                    {
                        await hands.Frame();
                        times.Add(Time.unscaledDeltaTime * 1000f);
                    }
                    // Through every open door: another room, with its own light and nothing of a third one.
                    if (seed <= 2) hands.Shoot($"{seed} {NightHands.Name(room)}");
                }
            }
            times.Sort();
            told.Add($"{seen.Count} rooms seen, at most {most} stand at once, {wrong} times two with one slot; a frame {times[times.Count / 2]:0.0} ms, one in a hundred {times[times.Count * 99 / 100]:0.0} ms; dealt in {longest:0} ms at most");
        }
        catch (Exception wrong)
        {
            told.Add("STOPPED " + wrong);
        }
        return string.Join("\n", told);
    }
}
