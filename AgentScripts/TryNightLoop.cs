using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

// Plays the scene Night alone, from the key to CONTINUE in the menu. AgentScripts/night-loop.sh runs it. The hands are Assets/Scripts/Night/NightHands.cs.
public static class TryNightLoop
{
    const string Log = "Temp/Shots/night_loop.txt", Backup = "Night kept before the trial";

    // The whole evening, without the hunter.
    public static Task<string> Run(float seconds) => Play("night_", seconds, async hands =>
    {
        await Begin(hands, false);
        await FindKey(hands);
        await Leave(hands);
        await hands.Tour();
        await Collect(hands);
        await ComeHome(hands);
        await Trade(hands);
        await LeaveLoot(hands);
        await NextNight(hands);
        await StillThere(hands, "a night later");
        await GetCaught(hands);
        await GoOn(hands);
        await StillThere(hands, "after CONTINUE and one more night");
    });

    // What lies in every room, three nights after each other, the last one after CONTINUE; and one piece with and without focus.
    public static Task<string> Loot(float seconds) => Play("night_loot_", seconds, async hands =>
    {
        await Begin(hands, false);
        await TakeKeyAtOnce(hands);
        await Leave(hands);
        int[] old = await CountLoot(hands, new int[0]);
        await SeeFocus(hands);
        House.Now.Bring(NightHands.Inside(NightRing.Hall));
        await ComeHome(hands);
        await hands.Step("the door opens again", async () =>
        {
            float worst = 0f;
            await hands.ClickDoor(NightHands.Home, Night.Now.DoorOut);
            for (float t = NightHands.Clock + 2f; NightHands.Clock < t; worst = Mathf.Max(worst, Time.unscaledDeltaTime)) await hands.Frame();
            return $"longest frame {worst * 1000f:0} ms";
        });
        old = await CountLoot(hands, old);
        House.Now.Bring(NightHands.Inside(NightRing.Hall));
        await ComeHome(hands);
        await GoOn(hands);
        await CountLoot(hands, old);
    });

    // Every room and every door of the castle, with all locks taken away.
    public static Task<string> Rooms(float seconds) => Play("night_all_", seconds, async hands =>
    {
        await Begin(hands, false);
        // What Locks calls when a tool has done its work; buying all three would cost 220 coins.
        foreach (Locks.Kind kind in Locks.All) Night.Now.Unlock(kind.Room);
        await TakeKeyAtOnce(hands);
        await Leave(hands);
        await hands.Tour();
        await hands.Step("through the dining hall", hands.WalkDining);
    });

    // Everything large, from the narrowest room to the own bedroom. The coffin needs two.
    public static Task<string> Large(float seconds) => Play("night_large_", seconds, async hands =>
    {
        await Begin(hands, false);
        await TakeKeyAtOnce(hands);
        await Leave(hands);
        foreach (Good what in Enum.GetValues(typeof(Good)).Cast<Good>().Where(g => Goods.Of(g).Size == Size.Large && g != Good.Coffin))
            await hands.Step($"home with {Goods.Of(what).Name}", async () =>
            {
                int corridor = Array.FindIndex(House.Now.Rooms, r => r.Name == "Arched corridor");
                House.Now.Bring(NightHands.FreeAt(corridor, Vector3.zero));
                await hands.Wait(0.5f);
                Bags.Now.Lay(what, NightHands.Beside());
                await hands.Wait(0.5f);
                await hands.Take(Bags.Now.State.Things.Last().Id);
                await hands.Wait(0.7f);
                try { await hands.Go(NightHands.Home); }
                catch (NightHands.Trouble trouble) { hands.Shoot("stuck " + what); throw new NightHands.Trouble($"{trouble.Message}; {Before()}"); }
                finally
                {
                    // Not in the way of the next one.
                    House.Now.Bring(NightHands.FreeAt(NightHands.Home, new Vector3(-3f + (int)what % 7, 0f, 2f)));
                    await hands.Wait(0.5f);
                    Bags.Now.DropAll(NightHands.Me);
                }
                return "there";
            });
    });

    // What the thing in his arms bumps into.
    static string Before()
    {
        BagThing large = NightHands.Mines.Last();
        LootThing load = UnityEngine.Object.FindObjectsByType<LootThing>().First(t => t.Id == large.Id);
        Transform me = NightHands.Mine.transform;
        // The same cast as Embrace.Press, straight at the door.
        Vector3 size = load.Bounds.size, feet = me.position;
        float low = Grips.Low(load, large.What, NightHands.Mine.Eye.position.y - feet.y), bottom = Mathf.Max(0.8f, low + size.y * 0.08f), top = low + size.y * 0.92f;
        float needs = Grips.Far(NightHands.Mine.Physique.Radius, load.Bounds) + size.z / 2f;
        Transform room = House.Now.Rooms[NightHands.Here].transform;
        Vector3 ahead = room.forward * Mathf.Sign(room.InverseTransformPoint(feet).z);
        var hits = Physics.BoxCastAll(feet + Vector3.up * (bottom + top) / 2f, new Vector3(size.x * 0.45f, (top - bottom) / 2f, 0.02f), ahead, Quaternion.LookRotation(ahead), needs, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        return $"size {size:0.00}, from {bottom:0.00} to {top:0.00} high, needs {needs:0.00}, near: {string.Join(", ", hits.Select(h => $"{h.transform.parent?.name}/{h.collider.name} at {h.distance:0.00} place {room.InverseTransformPoint(h.point):0.00}"))}";
    }

    // A pocket watch in every place that opens, in every room: open it and take it. With the eyes of the smallest, for whoever is taller sees more.
    public static Task<string> Stashes(float seconds) => Play("night_stash_", seconds, async hands =>
    {
        await Begin(hands, false);
        await TakeKeyAtOnce(hands);
        await Leave(hands);
        Physique.Of((Speaker)NightHands.Me).Eye = Physique.Small.Eye;
        foreach (Room room in House.Now.Rooms.Where(r => r != null))
        {
            int number = Array.IndexOf(House.Now.Rooms, room);
            foreach (Stash stash in room.GetComponentsInChildren<Stash>(true).Where(s => s.Lid != null))
                await hands.Step($"{room.Name} {stash.Number} {stash.Kind}", async () =>
                {
                    NightHands.State.Left = Night.Length;
                    Vector3 at = room.transform.InverseTransformPoint(stash.transform.position);
                    House.Now.Bring(NightHands.FreeAt(number, new Vector3(at.x * 0.6f, 0f, at.z * 0.9f)));
                    await hands.Wait(0.3f);
                    foreach (BagThing old in Bags.Now.State.Things.Where(t => t.At.Room == number && t.Place == stash.Number).ToArray()) Bags.Now.Remove(old);
                    Bags.Now.Lay(Good.PocketWatch, new RoomSpot(number, at, (Quaternion.Inverse(room.transform.rotation) * stash.transform.rotation).eulerAngles.y));
                    BagThing watch = Bags.Now.State.Things.Last();
                    watch.Place = stash.Number;
                    await hands.Wait(0.2f);
                    try { return await hands.Take(watch.Id); }
                    finally { Bags.Now.Remove(watch); }
                });
        }
    });

    // Into every hiding place that fits, with the head straight, and turned and tilted as far as the neck goes: nothing may be seen through a leaf.
    public static Task<string> Hides(float seconds) => Play("night_hide_", seconds, async hands =>
    {
        await Begin(hands, false);
        await TakeKeyAtOnce(hands);
        await Leave(hands);
        // Only Hunter keeps the eyes in the place.
        Hunter.Now.enabled = true;
        foreach (Room room in House.Now.Rooms.Where(r => r != null))
            foreach (HidePlace place in room.GetComponentsInChildren<HidePlace>(true).Where(h => h.Kind == HideKind.Cupboard))
                await hands.Step($"{room.Name} {place.name}", async () =>
                {
                    NightHands.State.Left = Night.Length;
                    int number = Array.IndexOf(House.Now.Rooms, room);
                    House.Now.Bring(new RoomSpot(number, room.transform.InverseTransformPoint(place.transform.TransformPoint(0f, 0f, 0.9f))));
                    await hands.Wait(0.3f);
                    Hunter.Now.Scare(30f);
                    Hunter.Now.Hide(place);
                    await hands.Wait(1.6f);
                    hands.Must(Hunter.Now.IsHidden(NightHands.Me), "he is not in it");
                    hands.Must(Vector3.Distance(NightHands.Mine.Eye.position, place.Eye.position) < 0.1f, "his eyes are not in it");
                    foreach ((string name, float aside, float up) in new[] { ("ahead", 0f, 0f), ("left", -90f, 0f), ("right", 90f, 0f), ("down", 0f, -60f) })
                    {
                        for (int i = 0; i < 3; i++)
                        {
                            NightHands.Mine.Place(NightHands.Mine.transform.position, place.transform.eulerAngles.y + aside, up);
                            await hands.Frame();
                        }
                        hands.Shoot($"{room.Name} {place.name} {name}");
                        await hands.Frame();
                    }
                    Hunter.Now.ComeOut();
                    await hands.Wait(0.3f);
                    return $"leaf {place.Leaf.name}, eye {place.transform.InverseTransformPoint(NightHands.Mine.Eye.position):0.00}";
                });
    });

    // Every kind of loot in the hand: its face, the bite, and what the hunter hears.
    public static Task<string> Alive(float seconds) => Play("night_alive_", seconds, async hands =>
    {
        await Begin(hands, false);
        await TakeKeyAtOnce(hands);
        await Leave(hands);
        foreach (Good what in Enum.GetValues(typeof(Good)).Cast<Good>().Where(g => LifeRules.Of(g) != LifeKind.None && g != Good.Coffin))
            await hands.Step($"alive: {Goods.Of(what).Name}", async () =>
            {
                Bags.Now.Lay(what, NightHands.Beside());
                int id = Bags.Now.State.Last;
                await hands.Wait(0.4f);
                bool isBiter = LifeRules.WillBite(NightHands.Thing(id));
                await hands.Take(id);
                await hands.Wait(1f);
                BagThing thing = NightHands.Thing(id);
                hands.Shoot(what.ToString());
                hands.Must(Bags.Now.Held(NightHands.Me) == what, $"he holds {Bags.Now.Held(NightHands.Me)}");
                hands.Must(thing.Stirs >= (isBiter ? 2 : 1), $"it stirred {thing.Stirs} times");
                hands.Must(thing.HasBitten == isBiter, isBiter ? "it did not bite" : "it bit");
                int stirs = thing.Stirs;
                await hands.Wait(1.5f);
                hands.Must(thing.IsCarried, "he lost it again");
                Bags.Now.DropAll(NightHands.Me);
                await hands.Wait(0.5f);
                Bags.Now.Remove(thing);
                await hands.Wait(0.2f);
                return $"{LifeRules.Of(what)}, stirred {stirs} times{(isBiter ? ", bit once" : "")}";
            });
        await hands.Step("he hears the groan", async () =>
        {
            Bags.Now.Lay(Good.Bust, NightHands.Beside());
            int id = Bags.Now.State.Last;
            await hands.Wait(0.4f);
            HunterState he = Hunter.Now.State;
            RoomSpot at = Crew.Now.At(NightHands.Me);
            // Further than his panting is heard, and not further than the groan.
            at.At += Vector3.right * 7f;
            object rules = typeof(Hunter).GetField("rules", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Hunter.Now);
            typeof(HunterRules).GetField("calm", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(rules, 0f);
            (he.Mood, he.At) = (HunterMood.Wanders, at);
            await hands.Take(id);
            await hands.Wait(0.2f);
            HunterMood mood = he.Mood;
            hands.Must(mood == HunterMood.Listens, $"he is {mood}");
            he.Mood = HunterMood.Away;
            return $"Wanders became {mood}";
        });
    });

    // Only with the real hunter: he takes him, and he gets himself loose.
    public static Task<string> Hunted(float seconds) => Play("night_hunter_", seconds, async hands =>
    {
        await Begin(hands, true);
        await TakeKeyAtOnce(hands);
        await Leave(hands);
        await MeetHim(hands);
    });

    static readonly Good[] parts = { Good.Brain, Good.Leg, Good.GeraldHeart, Good.Behind };

    // The first meeting, every part of Gerald out of its room and to him, two before and two after CONTINUE.
    public static Task<string> Parts(float seconds) => Play("night_part_", seconds, async hands =>
    {
        await Begin(hands, false);
        foreach (Locks.Kind kind in Locks.All) Night.Now.Unlock(kind.Room);
        await hands.Step("the first meeting", async () =>
        {
            string said = "";
            for (int i = 1; i <= 3; i++)
            {
                int line = Lines.ById($"gerald.meet.{i}");
                await hands.Until($"line {i}", () => Shop.Now.State.Says == line && Shop.Now.State.Said == i, 40f);
                said += Lines.All[line].text + " ";
            }
            return said;
        });
        await TakeKeyAtOnce(hands);
        await Leave(hands);
        foreach (Good part in parts)
            await hands.Step($"fetch {part}", async () =>
            {
                NightHands.State.Left = Night.Length;
                BagThing thing = Bags.Now.State.Things.Single(t => t.What == part);
                Room room = House.Now.Rooms[thing.At.Room];
                House.Now.Bring(NightHands.FreeAt(thing.At.Room, new Vector3(thing.At.At.x + (part == Good.Leg ? 0.9f : 1.75f), Mathf.Min(thing.At.At.y, 0f), thing.At.At.z)));
                await hands.Wait(1f);
                NightHands.LookAt(room.transform.TransformPoint(thing.At.At + Vector3.up * 0.3f));
                await hands.Wait(0.5f);
                hands.Shoot($"{part} lies");
                await hands.Frame();
                if (part == Good.Behind) await Chase(hands, thing);
                else await hands.Take(thing.Id);
                await hands.Wait(1.2f);
                hands.Shoot($"{part} carried");
                if (part == Good.Behind) await hands.Go(NightHands.Home);
                // Out of the way of the door.
                else House.Now.Bring(NightHands.FreeAt(NightHands.Home, new Vector3(part == Good.Leg ? -2f : 2f, 0f, 0f)));
                await hands.Wait(1f);
                hands.Must(Bags.Now.Held(NightHands.Me) == part, "it is not in his arms any more");
                if (part == Good.Brain)
                {
                    // Left behind in the hall: it has to be in the library again the next night.
                    House.Now.Bring(NightHands.Inside(NightRing.Hall));
                    await hands.Wait(0.7f);
                }
                Bags.Now.DropAll(NightHands.Me);
                await hands.Wait(1f);
                return $"from {room.Name}, lies in {NightHands.Name(Bags.Now.State.Things.Single(t => t.What == part).At.Room)}";
            });
        // Out of the doorway: a door that somebody stands in stays open.
        House.Now.Bring(NightHands.Inside(NightHands.Home));
        await ShutIt(hands);
        await GiveIt(hands, Good.Leg);
        await GiveIt(hands, Good.GeraldHeart);
        await GoOn(hands);
        await hands.Step("the same after CONTINUE", async () =>
        {
            await hands.Wait(1f);
            hands.Must(GeraldGrowth.Count(Shop.Now.State.Parts) == 2 && Shop.Now.Gerald.Growth.Stage == 2f, $"parts {Shop.Now.State.Parts}, stage {Shop.Now.Gerald.Growth.Stage}");
            hands.Must(Bags.Now.State.Things.Single(t => t.What == Good.Behind).At.Room == NightHands.Home, "the behind is not in the bedroom");
            return "two parts on him, the behind at home";
        });
        if (NightHands.State.Phase == NightPhase.Home) House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
        await hands.Step("the brain is back in the library", async () =>
        {
            await hands.Until("a night", () => NightHands.State.Phase == NightPhase.Out, 12f);
            House.Now.Bring(NightHands.Inside(NightRing.Hall));
            await hands.Until("the brain in the library", () => Bags.Now.State.Things.Count(t => t.What == Good.Brain && t.At.Room == 3) == 1, 8f);
            BagThing brain = Bags.Now.State.Things.Single(t => t.What == Good.Brain);
            House.Now.Bring(NightHands.FreeAt(3, new Vector3(brain.At.At.x + 1.75f, 0f, brain.At.At.z)));
            await hands.Wait(1f);
            await hands.Take(brain.Id);
            House.Now.Bring(NightHands.Inside(NightHands.Home));
            await hands.Wait(1f);
            return "and home";
        });
        await ShutIt(hands);
        await GiveIt(hands, Good.Brain);
        Night.Now.Earn(1000);
        await GiveIt(hands, Good.Behind);
    });

    // What is kept right after a part, given back and after CONTINUE. Other editors on this computer write the same save, so it is read at once.
    public static Task<string> PartSave(float seconds) => Play("night_save_", seconds, async hands =>
    {
        await Begin(hands, false);
        foreach (Good part in new[] { Good.Leg, Good.GeraldHeart })
            await hands.Step($"kept after {part}", async () =>
            {
                Bags.Now.State.Things.RemoveAll(t => t.What == part);
                Bags.Now.Give(NightHands.Me, part);
                await hands.Wait(0.3f);
                Shop.Now.GivePart(Bags.Now.Holds(NightHands.Me).Id);
                await hands.Until("him to have it", () => Shop.Now.HasPart(part), 3f);
                await hands.Frame();
                await hands.Frame();
                int want = Shop.Now.State.Parts;
                hands.Must(KeptParts() == want, $"kept {KeptParts()} instead of {want}");
                Shop.Now.State.Parts = 0;
                NightSave.GiveBack();
                hands.Must(Shop.Now.State.Parts == want, $"given back {Shop.Now.State.Parts} instead of {want}");
                return $"parts {want} kept and given back";
            });
        await GoOn(hands);
        await hands.Step("after CONTINUE", () => Task.FromResult($"parts {Shop.Now.State.Parts}, stage {Shop.Now.Gerald.Growth.Stage}, kept {KeptParts()}"));
    });

    // The scene of every part as whoever gives it sees it, the last one skipped, and then everything he can do with all sixteen combinations.
    public static Task<string> Gifts(float seconds, string order, bool isGory, bool isCalm) => Play("night_gift_", seconds, async hands =>
    {
        await Begin(hands, false);
        // Not through Value: that keeps it for the player of this computer.
        FieldInfo chosen = typeof(Setting).GetField("value", BindingFlags.Instance | BindingFlags.NonPublic);
        chosen.SetValue(Settings.Gore, isGory ? 1 : 0);
        chosen.SetValue(Settings.CalmCamera, isCalm ? 1 : 0);
        Vector3 before = House.Now.Rooms[NightHands.Home].transform.InverseTransformPoint(Shop.Now.transform.TransformPoint(0.5f, 0f, 1.7f));
        foreach (Good part in order.Select(c => parts[c - '0']))
            await hands.Step($"gift {part}", async () =>
            {
                Bags.Now.State.Things.RemoveAll(t => t.What == part);
                Bags.Now.Give(NightHands.Me, part);
                House.Now.Bring(NightHands.FreeAt(NightHands.Home, new Vector3(before.x, 0f, before.z)));
                await hands.Wait(0.6f);
                NightHands.LookAt(Shop.Now.transform.TransformPoint(0f, 1.5f, 0f));
                await hands.Wait(0.3f);
                int had = GeraldGrowth.Count(Shop.Now.State.Parts);
                float zoom = Crew.Now.View.fieldOfView;
                Shop.Now.GivePart(Bags.Now.Holds(NightHands.Me).Id);
                foreach (float at in new[] { 0.6f, 1.6f, 2.8f, 3.3f, 4.5f, 5.2f, 6.2f, 7.1f })
                {
                    await hands.Until($"{at} s", () => GeraldSenses.Clock - Shop.Now.State.GivenAt >= at, 9f);
                    hands.Shoot($"{part} {at:0.0}");
                    await hands.Frame();
                }
                await hands.Until("the end of it", () => !Shop.Now.IsGiving, 3f);
                await hands.Wait(0.3f);
                hands.Must(Shop.Now.Gerald.Growth.Stage == had + 1, $"stage {Shop.Now.Gerald.Growth.Stage}");
                hands.Must(NightHands.Mine.HasControl, "he cannot walk");
                hands.Must(Crew.Now.View.transform.localPosition.sqrMagnitude < 0.0001f && Mathf.Abs(Crew.Now.View.fieldOfView - zoom) < 0.1f, "his view is not his own again");
                hands.Must(!NightHands.Mine.GetComponentsInChildren<Renderer>().Any(r => r.forceRenderingOff), "something of him is still hidden");
                await hands.Wait(2f);
                hands.Shoot($"{part} after");
                return Lines.All[Shop.Now.State.Says].text;
            });
        await hands.Step("skipped", async () =>
        {
            (Shop.Now.State.Parts, Shop.Now.State.Gift, Shop.Now.State.GivenAt) = (1, Good.Brain, GeraldSenses.Clock);
            await hands.Wait(1f);
            Shop.Now.EndGift();
            await hands.Wait(0.2f);
            hands.Must(NightHands.Mine.HasControl && !Shop.Now.IsGiving && Shop.Now.Gerald.Growth.Stage == 1f, "it goes on");
            return "he is what he became";
        });
        await hands.Step("everything with all sixteen", async () =>
        {
            GeraldMoves he = Shop.Now.Gerald;
            GameObject thing = Shop.Now.Models[(int)Good.Bell];
            for (int have = 0; have < 16; have++)
            {
                Shop.Now.State.Parts = have;
                await hands.Wait(0.4f);
                foreach (Action act in new Action[] { he.Greet, () => he.Sold(thing, 8), () => he.Bought(thing), he.TooDear, he.Wave, he.Poked, he.Scared })
                {
                    act();
                    await hands.Wait(0.9f);
                    if (have is 0 or 4 or 6 or 14 or 15) hands.Shoot($"with {have}");
                    await hands.Wait(0.5f);
                }
                await hands.Until("him to come up", () => !he.IsDucked, 14f);
                hands.Must(he.Growth.Stage == GeraldGrowth.Count(have), $"stage {he.Growth.Stage} with {have}");
            }
            return "all of it";
        });
    });

    static int KeptParts()
    {
        NightSave.Game kept = NightSave.Kept;
        return JsonUtility.FromJson<ShopKept>(kept.Words[Array.IndexOf(kept.Names, ((IKept)Shop.Now).KeptName)]).Parts;
    }

    static Task ShutIt(NightHands hands) => hands.Step("the door shut", async () =>
    {
        await hands.Wait(1f);
        string State() => $"{NightHands.State.Phase}, number {NightHands.State.Number}, went out {NightHands.State.WentOut}, open {House.Now.IsDoorOpen(NightHands.Home, Night.Now.DoorOut)}, in {NightHands.Name(NightHands.Here)}, left {NightHands.State.Left:0.0}";
        string was = State();
        if (House.Now.IsDoorOpen(NightHands.Home, Night.Now.DoorOut)) House.Now.Open(NightHands.Home, Night.Now.DoorOut, false);
        for (int i = 0; i < 12 && NightHands.State.Phase != NightPhase.Home; i++) await hands.Wait(0.5f);
        hands.Must(NightHands.State.Phase == NightPhase.Home, $"{was}; after 6 s {State()}");
        return $"{was}; {State()}";
    });

    static Task GiveIt(NightHands hands, Good part) => hands.Step($"give {part}", async () =>
    {
        BagThing thing = Bags.Now.State.Things.Single(t => t.What == part);
        if (!thing.IsCarried) await hands.Take(thing.Id);
        Transform window = Shop.Now.transform;
        Vector3 before = House.Now.Rooms[NightHands.Home].transform.InverseTransformPoint(window.TransformPoint(0f, 0f, 1.5f));
        House.Now.Bring(NightHands.FreeAt(NightHands.Home, new Vector3(before.x, 0f, before.z)));
        await hands.Wait(0.8f);
        int had = GeraldGrowth.Count(Shop.Now.State.Parts);
        string said = await hands.Click(UnityEngine.Object.FindAnyObjectByType<GeraldFace>());
        await hands.Until("him to have it", () => Shop.Now.HasPart(part), 3f);
        hands.Must(!Bags.Now.State.Things.Exists(t => t.What == part), "it is also still in the castle");
        await hands.Wait(3f);
        hands.Shoot($"{part} given");
        await hands.Until("him to grow", () => Shop.Now.Gerald.Growth.Stage == had + 1, 12f);
        await hands.Wait(1f);
        hands.Shoot($"with {had + 1}");
        await hands.Wait(4f);
        return $"{said}; {Lines.All[Shop.Now.State.Says].text}";
    });

    static async Task<string> Play(string pictures, float seconds, Func<NightHands, Task> play)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        void Tell(string line) => File.AppendAllText(Log, line + "\n");
        KeepSave();
        var hands = new NightHands("Temp/Shots/" + pictures, seconds, Tell);
        try { await play(hands); }
        catch (TimeoutException) { Tell("STOPPED: not everything was tried"); }
        finally
        {
            hands.LetGo();
            GiveSaveBack();
        }
        Tell(hands.Wrongs == 0 ? "NIGHT OK" : $"NIGHT NOT OK: {hands.Wrongs} wrong");
        return "\n" + File.ReadAllText(Log);
    }

    // The game that the player kept himself stays his, also when an earlier trial was broken off.
    static string SaveKey => (string)(typeof(NightSave).GetField("Key", BindingFlags.Static | BindingFlags.NonPublic) ?? throw new Exception("NightSave has no Key any more: change TryNightLoop.")).GetRawConstantValue();

    static void KeepSave()
    {
        if (PlayerPrefs.HasKey(Backup)) return;
        PlayerPrefs.SetString(Backup, PlayerPrefs.GetString(SaveKey, ""));
        PlayerPrefs.Save();
    }

    static void GiveSaveBack()
    {
        string words = PlayerPrefs.GetString(Backup);
        if (words == "") PlayerPrefs.DeleteKey(SaveKey);
        else PlayerPrefs.SetString(SaveKey, words);
        PlayerPrefs.DeleteKey(Backup);
        PlayerPrefs.Save();
    }

    // ---- The steps

    static Task<bool> Begin(NightHands hands, bool hasHunter) => hands.Step("begin", async () =>
    {
        await hands.Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 40f);
        await hands.Wait(1f);
        // So that the rest can be tried in peace: he stays Away, and the cleaning lady puts nobody in her cart.
        Hunter.Now.enabled = Maid.Now.enabled = hasHunter;
        hands.Shoot("begin");
        NightState state = NightHands.State;
        hands.Must(state.Phase == NightPhase.Locked && !state.HasKey && state.Number == 1 && state.Money == 0, $"not a new game: {state.Phase}, night {state.Number}, {state.Money} coins");
        hands.Must(NightHands.Here == NightHands.Home, $"he begins in {NightHands.Name(NightHands.Here)}");
        await hands.ClickDoor(NightHands.Home, Night.Now.DoorOut);
        await hands.Wait(1f);
        hands.Must(!House.Now.IsDoorOpen(NightHands.Home, Night.Now.DoorOut), "the door opens without the key");
        // It keeps saying so for a while, also to whoever has the key by then.
        await hands.Until("the door to stop saying that it is locked", () => !Prompts.IsRefusal(House.Now.DoorOf(NightHands.Home, Night.Now.DoorOut).Prompt), 4f);
        return $"{(Speaker)NightHands.Me} in {NightHands.Name(NightHands.Here)}, door locked, order {string.Join(" ", state.Order)}, {Bags.Now.State.Things.Count} pieces of loot, vsync {QualitySettings.vSyncCount}, hunter {(hasHunter ? "on" : "off")}";
    });

    static async Task FindKey(NightHands hands)
    {
        await hands.Step("the twelve places of the key", async () =>
        {
            string said = "";
            foreach (KeySpot spot in UnityEngine.Object.FindAnyObjectByType<NightKey>().Spots)
            {
                try
                {
                    said += $"{spot.Number} {await hands.Click(spot)}, ";
                    await hands.Until($"place {spot.Number} to open", () => NightRules.Has(NightHands.State.Searched, spot.Number), 2f);
                    await hands.Wait(0.7f);
                    hands.Shoot($"place {spot.Number}");
                }
                catch (NightHands.Trouble e) { hands.Must(false, $"place {spot.Number}: {e.Message}"); }
            }
            await hands.Wait(0.7f);
            hands.Shoot("searched");
            return said;
        });
        // In each of them it has to be seen and to be in reach.
        await hands.Step("the key in each of the twelve", async () =>
        {
            var key = UnityEngine.Object.FindAnyObjectByType<NightKey>();
            int real = NightHands.State.KeyPlace;
            string said = "";
            foreach (KeySpot spot in key.Spots)
            {
                NightHands.State.KeyPlace = spot.Number;
                // It moves to its next place when it is seen again.
                key.Model.SetActive(false);
                await hands.Wait(0.3f);
                try { said += $"{spot.Number} {await hands.Click(key)}, "; }
                catch (NightHands.Trouble e) { hands.Must(false, $"key in place {spot.Number}: {e.Message}"); }
                NightHands.State.HasKey = false;
                await hands.Wait(0.3f);
                NightHands.LookAt(key.transform.position);
                await hands.Frame();
                hands.Shoot($"key {spot.Number}");
                await hands.Frame();
            }
            (NightHands.State.KeyPlace, NightHands.State.HasKey) = (real, false);
            key.Model.SetActive(false);
            await hands.Wait(0.3f);
            return said;
        });
        await hands.Step("the key", async () =>
        {
            await hands.Click(UnityEngine.Object.FindAnyObjectByType<NightKey>());
            await hands.Until("the key", () => NightHands.State.HasKey, 2f);
            return $"it lay in place {NightHands.State.KeyPlace}";
        });
        if (!NightHands.State.HasKey) await TakeKeyAtOnce(hands);
    }

    // The questions that the clicks ask, without walking.
    // It runs away first, see TryBehind. Here it is tired at once.
    static async Task Chase(NightHands hands, BagThing thing)
    {
        Bags.Now.Take(Bags.Now.ThingOf(thing.Id));
        BehindRun.Now.State.IsTired = true;
        for (int i = 0; i < 20 && Bags.Now.Held(NightHands.Me) != Good.Behind; i++)
        {
            await hands.Wait(1f);
            RoomSpot at = BehindRun.Now.State.At;
            House.Now.Bring(NightHands.FreeAt(at.Room, at.At + Vector3.forward));
            Bags.Now.Take(Bags.Now.ThingOf(thing.Id));
        }
        hands.Must(Bags.Now.Held(NightHands.Me) == Good.Behind, "it was never caught");
    }

    static Task<bool> TakeKeyAtOnce(NightHands hands) => hands.Step("the key without searching", async () =>
    {
        Night.Now.Look(NightHands.State.KeyPlace);
        Night.Now.TakeKey();
        await hands.Until("the key", () => NightHands.State.HasKey, 2f);
        return "asked for, not clicked";
    });

    static async Task Leave(NightHands hands)
    {
        if (await See(hands) || NightHands.State.Phase == NightPhase.Out) return;
        // Everything after this needs the clock to run.
        await hands.Step("the stare, with the door opened by the trial", async () =>
        {
            if (NightHands.State.Phase == NightPhase.Locked) House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
            await hands.Until("the clock to run", () => NightHands.State.Phase == NightPhase.Out, 10f);
            return $"he stands in {NightHands.Name(NightHands.Here)}";
        });
    }

    static Task<bool> See(NightHands hands) => hands.Step("door open and the stare", async () =>
    {
        await hands.ClickDoor(NightHands.Home, Night.Now.DoorOut);
        await hands.Until("the stare", () => NightHands.State.Phase == NightPhase.Stare, 3f);
        float begun = Time.realtimeSinceStartup;
        await hands.Wait(1.5f);
        hands.Shoot("stare");
        hands.Must(NightHands.Here == NightRing.Hall, $"he stands in {NightHands.Name(NightHands.Here)} during the stare");
        hands.Must(House.Now.Him.gameObject.activeInHierarchy, "the demon is not there");
        hands.Must(!NightHands.Mine.HasControl, "he can walk during the stare");
        await hands.Wait(2.5f);
        hands.Shoot("he leaves");
        await hands.Until("the clock to run", () => NightHands.State.Phase == NightPhase.Out, 7f);
        float took = Time.realtimeSinceStartup - begun;
        await hands.Wait(0.3f);
        hands.Must(NightHands.Mine.HasControl, "he cannot walk after the stare");
        hands.Must(NightHands.State.Left > Night.Length - 5f && NightHands.State.Left < Night.Length, $"{NightHands.State.Left:0} s left");
        return $"took {took:0.0} s, he stands at {NightHands.At.At:0.0} in {NightHands.Name(NightHands.Here)}, {NightHands.State.Left:0} s left";
    });

    // One thing that lies open, one that is shut in, and something for both arms.
    static async Task Collect(NightHands hands)
    {
        await Take(hands, "loot in sight", t => Goods.Of(t.What).Size != Size.Large && !NightHands.IsShutIn(t));
        await Take(hands, "loot that is shut in", t => Goods.Of(t.What).Size != Size.Large && NightHands.IsShutIn(t));
        await hands.Step("something large", async () =>
        {
            BagThing large = NightHands.Nearest(t => Goods.Of(t.What).Size == Size.Large);
            string how = "";
            if (large == null)
            {
                // Not every night has one in an open room.
                Bags.Now.Lay(Good.Bust, NightHands.Beside());
                (large, how) = (Bags.Now.State.Things.Last(), ", laid there by the trial");
                await hands.Wait(0.5f);
            }
            string name = await hands.Take(large.Id);
            await hands.Wait(0.7f);
            hands.Shoot("large");
            hands.Must(Bags.Now.IsLaden(NightHands.Me) && NightHands.Mine.HasArmsFull, "his arms are not full");
            hands.Must(NightHands.Mine.Heavy > 0.3f, $"it weighs nothing: {NightHands.Mine.Heavy:0.00}");
            return $"{name}{how} in {NightHands.Name(NightHands.Here)}, {NightHands.Mine.Heavy * 80f:0}% slower";
        });
    }

    static Task<bool> Take(NightHands hands, string name, Func<BagThing, bool> isRight) => hands.Step(name, async () =>
    {
        BagThing thing = NightHands.Nearest(isRight) ?? throw new NightHands.Trouble("there is none in any open room");
        string what = await hands.Take(thing.Id);
        hands.Shoot("took");
        return $"{what} in {NightHands.Name(NightHands.Here)}, has {string.Join(", ", NightHands.Mines.Select(t => t.What))}";
    });

    static async Task ComeHome(NightHands hands)
    {
        await hands.Step("home with it", async () =>
        {
            int had = NightHands.Mines.Count;
            float begun = Time.realtimeSinceStartup;
            await hands.Go(NightHands.Home);
            hands.Must(NightHands.Mines.Count == had, $"has {NightHands.Mines.Count} things left of {had}");
            hands.Shoot("home");
            return $"in {Time.realtimeSinceStartup - begun:0} s with {had} things, {NightHands.State.Left:0} s left";
        });
        if (NightHands.Here != NightHands.Home) House.Now.Bring(NightHands.Inside(NightHands.Home));
        await hands.Step("the door shut", async () =>
        {
            int number = NightHands.State.Number, had = NightHands.Mines.Count;
            string order = string.Join(" ", NightHands.State.Order);
            hands.Must(NightHands.State.Phase != NightPhase.Home, "the night was over before the door was shut");
            await hands.ClickDoor(NightHands.Home, Night.Now.DoorOut);
            await hands.Until("the night to be over", () => NightHands.State.Phase == NightPhase.Home, 4f);
            await hands.Wait(1f);
            hands.Must(NightHands.State.Number == number, $"night {NightHands.State.Number}");
            hands.Must(NightHands.Mines.Count == had, $"has {NightHands.Mines.Count} things left of {had}");
            hands.Must(NightSave.Has, "nothing was kept");
            return $"night {number} over, order {order} became {string.Join(" ", NightHands.State.Order)}";
        });
    }

    static async Task Trade(NightHands hands)
    {
        if (!Shop.Now.IsHere)
        {
            await hands.Step("Gerald is away", async () =>
            {
                int money = NightHands.State.Money;
                Shop.Now.Buy(Good.Torch);
                await hands.Wait(1f);
                hands.Must(NightHands.State.Money == money && !Bags.Now.Has(NightHands.Me, Good.Torch), "he sold something all the same");
                return "nothing is sold";
            });
            return;
        }
        await hands.Step("sell", async () =>
        {
            string sold = "";
            hands.Must(NightHands.Mines.Count > 0, "he has nothing to sell");
            // What fills the arms has to go first.
            foreach (int id in NightHands.Mines.OrderByDescending(t => t.Slot).Select(t => t.Id).ToArray())
            {
                bool isFirst = sold == "";
                sold += await hands.Sell(id) + ", ";
                if (isFirst) hands.Shoot("sold");
            }
            return $"{sold}{NightHands.State.Money} coins";
        });
        await hands.Step("buy a torch", async () =>
        {
            int price = Shop.PriceOf(Good.Torch);
            string how = "";
            if (NightHands.State.Money < price)
            {
                Night.Now.Earn(price);
                how = " with coins from the trial";
            }
            int before = NightHands.State.Money;
            Shop.Now.Buy(Good.Torch);
            await hands.Until("the coins to go", () => NightHands.State.Money == before - price, 3f);
            await hands.Until("the torch to be in a slot", () => Bags.Now.Has(NightHands.Me, Good.Torch), 2f);
            await hands.Wait(0.3f);
            hands.Shoot("bought");
            return $"bought{how}, {NightHands.State.Money} coins left; a game that stops now goes on with {NightSave.Kept.Money}";
        });
    }

    // Loot that nobody sold, by number: one put down with the key, two more laid in the bedroom.
    static readonly System.Collections.Generic.Dictionary<int, RoomSpot> left = new System.Collections.Generic.Dictionary<int, RoomSpot>();

    static async Task LeaveLoot(NightHands hands)
    {
        await hands.Step("loot left in the bedroom", async () =>
        {
            left.Clear();
            Bags.Now.Lay(Good.Cutlery, NightHands.FreeAt(NightHands.Home, new Vector3(-2f, 0f, 1f)));
            left.Add(Bags.Now.State.Last, default);
            Bags.Now.Lay(Good.Teapot, NightHands.FreeAt(NightHands.Home, new Vector3(2f, 0f, -1f)));
            left.Add(Bags.Now.State.Last, default);
            Bags.Now.Lay(Good.Doll, NightHands.Beside());
            int doll = Bags.Now.State.Last;
            left.Add(doll, default);
            await hands.Wait(0.5f);
            await hands.Take(doll);
            await hands.Push(Do.Slot1 + NightHands.Mines.First(t => t.Id == doll).Slot);
            await hands.Until("the doll in the hand", () => Bags.Now.Held(NightHands.Me) == Good.Doll, 2f);
            await hands.Push(Do.Put);
            await hands.Until("the doll to be put down", () => !Lies(doll).IsCarried, 2f);
            await hands.Wait(1f);
            foreach (int id in left.Keys.ToArray()) left[id] = Lies(id).At;
            hands.Shoot("left");
            return string.Join(", ", left.Select(l => $"{Lies(l.Key).What} at {l.Value.At:0.00}"));
        });
    }

    static BagThing Lies(int id) => Bags.Now.State.Things.FirstOrDefault(t => t.Id == id) ?? throw new NightHands.Trouble($"thing {id} is gone");

    // With the room empty for a while: then nobody sees anything move.
    static async Task StillThere(NightHands hands, string when)
    {
        await hands.Step("the loot lies where it was, " + when, async () =>
        {
            if (NightHands.Here == NightHands.Home) await hands.Go(NightRing.Hall);
            await hands.Wait(1.5f);
            foreach ((int id, RoomSpot at) in left)
            {
                RoomSpot now = Lies(id).At;
                hands.Must(now.Room == at.Room && now.At == at.At && now.Turn == at.Turn, $"{Lies(id).What} lies at {now.At:0.00} in {NightHands.Name(now.Room)} instead of {at.At:0.00}");
                Vector3 seen = Bags.Now.ThingOf(id).transform.localPosition;
                hands.Must((seen - at.At).magnitude < 0.01f, $"{Lies(id).What} is shown at {seen:0.00} instead of {at.At:0.00}");
            }
            return $"{left.Count} pieces, night {NightHands.State.Number}";
        });
    }

    // Old: the numbers of the night before. None of those may still lie there.
    static async Task<int[]> CountLoot(NightHands hands, int[] old)
    {
        int[] ids = old;
        await hands.Step("loot in every room", async () =>
        {
            await hands.Until("the clock to run", () => NightHands.State.Phase == NightPhase.Out, 10f);
            await hands.Wait(0.5f);
            BagThing[] laid = Bags.Now.State.Things.Where(t => Goods.IsLoot(t.What) && t.Place != 0).ToArray();
            ids = laid.Select(t => t.Id).ToArray();
            var rooms = Enumerable.Range(0, House.Now.Rooms.Length).Where(r => House.Now.Rooms[r] != null && LootSpawn.Rooms.ContainsKey(NightHands.Name(r)) && NightRing.IsThere(NightHands.State.Order, r)).Select(r => (name: NightHands.Name(r), count: laid.Count(t => t.At.Room == r))).ToArray();
            foreach ((string name, int count) in rooms) hands.Must(count >= 2, $"only {count} in {name}");
            int stayed = ids.Intersect(old).Count();
            hands.Must(stayed == 0, $"{stayed} pieces of the night before still lie there");
            return $"night {NightHands.State.Number}, {NightHands.State.Event}, {laid.Length} pieces in {rooms.Length} rooms, {laid.Count(NightHands.IsShutIn)} behind something that shuts, message {JsonUtility.ToJson(Bags.Now.State).Length / 1024f:0.0} kB: {string.Join(", ", rooms.Select(r => $"{r.name} {r.count}"))}";
        });
        return ids;
    }

    // The smallest piece that can be seen from near and from six metres.
    static Task<bool> SeeFocus(NightHands hands) => hands.Step("focus", async () =>
    {
        foreach (BagThing thing in Bags.Now.State.Things.Where(t => Goods.IsLoot(t.What) && t.Place != 0 && !NightHands.IsShutIn(t)).OrderBy(t => Goods.Of(t.What).Size).ToArray())
        {
            if (!SeenFrom(thing, 2f, out RoomSpot near) || !SeenFrom(thing, 6f, out RoomSpot far)) continue;
            await LookFrom(hands, thing, near);
            hands.Shoot("plain");
            await hands.Wait(0.3f);
            await Focused(hands, "focus");
            await LookFrom(hands, thing, far);
            await Focused(hands, "focus from 6 m");
            return $"{Goods.Of(thing.What).Name} in {NightHands.Name(thing.At.Room)}";
        }
        throw new NightHands.Trouble("no piece can be seen from 2 and from 6 m");
    });

    static async Task LookFrom(NightHands hands, BagThing thing, RoomSpot from)
    {
        House.Now.Bring(from);
        await hands.Wait(1.5f);
        NightHands.LookAt(Bags.Now.ThingOf(thing.Id).Box.center);
        await hands.Wait(0.3f);
    }

    static async Task Focused(NightHands hands, string picture)
    {
        await hands.Down(Do.Focus);
        await hands.Wait(0.8f);
        hands.Must(LootGlow.Strength == 1f, $"focus at {LootGlow.Strength:0.00}");
        hands.Shoot(picture);
        await hands.Wait(0.3f);
        await hands.Up();
    }

    // Floor so far away on the ground, with nothing between his eyes and the thing.
    static bool SeenFrom(BagThing thing, float metres, out RoomSpot from)
    {
        from = default;
        Vector3 place = House.Now.World(thing.At) + Vector3.up * 0.05f;
        for (int i = 0; i < 32; i++)
        {
            Vector3 foot = thing.At.At + Quaternion.Euler(0f, i * 11.25f, 0f) * Vector3.forward * metres;
            if (!House.Now.Ground(thing.At.Room).Stands(new Vector3(foot.x, 0f, foot.z), 0.35f, out Vector3 floor)) continue;
            from = new RoomSpot(thing.At.Room, floor);
            Vector3 eye = House.Now.World(from) + Vector3.up * NightHands.Mine.EyeHeight, way = place - eye;
            if (!Bags.Hits(eye, way.normalized, way.magnitude - 0.15f, out _)) return true;
        }
        return false;
    }

    static async Task NextNight(NightHands hands)
    {
        await hands.Step("the next night", async () =>
        {
            int number = NightHands.State.Number;
            if (NightHands.State.Phase != NightPhase.Home) throw new NightHands.Trouble($"night {number} began already: {NightHands.State.Phase}");
            await hands.ClickDoor(NightHands.Home, Night.Now.DoorOut);
            await hands.Until("the clock to run", () => NightHands.State.Phase == NightPhase.Out, 3f);
            await hands.Go(NightRing.Hall);
            hands.Shoot("next night");
            int loot = Bags.Now.State.Things.Count(t => Goods.IsLoot(t.What) && t.At.Room != NightHands.Home);
            hands.Must(NightHands.State.Number == number + 1, $"night {NightHands.State.Number}");
            hands.Must(loot > 0, "there is no new loot");
            return $"night {NightHands.State.Number}, {NightHands.State.Left:0} s left, {loot} new pieces of loot";
        });
        await hands.Step("a room of the new order", async () =>
        {
            int room = NightHands.State.Order.Select(j => NightRing.RoomOf(NightRing.Own(j))).First(r => House.Now.Way(NightHands.Here, r).Count > 0);
            await hands.Go(room);
            return $"{NightHands.Name(room)}, {await hands.LookAround("new order")}";
        });
    }

    // Alone on a hook the night goes on: he gets himself loose and goes home. With the hunter himself: Hunted.
    static async Task GetCaught(NightHands hands)
    {
        await hands.Step("caught, alone", async () =>
        {
            string where = NightHands.Name(NightHands.Here);
            Bags.Now.DropAll(NightHands.Me);
            await hands.Wait(1f);
            int money = NightHands.State.Money;
            Night.Now.Tie(NightHands.Me);
            hands.Must(NightTied.Now.HookOf(NightHands.Me).Room != NightHands.Here, "his hook is in the room where he was caught");
            string told = await AfterCatch(hands, $"without the hunter, in {where}, loose after {await GetLoose(hands):0.0} s");
            hands.Must(NightHands.State.Money == money && NightHands.State.Dead == 0, $"{NightHands.State.Money} coins and not {money}, dead {NightHands.State.Dead}");
            return told;
        });
        if (NightHands.Here != NightHands.Home) House.Now.Bring(NightHands.Inside(NightHands.Home));
    }

    static async Task<float> GetLoose(NightHands hands)
    {
        await hands.Wait(4f);
        hands.Shoot("hangs");
        hands.Must(NightHands.State.Phase == NightPhase.Out, $"{NightHands.State.Phase}: the night has to go on");
        float took = await hands.PullLoose();
        await hands.Until("him to stand on his feet", () => NightHands.Mine.HasControl && !NightHands.Mine.IsTied, 6f);
        House.Now.Bring(NightHands.Inside(NightHands.Home));
        House.Now.Open(NightHands.Home, Night.Now.DoorOut, false);
        return took;
    }

    static async Task<string> AfterCatch(NightHands hands, string how)
    {
        await hands.Until("the night to be over", () => NightHands.State.Phase == NightPhase.Home, 6f);
        await hands.Wait(1.5f);
        hands.Shoot("caught");
        hands.Must(NightHands.Here == NightHands.Home, $"the night is over and he still stands in {NightHands.Name(NightHands.Here)}, not in his bedroom");
        hands.Must(NightHands.State.Tied == 0 && !NightHands.Mine.IsTied, "still tied after the night");
        hands.Must(NightHands.Mine.HasControl && NightHands.Mine.Seated == 0f, "he cannot walk after the night");
        hands.Must(!House.Now.IsDoorOpen(NightHands.Home, Night.Now.DoorOut), "the door of the bedroom is open");
        hands.Must(NightHands.Mines.Count == 0, "he still has what he carried");
        return $"{how}, night {NightHands.State.Number} over, {NightHands.State.Money} coins";
    }

    static async Task GoOn(NightHands hands)
    {
        int number = NightHands.State.Number, money = NightHands.State.Money;
        (bool[] opened, int[] order) = (NightHands.State.Opened, NightHands.State.Order);
        int[] tools = Tools();
        bool isInMenu = await hands.Step("to the menu", async () =>
        {
            Session.Home();
            await hands.Until("the menu", () => SceneManager.GetActiveScene().name == Session.Menu && !Passage.IsUnderWay, 60f);
            await hands.Wait(1f);
            hands.Shoot("menu");
            return "there";
        });
        if (!isInMenu) return;
        await hands.Step("continue", async () =>
        {
            var menu = UnityEngine.Object.FindAnyObjectByType<Menu>();
            MenuPlank plank = menu.Planks.First(p => p.What == Choice.Continue);
            hands.Must(plank.gameObject.activeSelf, "there is no CONTINUE in the menu");
            // Private: what the menu does with the board that is clicked.
            (typeof(Menu).GetMethod("Use", BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new Exception("Menu has no Use any more: change TryNightLoop.")).Invoke(menu, new object[] { plank });
            await hands.Until("the scene Night", () => SceneManager.GetActiveScene().name == NightSave.Scene && NightHands.IsPlaying, 60f);
            await hands.Wait(1f);
            Hunter.Now.enabled = false;
            hands.Shoot("continue");
            NightState state = NightHands.State;
            hands.Must(state.Phase == NightPhase.Home && NightHands.Here == NightHands.Home, $"{state.Phase} in {NightHands.Name(NightHands.Here)}");
            hands.Must(state.Number == number && state.Money == money && state.Opened.SequenceEqual(opened) && state.Order.SequenceEqual(order), $"night {state.Number}, {state.Money} coins, rooms {string.Join(" ", NightRooms.NamesOf(state.Opened))} instead of night {number}, {money} coins, rooms {string.Join(" ", NightRooms.NamesOf(opened))}, or another castle");
            hands.Must(tools.SequenceEqual(Tools()), $"{Tools().Length} things of Gerald instead of {tools.Length}");
            return $"night {state.Number}, {state.Money} coins, {Tools().Length} things of Gerald";
        });
        await hands.Step("and the night after", async () =>
        {
            await hands.ClickDoor(NightHands.Home, Night.Now.DoorOut);
            await hands.Until("the clock to run", () => NightHands.State.Phase == NightPhase.Out, 3f);
            hands.Must(NightHands.State.Number == number + 1, $"night {NightHands.State.Number} after night {number}");
            return $"night {NightHands.State.Number}";
        });
    }

    static int[] Tools() => Bags.Now.State.Things.Where(t => !Goods.IsLoot(t.What)).Select(t => (int)t.What).OrderBy(t => t).ToArray();

    // ---- With the real hunter

    static bool HasMe => Hunter.Now.HoldsMe;

    static async Task MeetHim(NightHands hands)
    {
        bool isReal = await hands.Step("he is there", async () =>
        {
            await hands.Until("the hunter to do something (a stand-in never does)", () => Hunter.Now.State.Mood != HunterMood.Away, 3f);
            return $"{Hunter.Now.State.Mood} in {NightHands.Name(Hunter.Now.State.At.Room)}";
        });
        if (!isReal) return;
        await hands.Step("something in the hands", async () =>
        {
            // Laid there by the trial, to see that it falls when he is taken.
            Bags.Now.Lay(Good.Doll, NightHands.Beside());
            await hands.Wait(0.5f);
            return await hands.Take(Bags.Now.State.Things.Last().Id);
        });
        bool isTaken = await hands.Step("taken", async () =>
        {
            const float Longest = 200f, Calm = 45f;
            string seen = "";
            HunterMood last = HunterMood.Away;
            float begun = Time.realtimeSinceStartup;
            float Since() => Time.realtimeSinceStartup - begun;
            while (!HasMe && Since() < Longest)
            {
                HunterState him = Hunter.Now.State;
                if (him.Mood != last) seen += $" {(last = him.Mood)} {Since():0} s,";
                try
                {
                    // In the first 45 s he takes nobody. Then up to him, from room to room.
                    if (Since() < Calm || NightHands.Here == him.At.Room && (NightHands.At.At - him.At.At).magnitude < 2f) await hands.Frame();
                    else if (NightHands.Here != him.At.Room) await hands.Go(him.At.Room);
                    else await hands.WalkTo(him.At, 1.5f);
                }
                catch (NightHands.Trouble e)
                {
                    if (!HasMe) seen += $" ({e.Message})";
                    await hands.Frame();
                }
            }
            if (!HasMe) throw new NightHands.Trouble($"not in {Longest} s:{seen}");
            return $"after {Since():0} s in {NightHands.Name(NightHands.Here)}:{seen}";
        });
        if (!isTaken) return;
        await hands.Step("the scare, the ride, loose and home", async () =>
        {
            float begun = Time.realtimeSinceStartup;
            // Silence, scream, over you, black, and the floor that goes by.
            foreach (float moment in new[] { 0.5f, 1f, 1.4f, 1.9f, 4f, 6.5f })
            {
                while (Time.realtimeSinceStartup - begun < moment) await hands.Frame();
                hands.Shoot($"scare {moment * 10f:00}");
                hands.Must(HasMe, $"let go after {moment} s");
            }
            hands.Must(NightHands.Mines.Count == 0, "he still has what he carried");
            await hands.Until("him to hang", () => Night.Now.IsTied(NightHands.Me), 40f);
            float took = Time.realtimeSinceStartup - begun;
            Hunter.Now.Daze(60f);
            return await AfterCatch(hands, $"dragged for {took:0.0} s, loose after {await GetLoose(hands):0.0} s");
        });
    }
}
