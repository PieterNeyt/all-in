using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// The clock room and the shrinking corridor: placed in every castle, all loot taken, walked by the demon, and out of again with something large.
// trial.sh Night TryNewRooms TryNewRooms.Run '[540, "all"]' 580, or only: castles, ground, loot, large, demon. Log: Temp/Shots/new_rooms.txt
public static class TryNewRooms
{
    const string Log = "Temp/Shots/new_rooms.txt", Backup = "Night kept before the trial";
    static readonly int[] New = { NightRing.Clock, NightRing.Shrinking };
    const System.Reflection.BindingFlags Hidden = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
    static HunterState Him => Hunter.Now.State;

    public static async Task<string> Run(float seconds, string what)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        void Tell(string line) => File.AppendAllText(Log, line + "\n");
        string key = (string)typeof(NightSave).GetField("Key", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetRawConstantValue();
        if (!PlayerPrefs.HasKey(Backup)) PlayerPrefs.SetString(Backup, PlayerPrefs.GetString(key, ""));
        PlayerPrefs.Save();
        var hands = new NightHands("Temp/Shots/new_", seconds, Tell);
        try { await Play(hands, what); }
        catch (TimeoutException) { Tell("STOPPED: not everything was tried"); }
        finally
        {
            hands.LetGo();
            string words = PlayerPrefs.GetString(Backup);
            if (words == "") PlayerPrefs.DeleteKey(key);
            else PlayerPrefs.SetString(key, words);
            PlayerPrefs.DeleteKey(Backup);
            PlayerPrefs.Save();
        }
        Tell(hands.Wrongs == 0 ? "NEW ROOMS OK" : $"NEW ROOMS NOT OK: {hands.Wrongs} wrong");
        return "\n" + File.ReadAllText(Log);
    }

    static async Task Play(NightHands hands, string what)
    {
        bool Does(string part) => what == "all" || what == part;
        await hands.Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 40f);
        Hunter.Now.enabled = false;
        if (Does("castles")) await hands.Step("castles", () => Task.FromResult(Castles(hands)));
        Night.Now.State.HasKey = true;
        Night.Now.State.Phase = NightPhase.Out;
        await hands.Wait(0.5f);
        Night.Now.State.Left = Night.Length;
        foreach (int room in New)
        {
            string name = NightHands.Name(room);
            if (Does("ground")) await hands.Step($"{name}: ground", () => Task.FromResult(Ground(hands, room)));
            if (Does("loot"))
                foreach (Stash stash in House.Now.Rooms[room].GetComponentsInChildren<Stash>(true).OrderBy(s => s.Number)) await hands.Step($"{name}: {stash.Number} {stash.Kind} {stash.Most}", () => Take(hands, room, stash));
            if (Does("large"))
                foreach (Good good in new[] { Good.Skeleton, Good.GoldChair, Good.GoldClock, Good.Bust }) await hands.Step($"{name}: out with {Goods.Of(good).Name}", () => Carry(hands, room, good));
            if (Does("demon")) await hands.Step($"{name}: the demon", () => Demon(hands, room));
        }
    }

    // Every set of rooms that can be open, many seeds: both rooms can always be reached from the hall.
    static string Castles(NightHands hands)
    {
        const int Seeds = 60;
        int dealt = 0;
        double longest = 0, all = 0;
        for (int set = 0; set < 8; set++)
        {
            bool[] opened = NightRooms.Free;
            (opened[3], opened[5], opened[NightRing.Dining]) = ((set & 1) != 0, (set & 2) != 0, (set & 4) != 0);
            for (uint seed = 0; seed < Seeds; seed++)
            {
                var watch = System.Diagnostics.Stopwatch.StartNew();
                int[] order = House.Now.Deal(seed * 7919u + (uint)set, opened);
                double took = watch.Elapsed.TotalMilliseconds;
                (longest, all, dealt) = (Math.Max(longest, took), all + took, dealt + 1);
                foreach (int room in New) if (NightRing.IsThere(order, room) && NightRing.IsOpened(opened, room) && NightRing.Way(order, opened, NightRing.Bedroom, room).Count == 0) hands.Must(false, $"no way to {NightHands.Name(room)}, seed {seed}, set {set}");
            }
        }
        return $"{dealt} castles, {all / dealt:0.0} ms each, {longest:0} ms at most";
    }

    // The floor of the demon: between all doors, and to before every hiding place.
    static string Ground(NightHands hands, int room)
    {
        NpcGround ground = House.Now.Ground(room);
        var castle = new HunterCastle(House.Now);
        var way = new List<Vector3>();
        Vector3[] doors = ground.Ports.Select((p, i) => p - ground.PortsOut[i] * 0.9f).ToArray();
        foreach (Vector3 a in doors) foreach (Vector3 b in doors) if (a != b && !ground.Route(a, b, way)) hands.Must(false, $"no way from {a} to {b}");
        int stashes = 0;
        foreach (HunterPlace place in castle.Places(room)) foreach (Vector3 a in doors) if (!ground.Route(a, place.Front, way) || (way[way.Count - 1] - place.Front).magnitude > 0.7f) hands.Must(false, $"no way from {a} to before {castle.HideOf(place.Code).name}");
        foreach (Stash stash in House.Now.Rooms[room].GetComponentsInChildren<Stash>(true)) stashes++;
        return $"{doors.Length} doors, {castle.Places(room).Count} hiding places, {stashes} places for loot";
    }

    static async Task<string> Take(NightHands hands, int room, Stash stash)
    {
        Transform inside = House.Now.Rooms[room].transform;
        Vector3 at = inside.InverseTransformPoint(stash.transform.position);
        House.Now.Bring(NightHands.FreeAt(room, new Vector3(at.x * 0.6f, at.y > 2.9f ? 3f : 0f, at.z * 0.9f)));
        await hands.Wait(0.3f);
        foreach (BagThing old in Bags.Now.State.Things.Where(t => t.At.Room == room).ToArray()) Bags.Now.Remove(old);
        Bags.Now.Lay(Good.PocketWatch, new RoomSpot(room, at, (Quaternion.Inverse(inside.rotation) * stash.transform.rotation).eulerAngles.y));
        BagThing watch = Bags.Now.State.Things.Last();
        watch.Place = stash.Number;
        await hands.Wait(0.2f);
        try { return await hands.Take(watch.Id); }
        catch (NightHands.Trouble) { hands.Shoot($"stuck {room} {stash.Number}"); throw; }
        finally { Bags.Now.Remove(watch); }
    }

    // From the middle through every door that leads somewhere.
    static async Task<string> Carry(NightHands hands, int room, Good good)
    {
        string said = "";
        for (int port = 0; port < NightRing.Ports(room); port++)
        {
            int behind = House.Now.Behind(room, port, out _);
            if (behind == NightRing.Stone || NightRing.IsLocked(NightHands.State.Order, NightHands.State.Opened, room, port)) continue;
            // In the corridor at the small end, so that the whole of it is walked with it.
            House.Now.Bring(NightHands.FreeAt(room, room == NightRing.Shrinking ? new Vector3(0f, 0f, port == NightRing.Next ? -7f : 7f) : new Vector3(0f, 0f, -2.5f)));
            await hands.Wait(0.4f);
            Bags.Now.Lay(good, NightHands.Beside());
            int id = Bags.Now.State.Last;
            await hands.Wait(0.4f);
            await hands.Take(id);
            await hands.Wait(0.6f);
            try
            {
                await hands.Go(behind);
                await hands.Go(room);
                said += $"out to {NightHands.Name(behind)} and in again, ";
            }
            catch (NightHands.Trouble) { hands.Shoot($"stuck {room} {good}"); throw; }
            finally
            {
                Bags.Now.DropAll(NightHands.Me);
                foreach (BagThing thing in Bags.Now.State.Things.Where(t => t.Id == id).ToArray()) Bags.Now.Remove(thing);
            }
        }
        return said;
    }

    // Called to the far end from behind a door, and left alone: he crosses the room and looks into the hiding places. The pendulum hangs still while he is near.
    static async Task<string> Demon(NightHands hands, int room)
    {
        int port = Enumerable.Range(0, NightRing.Ports(room)).First(p => House.Now.Behind(room, p, out _) != NightRing.Stone && !NightRing.IsLocked(NightHands.State.Order, NightHands.State.Opened, room, p));
        int behind = House.Now.Behind(room, port, out int own);
        HidePlace place = House.Now.Rooms[room].GetComponentsInChildren<HidePlace>(true).First(h => h.Kind == HideKind.Cupboard && h.Leaf != null);
        Transform inside = House.Now.Rooms[room].transform;
        House.Now.Bring(new RoomSpot(room, inside.InverseTransformPoint(place.transform.TransformPoint(0f, 0f, 0.9f))));
        await hands.Wait(1f);
        Transform pendulum = room == NightRing.Clock ? UnityEngine.Object.FindAnyObjectByType<NightPendulum>().Pendulum : null;
        float widest = 0f;
        for (float until = Time.time + 4f; pendulum != null && Time.time < until; await hands.Frame()) widest = Mathf.Max(widest, Mathf.Abs(Mathf.DeltaAngle(0f, pendulum.localEulerAngles.z)));
        if (pendulum != null) hands.Must(widest > 15f, $"the pendulum swings only {widest:0} degrees");
        Hunter.Now.enabled = true;
        await hands.Wait(0.2f);
        Hunter.Now.Hide(place);
        await hands.Wait(0.5f);
        hands.Must(Hunter.Now.IsHidden(NightHands.Me), "he is not hidden");
        Him.Mood = HunterMood.Wanders;
        NpcGround before = House.Now.Ground(behind);
        Him.At = NightHands.FreeAt(behind, before.Ports[own] - before.PortsOut[own] * 1.5f);
        await hands.Wait(1f);
        if (pendulum != null) hands.Must(Mathf.Abs(Mathf.DeltaAngle(0f, pendulum.localEulerAngles.z)) < 0.1f, "the pendulum still swings with him behind the door");
        var stood = new HashSet<int>();
        var walked = new HashSet<Vector2Int>();
        var low = new Vector3(99f, 0f, 99f);
        Vector3 high = -low, was = Vector3.zero;
        string moods = "";
        HunterMood last = HunterMood.Away;
        float still = 0f, longest = 0f;
        int shots = 0;
        var castle = new HunterCastle(House.Now);
        Time.timeScale = 2f;
        try
        {
            float begun = Time.time, next = 0f;
            while (Time.time - begun < 100f && Him.Mood != HunterMood.Drags)
            {
                Night.Now.State.Left = Night.Length * 0.6f;
                if (Time.time > next && Him.Mood != HunterMood.Searches && Him.Mood != HunterMood.Hunts)
                {
                    Hunter.Now.Call(NightHands.FreeAt(room, new Vector3(0f, 0f, next % 2f < 1f ? 6.5f : -3f)), 0.4f);
                    next = Time.time + 25f;
                }
                await hands.Frame();
                if (Him.Mood != last) moods += $" {last = Him.Mood}";
                if (Him.At.Room != room) continue;
                // Sent to every hiding place one after the other, and he walks there himself.
                if (walked.Count > 12 && Him.Mood is HunterMood.Wanders or HunterMood.Listens && castle.Places(room).OrderBy(p => castle.HideOf(p.Code) == place).FirstOrDefault(p => !stood.Contains(p.Code)) is HunterPlace next1 && next1.Front != default)
                {
                    object rules = typeof(Hunter).GetField("rules", Hidden).GetValue(Hunter.Now);
                    var toSearch = (List<HunterPlace>)typeof(HunterRules).GetField("toSearch", Hidden).GetValue(rules);
                    typeof(HunterRules).GetMethod("Search", Hidden).Invoke(rules, null);
                    toSearch.Clear();
                    toSearch.Add(next1);
                }
                if (Him.Before >= 0) stood.Add(Him.Before);
                walked.Add(new Vector2Int(Mathf.RoundToInt(Him.At.At.x), Mathf.RoundToInt(Him.At.At.z)));
                (low, high) = (Vector3.Min(low, Him.At.At), Vector3.Max(high, Him.At.At));
                still = (Him.At.At - was).sqrMagnitude < 1e-6f ? still + Time.deltaTime : 0f;
                (longest, was) = (Mathf.Max(longest, still), Him.At.At);
                if (shots < 6 && walked.Count > shots * 5 + 2) hands.Shoot($"demon {room} {shots++}");
            }
        }
        finally
        {
            Time.timeScale = 1f;
            hands.Shoot($"demon {room} end");
            Hunter.Now.ComeOut();
            Him.Mood = HunterMood.Away;
            Hunter.Now.enabled = false;
        }
        hands.Must(stood.Count(c => HunterPlace.RoomOf(c) == room) == castle.Places(room).Count || last == HunterMood.Drags, $"he stood before {stood.Count} hiding places;{moods}");
        return $"from {NightHands.Name(behind)}; walked {walked.Count} m2, x {low.x:0.0} to {high.x:0.0}, z {low.z:0.0} to {high.z:0.0}; before {string.Join(", ", stood.Select(c => castle.HideOf(c).name + " " + c % HunterPlace.PerRoom))}; stood still {longest:0.0} s at most;{moods}";
    }
}
