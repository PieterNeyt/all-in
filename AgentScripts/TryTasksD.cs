using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// Does tasks 31 to 36 and both of the ballroom in the scene Night, alone, with the mouse that the game reads itself, and takes pictures of the three rooms from every door and from above. The scares too.
// bash AgentScripts/trial.sh Night TryTasksD TryTasksD.Run '["rooms,prune,well,puppet,stage,bones,hoist,roots,curtain,cake,veil,guests",800]' 820. Output: Temp/Shots/newrooms.txt and HotelAgents/show/newrooms-*.png.
public static class TryTasksD
{
    const string Log = "Temp/Shots/newrooms.txt", Pictures = "C:/Users/neytp/UnityProjects/HotelAgents/show/newrooms-", Backup = "Night kept before the trial";
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    static NightHands hands;
    static Vector2 mouse;
    static readonly HashSet<Do> keys = new HashSet<Do>();
    static int Orangery => NightRooms.NumberOf("Orangery");
    static int Theatre => NightRooms.NumberOf("Jester theatre");
    static int Ballroom => NightRooms.NumberOf("Ballroom");
    static int Wedding => NightRooms.NumberOf("Wedding hall");
    static int Upside => NightRooms.NumberOf("Upside room");
    static int Dungeon => NightRooms.NumberOf("Dungeon corridor");
    static int Suits => NightRooms.NumberOf("Armoury");
    static Player Mine => NightHands.Mine;
    static string SaveKey => (string)typeof(NightSave).GetField("Key", BindingFlags.Static | BindingFlags.NonPublic).GetRawConstantValue();

    static T Of<T>(object from, string name)
    {
        for (Type type = from.GetType(); type != null; type = type.BaseType)
            if (type.GetField(name, Hidden | BindingFlags.Public) is FieldInfo field) return (T)field.GetValue(from);
        throw new Exception($"{from.GetType()} has no {name}");
    }

    public static async Task<string> Run(string what, float seconds)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        void Tell(string line) => File.AppendAllText(Log, line + "\n");
        if (!PlayerPrefs.HasKey(Backup)) PlayerPrefs.SetString(Backup, PlayerPrefs.GetString(SaveKey, ""));
        PlayerPrefs.Save();
        keys.Clear();
        hands = new NightHands(Pictures, seconds, Tell);
        InputSystem.onAfterUpdate += Give;
        try { await Everything(what.Split(',')); }
        catch (TimeoutException) { Tell("STOPPED: not everything was tried"); }
        finally
        {
            InputSystem.onAfterUpdate -= Give;
            hands.LetGo();
            string words = PlayerPrefs.GetString(Backup);
            if (words == "") PlayerPrefs.DeleteKey(SaveKey);
            else PlayerPrefs.SetString(SaveKey, words);
            PlayerPrefs.DeleteKey(Backup);
            PlayerPrefs.Save();
        }
        Tell(hands.Wrongs == 0 ? "NEW ROOMS OK" : $"NEW ROOMS NOT OK: {hands.Wrongs} wrong");
        return "\n" + File.ReadAllText(Log);
    }

    static void Give()
    {
        if (InputState.currentUpdateType != InputUpdateType.Dynamic) return;
        MethodInfo keyOf = typeof(NightHands).GetMethod("KeyOf", BindingFlags.Static | BindingFlags.NonPublic);
        InputState.Change(Keyboard.current, new KeyboardState(keys.Select(k => (Key)keyOf.Invoke(null, new object[] { k })).ToArray()), InputUpdateType.Dynamic);
        Vector2 per = Settings.Mouse * (float)typeof(Player).GetField("Sensitivity", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        InputState.Change(Mouse.current, new MouseState { delta = new Vector2(mouse.x / per.x, mouse.y / per.y) }, InputUpdateType.Dynamic);
    }

    static async Task Frame()
    {
        NightHands.State.Left = Mathf.Max(NightHands.State.Left, 200f);
        await hands.Frame();
    }

    static async Task Wait(float seconds)
    {
        for (float t = Time.time + seconds; Time.time < t;) await Frame();
    }

    static async Task Until(string what, Func<bool> isSo, float most)
    {
        for (float t = Time.time + most; !isSo(); await Frame()) if (Time.time > t) throw new NightHands.Trouble($"{what}: not within {most} s");
    }

    static async Task Everything(string[] what)
    {
        await hands.Step("begin", async () =>
        {
            await hands.Until("the player to get up", () => NightHands.IsPlaying && Mine.HasControl, 40f);
            await hands.Wait(0.5f);
            Night.Now.Look(NightHands.State.KeyPlace);
            Night.Now.TakeKey();
            await hands.Until("the key", () => NightHands.State.HasKey, 2f);
            await hands.Wait(0.3f);
            House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
            await hands.Until("the clock to run", () => NightHands.State.Phase == NightPhase.Out, 12f);
            var rules = (HunterRules)typeof(Hunter).GetField("rules", Hidden).GetValue(Hunter.Now);
            typeof(HunterRules).GetField("calm", Hidden).SetValue(rules, 1e6f);
            Hunter.Now.Daze(1e6f);
            // She puts whoever is busy in her cart.
            Maid.Now.enabled = false;
            Maid.Now.State.Mood = MaidMood.Away;
            return $"night {NightHands.State.Number}";
        });
        foreach (string one in what)
        {
            ChoreDealer.Tonight(Orangery * 2, Orangery * 2 + 1, Theatre * 2, Theatre * 2 + 1, Ballroom * 2, Ballroom * 2 + 1, Wedding * 2, Wedding * 2 + 1, Suits * 2, Suits * 2 + 1, Upside * 2, Upside * 2 + 1, Dungeon * 2 + 1);
            foreach (BagThing thing in NightHands.Mines.ToArray()) Bags.Now.Remove(thing);
            await Wait(0.3f);
            Func<Task<string>> step = one switch { "rooms" => Rooms, "prune" => Prune, "well" => Well, "puppet" => Puppet, "stage" => Stage, "bones" => Bones, "hoist" => Hoist, "roots" => Roots, "curtain" => Curtain, "cake" => Cake, "veil" => Veil, "guests" => Guests, "helmets" => Helmets, "heave" => Heave, "row" => Row, "silver" => Silver, "trays" => Trays, "levers" => Levers, _ => throw new ArgumentException($"There is no {one}.") };
            await hands.Step(one, step);
            mouse = Vector2.zero;
            keys.Clear();
        }
    }

    static T Work<T>(int room) where T : Component => House.Now.Rooms[room].GetComponentInChildren<T>(true);
    static Handle HandleOf(Component owner, int number) => House.Now.Rooms[owner.GetComponent<Chore>().Room].GetComponentsInChildren<Handle>(true).First(h => h.Owner == owner && h.Number == number);
    static int MineOf(object chore) => (int)chore.GetType().BaseType.GetProperty("Mine", Hidden).GetValue(chore);
    static void Shoot(string name) => hands.Shoot(name);

    static async Task Grab(Component owner, int number)
    {
        string said = await hands.Says(HandleOf(owner, number));
        if (Prompts.IsRefusal(said)) throw new NightHands.Trouble($"it says \"{Prompts.Words(said)}\"");
        keys.Add(Do.Use);
        await Until("to have it", () => MineOf(owner) == number, 1.5f);
    }

    static async Task Release()
    {
        mouse = Vector2.zero;
        keys.Clear();
        await Wait(0.2f);
    }

    static async Task Bring(int room, Vector3 at, float turn)
    {
        House.Now.Bring(new RoomSpot(room, at, turn));
        await Wait(1f);
    }

    static async Task End(Chore chore, string name)
    {
        await Until("the task to be done", () => Chores.Now.IsDone(chore.Task), 4f);
        await Release();
        await Wait(1f);
        Shoot(name + " end");
        await Wait(0.3f);
    }

    static void Limit(float begun, float most)
    {
        if (Time.time - begun > most) throw new NightHands.Trouble($"not done after {most} s");
    }

    static async Task<string> Levers()
    {
        var chore = Work<CellLevers>(Dungeon);
        Transform room = House.Now.Rooms[Dungeon].transform;
        async Task Read(string name)
        {
            Vector3 grate = room.InverseTransformPoint(chore.Grate.position + chore.Grate.forward * 0.75f);
            await Bring(Dungeon, new Vector3(grate.x, 0f, grate.z), chore.Grate.eulerAngles.y + 180f);
            for (int i = 0; i < 5; i++) { NightHands.LookAt(chore.Grate.position); await Frame(); }
            Shoot(name);
        }
        async Task Pull(int lever, bool isShot)
        {
            Vector3 at = (Vector3)typeof(CellLevers).GetMethod("Stand", Hidden).Invoke(chore, new object[] { lever });
            await Bring(Dungeon, at, 90f);
            int before = chore.State.Given + chore.State.Wrongs;
            await Grab(chore, lever);
            float from = Time.time;
            while (chore.State.Given + chore.State.Wrongs == before)
            {
                Limit(from, 6f);
                mouse = new Vector2(0f, -100f * Time.deltaTime);
                if (isShot && Time.time - from > 0.5f) { Shoot("levers pulled"); isShot = false; }
                await Frame();
            }
            await Release();
        }
        await Read("levers sign");
        await Bring(Dungeon, new Vector3(-0.6f, 0f, -1.1f), 90f);
        Shoot("levers wall");
        await Pull((chore.Right + 1) % CellLevers.Many, false);
        hands.Must(chore.State.Wrongs == 1 && chore.State.Given == 0, "a wrong lever counts");
        float begun = Time.time;
        while (!chore.IsDone)
        {
            Limit(begun, 90f);
            await Pull(chore.Right, chore.State.Given == 0);
            if (chore.State.Given == 2) await Read("levers third sign");
        }
        await End(chore.Chore, "levers");
        return $"{Time.time - begun:0} s with walking";
    }

    // ---- The rooms

    static async Task<string> Rooms()
    {
        foreach (int number in new[] { Orangery, Theatre, Ballroom, Wedding, Suits })
        {
            Room room = House.Now.Rooms[number];
            string name = room.Name.ToLower();
            foreach (string port in NightRing.Ports(number) == 1 ? new[] { "Previous" } : new[] { "Hall", "Previous", "Next" })
            {
                Vector3 door = room.transform.InverseTransformPoint(room.At(port).position), inside = door - door.normalized * 1.1f;
                Vector3 way = -door;
                await Bring(number, new Vector3(inside.x, 0f, inside.z), Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
                Shoot($"{name} {port.ToLower()}");
                await Wait(0.2f);
            }
            // With a camera of its own, below the ceiling.
            var eye = new GameObject("From above").AddComponent<Camera>();
            eye.CopyFrom(Crew.Now.View);
            eye.depth = 50f;
            eye.fieldOfView = 105f;
            eye.transform.SetPositionAndRotation(room.transform.TransformPoint(0f, room.Bounds.max.y - 0.7f, -1f), room.transform.rotation * Quaternion.Euler(90f, 0f, 0f));
            await Wait(0.2f);
            Shoot($"{name} above");
            await Wait(0.2f);
            UnityEngine.Object.Destroy(eye.gameObject);
        }
        return "from every door and from above";
    }

    static async Task<string> Roots()
    {
        var roots = Work<OrangeryRoots>(Orangery);
        await Bring(Orangery, new Vector3(2.2f, 0f, -1.4f), -45f);
        typeof(OrangeryRoots).GetField("untilNext", Hidden).SetValue(roots, 1f);
        await Until("the root", () => Of<float>(roots, "grown") > 1.2f, 20f);
        NightHands.LookAt(roots.Root.transform.position);
        await Wait(1.5f);
        Shoot("scare roots");
        await Until("it to go back", () => Of<float>(roots, "grown") == 0f, 15f);
        return "";
    }

    static async Task<string> Curtain()
    {
        var curtain = Work<TheatreCurtain>(Theatre);
        await Bring(Orangery, new Vector3(0f, 0f, -5f), 0f);
        typeof(TheatreCurtain).GetField("gone", Hidden).SetValue(curtain, 100f);
        typeof(TheatreCurtain).GetField("untilLight", Hidden).SetValue(curtain, 1f);
        await Wait(0.3f);
        await Bring(Theatre, new Vector3(0f, 0f, -6f), 0f);
        Shoot("scare curtain shut");
        await Until("the light", () => Of<float>(curtain, "searched") > 4.5f, 30f);
        Shoot("scare curtain found");
        await Until("it to go out", () => !curtain.Beam.enabled, 8f);
        return "";
    }

    // Looks at the row, looks away, and one more stands there; six times.
    static async Task<string> Row()
    {
        var row = Work<ArmouryRow>(Suits);
        await Bring(Orangery, new Vector3(0f, 0f, -5f), 0f);
        await Until("the row to be as it was", () => row.Suits.All(s => !s.gameObject.activeSelf), 10f);
        await Bring(Suits, new Vector3(0f, 0f, -6f), 0f);
        Shoot("row begin");
        for (int more = 1; more <= row.Suits.Length; more++)
        {
            await Bring(Suits, new Vector3(0f, 0f, -6f), 0f);
            await Bring(Suits, new Vector3(0f, 0f, -6f), 180f);
            await Until($"suit {more}", () => row.Suits.Count(s => s.gameObject.activeSelf) == more, 14f);
            await Bring(Suits, new Vector3(0f, 0f, -6f), 0f);
            Shoot($"row {more}");
        }
        return $"{row.Suits.Length} more";
    }

    // ---- The tasks

    // The first one on the wrong suit once.
    static async Task<string> Heave()
    {
        var chore = Work<HeaveSuit>(Suits);
        Transform room = House.Now.Rooms[Suits].transform;
        await Bring(Suits, new Vector3(-1f, 0f, 0.55f), 90f);
        Shoot("heave begin");
        float begun = Time.time;
        int walks = 0;
        while (!chore.IsDone)
        {
            int side = chore.State.Heaves[0] <= chore.State.Heaves[1] ? 0 : 1;
            await Bring(Suits, room.InverseTransformPoint(chore.StandAt[side].position), 90f);
            walks++;
            await Grab(chore, side);
            if (walks < 5) Shoot($"heave {walks}");
            while (!chore.IsDone && chore.State.Heaves[side] < HeaveSuit.Each && chore.State.Heaves[side] - chore.State.Heaves[1 - side] < HeaveSuit.Ahead)
            {
                Limit(begun, 120f);
                mouse = new Vector2(0f, Of<bool>(chore, "isReady") ? 60f * Time.deltaTime : 0f);
                await Frame();
            }
            await Release();
        }
        float took = Time.time - begun;
        await Bring(Suits, new Vector3(-1f, 0f, 0.55f), 90f);
        Shoot("heave upright");
        await End(chore.Chore, "heave");
        return $"{took:0} s, {walks} walks, {chore.State.Slips} slips";
    }

    static async Task<string> Helmets()
    {
        var chore = Work<HelmetFit>(Suits);
        float begun = Time.time;
        await Fit(chore, 0, 1);
        if (chore.State.Lies[0] != 1) throw new NightHands.Trouble("it does not lie before the wrong suit");
        await Wait(0.6f);
        Shoot("helmets fell");
        for (int i = 0; i < HelmetFit.Count; i++) await Fit(chore, i, i);
        float took = Time.time - begun;
        await End(chore.Chore, "helmets");
        return $"{took:0} s without the walks";
    }

    static async Task Fit(HelmetFit chore, int helmet, int suit)
    {
        Transform room = House.Now.Rooms[Suits].transform;
        Vector3 takes = room.InverseTransformPoint(chore.State.Lies[helmet] < 0 ? chore.Rack.position : chore.StandAt[chore.State.Lies[helmet]].position);
        await Bring(Suits, takes, 0f);
        await hands.Click(HandleOf(chore, HelmetFit.Helmet + helmet));
        await Until("to carry it", () => chore.State.Carrier[helmet] == NightHands.Me, 1.5f);
        if (helmet == chore.State.Haunted)
        {
            await Wait(4.5f);
            Shoot("helmets hair");
        }
        else if (suit != helmet) Shoot("helmets carried");
        await Bring(Suits, room.InverseTransformPoint(chore.StandAt[suit].position), 0f);
        await Grab(chore, suit);
        await Wait(0.6f);
        Shoot($"helmets {helmet} on {suit}");
        for (float t = Time.time + 8f; chore.State.Carrier[helmet] >= 0 && Time.time < t; await Frame())
        {
            float turn = Of<float>(chore, "turn");
            mouse = Mathf.Abs(turn) > 4f ? new Vector2(Mathf.Clamp(turn / HelmetFit.PerDegree, -70f * Time.deltaTime, 70f * Time.deltaTime), 0f) : new Vector2(0f, -70f * Time.deltaTime);
        }
        await Release();
        if (chore.State.Carrier[helmet] >= 0) throw new NightHands.Trouble("it does not go on");
    }


    // One is pulled too fast.
    static async Task<string> Silver()
    {
        var chore = Work<HookSilver>(Upside);
        await Bring(Upside, House.Now.Rooms[Upside].transform.InverseTransformPoint(chore.StandAt.position), 0f);
        Shoot("silver begin");
        await Grab(chore, 0);
        float begun = Time.time;
        bool isTorn = false, isShot = false;
        while (!chore.IsDone)
        {
            if (Time.time - begun > 90f) throw new NightHands.Trouble($"not done: has {chore.State.On}, home {chore.State.Home}, slips {chore.State.Slips}, mine {MineOf(chore)}, aim {Of<Vector2>(chore, "aim"):0.00}, at {Of<Vector2>(chore, "at"):0.00}, reeled {Of<float>(chore, "reeled"):0.00}, pull {Of<float>(chore, "pull"):0}, strain {Of<float>(chore, "strain"):0}, out {chore.State.Out:0.00}");
            if (MineOf(chore) < 0) throw new NightHands.Trouble($"lost it after {Time.time - begun:0.00} s: held {chore.State.Hold[0]}, body {Crew.Now.Mine.transform.position - chore.StandAt.position}, reel to eye {(chore.Reel.position - Crew.Now.Mine.Eye.position).magnitude:0.00}, on {chore.State.On}, home {chore.State.Home}, aim {Of<Vector2>(chore, "aim"):0.00}, control {Crew.Now.Mine.HasControl}, keys {Keys.Held(Do.Use)}, laden {Bags.Now.IsLaden(0)}, hidden {Hunter.Now.IsHidden(0)}, trip {Trips.Now.IsTripping(0)}");
            Vector2 per;
            if (chore.State.On < 0)
            {
                int next = Enumerable.Range(0, HookSilver.Pieces).First(i => (chore.State.Home >> i & 1) == 0);
                per = Vector2.ClampMagnitude((new Vector2(chore.Places[next].x, chore.Places[next].z) - Of<Vector2>(chore, "aim")) / 0.016f, 60f * Time.deltaTime);
            }
            else per = Vector2.down * (isTorn ? 120f : 420f) * Time.deltaTime;
            isTorn |= chore.State.Slips > 0;
            if (!isShot && chore.Arm.gameObject.activeSelf)
            {
                isShot = true;
                await Wait(0.3f);
                Shoot("silver held");
            }
            mouse = per;
            await Frame();
        }
        float took = Time.time - begun;
        await End(chore.Chore, "silver");
        if (!isShot) throw new NightHands.Trouble("nothing held on to one of them");
        return $"{took:0} s, {chore.State.Slips} slips";
    }

    // Alone: a little ahead of the end that follows.
    static async Task<string> Trays()
    {
        var chore = Work<TrayRise>(Upside);
        await Bring(Upside, House.Now.Rooms[Upside].transform.InverseTransformPoint(chore.StandsAt[0].position), 90f);
        Shoot("trays begin");
        await Grab(chore, 0);
        float begun = Time.time;
        int shot = 0;
        while (!chore.IsDone)
        {
            Limit(begun, 150f);
            float own = Of<float[]>(chore, "own")[0], goal = chore.State.Spills == 0 ? 1f : Mathf.Max(0.05f, chore.State.Right + 0.045f);
            mouse = new Vector2(0f, Mathf.Clamp((goal - own) / 0.0045f - 0.13f * Time.deltaTime / 0.0045f, -150f * Time.deltaTime, 150f * Time.deltaTime));
            if (shot == 0 && chore.State.Spills > 0 || shot == 1 && chore.State.Gone == 1 || shot == 2 && chore.State.Gone == 1 && own > 0.5f) Shoot($"trays {shot++}");
            await Frame();
        }
        float took = Time.time - begun;
        await End(chore.Chore, "trays");
        return $"{took:0} s, {chore.State.Spills} spills";
    }

    static async Task<string> Prune()
    {
        var chore = Work<PruneTree>(Orangery);
        await Bring(Orangery, new Vector3(0f, 0f, -0.9f), 0f);
        await Grab(chore, 0);
        await Wait(0.6f);
        Shoot("prune begin");
        float begun = Time.time;
        // One living one first.
        int living = Enumerable.Range(0, PruneTree.Count).First(i => (chore.State.Dead >> i & 1) == 0);
        await Cut(chore, living);
        await Wait(0.3f);
        Shoot("prune bleeds");
        await Wait(0.9f);
        while (!chore.IsDone)
        {
            Limit(begun, 60f);
            int next = Enumerable.Range(0, PruneTree.Count).Where(i => (chore.State.Dead >> i & 1) != 0 && (chore.State.Cut >> i & 1) == 0).OrderBy(i => i == chore.State.Finger).First();
            await Cut(chore, next);
            if (next == chore.State.Finger) Shoot("prune finger");
            await Wait(0.35f);
        }
        float took = Time.time - begun;
        await End(chore.Chore, "prune");
        return $"{took:0} s";
    }

    static async Task Cut(PruneTree chore, int twig)
    {
        float to = PruneTree.Base(twig).x, began = Time.time;
        while (Mathf.Abs(Of<float>(chore, "at") - to) > 0.004f || Of<float>(chore, "close") > 0.05f)
        {
            Limit(began, 6f);
            mouse = new Vector2(Mathf.Clamp((to - Of<float>(chore, "at")) / 0.0045f, -60f * Time.deltaTime, 60f * Time.deltaTime), 90f * Time.deltaTime);
            await Frame();
        }
        for (float t = Time.time + 0.5f; Time.time < t && Of<float>(chore, "stunned") <= 0f; await Frame()) mouse = new Vector2(0f, -110f * Time.deltaTime);
        mouse = Vector2.zero;
    }

    static async Task<string> Well()
    {
        var chore = Work<WellWater>(Orangery);
        float begun = Time.time;
        for (int bucket = 0; !chore.IsDone; bucket++)
        {
            Limit(begun, 150f);
            await Bring(Orangery, new Vector3(-4f, 0f, 3.6f), 0f);
            await Grab(chore, WellWater.Rope);
            await Wait(0.5f);
            if (bucket == 0) Shoot("well begin");
            bool wasHeld = false;
            while (chore.State.Up < 1f)
            {
                Limit(begun, 150f);
                mouse = new Vector2(0f, Mathf.Sin(Time.time * 6f) * 95f * Time.deltaTime);
                if (!wasHeld && chore.State.Grasp == Grasp.Holds) Shoot("well something holds it");
                wasHeld |= chore.State.Grasp == Grasp.Holds;
                await Frame();
            }
            await Release();
            await hands.Click(HandleOf(chore, WellWater.Bucket));
            await Until("to carry it", () => chore.State.Carrier == NightHands.Me, 1.5f);
            Vector3 pours = House.Now.Rooms[Orangery].transform.InverseTransformPoint(chore.Pours.position);
            await Bring(Orangery, pours, 110f);
            if (bucket == 0) Shoot("well carried");
            await Grab(chore, WellWater.Pour);
            if (bucket == 0)
            {
                for (float t = Time.time + 0.7f; Time.time < t; await Frame()) mouse = new Vector2(0f, -140f * Time.deltaTime);
                Shoot("well too fast");
                mouse = Vector2.zero;
                await Wait(1f);
            }
            float began = Time.time;
            while (chore.State.Left > 0f && !chore.IsDone)
            {
                Limit(began, 20f);
                mouse = new Vector2(0f, (Of<float>(chore, "tilt") - 0.6f) * 60f * Mathf.Min(1f, 4f * Time.deltaTime));
                if (bucket == 0 && Time.time - began > 1.5f && Time.time - began < 1.5f + Time.deltaTime * 1.5f) Shoot("well pours");
                await Frame();
            }
            await Release();
            if (chore.IsDone) break;
            await Bring(Orangery, new Vector3(-4f, 0f, 3.6f), 0f);
            await hands.Click(HandleOf(chore, WellWater.Bucket));
            await Until("to hang it back", () => chore.State.Carrier < 0, 1.5f);
        }
        float took = Time.time - begun;
        await End(chore.Chore, "well");
        return $"{took:0} s without the walks, spilled {chore.State.Spills} times";
    }

    static async Task<string> Puppet()
    {
        var chore = Work<Marionette>(Theatre);
        await Bring(Theatre, new Vector3(-3f, 0.72f, 4.4f), 0f);
        await Grab(chore, 0);
        await Wait(0.8f);
        Shoot("puppet begin");
        for (float t = Time.time + 1.5f; Time.time < t && chore.State.Knots == 0; await Frame()) mouse = new Vector2((Time.time * 4f % 2f < 1f ? 500f : -500f) * Time.deltaTime, 0f);
        mouse = Vector2.zero;
        await Wait(0.4f);
        Shoot("puppet knot");
        await Wait(1f);
        var scene = (Vector2[])typeof(Marionette).GetField("Scene", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        float begun = Time.time;
        int shot = 0;
        while (!chore.IsDone)
        {
            Limit(begun, 60f);
            int step = Mathf.RoundToInt(chore.State.Much * scene.Length);
            if (chore.State.IsTurned)
            {
                mouse = Vector2.zero;
                if (shot == 0 && Of<float>(chore, "looks") > 1.3f || shot == 1 && Of<float>(chore, "looks") > 3f) Shoot($"puppet turned {shot++}");
            }
            else if (step < scene.Length) mouse = Vector2.ClampMagnitude((scene[step] - Of<Vector2>(chore, "at")) * 26f, 60f * Time.deltaTime);
            await Frame();
        }
        float took = Time.time - begun;
        await End(chore.Chore, "puppet");
        return $"{took:0} s, {chore.State.Knots} knots";
    }

    static async Task<string> Stage()
    {
        var chore = Work<StageLight>(Theatre);
        await Bring(Theatre, new Vector3(0f, 0f, -0.2f), 0f);
        // The curtain first.
        await Wait(8f);
        Shoot("stage begin");
        float begun = Time.time;
        for (int piece = 0; piece < StageLight.Pieces; piece++)
        {
            await Bring(Theatre, new Vector3(0f, 0f, 0.1f), 0f);
            await Grab(chore, StageLight.Mirror);
            Vector3 way = House.Now.Rooms[Theatre].transform.InverseTransformDirection(chore.Flats[piece].position + Vector3.up * chore.Middles[piece] - chore.Head.position);
            var to = new Vector2(Mathf.Atan2(way.x, way.z), Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude)) * Mathf.Rad2Deg;
            for (float t = Time.time + 4f; Time.time < t && (Of<Vector2>(chore, "aim") - to).magnitude > 0.5f; await Frame()) mouse = Vector2.ClampMagnitude((to - Of<Vector2>(chore, "aim")) / 0.55f * 4f, 80f) * Time.deltaTime;
            mouse = Vector2.zero;
            await Wait(0.4f);
            Shoot($"stage lights {piece}");
            await Release();
            Vector3 stand = House.Now.Rooms[Theatre].transform.InverseTransformPoint(chore.StandAt[piece].position);
            await Bring(Theatre, stand, 0f);
            await Grab(chore, piece + 1);
            // The first one falls over once.
            if (piece == 0)
            {
                for (float t = Time.time + 3f; Time.time < t && chore.State.Falls == 0; await Frame()) mouse = new Vector2(120f * Time.deltaTime, 0f);
                await Wait(0.3f);
                Shoot("stage falls");
                await Release();
                await Grab(chore, piece + 1);
            }
            float began = Time.time;
            while ((chore.State.Right >> piece & 1) == 0)
            {
                Limit(began, 15f);
                mouse = new Vector2(Mathf.Clamp(Of<float>(chore, "tilt") / 0.6f * 4f, -40f, 40f) * Time.deltaTime, 0f);
                await Frame();
            }
            await Release();
            if (piece != StageLight.Pieces - 2) continue;
            NightHands.LookAt(chore.Guest.position + Vector3.up);
            await Wait(1.3f);
            Shoot("stage somebody sits");
            await Until("him to be gone", () => chore.State.Slip == Slip.Over, 4f);
        }
        float took = Time.time - begun;
        await End(chore.Chore, "stage");
        return $"{took:0} s without the walks, fell {chore.State.Falls} times";
    }

    static async Task<string> Bones()
    {
        var chore = Work<MusicianBones>(Ballroom);
        Transform room = House.Now.Rooms[Ballroom].transform;
        float begun = Time.time;
        // The first one goes to the wrong one.
        for (int bone = 0; bone < MusicianBones.Many; bone++)
            for (int whose = bone == 0 ? 1 : bone; whose >= bone; whose--)
            {
                await Bring(Ballroom, room.InverseTransformPoint(chore.CaseAt[bone].position) + new Vector3(0f, 0f, -0.9f) - Vector3.up * 0.07f, 0f);
                if (bone == 0 && whose == 1) Shoot("bones case");
                await hands.Click(HandleOf(chore, MusicianBones.Many + bone));
                await Until("to carry it", () => chore.State.By[bone] == NightHands.Me, 1.5f);
                Transform stand = chore.StandAt[whose];
                await Bring(Ballroom, room.InverseTransformPoint(stand.position), 0f);
                NightHands.LookAt(chore.Heads[whose].position);
                await Wait(0.3f);
                if (whose != bone)
                {
                    await hands.Click(HandleOf(chore, whose));
                    await Until("him to throw it back", () => chore.State.Wrongs == 1, 1.5f);
                    await Wait(0.25f);
                    Shoot("bones thrown");
                    await Wait(1f);
                    continue;
                }
                await Grab(chore, bone);
                await Wait(0.3f);
                Shoot($"bones turn {bone}");
                float began = Time.time;
                while ((chore.State.Given >> bone & 1) == 0)
                {
                    Limit(began, 12f);
                    mouse = new Vector2(Mathf.Clamp(-Of<float>(chore, "turn") / 2.2f, -45f * Time.deltaTime, 45f * Time.deltaTime), 0f);
                    await Frame();
                }
                await Release();
            }
        float took = Time.time - begun;
        await Until("the task to be done", () => Chores.Now.IsDone(chore.Chore.Task), 4f);
        await Bring(Ballroom, new Vector3(0f, 0f, 2.6f), 0f);
        Shoot("bones waltz");
        await Wait(5.5f);
        Shoot("bones look at you");
        return $"{took:0} s without the walks, {chore.State.Wrongs} wrong";
    }

    static async Task<string> Hoist()
    {
        var chore = Work<HoistChandelier>(Ballroom);
        Transform room = House.Now.Rooms[Ballroom].transform;
        await Bring(Ballroom, new Vector3(0f, 0f, -4.5f), 0f);
        Shoot("hoist begin");
        float begun = Time.time;
        int walks = 0;
        while (!chore.IsDone)
        {
            int side = chore.State.Pulls[0] <= chore.State.Pulls[1] ? 0 : 1;
            await Bring(Ballroom, room.InverseTransformPoint(chore.StandAt[side].position), side == 0 ? 90f : -90f);
            walks++;
            await Grab(chore, side);
            if (walks < 3) Shoot($"hoist rope {side}");
            while (!chore.IsDone && chore.State.Pulls[side] < HoistChandelier.Each && chore.State.Pulls[side] - chore.State.Pulls[1 - side] < HoistChandelier.Ahead)
            {
                Limit(begun, 120f);
                mouse = new Vector2(0f, Of<bool>(chore, "isFull") ? -60f * Time.deltaTime : 0f);
                await Frame();
            }
            await Release();
            if (walks != 3) continue;
            NightHands.LookAt(chore.Guest.position - Vector3.up * 0.5f);
            await Wait(2f);
            Shoot("hoist he looks");
        }
        float took = Time.time - begun;
        for (int i = 0; i < 5; i++)
        {
            NightHands.LookAt(chore.Guest.position - Vector3.up * 0.5f);
            Shoot($"hoist falls {i}");
            await Wait(0.45f);
        }
        await End(chore.Chore, "hoist");
        return $"{took:0} s, {walks} walks, {chore.State.Crashes} crashes";
    }

    static async Task<string> Cake()
    {
        var chore = Work<CutCake>(Wedding);
        await Bring(Wedding, House.Now.Rooms[Wedding].transform.InverseTransformPoint(chore.StandAt.position), 0f);
        await Grab(chore, 0);
        await Wait(0.6f);
        Shoot("cake begin");
        float begun = Time.time;
        // Once while it breathes in.
        while (chore.State.Squeals == 0)
        {
            Limit(begun, 8f);
            mouse = new Vector2(0f, CutCake.IsSwelling(Time.time) ? -90f * Time.deltaTime : 0f);
            await Frame();
        }
        Shoot("cake squeals");
        for (int shown = 0; !chore.IsDone; await Frame())
        {
            Limit(begun, 60f);
            mouse = new Vector2(0f, CutCake.IsSwelling(Time.time) || CutCake.IsSwelling(Time.time + 0.1f) ? 0f : -60f * Time.deltaTime);
            if (chore.State.Cuts <= shown) continue;
            shown = chore.State.Cuts;
            Shoot($"cake cut {shown}");
        }
        float took = Time.time - begun;
        await End(chore.Chore, "cake");
        NightHands.LookAt(chore.Eye.position);
        await Wait(1.5f);
        Shoot("cake looks");
        return $"{took:0} s, {chore.State.Squeals} squeals";
    }

    // Alone: the first time she is let go too late, after that in time.
    static async Task<string> Veil()
    {
        var chore = Work<SewVeil>(Wedding);
        Vector3 stand = House.Now.Rooms[Wedding].transform.InverseTransformPoint(chore.StandAt.position);
        await Bring(Wedding, stand, 0f);
        await Grab(chore, 0);
        await Wait(0.8f);
        Shoot("veil begin");
        await Until("her to look", () => chore.State.IsWatching, 9f);
        await Release();
        NightHands.LookAt(chore.Head.position);
        await Wait(0.3f);
        Shoot("veil she looks");
        if (!Prompts.IsRefusal(chore.PromptOf(0))) throw new NightHands.Trouble("nothing keeps him from sewing while she looks");
        await Until("her to turn back", () => !chore.State.IsWatching && chore.State.Turn == 0f, 4f);
        float begun = Time.time;
        while (!chore.IsDone)
        {
            Limit(begun, 90f);
            await Grab(chore, 0);
            while (!chore.IsDone && chore.State.Turn < 0.7f)
            {
                mouse = new Vector2((Of<int>(chore, "mine") % 2 == 0 ? 90f : -90f) * Time.deltaTime, 0f);
                await Frame();
                if (chore.State.Reach != Slip.Now) continue;
                mouse = Vector2.zero;
                await Wait(1.6f);
                Shoot("veil her hand");
                await Until("her hand to go", () => chore.State.Reach == Slip.Over, 4f);
            }
            await Release();
            NightHands.LookAt(chore.Head.position);
            if (!chore.IsDone) await Until("her to turn back", () => chore.State.Turn == 0f, 4f);
        }
        float took = Time.time - begun;
        await End(chore.Chore, "veil");
        await Bring(Wedding, new Vector3(0f, 0f, 1f), 180f);
        await Wait(2.5f);
        NightHands.LookAt(chore.Head.position);
        await Wait(0.3f);
        Shoot("veil after");
        return $"{took:0} s, {chore.State.Snaps} snaps";
    }

    static async Task<string> Guests()
    {
        var guests = Work<WaxGuests>(Wedding);
        await Bring(Wedding, new Vector3(0f, 0f, -6.2f), 0f);
        Shoot("guests from the door");
        await Bring(Wedding, new Vector3(0f, 0f, 1.6f), 0f);
        await Wait(3f);
        float turned = guests.Heads.Max(h => Quaternion.Angle(h.localRotation, Quaternion.identity));
        await Bring(Wedding, new Vector3(0f, 0f, 1.6f), 180f);
        Quaternion[] before = guests.Heads.Select(h => h.rotation).ToArray();
        Shoot("guests turned");
        await Wait(1.5f);
        int moved = guests.Heads.Where((h, i) => !ChoreKit.IsUnseen(h.position) && Quaternion.Angle(before[i], h.rotation) > 0.1f).Count();
        if (moved > 0) throw new NightHands.Trouble($"{moved} heads move while somebody looks");
        await Bring(Wedding, new Vector3(-1f, 0f, 0.25f), 195f);
        Shoot("guests from close by");
        return $"turned up to {turned:0} degrees, none while looked at";
    }
}
