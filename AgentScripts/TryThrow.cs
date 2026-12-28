using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

// Throws things of every weight with the key of the player, against a wall, through a door, at him, at a friend, and puts the arm back; a tap still puts it down. Then thousands of throws in every room, only worked out.
// bash AgentScripts/trial.sh Night TryThrow TryThrow.Run '[240]' 270. Only the numbers: TryThrow.Many '[200]' 230. Output Temp/Shots/throw.txt and throw_*.png
public static class TryThrow
{
    const string Log = "Temp/Shots/throw.txt";
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    static T Of<T>(object from, string name) => (T)from.GetType().GetField(name, Hidden).GetValue(from);
    static void Tell(string line) => File.AppendAllText(Log, line + "\n");
    static NightHands hands;
    static int Me => NightHands.Me;

    // Somebody who stands there and does nothing.
    class Friend : MonoBehaviour
    {
        public int Body;
        public RoomSpot At;
        void Update()
        {
            var playing = Of<List<int>>(Crew.Now, "playing");
            if (!playing.Contains(Body)) playing.Add(Body);
            Crew.Now.Hear((ulong)(990 + Body), Body, new Moved { At = Time.unscaledTime, Scene = Crew.Now.gameObject.scene.buildIndex, Room = At.Room, Body = new BodyState { Place = At.At, Turn = At.Turn }, Him = new RoomSpot(-1, Vector3.zero) });
        }
    }

    static async Task Begin(float seconds)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        hands = new NightHands("Temp/Shots/throw_", seconds, Tell);
        await hands.Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 60f);
        Application.runInBackground = true;
    }

    static string End()
    {
        hands.LetGo();
        foreach (Friend friend in Object.FindObjectsByType<Friend>()) Object.Destroy(friend.gameObject);
        Tell(hands.Wrongs == 0 ? "THROW OK" : $"THROW NOT OK: {hands.Wrongs} wrong");
        return "\n" + File.ReadAllText(Log);
    }

    public static async Task<string> Run(float seconds)
    {
        await Begin(seconds);
        try { await Play(); }
        catch (TimeoutException) { Tell("STOPPED"); }
        return End();
    }

    public static async Task<string> Many(float seconds)
    {
        await Begin(seconds);
        try { await hands.Step("thousands of throws in every room", Numbers); }
        catch (TimeoutException) { Tell("STOPPED"); }
        return End();
    }

    static async Task<int> InHand(Good what)
    {
        foreach (BagThing thing in NightHands.Mines.ToArray()) Bags.Now.Remove(thing);
        await hands.Frame();
        hands.Must(Bags.Now.Hand(Me, what), $"no room for {what}");
        await hands.Wait(0.4f);
        hands.Must(Bags.Now.Holds(Me)?.What == what, $"{what} is not in the hand");
        return Bags.Now.Holds(Me).Id;
    }

    static void Stand(RoomSpot at, float up = 0f)
    {
        House.Now.Bring(at);
        NightHands.Mine.Look(new Vector2(0f, up - NightHands.Mine.State.Up));
    }

    static LootThing Small => Object.FindObjectsByType<LootThing>(FindObjectsInactive.Include).OrderBy(t => t.Bounds.size.magnitude).First();

    // Where and in which direction the room is free the furthest, or with a wall this near.
    static RoomSpot Free(int room, bool isWall)
    {
        LootThing any = Small;
        NpcGround ground = House.Now.Ground(room);
        Bounds size = House.Now.Rooms[room].Bounds;
        var best = default(RoomSpot);
        float most = float.NegativeInfinity;
        for (float x = size.min.x + 1f; x < size.max.x; x += 1.5f)
            for (float z = size.min.z + 1f; z < size.max.z; z += 1.5f)
            {
                if (!ground.Stands(new Vector3(x, 0f, z), 0.5f, out Vector3 floor)) continue;
                for (int turn = 0; turn < 360; turn += 45)
                {
                    Flight way = Throwing.Now.Plan(Good.PocketWatch, any, false, new RoomSpot(room, floor + Vector3.up * 1.4f, turn), 0f, 1f, new RoomSpot(room, floor), out RoomSpot lands);
                    if (lands.Room != room) continue;
                    float far = (lands.At - floor).magnitude;
                    if (isWall) far = way.Parts.Count > 1 && way.Parts[1].Hard > 3f ? -Mathf.Abs(way.Parts[1].Begins - 0.25f) : -100f;
                    if (far > most) (most, best) = (far, new RoomSpot(room, floor, turn));
                }
            }
        return best;
    }

    // With the key, for so long. Gives the thing when it lies.
    static async Task<(BagThing thing, Flight flight, float far)> Throw(int id, float seconds, string name, Action before = null)
    {
        RoomSpot from = NightHands.At;
        BagThing what = NightHands.Thing(id);
        await hands.Down(Do.Put);
        float began = Time.time;
        string why = "";
        while (Time.time - began < seconds)
        {
            Player me = NightHands.Mine;
            if (why == "" && !(bool)typeof(Throwing).GetMethod("May", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { Me, what }))
                why = $"he may not: loose {Night.Now.IsLoose(Me)}, hidden {Hunter.Now.IsHidden(Me)}, other {what.Other}";
            if (why == "" && (bool)typeof(Throwing).GetMethod("IsBusy", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, new object[] { me }))
                why = $"busy: works {me.Works}, seated {me.Seated}, tied {me.IsTied}, hands {Time.frameCount - me.HandsTurnedAt}, feet {Time.frameCount - me.FeetBracedAt}";
            if (why == "" && !what.IsCarried) why = "it left the hand";
            await hands.Frame();
        }
        if (why != "") Tell($"      {name}: {why} at {from.At:0.0} after {Time.time - began:0.00} s");
        hands.Must(Throwing.IsWinding, "the arm is not back");
        hands.Shoot(name + " aims");
        await hands.Frame();
        before?.Invoke();
        await hands.Up();
        await hands.Until("it to fly", () => !NightHands.Thing(id).IsCarried, 1f);
        Flight flight = Bags.Now.State.Flights.Find(f => f.Id == id);
        hands.Must(flight != null, "it does not fly");
        hands.Must(Throwing.Now.IsInAir(id), "it can be taken out of the air");
        await hands.Wait(0.2f);
        hands.Shoot(name + " flies");
        await hands.Until("it to lie", () => !Throwing.Now.IsInAir(id), 6f);
        await hands.Wait(0.2f);
        BagThing thing = NightHands.Thing(id);
        LootThing look = Bags.Now.ThingOf(id);
        float off = (look.transform.position - House.Now.World(thing.At)).magnitude;
        hands.Must(off < 0.15f || House.Now.Rooms[thing.At.Room].IsUpside, $"it is seen {off:0.00} m from where it lies");
        hands.Shoot(name + " lies");
        await hands.Frame();
        return (thing, flight, thing.At.Room == from.Room ? (thing.At.At - from.At).magnitude : -1f);
    }

    static RoomSpot Ahead(RoomSpot from, float far, float turn) => new RoomSpot(from.Room, from.At + Quaternion.Euler(0f, from.Turn, 0f) * Vector3.forward * far, turn);

    static async Task Play()
    {
        await hands.Step("the night begins", async () =>
        {
            Night.Now.State.HasKey = true;
            House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
            await hands.Until("the night", () => Night.Now.State.Phase == NightPhase.Out, 40f);
            foreach (Locks.Kind kind in Locks.All) Night.Now.Unlock(kind.Room);
            await hands.Until("him", () => Hunter.Now.State.Mood != HunterMood.Away, 20f);
            Hunter.Now.Scare(100f);
            Stand(NightHands.Before(NightRing.Hall, NightRing.Left, 3f));
            await hands.Wait(1f);
            return "";
        });
        RoomSpot free = Free(NightRing.Hall, false);
        await hands.Step("a tap puts it down", async () =>
        {
            Stand(free, -50f);
            int id = await InHand(Good.PocketWatch);
            await hands.Push(Do.Put);
            await hands.Until("it to lie", () => !NightHands.Thing(id).IsCarried, 1f);
            hands.Must(Bags.Now.State.Flights.Count == 0, "it was thrown");
            float far = (NightHands.Thing(id).At.At - NightHands.At.At).magnitude;
            hands.Must(far < 2.5f, $"it lies {far:0.0} m away");
            return $"{far:0.0} m";
        });
        float last = float.PositiveInfinity, watch = 0f;
        foreach (Good what in new[] { Good.PocketWatch, Good.Crow, Good.Helmet, Good.Suitcase, Good.Bust, Good.BombPart })
            await hands.Step($"throw {what}", async () =>
            {
                Stand(free);
                int id = await InHand(what);
                (_, Flight flight, float far) = await Throw(id, 2f, what.ToString());
                float most = ThrowRules.Metres(what, SkillRules.HasSack(Me));
                hands.Must(far > most * 0.5f && far < most * 1.3f, $"{far:0.0} m, and {most:0.0} is what it should do");
                hands.Must(far < last + 0.3f, $"{far:0.0} m, further than the lighter one before it ({last:0.0})");
                last = far;
                if (what == Good.PocketWatch) watch = far;
                return $"{Goods.Of(what).Kilos} kg: {far:0.0} m in {flight.Lasts:0.0} s, {flight.Parts.Count} parts";
            });
        await hands.Step("a short one is shorter", async () =>
        {
            Stand(free);
            int id = await InHand(Good.PocketWatch);
            (_, _, float far) = await Throw(id, 0.4f, "short");
            hands.Must(far < watch - 1.5f, $"{far:0.0} m, and all the way back is {watch:0.0} m");
            return $"{far:0.0} m";
        });
        await hands.Step("a shroom stays whole, an egg breaks", async () =>
        {
            Stand(free);
            (BagThing shroom, _, _) = await Throw(await InHand(Good.RedShroom), 1f, "shroom");
            hands.Must(Bags.Now.State.Things.Contains(shroom), "the shroom is gone");
            Stand(free);
            (BagThing egg, _, float far) = await Throw(await InHand(Good.Egg), 1f, "egg");
            hands.Must(egg.Extra == Quirks.Broken, "the egg is whole");
            return $"{far:0.0} m";
        });
        await hands.Step("the arm back again", async () =>
        {
            Stand(free);
            int id = await InHand(Good.PocketWatch);
            await hands.Down(Do.Put);
            await hands.Wait(0.8f);
            hands.Must(Throwing.IsWinding, "the arm is not back");
            await hands.Also(Do.Put, Do.Use);
            await hands.Wait(0.1f);
            hands.Must(!Throwing.IsWinding, "the arm is still back");
            await hands.Up();
            await hands.Wait(0.4f);
            hands.Must(NightHands.Thing(id).Body == Me, "it left his hand");
            hands.Must((Bags.Now.State.Winding >> Me & 1) == 0, "the others still see his arm back");
            return "";
        });
        await hands.Step("against a wall", async () =>
        {
            Stand(Free(NightRing.Hall, true));
            (BagThing thing, Flight flight, float far) = await Throw(await InHand(Good.PocketWatch), 1.5f, "wall");
            hands.Must(thing.At.Room == NightRing.Hall && flight.Parts.Count > 1, "it did not come back from the wall");
            return $"{far:0.0} m, {flight.Parts.Count} parts";
        });
        await hands.Step("through a door, and not through a shut one", async () =>
        {
            int port = Enumerable.Range(0, House.Ports(NightRing.Hall)).First(p => p != NightRing.Left && p != NightRing.Under && House.Now.Behind(NightRing.Hall, p, out _) >= 0 && !House.Now.IsLocked(NightRing.Hall, p));
            int behind = House.Now.Behind(NightRing.Hall, port, out _);
            RoomSpot before = NightHands.Before(NightRing.Hall, port, 2.5f);
            House.Now.Open(NightRing.Hall, port, false);
            Stand(before);
            NightHands.LookAt(House.Now.World(House.Now.PortOf(NightRing.Hall, port)) + Vector3.up * 1.6f);
            await hands.Until("the door to shut", () => House.Now.DoorOf(NightRing.Hall, port).IsShut, 8f);
            (BagThing thing, _, _) = await Throw(await InHand(Good.PocketWatch), 1.2f, "shut door");
            hands.Must(thing.At.Room == NightRing.Hall, "it went through a shut door");
            House.Now.Open(NightRing.Hall, port, true);
            await hands.Until("the leaves to turn", () => House.Now.DoorOf(NightRing.Hall, port).Swung > 0.8f, 7f);
            (thing, _, _) = await Throw(await InHand(Good.PocketWatch), 1.2f, "open door");
            hands.Must(thing.At.Room == behind, $"it lies in {NightHands.Name(thing.At.Room)} and not in {NightHands.Name(behind)}");
            return $"into {NightHands.Name(behind)}";
        });
        await hands.Step("at a friend", async () =>
        {
            Stand(free);
            int body = Me == (int)Speaker.Bro ? (int)Speaker.Nerd : (int)Speaker.Bro;
            Friend friend = new GameObject("friend of the trial").AddComponent<Friend>();
            (friend.Body, friend.At) = (body, Ahead(free, 3f, free.Turn + 180f));
            await hands.Wait(0.6f);
            try
            {
                (_, Flight flight, float far) = await Throw(await InHand(Good.PocketWatch), 1.2f, "friend");
                hands.Must(flight.Struck == body, $"it hit {flight.Struck}");
                hands.Must(far < 4f, $"it flew on for {far:0.0} m");
                return $"{far:0.0} m";
            }
            finally
            {
                Object.Destroy(friend.gameObject);
                Of<List<int>>(Crew.Now, "playing").Remove(body);
            }
        });
        foreach (bool isFirst in new[] { true, false })
            await hands.Step(isFirst ? "at him: he goes down and comes after me" : "again at once: he stays up", async () =>
            {
                Stand(free);
                int id = await InHand(Good.Crow);
                HunterState him = Hunter.Now.State;
                (_, Flight flight, _) = await Throw(id, 1.4f, isFirst ? "him" : "him again", () => (him.At, him.Mood, him.Prey, him.Dazed, him.Scared) = (Ahead(free, 2.5f, free.Turn), HunterMood.Wanders, -1, 0f, 0f));
                him = Hunter.Now.State;
                float dazed = him.Dazed;
                hands.Must(flight.HasStruckHim == isFirst, isFirst ? "it did not hit him" : "he went down again");
                if (isFirst)
                {
                    hands.Must(dazed > 0f, "he does not lie");
                    await hands.Until("him to stand up", () => Hunter.Now.State.Dazed <= 0f, 4f);
                    hands.Must(Hunter.Now.State.Prey == Me, $"he is after {Hunter.Now.State.Prey}, {Hunter.Now.State.Mood}");
                }
                HunterMood mood = Hunter.Now.State.Mood;
                Hunter.Now.Scare(60f);
                return $"{dazed:0.0} s left when it lay, then {mood}";
            });
        await hands.Step("thousands of throws in every room", Numbers);
    }

    // In every room of tonight, from everywhere, in every direction, with the doors as they are. Nothing really flies.
    static async Task<string> Numbers()
    {
        var chance = new System.Random(5);
        LootThing small = Small, large = Object.FindObjectsByType<LootThing>(FindObjectsInactive.Include).OrderByDescending(l => l.Bounds.size.magnitude).First();
        int all = 0, away = 0, high = 0, lines = 0;
        var clock = new System.Diagnostics.Stopwatch();
        for (int room = 0; room < House.Now.Rooms.Length; room++)
        {
            if (House.Now.Rooms[room] == null || !NightRing.IsThere(Night.Now.State.Order, room)) continue;
            NpcGround ground = House.Now.Ground(room);
            Bounds size = House.Now.Rooms[room].Bounds;
            int wrong = 0;
            for (int i = 0, tries = 0; i < 200 && tries < 20000; tries++)
            {
                float In(float a, float b) => a + (b - a) * (float)chance.NextDouble();
                if (!ground.Stands(new Vector3(In(size.min.x, size.max.x), In(size.min.y, size.max.y), In(size.min.z, size.max.z)), 0.3f, out Vector3 feet)) continue;
                i++;
                bool isLarge = chance.Next(3) == 0;
                clock.Start();
                Flight way = Throwing.Now.Plan(isLarge ? Good.Bust : Good.PocketWatch, isLarge ? large : small, false, new RoomSpot(room, feet + Vector3.up * 1.4f, In(0f, 360f)), In(-70f, 70f), In(0f, 1f), new RoomSpot(room, feet), out RoomSpot lands);
                clock.Stop();
                all++;
                if (lands.Room != room) away++;
                bool isFloor = House.Now.Ground(lands.Room).Stands(lands.At, 0.12f, out Vector3 floor) && Mathf.Abs(floor.y - lands.At.y) < 0.4f;
                if (!isFloor) high++;
                Bounds there = House.Now.Rooms[lands.Room].Bounds;
                there.Expand(1.2f);
                string why = !there.Contains(lands.At) ? "outside" : !isFloor && !ThrowRules.IsAtHand(Throwing.Now, lands.Room, lands.At, way.Round) ? "out of reach" : way.Lasts > 7f ? "endless" : "";
                if (why != "" && wrong++ < 3) Tell($"   {NightHands.Name(room)} {feet:0.0} to {NightHands.Name(lands.Room)} {lands.At:0.00}: {why}");
            }
            if (wrong > 0) { lines++; Tell($"   {NightHands.Name(room)}: {wrong} of 200"); }
            await hands.Frame();
        }
        hands.Must(lines == 0, $"impossible places in {lines} rooms");
        return $"{all} throws, {away} into another room, {high} on furniture, {clock.Elapsed.TotalMilliseconds / Math.Max(1, all):0.00} ms each";
    }
}
