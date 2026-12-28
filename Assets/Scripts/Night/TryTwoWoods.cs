#if ALLIN_TOUR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// Only in the test build: AgentScripts/night-woods.sh. A host and a guest in the woods behind the Glutton, and what is left of it when one of them stays outside, lets go, is too late or leaves.
// Cases as in TryTwoNights: a line CASE for each, and inside a case nobody calls Swap. The host skips the time that they would only wait.
public static partial class NightTour
{
    const float LongestWoods = 1300f;

    // -woods host|guest folder. CASES="3 5" plays only those.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void BeginWoods() => Run("-woods", LongestWoods, InWoods.Play);

    static class InWoods
    {
        // Seconds that the host leaves between two stages, so that the guest sees each of them.
        const float Between = 0.7f;
        const Good Lost = Good.Cutlery;

        static Woods W => Woods.Now;
        static WoodsState State => Woods.Now.State;
        static Vector3 At(int body) => W.Place.InverseTransformPoint(House.Now.World(Crew.Now.At(body)));

        public static async Task Play()
        {
            await Both("on the network", Connect, () => Session.IsTogether && NetPlayer.Everybody.Count == 2);
            await Both("in the bedroom", Arrive, () => NightHands.IsPlaying && Crew.Now.Playing.Count == 2);
            int[] victims = { Guest, Host };
            if (Wants(1)) await Case("1 together in the mouth", Together);
            if (Wants(2)) foreach (int inside in victims) await Case($"2 only the {Role(inside)} goes in, and the night goes on", () => Alone(inside));
            if (Wants(3)) await Case("3 both pull, and the guest takes the heart out", PullTogether);
            if (Wants(4)) await Case("4 the guest lets go", LetsGo);
            if (Wants(5)) foreach (int victim in victims) await Case($"5 the {Role(victim)} is too late", () => TooLate(victim));
            if (Wants(9)) await Case("9 the guest is safe and watches, then the host comes", SafeFirst);
            if (Wants(10)) await Case("10 midnight and one o'clock while the guest is inside", Midnight);
            if (Wants(6)) await Case("6 both are too late", BothTooLate);
            if (Wants(7)) await Quits();
            if (Wants(8)) await GoOn();
            foreach (string verdict in verdicts) Debug.Log("NIGHT CASE " + verdict);
            await hands.Step("goodbye", async () =>
            {
                if (IsHost) await hands.Until("the guest to leave", () => NetPlayer.Everybody.Count == 1, 40f);
                return $"{verdicts.Count(v => v.StartsWith("OK"))} of {verdicts.Count} cases right";
            });
        }

        static async Task Case(string name, Func<Task<string>> what)
        {
            await Both("ready for " + name, async () =>
            {
                // A case that went wrong can still be in there.
                if (IsHost) for (; Woods.IsOn; await hands.Wait(Between)) Skip();
                await Heard("the castle", () => !Woods.IsOn, 20f);
                return await Fresh(null);
            }, IsReady, MakeReady);
            await Judged(name, what);
        }

        // ---- On the way

        static async Task Meet(string word)
        {
            Sign(word);
            await Heard($"the {OtherRole} at \"{word}\"", () => Signed(other, word), 20f);
        }

        static void Skip() => State.Since = State.Idle = 1000f;

        static async Task Reach(WoodsStage stage)
        {
            if (IsHost) for (; State.Stage < stage; await hands.Wait(Between)) Skip();
            await Heard(stage.ToString(), () => State.Stage >= stage, 15f);
        }

        static void Put(Vector3 place) => NightHands.Mine.Place(W.Place.TransformPoint(place) + Vector3.up * 0.05f, 0f, 0f);

        static async Task Open()
        {
            if (IsHost)
            {
                foreach (BagThing thing in Bags.Now.State.Things.FindAll(t => t.What == Good.WoodHeart || !t.IsCarried && t.At.Room == NightRing.Glutton)) Bags.Now.Remove(thing);
                GluttonFeed.Now.Fill();
            }
            await Heard("the open mouth", () => GluttonFeed.Now.State.IsOpen, 10f);
            await Before();
            await hands.Wait(GluttonMouth.Gapes + 0.5f);
            hands.Must(GluttonFeed.Now.Solids.All(s => !s.enabled), "his face is still in the way");
        }

        static async Task Before()
        {
            House.Now.Bring(new RoomSpot(NightRing.Glutton, new Vector3(IsHost ? 0.5f : -0.5f, -1f, 1.2f), 0f));
            await Heard("both before him", () => NightHands.Here == NightRing.Glutton && Crew.Now.At(other).Room == NightRing.Glutton, 10f);
        }

        // On his own feet: nothing may be in the way.
        static async Task StepIn()
        {
            Transform room = House.Now.Rooms[NightRing.Glutton].transform;
            hands.Must(await hands.Straight(room.TransformPoint(new Vector3(IsHost ? 0.5f : -0.5f, -1f, 2.7f)), 0.25f), $"cannot walk into the mouth, stands at {NightHands.At.At:0.0}");
        }

        static async Task Enter()
        {
            await Meet("before");
            await StepIn();
            await Heard("the woods", () => Woods.IsOn && State.Stage == WoodsStage.Throat, 6f);
            // The host skips the throat after this: a slow guest has to have seen it.
            await Meet("inside");
        }

        static async Task AtTree()
        {
            await Open();
            await Enter();
            await Reach(WoodsStage.Tree);
            Vector3 root = WoodsMap.Root(W.PlaceOf(me));
            Put(new Vector3(root.x, 0f, root.z) + WoodsMap.Face * 1.1f);
            NightHands.LookAt(W.Heart.transform.position);
            await Meet("at the tree");
        }

        // Whoever goes along stands in the mouth on the way back, the others stay where they are. Until he spat everybody out.
        static async Task Out(params int[] saved)
        {
            await Reach(WoodsStage.Chase);
            // Whoever is swallowed already may be back before the Glutton by now.
            if (saved.Contains(me) && !NightRules.Has(State.Safe, me)) Put(WoodsMap.WayOut + Vector3.right * (IsHost ? 0.5f : -0.5f));
            await Heard("him swallowing them", () => saved.All(body => NightRules.Has(State.Safe, body)), 10f);
            await hands.Wait(Between);
            if (saved.Contains(me) && saved.Length < Crew.Now.Playing.Count) MustWatch();
            if (Crew.Now.Playing.Count == 2) await Meet("on the way back");
            await Reach(WoodsStage.Spit);
            int lost = Crew.Now.Playing.Where(body => !saved.Contains(body)).Sum(body => 1 << body);
            hands.Must(State.Lost == lost, $"too late are {State.Lost} and not {lost}");
            await hands.Wait(4f);
            hands.Shoot("woods spits");
            await Reach(WoodsStage.Over);
        }

        static void MustWatch()
        {
            hands.Must(State.Stage == WoodsStage.Chase && Spectate.Now.IsOn && Spectate.Now.Body == other, $"in {State.Stage}, watches {Spectate.Now.IsOn} {Spectate.Now.Body}");
            hands.Shoot("woods safe");
        }

        static async Task Back(params int[] saved)
        {
            await Out(saved);
            await Heard("the castle", () => !Woods.IsOn, 10f);
            await hands.Wait(1f);
            hands.Must(GluttonFeed.Now.State.IsOver && !W.Place.gameObject.activeSelf, $"asleep {GluttonFeed.Now.State.IsOver}, the woods still stand {W.Place.gameObject.activeSelf}");
            foreach (int body in saved)
            {
                RoomSpot at = Crew.Now.At(body);
                hands.Must(at.Room == NightRing.Glutton && at.At.y < 1f, $"the {Role(body)} is at {at.At:0.0} in {NightHands.Name(at.Room)}");
                await OnFeet(body);
            }
        }

        // ---- The cases

        static async Task<string> Together()
        {
            await Open();
            await Enter();
            float left = Now.Left;
            await hands.Wait(3f);
            hands.Shoot("woods throat");
            hands.Must(Now.Left == left, $"the night went on from {left:0.0} to {Now.Left:0.0}");
            hands.Must(W.RootCount == 2 && W.PlaceOf(Host) != W.PlaceOf(Guest), $"{W.RootCount} inside, places {W.PlaceOf(Host)} and {W.PlaceOf(Guest)}");
            Player him = Crew.Now.Bodies[other];
            float off = (him.transform.position - House.Now.World(Crew.Now.At(other))).magnitude;
            hands.Must(him.gameObject.activeInHierarchy && off < 1f, $"the other one is shown {him.gameObject.activeInHierarchy}, {off:0.0} m from where he is");
            await Back(Host, Guest);
            return $"both back, {Now.Left:0} s left";
        }

        // One stands in the mouth until it shuts, and the other one stays before it.
        static async Task EnterAlone(int inside)
        {
            await Open();
            if (IsHost) hands.Must(Bags.Now.Give(inside, Lost), $"no room for the {Lost}");
            await Heard($"the {Lost} in his hand", () => Bags.Now.Has(inside, Lost), 5f);
            await Meet("before");
            if (me == inside) await StepIn();
            await Heard("the mouth counting", () => GluttonFeed.Now.State.Shuts > 0, 8f);
            hands.Must(!Woods.IsOn, "he did not wait for the other one");
            hands.Shoot("woods mouth counts");
            await Heard("the woods", () => Woods.IsOn && State.Stage == WoodsStage.Throat, 14f);
            hands.Must(State.In == 1 << inside, $"inside are {State.In}");
            await Heard("his shut mouth", () => GluttonFeed.Now.State.IsOver, 3f);
        }

        // Alone he is swallowed and spat out at once.
        static async Task SpatOut(int inside)
        {
            await Reach(WoodsStage.Chase);
            if (me == inside) Put(WoodsMap.WayOut);
            await Heard("him spitting", () => State.Stage == WoodsStage.Spit, 10f);
            await hands.Wait(1f);
            hands.Must(SkipVote.IsWatching == (me == inside), $"sees the film: {SkipVote.IsWatching}");
            await Heard("the last of the film", () => State.Stage == WoodsStage.Over || State.Since > new WoodsSpitPlan(State.In, State.Lost).Lasts - 0.6f, 20f);
            hands.Shoot("woods film ends");
            await Heard("the end of the film", () => State.Stage == WoodsStage.Over, 5f);
            foreach (float later in new[] { 0.05f, 0.35f, 1f })
            {
                await hands.Wait(later);
                hands.Shoot("woods after the film");
            }
            hands.Must(State.Lost == 0, $"too late are {State.Lost}");
        }

        static async Task<string> Alone(int inside)
        {
            await EnterAlone(inside);
            float left = Now.Left;
            await hands.Wait(3f);
            hands.Must(Now.Left < left - 1f, $"the night stood still at {Now.Left:0.0}");
            if (me != inside)
            {
                hands.Must(NightHands.Here == NightRing.Glutton && !W.Place.gameObject.activeSelf, $"he is in {NightHands.Name(NightHands.Here)}, the woods stand {W.Place.gameObject.activeSelf}");
                await OnFeet(me);
            }
            if (IsHost) Now.Left = Mathf.Min(Now.Left, 40f);
            await SpatOut(inside);
            await Heard("the castle", () => !Woods.IsOn, 10f);
            await hands.Wait(1f);
            hands.Must(Now.Phase == NightPhase.Out && Now.Dead == 0, $"{Now.Phase}, dead are {Now.Dead}");
            if (IsHost) hands.Must(Now.Left > 45f, $"only {Now.Left:0.0} s left");
            RoomSpot at = Crew.Now.At(inside);
            hands.Must(at.Room == NightRing.Glutton && at.At.y < 1f && Bags.Now.Has(inside, Lost), $"the {Role(inside)} is at {at.At:0.0} in {NightHands.Name(at.Room)}, has it still {Bags.Now.Has(inside, Lost)}");
            await OnFeet(inside);
            return $"{Now.Left:0} s left";
        }

        // The host is home by then, and one o'clock goes by.
        static async Task<string> Midnight()
        {
            await EnterAlone(Guest);
            if (IsHost)
            {
                BringHome();
                SetDoor(false);
                Now.Left = 2f;
            }
            await Heard("midnight", () => Now.Phase == NightPhase.Demon, 15f);
            if (IsHost) Now.Late = Mathf.Min(Now.Late, 5f);
            await Heard("one o'clock", () => Now.Late == 0f, 20f);
            await hands.Wait(3f);
            hands.Must(Woods.IsOn && Now.Phase == NightPhase.Demon && Now.Dead == 0 && !LastBlow.Now.IsBusy, $"in the woods {Woods.IsOn}, {Now.Phase}, dead are {Now.Dead}, a blow {LastBlow.Now.IsBusy}");
            await SpatOut(Guest);
            await Heard("the guest at home", () => Crew.Now.At(Guest).Room == NightHands.Home, 5f);
            await Heard("the end of the night", () => Now.Phase == NightPhase.Home, 10f);
            hands.Must(Now.Dead == 0 && Now.Lost == 0 && Bags.Now.Has(Guest, Lost), $"dead are {Now.Dead}, lost {Now.Lost} coins, has it still {Bags.Now.Has(Guest, Lost)}");
            await hands.Until("his hands and feet", () => IsHome && NightHands.Mine.HasControl && !Spectate.Now.IsOn, 20f);
            await Heard("the castle", () => !Woods.IsOn, 10f);
            return "both at home, and nobody died";
        }

        static async Task<string> PullTogether()
        {
            await AtTree();
            Player him = Crew.Now.Bodies[other];
            float off = (him.transform.position - House.Now.World(Crew.Now.At(other))).magnitude;
            hands.Must(him.gameObject.activeInHierarchy && off < 0.5f, $"the other one is shown {him.gameObject.activeInHierarchy}, {off:0.0} m from where he is");
            W.Pull(W.PlaceOf(me));
            await Heard("both pulling", () => State.Pulled > 0.1f, 8f);
            hands.Shoot("woods pull");
            await Heard("the bare heart", () => State.Pulled >= 1f, WoodsTimes.Pull + 5f);
            await Meet("bare");
            if (!IsHost) W.TakeHeart();
            await Heard("the heart with the guest", () => State.Heart == Guest && Bags.Now.Has(Guest, Good.WoodHeart), 6f);
            await Back(Host, Guest);
            hands.Must(Bags.Now.Has(Guest, Good.WoodHeart) && Bags.Now.State.Things.Count(t => t.What == Good.WoodHeart) == 1, "the heart did not come along once");
            return "the guest brings the heart home";
        }

        static async Task<string> LetsGo()
        {
            await AtTree();
            int root = W.PlaceOf(me);
            W.Pull(root);
            await Heard("both pulling", () => State.Pulled > 0.1f, 8f);
            await Meet("pulled");
            if (!IsHost) W.LetGo();
            await Heard("the empty root", () => State.Hands[W.PlaceOf(Guest)] < 0, 5f);
            hands.Must(State.Hands[W.PlaceOf(Host)] == Host, "the host does not hold his root any more");
            await Heard("the roots creeping back", () => State.Pulled == 0f, WoodsTimes.Creep + 2f);
            await Meet("crept back");
            if (!IsHost) W.Pull(root);
            await Heard("both pulling again", () => State.Pulled > 0.05f, 8f);
            await Back(Host, Guest);
            return "back to nothing, and on again";
        }

        static async Task<string> TooLate(int victim)
        {
            int saved = Host + Guest - victim;
            await Open();
            if (IsHost) hands.Must(Bags.Now.Give(victim, Lost), $"no room for the {Lost}");
            await Heard($"the {Lost} in his hand", () => Bags.Now.Has(victim, Lost), 5f);
            await Enter();
            await Reach(WoodsStage.Tree);
            // One in his hand, and one that somebody put down in there.
            if (IsHost) Bags.Now.Lay(Lost, Crew.Now.At(victim));
            await Heard("something on the ground of the woods", () => Bags.Now.State.Things.Exists(t => t.What == Lost && !t.IsCarried && Woods.IsAt(t.At)), 5f);
            // Those of the cases before are with him too.
            int due = Bags.Now.State.Things.Count(t => t.What == Lost && (t.IsCarried ? t.Body == victim : Woods.IsAt(t.At)));
            await Back(saved);
            hands.Must(Night.Now.IsDead(victim) && !Night.Now.IsDead(saved), $"dead are {Now.Dead}");
            BagThing[] lying = Bags.Now.State.Things.Where(t => !t.IsCarried && t.At.Room == NightRing.Glutton && t.At.At.y < 1f).ToArray();
            hands.Must(lying.Any(t => t.What == Goods.BodyOf(victim)), "his body does not lie before the Glutton");
            hands.Must(lying.Count(t => t.What == Lost) == due && due > 1, $"{lying.Count(t => t.What == Lost)} of {due} times {Lost} before the Glutton");
            if (me == saved)
            {
                var suits = (Dictionary<BodyLook, WoodsBarkSuit>)Inner(UnityEngine.Object.FindAnyObjectByType<WoodsBarkDead>(), "suits");
                hands.Must(suits.Keys.Any(body => body != null && body.Who == victim), "he is not overgrown");
                NightHands.LookAt(House.Now.World(lying.First(t => t.What == Goods.BodyOf(victim)).At));
                await hands.Wait(0.3f);
            }
            hands.Shoot($"woods {Role(victim)} too late");
            return $"before him lie {string.Join(" ", lying.Select(t => t.What))}";
        }

        static async Task<string> SafeFirst()
        {
            await Open();
            await Enter();
            await Reach(WoodsStage.Chase);
            await Meet("chase");
            if (!IsHost) Put(WoodsMap.WayOut);
            await Heard("the guest safe", () => NightRules.Has(State.Safe, Guest), 6f);
            await hands.Wait(1.5f);
            if (IsHost) hands.Must(State.Stage == WoodsStage.Chase && !Crew.Now.Bodies[Guest].gameObject.activeSelf, $"in {State.Stage}, the guest is still to be seen");
            else MustWatch();
            await Meet("watched");
            await Back(Host, Guest);
            hands.Must(!Spectate.Now.IsOn && NightHands.Mine.HasControl && Now.Dead == 0, $"watches {Spectate.Now.IsOn}, dead {Now.Dead}");
            return "watched, and out together";
        }

        static async Task<string> BothTooLate()
        {
            await Open();
            await Enter();
            await Out();
            // They only wake up when he has spat them out.
            await Heard("both dead", () => Now.Dead == (1 << Host | 1 << Guest), 5f);
            await Heard("the castle", () => !Woods.IsOn, 10f);
            await Heard("the end of the night", () => Now.Phase == NightPhase.Home && Now.Dead == 0, 20f);
            await hands.Until("his hands and feet", () => IsHome && NightHands.Mine.HasControl && !Spectate.Now.IsOn, 20f);
            hands.Must(GluttonFeed.Now.State.IsOver && !W.Place.gameObject.activeSelf, "he did not shut");
            return $"both awake at home, {Now.Money} coins";
        }

        static async Task Quits()
        {
            await Case("7 the guest leaves the game while he pulls", async () =>
            {
                // What follows goes on from the menu.
                try { return await Leaves(); }
                finally { if (!IsHost && Session.IsTogether) Session.Home(); }
            });
            int wrongs = hands.Wrongs;
            await Both("the guest comes back", ComeBack, () => Crew.Now != null && !Passage.IsShut && NetPlayer.Everybody.Count == 2);
            await Both("the host ends the night alone", EndAlone, () => IsOver() && NightHands.IsPlaying && Crew.Now.Playing.Count == 2, EndIt);
            await Judged("7 back, and he plays along", () =>
            {
                hands.Must(hands.Wrongs == wrongs, "coming back or ending the night was wrong, see above");
                hands.Must(!Woods.IsOn && GluttonFeed.Now.State.IsOver, $"in the woods {Woods.IsOn}, asleep {GluttonFeed.Now.State.IsOver}");
                return Task.FromResult($"night {Now.Number}");
            });
        }

        static async Task<string> Leaves()
        {
            await AtTree();
            W.Pull(W.PlaceOf(me));
            await Heard("both pulling", () => State.Pulled > 0.1f, 8f);
            await Meet("pulled");
            if (!IsHost) return await Leave();
            await hands.Until("the guest leaving", () => Crew.Now.Playing.Count == 1 && NetPlayer.Everybody.Count == 1, 40f);
            await hands.Until("one root less", () => W.RootCount == 1 && W.PlaceOf(Host) == 0, 5f);
            W.Pull(0);
            float pulled = State.Pulled;
            await hands.Until("the roots giving for him alone", () => State.Pulled > pulled + 0.05f, 6f);
            await Back(Host);
            return "goes on and comes out alone";
        }

        static async Task GoOn()
        {
            const string Name = "8 they stop with an open mouth";
            await Case(Name, async () =>
            {
                await Open();
                return $"{GluttonFeed.Now.State.Eaten} of {GluttonFeed.Now.State.Need}";
            });
            await Both("the night is over", async () =>
            {
                EndIt();
                await Heard("the end of the night", IsOver, 10f);
                return "";
            }, IsOver, EndIt);
            int wrongs = hands.Wrongs;
            await Continue(Name, () => GluttonFeed.Now.State.IsOpen ? "" : $"he is shut: {GluttonFeed.Now.State.Eaten} of {GluttonFeed.Now.State.Need}, over {GluttonFeed.Now.State.IsOver}");
            await Case("8 CONTINUE, and he takes both in", async () =>
            {
                hands.Must(hands.Wrongs == wrongs, "a step of CONTINUE was wrong, see above");
                hands.Must(GluttonFeed.Now.State.IsOpen, "he is shut");
                await Before();
                await Enter();
                await Back(Host, Guest);
                return "in and out";
            });
        }
    }
}
#endif
