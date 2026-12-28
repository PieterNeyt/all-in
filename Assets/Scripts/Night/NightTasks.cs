#if ALLIN_TOUR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

// Only in the test build: the run of AgentScripts/night-tasks.sh. The tasks with two players, and what can go wrong between their two computers.
// What the mouse does is told to the host in the same letters as the game sends; the rest is the game itself.
public static partial class NightTour
{
    const float LongestTasks = 1150f, Soon = 3f;
    const BindingFlags Any = Hidden | BindingFlags.Public;

    // Whoever does the task in this case: most cases come twice, once with the host and once with the guest.
    static int lead;
    static string outcome;
    static readonly Dictionary<Type, MonoBehaviour> works = new Dictionary<Type, MonoBehaviour>();

    static bool IsLead => me == lead;
    static int Friend => lead == Host ? Guest : Host;

    static DollChore Doll => Of<DollChore>();
    static ToothPull Tooth => Of<ToothPull>();
    static CatchMeat Meat => Of<CatchMeat>();
    static SmellChore Smell => Of<SmellChore>();
    static TableChore Chairs => Of<TableChore>();
    static PoseChore Painter => Of<PoseChore>();
    static RollBarrel Barrel => Of<RollBarrel>();
    static WellWater Well => Of<WellWater>();
    static BailCell Bail => Of<BailCell>();
    static LayTable Plates => Of<LayTable>();
    static SortChore Books => Of<SortChore>();
    static WheelsChore Wheels => Of<WheelsChore>();
    static SoupKettle Soup => Of<SoupKettle>();
    static LyingCoffin Coffin => Of<LyingCoffin>();
    static BrewTaps Taps => Of<BrewTaps>();
    static CrownChore Crown => Of<CrownChore>();
    static DuetChore Duet => Of<DuetChore>();
    static BeamChore Beam => Of<BeamChore>();

    // -tasks host|guest folder
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void BeginTasks() => Run("-tasks", LongestTasks, PlayTasks);

    static async Task PlayTasks()
    {
        await Both("on the network, the driver and the tourist", ConnectTwo, () => Session.IsTogether && NetPlayer.Everybody.Count == 2);
        await Both("in the bedroom", Arrive, () => NightHands.IsPlaying && Crew.Now.Playing.Count == 2);
        await Both("out, and every room open", OpenAll, () => Now.Phase == NightPhase.Out);
        await Pricks();
        await Each(Friendless);
        await Each(ToothAlone);
        await Each(() => LetsGo("3 tooth, whoever pulls walks away", Tooth, ToothPull.Mouth, () => Tooth.State.IsCorked));
        await Each(() => LetsGo("3 meat, whoever catches walks away", Meat, CatchMeat.Lid, () => Meat.State.IsPropped));
        await FarAway();
        await LastBits();
        await InHands();
        await Cards(2);
        await Cards(1);
        await Each(Saws);
        await Each(LateStroke);
        await Each(WellDone);
        await ComesLater();
        await hands.Step("goodbye", async () =>
        {
            if (IsHost) await hands.Until("the guest to leave", () => NetPlayer.Everybody.Count == 1, 40f);
            return "";
        });
    }

    // ---- What every case has

    static async Task Each(Func<Task> what)
    {
        foreach (int body in new[] { Host, Guest })
        {
            lead = body;
            await what();
        }
    }

    // Every part begins when both are done with the one before, also when it went wrong. Seen is compared at the end: words with a space between.
    static async Task OneCase(string name, MonoBehaviour[] tonight, float done, Func<string> seen, params Func<Task>[] parts)
    {
        name += lead == Host ? " (host)" : " (guest)";
        bool isRight = await hands.Step(name, async () =>
        {
            foreach (Func<Task> part in new Func<Task>[] { Clear, () => Deal(tonight, done) }.Concat(parts))
            {
                try { await part(); }
                catch (Exception e) when (!(e is TimeoutException)) { hands.Must(false, e is NightHands.Trouble ? e.Message : $"{e.GetType().Name} {e.InnerException?.Message ?? e.Message}"); }
                await Swap("");
            }
            string mine = "", theirs = "";
            for (int i = 0; i < 3; i++)
            {
                await hands.Wait(0.4f);
                mine = seen();
                theirs = await Swap(mine);
                if (IsNearly(mine, theirs)) return mine;
            }
            hands.Must(false, $"not the same, the {OtherRole} sees \"{theirs}\" and here is");
            return $"\"{mine}\"";
        });
        // Of both sides, also when only one of them saw it go wrong.
        if (await Swap(isRight ? "right" : "wrong") == "right" && isRight) return;
        hands.Shoot("wrong " + name.Replace(",", ""));
        await hands.Wait(0.2f);
    }

    static async Task Clear()
    {
        if (IsHost)
        {
            foreach (int body in new[] { Host, Guest })
            {
                Now.Lives[body] = NightRules.Lives;
                if (Night.Now.IsTied(body)) Night.Now.Untie(body);
                if (!Night.Now.IsDead(body)) continue;
                if (BodyOf(body) is BagThing lies) Bags.Now.Remove(lies);
                Night.Now.Revive(body);
            }
            Chores.Now.State.Tonight.Clear();
            Call(Chores.Now, "Changed");
        }
        await hands.Until("the tasks to be gone", () => Chores.Now.State.Tonight.Count == 0, Soon);
        await hands.Until("both to be on their feet", () => Night.Now.IsLoose(Host) && Night.Now.IsLoose(Guest) && !Crew.Now.IsGone(other) && IsFree(), 12f);
        await hands.Wait(0.3f);
    }

    static bool IsFree() => NightHands.Mine.HasControl && !NightHands.Mine.IsTied && NightHands.Mine.Seated == 0f;

    static async Task Deal(MonoBehaviour[] tonight, float done)
    {
        if (IsHost)
        {
            // For one: when somebody leaves they are not dealt again.
            Chores.Now.State.Players = 1;
            Chores.Now.State.Tonight.AddRange(tonight.Select(ChoreOf).Select(c => new ChoreDeal { Task = c.Task, Room = c.Room, IsTogether = c.IsTogether, Gift = ChoreGift.Coins, Done = done }));
            Call(Chores.Now, "Changed");
            Now.Left = Mathf.Max(Now.Left, 400f);
            TellNight();
        }
        await hands.Until("the tasks of this case", () => tonight.All(w => Read<ChoreState>(w, "State").IsOn && Chores.Now.IsTonight(ChoreOf(w).Task)), Soon);
    }

    // No coins, but it sends the guest everything of the night.
    static void TellNight() => Night.Now.Earn(0);

    static T Of<T>() where T : MonoBehaviour
    {
        // Another one after the scene was loaded again.
        if (!works.TryGetValue(typeof(T), out MonoBehaviour one) || one == null) works[typeof(T)] = one = UnityEngine.Object.FindObjectsByType<T>(FindObjectsInactive.Include).First();
        return (T)one;
    }

    static T Read<T>(object from, string name)
    {
        Type type = from.GetType();
        if (type.GetField(name, Any) is FieldInfo field) return (T)field.GetValue(from);
        return (T)(type.GetProperty(name, Any) ?? throw new Exception($"{type} has no {name} any more: change NightTasks.")).GetValue(from);
    }

    static object Call(object on, string name, params object[] with) => (on.GetType().GetMethod(name, Any) ?? throw new Exception($"{on.GetType()} has no {name} any more: change NightTasks.")).Invoke(on, with);

    // The letter that the game itself sends.
    static void Tell(MonoBehaviour work, object ask) => Call(work, "Ask", ask);
    static void Wish(MonoBehaviour work, HeldWish what, int which, float to = 0f) => Tell(work, new HeldAsk { What = what, Which = which, To = to });

    static Chore ChoreOf(MonoBehaviour work) => Read<Chore>(work, "Chore");
    static int RoomOf(MonoBehaviour work) => ChoreOf(work).Room;
    static bool IsDone(MonoBehaviour work) => Chores.Now.IsDone(ChoreOf(work).Task);
    static float DoneOf(MonoBehaviour work) => Chores.Now.Progress(ChoreOf(work).Task);
    static int HolderOf(MonoBehaviour work, int handle) => (int)Call(work, "Holder", handle);
    static Vector3 StandOf(MonoBehaviour work, int handle) => (Vector3)Call(work, "Stand", handle);
    static Vector3 In(MonoBehaviour work, Transform thing) => House.Now.Rooms[RoomOf(work)].transform.InverseTransformPoint(thing.position);
    static string N(float value) => value.ToString("0.00", CultureInfo.InvariantCulture);
    static string DoneWords(MonoBehaviour work) => $"done {IsDone(work)} {N(DoneOf(work))}";

    static string PlaceOf(int body)
    {
        RoomSpot at = Crew.Now.At(body);
        return $"in {at.Room} at {N(at.At.x)} {N(at.At.y)} {N(at.At.z)}";
    }

    // The host has to know where he is before he judges.
    static async Task GoTo(MonoBehaviour work, Vector3 place)
    {
        House.Now.Bring(NightHands.FreeAt(RoomOf(work), place));
        await hands.Wait(0.35f);
    }

    static Task Until(string what, Func<bool> isSo, float seconds = Soon) => hands.Until(what, isSo, seconds);

    static async Task<bool> Comes(Func<bool> isSo, float seconds)
    {
        for (float t = NightHands.Clock + seconds; !isSo(); await hands.Frame()) if (NightHands.Clock > t) return false;
        return true;
    }

    static async Task Dies(int body)
    {
        if (IsHost) Night.Now.Die(body, Crew.Now.At(body));
        await Until($"{(Speaker)body} to be dead", () => Night.Now.IsDead(body));
    }

    static async Task<string> OpenAll()
    {
        GiveKey();
        await hands.Until("the key", () => Now.HasKey, 5f);
        SetDoor(true);
        await hands.Until("the clock to run", () => Now.Phase == NightPhase.Out, 25f);
        for (int room = 0; IsHost && room < House.Now.Rooms.Length; room++)
            if (House.Now.Rooms[room] != null && !Night.Now.IsOpened(room)) Night.Now.Unlock(room);
        await hands.Wait(1f);
        return $"night {Now.Number}";
    }

    // ---- 1 and 2: the doll

    static async Task Pricks()
    {
        await Each(() => Prick("stands still", () => InHall(1f)));
        await Each(() => Prick("walks along a wall", () => Find(IsAlongWall), WalkOn));
        await Each(() => Prick("on the stairs", () => Find(IsOnStairs)));
        await Each(() => Prick("at an edge", () => Find(IsAtEdge)));
        await Each(() => Prick("does a task", () => NightHands.FreeAt(RoomOf(Soup), StandOf(Soup, 0)), TakeSoup, true));
    }

    // With the key: the prick only pushes whoever walks himself.
    static async Task WalkOn()
    {
        try
        {
            await hands.Down(Do.Forward);
            await hands.Wait(1.2f);
        }
        finally { await hands.Up(); }
    }

    static Task TakeSoup()
    {
        Soup.Use(0);
        return hands.Wait(1f);
    }

    static async Task Prick(string where, Func<RoomSpot> spot, Func<Task> does = null, bool isBusy = false)
    {
        await OneCase($"1 prick, the friend {where}", isBusy ? new MonoBehaviour[] { Doll, Soup } : new MonoBehaviour[] { Doll }, 0f,
            () => $"pricks {Doll.State.Pricks} of {Doll.State.Whose} {PlaceOf(Friend)}{(isBusy ? $" soup {Soup.Holder(0)}" : "")}",
            async () =>
            {
                if (IsLead) await GoTo(Doll, StandOf(Doll, 0));
                else House.Now.Bring(spot());
                await hands.Wait(0.6f);
            },
            async () =>
            {
                if (IsLead) Wish(Doll, HeldWish.Grab, 0);
                await Until("the needle in his hand", () => Doll.Holder(0) == lead && Doll.State.Whose == Friend);
            },
            async () =>
            {
                Vector3 from = NightHands.At.At;
                Task busy = !IsLead && does != null ? does() : Task.CompletedTask;
                if (IsLead)
                {
                    await hands.Wait(0.7f);
                    Wish(Doll, HeldWish.Move, 0);
                }
                await Until("the prick", () => Doll.State.Pricks == 1);
                await busy;
                await hands.Wait(1f);
                if (IsLead) return;
                Vector3 off = NightHands.At.At - from;
                float aside = new Vector2(off.x, off.z).magnitude;
                hands.Must(Mathf.Abs(off.y) < 0.5f, $"he went {off.y:0.00} m up or down");
                if (where == "stands still") hands.Must(aside > 0.1f && aside < 1.2f, $"he was pushed {aside:0.00} m");
                if (isBusy) hands.Must(Soup.Holder(0) == me, "he lost what he had hold of");
            });
    }

    // The first place in the castle where this is so.
    static RoomSpot Find(Func<int, Vector3, float, bool> isIt)
    {
        for (int room = 0; room < House.Now.Rooms.Length; room++)
        {
            if (House.Now.Rooms[room] == null || room == NightHands.Home) continue;
            Bounds all = House.Now.Rooms[room].Bounds;
            for (float x = all.min.x + 1f; x < all.max.x - 1f; x += 0.5f)
                for (float z = all.min.z + 1f; z < all.max.z - 1f; z += 0.5f)
                    for (float turn = 0f; turn < 360f; turn += 90f)
                        if (FloorAt(room, new Vector3(x, 0f, z)) is Vector3 floor && isIt(room, floor, turn)) return new RoomSpot(room, floor, turn);
        }
        throw new NightHands.Trouble("NOT TRIED: there is no such place in the castle");
    }

    static Vector3? FloorAt(int room, Vector3 place) => House.Now.Ground(room).Stands(place, 0.35f, out Vector3 floor) ? floor : (Vector3?)null;
    static Vector3 Way(float turn) => Quaternion.Euler(0f, turn, 0f) * Vector3.forward;

    static bool IsAlongWall(int room, Vector3 at, float turn)
    {
        for (float far = 0f; far <= 4f; far += 0.5f)
            if (!(FloorAt(room, at + Way(turn) * far) is Vector3 on) || Mathf.Abs(on.y - at.y) > 0.1f || FloorAt(room, on + Way(turn + 90f) * 0.4f) != null) return false;
        return true;
    }

    static bool IsOnStairs(int room, Vector3 at, float turn) =>
        FloorAt(room, at + Way(turn) * 0.5f) is Vector3 up && FloorAt(room, at - Way(turn) * 0.5f) is Vector3 down && up.y - at.y > 0.12f && at.y - down.y > 0.12f;

    static bool IsAtEdge(int room, Vector3 at, float turn) => FloorAt(room, at + Way(turn + 90f) * 0.8f) is Vector3 beside && at.y - beside.y > 0.5f;

    static Task Friendless() => OneCase("2 doll, the friend dies", new MonoBehaviour[] { Doll }, 0f, () => $"looks like {Doll.State.Whose} sewn {N(Doll.State.Much)} held by {Doll.Holder(0)}",
        async () =>
        {
            if (IsLead) await GoTo(Doll, StandOf(Doll, 0));
            else House.Now.Bring(InHall(1f));
        },
        async () =>
        {
            if (IsLead) Wish(Doll, HeldWish.Grab, 0);
            await Until("the needle in his hand", () => Doll.Holder(0) == lead && Doll.State.Whose == Friend);
        },
        async () =>
        {
            for (int i = 0; IsLead && i < 3; i++) Wish(Doll, HeldWish.Step, 0);
            await Until("three stitches", () => Doll.State.Much > 0.29f);
        },
        () => Dies(Friend),
        async () =>
        {
            await Until("another doll", () => Doll.State.Whose == lead);
            hands.Must(Doll.Holder(0) == lead, "whoever sews lost the needle");
            if (IsLead) Wish(Doll, HeldWish.Step, 0);
            await Until("a stitch after it", () => Doll.State.Much > 0.39f);
        });

    // ---- 3: one holds and the other is gone

    static string ToothWords() => $"pulled {N(Tooth.State.Much)} open {N(Tooth.State.Open)} corked {Tooth.State.IsCorked} bites {Tooth.State.Bites} mouth {Tooth.Holder(0)} pliers {Tooth.Holder(1)} {DoneWords(Tooth)}";

    static Task ToothAlone() => OneCase("3 tooth, whoever holds the mouth dies", new MonoBehaviour[] { Tooth }, 0f, ToothWords,
        () => GoTo(Tooth, StandOf(Tooth, IsLead ? ToothPull.Pliers : ToothPull.Mouth)),
        async () =>
        {
            Wish(Tooth, HeldWish.Grab, IsLead ? ToothPull.Pliers : ToothPull.Mouth);
            await Until("both to have hold", () => Tooth.Holder(ToothPull.Pliers) == lead && Tooth.Holder(ToothPull.Mouth) == Friend);
        },
        async () =>
        {
            if (!IsLead) Wish(Tooth, HeldWish.Move, ToothPull.Mouth, 1f);
            await Until("the mouth to open", () => Tooth.State.Open > 0.9f);
        },
        async () =>
        {
            if (IsLead) Wish(Tooth, HeldWish.Step, ToothPull.Pliers);
            await Until("a stroke", () => Tooth.State.Much > 0.09f);
        },
        () => Dies(Friend),
        () => Until("the mouth to fall shut", () => Tooth.Holder(ToothPull.Mouth) < 0 && Tooth.State.Open == 0f && Tooth.State.Bites == 1),
        async () =>
        {
            if (IsLead)
            {
                Wish(Tooth, HeldWish.Drop, ToothPull.Pliers);
                await Cork();
                for (int i = 0; i < 8 && Tooth.State.Much < 0.799f; i++)
                {
                    float before = Tooth.State.Much;
                    Wish(Tooth, HeldWish.Step, ToothPull.Pliers);
                    await Until("a stroke", () => Tooth.State.Much > before);
                }
                Wish(Tooth, HeldWish.Step, ToothPull.Pliers, 1f);
            }
            await Until("the tooth to be out", () => IsDone(Tooth));
        });

    // Alone: the cork in the mouth, and then the pliers.
    static async Task Cork()
    {
        await GoTo(Tooth, StandOf(Tooth, ToothPull.Mouth));
        Wish(Tooth, HeldWish.Step, ToothPull.Mouth);
        await Until("the cork in the mouth", () => Tooth.State.IsCorked);
        await GoTo(Tooth, StandOf(Tooth, ToothPull.Pliers));
        Wish(Tooth, HeldWish.Grab, ToothPull.Pliers);
        await Until("the pliers", () => Tooth.Holder(ToothPull.Pliers) == me);
    }

    // With the handle itself, as the click of a player does it: lead has hold of it when the other one walks off.
    static Task LetsGo(string name, MonoBehaviour work, int handle, Func<bool> isPropped)
    {
        var handled = (IHandled)work;
        return OneCase(name, new[] { work }, 0f, () => $"held by {HolderOf(work, handle)} stays open {isPropped()}",
            () => GoTo(work, StandOf(work, handle) + (IsLead ? Vector3.zero : Vector3.right * 0.8f)),
            () => Until("both to be there", () => Chores.Now.NeedsTwo(ChoreOf(work).Task)),
            async () =>
            {
                if (IsLead) handled.Use(handle);
                await Until("his hold", () => HolderOf(work, handle) == lead);
                // After a second a hold that the host did not hear of falls off by itself.
                await hands.Wait(1.2f);
                hands.Must(HolderOf(work, handle) == lead, "he lost his hold");
            },
            async () =>
            {
                if (!IsLead) House.Now.Bring(InHall(1f));
                await Until("him to be alone there", () => !Chores.Now.NeedsTwo(ChoreOf(work).Task));
            },
            async () =>
            {
                if (IsLead)
                {
                    hands.Must(handled.IsHeldAt(handle), "he cannot let go any more");
                    handled.LetGo(handle);
                }
                await Until("the handle to be free", () => HolderOf(work, handle) < 0);
            },
            async () =>
            {
                if (IsLead) handled.Use(handle);
                await Until("it to stay open without hands", isPropped);
            });
    }

    // ---- 4: the other one is far away, so that the room does not stand on his computer

    static async Task FarAway()
    {
        await Each(() => Far("chairs", Chairs, AloneAtTable, () => $"chairs {Chairs.State.Best} {DoneWords(Chairs)}"));
        await Each(() => Far("painter", Painter, AloneAtPainting, () => $"doll {Painter.State.HasDoll} painted {N(Painter.State.Painted)} {DoneWords(Painter)}"));
        await Each(() => Far("meat", Meat, AloneWithMeat, () => $"in the pot {Meat.State.In} {DoneWords(Meat)}"));
        await Each(() => Far("barrel, and 9 it stays there", Barrel, AloneWithBarrel, () => $"at {N(Barrel.State.At.x)} {N(Barrel.State.At.z)} {DoneWords(Barrel)}"));
    }

    static Task Far(string name, MonoBehaviour work, Func<Task> alone, Func<string> seen) => OneCase($"4 {name}, the other one far away", new[] { work }, 0f, seen,
        async () =>
        {
            if (!IsLead) House.Now.Bring(NightHands.Inside(NightHands.Home));
            await hands.Wait(0.4f);
        },
        () => IsLead ? alone() : Task.CompletedTask,
        () => Until("the task to be done", () => IsDone(work)));

    static async Task AloneAtTable()
    {
        int room = RoomOf(Chairs);
        for (float t = NightHands.Clock + 30f; !IsDone(Chairs);)
        {
            if (NightHands.Clock > t) throw new NightHands.Trouble($"after 30 s only {Chairs.State.Best} chairs were at the table");
            int chair = Array.FindIndex(Chairs.State.Place, p => p < 0), place = Enumerable.Range(0, TableChore.Count).FirstOrDefault(p => Array.IndexOf(Chairs.State.Place, p) < 0);
            // All four, and the last one still on its way to the board.
            if (chair < 0)
            {
                await hands.Frame();
                continue;
            }
            await GoTo(Chairs, Chairs.State.At[chair]);
            Tell(Chairs, new TableAsk { Which = chair });
            if (!await Comes(() => Chairs.State.By[chair] == me, 1f)) continue;
            House.Now.Bring(Facing(room, In(Chairs, Chairs.Places[place]), 0.74f));
            if (await Comes(() => Chairs.State.Place[chair] >= 0, 1.5f)) continue;
            Tell(Chairs, new TableAsk { Which = chair, IsLeaving = true });
            await hands.Wait(0.2f);
        }
    }

    // On free floor, this far from it and with his nose to it.
    static RoomSpot Facing(int room, Vector3 place, float far)
    {
        for (float turn = 0f; turn < 360f; turn += 22.5f)
            if (FloorAt(room, place - Way(turn) * far) is Vector3 floor) return new RoomSpot(room, floor, turn);
        throw new NightHands.Trouble($"no floor {far:0.00} m from {place:0.0}");
    }

    static async Task AloneAtPainting()
    {
        await GoTo(Painter, In(Painter, Painter.PaintAt));
        Tell(Painter, new PoseAsk { What = PoseWish.Paint });
        await Until("the brush", () => Painter.State.Painter == me);
        await Until("the doll in the frame", () => Painter.State.HasDoll, 6f);
        for (int i = 0; i < PoseChore.Columns; i++)
        {
            float before = Painter.State.Painted;
            Tell(Painter, new PoseAsk { What = PoseWish.Work, To = 1f });
            await Until("a column", () => Painter.State.Painted > before + 0.3f);
        }
    }

    static async Task AloneWithMeat()
    {
        await GoTo(Meat, StandOf(Meat, CatchMeat.Lid));
        Wish(Meat, HeldWish.Step, CatchMeat.Lid);
        await Until("the stick under the lid", () => Meat.State.IsPropped);
        for (int i = 0; i < CatchMeat.Pieces; i++)
        {
            await CatchPiece(i);
            await GoTo(Meat, In(Meat, Meat.Mouth));
            Wish(Meat, HeldWish.Step, CatchMeat.Pot);
            await Until($"piece {i} in the pot", () => (Meat.State.In >> i & 1) != 0);
        }
    }

    // It runs away from him, so more than once.
    static async Task CatchPiece(int i)
    {
        for (int tries = 0; Meat.State.By[i] != me; tries++)
        {
            if (tries > 15) throw new NightHands.Trouble($"piece {i} is not to be caught");
            House.Now.Bring(NightHands.FreeAt(RoomOf(Meat), Meat.State.At[i]));
            await hands.Wait(0.15f);
            Wish(Meat, HeldWish.Step, i + 1);
            await Comes(() => Meat.State.By[i] == me, 0.4f);
        }
    }

    static async Task AloneWithBarrel()
    {
        await GoTo(Barrel, StandOf(Barrel, 0));
        Wish(Barrel, HeldWish.Grab, 0);
        await Until("the barrel", () => Barrel.Holder(0) == me);
        Vector3 goal = In(Barrel, Barrel.Cradle), at = Barrel.State.At;
        goal.y = 0f;
        foreach (Vector3 corner in new[] { new Vector3(4.5f, 0f, 2.6f), new Vector3(goal.x, 0f, -1f), goal })
            while ((corner - at).magnitude > 0.01f && Barrel.State.Much < 1f)
            {
                Vector3 way = (corner - at).normalized;
                at = Vector3.MoveTowards(at, corner, 0.5f);
                Tell(Barrel, new HeldAsk { What = HeldWish.Move, By = new Vector2(at.x, at.z), To = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg });
                House.Now.Bring(NightHands.FreeAt(RoomOf(Barrel), at - way * 0.9f));
                await hands.Wait(0.12f);
            }
        await Until("the barrel in its cradle", () => Barrel.State.Much >= 1f);
        await hands.Wait(1.5f);
        Vector3 off = Barrel.Barrel.position - Barrel.Cradle.position;
        off.y = 0f;
        hands.Must((Barrel.State.At - goal).magnitude < 0.05f && off.magnitude < 0.3f, $"the barrel lies {off.magnitude:0.00} m from its cradle");
        NightHands.LookAt(Barrel.Cradle.position);
        await hands.Wait(0.2f);
        hands.Shoot("barrel in its cradle");
    }

    // ---- 5: the last bit, and gone

    static async Task LastBits()
    {
        await Each(() => LastBit("coffin", Coffin, 0.9f, () => Coffin.State.Blows > 0, LastNail));
        await Each(() => LastBit("crown", Crown, 5f / 6f, () => Crown.State.Shine.All(s => s >= 1f), LastShine));
        await Each(() => LastBit("taps", Taps, 0.9f, null, LastBottle));
        await Each(() => LastBit("trumpets", Duet, 2f / 3f, null, LastTune));
    }

    static async Task LastNail()
    {
        await GoTo(Coffin, Read<Vector3>(Coffin, "NailerAt"));
        Tell(Coffin, new CoffinAsk { What = LyingCoffin.Act.Hammer });
        await Until("the hammer", () => Coffin.State.Nailer == me);
        Tell(Coffin, new CoffinAsk { What = LyingCoffin.Act.Good });
        Chores.Now.Work(ChoreOf(Coffin).Task, Chores.Long * 0.11f);
    }

    static async Task LastShine()
    {
        await GoTo(Crown, Read<Vector3>(Crown, "StandAt"));
        Tell(Crown, new CrownAsk { What = CrownChore.Act.Take });
        await Until("the cloth", () => Crown.State.Holder == me);
        Tell(Crown, new CrownAsk { What = CrownChore.Act.Shine, Which = Mathf.Max(0, Array.FindIndex(Crown.State.Shine, s => s < 1f)) });
        Chores.Now.Work(ChoreOf(Crown).Task, Chores.Long / CrownChore.Pieces);
    }

    static async Task LastBottle()
    {
        int tap = Taps.RightTap;
        await GoTo(Taps, (Vector3)Call(Taps, "StandAt", tap));
        Tell(Taps, new TapsAsk { What = BrewTaps.Act.Take, Tap = tap });
        await Until("the tap", () => Taps.State.User == me);
        Chores.Now.Work(ChoreOf(Taps).Task, Chores.Long * 0.11f);
    }

    // With the key, because the game itself ends the note when it is up.
    static async Task LastTune()
    {
        await GoTo(Duet, (Vector3)Call(Duet, "StandAt", 0));
        await Until("the call to end", () => Duet.State.Round < DuetChore.Rounds && !Duet.State.IsCalling && Duet.State.Tune.Length > 0, 12f);
        int[] tune = Duet.State.Tune;
        for (int step = 0; step < tune.Length; step++)
        {
            int side = tune[step] / 2;
            await GoTo(Duet, (Vector3)Call(Duet, "StandAt", side));
            NightHands.LookAt(Duet.Trumpets[side].position);
            try
            {
                await hands.Down(Do.Use);
                Tell(Duet, new DuetAsk { What = DuetChore.Act.Blow, Side = side });
                await Until("the trumpet at his mouth", () => Duet.State.Blowers[side] == me);
                await hands.Wait(tune[step] % 2 == 1 ? 0.9f : 0.1f);
            }
            finally { await hands.Up(); }
            // Whoever walks off does not wait for the last one.
            if (step < tune.Length - 1) await Until("the note", () => Duet.State.Step == step + 1);
        }
    }

    // HasIt: the host saw the last bit and catches him then. Without it he walks out by himself.
    static Task LastBit(string name, MonoBehaviour work, float done, Func<bool> hasIt, Func<Task> doIt) => OneCase($"5 {name}, {(hasIt != null ? "caught" : "gone")} right after the last bit", new[] { work }, done,
        () => $"the bit was {outcome} {DoneWords(work)}",
        async () =>
        {
            if (!IsLead) House.Now.Bring(InHall(1f));
            Task catches = hasIt != null && IsHost ? CatchWhen(hasIt) : Task.CompletedTask;
            if (IsLead) await doIt();
            if (IsLead && hasIt == null) House.Now.Bring(InHall(-1f));
            await catches;
        },
        async () =>
        {
            // What was not counted the game gives back after three seconds.
            await hands.Wait(4f);
            outcome = IsDone(work) ? "counted" : "lost";
        },
        async () =>
        {
            if (IsDone(work)) return;
            if (IsHost && Night.Now.IsTied(lead)) Night.Now.Untie(lead);
            await Until("him to be loose", () => Night.Now.IsLoose(lead) && IsFree(), 12f);
            if (IsLead) await doIt();
            await Until("it to be done the second time", () => IsDone(work), 25f);
        });

    static async Task CatchWhen(Func<bool> hasIt)
    {
        await Until("the last bit", hasIt, 8f);
        // The room of the crown need not be in the castle tonight, and from there the game finds no hook.
        Night.Now.TieAt(lead, Array.FindIndex(NightTied.Now.Hooks, h => NightRing.IsThere(Now.Order, h.Room)));
    }

    // ---- 6: dead with something in his hands

    static async Task InHands()
    {
        await Each(() => InHand("plate", Plates, () => Array.FindIndex(new[] { 0, 1, 2, 3 }, b => (Plates.State.Carries >> b & 1) != 0), () => TakeAt(Plates, Below(StandOf(Plates, 0)), new HeldAsk { What = HeldWish.Step })));
        await Each(() => InHand("bottle", Smell, () => Smell.State.Body, () => TakeBottle(0)));
        await Each(() => InHand("bucket of the well", Well, () => Well.State.Carrier, async () =>
        {
            await Haul();
            Wish(Well, HeldWish.Step, WellWater.Bucket);
        }));
        await Each(() => InHand("bucket of the cell", Bail, () => Bail.State.By, () => TakeAt(Bail, Bail.State.At, new HeldAsk { What = HeldWish.Step, Which = BailCell.Bucket })));
        await Each(() => InHand("meat", Meat, () => Meat.State.By[0], () => CatchPiece(0)));
        await Each(() => InHand("book", Books, () => Books.State.By[0], () => TakeAt(Books, Below(Books.State.At[0]), new SortAsk { What = SortWish.Take })));
        await Each(() => InHand("chair", Chairs, () => Chairs.State.By[0], () => TakeAt(Chairs, Chairs.State.At[0], new TableAsk())));
        await Each(() => InHand("wheel", Wheels, () => Wheels.State.Holders[0], () => TakeAt(Wheels, Wheels.State.At[0], new WheelsAsk { What = WheelsChore.Act.Lift })));
        await Each(() => InHand("soup kettle", Soup, () => Soup.Holder(0), () => TakeAt(Soup, StandOf(Soup, 0), new HeldAsk { What = HeldWish.Grab })));
    }

    // On the floor under what lies on a table.
    static Vector3 Below(Vector3 place) => new Vector3(place.x, 0f, place.z);

    static async Task TakeAt(MonoBehaviour work, Vector3 place, object ask)
    {
        await GoTo(work, place);
        Tell(work, ask);
    }

    static Task InHand(string name, MonoBehaviour work, Func<int> holder, Func<Task> take) => OneCase($"6 {name}, dead with it in his hands", new[] { work }, 0f, () => $"with {holder()} {DoneWords(work)}",
        async () =>
        {
            if (!IsLead) House.Now.Bring(InHall(1f));
            else await take();
            await Until("it in his hands", () => holder() == lead, 8f);
        },
        () => Dies(lead),
        () => Until("it to be free", () => holder() < 0),
        async () =>
        {
            if (!IsLead) await take();
            await Until("it in the hands of the other one", () => holder() == Friend, 8f);
        });

    static async Task TakeBottle(int bottle)
    {
        await TakeAt(Smell, StandOf(Smell, bottle), new HeldAsk { What = HeldWish.Step, Which = bottle });
        await Until("a bottle", () => Smell.State.Body == me);
    }

    // The bucket up to the rim, also past the hand that holds it.
    static async Task Haul()
    {
        await TakeAt(Well, StandOf(Well, WellWater.Rope), new HeldAsk { What = HeldWish.Grab, Which = WellWater.Rope });
        await Until("the rope", () => Well.Holder(WellWater.Rope) == me);
        Wish(Well, HeldWish.Move, WellWater.Rope, 1f);
        await Until("the bucket to come up", () => Well.State.Up >= 1f || Well.State.Grasp == Grasp.Holds);
        if (Well.State.Grasp == Grasp.Holds)
        {
            Wish(Well, HeldWish.Step, WellWater.Rope);
            Wish(Well, HeldWish.Move, WellWater.Rope, 1f);
            await Until("the bucket on the rim", () => Well.State.Up >= 1f);
        }
        Wish(Well, HeldWish.Drop, WellWater.Rope);
    }

    // ---- 7: the card of the bottles

    static Task Cards(int night)
    {
        lead = Host;
        return OneCase($"7 bottles, the card of night {night}", new MonoBehaviour[] { Smell }, 0f, () => $"night {Smell.State.Night} shows {string.Join(" ", Read<int[]>(Smell, "shows"))} signs {string.Join(" ", Read<int[]>(Smell, "signs"))}",
            async () =>
            {
                if (IsHost)
                {
                    Now.Number = night;
                    TellNight();
                }
                await Until("the other night", () => Now.Number == night && Smell.State.Night == night);
                await hands.Wait(0.5f);
            });
    }

    // ---- 8: letters that come late

    static Task Saws() => OneCase("8 saw, alone and with a letter too late", new MonoBehaviour[] { Beam }, 0.8f, () => DoneWords(Beam),
        async () =>
        {
            if (!IsLead)
            {
                House.Now.Bring(NightHands.Inside(NightHands.Home));
                return;
            }
            await TakeAt(Beam, In(Beam, Beam.Stands[0]), new BeamAsk { What = BeamChore.Act.Take });
            await Until("the saw", () => Beam.State.Ends[0] == me);
            await hands.Wait(0.5f);
            for (int pulls = 0; !IsDone(Beam); pulls++)
            {
                if (pulls > 5) throw new NightHands.Trouble($"after {pulls} pulls it is at {DoneOf(Beam):0.00}");
                Tell(Beam, new BeamAsk { What = BeamChore.Act.Arrive, End = 0, Saw = -1f });
                // Sent before he can have heard that it goes the other way now.
                Tell(Beam, new BeamAsk { What = BeamChore.Act.Slide, End = 0, Saw = 0.5f });
                await Until("the saw to turn round", () => IsDone(Beam) || Beam.State.Side == 1);
                // The game pushes it back.
                await Until("the saw to be back", () => IsDone(Beam) || Beam.State.Side == 0, 4f);
                await hands.Wait(0.15f);
            }
        },
        () => Until("the beam to be through", () => IsDone(Beam)));

    static Task LateStroke() => OneCase("8 tooth, strokes too many", new MonoBehaviour[] { Tooth }, 0f, ToothWords,
        async () =>
        {
            if (!IsLead) House.Now.Bring(InHall(1f));
            await hands.Wait(0.5f);
        },
        async () =>
        {
            if (!IsLead) return;
            await Cork();
            for (int i = 0; i < 10; i++) Wish(Tooth, HeldWish.Step, ToothPull.Pliers);
        },
        async () =>
        {
            await hands.Wait(0.5f);
            hands.Must(Mathf.Abs(Tooth.State.Much - 0.8f) < 0.01f && !IsDone(Tooth), $"ten strokes brought it to {Tooth.State.Much:0.00} and not to 0.80");
        },
        async () =>
        {
            if (IsLead) Wish(Tooth, HeldWish.Step, ToothPull.Pliers, 1f);
            await Until("the tooth to be out", () => IsDone(Tooth));
        });

    // ---- 9: the well; the barrel is in 4

    static Task WellDone() => OneCase("9 well, to the end", new MonoBehaviour[] { Well }, 0f, () => $"poured {Well.State.Poured} carried by {Well.State.Carrier} up {N(Well.State.Up)} pail {N(Well.Pail.position.y - Well.Well.position.y)} {DoneWords(Well)}",
        async () =>
        {
            if (!IsLead)
            {
                await GoTo(Well, StandOf(Well, WellWater.Rope));
                return;
            }
            for (int i = 1; i <= 3; i++)
            {
                await Haul();
                Wish(Well, HeldWish.Step, WellWater.Bucket);
                await Until("the bucket in his hands", () => Well.State.Carrier == me);
                await TakeAt(Well, StandOf(Well, WellWater.Pour), new HeldAsk { What = HeldWish.Grab, Which = WellWater.Pour });
                await Until("the bucket over the roots", () => Well.Holder(WellWater.Pour) == me);
                Wish(Well, HeldWish.Move, WellWater.Pour, 0f);
                await Until("the bucket to be empty", () => Well.State.Poured == i);
                if (i == 3) return;
                Wish(Well, HeldWish.Drop, WellWater.Pour);
                await TakeAt(Well, StandOf(Well, WellWater.Rope), new HeldAsk { What = HeldWish.Step, Which = WellWater.Bucket });
                await Until("the bucket on its rope again", () => Well.State.Carrier < 0);
            }
        },
        async () =>
        {
            await Until("the well to be done", () => IsDone(Well));
            await hands.Wait(2f);
            hands.Must(Well.State.Carrier < 0 && Well.State.Up == 0f, $"the bucket is with {Well.State.Carrier}, {Well.State.Up:0.00} up");
            NightHands.LookAt(Well.Well.position + Vector3.up);
            await hands.Wait(0.2f);
            hands.Shoot("well done");
        });

    // ---- 2, 6 and 10: the guest leaves the game with a bottle in his hand, and comes back

    static readonly string[] old = { "Needle pricks", "Thread pulls", "Bottle sniffed", "Bottle corked", "Rack burps" };

    static string HalfWords() => $"doll {Doll.State.Whose} {N(Doll.State.Much)} pricks {Doll.State.Pricks} bottles {string.Join(" ", Smell.State.Holes)} with {Smell.State.Body} wrongs {Smell.State.Wrongs}";

    static async Task ComesLater()
    {
        lead = Guest;
        await OneCase("10 two tasks half done", new MonoBehaviour[] { Doll, Smell }, 0f, HalfWords,
            async () =>
            {
                if (IsHost)
                {
                    await TakeAt(Doll, StandOf(Doll, 0), new HeldAsk { What = HeldWish.Grab });
                    // Nobody holds his own doll.
                    await Until("the doll to be of the other", () => Doll.State.Whose == Guest);
                    Wish(Doll, HeldWish.Step, 0);
                    Wish(Doll, HeldWish.Step, 0);
                    Wish(Doll, HeldWish.Move, 0);
                    return;
                }
                await TakeBottle(0);
                Wish(Smell, HeldWish.Step, SmellChore.Bottles + (Smell.RightHole == 0 ? 1 : 0));
                await Until("the wrong sign", () => Smell.State.Wrongs == 1 && Smell.State.Body < 0);
                await TakeBottle(0);
                Wish(Smell, HeldWish.Step, SmellChore.Bottles + Smell.RightHole);
                await Until("the right sign", () => Smell.State.Holes.Contains(0) && Smell.State.Body < 0);
                await TakeBottle(1);
            },
            () => Until("both to be halfway", () => Doll.State.Pricks == 1 && Doll.State.Much > 0.19f && Doll.State.Whose == Guest && Smell.State.Body == Guest));
        await Both("2 and 6 the guest leaves the game with a bottle", LeaveTasks, () => IsHost ? Crew.Now.Playing.Count == 1 : !NightHands.IsPlaying);
        await Both("10 the guest comes back, nothing old is heard", BackToTasks, () => Crew.Now != null && !Passage.IsShut && NetPlayer.Everybody.Count == 2);
        await hands.Step("10 the guest finds what the host has", async () =>
        {
            await hands.Wait(0.5f);
            string mine = HalfWords(), theirs = await Swap(mine);
            hands.Must(IsNearly(mine, theirs), $"not the same, the {OtherRole} sees \"{theirs}\" and here is");
            hands.Shoot("10 after coming back");
            return mine;
        });
        await Swap("");
    }

    static async Task<string> LeaveTasks()
    {
        if (!IsHost)
        {
            Session.Home();
            await hands.Until("the menu", () => SceneManager.GetActiveScene().name == Session.Menu && !Passage.IsUnderWay && !Session.IsTogether, 40f);
            return "left";
        }
        await Heard("the guest leaving", () => Crew.Now.Playing.Count == 1 && NetPlayer.Everybody.Count == 1, 40f);
        await Until("the bottle to stand there again", () => Smell.State.Body < 0);
        await Until("the doll to look like somebody else", () => Doll.State.Whose == Host);
        hands.Must(Doll.State.Much > 0.19f && Smell.State.Holes.Contains(0), "what was done is gone");
        return HalfWords();
    }

    static async Task<string> BackToTasks()
    {
        if (IsHost)
        {
            await Heard("the guest in the castle", () => NetPlayer.Everybody.Count == 2 && NetPlayer.Everybody.TrueForAll(p => p.Stands == NightSave.Scene));
            return HalfWords();
        }
        await Knock();
        await hands.Until("the castle", () => SceneManager.GetActiveScene().name == NightSave.Scene && Crew.Now != null && !Passage.IsShut, 60f);
        Hunter.Now.enabled = false;
        await hands.Until("the tasks of the host", () => IsRunning && Doll.State.Night > 0 && Smell.State.Night > 0, 10f);
        await hands.Wait(2f);
        string[] heard = Array.FindAll(old, Read<Dictionary<string, AudioClip>>(Mixer.Here, "last").ContainsKey);
        hands.Must(heard.Length == 0, $"he hears {string.Join(", ", heard)} of before he came");
        return HalfWords();
    }
}
#endif
