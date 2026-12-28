#if ALLIN_TOUR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

// Only in the test build: AgentScripts/night-cases.sh. One whole night with a host and a guest, and then eight things that can go wrong between two computers, each with the guest and with the host in trouble.
// Every case ends with a line CASE on both: OK or WRONG, with what the host and the guest each saw. When one of them is wrong both make a picture.
// Inside a case nobody may call Swap: when one of them fails halfway the two would not count the same any more. There they wait with Heard and Signed.
public static partial class NightTour
{
    const float LongestCases = 2300f, FastCart = 4f, SlowCart = 1f, NightLong = 400f;
    const int TourRooms = 10;

    enum Trap { Duct, Cart, Cupboard, Hook, Task }
    enum Quits { Cart, Dragged, Hangs, Dead }

    static readonly List<string> verdicts = new List<string>();
    static DuctState Dug => Ducts.Now.State;
    static MaidState Her => Maid.Now.State;
    static bool IsMe(int body) => body == me;
    static string Role(int body) => body == Host ? "host" : "guest";

    // CASES="0 5" plays only those; 0 is the whole night.
    static bool Wants(int number)
    {
        string wanted = Environment.GetEnvironmentVariable("CASES");
        return string.IsNullOrEmpty(wanted) || wanted.Split(' ').Contains(number.ToString());
    }

    // -cases host|guest folder
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void BeginCases() => Run("-cases", LongestCases, PlayCases);

    static async Task PlayCases()
    {
        await Both("on the network", Connect, () => Session.IsTogether && NetPlayer.Everybody.Count == 2);
        await Both("in the bedroom", Arrive, () => NightHands.IsPlaying && Crew.Now.Playing.Count == 2);
        if (Wants(0)) await WholeNight();
        int[] victims = { Guest, Host };
        if (Wants(1))
            foreach (int victim in victims)
            {
                await Trial($"1 {Role(victim)} through a duct into a cupboard and pulled out by the maid", true, () => ThroughToMaid(victim));
                await Trial($"1 {Role(victim)} through a duct into a cupboard and taken by the demon", true, () => ThroughToDemon(victim));
            }
        if (Wants(2)) foreach (int victim in victims) await Trial($"2 {Role(victim)} crawls into a grate before her", false, () => CrawlsAway(victim));
        if (Wants(3)) foreach (int victim in victims) await Trial($"3 {Role(victim)} in the cart to a hook, and loose", null, () => DrivenToHook(victim));
        if (Wants(4))
            foreach (int victim in victims)
            {
                await Trial($"4 {Role(victim)} slips, is grabbed and is pulled out", null, () => SlipsAndGrabbed(victim, true));
                await Trial($"4 {Role(victim)} slips, is grabbed and rocks himself loose", null, () => SlipsAndGrabbed(victim, false));
            }
        if (Wants(5))
            foreach (Trap trap in (Trap[])Enum.GetValues(typeof(Trap)))
                foreach (int victim in victims) await Trial($"5 one o'clock with the {Role(victim)} in {trap}", trap == Trap.Duct ? false : null, () => OneOClockIn(trap, victim));
        if (Wants(8)) foreach (int first in victims) await Trial($"8 {Role(first)} halfway a duct and the other one after him", false, () => TogetherThrough(first));
        if (Wants(7)) foreach (bool isHosts in new[] { false, true }) await ToothCase(isHosts);
        if (Wants(6)) foreach (Quits how in (Quits[])Enum.GetValues(typeof(Quits))) await QuitsWhile(how);
        foreach (string verdict in verdicts) Debug.Log("NIGHT CASE " + verdict);
        await hands.Step("goodbye", async () =>
        {
            if (IsHost) await hands.Until("the guest to leave", () => NetPlayer.Everybody.Count == 1, 40f);
            return $"{verdicts.Count(v => v.StartsWith("OK"))} of {verdicts.Count} cases right";
        });
    }

    // ---- A case

    // Duct: which kind has to be there, high or low, or null for none.
    static async Task Trial(string name, bool? isTallDuct, Func<Task<string>> what)
    {
        await Both("ready for " + name, () => Fresh(isTallDuct), IsReady, MakeReady);
        await Judged(name, what);
    }

    static async Task Judged(string name, Func<Task<string>> what)
    {
        await hands.Step(name, what);
        string mine = told, theirs = await Swap(mine);
        bool isRight = mine.StartsWith("OK") && theirs.StartsWith("OK");
        if (!isRight) hands.Shoot("WRONG " + new string(name.Where(c => char.IsLetterOrDigit(c) || c == ' ').ToArray()));
        // The picture is only made at the end of a frame.
        await hands.Wait(0.2f);
        (string host, string guest) = IsHost ? (mine, theirs) : (theirs, mine);
        verdicts.Add($"{(isRight ? "OK" : "WRONG")} {name} | host: {host} | guest: {guest}");
        Debug.Log("NIGHT CASE " + verdicts[^1]);
    }

    // To each other without Swap, every word once in a case.
    static string SignOf(string whose, string word) => Path.Combine(folder, $"nightexe_{whose}_{word}_{swaps:00}.txt");
    static void Sign(string word = "ready") => File.WriteAllText(SignOf(role, word), "");
    static bool Signed(int body, string word = "ready") => File.Exists(SignOf(Role(body), word));

    static T Found<T>(T member, object of, string name) where T : class => member ?? throw new Exception($"{of.GetType().Name} has no {name} any more: change TryTwoNights.");
    static object Inner(object of, string name) => Found(of.GetType().GetField(name, Hidden), of, name).GetValue(of);
    static void PutInner(object of, string name, object value) => Found(of.GetType().GetField(name, Hidden), of, name).SetValue(of, value);
    static object Force(object of, string name, params object[] with) => Found(of.GetType().GetMethod(name, Hidden), of, name).Invoke(of, with);
    static MaidRules MaidMind => (MaidRules)Inner(Maid.Now, "rules");

    static bool IsReady() => NightHands.IsPlaying && IsRunning && NightHands.Here == NightRing.Hall && NightHands.Mine.HasControl && Now.Tied == 0 && Now.Dead == 0 && Crew.Now.Playing.Count == 2;

    static void MakeReady()
    {
        if (IsHost)
        {
            Calm();
            Raise();
        }
        House.Now.Bring(InHall(IsHost ? 1f : -1f));
    }

    // Nobody hunts or cleans by himself: what comes is what a case asks for.
    static void Calm()
    {
        PutInner(Hunter.Now, "hasToBegin", false);
        PutInner(Maid.Now, "hasToBegin", false);
        Rules.GoAway();
        MaidMind.GoAway();
        MaidFloor.Now.State.Wet.Clear();
        MaidFloor.Now.Tell();
    }

    static void Raise()
    {
        foreach (int body in Crew.Now.Playing)
        {
            if (Night.Now.IsTied(body)) Night.Now.Untie(body);
            if (!Night.Now.IsDead(body)) continue;
            if (BodyOf(body) is BagThing lies) Bags.Now.Remove(lies);
            Night.Now.Revive(body);
        }
        for (int i = 0; i < Now.Lives.Length; i++) Now.Lives[i] = NightRules.Lives;
    }

    static async Task<string> Fresh(bool? isTallDuct)
    {
        Hunter.Now.enabled = true;
        await hands.Until("the last blow to be over", () => !LastBlow.Now.IsBusy, 15f);
        if (IsHost)
        {
            // The film of his change is in the whole night.
            Now.HasTurned = true;
            if (Now.Phase == NightPhase.Locked) GiveKey();
            if (Now.Phase == NightPhase.Home)
            {
                // It only counts as opened after it was shut.
                SetDoor(false);
                await hands.Wait(1f);
            }
            if (!IsRunning) SetDoor(true);
        }
        await Heard("the night", () => IsRunning, 20f);
        // The hunter and the maid have to notice the new night first.
        await hands.Wait(0.5f);
        if (IsHost)
        {
            Calm();
            Raise();
            (Now.Phase, Now.Left, Now.Late) = (NightPhase.Out, NightLong, Night.LateFor);
            Dug.Ways = isTallDuct is bool isTall ? Dig(isTall) : Array.Empty<int>();
            Force(Ducts.Now, "Changed");
            Night.Now.Earn(0);
        }
        await Heard("everybody alive and loose", () => Now.Tied == 0 && Now.Dead == 0 && !Hunter.Now.IsHidden(me) && !Maid.Now.Has(me), 10f);
        await hands.Until("his hands and feet", () => NightHands.Mine.HasControl && NightHands.Mine.Seated == 0f && !Spectate.Now.IsOn, 10f);
        House.Now.Bring(InHall(IsHost ? 1f : -1f));
        await hands.Until("both in the hall", () => NightHands.Here == NightRing.Hall && Crew.Now.At(other).Room == NightRing.Hall && NightHands.Mine.Crawls == null, 5f);
        await hands.Wait(1f);
        hands.Must(Now.Left > NightLong / 2f, $"the clock says {Now.Left:0} s");
        await OnFeet(me);
        return $"night {Now.Number}, duct {string.Join(" to ", Dug.Ways.Select(end => NightHands.Name(Ducts.Now.Ends[end].Room)))}";
    }

    // ---- Where

    static bool IsInCastle(int room) => House.Now.Rooms[room] != null && room != NightRing.Hall && room != NightHands.Home && House.Now.Way(NightRing.Hall, room).Count > 0;
    static bool IsHers(int room) => IsInCastle(room) && Maid.Now.Things.Starts.Any(s => s.Room == room);

    static int CartRoom()
    {
        int room = Enumerable.Range(0, House.Now.Rooms.Length).Where(IsHers).DefaultIfEmpty(-1).First();
        return room >= 0 ? room : throw new NightHands.Trouble("NOT PLAYED: her cart comes in no room of tonight");
    }

    // The first one always in a room where her cart comes. Empty when tonight has no two of that kind.
    static int[] Dig(bool isTall)
    {
        DuctEnd[] all = Ducts.Now.Ends;
        List<int> fit = Enumerable.Range(0, all.Length).Where(i => IsInCastle(all[i].Room) && (all[i].Kind == DuctKind.Cupboard) == isTall).ToList();
        foreach (int first in fit.Where(i => IsHers(all[i].Room)).OrderBy(i => all[i].Kind == DuctKind.Grate ? 0 : 1))
            foreach (int second in fit)
                if (all[second].Room != all[first].Room) return new[] { first, second };
        return Array.Empty<int>();
    }

    static DuctEnd End(int which)
    {
        if (Dug.Ways.Length != 2) throw new NightHands.Trouble("NOT PLAYED: tonight's castle has no two entrances of this kind, run it again");
        return Ducts.Now.Ends[Dug.Ways[which]];
    }

    static async Task OnFeet(int body)
    {
        hands.Must(IsRunning, $"{Now.Phase} while the night should go on");
        hands.Must(Night.Now.IsLoose(body) && !Maid.Now.Has(body) && !Hunter.Now.Drags(body), $"the {Role(body)} is still tied, dead or held");
        if (!IsMe(body))
        {
            hands.Must(!House.Now.IsPlaced(Crew.Now.At(body).Room) || Crew.Now.Bodies[body].gameObject.activeSelf, $"the {Role(body)} is not shown");
            return;
        }
        Player mine = NightHands.Mine;
        hands.Must(mine.HasControl && !mine.IsTied && mine.Seated == 0f && mine.Crawls == null && mine.EyeAt == null, $"control {mine.HasControl}, tied {mine.IsTied}, seated {mine.Seated:0.00}, crawls {mine.Crawls != null}, eyes held {mine.EyeAt != null}");
        if (!mine.HasControl) return;
        Vector3 stood = NightHands.At.At;
        await hands.WalkTo(NightHands.Beside(), 0.3f);
        hands.Must((NightHands.At.At - stood).magnitude > 0.5f, "his feet do not take him anywhere");
        float high = mine.Eye.position.y - mine.transform.position.y;
        hands.Must(Mathf.Abs(high - mine.EyeHeight) < 0.25f, $"his eyes are {high:0.00} m high and not {mine.EyeHeight:0.00}");
    }

    // ---- The maid, only where it is decided

    static void MaidComes(RoomSpot at)
    {
        MaidMind.GoAway();
        if (!(bool)Force(MaidMind, "PutIn", at.Room)) throw new NightHands.Trouble($"her cart does not come in {NightHands.Name(at.Room)}");
        Her.At = at;
        Force(MaidMind, "Enter", MaidMood.Stares);
    }

    static void MaidTakes(int body)
    {
        MaidComes(Beside(Crew.Now.At(body)));
        Force(MaidMind, "Catches", body);
    }

    // As on her round: she stands before that cupboard, says so, and opens it.
    static void MaidLooksIn(HidePlace hide)
    {
        var castle = new HunterCastle(House.Now);
        int code = castle.CodeOf(hide);
        RoomSpot front = castle.FrontOf(code);
        MaidComes(front);
        PutInner(MaidMind, "place", castle.Places(front.Room).First(p => p.Code == code));
        Force(MaidMind, "Enter", MaidMood.Looks);
    }

    static async Task IntoCart(int victim, float speed)
    {
        int room = CartRoom();
        if (IsMe(victim)) House.Now.Bring(NightHands.Inside(room));
        await Heard($"the {Role(victim)} in {NightHands.Name(room)}", () => Crew.Now.At(victim).Room == room, 8f);
        await hands.Wait(0.5f);
        if (IsHost)
        {
            MaidNumbers.Drives = speed;
            MaidTakes(victim);
        }
        await Heard($"the {Role(victim)} with the maid", () => Maid.Now.Has(victim), 8f);
        await hands.Wait(0.8f);
    }

    // Both see him where she is, and his own eyes are over the cart and level enough.
    static void SitsRight(int victim)
    {
        hands.Must(Maid.Now.Has(victim), $"the maid does not have the {Role(victim)}: load {Her.Load}, {Her.Mood}");
        hands.Must(!Hunter.Now.IsHidden(victim), "he is still hidden as well");
        if (!IsMe(victim))
        {
            hands.Must(NightHands.Mine.HasControl && !NightHands.Mine.IsTied, "the other one is held too");
            if (!House.Now.IsPlaced(Her.At.Room)) return;
            float off = (Crew.Now.Bodies[victim].transform.position - House.Now.World(Her.At)).magnitude;
            hands.Must(off < 3f, $"his body is {off:0.0} m away from her");
            return;
        }
        Player mine = NightHands.Mine;
        float high = mine.Eye.position.y - House.Now.World(Her.At).y, tilt = Vector3.Angle(mine.Eye.up, Vector3.up);
        hands.Must(NightHands.Here == Her.At.Room, $"he is in {NightHands.Name(NightHands.Here)} and she in {NightHands.Name(Her.At.Room)}");
        hands.Must(mine.Crawls == null && mine.IsTied, $"crawls {mine.Crawls != null}, tied {mine.IsTied}");
        hands.Must(high > 0.3f && high < 2.2f, $"his eyes are {high:0.00} m above her floor");
        hands.Must(tilt < 75f, $"his view is tilted {tilt:0} degrees");
    }

    static async Task PulledOut(int victim)
    {
        if (!IsMe(victim))
        {
            for (float t = NightHands.Clock + 20f; Maid.Now.Has(victim); await hands.Frame())
            {
                if (NightHands.Clock > t) throw new NightHands.Trouble($"pulled for 20 s, helper {Her.Helper}, {Her.Helped:0.0} s, and he is still in the cart");
                bool isNear = NightHands.Here == Her.At.Room && (NightHands.At.At - Her.At.At).magnitude < 2.5f;
                if (!isNear) House.Now.Bring(Beside(Her.At));
                else if (Her.Helper < 0)
                {
                    string offers = Crew.Now.Bodies[victim].GetComponent<MaidRider>().Prompt;
                    hands.Must(offers == "Pull them out", $"the cart says \"{offers}\"");
                    Maid.Now.Pull(victim);
                    await hands.Wait(0.4f);
                }
            }
        }
        await Heard("him out of the cart", () => !Maid.Now.Has(victim), 30f);
        await hands.Wait(1.5f);
    }

    // Left and right in turn, with the keys themselves.
    static async Task<float> RockLoose()
    {
        float from = NightHands.Clock;
        try
        {
            for (bool isLeft = true; Maid.Now.Has(me); isLeft = !isLeft)
            {
                if (NightHands.Clock > from + 40f) throw new NightHands.Trouble($"rocked for 40 s, and only {Her.Rocked:0.0} of {MaidNumbers.Rocks:0}");
                await hands.Down(isLeft ? Do.Left : Do.Right);
                await hands.Wait(0.8f);
            }
        }
        finally { await hands.Up(); }
        return NightHands.Clock - from;
    }

    // ---- 1, 2 and 8: ducts

    // Until he is out at the other end, or only halfway. No key: Move is what the keys do, see NightHands.Drive.
    static async Task Crawl(bool isHalf)
    {
        Player mine = NightHands.Mine;
        Vector3 corner = new Vector3(0f, 0f, DuctShape.Leg), far = DuctShape.FromOther(corner), beyond = new Vector3(0f, 0f, -1f);
        bool isSecond = DuctShape.EndAt(Ducts.Now.Body.InverseTransformPoint(mine.transform.position)) == 1;
        Vector3[] way = isSecond ? new[] { far, corner, beyond } : new[] { corner, far, DuctShape.FromOther(beyond) };
        if (isHalf) way = new[] { way[0], Vector3.Lerp(way[0], way[1], 0.4f) };
        int next = 0;
        mine.HasControl = false;
        try
        {
            for (float t = NightHands.Clock + 25f; mine.Crawls != null && next < way.Length; await hands.Frame())
            {
                if (NightHands.Clock > t) throw new NightHands.Trouble($"stuck in the duct at {Ducts.Now.Body.InverseTransformPoint(mine.transform.position):0.0}");
                if (Hunter.Now.HoldsMe) throw new NightHands.Trouble("he was taken in the duct");
                Vector3 off = Ducts.Now.Body.TransformPoint(way[next]) - mine.transform.position;
                off.y = 0f;
                if (off.magnitude < 0.2f) next++;
                NightHands.LookAt(mine.Eye.position + off.normalized * 5f);
                mine.Move(Vector2.up, false, false, Time.deltaTime);
            }
        }
        finally
        {
            if (!Hunter.Now.HoldsMe) mine.HasControl = true;
        }
        if (isHalf) hands.Must(mine.Crawls != null && Ducts.Now.Holds(me), "he is not in the duct any more");
    }

    static async Task CrawlIn(DuctEnd end)
    {
        House.Now.Bring(end.Front);
        await hands.Wait(0.5f);
        hands.Must(end.Prompt == "Crawl in", $"the entrance says \"{end.Prompt}\"");
        end.Use(NightHands.Mine);
        await hands.Until("him in the duct", () => NightHands.Mine.Crawls != null && Ducts.Now.Holds(me), 4f);
        await hands.Wait(1.2f);
    }

    static async Task HideIn(HidePlace hide)
    {
        var castle = new HunterCastle(House.Now);
        RoomSpot front = castle.FrontOf(castle.CodeOf(hide));
        House.Now.Bring(NightHands.FreeAt(front.Room, front.At));
        await hands.Wait(0.5f);
        hands.Must(hide.Prompt == "Hide", $"the cupboard says \"{hide.Prompt}\"");
        hide.Use(NightHands.Mine);
        await hands.Until("him in the cupboard", () => Hunter.Now.IsIn(me, hide), 3f);
        await hands.Wait(1f);
    }

    // From the second cupboard to the first one, where her cart can come.
    static async Task IntoCupboard(int victim)
    {
        DuctEnd to = End(0), from = End(1);
        if (IsMe(victim))
        {
            await HideIn(from.Cupboard);
            hands.Must(from.Prompt == "Push the loose back", $"the back says \"{from.Prompt}\"");
            Hunter.Now.ComeOut(true);
            await hands.Until("him behind the back", () => NightHands.Mine.Crawls != null && Ducts.Now.Holds(me), 5f);
            await hands.Wait(1.5f);
            await Crawl(false);
            await hands.Until("him in the other cupboard", () => Hunter.Now.IsIn(me, to.Cupboard) && NightHands.Mine.Crawls == null, 6f);
            await hands.Wait(1f);
            Sign();
        }
        await Heard("him in the other cupboard", () => Signed(victim) && Hunter.Now.IsIn(victim, to.Cupboard), 60f);
        hands.Must(Crew.Now.At(victim).Room == to.Room, $"hidden in {NightHands.Name(to.Room)} he is seen in {NightHands.Name(Crew.Now.At(victim).Room)}");
    }

    static async Task<string> ThroughToMaid(int victim)
    {
        await IntoCupboard(victim);
        if (IsHost)
        {
            MaidNumbers.Drives = SlowCart;
            MaidLooksIn(End(0).Cupboard);
        }
        await Heard("the maid pulling him out", () => Maid.Now.Has(victim), 12f);
        await hands.Wait(1f);
        SitsRight(victim);
        await PulledOut(victim);
        await OnFeet(victim);
        return $"{NightHands.Name(End(1).Room)} to {NightHands.Name(End(0).Room)}, {Her.Mood} after it, he is in {NightHands.Name(Crew.Now.At(victim).Room)}";
    }

    static async Task<string> ThroughToDemon(int victim)
    {
        await IntoCupboard(victim);
        string took = await Taken(victim);
        hands.Must(!Hunter.Now.IsHidden(victim), "he hangs and is still hidden");
        if (IsMe(victim)) hands.Must(NightHands.Mine.Crawls == null, "he hangs and still crawls");
        return took;
    }

    static async Task<string> CrawlsAway(int victim)
    {
        DuctEnd end = End(0);
        if (IsMe(victim)) House.Now.Bring(end.Front);
        await Heard("him before the entrance", () => Crew.Now.At(victim).Room == end.Room && (Crew.Now.At(victim).At - end.Front.At).magnitude < 0.4f, 8f);
        Vector3 stood = Crew.Now.At(victim).At;
        int angers = Her.Angers;
        if (IsHost) MaidComes(Beside(Crew.Now.At(victim)));
        await Heard("the maid beside him", () => Her.Mood != MaidMood.Away && Her.At.Room == end.Room, 5f);
        await hands.Wait(0.4f);
        if (IsMe(victim))
        {
            hands.Must(end.Prompt == "Crawl in", $"the entrance says \"{end.Prompt}\"");
            end.Use(NightHands.Mine);
        }
        if (IsHost)
        {
            await Heard("him moving", () => (Crew.Now.At(victim).At - stood).magnitude > 0.1f, 4f);
            hands.Must(!Ducts.Now.Holds(victim), "she came too late, he was in the duct already: this says nothing");
            Force(MaidMind, "Catches", victim);
        }
        await Heard("her hands on him", () => Her.Angers > angers, 6f);
        await hands.Wait(2.5f);
        bool isHeld = Maid.Now.Has(victim);
        if (isHeld)
        {
            SitsRight(victim);
            hands.Must(!Ducts.Now.Holds(victim), "she has him and he is in the duct");
            await hands.Wait(1f);
            if (IsHost) MaidMind.Scare();
            await Heard("him out of the cart", () => !Maid.Now.Has(victim), 5f);
            await hands.Wait(1.5f);
            await OnFeet(victim);
        }
        else
        {
            hands.Must(Her.Load < 0 && Ducts.Now.Holds(victim), $"load {Her.Load}, in the duct {Ducts.Now.Holds(victim)}");
            if (IsMe(victim)) hands.Must(NightHands.Mine.HasControl && !NightHands.Mine.IsTied && NightHands.Mine.Crawls != null, "he got away and can do nothing");
        }
        return $"{end.Kind} in {NightHands.Name(end.Room)}: {(isHeld ? "she had him" : "he got away into the duct")}";
    }

    static async Task<string> TogetherThrough(int first)
    {
        DuctEnd from = End(0), to = End(1);
        if (IsMe(first))
        {
            await CrawlIn(from);
            await Crawl(true);
            Sign();
            await Heard("the other one behind him", () => Signed(other), 25f);
            hands.Must(Ducts.Now.Holds(me) && NightHands.Mine.Crawls != null, "he is not in the duct any more when the other one comes in");
            hands.Shoot("both in a duct");
            await Crawl(false);
        }
        else
        {
            House.Now.Bring(NightHands.FreeAt(from.Room, from.Front.At + Quaternion.Euler(0f, from.Front.Turn, 0f) * new Vector3(0.8f, 0f, 0.5f)));
            await Heard("him halfway", () => Signed(first), 40f);
            hands.Must(Ducts.Now.Holds(first), "he is halfway and here he is not in the duct");
            hands.Must(NightHands.Here == from.Room && NightHands.Mine.HasControl, $"waiting in the room he is in {NightHands.Name(NightHands.Here)}, control {NightHands.Mine.HasControl}");
            await CrawlIn(from);
            Sign();
            await Heard("the first one out", () => !Ducts.Now.Holds(first), 30f);
            await Crawl(false);
        }
        await hands.Until("him on his feet", () => NightHands.Mine.Crawls == null, 5f);
        hands.Must(NightHands.Here == to.Room, $"came out in {NightHands.Name(NightHands.Here)} and not in {NightHands.Name(to.Room)}");
        // Out of the way of whoever comes after him.
        await OnFeet(me);
        await Heard("both at the other side", () => Crew.Now.At(other).Room == to.Room && !Ducts.Now.Holds(other), 40f);
        await hands.Wait(1f);
        hands.Must(Crew.Now.Bodies[other].gameObject.activeInHierarchy, "the other one is not shown at the other side");
        return $"{from.Kind} in {NightHands.Name(from.Room)} to {to.Kind} in {NightHands.Name(to.Room)}";
    }

    // ---- 3 and 4: the cart

    static async Task<string> DrivenToHook(int victim)
    {
        await IntoCart(victim, FastCart);
        await Heard("her driving off", () => Her.Mood is MaidMood.Drives or MaidMood.Tips, 30f);
        SitsRight(victim);
        float least = float.PositiveInfinity, most = 0f, tilt = 0f, begun = NightHands.Clock;
        bool isShot = false;
        while (Maid.Now.Has(victim))
        {
            if (NightHands.Clock > begun + 110f) throw new NightHands.Trouble($"after 110 s he is still in the cart, {Her.Mood} in {NightHands.Name(Her.At.Room)}");
            if (IsMe(victim) && House.Now.IsPlaced(Her.At.Room) && Her.Mood == MaidMood.Drives)
            {
                float high = NightHands.Mine.Eye.position.y - House.Now.World(Her.At).y;
                (least, most, tilt) = (Mathf.Min(least, high), Mathf.Max(most, high), Mathf.Max(tilt, Vector3.Angle(NightHands.Mine.Eye.up, Vector3.up)));
            }
            if (!isShot && NightHands.Clock > begun + 3f)
            {
                isShot = true;
                hands.Shoot("in the cart");
            }
            await hands.Frame();
        }
        if (IsMe(victim)) hands.Must(least > 0.3f && most < 2.2f, $"on the way his eyes were from {least:0.00} to {most:0.00} m above her floor");
        await Heard("him on the hook", () => Night.Now.IsTied(victim), 5f);
        float took = NightHands.Clock - begun;
        await hands.Wait(1.5f);
        Hangs(victim);
        string where = NightHands.Name(HookRoom(victim)), seen = "";
        if (IsMe(victim)) seen = $"eyes {least:0.00} to {most:0.00} m, tilted {tilt:0}, loose after {await hands.PullLoose():0.0} s, ";
        await Heard("him pulling himself loose", () => !Night.Now.IsTied(victim), 40f);
        await hands.Wait(3f);
        await OnFeet(victim);
        return $"{seen}{took:0} s to {where}";
    }

    static async Task<string> SlipsAndGrabbed(int victim, bool isPulledOut)
    {
        int room = CartRoom(), slips = MaidFloor.Now.State.Slips[victim];
        if (IsMe(victim)) House.Now.Bring(NightHands.Inside(room));
        await Heard($"him in {NightHands.Name(room)}", () => Crew.Now.At(victim).Room == room, 8f);
        await hands.Wait(0.5f);
        if (IsHost)
        {
            MaidFloorState floor = MaidFloor.Now.State;
            floor.Wet.Add(new MaidPatch { Id = ++floor.Last, At = Crew.Now.At(victim), Left = MaidNumbers.Dries });
            MaidFloor.Now.Tell();
        }
        await Heard("the wet floor", () => MaidFloor.Now.State.Wet.Count > 0, 5f);
        // Of the last time: he watches his step for a while.
        await hands.Wait(MaidNumbers.Slips + MaidNumbers.Careful);
        if (IsMe(victim))
        {
            try
            {
                await hands.Down(Do.Forward);
                await hands.Until("him slipping", () => MaidFloor.Now.IsFalling(me), 3f);
            }
            finally { await hands.Up(); }
        }
        await Heard("him slipping", () => MaidFloor.Now.State.Slips[victim] > slips, 10f);
        if (IsHost)
        {
            MaidNumbers.Drives = SlowCart;
            MaidTakes(victim);
        }
        await Heard("the maid with him", () => Maid.Now.Has(victim), 6f);
        await hands.Wait(1.2f);
        hands.Must(!MaidFloor.Now.IsFalling(victim), "he sits in the cart and still falls");
        SitsRight(victim);
        string how = "pulled out";
        if (isPulledOut) await PulledOut(victim);
        else
        {
            how = "rocked loose";
            if (IsMe(victim)) how += $" in {await RockLoose():0.0} s";
            await Heard("him out of the cart", () => !Maid.Now.Has(victim), 50f);
            await hands.Wait(1.5f);
        }
        hands.Must(!Night.Now.IsTied(victim), "he hangs on a hook instead");
        await OnFeet(victim);
        return $"{how} in {NightHands.Name(Crew.Now.At(victim).Room)}";
    }

    // ---- 5: one o'clock

    static async Task Get(Trap trap, int victim)
    {
        switch (trap)
        {
            case Trap.Cart: await IntoCart(victim, SlowCart); break;
            case Trap.Hook:
                if (IsHost) Night.Now.Tie(victim);
                await Heard("him on a hook", () => Night.Now.IsTied(victim), 5f);
                break;
            case Trap.Duct:
                if (IsMe(victim)) await CrawlIn(End(0));
                await Heard("him in the duct", () => Ducts.Now.Holds(victim), 15f);
                break;
            case Trap.Cupboard:
                HidePlace hide = Enumerable.Range(0, House.Now.Rooms.Length).Where(IsInCastle).SelectMany(r => House.Now.Rooms[r].GetComponentsInChildren<HidePlace>(true)).FirstOrDefault(h => h.Kind == HideKind.Cupboard) ?? throw new NightHands.Trouble("NOT PLAYED: tonight's castle has no cupboard, run it again");
                if (IsMe(victim)) await HideIn(hide);
                await Heard("him in the cupboard", () => Hunter.Now.IsHidden(victim), 15f);
                break;
            case Trap.Task:
                if (IsMe(victim)) await TakeHold();
                break;
        }
        if (IsMe(victim)) Sign();
        await Heard("him ready", () => Signed(victim), 60f);
        await hands.Wait(1.5f);
    }

    static async Task<string> OneOClockIn(Trap trap, int victim)
    {
        int friend = victim == Guest ? Host : Guest, number = Now.Number;
        if (IsMe(friend)) BringHome();
        await Heard("the other one at home", () => Crew.Now.At(friend).Room == NightHands.Home, 8f);
        await Get(trap, victim);
        int room = Crew.Now.At(victim).Room;
        if (IsHost)
        {
            Now.Left = 0f;
            Night.Now.Earn(0);
            await hands.Until("midnight", () => Now.Phase == NightPhase.Demon && !Now.IsDue, 5f);
            // Soon: once it is midnight the maid tips out whoever she has.
            Now.Late = 0.5f;
            Night.Now.Earn(0);
        }
        await Heard("the last blow", () => LastBlow.Now.Has(victim) || Night.Now.IsDead(victim), 12f);
        await hands.Wait(1.5f);
        if (IsMe(victim)) hands.Shoot($"one o'clock {trap}");
        await Heard("the end of the night", () => Now.Phase == NightPhase.Home && !LastBlow.Now.IsBusy, 25f);
        await hands.Wait(2f);
        hands.Must(Now.Number == number && Now.Dead == 1 << victim && Now.Tied == 0, $"night {Now.Number}, dead {Now.Dead}, tied {Now.Tied}");
        hands.Must(!Maid.Now.Has(victim) && !Hunter.Now.IsHidden(victim) && !Hunter.Now.Drags(victim), $"load {Her.Load}, hidden {Hunter.Now.IsHidden(victim)}, dragged {Hunter.Now.Drags(victim)}");
        string lies = BodyOf(victim) is BagThing his ? NightHands.Name(his.At.Room) : "nowhere";
        hands.Must(lies != "nowhere", "his body lies nowhere");
        if (IsMe(victim))
        {
            hands.Must(Spectate.Now.IsOn && Spectate.Now.Body == friend, $"he does not watch the other one: on {Spectate.Now.IsOn}, body {Spectate.Now.Body}");
            hands.Must(NightHands.Mine.Crawls == null && !NightHands.Mine.HasControl, $"dead he crawls {NightHands.Mine.Crawls != null}, control {NightHands.Mine.HasControl}");
        }
        else
        {
            hands.Must(IsHome && NightHands.Mine.HasControl && !NightHands.Mine.IsTied, $"the living one is in {NightHands.Name(NightHands.Here)}, control {NightHands.Mine.HasControl}");
            hands.Must(!Crew.Now.Bodies[victim].gameObject.activeSelf, "the dead one still stands there");
        }
        // Alive again his hands and feet have to be his own. The guest hears all of it later, and has to have looked.
        Sign("looked");
        await Heard("the other one to have looked", () => Signed(other, "looked"), 15f);
        if (IsHost) Raise();
        await Heard("him alive", () => !Night.Now.IsDead(victim), 6f);
        if (IsMe(victim))
        {
            await hands.Until("his control", () => NightHands.Mine.HasControl && !Spectate.Now.IsOn, 8f);
            hands.Must(NightHands.Mine.Seated == 0f && !NightHands.Mine.IsTied, $"alive again: seated {NightHands.Mine.Seated:0.00}, tied {NightHands.Mine.IsTied}");
        }
        return $"was in {NightHands.Name(room)}, his body lies in {lies}";
    }

    // ---- A task

    static ChoreDeal Chosen() => Chores.Now.State.Tonight.Where(d => !d.IsDone && IsInCastle(d.Room)).OrderBy(d => d.IsTogether ? 1 : 0).FirstOrDefault() ?? throw new NightHands.Trouble("NOT PLAYED: tonight has no task that is left in an open room");

    // The first thing of it that can be used now, with a click.
    static async Task<string> TakeHold()
    {
        ChoreDeal deal = Chosen();
        if (NightHands.Here != deal.Room) House.Now.Bring(NightHands.Inside(deal.Room));
        await hands.Wait(1f);
        string wrong = "nothing to take hold of";
        foreach (Handle handle in House.Now.Rooms[deal.Room].GetComponentsInChildren<Handle>().Where(h => h.Prompt != "" && !Prompts.IsRefusal(h.Prompt)).Take(3))
        {
            try { return $"\"{Prompts.Words(await hands.Click(handle))}\" of task {deal.Task}"; }
            catch (NightHands.Trouble e) { wrong = e.Message; }
        }
        throw new NightHands.Trouble($"task {deal.Task} in {NightHands.Name(deal.Room)}: {wrong}");
    }

    // The guest takes hold himself. The three quarters of a minute of work after it are only told to the host, the way every task does it.
    static async Task<string> DoTask()
    {
        ChoreDeal deal = Chosen();
        string held = "";
        if (!IsHost)
        {
            await hands.Go(deal.Room);
            try { held = await TakeHold() + ", "; }
            finally { Chores.Now.Work(deal.Task, Chores.Long * 1.1f); }
        }
        await Heard("the task to be done", () => Chores.Now.IsDone(deal.Task), 60f);
        await hands.Wait(1f);
        return $"{held}task {deal.Task} in {NightHands.Name(deal.Room)} gives {deal.Gift}";
    }

    // ---- The whole night

    // The nearest one every time, the same on both.
    static List<int> Rooms()
    {
        List<int> left = Enumerable.Range(0, House.Now.Rooms.Length).Where(IsInCastle).ToList(), way = new List<int>();
        int at = NightRing.Hall;
        while (left.Count > 0 && way.Count < TourRooms)
        {
            at = left.OrderBy(r => House.Now.Way(at, r).Count).ThenBy(r => r).First();
            left.Remove(at);
            way.Add(at);
        }
        return way;
    }

    static async Task WholeNight()
    {
        int wrongs = hands.Wrongs;
        await Same("at the start");
        await Both("the guest finds the key", FindKey, () => Now.HasKey, GiveKey);
        await Both("the host opens the door, both see the stare", Stare, () => Now.Phase == NightPhase.Out, () => SetDoor(true));
        await Both("the guest takes loot", () => Fetch(false));
        await Both("the host takes loot", () => Fetch(true));
        List<int> rooms = Rooms();
        await hands.Step("the rooms", () =>
        {
            hands.Must(rooms.Count == TourRooms, $"only {rooms.Count} rooms are open");
            return Task.FromResult(string.Join(", ", rooms.Select(NightHands.Name)));
        });
        foreach (int room in rooms)
        {
            // All ten in one night, however slow this computer is.
            if (IsHost) Now.Left = Mathf.Max(Now.Left, NightLong);
            await Both($"both walk to {NightHands.Name(room)}", () => WalkThere(room), () => NightHands.Here == room, () => House.Now.Bring(NightHands.Inside(room)));
        }
        await Same("after the walk");
        await Both("the guest does a task", DoTask);
        await Both("midnight, both see him change", Turns, () => Now.Phase == NightPhase.Demon);
        await Both("home, first the guest and then the host", ComeHome, () => IsHome, BringHome);
        await Both("the host shuts the door", () => Shut(true), IsOver, EndIt);
        await Same("after the night");
        // Gerald only trades behind a shut door, so not before midnight.
        await Both("Gerald is there", GeraldIsThere);
        await Both("the guest sells", () => Sell(false));
        await Both("what the guest sold is kept", IsKept);
        await Both("the host sells, into the same purse", () => Sell(true));
        await Both("what the host sold is kept", IsKept);
        await Both("the guest buys", GuestBuys);
        await Both("what the guest bought is kept", IsKept);
        await Same("after trading");
        await Continue("the whole night", () => "");
        await Same("after CONTINUE");
        await Judged("0 the whole night", () =>
        {
            hands.Must(hands.Wrongs == wrongs, $"{hands.Wrongs - wrongs} steps of it were wrong, see above");
            return Task.FromResult($"night {Now.Number}, {Now.Money} coins, {rooms.Count} rooms");
        });
    }

    static async Task<string> WalkThere(int room)
    {
        // Two at one door shut it for each other.
        if (IsHost) await Heard("the guest there", () => Crew.Now.At(Guest).Room == room, 60f);
        await hands.Go(room);
        // Out of the doorway for whoever comes after him.
        RoomSpot inside = NightHands.Inside(room);
        if (!IsHost) await hands.WalkTo(NightHands.FreeAt(room, inside.At + Quaternion.Euler(0f, inside.Turn, 0f) * new Vector3(0.8f, 0f, 1.2f)), 0.4f);
        await Heard("the other one there", () => Crew.Now.At(other).Room == room, 60f);
        await hands.Wait(0.5f);
        hands.Must(Crew.Now.Bodies[other].gameObject.activeInHierarchy, "the other one is not shown");
        return $"{Now.Left:0} s left";
    }

    // ---- CONTINUE

    // What they have: in their hands and pockets, or in the bedroom.
    static string Owned(IEnumerable<BagThing> things) => string.Join(" ", things.Where(t => t.IsCarried || t.At.Room == NightHands.Home).Select(t => t.What.ToString()).OrderBy(w => w));
    static string Owned() => Owned(Bags.Now.State.Things);

    // Some evenings he is away, and then nothing here is tried.
    static async Task<string> GeraldIsThere()
    {
        if (IsHost)
        {
            Now.IsGeraldAway = false;
            Night.Now.Earn(0);
        }
        await Heard("Gerald", () => Shop.Now.IsTrading, 5f);
        return "";
    }

    static async Task<string> IsKept()
    {
        await hands.Wait(1f);
        if (!IsHost) return "";
        NightSave.Game kept = NightSave.Kept;
        string things = Owned(JsonUtility.FromJson<BagsState>(kept.Words[Array.IndexOf(kept.Names, Bags.Now.KeptName)]).Things);
        hands.Must(kept.Money == Now.Money, $"kept are {kept.Money} coins, they have {Now.Money}");
        hands.Must(things == Owned(), $"kept is {things}, they have {Owned()}");
        return $"{kept.Money} coins, {things}";
    }

    static async Task<string> GuestBuys()
    {
        Ware ware = Shop.Now.Wares.Where(w => w.Good != Good.LonelyHeart && w.Good != Good.SoulWick && !Shop.Now.IsSold(w) && !Shop.Now.IsWaiting(w)).OrderBy(w => Shop.PriceOf(w.Good)).ThenBy(w => w.Good).First();
        int price = Shop.PriceOf(ware.Good), before = Bags.Now.State.Things.Count(t => t.What == ware.Good), deals = Shop.Now.State.Deals;
        if (IsHost && Now.Money < price) Night.Now.Earn(price);
        await Heard("enough coins", () => Now.Money >= price, 5f);
        // Both have to see the same purse before it is paid from.
        await hands.Wait(1f);
        int coins = Now.Money;
        if (!IsHost) Shop.Now.Buy(ware.Good);
        else await hands.Until("the guest buying", () => Shop.Now.State.Deals > deals, 10f);
        await hands.Until("the coins to go", () => Now.Money == coins - price, 10f);
        await hands.Wait(0.5f);
        int after = Bags.Now.State.Things.Count(t => t.What == ware.Good);
        hands.Must(after == before + 1, $"{before} times {ware.Good} became {after}");
        money = Now.Money;
        return $"{ware.Good} for {price}, {money} coins left";
    }

    // Both to the menu, and on with what was kept. Wrong says what is not as it should be afterwards.
    static async Task Continue(string name, Func<string> wrong)
    {
        (int number, int coins, string owned, string opened) = (Now.Number, Now.Money, Owned(), string.Join(", ", NightRooms.NamesOf(Now.Opened)));
        await Both($"both stop after {name}", async () =>
        {
            // The guest first, otherwise it is sent back with a message.
            if (IsHost) await hands.Until("the guest to leave", () => NetPlayer.Everybody.Count == 1, 40f);
            Session.Home();
            await hands.Until("the menu", () => SceneManager.GetActiveScene().name == Session.Menu && !Passage.IsUnderWay && !Session.IsTogether, 40f);
            if (IsHost) hands.Must(NightSave.Has && NightSave.Kept.Number == number, $"kept is {(NightSave.Has ? $"night {NightSave.Kept.Number}" : "nothing")}, it was night {number}");
            return "";
        }, () => SceneManager.GetActiveScene().name == Session.Menu && !Session.IsTogether);
        await Both("the host makes a lobby again", async () =>
        {
            if (IsHost) await Knock();
            return "";
        }, () => !IsHost || Session.IsTogether);
        await Both("CONTINUE, both in the castle", async () =>
        {
            if (!IsHost) await Knock();
            await hands.Until("the other one", () => NetPlayer.Everybody.Count == 2, Patience);
            await hands.Wait(1f);
            (me, other) = ((int)NetPlayer.Mine.Who, (int)NetPlayer.Everybody.First(p => p != NetPlayer.Mine).Who);
            if (IsHost)
            {
                NightSave.Choose(true);
                NetWorld.Now.StartRpc();
            }
            await hands.Until("both to be in", () => SceneManager.GetActiveScene().name == NightSave.Scene && NightHands.IsPlaying && Crew.Now.Playing.Count == 2, Patience);
            await hands.Until("him to be out of bed", () => NightHands.Mine.HasControl, 20f);
            Hunter.Now.enabled = false;
            hands.Must(IsHome, $"begins in {NightHands.Name(NightHands.Here)}");
            hands.Must(Now.Number == number, $"night {Now.Number}, it was night {number}");
            hands.Must(Now.Money == coins, $"{Now.Money} coins, it was {coins}");
            hands.Must(Owned() == owned, $"they have {Owned()}, it was {owned}");
            string now = string.Join(", ", NightRooms.NamesOf(Now.Opened)), bad = wrong();
            hands.Must(now == opened, $"open are {now}, it was {opened}");
            hands.Must(bad == "", bad);
            money = Now.Money;
            hands.Shoot("continued");
            return $"night {Now.Number}, {Now.Phase}, {Now.Money} coins, {Owned()}";
        }, () => NightHands.IsPlaying && Crew.Now.Playing.Count == 2);
    }

    // ---- 7: the tooth

    static async Task ToothCase(bool isHosts)
    {
        // Who is who can change with CONTINUE.
        int feeder = isHosts ? Host : Guest;
        string name = $"7 {Role(feeder)} feeds the tooth, and the door shuts at once";
        await Both("ready for " + name, async () =>
        {
            // The one before him opened it for good.
            if (IsHost && Night.Now.IsOpened(Locks.MouthRoom)) Now.Opened = NightRing.Without(Now.Opened, Locks.MouthRoom);
            return await Fresh(null);
        }, IsReady, MakeReady);
        for (int i = 0; i < 10 && !await HasThrone(); i++)
            await Both("another night, with the throne room", async () =>
            {
                EndIt();
                await Heard("the end of the night", IsOver, 10f);
                return await Fresh(null);
            }, IsReady, MakeReady);
        await Judged(name, () => FedAndShut(feeder));
        await Both("the night is over", () => Task.FromResult(""), IsOver, EndIt);
        if (!IsOver()) EndIt();
        int wrongs = hands.Wrongs;
        await Continue(name, () => Night.Now.IsOpened(Locks.MouthRoom) ? "" : "the throne room is shut again");
        await Judged($"7 CONTINUE after the {(isHosts ? "host" : "guest")} fed the tooth", () =>
        {
            hands.Must(hands.Wrongs == wrongs, "a step of CONTINUE was wrong, see above");
            hands.Must(Night.Now.IsOpened(Locks.MouthRoom), "the throne room is shut");
            return Task.FromResult($"open: {string.Join(", ", NightRooms.NamesOf(Now.Opened))}");
        });
    }

    // Behind its lock it is not in the castle every night. The host says it, or one of them can look a night later.
    static async Task<bool> HasThrone()
    {
        string mine = NightRing.IsThere(Now.Order, Locks.MouthRoom) ? "there" : "away", theirs = await Swap(mine);
        return (IsHost ? mine : theirs) == "there";
    }

    static async Task<string> FedAndShut(int feeder)
    {
        (int room, int port) = Enumerable.Range(0, House.Now.Rooms.Length).Where(r => r == NightRing.Hall || IsInCastle(r)).SelectMany(r => Enumerable.Range(0, House.Ports(r)).Select(p => (r, p)))
            .Where(d => Locks.KindOn(d.r, d.p) == Locks.Mouth).DefaultIfEmpty((-1, -1)).First();
        if (room < 0) throw new NightHands.Trouble("NOT PLAYED: the mouth hangs on no door that can be reached tonight");
        if (!IsMe(feeder)) BringHome();
        if (IsHost) hands.Must(Bags.Now.Give(feeder, Good.GoldTooth), "he has no room for the tooth");
        await Heard("the tooth", () => Bags.Now.Has(feeder, Good.GoldTooth), 5f);
        if (IsMe(feeder))
        {
            House.Now.Bring(NightHands.Before(room, port, 1f));
            await hands.Wait(1f);
            await Hold(Good.GoldTooth);
            for (float t = NightHands.Clock + 6f; Locks.Now.State.Fed < 0f && NightHands.Clock < t; await hands.Frame()) Locks.Now.Work(room, port);
        }
        await Heard("the mouth chewing", () => Locks.Now.State.Fed >= 0f, 15f);
        float fed = NightHands.Clock;
        if (IsMe(feeder)) BringHome();
        await Heard("both at home", () => IsHome && Crew.Now.At(other).Room == NightHands.Home, 3f);
        await hands.Wait(0.3f);
        SetDoor(false);
        await Heard("the end of the night", () => Now.Phase == NightPhase.Home, 5f);
        float took = NightHands.Clock - fed;
        hands.Must(took < ToothTimes.Tears, $"it took {took:0.0} s, and after {ToothTimes.Tears:0.0} s the mouth is open anyway: this says nothing");
        await hands.Wait(1.5f);
        hands.Must(Night.Now.IsOpened(Locks.MouthRoom), "the throne room is still shut");
        hands.Must(!Bags.Now.Has(feeder, Good.GoldTooth), "he still has the tooth");
        if (IsHost) hands.Must(NightSave.Has && NightSave.Kept.Opened.Contains(NightRooms.All[Locks.MouthRoom].Name), "that the throne room is open was not kept");
        return $"at the door {NightRing.PortName(room, port)} of {NightHands.Name(room)}, shut in after {took:0.0} s";
    }

    // ---- 6: the guest quits. When the host does, the game of both is over: that is no case.

    static async Task QuitsWhile(Quits how)
    {
        await Trial($"6 the guest quits: {how}", null, () => QuitsNow(how));
        int wrongs = hands.Wrongs;
        await Both($"the guest comes back after {how}", ComeBack, () => Crew.Now != null && !Passage.IsShut && NetPlayer.Everybody.Count == 2);
        await Both($"the host ends the night alone after {how}", EndAlone, () => IsOver() && NightHands.IsPlaying && Crew.Now.Playing.Count == 2, EndIt);
        await Judged($"6 back after {how}, and he plays along alive", () =>
        {
            hands.Must(hands.Wrongs == wrongs, "coming back or ending the night was wrong, see above");
            hands.Must(!Night.Now.IsDead(Guest) && !Night.Now.IsTied(Guest) && !Maid.Now.Has(Guest), $"dead {Now.Dead}, tied {Now.Tied}, load {Her.Load}");
            hands.Must(NightHands.Mine.HasControl && !Spectate.Now.IsOn, $"control {NightHands.Mine.HasControl}, watches {Spectate.Now.IsOn}");
            return Task.FromResult($"night {Now.Number}, lives {string.Join(" ", Now.Lives)}");
        });
    }

    static async Task<string> QuitsNow(Quits how)
    {
        // Everything after it goes on from the menu, so he leaves whatever goes wrong before.
        try { return await QuitsAs(how); }
        finally { if (!IsHost && Session.IsTogether) Session.Home(); }
    }

    static async Task<string> QuitsAs(Quits how)
    {
        BagThing like = Bags.Now.State.Things.Find(t => Goods.IsLoot(t.What) && Goods.Of(t.What).Size != Size.Large && t.What != Good.Egg) ?? throw new NightHands.Trouble("no small loot in the castle");
        Good what = like.What;
        if (IsHost) hands.Must(Bags.Now.Give(Guest, what), $"no room for the {what}");
        await Heard($"the {what} with the guest", () => Bags.Now.Has(Guest, what), 5f);
        // Dead he drops it at once, and the guest would never see it.
        if (!IsHost) Sign("has it");
        await Heard("the guest to have seen it", () => Signed(Guest, "has it"), 8f);
        int before = Bags.Now.State.Things.Count(t => t.What == what);
        switch (how)
        {
            case Quits.Cart: await IntoCart(Guest, SlowCart); break;
            case Quits.Hangs:
                if (IsHost) Night.Now.Tie(Guest);
                await Heard("the guest on a hook", () => Night.Now.IsTied(Guest), 5f);
                break;
            case Quits.Dead:
                if (IsHost) Night.Now.Die(Guest, Crew.Now.At(Guest));
                await Heard("the guest dead", () => Night.Now.IsDead(Guest), 5f);
                break;
            case Quits.Dragged:
                if (IsHost)
                {
                    Hunter.Now.State.At = Beside(Crew.Now.At(Guest));
                    Grab(Guest);
                }
                await Heard("the guest dragged", () => Hunter.Now.Drags(Guest), 5f);
                break;
        }
        // Dragged: by then the minion has him.
        await hands.Wait(how == Quits.Dragged ? 5f : 1f);
        if (!IsHost)
        {
            Session.Home();
            await hands.Until("the menu", () => SceneManager.GetActiveScene().name == Session.Menu && !Passage.IsUnderWay && !Session.IsTogether, 40f);
            hands.Must(Session.Now.Problem == "", $"the menu says \"{Session.Now.Problem}\"");
            return "in the menu";
        }
        // The host plays on: nobody comes for him while he looks.
        if (Hunter.Now.State.Mood is not (HunterMood.Drags or HunterMood.Away)) SendAway();
        await Heard("the guest leaving", () => Crew.Now.Playing.Count == 1 && NetPlayer.Everybody.Count == 1, 40f);
        await hands.Wait(3f);
        hands.Must(IsRunning && NightHands.Mine.HasControl, $"{Now.Phase}, control {NightHands.Mine.HasControl}");
        hands.Must(!Bags.Now.State.Things.Exists(t => t.Body == Guest), "what he had did not fall");
        int after = Bags.Now.State.Things.Count(t => t.What == what);
        hands.Must(after == before, $"{before} times {what} became {after}");
        hands.Must(!Maid.Now.Has(Guest) && Her.Load != Guest, $"the maid still has him: {Her.Mood}");
        hands.Must(!Hunter.Now.Drags(Guest), $"he is still dragged: {Hunter.Now.State.Mood}");
        hands.Must(!Crew.Now.Bodies[Guest].gameObject.activeSelf, "his body is still there");
        string said = $"plays on alone, tied {Now.Tied}, dead {Now.Dead}, {Now.Left:0} s left";
        Calm();
        return said;
    }
}
#endif
