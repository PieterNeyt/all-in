using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

// The things of Gerald that are used up, played alone: bash AgentScripts/trial.sh Night TryItems TryItems.Run "[]" 470. Pictures Temp/Shots/items_*.png
public static class TryItems
{
    const string Backup = "Night kept before the items trial", SaveKey = "Night kept by name";
    const float Forever = 1e6f;
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;
    static readonly List<string> said = new List<string>();

    static int Me => NightHands.Me;
    static Player Mine => NightHands.Mine;
    static NightState State => NightHands.State;
    static HunterState Him => Hunter.Now.State;

    public static async Task<string> Run()
    {
        Directory.CreateDirectory("Temp/Shots");
        said.Clear();
        PlayerPrefs.SetString(Backup, PlayerPrefs.GetString(SaveKey, ""));
        var hands = new NightHands("Temp/Shots/items_", 450f, said.Add);
        try { await Everything(hands); }
        catch (Exception e) { said.Add("STOPPED " + e.Message); }
        finally
        {
            hands.LetGo();
            string words = PlayerPrefs.GetString(Backup);
            if (words == "") PlayerPrefs.DeleteKey(SaveKey);
            else PlayerPrefs.SetString(SaveKey, words);
            PlayerPrefs.DeleteKey(Backup);
            PlayerPrefs.Save();
        }
        said.Add(hands.Wrongs == 0 ? "ITEMS OK" : $"NOT OK: {hands.Wrongs}");
        return "\n" + string.Join("\n", said);
    }

    // ---- The hunter on a string, as in TryNightTools

    static HunterRules Rules => (HunterRules)typeof(Hunter).GetField("rules", Hidden).GetValue(Hunter.Now);
    static void Set(string name, object value) => (typeof(HunterRules).GetField(name, Hidden) ?? throw new Exception($"HunterRules has no {name} any more")).SetValue(Rules, value);

    static void Park()
    {
        State.Left = Night.Length;
        Set("calm", Forever);
        Hunter.Now.Daze(Forever);
    }

    static void PutHim(RoomSpot at)
    {
        typeof(HunterRules).GetMethod("Wander", Hidden).Invoke(Rules, null);
        Him.At = at;
        Set("turnsTo", at.Turn);
        Set("pause", 5f);
        Set("calm", Forever);
        Hunter.Now.Daze(0f);
    }

    static async Task Hold(NightHands hands, Good what)
    {
        foreach (BagThing old in NightHands.Mines) Bags.Now.Remove(old);
        hands.Must(Bags.Now.Hand(Me, what), "no slot for " + what);
        await hands.Until("it in the hand", () => Bags.Now.InHand(Me) != null, 2f);
        await hands.Wait(1f);
        hands.Shoot("holds " + what);
    }

    static async Task Press(NightHands hands, float seconds)
    {
        await hands.Down(Do.Tool);
        await hands.Wait(seconds);
        await hands.Up();
        await hands.Wait(0.3f);
    }

    // Before a door, looking at the middle of it.
    static async Task Before(NightHands hands, int room, int port, float far)
    {
        RoomSpot door = House.Now.PortOf(room, port);
        House.Now.Bring(new RoomSpot(room, door.At - Quaternion.Euler(0f, door.Turn, 0f) * Vector3.forward * far, door.Turn));
        await hands.Wait(0.4f);
        NightHands.LookAt(House.Now.World(door) + Vector3.up * 1.2f);
        await hands.Wait(0.4f);
    }

    static async Task Everything(NightHands hands)
    {
        await hands.Until("the player to get up", () => NightHands.IsPlaying && Mine.HasControl, 40f);
        await hands.Step("all of them in the shop", async () =>
        {
            foreach (Good good in Sold) hands.Must(Shop.Now.Wares.Any(w => w.Good == good) && TradeRules.About(good) != "", $"{good} is not for sale");
            hands.Must(Shop.Now.Wares.All(w => w.Good != Good.Bell), "the bell is still sold");
            ShopPage.Open();
            await hands.Wait(1f);
            hands.Shoot("shop");
            UnityEngine.Object.Destroy(UnityEngine.Object.FindAnyObjectByType<ShopPage>().gameObject);
            await hands.Wait(0.5f);
            return string.Join(", ", Sold);
        });
        State.HasKey = true;
        House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
        await hands.Until("the clock to run", () => State.Phase == NightPhase.Out, 14f);
        await hands.Until("the hunter", () => Him.Mood != HunterMood.Away, 5f);
        Park();
        await TryRope(hands);
        await TryWedge(hands);
        await TryMouse(hands);
        await TryYarn(hands);
        await TryTonic(hands);
        await TryGoggles(hands);
        await TryChalk(hands);
        await TryHeart(hands);
    }

    static readonly Good[] Sold = { Good.Rope, Good.Wedge, Good.Mouse, Good.Yarn, Good.Tonic, Good.Chalk, Good.LonelyHeart };

    // The first door out of the hall that is not locked and does not go home.
    static int Free => Enumerable.Range(0, NightRing.Ports(NightRing.Hall)).First(p => House.Now.Behind(NightRing.Hall, p, out _) is int room && room != NightRing.Stone && room != NightHands.Home && !House.Now.IsLocked(NightRing.Hall, p));

    static Task TryRope(NightHands hands) => hands.Step("rope across a doorway, by one", async () =>
    {
        int port = Free;
        House.Now.Open(NightRing.Hall, port, false);
        await Hold(hands, Good.Rope);
        await Before(hands, NightRing.Hall, port, 1.8f);
        hands.Shoot("rope offered");
        await Press(hands, 0.8f);
        hands.Must(DoorThings.Now.State.Set.Count == 1 && Bags.Now.Held(Me) == Good.None, "it is not tied");
        NightHands.LookAt(House.Now.World(House.Now.PortOf(NightRing.Hall, port)));
        await hands.Wait(0.4f);
        hands.Shoot("rope tied");
        RoomSpot door = House.Now.PortOf(NightRing.Hall, port);
        PutHim(new RoomSpot(NightRing.Hall, door.At - Quaternion.Euler(0f, door.Turn, 0f) * Vector3.forward * 0.3f, door.Turn + 180f));
        await hands.Until("him to fall", () => DoorThings.Now.State.Trips == 1, 1f);
        await hands.Wait(1f);
        hands.Shoot("he fell over it");
        hands.Must(Hunter.Now.IsDazed && DoorThings.Now.State.Set.Count == 0, "he does not lie, or the rope is still there");
        float from = Time.time;
        await hands.Until("him to get up", () => !Hunter.Now.IsDazed, 8f);
        float lay = Time.time - from + 1f;
        Park();
        hands.Must(Mathf.Abs(lay - DoorThings.Lies) < 1f, $"he lay for {lay:0.0} s");
        return $"lay for {lay:0.0} s";
    });

    static Task TryWedge(NightHands hands) => hands.Step("wedge under a door", async () =>
    {
        int port = Free;
        House.Now.Open(NightRing.Hall, port, false);
        await hands.Wait(0.8f);
        await Hold(hands, Good.Wedge);
        await Before(hands, NightRing.Hall, port, 1.8f);
        await Press(hands, 0.8f);
        hands.Must(DoorThings.Now.IsWedged(NightRing.Hall, port), "it is not wedged");
        float from = Time.time;
        await hands.Wait(0.5f);
        hands.Shoot("wedged");
        await Press(hands, 0.1f);
        hands.Must(!House.Now.IsDoorOpen(NightRing.Hall, port), "a player opened it");
        House.Now.Open(NightRing.Hall, port, true);
        await hands.Wait(0.5f);
        hands.Must(!House.Now.IsDoorOpen(NightRing.Hall, port) && DoorThings.Now.State.Pounds == 1, $"open, or {DoorThings.Now.State.Pounds} pounds");
        await hands.Until("the wedge to slip", () => !DoorThings.Now.IsWedged(NightRing.Hall, port), DoorThings.Holds + 1f);
        float held = Time.time - from;
        House.Now.Open(NightRing.Hall, port, true);
        await hands.Wait(0.3f);
        hands.Must(House.Now.IsDoorOpen(NightRing.Hall, port), "it does not open afterwards");
        hands.Must(Mathf.Abs(held - DoorThings.Holds) < 1f, $"it held for {held:0.0} s");
        return $"held for {held:0.0} s";
    });

    static Task TryMouse(NightHands hands) => hands.Step("mouse", async () =>
    {
        await Hold(hands, Good.Mouse);
        House.Now.Bring(NightHands.Inside(NightRing.Hall));
        await hands.Wait(0.4f);
        await Press(hands, 0.1f);
        WindUpState mice = WindUpMouse.Now.State;
        hands.Must(mice.Runs.Count == 1 && Bags.Now.Held(Me) == Good.None, "it does not drive");
        MouseRun run = mice.Runs[0];
        float far = 0f;
        for (int i = 1; i < run.Way.Count; i++) far += (run.Way[i] - run.Way[i - 1]).magnitude;
        for (int i = 0; i < 3; i++)
        {
            Transform mouse = House.Now.Rooms[run.Room].transform.Find("Wind-up mouse(Clone)");
            NightHands.LookAt(mouse.position);
            await hands.Wait(0.3f);
            hands.Shoot("mouse drives");
            await hands.Wait(1.5f);
        }
        // Does he come to look? From across the hall.
        PutHim(NightHands.FreeAt(NightRing.Hall, run.Way[0] + new Vector3(6f, 0f, 0f)));
        Set("pause", 0f);
        Set("calm", 0f);
        await hands.Until("him to hear it", () => Him.Mood is HunterMood.Listens or HunterMood.Hunts, 5f);
        Park();
        hands.Must(far > 8f, $"it drives only {far:0.0} m");
        return $"{far:0.0} m, he came";
    });

    static Task TryYarn(NightHands hands) => hands.Step("yarn", async () =>
    {
        int from = Enumerable.Range(1, House.Now.Rooms.Length - 1).Where(r => House.Now.Rooms[r] != null).OrderByDescending(r => House.Now.Way(r, NightHands.Home).Count).First();
        await Hold(hands, Good.Yarn);
        House.Now.Bring(NightHands.Inside(from));
        await hands.Wait(0.5f);
        await Press(hands, 0.1f);
        hands.Must(HomesickYarn.Now.State.Rolls.Count == 1 && Bags.Now.Held(Me) == Good.None, "it does not roll");
        await hands.Wait(1f);
        Transform ball = GameObject.Find("Homesick yarn(Clone)").transform;
        NightHands.LookAt(ball.position);
        await hands.Wait(0.2f);
        hands.Shoot("yarn rolls");
        List<RoomSpot> way = RouteLine.Between(HomesickYarn.Now.State.Rolls[0].From, NightHands.Inside(NightHands.Home), 0.3f);
        for (int i = 1; i < way.Count; i++) if (way[i].Room == way[i - 1].Room) hands.Must((way[i].At - way[i - 1].At).magnitude < 0.8f, $"a jump of {(way[i].At - way[i - 1].At).magnitude:0.0} m in {NightHands.Name(way[i].Room)}");
        float lasts = way.Count * 0.3f / HomesickYarn.Speed;
        await hands.Wait(Mathf.Min(lasts, 60f));
        foreach (int room in way.Select(s => s.Room).Distinct())
        {
            RoomSpot at = way.Where(s => s.Room == room).ElementAt(way.Count(s => s.Room == room) / 3);
            House.Now.Bring(at);
            await hands.Wait(0.4f);
            NightHands.LookAt(House.Now.World(at) + Quaternion.Euler(0f, Mine.transform.eulerAngles.y, 0f) * Vector3.forward * 2f);
            await hands.Wait(0.3f);
            hands.Shoot("thread in " + NightHands.Name(room));
        }
        return $"{way.Count * 0.3f:0} m from {NightHands.Name(from)} in {lasts:0} s, {string.Join(" > ", way.Select(s => s.Room).Distinct().Select(NightHands.Name))}";
    });

    static Task TryTonic(NightHands hands) => hands.Step("tonic", async () =>
    {
        House.Now.Bring(NightHands.Inside(NightRing.Hall));
        await Hold(hands, Good.Tonic);
        int task = NosebleedTonic.Nearest(NightHands.At);
        await Press(hands, 0.1f);
        hands.Must(NosebleedTonic.Now.State.Left[Me] > 0f && Bags.Now.Held(Me) == Good.None, "it does not bleed");
        List<RoomSpot> way = RouteLine.Between(NightHands.At, NosebleedTonic.SpotOf(task), 0.5f);
        NightHands.LookAt(House.Now.World(new RoomSpot(NightRing.Hall, way[Mathf.Min(6, way.Count - 1)].At)));
        await hands.Wait(1.5f);
        hands.Shoot("blood crawls");
        await hands.Until("it to be over", () => NosebleedTonic.Now.State.Left[Me] <= 0f, NosebleedTonic.Lasts + 1f);
        return $"to {Chores.Now.ChoreOf(task).name} in {NightHands.Name(way[^1].Room)}, {way.Count * 0.5f:0} m";
    });

    static Task TryGoggles(NightHands hands) => hands.Step("goggles see heat", async () =>
    {
        House.Now.Bring(NightHands.Inside(NightRing.Hall));
        await Hold(hands, Good.Goggles);
        await Press(hands, 0.1f);
        RoomSpot me = NightHands.At;
        for (int i = 0; i < 9; i++)
        {
            PutHim(NightHands.FreeAt(NightRing.Hall, me.At + Quaternion.Euler(0f, me.Turn, 0f) * new Vector3(-3f + i * 0.75f, 0f, 4f)));
            await hands.Wait(0.15f);
        }
        Park();
        NightHands.LookAt(House.Now.World(Him.At) + Vector3.up);
        await hands.Wait(1.2f);
        hands.Must(Tools.Now.IsWearing(Me), "they are not on");
        hands.Shoot("heat of him and his feet");
        int port = Free, room = House.Now.Behind(NightRing.Hall, port, out int own);
        House.Now.Open(NightRing.Hall, port, false);
        RoomSpot door = House.Now.PortOf(room, own);
        PutHim(new RoomSpot(room, RouteLine.Inside(door, 1.6f), door.Turn));
        Park();
        await Before(hands, NightRing.Hall, port, 3f);
        await hands.Wait(1f);
        hands.Shoot("heat behind a shut door");
        await Press(hands, 0.1f);
        return "see the pictures";
    });

    static Task TryChalk(NightHands hands) => hands.Step("chalk", async () =>
    {
        await Hold(hands, Good.Chalk);
        // The floor of the hall, a wall there, and a door.
        House.Now.Bring(NightHands.Inside(NightRing.Hall));
        await hands.Wait(0.4f);
        Vector3 floor = Mine.transform.position + Mine.transform.forward * 1.2f;
        int before = ChalkLines.Now.State.Pieces.Count;
        await Star(hands, i => floor + Quaternion.Euler(0f, i * 144f, 0f) * Vector3.forward * 0.35f);
        hands.Must(ChalkLines.Now.State.Pieces.Count > before, "nothing on the floor");
        hands.Shoot("chalk on the floor");
        int port = Free;
        House.Now.Open(NightRing.Hall, port, false);
        await hands.Wait(0.8f);
        await Before(hands, NightRing.Hall, port, 1.5f);
        RoomSpot door = House.Now.PortOf(NightRing.Hall, port);
        Vector3 middle = House.Now.World(door) + Vector3.up * 1.4f, aside = Mine.transform.right;
        before = ChalkLines.Now.State.Pieces.Count;
        await Star(hands, i => middle + aside * (Mathf.Sin(i * 144f * Mathf.Deg2Rad) * 0.45f) + Vector3.up * (Mathf.Cos(i * 144f * Mathf.Deg2Rad) * 0.45f));
        hands.Must(ChalkLines.Now.State.Pieces.Skip(before).Any(p => p.On >= 0), "nothing on the door");
        hands.Must(!House.Now.IsDoorOpen(NightRing.Hall, port), "the door went open");
        hands.Shoot("chalk on a door");
        await hands.Down(Do.Focus);
        await hands.Wait(0.8f);
        hands.Shoot("chalk in focus");
        await hands.Up();
        House.Now.Open(NightRing.Hall, port, true);
        await hands.Wait(1.2f);
        hands.Shoot("chalk on an open door");
        float used = NightHands.Mines.First(t => t.What == Good.Chalk).Used;
        ChalkPiece last = ChalkLines.Now.State.Pieces.First(p => p.Room == NightRing.Hall && p.On < 0);
        MaidFloor.Now.State.Wet.Add(new MaidPatch { Id = 9999, At = new RoomSpot(NightRing.Hall, new Vector3(last.At[0], last.At[1], last.At[2]) / 1000f), Left = 10f });
        await hands.Wait(0.3f);
        hands.Must(ChalkLines.Now.State.Pieces[^1].IsWiped, "it is not mopped away");
        return $"{used:0.0} m, {ChalkLines.LeftOf(used)} left, {ChalkLines.Now.State.Pieces.Count} pieces, {JsonUtility.ToJson(ChalkLines.Now.State).Length} letters";
    });

    // Five lines without letting go of the key.
    static async Task Star(NightHands hands, Func<int, Vector3> corner)
    {
        NightHands.LookAt(corner(0));
        await hands.Wait(0.2f);
        await hands.Down(Do.Tool);
        await hands.Wait(0.5f);
        for (int i = 0; i < 5; i++)
            for (int k = 1; k <= 12; k++)
            {
                NightHands.LookAt(Vector3.Lerp(corner(i), corner(i + 1), k / 12f));
                await hands.Frame();
            }
        await hands.Wait(0.2f);
        await hands.Up();
        await hands.Wait(0.4f);
    }

    static Task TryHeart(NightHands hands) => hands.Step("lonely heart", async () =>
    {
        foreach (BagThing old in NightHands.Mines) Bags.Now.Remove(old);
        int room = Enumerable.Range(1, House.Now.Rooms.Length - 1).Where(r => House.Now.Rooms[r] != null && r != NightHands.Home).OrderByDescending(r => House.Now.Way(NightRing.Hall, r).Count).First();
        RoomSpot place = NightHands.Inside(room);
        Bags.Now.Lay(Good.LonelyHeart, place);
        await hands.Wait(0.3f);
        BagThing jar = Bags.Now.State.Things.First(t => t.What == Good.LonelyHeart);
        hands.Must(jar.Extra == 1 && LonelyHeart.Now.Lives && LonelyHeart.Now.Room == room, $"age {jar.Extra}, room {LonelyHeart.Now.Room}");
        House.Now.Bring(new RoomSpot(room, RouteLine.Inside(place, 1f), place.Turn));
        await hands.Wait(0.4f);
        NightHands.LookAt(House.Now.World(place) + Vector3.up * 0.1f);
        await hands.Wait(0.4f);
        hands.Shoot("heart in its jar");
        // Door by door, wherever it says.
        await Hold(hands, Good.Bell);
        int here = NightRing.Hall, doors = 0;
        string way = "";
        for (; here != room && doors < 12; doors++)
        {
            House.Now.Bring(NightHands.Inside(here));
            await hands.Wait(LonelyHeart.Again);
            int port = House.Now.Way(here, room)[0].port;
            NightHands.LookAt(House.Now.World(House.Now.PortOf(here, port)) + Vector3.up);
            await Press(hands, 0.1f);
            LonelyHeartState state = LonelyHeart.Now.State;
            hands.Must(state.HasAnswered && state.Room == here && state.Port == port, $"in {NightHands.Name(here)} it says {state.Port} and not {port}");
            await hands.Wait(0.35f);
            hands.Shoot("red door in " + NightHands.Name(here));
            way += $"{NightHands.Name(here)} {state.Far:0} m > ";
            here = House.Now.Behind(here, state.Port, out _);
        }
        foreach (int age in new[] { 2, LonelyHeart.Dead })
        {
            LonelyHeart.Now.State.Night = -1;
            await hands.Wait(0.3f);
            hands.Must(jar.Extra == age && LonelyHeart.Now.Lives == age < LonelyHeart.Dead, $"after another night {jar.Extra}");
        }
        House.Now.Bring(new RoomSpot(room, RouteLine.Inside(place, 1f), place.Turn));
        await hands.Wait(0.4f);
        NightHands.LookAt(House.Now.World(place) + Vector3.up * 0.1f);
        await hands.Wait(0.4f);
        hands.Shoot("dead heart");
        return way + NightHands.Name(room);
    });
}
