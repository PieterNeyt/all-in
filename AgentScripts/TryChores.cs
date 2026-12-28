using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

// Plays the tasks of the night in the scene Night: the board for one to four, a part brought home, a part left behind, keeping, and the deal of many nights.
// bash AgentScripts/trial.sh Night TryChores TryChores.Run "[300]" 400. Output: Temp/Shots/chores.txt and chores_*.png
public static class TryChores
{
    const string Log = "Temp/Shots/chores.txt";
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    static ChoresState Now => Chores.Now.State;
    static List<int> Playing => (List<int>)typeof(Crew).GetField("playing", Hidden).GetValue(Crew.Now);
    static readonly Vector2 LostBasketHalf = new Vector2(0.5f, 0.32f);
    static object Call(string name, params object[] with) => typeof(Chores).GetMethod(name, Hidden).Invoke(Chores.Now, with);

    // What the porter does with a proof, on the spot. TryPorter plays him himself.
    static void Trade(int proof, RoomSpot at) => Chores.Now.Give(Chores.Now.TakeProof(NightHands.Thing(proof)), at);

    public static async Task<string> Run(float seconds)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        void Tell(string line) => File.AppendAllText(Log, line + "\n");
        string key = (string)typeof(NightSave).GetField("Key", BindingFlags.Static | BindingFlags.NonPublic).GetRawConstantValue(), kept = PlayerPrefs.GetString(key, "");
        var hands = new NightHands("Temp/Shots/chores_", seconds, Tell);
        try { await Play(hands); }
        catch (TimeoutException) { Tell("STOPPED: not everything was tried"); }
        finally
        {
            hands.LetGo();
            if (kept == "") PlayerPrefs.DeleteKey(key);
            else PlayerPrefs.SetString(key, kept);
            PlayerPrefs.Save();
        }
        Tell(hands.Wrongs == 0 ? "CHORES OK" : $"CHORES NOT OK: {hands.Wrongs} wrong");
        return "\n" + File.ReadAllText(Log);
    }

    static string Deals => string.Join(", ", Now.Tonight.Select(d => $"{ChoreWords.NameOf(d.Room)} for {d.People} gives {d.Gift} {d.With}"));

    static async Task See(NightHands hands, string name, Vector3 from)
    {
        House.Now.Bring(new RoomSpot(NightHands.Home, from, 0f));
        await hands.Wait(0.7f);
        Transform board = UnityEngine.Object.FindAnyObjectByType<TaskBoard>().transform;
        for (int i = 0; i < 4; i++)
        {
            NightHands.LookAt(board.TransformPoint(0f, 1.6f, -0.8f));
            await hands.Frame();
        }
        hands.Shoot(name);
        await hands.Frame();
        await hands.Frame();
    }

    static async Task Play(NightHands hands)
    {
        for (float t = Time.realtimeSinceStartup + 40f; !NightHands.IsPlaying;)
        {
            if (Time.realtimeSinceStartup > t) throw new TimeoutException("the game does not begin");
            await Task.Yield();
        }
        Hunter.Now.enabled = false;
        int me = NightHands.Me;
        await hands.Wait(3f);
        await hands.Step("the first deal, alone", async () =>
        {
            hands.Must(Now.Tonight.Count == 1 && !Now.Tonight[0].IsTogether && Now.Tonight[0].IsBomb && Now.Night == 1, "it is not one solo task of night 1 for a part");
            await See(hands, "one", new Vector3(-1.6f, 0f, -0.55f));
            await See(hands, "one from the bed", new Vector3(0.6f, 0f, 0.6f));
            return Deals;
        });
        await hands.Step("four players", async () =>
        {
            Playing.Clear();
            Playing.AddRange(new[] { 0, 1, 2, 3 });
            await hands.Wait(0.3f);
            hands.Must(ChoreRules.People(Now.Tonight) == 4 && Now.Tonight.Select(d => d.Room).Distinct().Count() == Now.Tonight.Count, "not work for four in rooms of their own");
            await See(hands, "four", new Vector3(-1.6f, 0f, -0.55f));
            await See(hands, "four from the bed", new Vector3(0.6f, 0f, 0.6f));
            await See(hands, "four near", new Vector3(-3.6f, 0f, -0.9f));
            NightHands.State.Dead |= 1 << 2;
            NightHands.State.Hook[3] = 0;
            NightHands.State.Tied |= 1 << 3;
            Now.Tonight[0].Done = 1f;
            await See(hands, "four done dead caught", new Vector3(-1.9f, 0f, -0.55f));
            Now.Tonight[0].Done = 0f;
            (NightHands.State.Dead, NightHands.State.Tied) = (0, 0);
            return Deals;
        });
        await hands.Step("three and two players", async () =>
        {
            Playing.Remove(3);
            await hands.Wait(0.3f);
            await See(hands, "three", new Vector3(-1.6f, 0f, -0.55f));
            Playing.Remove(2);
            await hands.Wait(0.3f);
            hands.Must(ChoreRules.People(Now.Tonight) == 2, $"work for {ChoreRules.People(Now.Tonight)} for two");
            await See(hands, "two", new Vector3(-1.6f, 0f, -0.55f));
            return Deals;
        });
        await hands.Step("the deal of 400 nights", async () =>
        {
            string before = JsonUtility.ToJson(Now);
            NightState night = NightHands.State;
            (bool[] opened, int number) = (night.Opened, night.Number);
            int together = 0, all = 0;
            for (int i = 0; i < 400; i++)
            {
                Playing.Clear();
                Playing.AddRange(Enumerable.Range(0, 1 + i % 4));
                night.Opened = i < 200 ? opened : NightRooms.Every;
                night.Number = 100 + i;
                List<int> last = Now.Tonight.ConvertAll(d => d.Task);
                Call("Decide");
                hands.Must(ChoreRules.People(Now.Tonight) == Playing.Count && Now.Tonight.Count(d => d.IsBomb) is 1 or 2, $"night {i}: {Deals} for {Playing.Count}");
                hands.Must(!Now.Tonight.Exists(d => last.Contains(d.Task)), $"night {i}: a task of the night before");
                hands.Must(Now.Tonight.TrueForAll(d => NightRing.IsOpened(night.Opened, d.Room) && (d.Room == NightRing.Hall || House.Now.Way(NightRing.Hall, d.Room).Count > 0)), $"night {i}: behind a lock");
                hands.Must(Now.Tonight.Count(d => d.IsTogether) <= Playing.Count / 2, $"night {i}: too many for two");
                (together, all) = (together + Now.Tonight.Count(d => d.IsTogether), all + Now.Tonight.Count);
            }
            Playing.Clear();
            Playing.Add(me);
            Now.Before.Clear();
            Now.Tonight.Clear();
            var solo = new HashSet<int>();
            int alone = UnityEngine.Object.FindObjectsByType<Chore>(FindObjectsInactive.Include).Count(c => !c.IsTogether && NightRing.IsThere(night.Order, c.Room));
            for (int i = 0; i < alone; i++)
            {
                night.Number = 600 + i;
                Call("Decide");
                hands.Must(solo.Add(Now.Tonight[0].Task), $"task {Now.Tonight[0].Task} is back after {i} of {alone}");
            }
            Playing.Clear();
            Playing.AddRange(new[] { 0, 1, 2, 3 });
            (night.Opened, night.Number) = (NightRooms.Every, 900);
            Call("Decide");
            night.Phase = NightPhase.Out;
            for (int left = 3; left > 0; left--)
            {
                Playing.RemoveAt(left);
                Call("Decide");
                hands.Must(ChoreRules.People(Now.Tonight) == left && Now.Tonight.Exists(d => d.IsBomb), $"somebody left, and for {left} there is {Deals}");
            }
            (night.Phase, night.Opened, night.Number) = (NightPhase.Locked, opened, number);
            Chores.Now.GiveBack(before);
            Playing.Clear();
            Playing.Add(me);
            await hands.Wait(0.3f);
            return $"{together} of {all} together; back to {Deals}";
        });
        NightHands.State.HasKey = true;
        House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
        await hands.Until("the clock to run", () => NightHands.State.Phase == NightPhase.Out, 14f);
        int id = 0;
        await hands.Step("the task", async () =>
        {
            ChoreDeal deal = Now.Tonight[0];
            Chore chore = Chores.Now.ChoreOf(deal.Task);
            Chores.Now.Work(deal.Task, 10f);
            await hands.Wait(0.3f);
            float half = Chores.Now.Progress(deal.Task);
            await hands.Wait(1f);
            hands.Must(half > 0.2f && Mathf.Approximately(half, Chores.Now.Progress(deal.Task)), $"progress {half} did not stay");
            House.Now.Bring(new RoomSpot(deal.Room, House.Now.Rooms[deal.Room].transform.InverseTransformPoint(chore.Drop.position) + Vector3.forward * 0.1f, 0f));
            await hands.Wait(0.5f);
            for (int i = 0; i < 40 && !Chores.Now.IsDone(deal.Task); i++)
            {
                Chores.Now.Work(deal.Task, Chores.Long / 32f);
                await hands.Frame();
            }
            hands.Must(Chores.Now.IsDone(deal.Task) && Now.Loose.Count == 1, "not done");
            hands.Must(NightHands.Thing(Now.Loose[0].Thing).What == Good.Proof, "no luggage");
            Trade(Now.Loose[0].Thing, new RoomSpot(deal.Room, House.Now.Rooms[deal.Room].transform.InverseTransformPoint(chore.Drop.position), 0f));
            hands.Must(Now.Loose.Count == 1, "he gives nothing for it");
            id = Now.Loose[0].Thing;
            House.Now.Bring(NightHands.FreeAt(deal.Room, House.Now.Rooms[deal.Room].transform.InverseTransformPoint(chore.Drop.position) + new Vector3(0f, 0f, 1.2f)));
            await hands.Wait(0.5f);
            Vector3 there = UnityEngine.Object.FindObjectsByType<LootThing>().First(t => t.Id == id).transform.position;
            for (int i = 0; i < 3; i++) { NightHands.LookAt(there); await hands.Frame(); }
            hands.Shoot("part on the floor");
            string words = await hands.Take(id);
            await hands.Wait(0.8f);
            hands.Shoot("part in the arms");
            hands.Must(Bags.Now.Held(me) == Good.BombPart && Bags.Now.IsLaden(me), $"holds {Bags.Now.Held(me)}");
            return $"{words}, {ChoreWords.NameOf(deal.Room)}";
        });
        await hands.Step("home and on the bomb", async () =>
        {
            await hands.Go(NightHands.Home);
            var bomb = UnityEngine.Object.FindAnyObjectByType<BombPlace>();
            string words = await hands.Click(bomb);
            await hands.Until("the part on the bomb", () => Now.Parts == 1, 2f);
            hands.Must(Now.Loose.Count == 0 && NightHands.Thing(id) == null, "the part is still there");
            await See(hands, "after one part", new Vector3(-1.6f, 0f, -0.55f));
            return $"\"{words}\", then \"{Prompts.Words(bomb.Prompt)}\"";
        });
        await hands.Step("the other gifts", async () =>
        {
            ChoreDeal deal = Now.Tonight[0];
            int money = NightHands.State.Money, things = Bags.Now.State.Things.Count(t => t.What == Good.Horn), locked = Locks.All.First(k => !Night.Now.IsOpened(k.Room)).Room;
            foreach ((ChoreGift gift, int with) in new[] { (ChoreGift.Coins, ChoreRules.Coins), (ChoreGift.Thing, (int)Good.Horn), (ChoreGift.Door, locked), (ChoreGift.Calm, 0) })
            {
                (deal.Gift, deal.With) = (gift, with);
                Call("Finish", deal);
                Trade(Now.Loose[^1].Thing, new RoomSpot(NightRing.Hall, new Vector3(0f, 0f, 2f), 0f));
                await hands.Wait(0.2f);
            }
            hands.Must(NightHands.State.Money == money + ChoreRules.Coins, "no coins");
            hands.Must(Bags.Now.State.Things.Count(t => t.What == Good.Horn) == things + 1, "no horn");
            hands.Must(Night.Now.IsOpened(locked), "still locked");
            float danger = 1f - NightHands.State.Left / Night.Length;
            hands.Must(NightHands.State.IsCalm && Night.Now.Danger <= Mathf.Max(0f, danger - 0.19f), "he is not calmer");
            return $"danger {danger:0.00} is {Night.Now.Danger:0.00}";
        });
        await hands.Step("a part that stays out three nights", async () =>
        {
            ChoreDeal deal = Now.Tonight[0];
            int from = Now.Night;
            Chores.Now.Give(new LoosePart { Task = deal.Task, Night = from, Gift = ChoreGift.Part }, new RoomSpot(NightRing.Hall, new Vector3(0f, 0f, 2f), 0f));
            int part = Now.Loose[0].Thing;
            // Somebody carried it as far as another room.
            RoomSpot left = NightHands.Inside(NightRing.Clock);
            NightHands.Thing(part).At = left;
            hands.Must(Chores.Now.PartRooms.SequenceEqual(new[] { NightRing.Clock }), "the list does not name its room");
            House.Now.Bring(NightHands.FreeAt(NightRing.Clock, left.At + new Vector3(0f, 0f, 1f)));
            int ticks = 0;
            for (float until = Time.time + 3f; Time.time < until;)
            {
                if (UnityEngine.Object.FindObjectsByType<AudioSource>().Any(a => a.isPlaying && a.clip != null && a.clip.name.StartsWith("Fuse ticks") && a.volume > 0f)) ticks++;
                await hands.Frame();
            }
            hands.Must(ticks > 0, "it does not tick");
            for (int night = from + 1; night <= from + 3; night++)
            {
                Call("Begin", night);
                BagThing now = NightHands.Thing(part);
                hands.Must(now.At.Room == (night < from + 3 ? NightRing.Clock : NightRing.Hall), $"in night {night} it lies in {ChoreWords.NameOf(now.At.Room)}");
            }
            Transform basket = LostBasket.Now.transform;
            House.Now.Bring(NightHands.FreeAt(NightRing.Hall, House.Now.Rooms[NightRing.Hall].transform.InverseTransformPoint(basket.TransformPoint(0f, 0f, 1.3f))));
            await hands.Wait(1f);
            for (int i = 0; i < 3; i++) { NightHands.LookAt(basket.position + Vector3.up * 0.35f); await hands.Frame(); }
            hands.Shoot("part in the basket");
            await hands.Frame();
            string words = await hands.Take(part);
            await hands.Wait(0.8f);
            for (int i = 0; i < 3; i++) { NightHands.LookAt(basket.position + Vector3.up * 0.35f); await hands.Frame(); }
            hands.Shoot("the basket");
            await hands.Push(Do.Put);
            await hands.Until("it to lie down", () => !NightHands.Thing(part).IsCarried, 2f);
            Vector3 at = basket.InverseTransformPoint(House.Now.World(NightHands.Thing(part).At));
            hands.Must(Mathf.Abs(at.x) > LostBasketHalf.x || Mathf.Abs(at.z) > LostBasketHalf.y, "somebody can lay it in the basket");
            await hands.Go(NightHands.Home);
            NightHands.State.WentOut = true;
            House.Now.Open(NightHands.Home, Night.Now.DoorOut, false);
            await hands.Until("the night to be over", () => NightHands.State.Phase == NightPhase.Home, 6f);
            await hands.Wait(0.5f);
            hands.Must(Now.Night == NightHands.State.Number + 1 && Now.Tonight.Count == 1 && Now.Tonight[0].IsBomb, "no new deal");
            hands.Must(Night.Length == 480f && NightHands.State.Left == 480f && !NightHands.State.IsCalm, $"the second night is {Night.Length} s");
            return $"{words}; {Deals}";
        });
        await hands.Step("kept and given back", async () =>
        {
            Night.Now.Keep();
            string words = JsonUtility.ToJson(Now);
            NightSave.Game game = NightSave.Kept;
            int at = Array.IndexOf(game.Names, "chores");
            hands.Must(at >= 0 && game.Words[at] == words, "not kept");
            Now.Parts = 5;
            NightSave.GiveBack();
            await hands.Wait(0.3f);
            hands.Must(JsonUtility.ToJson(Now) == words, "something else came back");
            hands.Must(NightHands.Thing(Now.Loose[0].Thing)?.What == Good.BombPart, "the loose part is not the kept one");
            // A game of before the tasks.
            game.Names[at] = "nobody";
            PlayerPrefs.SetString((string)typeof(NightSave).GetField("Key", BindingFlags.Static | BindingFlags.NonPublic).GetRawConstantValue(), JsonUtility.ToJson(game));
            Chores.Now.State = new ChoresState();
            NightSave.GiveBack();
            await hands.Wait(0.3f);
            hands.Must(Now.Tonight.Count == 1 && Now.Parts == 0 && Now.Night == NightHands.State.Number + 1, "an old game has no tasks");
            return Deals;
        });
        await hands.Step("as many parts as it needs", async () =>
        {
            Now.Parts = Chores.Needed;
            await hands.Wait(0.3f);
            await See(hands, "finished", new Vector3(-1.6f, 0f, -0.55f));
            return $"{Now.Parts} of {Chores.Needed}";
        });
    }
}
