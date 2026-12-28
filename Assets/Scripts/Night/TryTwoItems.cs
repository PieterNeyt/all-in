#if ALLIN_TOUR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

// Only in the test build: AgentScripts/night-items.sh. The things and the shop with two, and what is left of it when somebody dies, is caught or leaves in the middle.
// Every case ends in one line that starts with CASE, with what the host and what the guest saw, and a picture of both when it is wrong.
public static partial class NightTour
{
    const float LongestItems = 780f;

    // -items host|guest folder
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void BeginItems() => Run("-items", LongestItems, Items.Play);

    static class Items
    {
        const float Aloft = 0.7f, Endless = 3000f, Price = 100f;
        const int Pieces = 40;
        static readonly int[] Odd = { NightRing.Hall, NightRing.Bedroom, NightRing.Shrinking, NightRing.Mirror, NightRing.Crypt, NightRing.Drug, NightRing.Ritual, NightRing.Throne, NightRing.Glutton, NightRing.Torture };

        static string saw;
        static int homes;
        static bool hasHeardChalk;
        static float chalkSound = float.PositiveInfinity;

        public static async Task Play()
        {
            await Both("on the network, the driver and the tourist", ConnectTwo, () => Session.IsTogether && NetPlayer.Everybody.Count == 2);
            await Both("in the bedroom", Arrive, () => NightHands.IsPlaying && Crew.Now.Playing.Count == 2);
            await Both("the first night", FirstNight, () => IsRunning);
            await Case("10", "yarn through three rooms", Yarn);
            await Case("3a", "caught while he waits at a coffin", WaitsAtCoffin);
            await Case("5", "both throw at the Glutton at once", Feed);
            await Case("1a", "the guest dies in a jump against a wall", Dies);
            await Case("1b+7", "the guest is caught with goggles and torch on", CaughtWithLight, false);
            await Case("2", "getting each other down", GetDown);
            await Case("1c", "the guest leaves in a jump against a wall", LeavesAloft, false);
            await Back();
            await Case("8", "chalk for whoever comes in later", LateChalk);
            await Case("6", "both buy and sell the same", Trade);
            await NextNight();
            await Case("3b", "the guest leaves with one end of the coffin", LeavesCoffin, false);
            await Back();
            await NextNight();
            await Case("4a", "the guest leaves while he stirs", LeavesStirring, false);
            await Back();
            await NextNight();
            await Case("4b", "the dead one leaves while he comes back", LeavesRitual, false);
            await Back();
            await NextNight();
            await Case("9", "a kept game with a lonely heart", KeptHeart, false);
            await hands.Step("goodbye", async () =>
            {
                if (IsHost) await hands.Until("the guest to leave", () => NetPlayer.Everybody.Count == 1, 40f);
                return "";
            });
        }

        // ---- A case

        static void See(string words) => saw += (saw == "" ? "" : ", ") + words.Replace('\n', ' ').Replace('\r', ' ');

        static void Must(bool isSo, string otherwise)
        {
            hands.Must(isSo, otherwise);
            if (!isSo) See("WRONG " + otherwise);
        }

        static async Task Case(string number, string name, Func<Task> what, bool isTidied = true)
        {
            saw = "";
            bool isRight = await hands.Step($"case {number} here", async () =>
            {
                try { await what(); }
                catch (Exception e)
                {
                    See("WRONG " + e.Message);
                    throw;
                }
                return "";
            });
            if (!isRight) hands.Shoot($"case {number} wrong");
            string theirs = await Swap((isRight ? "right " : "wrong ") + saw);
            bool isAll = isRight && theirs.StartsWith("right ");
            if (isRight && !isAll) hands.Shoot($"case {number} wrong");
            string his = theirs.Substring(6);
            Say($"CASE {number} {(isAll ? "OK" : "WRONG")} {name} | host: {(IsHost ? saw : his)} | guest: {(IsHost ? his : saw)}");
            if (!isTidied) return;
            await hands.Step($"tidy after case {number}", Tidy);
            await Swap("");
        }

        // By name and not by number like Swap: a side that stops halfway does not put the rest out of step.
        static async Task<string> Meet(string key, string mine = "", float seconds = 60f)
        {
            Put(key, mine);
            return await Get(key, seconds);
        }

        static string Note(string whose, string key) => Path.Combine(folder, $"nightexe_{whose}_{key.Replace(' ', '_')}.note.txt");

        static void Put(string key, string words)
        {
            string file = Note(role, key);
            File.WriteAllText(file + ".part", words);
            File.Move(file + ".part", file);
        }

        static async Task<string> Get(string key, float seconds)
        {
            string theirs = Note(OtherRole, key);
            await Heard($"the {OtherRole} at \"{key}\"", () => File.Exists(theirs), seconds);
            return File.ReadAllText(theirs);
        }

        static async Task Same(string key, string mine)
        {
            See(mine);
            string theirs = await Meet(key, mine);
            Must(mine == theirs, $"{key} is \"{mine}\" here and \"{theirs}\" at the {OtherRole}");
        }

        static async Task Near(string key, float mine, float loose)
        {
            See(FormattableString.Invariant($"{key} {mine:0.00}"));
            float theirs = float.Parse(await Meet(key, mine.ToString("R", CultureInfo.InvariantCulture)), CultureInfo.InvariantCulture);
            Must(Mathf.Abs(mine - theirs) <= loose, FormattableString.Invariant($"{key} is {theirs:0.00} at the {OtherRole}"));
        }

        // ---- What is private in the game, by name

        static MethodInfo Hid(Type type, string name) => type.GetMethod(name, Hidden) ?? throw new Exception($"{type.Name} has no {name} any more: change TryTwoItems.");
        static object Field(object of, string name) => (of.GetType().GetField(name, Hidden | BindingFlags.Public) ?? throw new Exception($"{of.GetType().Name} has no {name} any more: change TryTwoItems.")).GetValue(of);

        // The question that the key would ask.
        static void Ask<S, A>(Post<S, A> post, A ask) where S : class, new() where A : struct => Hid(typeof(Post<S, A>), "Ask").Invoke(post, new object[] { ask });
        static void Tell<S, A>(Post<S, A> post) where S : class, new() where A : struct => Hid(typeof(Post<S, A>), "Changed").Invoke(post, null);

        // ---- Nights

        static async Task<string> FirstNight()
        {
            GiveKey();
            await Heard("the key", () => Now.HasKey, 10f);
            SetDoor(true);
            await Heard("the stare", () => Now.Phase != NightPhase.Locked, 10f);
            await hands.Until("the clock to run", () => Now.Phase == NightPhase.Out, 15f);
            return await Ready();
        }

        static Task NextNight() => Both($"night {Now.Number + 1}", async () =>
        {
            await hands.Wait(1f);
            SetDoor(true);
            await Heard("the clock to run", () => Now.Phase == NightPhase.Out, 25f);
            return await Ready();
        }, () => IsRunning);

        // No demon, no maid, no end of time, and every door can be opened.
        static async Task<string> Ready()
        {
            Hunter.Now.enabled = Maid.Now.enabled = false;
            if (IsHost)
            {
                (Now.Long, Now.Left, Now.Event) = (Endless, Endless, NightEvent.None);
                for (int room = 0; room < NightRing.Most; room++) if (room != NightRing.Throne && !Night.Now.IsOpened(room)) Night.Now.Unlock(room);
                Night.Now.Earn(0);
            }
            await Heard("the open rooms", () => Now.Left > Endless / 2f && Night.Now.IsOpened(NightRing.Glutton), 10f);
            await Place();
            return $"night {Now.Number}, order {string.Join(" ", Now.Order)}";
        }

        static async Task Place()
        {
            await hands.Until("the control", () => NightHands.Mine.HasControl && !NightHands.Mine.IsTied && NightHands.Mine.Seated == 0f, 12f);
            int room = IsRunning ? NightRing.Hall : NightHands.Home;
            if (IsRunning) House.Now.Bring(InHall(IsHost ? 0.7f : -0.7f));
            else GoTo(NightHands.Home, NightHands.Inside(NightHands.Home).At + Vector3.right * (IsHost ? 0.5f : -0.5f));
            await Heard("both in one room", () => NightHands.Here == room && Crew.Now.At(other).Room == room, 10f);
            await hands.Wait(0.5f);
        }

        static async Task<string> Tidy()
        {
            await hands.Until("the blows to be over", () => !LastBlow.Now.IsBusy, 15f);
            if (IsHost)
            {
                foreach (int body in new[] { Host, Guest })
                {
                    Minions.Now.Drop(body);
                    if (Night.Now.IsTied(body)) Night.Now.Untie(body);
                    if (Night.Now.IsDead(body)) Night.Now.Revive(body);
                }
                Bags.Now.Bury();
                foreach (BagThing thing in Bags.Now.State.Things.FindAll(t => t.IsCarried || t.What == Good.Coffin)) Bags.Now.Remove(thing);
            }
            await Heard("everybody loose and empty", () => Night.Now.IsLoose(Host) && Night.Now.IsLoose(Guest) && !Bags.Now.State.Things.Exists(t => t.IsCarried || t.What == Good.Coffin), 10f);
            await Place();
            return "";
        }

        static async Task Leaves()
        {
            await Meet("leaves " + homes);
            if (!IsHost)
            {
                Session.Home();
                await hands.Until("the menu", () => SceneManager.GetActiveScene().name == Session.Menu && !Passage.IsUnderWay && !Session.IsTogether, 40f);
                See("left");
                return;
            }
            // The guest writes that he is done only in the menu.
            await hands.Until("the guest leaving", () => Crew.Now.Playing.Count == 1 && NetPlayer.Everybody.Count == 1, 40f);
            await hands.Wait(1.5f);
        }

        // The host ends the night alone, and then the guest plays along at once.
        static Task Back()
        {
            string key = "home " + homes++;
            return Both("the guest comes back", async () =>
            {
                if (IsHost)
                {
                    await hands.Until("the control", () => NightHands.Mine.HasControl, 20f);
                    EndIt();
                    await hands.Until("the end of the night", () => Now.Phase == NightPhase.Home, 25f);
                    Put(key, "");
                }
                else
                {
                    await Get(key, 90f);
                    (hasHeardChalk, chalkSound) = (false, float.PositiveInfinity);
                    await Knock();
                }
                await hands.Until("both to play", () =>
                {
                    HearChalk();
                    return SceneManager.GetActiveScene().name == NightSave.Scene && NightHands.IsPlaying && Crew.Now.Playing.Count == 2;
                }, 90f);
                Hunter.Now.enabled = Maid.Now.enabled = false;
                hands.Must(NightHands.Me == me, $"came back as {(Speaker)NightHands.Me}");
                return $"{Now.Phase} after night {Now.Number}";
            }, () => NightHands.IsPlaying && Crew.Now.Playing.Count == 2);
        }

        // ---- Places and things

        static void GoTo(int room, Vector3 place) => House.Now.Bring(NightHands.FreeAt(room, place));

        // The most doors away from the bedroom, without rooms that do something to him.
        static int Far() => Enumerable.Range(0, House.Now.Rooms.Length)
            .Where(r => House.Now.Rooms[r] != null && !Odd.Contains(r) && LootSpawn.Rooms.ContainsKey(NightHands.Name(r)) && NightRing.IsThere(Now.Order, r) && Doors(r) > 0)
            .OrderByDescending(Doors).ThenBy(r => r).First();
        static int Doors(int room) => House.Now.Way(room, NightHands.Home).Count;

        // As near to a wall as he can stand, far from the doors.
        static RoomSpot Wall(int room)
        {
            NpcGround ground = House.Now.Ground(room);
            RoomSpot inside = NightHands.Inside(room), best = inside;
            float most = -1f;
            for (int i = 0; i < 16; i++)
            {
                Vector3 way = Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward, at = inside.At;
                for (float far = 0.1f; far < 12f && ground.Stands(inside.At + way * far, 0.3f, out Vector3 floor); far += 0.1f) at = floor;
                float free = ground.Ports.Min(p => (p - at).magnitude);
                if (free > most) (most, best) = (free, new RoomSpot(room, at, i * 22.5f));
            }
            return best;
        }

        static void Give(int body, params Good[] goods)
        {
            if (!IsHost) return;
            foreach (Good good in goods) if (!Bags.Now.Give(body, good)) throw new NightHands.Trouble($"no slot for {good}");
        }

        static async Task<int[]> Has(int body, params Good[] goods)
        {
            Give(body, goods);
            await Heard($"{string.Join(" ", goods)} with {(Speaker)body}", () => goods.All(g => Bags.Now.Has(body, g)), 10f);
            return Bags.Now.State.Things.Where(t => t.Body == body).Select(t => t.Id).OrderBy(id => id).ToArray();
        }

        // On the floor, on this side of the wall, and shown where it is.
        static void Lies(int[] ids, RoomSpot feet)
        {
            Vector3 up = Vector3.up * 0.15f, from = House.Now.World(feet) + up;
            foreach (int id in ids)
            {
                BagThing thing = NightHands.Thing(id);
                if (thing == null || thing.IsCarried)
                {
                    Must(false, thing == null ? $"thing {id} is gone" : $"{thing.What} is still carried");
                    continue;
                }
                Must(thing.At.Room == feet.Room, $"{thing.What} lies in {NightHands.Name(thing.At.Room)}");
                bool hasFloor = House.Now.Ground(thing.At.Room).Stands(thing.At.At, 0f, out Vector3 floor);
                float over = thing.At.At.y - floor.y;
                See(FormattableString.Invariant($"{thing.What} at {thing.At.At.x:0.0} {thing.At.At.z:0.0}, {over:0.00} over the floor"));
                Must(hasFloor && Mathf.Abs(over) < 0.2f, $"{thing.What} does not lie on the floor");
                Vector3 way = House.Now.World(thing.At) + up - from;
                bool isBehind = Physics.RaycastAll(from, way, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Any(h => !(h.collider is CharacterController) && h.collider.GetComponentInParent<LootThing>() == null);
                Must(!isBehind, $"{thing.What} lies in or behind a wall");
                LootThing seen = Bags.Now.ThingOf(id);
                Must(seen != null && (seen.transform.localPosition - thing.At.At).magnitude < 0.05f, $"{thing.What} is not shown where it lies");
            }
        }

        static string Lying(int[] ids) => string.Join(" ", ids.Select(NightHands.Thing).Where(t => t != null).Select(t => FormattableString.Invariant($"{t.Id}:{t.Body}:{t.At.Room}:{t.At.At.x:0.00}:{t.At.At.y:0.00}:{t.At.At.z:0.00}")));

        // The guest hangs in the air before the wall until so, as in a jump that lasts.
        static async Task Jump(RoomSpot wall, Func<bool> isOver)
        {
            for (float end = NightHands.Clock + 15f; !isOver(); await hands.Frame())
            {
                if (NightHands.Clock > end) throw new NightHands.Trouble("he hung in the air for 15 s and nothing came");
                NightHands.Mine.Place(House.Now.World(wall) + Vector3.up * Aloft, House.Now.Rooms[wall.Room].transform.eulerAngles.y + wall.Turn, 0f);
            }
        }

        static async Task SeesJump(RoomSpot wall)
        {
            BringHome();
            await hands.Until("the guest in the air", () => Crew.Now.At(Guest).Room == wall.Room && Crew.Now.At(Guest).At.y > wall.At.y + Aloft / 2f, 10f);
            See($"{NightHands.Name(wall.Room)}, {Doors(wall.Room)} doors away");
            Must(!House.Now.IsPlaced(wall.Room), "that room stands at the host, so this says nothing about a parked one");
        }

        // ---- 1

        static async Task Dies()
        {
            RoomSpot wall = Wall(Far());
            int[] ids = await Has(Guest, Good.Torch, Good.Broom, Good.Cutlery);
            if (IsHost)
            {
                await SeesJump(wall);
                LastBlow.Now.Strike(Guest, Crew.Now.At(Guest));
            }
            else
            {
                House.Now.Bring(wall);
                await Jump(wall, () => LastBlow.Now.Has(me));
            }
            await Heard("the guest dead", () => Crew.Now.IsGone(Guest) && BodyOf(Guest) != null, 20f);
            await hands.Wait(1.5f);
            Lies(ids, wall);
            await Same("1a", Lying(ids));
        }

        static async Task LeavesAloft()
        {
            RoomSpot wall = Wall(Far());
            int[] ids = await Has(Guest, Good.Torch, Good.Broom, Good.Cutlery);
            if (!IsHost)
            {
                House.Now.Bring(wall);
                float end = NightHands.Clock + 2f;
                Put("in the air", "");
                await Jump(wall, () => NightHands.Clock > end && File.Exists(Note(OtherRole, "leaves " + homes)));
                await Leaves();
                return;
            }
            await SeesJump(wall);
            await Leaves();
            Lies(ids, wall);
            // For whoever comes in later, see LateChalk.
            Give(Host, Good.Chalk);
            await Hold(Good.Chalk);
            RoomSpot at = NightHands.At;
            for (int i = 0; i < Pieces; i++)
            {
                var piece = new ChalkPiece { Room = at.Room, Starts = i == 0, Out = Vector3.up };
                for (int k = 0; k < 2; k++) piece.At.AddRange(new[] { Mathf.RoundToInt(at.At.x * 1000f) + i % 2 * 50 + k * 50, Mathf.RoundToInt(at.At.y * 1000f) + 5, Mathf.RoundToInt(at.At.z * 1000f) + i * 50 });
                Ask(ChalkLines.Now, new ChalkAsk { From = -1, Piece = piece });
                await hands.Frame();
            }
            Must(ChalkLines.Now.State.Pieces.Count >= Pieces, $"only {ChalkLines.Now.State.Pieces.Count} pieces of chalk");
        }

        // ---- 7, and 1 once more

        static async Task CaughtWithLight()
        {
            RoomSpot wall = Wall(Far());
            int[] ids = await Has(Guest, Good.Goggles, Good.Torch, Good.Cutlery);
            int goggles = Bags.Now.State.Things.Find(t => t.Body == Guest && t.What == Good.Goggles).Id;
            if (IsHost) BringHome();
            else
            {
                House.Now.Bring(wall);
                await Hold(Good.Goggles);
                Ask(Tools.Now, new ToolAsk { What = ToolWhat.Goggles, IsOn = true });
                await Hold(Good.Torch);
                Ask(Tools.Now, new ToolAsk { What = ToolWhat.Torch, IsOn = true });
            }
            await Heard("goggles and torch on", () => Tools.Now.IsWearing(Guest) && Tools.Now.IsLit(Guest), 10f);
            await hands.Wait(3f);
            await Meet("lit");
            Hunter.Now.enabled = true;
            if (IsHost) await hands.Until("the hunter to begin", () => Hunter.Now.State.Mood != HunterMood.Away, 10f);
            See(await Taken(Guest));
            await CalmDown();
            Must(!Tools.Now.IsLit(Guest) && !Tools.Now.IsWearing(Guest) && Tools.Now.State.Lit == 0 && Tools.Now.State.Worn == 0, $"still on: lit {Tools.Now.State.Lit}, worn {Tools.Now.State.Worn}");
            Lies(ids, wall);
            await Same("1b", Lying(ids));
            float used = NightHands.Thing(goggles).Used;
            Must(used > 2f, "the battery did not run");
            await Near("battery", used, 0.3f);
            if (IsHost)
            {
                House.Now.Bring(NightHands.Inside(wall.Room));
                await hands.Take(goggles);
                await Hold(Good.Goggles);
                Ask(Tools.Now, new ToolAsk { What = ToolWhat.Goggles, IsOn = true });
            }
            await Heard("the goggles on the host", () => Tools.Now.IsWearing(Host), 60f);
            await hands.Wait(2f);
            float now = NightHands.Thing(goggles).Used;
            Must(now > used + 1f && now < used + 6f, $"the battery went from {used:0.0} to {now:0.0}");
            await Near("battery on the host", now, 1f);
        }

        // ---- 2

        static async Task GetDown()
        {
            if (Hunter.Now.enabled) await CalmDown();
            if (IsHost && !Night.Now.IsTied(Guest)) CatchGuest();
            await Heard("the guest on a hook", () => NightTied.IsHung(Guest), 10f);
            await GetsDown(Guest, false);
            await Place();
            if (IsHost) Night.Now.Tie(Host);
            await Heard("the host on a hook", () => NightTied.IsHung(Host), 10f);
            await hands.Wait(1.5f);
            await GetsDown(Host, true);
        }

        // Halfway the friend lets go and begins again. Or the host forgets him for a moment while the key stays down, as on a bad line.
        static async Task GetsDown(int tied, bool isForgotten)
        {
            int friend = tied == Host ? Guest : Host;
            var knots = UnityEngine.Object.FindAnyObjectByType<Knots>();
            var freer = UnityEngine.Object.FindAnyObjectByType<Freer>();
            TiedRope rope = NightTied.Now.Ropes[tied];
            if (friend == me)
            {
                House.Now.Bring(NightHands.Inside(HookRoom(tied)));
                await hands.Wait(0.5f);
                await hands.Click(rope);
            }
            await Heard("the hands of the friend", () => knots.State.Helper[tied] == friend, 40f);
            await hands.Wait(1f);
            if (isForgotten)
            {
                if (IsHost)
                {
                    knots.State.Helper[tied] = -1;
                    Tell(knots);
                    await hands.Until("the friend to go on with the key still down", () => knots.State.Helper[tied] == friend || !Night.Now.IsTied(tied), 3f);
                    See("the friend went on by himself");
                }
            }
            else
            {
                if (friend == me) rope.LetGo(NightHands.Mine);
                await Heard("him letting go", () => knots.State.Helper[tied] < 0, 5f);
                float worn = knots.State.Worn[tied];
                See($"let go at {worn:0.0} strands");
                Must(Night.Now.IsTied(tied) && worn > 0f, "nothing of the rope was worn");
                await hands.Until("his hands to be free", () => freer.Friend < 0, 6f);
                await Meet("let go");
                if (friend == me) await hands.Click(rope);
            }
            await Heard("the ropes coming off", () => !Night.Now.IsTied(tied), 40f);
            await hands.Wait(3f);
            Must(NightHands.Mine.HasControl && !NightHands.Mine.IsTied && NightHands.Mine.Seated == 0f, $"cannot walk after {(Speaker)tied} came down");
            See($"{(Speaker)tied} is free");
        }

        // ---- 3

        static async Task<int> LayCoffin()
        {
            if (IsHost) Bags.Now.Lay(Good.Coffin, InHall(0f));
            BagThing Coffin() => Bags.Now.State.Things.Find(t => t.What == Good.Coffin && t.At.Room == NightRing.Hall && t.Place == 0);
            await Heard("the coffin", () => Coffin() != null, 10f);
            int id = Coffin().Id;
            if (!IsHost) Ask(Bags.Now, new BagsAsk { What = BagWish.Take, Which = id });
            await Heard("the guest at one end", () => NightHands.Thing(id).Other == Guest, 10f);
            return id;
        }

        static async Task WaitsAtCoffin()
        {
            int id = await LayCoffin();
            await Meet("at the coffin");
            CatchGuest();
            await Heard("the guest on a hook", () => Night.Now.IsTied(Guest), 10f);
            await hands.Wait(1.5f);
            Must(NightHands.Thing(id).Other == -1, "he still waits at the coffin");
            await Same("coffin", $"carried by {NightHands.Thing(id).Body}, waits {NightHands.Thing(id).Other}");
        }

        static async Task LeavesCoffin()
        {
            int id = await LayCoffin();
            if (IsHost) Ask(Bags.Now, new BagsAsk { What = BagWish.Take, Which = id });
            await Heard("both with the coffin", () => NightHands.Thing(id).Body == Host && NightHands.Thing(id).Other == Guest, 10f);
            await hands.Wait(2f);
            await Same("carried", $"by {NightHands.Thing(id).Body} and {NightHands.Thing(id).Other}");
            await Leaves();
            if (!IsHost) return;
            Lies(new[] { id }, NightHands.At);
            Must(NightHands.Thing(id).Other == -1 && !Bags.Now.IsLaden(Host), "somebody still holds an end");
            Must(NightHands.Mine.HasControl, "the host can do nothing");
        }

        // ---- 4

        static async Task LeavesStirring()
        {
            Transform room = House.Now.Rooms[NightRing.Ritual].transform;
            GoTo(NightRing.Ritual, room.InverseTransformPoint(Kettle.Now.transform.position) + Vector3.right * (IsHost ? 1f : -1f));
            RitualState ritual = Ritual.Now.State;
            if (IsHost)
            {
                int[] recipe = KettleRules.Draw(new System.Random(1));
                (ritual.IsLit, ritual.Recipe, ritual.Step, ritual.Stirred, ritual.HasBrew) = (true, recipe, Array.IndexOf(recipe, KettleRules.Stir), 0f, false);
                Tell(Ritual.Now);
            }
            await Heard("both at the kettle", () => Ritual.Now.MayStir && Crew.Now.At(other).Room == NightRing.Ritual, 10f);
            await hands.Wait(0.5f);
            if (!IsHost) Ask(Ritual.Now, new RitualAsk { What = RitualWish.Stir });
            await Heard("the guest stirring", () => Ritual.Now.State.Stirring == 1 << Guest, 10f);
            await hands.Wait(1.5f);
            await Near("stirred", Ritual.Now.State.Stirred, 0.15f);
            await Leaves();
            if (!IsHost) return;
            float stirred = Ritual.Now.State.Stirred;
            Must(Ritual.Now.State.Stirring == 0, $"somebody still stirs: {Ritual.Now.State.Stirring}");
            await hands.Wait(1f);
            Must(Ritual.Now.State.IsLit && !Ritual.Now.State.HasBrew && Ritual.Now.State.Stirred == stirred, "the ladle goes on by itself");
            See($"stays at {stirred:0.00}, the host can go on: {Ritual.Now.MayStir}");
            Must(Ritual.Now.MayStir, "nobody can go on stirring");
        }

        static async Task LeavesRitual()
        {
            if (IsHost)
            {
                RitualState ritual = Ritual.Now.State;
                (ritual.IsLit, ritual.Recipe, ritual.Step, ritual.Stirred, ritual.Stirring, ritual.HasBrew) = (false, new int[0], 0, 0f, 0, false);
                Tell(Ritual.Now);
                LastBlow.Now.Strike(Guest, Crew.Now.At(Guest));
            }
            await Heard("the guest dead", () => Crew.Now.IsGone(Guest) && BodyOf(Guest) != null && !LastBlow.Now.IsBusy, 20f);
            if (IsHost)
            {
                GoTo(NightRing.Ritual, Ritual.Now.Middle.At + Vector3.right * 1.3f);
                Bags.Now.LayDown(BodyOf(Guest), Ritual.Now.Middle);
                Give(Host, Good.Brew);
                await Hold(Good.Brew);
                await hands.Wait(0.5f);
                Ask(Ritual.Now, new RitualAsk { What = RitualWish.Pour });
            }
            await Heard("the ritual", () => Ritual.Now.State.Plays, 15f);
            await hands.Wait(3f);
            Must(RitualScene.Now.Body == Guest && RitualScene.Now.By == Host, $"the scene is of {RitualScene.Now.Body} by {RitualScene.Now.By}");
            await Near("since", Ritual.Now.State.Since, 0.6f);
            await Leaves();
            if (!IsHost) return;
            await hands.Until("the control", () => NightHands.Mine.HasControl, 8f);
            Must(!Ritual.Now.State.Plays && Ritual.Now.State.HasBrew, $"plays {Ritual.Now.State.Plays}, brew in the kettle {Ritual.Now.State.HasBrew}");
            Must(Now.Dead == 0 && BodyOf(Guest) == null, $"dead {Now.Dead}, a body still lies there {BodyOf(Guest) != null}");
            See("the brew is back in the kettle and the host can walk");
        }

        // ---- 5

        static async Task Feed()
        {
            GoTo(NightRing.Glutton, new Vector3(IsHost ? 0.8f : -0.8f, -1f, 1.4f));
            GluttonState Glutton() => GluttonFeed.Now.State;
            await Heard("both before him", () => Crew.Now.At(other).Room == NightRing.Glutton, 10f);
            int meals = Glutton().Meals;
            await Throw("loot", Good.Cutlery, Good.Dentures);
            Must(Glutton().WasGood && Glutton().Eaten > 0, "he did not like the loot");
            await hands.Wait(GluttonMouth.Eats + 0.5f);
            if (IsHost) foreach (BagThing thing in Bags.Now.State.Things.FindAll(t => t.IsCarried)) Bags.Now.Remove(thing);
            await Heard("empty hands", () => !Bags.Now.State.Things.Exists(t => t.IsCarried), 5f);
            await Meet("empty hands");
            await Throw("no loot", Good.Torch, Good.Broom);
            await hands.Wait(GluttonMouth.Spits + 1f);
            BagThing spat = NightHands.Thing(Glutton().Spat);
            Must(!Glutton().WasGood && spat != null && !spat.IsCarried && spat.At.Room == NightRing.Glutton, "it did not come back");
            if (spat == null) return;
            Must(!GluttonFeed.Now.Hides(spat) && (Bags.Now.ThingOf(spat.Id).transform.localPosition - spat.At.At).magnitude < 0.05f, "what he spat is not shown where it lies");
            await Same("spat", $"{spat.What} {Lying(new[] { spat.Id })}");

            async Task Throw(string key, Good hosts, Good guests)
            {
                Give(Host, hosts);
                Give(Guest, guests);
                await Heard("both with something", () => Bags.Now.Holds(Host) != null && Bags.Now.Holds(Guest) != null, 10f);
                await Meet("throw " + key);
                Ask(GluttonFeed.Now, new GluttonAsk { Thing = Bags.Now.Holds(me).Id });
                meals++;
                await Heard("a meal", () => Glutton().Meals >= meals, 10f);
                await hands.Wait(1f);
                Must(Glutton().Meals == meals, $"{Glutton().Meals} meals and not {meals}: he took both at once");
                Must(Bags.Now.State.Things.Count(t => t.IsCarried) == 1, $"{Bags.Now.State.Things.Count(t => t.IsCarried)} things left in their hands and not 1");
                await Same(key, $"{key}: {Glutton().Last} of {(Speaker)Glutton().LastBy}, eaten {Glutton().Eaten}");
            }
        }

        // ---- 6

        static async Task Trade()
        {
            int coins = (int)Price, heart = Shop.PriceOf(Good.LonelyHeart), id = 0;
            if (IsHost)
            {
                foreach (BagThing old in Bags.Now.State.Things.FindAll(t => t.What is Good.LonelyHeart or Good.Bell)) Bags.Now.Remove(old);
                Now.IsGeraldAway = false;
                Night.Now.Earn(coins - Now.Money);
                Bags.Now.Lay(Good.Cutlery, NightHands.FreeAt(NightHands.Home, NightHands.At.At + Vector3.forward * 0.5f));
                id = Bags.Now.State.Last;
                Put("for sale", "" + id);
            }
            else id = int.Parse(await Get("for sale", 20f));
            await Heard("Gerald", () => Shop.Now.IsTrading && Now.Money == coins && NightHands.Thing(id) != null, 15f);
            await Meet("buy");
            Shop.Now.Buy(Good.LonelyHeart);
            await Heard("a heart", () => LonelyHeart.Now.Lives, 10f);
            await hands.Wait(1.5f);
            int Count(Good good) => Bags.Now.State.Things.Count(t => t.What == good);
            Must(Now.Money == coins - heart, $"{Now.Money} coins and not {coins - heart}");
            Must(Count(Good.LonelyHeart) == 1 && Count(Good.Bell) == 1, $"{Count(Good.LonelyHeart)} hearts and {Count(Good.Bell)} bells");
            await Same("bought", $"{Now.Money} coins, the heart is of {Bags.Now.State.Things.Find(t => t.What == Good.LonelyHeart)?.Body}");
            int worth = BagRules.WorthOf(NightHands.Thing(id)), before = Now.Money;
            await Meet("sell");
            Shop.Now.Sell(id);
            await Heard("the coins", () => Now.Money != before, 10f);
            await hands.Wait(1.5f);
            Must(Now.Money == before + worth && NightHands.Thing(id) == null, $"{Now.Money} coins and not {before + worth}");
            await Same("sold", $"{Now.Money} coins after selling");
        }

        // ---- 8

        static void HearChalk()
        {
            if (ChalkLines.Now == null) return;
            float now = (float)Field(ChalkLines.Now, "untilSound");
            // It only goes down, until something is heard.
            hasHeardChalk |= now > chalkSound + 0.01f;
            chalkSound = now;
        }

        static async Task LateChalk()
        {
            for (float end = NightHands.Clock + 4f; NightHands.Clock < end; await hands.Frame()) HearChalk();
            BagThing chalk = Bags.Now.State.Things.Find(t => t.Body == Host && t.What == Good.Chalk);
            if (chalk == null) throw new NightHands.Trouble("the host has no chalk");
            await Same("pieces of chalk", $"{(IsHost ? ChalkLines.Now.State.Pieces.Count : (int)Field(ChalkLines.Now, "count"))} pieces of chalk");
            await Near("chalk used", chalk.Used, 0.05f);
            if (!IsHost) Must(!hasHeardChalk, "heard it being drawn, though it was over");
        }

        // ---- 9

        static async Task KeptHeart()
        {
            BagThing Jar() => Bags.Now.State.Things.Find(t => t.What == Good.LonelyHeart);
            int room = Far();
            if (IsHost)
            {
                foreach (BagThing old in Bags.Now.State.Things.FindAll(t => t.What is Good.LonelyHeart or Good.Bell)) Bags.Now.Remove(old);
                Bags.Now.Lay(Good.LonelyHeart, NightHands.Inside(room));
            }
            await Heard("the heart in its room", () => Jar() != null && Jar().Extra == 1, 10f);
            See($"put in {NightHands.Name(room)}");
            BringHome();
            await Heard("both at home", () => Crew.Now.At(other).Room == NightHands.Home, 10f);
            SetDoor(false);
            await Heard("the end of the night", () => Now.Phase == NightPhase.Home, 25f);
            await hands.Wait(2f);
            int number = Now.Number;
            await Leaves();
            if (IsHost)
            {
                Must(NightSave.Has && NightSave.Kept.Number == number, "this night was not kept");
                Session.Home();
                await hands.Until("the menu", () => SceneManager.GetActiveScene().name == Session.Menu && !Passage.IsUnderWay && !Session.IsTogether, 40f);
                await hands.Wait(1f);
                await Knock();
                NetPlayer.Mine.Take(Speaker.Driver);
                Put("open again", "");
            }
            else
            {
                await Get("open again", 90f);
                await Knock();
            }
            await hands.Until("the other one", () => NetPlayer.Everybody.Count == 2, 40f);
            await hands.Wait(1f);
            for (int i = 0; !IsHost && i < Crew.Most && NetPlayer.Mine.Who != Speaker.Tourist; i++)
            {
                NetPlayer.Mine.TurnRpc(1);
                await hands.Wait(0.7f);
            }
            await hands.Until("the same two", () => NetPlayer.Of(Speaker.Driver) != null && NetPlayer.Of(Speaker.Tourist) != null, 10f);
            if (IsHost)
            {
                NightSave.Choose(true);
                await hands.Wait(1f);
                NetWorld.Now.StartRpc();
            }
            await hands.Until("both in the kept game", () => SceneManager.GetActiveScene().name == NightSave.Scene && NightHands.IsPlaying && Crew.Now.Playing.Count == 2 && Now.Phase == NightPhase.Home, 90f);
            Hunter.Now.enabled = Maid.Now.enabled = false;
            await hands.Wait(2f);
            Must(Now.Number == number, $"goes on after night {Now.Number} and not {number}");
            Must(Jar()?.Extra == 1, $"the heart is {Jar()?.Extra.ToString() ?? "gone"} after loading and not 1");
            await Same("loaded", $"night {Now.Number}, heart {Jar()?.Extra}");
            SetDoor(true);
            await Heard("the clock to run", () => Now.Phase == NightPhase.Out, 25f);
            await Ready();
            Must(Jar()?.Extra == 2, $"the heart is {Jar()?.Extra.ToString() ?? "gone"} in the next night and not 2");
            await Has(Host, Good.Bell);
            int rings = LonelyHeart.Now.State.Rings;
            await Meet("ring");
            if (IsHost)
            {
                await Hold(Good.Bell);
                Ask(LonelyHeart.Now, default(LonelyHeartAsk));
            }
            await Heard("the bell", () => LonelyHeart.Now.State.Rings > rings, 10f);
            LonelyHeartState heart = LonelyHeart.Now.State;
            Must(heart.HasAnswered && heart.IsWeak, $"answered {heart.HasAnswered}, weak {heart.IsWeak}");
            await Same("rang", $"answers from {heart.Jar.Room} by door {heart.Port} of {heart.Room}, weak {heart.IsWeak}");
        }

        // ---- 10

        static async Task Yarn()
        {
            int room = Far();
            await Has(Guest, Good.Yarn);
            if (!IsHost)
            {
                House.Now.Bring(NightHands.Inside(room));
                await Hold(Good.Yarn);
            }
            await Heard("the guest far away", () => Crew.Now.At(Guest).Room == room, 10f);
            See($"{NightHands.Name(room)}, {Doors(room)} doors");
            Must(Doors(room) >= 3, "less than three doors to roll through");
            await Meet("yarn");
            if (!IsHost) Ask(HomesickYarn.Now, default(YarnAsk));
            float worst = 0f, end = NightHands.Clock + 10f;
            while (HomesickYarn.Now.State.Rolls.Count == 0 && NightHands.Clock < end) await Look();
            for (end = NightHands.Clock + 2f; NightHands.Clock < end;) await Look();
            if (HomesickYarn.Now.State.Rolls.Count == 0) throw new NightHands.Trouble("no yarn rolls");
            YarnRoll roll = HomesickYarn.Now.State.Rolls.Last();
            var way = (List<RoomSpot>)Field(((IDictionary)Field(HomesickYarn.Now, "shown"))[roll.Id], "Way");
            string points = string.Join("\n", way.Select(p => FormattableString.Invariant($"{p.Room} {p.At.x:0.00} {p.At.y:0.00} {p.At.z:0.00}")));
            string[] mine = points.Split('\n'), theirs = (await Meet("yarn way", points)).Split('\n');
            int same = mine.Zip(theirs, (a, b) => IsNearly(a, b)).TakeWhile(s => s).Count();
            See($"{way.Count} places through {way.Select(p => p.Room).Distinct().Count()} rooms, longest frame {worst * 1000f:0} ms");
            Must(way.Count > 0 && way.Last().Room == NightHands.Home, "it does not come home");
            Must(mine.Length == theirs.Length && same == mine.Length, $"the way is another one than at the {OtherRole} from place {same}: {mine.Length} and {theirs.Length} places");

            async Task Look()
            {
                await hands.Frame();
                worst = Mathf.Max(worst, Time.unscaledDeltaTime);
            }
        }
    }
}
#endif
