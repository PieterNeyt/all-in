using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// Does tasks 1 to 12 in the scene Night: hall, library, bath house, chair room, clock room and gallery. With the keyboard and the mouse that the game reads itself, as somebody who reacts after a fifth of a second. Every task also with its mistake.
// bash AgentScripts/tasks-a.sh [chain,beam,beam2,...], see Everything. Output: Temp/Shots/tasks_a.txt and tasks_a_*.png.
public static class TryTasksA
{
    const string Log = "Temp/Shots/tasks_a.txt", Backup = "Night kept before the trial";
    const int Hall = NightRing.Hall, LibraryRoom = 3, BathRoom = 5, ChairsRoom = 6, ClockRoom = 8, GalleryRoom = 9, Friend = 2;
    const float Reacts = 0.2f;
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    static NightHands hands;
    static Vector2 mouse;
    static readonly HashSet<Do> keys = new HashSet<Do>();
    static RoomSpot? friend;
    static Action also;
    static readonly Queue<(float at, Vector2 seen)> late = new Queue<(float, Vector2)>();

    static int Me => NightHands.Me;
    static Player Mine => NightHands.Mine;
    static HunterRules Rules => (HunterRules)typeof(Hunter).GetField("rules", Hidden).GetValue(Hunter.Now);
    static T Of<T>(object from, string name) => (T)(from.GetType().GetField(name, Hidden) ?? throw new Exception($"{from.GetType()} has no {name}")).GetValue(from);

    public static async Task<string> Run(string what, float seconds)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        void Tell(string line) => File.AppendAllText(Log, line + "\n");
        if (!PlayerPrefs.HasKey(Backup)) PlayerPrefs.SetString(Backup, PlayerPrefs.GetString(SaveKey, ""));
        PlayerPrefs.Save();
        (friend, also) = (null, null);
        keys.Clear();
        hands = new NightHands("Temp/Shots/tasks_a_", seconds, Tell);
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
        Tell(hands.Wrongs == 0 ? "CHORES OK" : $"CHORES NOT OK: {hands.Wrongs} wrong");
        return "\n" + File.ReadAllText(Log);
    }

    static string SaveKey => (string)typeof(NightSave).GetField("Key", BindingFlags.Static | BindingFlags.NonPublic).GetRawConstantValue();

    // ---- The keyboard and the mouse, every frame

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
        also?.Invoke();
        if (friend is RoomSpot at)
        {
            var playing = Of<List<int>>(Crew.Now, "playing");
            if (!playing.Contains(Friend)) playing.Add(Friend);
            Crew.Now.Hear(990 + Friend, Friend, new Moved { At = Time.unscaledTime, Scene = Crew.Now.gameObject.scene.buildIndex, Room = at.Room, Body = new BodyState { Place = at.At, Turn = at.Turn }, Him = new RoomSpot(-1, Vector3.zero) });
        }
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

    // What he saw a fifth of a second ago.
    static Vector2 Late(Vector2 now)
    {
        late.Enqueue((Time.time, now));
        while (late.Count > 1 && late.Peek().at < Time.time - Reacts) late.Dequeue();
        return late.Peek().seen;
    }

    // ---- The night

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
            await hands.Until("the hunter to be there", () => Hunter.Now.State.Mood != HunterMood.Away, 2f);
            typeof(HunterRules).GetField("calm", Hidden).SetValue(Rules, 1e6f);
            Hunter.Now.Daze(1e6f);
            foreach (Locks.Kind kind in Locks.All) Night.Now.Unlock(kind.Room);
            return $"night {NightHands.State.Number}";
        });
        foreach (string one in what)
        {
            ChoreDealer.Tonight(0, 1, 6, 7, 10, 11, 12, 13, 16, 17, 18, 19);
            foreach (BagThing thing in NightHands.Mines.ToArray()) Bags.Now.Remove(thing);
            await Wait(0.3f);
            switch (one)
            {
                case "chain": await hands.Step("chain, one wrong loop", Chain); break;
                case "beam": await hands.Step("beam alone", () => Beam(false)); break;
                case "beam2": await hands.Step("beam with a friend", () => Beam(true)); break;
                case "sort": await hands.Step("books by colour", Sort); break;
                case "search": await hands.Step("the list alone", () => Search(false)); break;
                case "search2": await hands.Step("a friend reads the list", () => Search(true)); break;
                case "drain": await hands.Step("drain", Drain); break;
                case "pipe": await hands.Step("tap and pipe alone", () => Pipe(false)); break;
                case "pipe2": await hands.Step("tap, a friend holds the pipe", () => Pipe(true)); break;
                case "hold2": await hands.Step("pipe, a friend turns the tap", HoldPipe); break;
                case "shy": await hands.Step("the frightened chair", Shy); break;
                case "table": await hands.Step("four chairs alone", () => Table(false)); break;
                case "table2": await hands.Step("four chairs, a friend looks", () => Table(true)); break;
                case "wheels": await hands.Step("two wheels", Wheels); break;
                case "midnight": await hands.Step("to midnight alone", () => Midnight(false)); break;
                case "midnight2": await hands.Step("to midnight, a friend hangs", () => Midnight(true)); break;
                case "hang2": await hands.Step("hang, a friend pushes", Hang); break;
                case "portraits": await hands.Step("three portraits", Portraits); break;
                case "paint": await hands.Step("paint alone", Paint); break;
                case "pose2": await hands.Step("pose, a friend paints", Pose); break;
                case "cases": await hands.Step("let go, caught, dealt again, gone", Cases); break;
                default: throw new Exception($"unknown {one}");
            }
            (mouse, also, friend) = (Vector2.zero, null, null);
            Of<List<int>>(Crew.Now, "playing").Remove(Friend);
            keys.Clear();
        }
    }

    static T Chore<T>(int room) where T : Component => House.Now.Rooms[room].GetComponentInChildren<T>(true);
    static Handle HandleOf(Component owner, int number) => House.Now.Rooms[owner.GetComponent<Chore>().Room].GetComponentsInChildren<Handle>(true).First(h => h.Owner == owner && h.Number == number);
    static Vector3 In(int room, Vector3 world) => House.Now.Rooms[room].transform.InverseTransformPoint(world);
    static void As(object chore, object ask) => chore.GetType().GetMethod("Judge", Hidden).Invoke(chore, new[] { ask, (object)Friend });

    static async Task Grab(Component owner, int number)
    {
        string said = await hands.Says(HandleOf(owner, number));
        if (Prompts.IsRefusal(said)) throw new NightHands.Trouble($"it says \"{Prompts.Words(said)}\"");
        keys.Add(Do.Use);
        await Frame();
        await Frame();
    }

    static async Task Release()
    {
        mouse = Vector2.zero;
        late.Clear();
        keys.Clear();
        await Wait(0.15f);
    }

    static async Task Enter(int room, string picture)
    {
        House.Now.Bring(NightHands.Inside(room));
        await Wait(1f);
        hands.Shoot(picture + " begin");
        await Wait(0.1f);
    }

    static async Task End(Component chore, string name)
    {
        Chore of = chore.GetComponent<Chore>();
        await Until("the task to be done", () => Chores.Now.IsDone(of.Task), 3f);
        await Wait(1.4f);
        hands.Shoot(name + " done");
        await Wait(0.2f);
        // Where the part will lie he has to be able to stand beside it.
        RoomSpot drop = new RoomSpot(of.Room, In(of.Room, of.Drop.position));
        hands.Must(House.Now.Ground(of.Room).Stands(drop.At, 0.35f, out Vector3 floor) && Mathf.Abs(floor.y - drop.At.y) < 0.15f, $"nobody can stand at the drop {drop.At:0.0}");
        await hands.WalkTo(NightHands.FreeAt(of.Room, drop.At), 0.4f);
    }

    static void Hurry(float begun, float most, string words)
    {
        if (Time.time - begun > most) throw new NightHands.Trouble($"after {most} s: {words}");
    }

    static void Move(float x, float y) => mouse = new Vector2(x, y) * Time.deltaTime;
    static float DoneOf(Component chore) => Chores.Now.Progress(chore.GetComponent<Chore>().Task);

    // Does this every frame until it is so.
    static async Task Work(string what, Func<bool> isEnough, Action how, float most)
    {
        for (float begun = Time.time; !isEnough(); await Frame())
        {
            Hurry(begun, most, what);
            how();
        }
        mouse = Vector2.zero;
    }

    // ---- 1 and 2: the great hall

    static async Task<string> Chain()
    {
        var chore = Chore<ChainChore>(Hall);
        await Enter(Hall, "chain");
        await Grab(chore, chore.State.Order[ChainChore.Loops - 1]);
        await Until("to have the loop", () => chore.State.By == Me, 1f);
        await Work("the wrong loop does not jerk", () => chore.State.Jerks > 0, () => Move(ChainChore.WayOf(chore.State.Which).x * 120f, ChainChore.WayOf(chore.State.Which).y * 120f), 5f);
        hands.Shoot("chain jerks");
        hands.Must(chore.State.Freed == 0 && DoneOf(chore) == 0f, "a wrong loop changes how far it is");
        await Release();
        float begun = Time.time;
        for (int n = 0; n < ChainChore.Loops; n++)
        {
            await Grab(chore, chore.State.Order[n]);
            await Until("to have the loop", () => chore.State.By == Me, 1f);
            bool isShot = false;
            await Work($"loop {n} does not come out", () => chore.State.Freed > n, () =>
            {
                Vector2 way = ChainChore.WayOf(chore.State.Which) * 120f;
                Move(way.x, way.y);
                if (isShot || chore.State.Pulled < 0.6f) return;
                isShot = true;
                hands.Shoot($"chain loop {n}");
            }, 10f);
            await Release();
        }
        float took = Time.time - begun;
        await Wait(0.6f);
        hands.Shoot("chain goes out");
        await End(chore, "chain");
        hands.Must(!GreatDoor.IsBlown && chore.State.IsOff, "the chain is not off, or the door is open");
        return $"{took:0} s after one mistake";
    }

    static async Task<string> Beam(bool isTwo)
    {
        var chore = Chore<BeamChore>(Hall);
        await Enter(Hall, "beam");
        float saw = 0f;
        if (isTwo)
        {
            friend = new RoomSpot(Hall, Flat(In(Hall, chore.Stands[1].position)), chore.transform.eulerAngles.y - House.Now.Rooms[Hall].transform.eulerAngles.y - 90f);
            also = () =>
            {
                if (chore.State.Ends[1] < 0) As(chore, new BeamAsk { What = BeamChore.Act.Take, End = 1 });
                if (!chore.IsOpen || chore.State.Side != 1)
                {
                    saw = chore.State.Saw;
                    return;
                }
                saw = Mathf.MoveTowards(saw, 1f, 3f * Time.deltaTime);
                As(chore, new BeamAsk { What = saw >= 0.99f ? BeamChore.Act.Arrive : BeamChore.Act.Slide, End = chore.State.Side, Saw = saw });
            };
            await Wait(0.4f);
        }
        await Grab(chore, 0);
        await Until("to have the saw", () => chore.State.Ends[0] == Me, 1f);
        float begun = Time.time;
        int shots = 0;
        await Work("the beam is not through", () => chore.IsDone, () =>
        {
            Move(0f, chore.State.Side == 0 ? -110f : 0f);
            if (DoneOf(chore) < new[] { 0.2f, 0.62f, 2f }[shots]) return;
            shots++;
            hands.Shoot($"beam {shots}");
        }, 60f);
        float took = Time.time - begun;
        await Release();
        (friend, also) = (null, null);
        await End(chore, "beam");
        return $"{took:0} s, {chore.State.Binds} times stuck";
    }

    // ---- 3 and 4: the library

    static async Task<string> Sort()
    {
        var chore = Chore<SortChore>(LibraryRoom);
        await Enter(LibraryRoom, "sort");
        float begun = Time.time;
        for (int n = 0; n < SortChore.Books; n++)
        {
            int which = Enumerable.Range(0, SortChore.Books).Where(i => !chore.State.In[i]).OrderBy(i => (chore.Covers[i].position - Mine.transform.position).magnitude).First();
            await hands.Click(HandleOf(chore, which));
            await Until("to have the book", () => chore.State.By[which] == Me, 1f);
            await Wait(0.5f);
            if (n == 0)
            {
                hands.Shoot("sort in hand");
                await hands.Click(HandleOf(chore, SortChore.Books + (which + 1) % SortChore.Books));
                await Until("it to burp", () => chore.State.Burps == 1, 1f);
                hands.Must(chore.State.By[which] == Me && !chore.State.In[which], "the book is lost after a mistake");
            }
            await Grab(chore, SortChore.Books + which);
            await Until("it to stand at its hole", () => chore.State.In[which], 1f);
            // A shove, and a rest in which it may push back.
            await Work("the book does not go in", () => chore.State.Into[which] >= 1f, () => Move(0f, Time.time % 0.8f < 0.55f ? 150f : 0f), 15f);
            if (n == 1) hands.Shoot("sort pushes");
            await Release();
        }
        float took = Time.time - begun;
        NightHands.LookAt(chore.Case.position + Vector3.up);
        await Wait(0.5f);
        hands.Shoot("sort name");
        await End(chore, "sort");
        return $"{took:0} s with one mistake";
    }

    static async Task<string> Search(bool isTwo)
    {
        var chore = Chore<SearchChore>(LibraryRoom);
        await Enter(LibraryRoom, "search");
        float begun = Time.time;
        if (isTwo)
        {
            friend = new RoomSpot(LibraryRoom, In(LibraryRoom, chore.List.position) + Vector3.forward * 0.62f, 180f);
            await Wait(0.3f);
            As(chore, new SearchAsk { What = SearchWish.Read });
            hands.Must(chore.State.Reader == Friend, "the friend does not read");
        }
        else
        {
            await Grab(chore, SearchChore.Books);
            await Until("to read", () => chore.State.Reader == Me, 1f);
            await Wait(2f);
            hands.Shoot("search list");
            hands.Must(chore.Lines.Count(l => l.gameObject.activeSelf) == SearchChore.Listed, "not the whole list for whoever is alone");
            await Release();
        }
        async Task Pull(int slot, Func<bool> isEnough, string picture)
        {
            await Grab(chore, slot);
            await Wait(1.6f);
            hands.Shoot(picture);
            await Work("the book does not come", isEnough, () => Move(0f, -90f), 4f);
            await Release();
        }
        int wrong = Enumerable.Range(0, SearchChore.Books).First(s => !chore.State.Wanted.Contains(chore.State.Slots[s]));
        await Pull(wrong, () => chore.State.Coughs == 1, "search wrong");
        hands.Must(chore.State.Found == 0, "a wrong book counts");
        for (int i = 0; i < SearchChore.Listed; i++)
        {
            int slot = Array.IndexOf(chore.State.Slots, chore.State.Wanted[i]), bit = 1 << i;
            await Pull(slot, () => (chore.State.Found & bit) != 0, $"search ear {i}");
        }
        float took = Time.time - begun;
        (friend, also) = (null, null);
        await End(chore, "search");
        return $"{took:0} s with one mistake";
    }

    // ---- 5 and 6: the bath house

    static async Task<string> Drain()
    {
        var chore = Chore<DrainChore>(BathRoom);
        await Enter(BathRoom, "drain");
        await Grab(chore, 0);
        await Until("to have the hair", () => chore.State.By == Me, 1f);
        float begun = Time.time;
        await PullHair(chore, () => chore.State.Slips > 0, 330f);
        float kept = chore.State.Out;
        await PullHair(chore, () => chore.State.Out > 0.5f, 85f);
        hands.Shoot("drain half");
        await PullHair(chore, () => chore.State.Out > 0.87f, 85f);
        hands.Shoot("drain pulls back");
        await PullHair(chore, () => chore.State.Out >= 1f, 85f);
        float took = Time.time - begun;
        hands.Must(kept > 0f, "a slip takes away what was out");
        await Release();
        await End(chore, "drain");
        return $"{took:0} s with one slip, at place {chore.State.Where}";
    }

    // Up to the end of his arms and down again.
    static async Task PullHair(DrainChore chore, Func<bool> isEnough, float speed)
    {
        bool isUp = true;
        await Work($"the hair stays at {chore.State.Out:0.00}", isEnough, () =>
        {
            float grip = Of<float>(chore, "shownGrip");
            isUp = grip < 0.12f || isUp && grip < 0.78f;
            Move(0f, isUp ? speed : -130f);
        }, 60f);
    }

    static void RoundAndRound(PipeChore chore)
    {
        float at = Of<float>(chore, "hand") * Mathf.Deg2Rad;
        Move(45f * Mathf.Cos(at), -45f * Mathf.Sin(at));
    }

    // To where it leaks, as quick as somebody sees it.
    static void ToTheLeak(PipeChore chore)
    {
        float off = (chore.State.Crack + 0.5f) / 3f - Of<float>(chore, "hands");
        Move(Mathf.Clamp(Late(new Vector2(off, 0f)).x * 300f, -90f, 90f), 0f);
    }

    static async Task<string> Pipe(bool isTwo)
    {
        var chore = Chore<PipeChore>(BathRoom);
        await Enter(BathRoom, "pipe");
        float begun = Time.time, wrist = 0.5f;
        int trips = 0;
        if (isTwo)
        {
            friend = new RoomSpot(BathRoom, new Vector3(6.6f, 0f, -0.86f), 90f);
            await Wait(0.3f);
            As(chore, new PipeAsk { What = PipeWish.Hold });
            hands.Must(chore.State.Holder == Friend, "the friend does not hold");
            also = () =>
            {
                wrist = Mathf.MoveTowards(wrist, Late(new Vector2((chore.State.Crack + 0.5f) / 3f, 0f)).x, 0.9f * Time.deltaTime);
                As(chore, new PipeAsk { What = PipeWish.Moved, Much = wrist });
            };
        }
        while (!chore.IsDone)
        {
            Hurry(begun, 120f, $"shut {chore.State.Shut:0.00}");
            await Grab(chore, PipeChore.Wheel);
            await Until("to have the wheel", () => chore.State.Turner == Me, 1f);
            float shut = chore.State.Shut;
            // Alone he goes on until it blows.
            await Work("the wheel does not turn", () => chore.IsDone || chore.State.IsBlown, () => RoundAndRound(chore), 60f);
            hands.Must(chore.State.Shut >= shut, "the wheel went back");
            hands.Shoot($"pipe wheel {trips}");
            await Release();
            if (chore.IsDone) break;
            trips++;
            if (isTwo) await Until("the friend to hold it shut", () => !chore.State.IsBlown, 20f);
            else
            {
                await Grab(chore, PipeChore.Pipe);
                await Until("to have the pipe", () => chore.State.Holder == Me, 1f);
                await Work("the pressure does not go", () => chore.State.Pressure < 0.08f, () => ToTheLeak(chore), 30f);
                hands.Shoot($"pipe holds {trips}");
                await Release();
            }
        }
        float took = Time.time - begun;
        (friend, also) = (null, null);
        await End(chore, "pipe");
        return $"{took:0} s, blew {chore.State.Blows} times";
    }

    static async Task<string> HoldPipe()
    {
        var chore = Chore<PipeChore>(BathRoom);
        await Enter(BathRoom, "hold");
        Vector3 wheel = In(BathRoom, chore.WheelPart.position);
        friend = new RoomSpot(BathRoom, new Vector3(wheel.x + 0.75f, 0f, wheel.z), 270f);
        await Wait(0.3f);
        float begun = Time.time, untilTell = 0f;
        await Grab(chore, PipeChore.Pipe);
        await Until("to have the pipe", () => chore.State.Holder == Me, 1f);
        also = () =>
        {
            if (!chore.IsOpen || (untilTell -= Time.deltaTime) > 0f) return;
            untilTell = 0.08f;
            if (chore.State.Turner < 0) As(chore, new PipeAsk { What = PipeWish.Turn });
            else As(chore, new PipeAsk { What = PipeWish.Turned, Much = 0.08f * 85f / (360f * 4f) });
        };
        await Work("the friend does not get it shut", () => chore.IsDone, () => ToTheLeak(chore), 90f);
        float took = Time.time - begun;
        await Release();
        return $"{took:0} s, blew {chore.State.Blows} times";
    }

    // ---- 7 and 8: the chair room

    static async Task<string> Shy()
    {
        var chore = Chore<ShyChairChore>(ChairsRoom);
        await Enter(ChairsRoom, "shy");
        await Grab(chore, 0);
        await Until("to be with it", () => chore.State.By == Me, 1f);
        await Work("it is not frightened", () => chore.State.Frights > 0, () => Move(500f * Mathf.Sign(Mathf.Sin(Time.time * 12f)), 0f), 5f);
        hands.Shoot("shy shies");
        await Wait(1.2f);
        float begun = Time.time;
        await Work("it does not get quiet", () => chore.State.Calm >= 1f, () => Move(150f * Mathf.Sign(Mathf.Sin(Time.time * 5f)), 0f), 20f);
        hands.Shoot("shy quiet");
        await Work("the leg does not go in", () => chore.IsDone, () => Move(0f, 90f), 10f);
        float took = Time.time - begun;
        await Release();
        await End(chore, "shy");
        RoomSpot front = NightHands.Inside(ChairsRoom);
        await hands.WalkTo(front, 0.4f);
        await Wait(4f);
        NightHands.LookAt(chore.Chair.position + Vector3.up * 0.5f);
        await Wait(0.4f);
        hands.Shoot("shy follows");
        float far = Vector3.Distance(chore.State.At, NightHands.At.At);
        hands.Must(far < 4f, $"it does not follow: {far:0.0} m away");
        return $"{took:0} s after one fright, at place {chore.State.Where}";
    }

    // Walks with the key down and the mouse for the turns, as with something in the arms.
    static async Task Haul(int room, Vector3 goal, float near, Func<bool> isEnough, float most)
    {
        var way = new List<Vector3>();
        NpcGround ground = House.Now.Ground(room);
        RoomSpot free = NightHands.FreeAt(room, goal);
        int at = 0;
        if (!ground.Route(NightHands.At.At, free.At, way)) throw new NightHands.Trouble($"no way to {goal:0.0}");
        await Work($"still hauling to {goal:0.0}", () => isEnough() || at > way.Count, () =>
        {
            Vector3 to = Flat(House.Now.World(new RoomSpot(room, at < way.Count ? way[at] : goal)) - Mine.transform.position);
            if (to.magnitude < (at >= way.Count ? near : 0.35f)) at++;
            float turn = Mathf.DeltaAngle(Mine.transform.eulerAngles.y, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            Move(Mathf.Clamp(turn * 6f, -170f, 170f), 0f);
            if (Mathf.Abs(turn) < 40f) keys.Add(Do.Forward);
            else keys.Remove(Do.Forward);
        }, most);
        keys.Remove(Do.Forward);
    }

    static async Task<string> Table(bool isTwo)
    {
        var chore = Chore<TableChore>(ChairsRoom);
        await Enter(ChairsRoom, "table");
        if (isTwo)
        {
            // He stands beside the table and looks at what stands there.
            Vector3 table = In(ChairsRoom, chore.Table.position), stand = NightHands.FreeAt(ChairsRoom, table + Vector3.forward * 2.6f).At, way = table - stand;
            friend = new RoomSpot(ChairsRoom, stand, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
        }
        float begun = Time.time;
        int carried = 0;
        while (!chore.IsDone)
        {
            Hurry(begun, 170f, $"{chore.State.Best} at the table, {carried} carried");
            int which = Enumerable.Range(0, TableChore.Count).Where(i => chore.State.Place[i] < 0).OrderBy(i => (chore.Chairs[i].position - Mine.transform.position).magnitude).First();
            await Grab(chore, which);
            await Until("to have it", () => chore.State.By[which] == Me, 1f);
            await Wait(0.3f);
            if (carried == 0) hands.Shoot("table carries");
            int place = Enumerable.Range(0, TableChore.Count).Where(p => !chore.State.Place.Contains(p)).OrderBy(p => (chore.Places[p].position - Mine.transform.position).magnitude).First();
            await Haul(ChairsRoom, In(ChairsRoom, chore.Places[place].position), 0.15f, () => chore.State.Place[which] >= 0, 40f);
            await Release();
            carried++;
        }
        float took = Time.time - begun;
        hands.Must(!isTwo || carried == TableChore.Count, $"a chair walked away while the friend looked: {carried} carried");
        NightHands.LookAt(chore.Table.position + Vector3.up);
        await Wait(1f);
        hands.Shoot("table laid");
        await End(chore, "table");
        return $"{took:0} s, {carried} times carried";
    }

    // ---- 9 and 10: the clock room

    static async Task<string> Wheels()
    {
        const int axles = 2;
        var chore = Chore<WheelsChore>(ClockRoom);
        await Enter(ClockRoom, "wheels");
        float begun = Time.time;
        for (int i = 0; i < axles; i++)
        {
            await hands.Click(HandleOf(chore, i));
            await Until("to have the wheel", () => chore.State.Places[i] == CogPlace.Carried, 1f);
            await Wait(0.5f);
            hands.Shoot($"wheels carries {i}");
            await hands.Click(HandleOf(chore, axles + i));
            await Until("it to sit on its axle", () => chore.State.Places[i] == CogPlace.Loose, 2f);
            await Grab(chore, axles + i);
            await Until("to turn it", () => chore.State.Holders[i] == Me, 1f);
            if (i == 0)
            {
                await Work("it does not rattle", () => chore.State.HasLured, () => Move(400f, 0f), 4f);
                hands.Shoot("wheels turned");
            }
            await Work("it does not click", () => chore.State.Places[i] == CogPlace.Meshed, () => Move(Mathf.Clamp(Mathf.DeltaAngle(0f, Late(new Vector2(Of<float[]>(chore, "off")[i], 0f)).x) * 1.2f, -60f, 60f), 0f), 15f);
            await Release();
        }
        float took = Time.time - begun;
        await Wait(13f);
        hands.Shoot("wheels thirteen");
        await End(chore, "wheels");
        return $"{took:0} s with one rattle";
    }

    static async Task<string> Midnight(bool isTwo)
    {
        var chore = Chore<MidnightChore>(ClockRoom);
        await Enter(ClockRoom, "midnight");
        float begun = Time.time;
        bool isBack = false;
        int trips = 0;
        if (isTwo)
        {
            friend = new RoomSpot(ClockRoom, new Vector3(0f, 0f, 0.8f), 180f);
            also = () =>
            {
                if (chore.IsOpen && chore.State.Holder < 0) As(chore, new MidnightAsk { What = MidnightChore.Act.Catch, Much = chore.Pendulum.Angle });
            };
            await Until("the pendulum to be still", () => Mathf.Abs(chore.Pendulum.Speed) < 5f && chore.State.Holder == Friend, 6f);
            await Wait(2f);
        }
        while (!chore.IsDone)
        {
            Hurry(begun, 150f, $"turned {chore.State.Turned:0}");
            if (!isTwo)
            {
                trips++;
                await Grab(chore, MidnightChore.Bob);
                await Until("to hang on it", () => chore.State.Holder == Me, 1f);
                await Until("it to hang still", () => chore.State.Rest > 0f, 12f);
                hands.Shoot($"midnight hangs {trips}");
                await Release();
            }
            await Grab(chore, MidnightChore.Hand);
            await Until("to have the hand", () => chore.State.Pusher == Me, 1f);
            keys.Add(Do.Forward);
            bool isShot = false;
            await Work("the hand does not go round", () => chore.IsDone || !isTwo && chore.State.Rest < 1f, () =>
            {
                bool isNow = chore.State.HasGoneBack && Of<float>(chore, "back") > 0f;
                if (!isShot && chore.State.Turned > 90f * trips || isNow && !isBack) hands.Shoot(isNow ? "midnight backward" : $"midnight pushes {trips}");
                (isShot, isBack) = (isShot || chore.State.Turned > 90f * trips, isBack || isNow);
            }, 40f);
            await Release();
        }
        float took = Time.time - begun;
        (friend, also) = (null, null);
        hands.Must(isBack, "it never went backward");
        await End(chore, "midnight");
        return $"{took:0} s, {trips} times to the pendulum, {chore.State.Jams} jams";
    }

    // The other side: he hangs, a friend pushes.
    static async Task<string> Hang()
    {
        var chore = Chore<MidnightChore>(ClockRoom);
        await Enter(ClockRoom, "hang");
        friend = new RoomSpot(ClockRoom, In(ClockRoom, chore.Giant.position) + new Vector3(-0.5f, 0f, 1.15f), 90f);
        await Grab(chore, MidnightChore.Bob);
        await Until("to hang on it", () => chore.State.Holder == Me, 1f);
        float begun = Time.time, turned = 0f;
        await Until("it to hang still", () => Mathf.Abs(chore.Pendulum.Speed) < 5f, 12f);
        also = () =>
        {
            if (!chore.IsOpen) return;
            Vector3 at = In(ClockRoom, chore.Giant.position) + chore.Giant.localRotation * new Vector3(-0.5f, 0f, 1.15f);
            friend = new RoomSpot(ClockRoom, Flat(at), chore.Giant.localEulerAngles.y + 90f);
            if (chore.State.Pusher < 0) As(chore, new MidnightAsk { What = MidnightChore.Act.Grab });
            else As(chore, new MidnightAsk { What = MidnightChore.Act.Turn, Much = turned += 40f * Time.deltaTime });
        };
        await Wait(6f);
        hands.Shoot("hang and a friend pushes");
        await Until("the friend to be done", () => chore.IsDone, 40f);
        await Release();
        return $"{Time.time - begun:0} s";
    }

    // ---- 11 and 12: the gallery

    static async Task<string> Portraits()
    {
        var chore = Chore<PortraitsChore>(GalleryRoom);
        await Enter(GalleryRoom, "portraits");
        float begun = Time.time;
        int count = chore.State.Straight.Count(s => !s);
        for (int n = 0; n < count; n++)
        {
            int which = Enumerable.Range(0, chore.Portraits.Length).Where(i => !chore.State.Straight[i]).OrderBy(i => (chore.Portraits[i].position - Mine.transform.position).magnitude).First();
            await Grab(chore, which);
            await Until("to have it", () => chore.State.Holders[which] == Me, 1f);
            if (n == 0)
            {
                await Work("it does not scrape", () => chore.State.Scrapes > 0, () => Move(300f * Mathf.Sign(Mathf.Sin(Time.time * 8f)), 0f), 4f);
                await Wait(0.8f);
                hands.Shoot("portraits look");
            }
            await Work("it does not hang straight", () => chore.State.Straight[which], () => Move(Mathf.Clamp(Late(new Vector2(Of<float>(chore, "tilt"), 0f)).x * 3f, -45f, 45f), 0f), 15f);
            await Release();
        }
        float took = Time.time - begun;
        await End(chore, "portraits");
        return $"{took:0} s for {count} with one scrape";
    }

    static async Task<string> Paint()
    {
        var chore = Chore<PoseChore>(GalleryRoom);
        await Enter(GalleryRoom, "paint");
        await Grab(chore, PoseChore.Canvas);
        await Until("to paint", () => chore.State.Painter == Me, 1f);
        await Until("somebody to pose", () => chore.State.HasDoll, 4f);
        await Work("it does not splat", () => chore.State.Splats > 0, () => Move(700f * Mathf.Sign(Mathf.Sin(Time.time * 14f)), 0f), 4f);
        float begun = Time.time;
        await Work("it does not get painted", () => chore.State.Painted > 0.5f, () => Move(230f * Mathf.Sign(Mathf.Sin(Time.time * 7f)), 0f), 20f);
        hands.Shoot("paint half");
        await Work("it does not get painted", () => chore.IsDone, () => Move(230f * Mathf.Sign(Mathf.Sin(Time.time * 7f)), 0f), 20f);
        float took = Time.time - begun;
        await Release();
        await End(chore, "paint");
        NightHands.LookAt(chore.Doll.position + Vector3.up * 1.2f);
        await Wait(0.4f);
        hands.Shoot("paint and nobody poses");
        return $"{took:0} s after one splat";
    }

    static async Task<string> Pose()
    {
        var chore = Chore<PoseChore>(GalleryRoom);
        await Enter(GalleryRoom, "pose");
        Vector3 at = In(GalleryRoom, chore.PaintAt.position), way = In(GalleryRoom, chore.Picture.position) - at;
        friend = new RoomSpot(GalleryRoom, at, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
        await Grab(chore, PoseChore.Frame);
        await Until("to stand in the frame", () => chore.State.Model == Me, 1f);
        float begun = Time.time, painted = 0f;
        also = () =>
        {
            if (!chore.IsOpen) return;
            if (chore.State.Painter < 0) As(chore, new PoseAsk { What = PoseWish.Paint });
            else if (chore.State.Fits[0] && chore.State.Fits[1]) As(chore, new PoseAsk { What = PoseWish.Work, To = painted = Mathf.Max(painted, chore.State.Painted) + 0.13f * Time.deltaTime });
        };
        bool isShot = false;
        await Work("the painting does not get done", () => chore.IsDone, () =>
        {
            int arm = chore.State.Fits[0] ? 1 : 0;
            bool isRight = chore.State.Fits[0] && chore.State.Fits[1];
            Move(0f, isRight ? 0f : Mathf.Clamp(Late(new Vector2(chore.State.Goals[arm] - Of<float>(chore, "arm"), 0f)).x * 2f, -110f, 110f));
            if (!isRight || isShot) return;
            isShot = true;
            hands.Shoot("pose stands");
        }, 60f);
        float took = Time.time - begun;
        await Release();
        (friend, also) = (null, null);
        await End(chore, "pose");
        return $"{took:0} s";
    }

    // ---- What can go wrong

    static async Task<string> Cases()
    {
        // Let go, go on, and caught with the hair in his hands.
        var drain = Chore<DrainChore>(BathRoom);
        await Enter(BathRoom, "cases");
        await Grab(drain, 0);
        await Until("to have the hair", () => drain.State.By == Me, 1f);
        await PullHair(drain, () => drain.State.Out > 0.3f, 85f);
        await Release();
        float kept = drain.State.Out;
        await Wait(1f);
        hands.Must(drain.State.By < 0 && Mathf.Abs(drain.State.Out - kept) < 0.01f, "the hair went back");
        await Grab(drain, 0);
        await Until("to have it again", () => drain.State.By == Me, 1f);
        Night.Now.Tie(Me);
        await Until("to lose it when caught", () => drain.State.By < 0, 2f);
        await Release();
        // Half done and dealt again, as for whoever starts from the save.
        foreach (ChoreDeal deal in Chores.Now.State.Tonight) deal.Done = 0.5f;
        var chain = Chore<ChainChore>(Hall);
        var beam = Chore<BeamChore>(Hall);
        var sort = Chore<SortChore>(LibraryRoom);
        var search = Chore<SearchChore>(LibraryRoom);
        var pipe = Chore<PipeChore>(BathRoom);
        var shy = Chore<ShyChairChore>(ChairsRoom);
        var table = Chore<TableChore>(ChairsRoom);
        var wheels = Chore<WheelsChore>(ClockRoom);
        var midnight = Chore<MidnightChore>(ClockRoom);
        var portraits = Chore<PortraitsChore>(GalleryRoom);
        var pose = Chore<PoseChore>(GalleryRoom);
        foreach (ChoreState state in new ChoreState[] { chain.State, beam.State, sort.State, search.State, drain.State, pipe.State, shy.State, table.State, wheels.State, midnight.State, portraits.State, pose.State }) state.Night = -1;
        await Wait(0.4f);
        hands.Must(chain.State.Freed == 2, $"{chain.State.Freed} loops out");
        hands.Must(sort.State.In.Count(i => i) == 2, "not two books in the case");
        hands.Must(Mathf.Abs(drain.State.Out - 0.5f) < 0.01f && Mathf.Abs(pipe.State.Shut - 0.5f) < 0.01f, "the bath house is not half done");
        hands.Must(shy.State.Calm >= 1f && shy.State.Leg == 0f, "the chair is not quiet");
        hands.Must(table.State.Place.Count(p => p >= 0) == 2, "not two chairs at the table");
        hands.Must(wheels.State.Places.Count(p => p == CogPlace.Meshed) == 1, "not one wheel in the clock");
        hands.Must(Mathf.Abs(midnight.State.Turned - MidnightChore.Whole / 2f) < 1f, "the hand is not half way");
        hands.Must(Mathf.Abs(pose.State.Painted - 0.5f) < 0.01f, "the canvas is not half painted");
        // Gone in the middle of the night, because somebody left: nothing can be done and nothing says so.
        IHandled[] all = { chain, beam, sort, search, drain, pipe, shy, table, wheels, midnight, portraits, pose };
        ChoreDealer.Tonight(24);
        await Wait(0.4f);
        foreach (IHandled one in all) hands.Must(one.PromptOf(0) == "" && !one.IsHeldAt(0) && ((IShowsMove)one).MoveOf(0) == HandMove.None, $"{one.GetType().Name} says \"{one.PromptOf(0)}\" on another night");
        // The front door is open: nothing hangs before it.
        GreatDoor.Now.State.IsOpen = true;
        await Wait(0.3f);
        hands.Must(!chain.All.activeSelf && !beam.All.activeSelf, "it still hangs before an open door");
        GreatDoor.Now.State.IsOpen = false;
        await Wait(0.3f);
        hands.Must(chain.All.activeSelf && beam.All.activeSelf, "it does not come back");
        return "";
    }

    static Vector3 Flat(Vector3 at) => new Vector3(at.x, 0f, at.z);

    // ---- Pictures

    static void View(string name, Vector3 from, Vector3 to, float fov = 45f)
    {
        var camera = new GameObject("Shot") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<Camera>();
        (camera.fieldOfView, camera.nearClipPlane, camera.clearFlags, camera.backgroundColor) = (fov, 0.02f, CameraClearFlags.SolidColor, Color.black);
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
        var target = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
        camera.targetTexture = target;
        camera.Render();
        camera.Render();
        RenderTexture.active = target;
        var image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        File.WriteAllBytes($"Temp/Shots/{name}.png", image.EncodeToPNG());
        RenderTexture.active = null;
        Object.DestroyImmediate(camera.gameObject);
        Object.DestroyImmediate(image);
        target.Release();
        Object.DestroyImmediate(target);
    }

    // Outside of the game: every model on its own, from four sides. Temp/Shots/model_*.png
    public static string Sheet(string part)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
        RenderSettings.ambientLight = new Color(0.16f, 0.17f, 0.2f);
        foreach ((Vector3 way, Color shine, float much) in new[] { (new Vector3(-1f, -1.2f, -1.4f), new Color(1f, 0.85f, 0.65f), 1.5f), (new Vector3(1f, -0.4f, 0.6f), new Color(0.5f, 0.6f, 1f), 0.5f) })
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            (sun.type, sun.color, sun.intensity, sun.transform.rotation) = (LightType.Directional, shine, much, Quaternion.LookRotation(way));
        }
        string said = "";
        foreach (string path in Directory.GetFiles("Assets", "Chore *.prefab", SearchOption.AllDirectories).Where(p => Path.GetFileNameWithoutExtension(p).Contains(part)))
        {
            var thing = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            Bounds all = thing.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
            int i = 0;
            foreach (Vector3 from in new[] { new Vector3(0f, 0.25f, 1f), new Vector3(0.8f, 0.5f, 0.7f), new Vector3(-0.8f, 0.9f, 0.6f), new Vector3(-0.5f, 0.4f, -1f) }) View($"model_{thing.name.Replace(' ', '_')}_{i++}", all.center + from.normalized * (all.extents.magnitude * 2.7f), all.center, 40f);
            said += $"{thing.name} {all.size:0.00}\n";
            Object.DestroyImmediate(thing);
        }
        return said;
    }
}
