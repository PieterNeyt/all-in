using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

// Another castle every night: how many rooms, where one can hide in an end, every impossible doorway in a picture, and a whistle of a friend one to four rooms away: bash AgentScripts/trial.sh Night TryCastle TryCastle.Run "[400]" 420
public static class TryCastle
{
    const string Log = "Temp/Shots/castle.txt", Backup = "Night kept before the trial";
    const int Hides = 2;

    static void Tell(string line) => File.AppendAllText(Log, line + "\n");
    static string SaveKey => (string)typeof(NightSave).GetField("Key", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).GetRawConstantValue();
    static int Friend => NightHands.Me == 0 ? 1 : 0;
    static RoomSpot stands;
    static bool goesOn;

    public static async Task<string> Run(float seconds)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        if (!PlayerPrefs.HasKey(Backup)) PlayerPrefs.SetString(Backup, PlayerPrefs.GetString(SaveKey, ""));
        PlayerPrefs.Save();
        var hands = new NightHands("Temp/Shots/castle_", seconds, Tell);
        try
        {
            await hands.Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 60f);
            Application.runInBackground = true;
            Hunter.Now.enabled = false;
            NightHands.State.HasKey = true;
            House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
            await hands.Until("the night", () => NightHands.State.Phase == NightPhase.Out, 20f);
            foreach (int number in new[] { 1, 3, 5 }) await hands.Step($"night {number}", () => Look(hands, number));
            await hands.Step("whistle", () => Whistle(hands));
        }
        catch (Exception e) { Tell("STOPPED " + e); }
        finally
        {
            goesOn = false;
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

    static async Task<string> Look(NightHands hands, int number)
    {
        NightState state = NightHands.State;
        state.Left = 900f;
        state.Order = House.Now.Deal(state.Seed + (uint)number * 7919u, state.Opened, number);
        await hands.Wait(0.5f);
        int[] there = Enumerable.Range(0, NightRing.Most).Where(r => NightRing.IsThere(state.Order, r)).ToArray();
        // The Glutton has none on purpose.
        int[] bare = there.Where(r => r != NightRing.Glutton && NightCast.IsEnd(state.Opened, r) && !NightRooms.All[r].Has(RoomIs.Fixed) && House.Now.Rooms[r].GetComponentsInChildren<HidePlace>(true).Length < Hides).ToArray();
        int[] odd = state.Order.Where(join => NightWeb.IsOdd(NightRing.Own(join), NightRing.Against(join))).ToArray();
        foreach (int join in odd)
        {
            int own = NightRing.Own(join), room = NightRing.RoomOf(own), port = NightRing.PortOf(own);
            RoomSpot door = House.Now.PortOf(room, port);
            House.Now.Bring(NightHands.Before(room, port, 2.2f));
            House.Now.Open(room, port, true);
            await hands.Wait(1.2f);
            NightHands.LookAt(House.Now.World(door) + Vector3.up * 1.4f);
            await hands.Frame();
            hands.Shoot($"{number} {NightHands.Name(room)} to {NightHands.Name(NightRing.RoomOf(NightRing.Against(join)))}");
            await hands.Frame();
        }
        int loop = NightWeb.LoopOf(state.Order);
        hands.Must(bare.Length == 0, "too few places to hide in " + string.Join(", ", bare.Select(NightHands.Name)));
        return $"{there.Length} rooms, {NightWeb.CountOdd(state.Order)} impossible, {odd.Length} in pictures, at most {NightWeb.Depths(state.Order).Max()} doors from the hall{(loop < 0 ? "" : $", {NightHands.Name(loop)} leads back")}";
    }

    // The friend stands as if he came from another computer, and his number goes up as when he whistles.
    static async Task<string> Whistle(NightHands hands)
    {
        NightState state = NightHands.State;
        House.Now.Bring(NightHands.Inside(NightRing.Hall));
        await hands.Wait(0.5f);
        var whistles = Object.FindAnyObjectByType<Whistles>();
        stands = NightHands.Inside(NightRing.Hall);
        goesOn = true;
        Keep();
        var told = new List<string>();
        for (int doors = 1; doors <= 4; doors++)
        {
            int room = Enumerable.Range(2, NightRing.Most - 2).FirstOrDefault(r => NightRing.IsThere(state.Order, r) && NightRing.Way(state.Order, NightRooms.Every, NightRing.Hall, r).Count == doors);
            if (room == 0) continue;
            stands = NightHands.Inside(room);
            await hands.Wait(0.5f);
            whistles.State.Times[Friend]++;
            await hands.Frame();
            await hands.Frame();
            AudioSource heard = Object.FindObjectsByType<AudioSource>().FirstOrDefault(s => s.isPlaying && s.clip != null && s.clip.name.StartsWith($"Whistle {Friend + 1}"));
            hands.Must(heard != null == doors <= 3, $"{doors} doors away it is {(heard == null ? "not " : "")}heard");
            if (heard != null) told.Add($"{doors} doors: {heard.volume:0.00} at {Vector3.Distance(heard.transform.position, NightHands.Mine.Eye.position):0.0} m");
            await hands.Wait(2f);
        }
        int mine = whistles.State.Times[NightHands.Me];
        await hands.Push(Do.Whistle);
        await hands.Wait(0.3f);
        hands.Must(whistles.State.Times[NightHands.Me] == mine + 1, "the key does not whistle");
        return string.Join(", ", told);
    }

    static async void Keep()
    {
        while (goesOn && Crew.Now != null)
        {
            Crew.Now.Hear(990, Friend, new Moved { At = Time.unscaledTime, Scene = Crew.Now.gameObject.scene.buildIndex, Room = stands.Room, Body = new BodyState { Place = stands.At, Turn = stands.Turn }, Him = new RoomSpot(-1, Vector3.zero) });
            await Awaitable.NextFrameAsync();
        }
    }
}
