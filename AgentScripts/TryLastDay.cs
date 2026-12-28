using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

// The last day on foot, alone: Gerald asks, the road to the mirror with its locks, the stages that go on by themselves, and back to the front door. Pictures only of the first road.
//   bash AgentScripts/trial.sh Night TryLastDay TryLastDay.Run "[3]" 580        the road that many times, each with another seed
//   bash AgentScripts/trial.sh Night TryLastDay TryLastDay.Looks "[]" 200       bedroom and mirror from the same places, and the cage corner
public static class TryLastDay
{
    const string Log = "Temp/Shots/lastday.txt", Kept = "Night kept by name";

    static async Task<string> Play(string pictures, float seconds, System.Func<NightHands, Task> what)
    {
        File.WriteAllText(Log, "");
        bool hadSave = PlayerPrefs.HasKey(Kept);
        string save = PlayerPrefs.GetString(Kept, "");
        var hands = new NightHands($"Temp/Shots/lastday_{pictures}", seconds, line => File.AppendAllText(Log, line + "\n"));
        try
        {
            await hands.Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 60f);
            await what(hands);
            File.AppendAllText(Log, $"DONE, {hands.Wrongs} wrong\n");
        }
        catch (System.Exception e) { File.AppendAllText(Log, $"STOPPED {e.GetType().Name}: {e.Message}\n"); }
        finally
        {
            hands.LetGo();
            if (hadSave) PlayerPrefs.SetString(Kept, save); else PlayerPrefs.DeleteKey(Kept);
            PlayerPrefs.Save();
        }
        return "\n" + File.ReadAllText(Log);
    }

    // At home after a night, with everything that he needs, by way of a kept game.
    static async Task Home(NightHands hands)
    {
        Shop.Now.State.Parts = 15;
        Night.Now.Keep();
        NightSave.Choose(true);
        SceneManager.LoadScene(NightSave.Scene);
        await hands.Until("the kept game", () => NightHands.IsPlaying && NightHands.Mine.HasControl && NightHands.State.Phase == NightPhase.Home, 60f);
        hands.Must(LastDay.Now.Is(EndStage.None), "the last day began without the bomb");
        await hands.Wait(1f);
        Chores.Now.State.Parts = Chores.PartsFor(1);
        await hands.Until("Asked", () => LastDay.Now.Is(EndStage.Asked), 3f);
    }

    public static Task<string> Run(int roads) => Play("", 560f, async hands =>
    {
        await hands.Step("Gerald asks", async () =>
        {
            await Home(hands);
            hands.Must(Shop.Now.IsHere, "he is away");
            await hands.Until("his words", () => LastDay.Now.State.IsTold, 60f);
            hands.Shoot("asks");
            return $"\"{Lines.All[Shop.Now.State.Says].text}\", road {string.Join(" ", LastDay.Now.Road)}";
        });
        for (int i = 0; i < roads; i++)
        {
            bool isShot = i == 0, isLast = i == roads - 1;
            await hands.Step($"road {i + 1}", () => Road(hands, isShot));
            await hands.Step("the mirror and the stages", () => Stages(hands, isShot));
            await hands.Step("back", () => Back(hands, isShot));
            await hands.Step(isLast ? "everybody dead, the dinner, and it begins again" : "out, and it begins again", async () =>
            {
                if (isLast)
                {
                    Night.Now.Die(NightHands.Me, NightHands.At);
                    await hands.Until("the dinner", () => LastDay.Now.Is(EndStage.Dinner), 5f);
                    await hands.Until("the end of the dinner", () => LastDay.Now.Is(EndStage.Lost), 45f);
                    await hands.Wait(4f);
                    hands.Shoot("lost");
                    await hands.Wait(0.2f);
                }
                else
                {
                    LastDay.Now.Next(EndStage.Chase);
                    await hands.Wait(0.2f);
                    hands.Must(LastDay.Now.Is(EndStage.Out), "not Out");
                }
                if (isLast)
                {
                    LastDay.Now.Again();
                    await hands.Until("the chase again", () => LastDay.Now.Is(EndStage.Chase) && !Night.Now.IsDead(NightHands.Me) && NightHands.Mine.HasControl && NightHands.Here == NightRing.Mirror, 15f);
                    await hands.Wait(1f);
                    hands.Shoot("chase again");
                    hands.Must(LordHunt.IsOn && BombRun.Now.State.Where == BombWhere.Lies && BombRun.Now.At.Room == NightRing.Mirror, $"bomb {BombRun.Now.State.Where}, Gerald {LordHunt.Now.State.Mood}");
                    LordHunt.Now.End();
                    Night.Now.Keep();
                    return $"beside the bomb, {(NightHands.At.At - BombRun.Now.At.At).magnitude:0.0} m, {NightHands.State.Money} coins";
                }
                LastDay.Now.Again();
                await hands.Until("the beds", () => NightHands.State.Phase == NightPhase.Home && LastDay.Now.Is(EndStage.Asked) && NightHands.Mine.HasControl && NightHands.Here == NightRing.Bedroom, 30f);
                await hands.Wait(1f);
                hands.Must(!Night.Now.IsDead(NightHands.Me), "still dead");
                if (isShot) hands.Shoot("again");
                return $"road {string.Join(" ", LastDay.Now.Road)}, {NightHands.State.Money} coins";
            });
        }
        await hands.Step("stopped and gone on", async () =>
        {
            SceneManager.LoadScene(NightSave.Scene);
            await hands.Until("the kept game", () => NightHands.IsPlaying && NightHands.Mine.HasControl && NightHands.State.Phase == NightPhase.Home, 60f);
            await hands.Wait(1f);
            hands.Must(LastDay.Now.State.HasChase, "the chase is forgotten");
            hands.Must(LastDay.Now.Is(EndStage.Asked) && LastDay.Now.Road.Count > 3, $"stage {LastDay.Now.State.Stage}, road {string.Join(" ", LastDay.Now.Road)}");
            return $"road {string.Join(" ", LastDay.Now.Road)}";
        });
    });

    static async Task<string> Road(NightHands hands, bool isShot)
    {
        List<int> road = LastDay.Now.Road.ToList();
        float begun = NightHands.Clock;
        var seen = new List<string>();
        for (int i = 0; i < road.Count - 1; i++)
        {
            int port = LastDay.Now.PortTo(i), room = road[i];
            // The mirror door first stares, and only then lets somebody through.
            if (i == road.Count - 2)
            {
                await hands.WalkTo(NightHands.Before(room, port, 1.5f), 0.4f);
                await hands.ClickDoor(room, port);
                await hands.Wait(MirrorDoor.Opening);
            }
            await hands.Through(room, port);
            if (i == 0) hands.Must(LastDay.Now.Is(EndStage.Road), $"stage {LastDay.Now.State.Stage} in the hall");
            if (i == 0)
            {
                BagThing compass = Bags.Now.State.Things.Find(t => t.What == Good.Compass && t.Body == NightHands.Me);
                hands.Must(compass != null, "no compass");
                Bags.Now.State.Chosen[NightHands.Me] = compass.Slot;
                RoomSpot first = House.Now.PortOf(NightRing.Hall, LastDay.Now.PortTo(1));
                NightHands.LookAt(House.Now.World(first) + Vector3.up);
                await hands.Wait(3f);
                hands.Shoot("compass");
            }
            RoadSight sight = LastDay.Now.State.Sight;
            if (sight.Who != SightOf.Nobody && sight.At.Room == road[i + 1])
            {
                NightHands.LookAt(House.Now.World(sight.At) + Vector3.up * 1.4f);
                await hands.Wait(0.4f);
                seen.Add($"{sight.Who} in {NightHands.Name(sight.At.Room)}{(Physics.Linecast(Crew.Now.View.transform.position, House.Now.World(sight.At) + Vector3.up * 1.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? " (hidden)" : "")}");
                if (isShot) hands.Shoot($"{sight.Who} {NightHands.Name(sight.At.Room)}");
                await hands.Wait(0.1f);
            }
            // A few steps in: then the door may fall shut.
            House.Now.Behind(room, port, out int own);
            RoomSpot door = House.Now.PortOf(road[i + 1], own);
            await hands.WalkTo(NightHands.FreeAt(road[i + 1], door.At - Quaternion.Euler(0f, door.Turn, 0f) * Vector3.forward * 2.4f), 0.5f);
            int place = i;
            await hands.Until($"the lock behind {NightHands.Name(road[i + 1])}", () => LastDay.Now.State.Passed > place && House.Now.DoorOf(road[place + 1], own).IsShut, 6f);
            hands.Must(House.Now.IsLocked(road[i + 1], own) && House.Now.IsLocked(room, port), "the door behind is not locked");
            for (int other = 0; other < House.Ports(road[i + 1]); other++)
                hands.Must(other == own || House.Now.IsLocked(road[i + 1], other) == (i + 1 == road.Count - 1 || other != LastDay.Now.PortTo(i + 1)), $"door {other} of {NightHands.Name(road[i + 1])} is wrong");
            if (isShot && i + 1 < road.Count - 1)
            {
                RoomSpot next = House.Now.PortOf(road[i + 1], LastDay.Now.PortTo(i + 1));
                NightHands.LookAt(House.Now.World(next) + Vector3.up * 1.5f);
                await hands.Wait(0.3f);
                hands.Shoot($"room {i + 1} {NightHands.Name(road[i + 1])}");
                await hands.Wait(0.1f);
            }
        }
        return $"{road.Count} rooms in {NightHands.Clock - begun:0} s; saw {string.Join(", ", seen)}";
    }

    static async Task<string> Stages(NightHands hands, bool isShot)
    {
        await hands.Until("Mirror", () => LastDay.Now.Is(EndStage.Mirror), 3f);
        if (isShot)
        {
            foreach ((float x, float z, string name) in new[] { (1f, 2f, "bed"), (4f, 3f, "cage"), (-3f, -2f, "bomb"), (4f, -3f, "bath") })
            {
                NightHands.LookAt(House.Now.World(new RoomSpot(NightRing.Mirror, new Vector3(x, 1f, z))));
                await hands.Wait(0.3f);
                hands.Shoot("mirror " + name);
                await hands.Wait(0.1f);
            }
        }
        // The films and the cage have trials of their own.
        while (!LastDay.Now.Is(EndStage.Chase))
        {
            LastDay.Now.Next(LastDay.Now.State.Stage);
            await hands.Wait(0.5f);
        }
        string starts = $"{NightHands.Name(LordHunt.Now.State.At.Room)} {LordHunt.Now.State.At.At:0.0}";
        float begun = NightHands.Clock;
        await hands.Until("Gerald", () => LordHunt.Now.State.At.Room == NightHands.Here, 60f);
        float took = NightHands.Clock - begun;
        hands.Must(took >= 8f, $"he is there after {took:0.0} s");
        LordHunt.Now.End();
        await hands.Wait(1.5f);
        List<int> road = LastDay.Now.Road;
        for (int i = 0; i < road.Count - 1; i++) hands.Must(House.Now.IsDoorOpen(road[i], LastDay.Now.PortTo(i)) && !House.Now.IsLocked(road[i], LastDay.Now.PortTo(i)), $"the door to {NightHands.Name(road[i + 1])} is not open");
        return $"Gerald from {starts}, with me after {took:0.0} s, bomb at {MirrorRoom.Now.BombAt.At:0.0}";
    }

    static async Task<string> Back(NightHands hands, bool isShot)
    {
        float begun = NightHands.Clock;
        List<int> road = LastDay.Now.Road.ToList();
        for (int i = road.Count - 1; i > 1; i--)
        {
            House.Now.Behind(road[i - 1], LastDay.Now.PortTo(i - 1), out int own);
            hands.Must(House.Now.IsDoorOpen(road[i], own), $"the door out of {NightHands.Name(road[i])} fell shut");
            await hands.Through(road[i], own);
            if (isShot && i % 3 == 0) hands.Shoot($"back {NightHands.Name(road[i - 1])}");
        }
        Transform hall = House.Now.Rooms[NightRing.Hall].transform;
        await hands.WalkTo(NightHands.FreeAt(NightRing.Hall, hall.InverseTransformPoint(GreatDoor.Now.transform.TransformPoint(0f, 0f, 2f))), 0.8f);
        NightHands.LookAt(GreatDoor.Now.transform.position + Vector3.up * 1.5f);
        await hands.Wait(0.3f);
        if (isShot) hands.Shoot("front door");
        return $"at the front door in {NightHands.Clock - begun:0} s";
    }

    // The same views in the bedroom and in the mirror, both in the light of the mirror and in full light.
    public static Task<string> Looks() => Play("looks_", 190f, async hands =>
    {
        await Home(hands);
        await hands.Wait(1f);
        LastDay.Now.State.Stage = EndStage.Road;
        MirrorRoom.Now.SendMessage("Begun", EndStage.Road);
        Mineless();
        (Vector3 eye, Vector3 to)[] views = { (new Vector3(0.5f, 1.65f, -4f), new Vector3(0f, 1.2f, 4f)), (new Vector3(-4f, 1.65f, 0f), new Vector3(5f, 1f, 1f)), (new Vector3(3f, 1.65f, 1f), new Vector3(-5f, 1.4f, -1f)), (new Vector3(-1.5f, 1.65f, -1f), new Vector3(3f, 0.8f, -3f)), (new Vector3(-1f, 1.65f, 0f), new Vector3(-4.5f, 0.8f, 3.6f)) };
        foreach (bool isLit in new[] { true, false })
            foreach (int room in new[] { NightRing.Bedroom, NightRing.Mirror })
                for (int i = 0; i < views.Length; i++)
                {
                    LastDay.Now.State.Stage = isLit ? EndStage.Asked : EndStage.Road;
                    Vector3 Of(Vector3 v) => room == NightRing.Mirror ? new Vector3(-v.x, v.y, v.z) : v;
                    House.Now.Bring(new RoomSpot(room, new Vector3(Of(views[i].eye).x, 0.05f, views[i].eye.z)));
                    await hands.Wait(isLit ? 0.4f : i == 0 ? 2.2f : 0.4f);
                    NightHands.LookAt(House.Now.World(new RoomSpot(room, Of(views[i].to))));
                    await hands.Wait(0.2f);
                    hands.Shoot($"{(isLit ? "lit" : "dark")} {i} {(room == NightRing.Mirror ? "mirror" : "bedroom")}");
                    await hands.Wait(0.1f);
                }
    });

    // The stages would go on by themselves.
    static void Mineless() => Object.FindAnyObjectByType<LastDay>().enabled = false;
}
