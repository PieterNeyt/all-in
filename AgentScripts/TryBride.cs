using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// The stone bride in the scene Night: every pose from near and far, still while somebody looks, coming when nobody does, a shut door, somebody who hides, and somebody she takes.
// bash AgentScripts/trial.sh Night TryBride TryBride.Run '[260]' 280. Output: Temp/Shots/bride.txt and bride_*.png.
public static class TryBride
{
    const string Log = "Temp/Shots/bride.txt", SaveKey = "Night kept by name", Backup = "Night kept before the bride";

    static NightHands hands;
    // The room of the trial: hers, with a place to hide.
    static int room;
    static Bride She => Bride.Now;
    static Vector3 Place => House.Now.World(She.State.At);

    public static async Task<string> Run(float seconds)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        void Tell(string line) => File.AppendAllText(Log, line + "\n");
        if (!PlayerPrefs.HasKey(Backup)) PlayerPrefs.SetString(Backup, PlayerPrefs.GetString(SaveKey, ""));
        PlayerPrefs.Save();
        var errors = new List<string>();
        void Hear(string words, string where, LogType kind) { if (kind != LogType.Log && kind != LogType.Warning) errors.Add(words + "  " + where.Split('\n')[0]); }
        Application.logMessageReceived += Hear;
        hands = new NightHands("Temp/Shots/bride_", seconds, Tell);
        try
        {
            await hands.Step("begin", Begin);
            await hands.Step("the poses", Poses);
            await hands.Step("still while he looks", Still);
            await hands.Step("comes when he does not look", Comes);
            await hands.Step("takes him, and a minion comes", Takes);
            await hands.Step("through an open door", OpenDoor);
            await hands.Step("a shut door", ShutDoor);
            await hands.Step("gives up on who hides", Hides);
        }
        catch (TimeoutException) { Tell("STOPPED: not everything was tried"); }
        finally
        {
            Application.logMessageReceived -= Hear;
            hands.LetGo();
            string words = PlayerPrefs.GetString(Backup);
            if (words == "") PlayerPrefs.DeleteKey(SaveKey);
            else PlayerPrefs.SetString(SaveKey, words);
            PlayerPrefs.DeleteKey(Backup);
            PlayerPrefs.Save();
        }
        foreach (string error in errors.Distinct().Take(6)) Tell("ERROR " + error);
        Tell(hands.Wrongs == 0 && errors.Count == 0 ? "BRIDE OK" : $"BRIDE NOT OK: {hands.Wrongs} wrong, {errors.Count} errors");
        return "\n" + File.ReadAllText(Log);
    }

    static async Task<string> Begin()
    {
        await hands.Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 40f);
        Hunter.Now.enabled = false;
        Maid.Now.enabled = false;
        NightHands.State.HasKey = true;
        House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
        await hands.Until("the clock to run", () => NightHands.State.Phase == NightPhase.Out, 14f);
        await hands.Until("her to stand somewhere", () => She.State.Mood == BrideMood.Stands, 4f);
        RoomSpot her = She.State.At;
        NpcGround ground = House.Now.Ground(her.Room);
        hands.Must(ground.Ports.All(p => (p - her.At).magnitude > 2.3f), "she stands before a door");
        string first = NightHands.Name(her.Room);
        room = House.Now.Rooms[her.Room].GetComponentInChildren<HidePlace>(true) != null ? her.Room : Enumerable.Range(2, House.Now.Rooms.Length - 2).First(r => IsGood(r) && Free(r, 3f) != null);
        if (room != her.Room) She.PutAt(Free(room, 3f).Value);
        return $"night {NightHands.State.Number}, first in {first}, tried in {NightHands.Name(room)}";
    }

    static bool IsGood(int r) => House.Now.Rooms[r] != null && !NightRooms.All[r].Has(RoomIs.Fixed | RoomIs.Strange | RoomIs.LowDoor | RoomIs.Slim | RoomIs.Narrow) && House.Now.Way(NightRing.Hall, r).Count > 0 && House.Now.Rooms[r].GetComponentInChildren<HidePlace>(true) != null;

    // Open floor, so far from every door.
    static RoomSpot? Free(int r, float offDoors)
    {
        NpcGround ground = House.Now.Ground(r);
        Bounds all = House.Now.Rooms[r].Bounds;
        for (float x = all.min.x; x < all.max.x; x += 0.4f)
            for (float z = all.min.z; z < all.max.z; z += 0.4f)
                if (ground.Stands(new Vector3(x, 0f, z), 0.6f, out Vector3 floor) && ground.Ports.All(p => (p - floor).magnitude > offDoors)) return new RoomSpot(r, floor);
        return null;
    }

    // With a free line to her, as near in front of her as it goes, and then with his eyes on her or with his back to her.
    static void Stand(float far, bool looks)
    {
        RoomSpot her = She.State.At;
        var castle = new HunterCastle(House.Now);
        NpcGround ground = House.Now.Ground(her.Room);
        for (float f = far; f > 1.5f; f -= 0.3f)
            for (int i = 0; i < 24; i++)
            {
                float turn = her.Turn + (i % 2 == 0 ? 1 : -1) * (i + 1) / 2 * 15f;
                if (!ground.Stands(her.At + Quaternion.Euler(0f, turn, 0f) * Vector3.forward * f, 0.35f, out Vector3 floor) || !castle.IsClear(her.Room, floor + Vector3.up * 1.6f, her.At + Vector3.up * 1.3f)) continue;
                House.Now.Bring(new RoomSpot(her.Room, floor, turn + 180f));
                Look(looks);
                return;
            }
        throw new NightHands.Trouble($"no place {far} m before her");
    }

    static void Look(bool atHer)
    {
        Vector3 eye = NightHands.Mine.Eye.position, to = Place + Vector3.up * 1.3f - eye;
        NightHands.LookAt(eye + (atHer ? to : new Vector3(-to.x, 0f, -to.z)));
    }

    static async Task Watch(float seconds, bool atHer)
    {
        for (float until = Time.time + seconds; Time.time < until;)
        {
            Look(atHer);
            await hands.Frame();
        }
    }

    static async Task<string> Poses()
    {
        foreach (BridePose pose in (BridePose[])Enum.GetValues(typeof(BridePose)))
        {
            She.State.Pose = pose;
            foreach ((string name, float far) in new[] { ("far", 5f), ("near", 1.8f) })
            {
                Stand(far, true);
                await Watch(0.5f, true);
                hands.Must(She.Poses[(int)pose].activeInHierarchy && She.Body.activeInHierarchy, $"{pose} is not shown");
                hands.Shoot($"{pose} {name}");
                await hands.Frame();
            }
        }
        She.State.Pose = BridePose.Prays;
        return $"{She.Poses.Length} poses";
    }

    // He stands with his back to her until she is awake.
    static async Task Wake()
    {
        She.WakeNow();
        for (float until = Time.time + 5f; She.State.Mood != BrideMood.Hunts;)
        {
            if (Time.time > until) throw new NightHands.Trouble($"she does not wake: {She.State.Mood}");
            Look(false);
            await hands.Frame();
        }
        // Tried apart: the lamps let her take a step.
        She.State.Flickers = false;
    }

    static async Task<string> Still()
    {
        Stand(5f, false);
        await Wake();
        Look(true);
        await hands.Frame();
        await hands.Frame();
        (RoomSpot was, BridePose pose) = (She.State.At, She.State.Pose);
        await Watch(5f, true);
        hands.Must((She.State.At.At - was.At).magnitude < 0.001f && She.State.At.Turn == was.Turn && She.State.Pose == pose, $"she moved {(She.State.At.At - was.At).magnitude:0.00} m");
        hands.Must((She.transform.position - Place).magnitude < 0.01f, "she is not drawn where she is");
        hands.Shoot("watched for five seconds");
        She.State.Flickers = true;
        int blinks = She.State.Blinks;
        for (float until = Time.time + 16f; She.State.Blinks == blinks && Time.time < until;) { Look(true); await hands.Frame(); }
        hands.Must(She.State.Blinks > blinks, "the lamps never went out");
        await Watch(1f, true);
        hands.Shoot("lamps out");
        await Watch(1f, true);
        hands.Must(She.State.Mood == BrideMood.Hunts, "the dark ended the hunt");
        She.State.Flickers = false;
        return $"still for 5 s, then {(She.State.At.At - was.At).magnitude:0.0} m in the dark";
    }

    static async Task<string> Comes()
    {
        Stand(5f, false);
        float from = Vector3.Distance(Place, NightHands.Mine.transform.position), began = Time.time;
        int stops = She.State.Stops;
        while (Vector3.Distance(Place, NightHands.Mine.transform.position) > 2.2f && She.State.Mood == BrideMood.Hunts)
        {
            if (Time.time > began + 12f) throw new NightHands.Trouble("she does not come");
            Look(false);
            await hands.Frame();
        }
        Look(true);
        await hands.Frame();
        await hands.Frame();
        hands.Shoot("behind him");
        hands.Must(She.State.Stops > stops, "she came without a sound");
        return $"from {from:0.0} to {Vector3.Distance(Place, NightHands.Mine.transform.position):0.0} m in {Time.time - began:0.0} s, {She.State.Pose}";
    }

    static async Task<string> Takes()
    {
        for (float until = Time.time + 12f; !She.HoldsMe;)
        {
            if (Time.time > until) throw new NightHands.Trouble($"she does not take him: {She.State.Mood}");
            Look(false);
            await hands.Frame();
        }
        await hands.Wait(0.7f);
        hands.Must(!NightHands.Mine.HasControl, "he can still walk");
        hands.Shoot("she has him");
        await hands.Until("a minion", () => Minions.Now.Has(NightHands.Me), BrideRules.Holds + 1f);
        hands.Must(NightHands.State.Lives[NightHands.Me] == NightRules.Lives - 1, $"{NightHands.State.Lives[NightHands.Me]} lives");
        hands.Must(She.State.Mood == BrideMood.Leaves, $"she is {She.State.Mood}");
        await hands.Wait(1f);
        hands.Shoot("the minion has him");
        // Hunter does nothing in this trial, so it has to give the control back here.
        Hunter.Now.LetGo(NightHands.Me);
        await hands.Until("the minion to let go", () => !Minions.Now.Has(NightHands.Me), 2f);
        NightHands.Mine.HasControl = true;
        House.Now.Bring(NightHands.Inside(NightRing.Hall));
        await hands.Until("her to stand elsewhere", () => She.State.Mood == BrideMood.Stands, 6f);
        hands.Must(She.State.At.Room != room && She.State.Pose == BridePose.Weeps, $"she is in {NightHands.Name(She.State.At.Room)}, {She.State.Pose}");
        return $"now in {NightHands.Name(She.State.At.Room)}";
    }

    static async Task<string> OpenDoor()
    {
        She.PutAt(Free(room, 3f).Value);
        (int own, int port) = House.Now.Way(room, NightRing.Hall)[0];
        int next = House.Now.Behind(own, port, out int behind);
        House.Now.Bring(NightHands.Before(next, behind, 4f));
        House.Now.Open(room, port, true);
        await hands.Until("the door to open", () => House.Now.IsDoorOpen(room, port), 2f);
        await Wake();
        float begun = Time.time;
        for (; She.State.At.Room != next; await hands.Frame())
        {
            // It falls shut when nobody is near.
            House.Now.Open(room, port, true);
            if (Time.time > begun + 25f || She.State.Mood != BrideMood.Hunts) throw new NightHands.Trouble($"she does not come through: {She.State.Mood} in {NightHands.Name(She.State.At.Room)}");
        }
        float took = Time.time - begun;
        hands.Shoot("came through the door");
        await hands.Wait(0.2f);
        She.PutAt(Free(room, 3f).Value);
        await hands.Until("her to let it be", () => { House.Now.Open(room, port, false); return She.State.Mood != BrideMood.Hunts; }, 30f);
        await hands.Wait(1f);
        return $"in {NightHands.Name(next)} after {took:0.0} s";
    }

    static async Task<string> ShutDoor()
    {
        She.PutAt(Free(room, 3f).Value);
        (int own, int port) = House.Now.Way(room, NightRing.Hall)[0];
        int next = House.Now.Behind(own, port, out int behind);
        House.Now.Bring(NightHands.Before(next, behind, 2.2f));
        House.Now.Open(room, port, true);
        await hands.Until("the door to open", () => House.Now.IsDoorOpen(room, port), 2f);
        await Wake();
        await hands.Until("her to be after him", () => She.State.Prey == NightHands.Me, 2f);
        // The rules of a door: nobody hits it twice within a second.
        await hands.Until("the door to shut", () => { House.Now.Open(room, port, false); return !House.Now.IsDoorOpen(room, port); }, 3f);
        hands.Must(She.State.At.Room == room, "she was through already");
        float shut = Time.time;
        await hands.Until("her to give up", () => { hands.Must(!She.HoldsMe, $"she took him: door open {House.Now.IsDoorOpen(room, port)}, she in {NightHands.Name(She.State.At.Room)}, he in {NightHands.Name(Crew.Now.At(NightHands.Me).Room)}, after {Time.time - shut:0.0} s"); return She.State.Mood != BrideMood.Hunts; }, 14f);
        hands.Must(She.State.Knocks > 0, "she did not knock");
        return $"gave up in {NightHands.Name(room)}";
    }

    static async Task<string> Hides()
    {
        await hands.Until("her to stand", () => She.State.Mood == BrideMood.Stands, 8f);
        She.PutAt(Free(room, 3f).Value);
        Stand(4f, false);
        await Wake();
        await hands.Frame();
        await hands.Frame();
        Hunter.Now.Hide(House.Now.Rooms[room].GetComponentInChildren<HidePlace>(true));
        hands.Must(Hunter.Now.IsHidden(NightHands.Me), "he does not hide");
        float began = Time.time;
        while (She.State.Mood == BrideMood.Hunts && Time.time < began + BrideRules.GivesUp + 10f)
        {
            Look(false);
            await hands.Frame();
        }
        float took = Time.time - began;
        Hunter.Now.ComeOut();
        hands.Must(She.State.Mood is BrideMood.Leaves or BrideMood.Stands && took > BrideRules.GivesUp - 5f && took < BrideRules.GivesUp + 5f, $"{She.State.Mood} after {took:0} s");
        return $"gave up after {took:0} s";
    }
}
