using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

// Alone in the scene Night: the shop, the key for what is in the hand, two hands on one door, a shroom with loot in the pocket, and falling out of the castle.
public static class TryWishes
{
    const string Log = "Temp/Shots/game_wishes.txt", SaveKey = "Night kept by name", Backup = "Night kept before the shroom";
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    static int Me => NightHands.Me;
    static Player Mine => NightHands.Mine;
    static NightState State => NightHands.State;
    static Trips Trips => Trips.Now;
    static Tripping Trip => Trips.Plan.Trip;

    public static async Task<string> Run(string what, float seconds)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, what + "\n");
        void Tell(string line) => File.AppendAllText(Log, line + "\n");
        if (!PlayerPrefs.HasKey(Backup)) PlayerPrefs.SetString(Backup, PlayerPrefs.GetString(SaveKey, ""));
        PlayerPrefs.Save();
        var errors = new List<string>();
        void Hear(string words, string where, LogType kind) { if (kind != LogType.Log && kind != LogType.Warning) errors.Add(words + "  " + where.Split('\n')[0]); }
        Application.logMessageReceived += Hear;
        var hands = new NightHands($"Temp/Shots/game_wishes_{what}_", seconds, Tell);
        try
        {
            await Shop_(hands);
            await Begin(hands);
            await Horn(hands);
            await Door(hands);
            await Shroom(hands);
            await Fall(hands);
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
        Tell(hands.Wrongs == 0 && errors.Count == 0 ? "WISHES OK" : $"WISHES NOT OK: {hands.Wrongs} wrong, {errors.Count} errors");
        return "\n" + File.ReadAllText(Log);
    }

    static Task Begin(NightHands hands) => hands.Step("out of the bedroom", async () =>
    {
        await hands.Until("the player to get up", () => NightHands.IsPlaying && Mine.HasControl, 40f);
        // He would come and end it.
        Hunter.Now.enabled = false;
        State.HasKey = true;
        House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
        await hands.Until("the clock to run", () => State.Phase == NightPhase.Out, 14f);
        House.Now.Bring(NightHands.Inside(NightRing.Hall));
        await hands.Wait(0.5f);
        return $"order {string.Join(" ", State.Order)}, {Bags.Now.State.Things.Count(t => t.At.Room == NightRing.Drug)} things lie in the drug room";
    });

    static Task Shop_(NightHands hands) => hands.Step("the shop", async () =>
    {
        await hands.Until("the player to get up", () => NightHands.IsPlaying && Mine.HasControl, 40f);
        State.Phase = NightPhase.Home;
        await hands.Wait(1f);
        ShopPage.Open();
        for (int i = 0; i < 3; i++)
        {
            ShopPage page = UnityEngine.Object.FindAnyObjectByType<ShopPage>();
            typeof(ShopPage).GetMethod("Turn", Hidden).Invoke(page, new object[] { i });
            await hands.Wait(0.6f);
            hands.Shoot("shop " + i);
        }
        typeof(Sheet).GetMethod("Close", Hidden | BindingFlags.Public).Invoke(UnityEngine.Object.FindAnyObjectByType<ShopPage>(), null);
        await hands.Wait(0.5f);
        return $"night {NightRules.LongOf(2)} s, recipe of {KettleRules.Steps} steps";
    });

    static (int room, int port) Way => (NightRing.Hall, Enumerable.Range(0, House.Ports(NightRing.Hall)).First(p => p != NightRing.Left && House.Now.Behind(NightRing.Hall, p, out _) != NightRing.Stone && !House.Now.IsLocked(NightRing.Hall, p) && !House.Now.IsDoorOpen(NightRing.Hall, p)));

    static Task Horn(NightHands hands) => hands.Step("the horn before a door", async () =>
    {
        (int room, int port) = Way;
        Bags.Now.Hand(Me, Good.Horn);
        House.Now.Bring(NightHands.Before(room, port, 1.4f));
        await hands.Wait(0.5f);
        await hands.Says(House.Now.DoorOf(room, port));
        hands.Shoot("horn at door");
        int blown = Tools.Now.State.Blows[Me];
        await hands.Push(Do.Use);
        await hands.Until("the door to open", () => House.Now.IsDoorOpen(room, port), 2f);
        hands.Must(Tools.Now.State.Blows[Me] == blown, "the horn was blown with the key of the door");
        await hands.Wait(1f);
        await hands.Push(Do.Tool);
        await hands.Until("the horn", () => Tools.Now.State.Blows[Me] == blown + 1, 2f);
        hands.Must(House.Now.IsDoorOpen(room, port), "the door shut with the key of the horn");
        House.Now.Open(room, port, false);
        await hands.Wait(1f);
        return $"door {room} {port} {State.Phase}";
    });

    static Task Door(NightHands hands) => hands.Step("two hands on one door", async () =>
    {
        (int room, int port) = Way;
        var line = (HouseDoors)typeof(House).GetField("Line", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(House.Now);
        line.Want(room, port, true);
        await hands.Wait(0.35f);
        line.Want(room, port, false);
        await hands.Wait(0.2f);
        hands.Must(House.Now.IsDoorOpen(room, port), "the second hand shut it again");
        await hands.Wait(0.6f);
        line.Want(room, port, false);
        await hands.Wait(0.3f);
        hands.Must(!House.Now.IsDoorOpen(room, port), "it cannot be shut later");
        return $"opens once {State.Phase}";
    });

    static Task Shroom(NightHands hands) => hands.Step("a shroom", async () =>
    {
        foreach (BagThing old in NightHands.Mines) Bags.Now.Remove(old);
        Bags.Now.Hand(Me, Good.GreenShroom);
        await hands.Wait(0.5f);
        string free = Mine.Told;
        hands.Shoot("shroom free");
        await hands.Down(Do.Tool);
        await hands.Until("the trip", () => Trips.SecondsOf(Me) > 0f, 4f);
        await hands.Up();
        Trips.GoTo(9999f);
        await hands.Until("the trip to end", () => Trips.SecondsOf(Me) < 0f, 20f);
        return $"says {free}";
    });

    static Task Fall(NightHands hands) => hands.Step("out of the castle", async () =>
    {
        await hands.Wait(1f);
        RoomSpot stood = NightHands.At;
        Bags.Now.Hand(Me, Good.Horn);
        Mine.Place(Mine.transform.position + Vector3.down * 40f, 0f, 0f);
        // Not with hands.Wait: that puts back who falls.
        bool died = false;
        float after = Time.time;
        for (; !died && Time.time < after + 6f; await Task.Yield()) died = Night.Now.IsDead(Me);
        after = Time.time - after;
        BagThing body = Bags.Now.State.Things.Find(t => t.What == Goods.BodyOf(Me)), horn = Bags.Now.State.Things.Find(t => t.What == Good.Horn && !t.IsCarried);
        RoomSpot at = Crew.Now.At(Me);
        var floors = (LastFloor[])typeof(Crew).GetField("floors", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Crew.Now);
        RoomSpot now = Crew.Now.Stands(Me);
        string seen = $"phase {State.Phase} stood {stood.Room} {stood.At:0.0}, is {now.Room} {now.At:0.0}, last floor {floors[Me].Spot.Room} {floors[Me].Spot.At:0.0} fallen {floors[Me].HasFallen}, loose {Night.Now.IsLoose(Me)} turning {Night.Now.IsTurning} film {House.Now.Film} trips {Trips.Now.IsTripping(Me)} porch {GreatDoor.Now.HasOnPorch(House.Now.World(now))} hidden {Hunter.Now.IsHidden(Me)} ducts {Ducts.Now.Holds(Me)}";
        hands.Must(died, "he lives; " + seen);
        hands.Must(at.Room == stood.Room && (at.At - stood.At).magnitude < 1f, $"he stood at {stood.At} in {stood.Room} and lies at {at.At} in {at.Room}");
        hands.Must(body != null && Mathf.Abs(body.At.At.y - stood.At.y) < 1f, "his body is not on the floor");
        hands.Must(horn != null && Mathf.Abs(horn.At.At.y - stood.At.y) < 1f, "what he had is not on the floor");
        hands.Shoot("fell");
        return $"dead after {after:0.0} s, body at {body?.At.At:0.0}, horn at {horn?.At.At:0.0}, stood at {stood.At:0.0}, then {State.Phase}";
    });
}
