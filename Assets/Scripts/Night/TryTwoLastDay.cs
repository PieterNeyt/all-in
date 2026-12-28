#if ALLIN_TOUR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

// Only in the test build: what can go wrong on the last day between a host and a guest, nine cases in one run. AgentScripts/two-lastday.sh starts it and says of every case OK or WRONG.
// Nobody walks the road or is hunted here: that is for TryLastDay and TryLord.
public static partial class NightTour
{
    const float LongestLast = 900f, SkippedWithin = 7f, ViewOfMorning = 3000f;
    // A little less than each of them lasts, in seconds.
    static readonly (EndStage stage, float least)[] films = { (EndStage.Flight, 15f), (EndStage.Turning, 24.5f), (EndStage.Slaughter, 26f) };

    static string wealth;

    static LastDay Day => LastDay.Now;
    static BombRunState Carried => BombRun.Now.State;
    static bool IsAlone => NetPlayer.Everybody.Count == 1 && Crew.Now.Playing.Count == 1;
    static bool IsOut => AtMenu() && !Session.IsTogether;
    // Both in the bedroom, and the day can begin.
    static bool IsFresh => NightHands.IsPlaying && Crew.Now.Playing.Count == 2 && Day.Is(EndStage.Asked) && Now.Phase == NightPhase.Home && Now.Dead == 0
        && !House.Now.IsDoorOpen(NightHands.Home, DoorOut) && NightHands.Mine.HasControl;

    // -lastday host|guest folder
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void BeginLastDay() => Run("-lastday", LongestLast, PlayLastDay);

    static async Task PlayLastDay()
    {
        await Both("on the network", Connect, () => Session.IsTogether && NetPlayer.Everybody.Count == 2);
        await Both("in the bedroom", Arrive, () => NightHands.IsPlaying && Crew.Now.Playing.Count == 2);
        await Both("the last day stands ready", Ready, () => IsFresh);

        await ToMirror();
        await Played(1, "the films one after the other", () => Films(false));
        await ToMirror();
        await Played(1, "the films skipped together", () => Films(true));

        await ToChase();
        await Played(3, "the guest leads with the bomb and leaves", LeaderLeaves);
        await Played(9, "the guest comes in during the chase, then TRY AGAIN", ComesLate);
        await ToChase();
        await Played(3, "the guest has the bomb alone, in a doorway, and leaves", LeavesInDoorway);
        await Both("the guest comes back", ComesIn, () => NetPlayer.Everybody.Count == 2);

        await ToChase();
        await Played(2, "the dead are heard", Ghosts);
        await Played(5, "the host is dead and the guest leaves in the chase", LeavesTheDead);
        await StopAndGoOn("on the lost sheet");
        await Played(7, "CONTINUE after the lost sheet", AsBefore);

        await Fresh();
        await Played(6, "bought, begun, used up, and into the bedroom", UsesUp);
        await StopAndGoOn("in the middle of the day");
        await Played(6, "CONTINUE after the day had begun", AsBefore);

        await ToChase();
        await Played(8, "the bang, and back to the bedroom", BangAndBack);
        await StopAndGoOn("after the bang");
        await Played(8, "CONTINUE after the bang", ShutAgain);

        await ToChase();
        await Played(4, "the host is dead, the guest lights the fuse and leaves", LeavesTheFuse);
    }

    // One verdict for the script, and when one of them is wrong a picture of both.
    static async Task Played(int number, string name, Func<Task<string>> what)
    {
        bool isRight = await hands.Step($"case {number}, {name}", what);
        if (!isRight) hands.Shoot($"case {number}");
        bool isOther = await Swap(isRight ? "right" : "wrong") == "right";
        if (!isRight || isOther) return;
        hands.Shoot($"case {number}");
        await hands.Wait(0.2f);
    }

    // NightHands looks in every frame where he stands, but in a film the rooms lie elsewhere, and in the menu there are none.
    static async Task See(string what, Func<bool> isSo, float seconds, Action each = null)
    {
        for (float end = Time.realtimeSinceStartup + seconds; !isSo(); await Task.Yield())
        {
            if (Time.realtimeSinceStartup > end) throw new NightHands.Trouble($"waited {seconds:0} s for {what}");
            each?.Invoke();
        }
    }

    static Task Pause(float seconds)
    {
        float end = Time.realtimeSinceStartup + seconds;
        return See("the time", () => Time.realtimeSinceStartup >= end, seconds + 5f);
    }

    static void WantSkip() => (typeof(SkipVote).GetField("wants", Hidden) ?? throw new Exception("SkipVote has no wants any more: change TryTwoLastDay.")).SetValue(SkipVote.Now, true);

    // ---- Of the whole day

    // Coins, and what Bags keeps for the next evening. Where it lies does not matter.
    static string Wealth()
    {
        bool IsKept(BagThing thing) => !Goods.IsPart(thing.What) && (!Goods.IsLoot(thing.What) || (thing.IsCarried ? Crew.Now.At(thing.Body) : thing.At).Room == NightHands.Home);
        return $"{Now.Money} coins, earned {Front.State.Coins}, things {string.Join(" ", Bags.Now.State.Things.Where(IsKept).Select(t => t.What.ToString()).OrderBy(w => w))}";
    }

    static async Task<string> Ready()
    {
        if (IsHost)
        {
            GiveKey();
            Night.Now.Earn(500);
            hands.Must(Bags.Now.Give(Host, Good.Crow), "no slot for the crow");
            Day.SendMessage("BeginToTry");
        }
        await Heard("the last day", () => IsFresh && Now.Money == 500, 15f);
        await hands.Wait(1.5f);
        wealth = Wealth();
        return wealth;
    }

    // A step of its own: the door only opens when the other one is out of bed too.
    static Task Fresh() => Both("both out of their beds", async () =>
    {
        if (IsHost && Day.IsUnderway) Day.Again();
        // A chase that was kept: the door would lead back to it.
        else if (IsHost && Day.State.HasChase) Day.SendMessage("ForgetChase");
        await hands.Until("both in their beds", () => IsFresh, 20f);
        return "";
    }, () => IsFresh);

    static async Task LeaveHome()
    {
        SetDoor(true);
        await Heard("the road", () => Day.IsUnderway, 10f);
    }

    static async Task ToMirror()
    {
        await Fresh();
        await Both("to the mirror", async () =>
        {
            await LeaveHome();
            await hands.Wait(0.5f);
            House.Now.Bring(NightHands.FreeAt(NightRing.Mirror, NightHands.Before(NightRing.Mirror, NightRing.ToHall, 2.4f).At));
            await Heard("the mirror", () => Day.Is(EndStage.Mirror), 15f);
            await hands.Wait(1f);
            return "";
        }, () => Day.Is(EndStage.Mirror), () => { if (IsHost) Day.Next(EndStage.Road); });
    }

    // Without Gerald: he would take them in the middle of a case.
    static async Task ToChase()
    {
        await Fresh();
        await Both("to the chase", async () =>
        {
            await LeaveHome();
            while (IsHost && !Day.Is(EndStage.Chase))
            {
                Day.Next(Day.State.Stage);
                await Pause(0.5f);
            }
            if (IsHost) LordHunt.Now.End();
            await See("the chase", () => Day.Is(EndStage.Chase) && !SkipVote.IsWatching, 20f);
            await Pause(0.5f);
            await BeforeFrontDoor();
            return "";
        }, () => Day.Is(EndStage.Chase) && Crew.Now.Playing.Count == 2);
    }

    static async Task BeforeFrontDoor()
    {
        House.Now.Bring(Before(IsHost ? 1.2f : -1.2f, 5f));
        await hands.Until("both in the hall", () => Crew.Now.At(Host).Room == NightRing.Hall && Crew.Now.At(Guest).Room == NightRing.Hall, 10f);
        await hands.Wait(1f);
    }

    // The way of the menu: the host opens his kept game, and the guest knocks.
    static async Task StopAndGoOn(string when)
    {
        await Both($"the host stops {when}", async () =>
        {
            if (IsHost) Session.Home();
            await See("the menu", () => IsOut, 60f);
            await Pause(1f);
            return "";
        }, () => IsOut, () => { if (Session.IsTogether) Session.Home(); });
        await Both("the host opens again", async () =>
        {
            if (IsHost) await Knock();
            return "";
        });
        await Both("the guest knocks, and CONTINUE", async () =>
        {
            if (!IsHost) await Knock();
            await See("the other one", () => NetPlayer.Everybody.Count == 2, 40f);
            await Pause(1f);
            if (IsHost)
            {
                NightSave.Choose(true);
                NetWorld.Now.StartRpc();
            }
            await See("both in the castle", () => NightHands.IsPlaying && Crew.Now.Playing.Count == 2, Patience);
            Hunter.Now.enabled = false;
            hands.Must(NightHands.Me == me, $"has body {NightHands.Me} and not {me}");
            await hands.Until("the last day", () => IsFresh, 15f);
            await hands.Wait(1.5f);
            return "";
        }, () => NightHands.IsPlaying && Crew.Now.Playing.Count == 2);
    }

    static Task<string> AsBefore()
    {
        hands.Must(IsFresh, $"{Day.State.Stage}, {Now.Phase}, dead {Now.Dead}, control {NightHands.Mine.HasControl}");
        hands.Must(Wealth() == wealth, $"before the day: {wealth}");
        return Task.FromResult(Wealth());
    }

    static bool IsKeptAsLost => NightSave.Kept.Words[Array.IndexOf(NightSave.Kept.Names, Day.KeptName)].Contains("\"IsLost\":true");

    static async Task GuestLeaves()
    {
        if (!IsHost) Session.Home();
        await See(IsHost ? "the guest to be gone" : "the menu", () => IsHost ? IsAlone : IsOut, 40f);
        await Pause(1f);
    }

    static async Task<string> ComesIn()
    {
        if (IsHost)
        {
            await Heard("the guest in the castle", () => NetPlayer.Everybody.Count == 2 && NetPlayer.Everybody.TrueForAll(p => p.Stands == NightSave.Scene));
            await hands.Wait(1f);
            hands.Must(!Crew.Now.IsPlaying(Guest), "the guest plays along at once");
            return "he waits";
        }
        await Knock();
        await See("the castle", () => Crew.Now != null && House.Now != null && !Passage.IsShut, 60f);
        Hunter.Now.enabled = false;
        await hands.Until("the day of the host", () => Day.IsWayBack, 10f);
        await hands.Wait(1f);
        hands.Must(NightHands.Me == me, $"came back as {(Speaker)NightHands.Me} and not as {(Speaker)me}");
        hands.Must(!Crew.Now.IsIn && !NightHands.Mine.HasControl && IsHome, $"does not wait: in {NightHands.Name(NightHands.Here)}, plays {Crew.Now.IsIn}, control {NightHands.Mine.HasControl}");
        return $"waits as {(Speaker)me} in the {Day.State.Stage}";
    }

    // ---- Case 1

    // Under the bars of a film there may be nothing.
    static Canvas[] OnScreen => UnityEngine.Object.FindObjectsByType<Canvas>().Where(c => c.isActiveAndEnabled && c.renderMode == RenderMode.ScreenSpaceOverlay && c.sortingOrder < 4).ToArray();

    static async Task<string> Films(bool isSkipped)
    {
        float wide = Crew.Now.View.fieldOfView;
        Canvas[] shown = OnScreen;
        var over = new HashSet<string>();
        string seen = "";
        if (IsHost) Day.Next(EndStage.Mirror);
        foreach ((EndStage stage, float least) in films)
        {
            await See($"the {stage}", () => Day.State.Stage >= stage, 10f);
            float begun = Time.realtimeSinceStartup, presses = IsHost ? 2.5f : 0.8f;
            bool hasPressed = !isSkipped;
            await See($"the end of the {stage}", () => Day.State.Stage != stage, 40f, () =>
            {
                float since = Time.realtimeSinceStartup - begun;
                // The soul flies through what they see themselves.
                if (stage != EndStage.Flight && since > 1f) foreach (Canvas one in OnScreen) over.Add($"{one.name} in the {stage}");
                if (hasPressed || since < presses) return;
                hasPressed = true;
                WantSkip();
            });
            float took = Time.realtimeSinceStartup - begun;
            if (isSkipped) hands.Must(took > 2f && took < SkippedWithin, $"the {stage} took {took:0.0} s, with the last press after 2.5 s");
            else hands.Must(took > least, $"the {stage} was over after {took:0.0} s");
            seen += $"{stage} {took:0.0} s, ";
        }
        if (IsHost) LordHunt.Now.End();
        hands.Must(Day.Is(EndStage.Chase), $"{Day.State.Stage} after the films");
        await Pause(1f);
        hands.Must(over.Count == 0, $"over the film: {string.Join(", ", over)}");
        hands.Must(Mathf.Abs(Crew.Now.View.fieldOfView - wide) < 1f, $"the view was {wide:0} degrees wide and is {Crew.Now.View.fieldOfView:0}");
        hands.Must(Crew.Now.View.transform.localPosition.magnitude < 0.1f, "the view did not come back");
        hands.Must(NightHands.Mine.HasControl && !SkipVote.IsWatching, $"control {NightHands.Mine.HasControl}, still a film {SkipVote.IsWatching}");
        string[] gone = shown.Where(c => c != null && !c.enabled).Select(c => c.name).ToArray();
        hands.Must(gone.Length == 0, $"not back on the screen: {string.Join(", ", gone)}");
        return seen + $"view {Crew.Now.View.fieldOfView:0}";
    }

    // ---- Case 2

    static TalkNet WireOf(int body) => NetPlayer.Of((Speaker)body).GetComponent<TalkNet>();

    static async Task<string> Ghosts()
    {
        if (IsHost) Night.Now.Die(Guest, Crew.Now.At(Guest));
        await Heard("the guest dead", () => Crew.Now.IsGone(Guest), 10f);
        await hands.Wait(1f);
        string seen = $"guest dead: {await Talks(Guest)}";
        if (IsHost)
        {
            Bags.Now.Remove(BodyOf(Guest));
            Night.Now.Revive(Guest);
        }
        await Heard("the guest alive", () => !Night.Now.IsDead(Guest), 10f);
        await hands.Until("the control", () => !Spectate.Now.IsOn && NightHands.Mine.HasControl, 5f);
        await BeforeFrontDoor();

        if (IsHost) Night.Now.Die(Host, Crew.Now.At(Host));
        await Heard("the host dead", () => Crew.Now.IsGone(Host), 10f);
        await hands.Wait(1f);
        try
        {
            // With two there is always somebody to watch, so that is taken from him.
            if (IsHost)
            {
                Spectate.Now.enabled = false;
                typeof(Spectate).GetProperty("Body").SetValue(Spectate.Now, -1);
            }
            await Heard("that the host watches nobody", () => WireOf(Host).Watches == -1, 5f);
            return seen + $"; host dead and watches nobody: {await Talks(Host)}";
        }
        finally { Spectate.Now.enabled = true; }
    }

    // Both talk at once: a tone in the place of the microphone. The volume of this build is 0, so it is about what comes in and what is let through.
    static async Task<string> Talks(int dead)
    {
        TalkNet mine = WireOf(me), his = WireOf(other);
        var voice = his.GetComponentInChildren<TalkVoice>();
        var source = voice.GetComponent<AudioSource>();
        FieldInfo ghost = typeof(TalkVoice).GetField("isGhost", Hidden) ?? throw new Exception("TalkVoice has no isGhost any more: change TryTwoLastDay.");
        var piece = new float[TalkCodec.Frame];
        for (int i = 0; i < piece.Length; i++) piece[i] = 0.3f * Mathf.Sin(2f * Mathf.PI * 250f * i / TalkCodec.Rate);
        var state = new TalkCodec.State();
        var packet = new byte[TalkCodec.Size];
        float begun = Time.realtimeSinceStartup, loudest = 0f;
        int sent = 0, frames = 0, muted = 0, ghosts = 0;
        await See("the end of the talk", () => Time.realtimeSinceStartup > begun + 4f, 10f, () =>
        {
            float since = Time.realtimeSinceStartup - begun;
            for (; sent < since * TalkCodec.Rate / TalkCodec.Frame; sent++)
            {
                TalkCodec.Write(piece, (ushort)sent, false, ref state, packet);
                mine.Send(packet, TalkCodec.Decibels(piece, piece.Length));
            }
            // The other one can begin and end a moment earlier or later.
            if (since is < 1.5f or > 3f) return;
            frames++;
            loudest = Mathf.Max(loudest, his.Loudness);
            if (source.mute) muted++;
            if ((bool)ghost.GetValue(voice)) ghosts++;
        });
        hands.Must(loudest > 0.1f, $"nothing of the {OtherRole} comes in");
        hands.Must(muted == 0, $"the {OtherRole} is muted in {muted} of {frames} frames");
        hands.Must(ghosts == (dead == other ? frames : 0), $"the {OtherRole} is a ghost in {ghosts} of {frames} frames");
        return $"hears the {OtherRole}{(ghosts > 0 ? " as a ghost" : "")}, loud {loudest:0.0}";
    }

    // ---- Case 3

    static string AboutBomb => $"the bomb {Carried.Where}, held by {string.Join(" and ", Carried.Holders.Select(b => (Speaker)b))}";

    static async Task LayBomb(float far)
    {
        RoomSpot at = Before(0f, far);
        if (IsHost) BombRun.Now.Begin(at);
        await Heard("the bomb", () => Carried.Where == BombWhere.Lies && (Carried.At.At - at.At).magnitude < 0.1f, 5f);
        await hands.Wait(0.3f);
    }

    static async Task TakeBomb(int body)
    {
        if (body == me) BombRun.Now.Use(NightHands.Mine);
        await Heard($"{(Speaker)body} at the bomb", () => BombRun.Now.Holds(body), 5f);
    }

    static async Task<string> LeaderLeaves()
    {
        await LayBomb(5f);
        await TakeBomb(Guest);
        await TakeBomb(Host);
        await hands.Wait(1f);
        hands.Must(Carried.Holders.SequenceEqual(new[] { Guest, Host }), $"{AboutBomb}, the guest has to lead");
        string seen = AboutBomb;
        await GuestLeaves();
        if (!IsHost) return seen + ", then left";
        hands.Must(Carried.Where == BombWhere.Carried && Carried.Holders.SequenceEqual(new[] { Host }), $"after that {AboutBomb}");
        hands.Must(NightHands.Mine.HasControl, "the host cannot walk");
        return $"{seen}, then {AboutBomb}";
    }

    static async Task<string> LeavesInDoorway()
    {
        const float round = 0.45f, fromDoorway = 1.35f;
        await LayBomb(5f);
        await TakeBomb(Guest);
        if (!IsHost) House.Now.Bring(NightHands.Before(NightRing.Hall, NightRing.Front(NightRing.Hall), 0.6f));
        await hands.Wait(1.5f);
        string seen = AboutBomb;
        await GuestLeaves();
        if (!IsHost) return seen + ", then left";
        RoomSpot at = Carried.At;
        hands.Must(Carried.Where == BombWhere.Lies && Carried.Holders.Count == 0, $"after that {AboutBomb}");
        hands.Must(House.Now.Ground(at.Room).Stands(at.At, round, out _), $"it does not lie on free floor, at {at.At:0.0}");
        float nearest = Enumerable.Range(0, House.Ports(at.Room)).Min(port => (House.Now.PortOf(at.Room, port).At - at.At).magnitude);
        hands.Must(nearest > fromDoorway - 0.05f, $"it lies {nearest:0.0} m from a doorway");
        return $"{seen}, then it lies in {NightHands.Name(at.Room)}, {nearest:0.0} m from the nearest door";
    }

    // ---- Cases 9 and 5

    static async Task<string> SeeLostSheet()
    {
        await See("the lost sheet", () => Day.Is(EndStage.Lost) && UnityEngine.Object.FindAnyObjectByType<EndPage>() != null && Written() != "", 45f);
        hands.Must(Button("TRY AGAIN") != null == IsHost, "TRY AGAIN is not only for the host");
        return Written();
    }

    static async Task<string> ComesLate()
    {
        string seen = await ComesIn();
        // The guest first has to see that he waits.
        await hands.Wait(IsHost ? 4f : 0f);
        if (IsHost) Night.Now.Die(Host, Crew.Now.At(Host));
        await See("the film", () => Day.Is(EndStage.Dinner) && SkipVote.IsWatching, 40f);
        await Pause(1f);
        // Whoever waits has no say in it.
        if (IsHost) WantSkip();
        string sheet = await SeeLostSheet();
        hands.Must(!Crew.Now.IsPlaying(Guest), "the guest plays along before TRY AGAIN");
        await Pause(1.5f);
        if (IsHost) Button("TRY AGAIN").Used();
        await See("both beside the bomb", () => NightHands.IsPlaying && Crew.Now.Playing.Count == 2 && Day.Is(EndStage.Chase) && Now.Dead == 0 && NightHands.Here == NightRing.Mirror && NightHands.Mine.HasControl, 20f);
        if (IsHost) LordHunt.Now.End();
        await hands.Wait(1.5f);
        hands.Must(Crew.Now.IsIn && Crew.Now.Bodies[other].gameObject.activeInHierarchy, "the other one is not shown");
        return $"{seen}; sheet \"{sheet}\"; after TRY AGAIN both play, {Wealth()}";
    }

    static async Task<string> LeavesTheDead()
    {
        if (IsHost && !Night.Now.IsDead(Host)) Night.Now.Die(Host, Crew.Now.At(Host));
        await Heard("the host dead", () => Crew.Now.IsGone(Host), 10f);
        hands.Must(Day.Is(EndStage.Chase), $"{Day.State.Stage} while the guest lives");
        // The host sees himself dead a moment later than the guest does.
        if (!IsHost) await Pause(3f);
        await GuestLeaves();
        if (!IsHost) return "left";
        await See("the film", () => Day.Is(EndStage.Dinner), 10f);
        float begun = Time.realtimeSinceStartup;
        string sheet = await SeeLostSheet();
        float took = Time.realtimeSinceStartup - begun;
        hands.Must(took > 25f, $"the film was over after {took:0} s");
        return $"the film and the sheet after {took:0} s: \"{sheet}\"";
    }

    // ---- Case 6

    static async Task<string> UsesUp()
    {
        const Good bought = Good.Horn;
        if (IsHost)
        {
            hands.Must(Shop.Now.IsTrading, "Gerald does not trade");
            Shop.Now.Buy(bought);
        }
        await Heard($"the {bought} with the host", () => Bags.Now.Has(Host, bought) && Wealth() != wealth, 5f);
        string seen = Wealth();
        await LeaveHome();
        await BackInHall();
        if (IsHost)
        {
            await Hold(bought);
            Bags.Now.Spend(Host);
        }
        await Heard($"the {bought} gone", () => !Bags.Now.Has(Host, bought), 5f);
        await hands.Wait(1f);
        if (!IsHost) return $"{seen}, then without the {bought}";
        House.Now.Bring(NightHands.Inside(NightHands.Home));
        await hands.Until("the game to be kept", () => IsKeptAsLost, 5f);
        return $"{seen}, then without the {bought}, kept with {NightSave.Kept.Money} coins";
    }

    // ---- Cases 8 and 4

    static async Task LightFuse()
    {
        await LayBomb(3f);
        await TakeBomb(Guest);
        if (!IsHost)
        {
            House.Now.Bring(Before(0f, 2f));
            await hands.Wait(0.7f);
        }
        // The guest keeps the key down.
        await See("the fuse and the film", () =>
        {
            if (!IsHost && Front.State.Left < 0f) Front.Use(NightHands.Mine);
            return Front.State.Left >= 0f && SkipVote.IsWatching;
        }, 20f);
    }

    static async Task<string> BangAndBack()
    {
        await LightFuse();
        await Pause(IsHost ? 1.5f : 0.5f);
        WantSkip();
        await See("the bang", () => Front.State.IsOpen && Day.Is(EndStage.Out) && !SkipVote.IsWatching, 8f);
        await Pause(1f);
        hands.Must(NightHands.Mine.HasControl && !Front.State.IsOver, $"control {NightHands.Mine.HasControl}, over {Front.State.IsOver}");
        BringHome();
        await hands.Until("both in the bedroom", () => Crew.Now.At(Host).Room == NightHands.Home && Crew.Now.At(Guest).Room == NightHands.Home, 5f);
        if (IsHost) await hands.Until("the game to be kept", () => IsKeptAsLost, 5f);
        await hands.Wait(1f);
        return $"the front door is open, {Day.State.Stage}";
    }

    static async Task<string> ShutAgain()
    {
        string seen = await AsBefore();
        hands.Must(!Front.State.IsOpen && Front.Solid.enabled, "the front door is still open");
        return $"{seen}, the front door is {(Front.State.IsOpen ? "open" : "shut")}";
    }

    static async Task<string> LeavesTheFuse()
    {
        if (IsHost) Night.Now.Die(Host, Crew.Now.At(Host));
        await Heard("the host dead", () => Crew.Now.IsGone(Host), 10f);
        await LightFuse();
        await Pause(1f);
        await GuestLeaves();
        if (!IsHost) return "lit the fuse and left";
        hands.Must(!Front.State.IsOpen, "the guest left after the bang");
        await See("the end", () => Front.State.IsOver, 30f);
        hands.Must(Front.State.Out == 0 && Front.State.There == 1 << Host, $"there {Front.State.There} and out {Front.State.Out}");
        await See("the sheet", () => Button("MAIN MENU") != null, 40f);
        await Pause(1f);
        string sheet = Written();
        hands.Must(Crew.Now.View.transform.position.x > ViewOfMorning, $"behind the sheet is not the morning, the view is at {Crew.Now.View.transform.position:0}");
        hands.Must(!NightSave.Has, "the game that is over is still kept");
        Button("MAIN MENU").Used();
        await See("the menu", () => IsOut, 60f);
        return $"sheet \"{sheet}\", then the menu";
    }
}
#endif
