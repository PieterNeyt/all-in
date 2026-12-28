#if ALLIN_TOUR
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

// Only in the test build: the short run of AgentScripts/night-two.sh, one night and a bit with everything that can break the game together: caught, on a hook, dead, brought back, and nobody left. The steps that night-exe.sh has too are those of NightTour.
public static partial class NightTour
{
    // Made by others and by name, so that this also compiles without it. What is not there makes its step wrong.
    static readonly Type minions = Type.GetType("Minions");
    static readonly MethodInfo carries = minions?.GetMethod("Has", new[] { typeof(int) });
    static readonly PropertyInfo colour = typeof(NetPlayer).GetProperty("Colour");
    static readonly MethodInfo turnColour = typeof(NetPlayer).GetMethod("TurnColour");

    static bool IsCarried(int body) => carries != null && (bool)carries.Invoke(minions.GetProperty("Now").GetValue(null), new object[] { body });

    const float LongestTwo = 385f, HeadHigh = 1.7f;

    // -two host|guest folder
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void BeginTwo() => Run("-two", LongestTwo, PlayTwo);

    static async Task PlayTwo()
    {
        await Both("on the network, the driver and the tourist", ConnectTwo, () => Session.IsTogether && NetPlayer.Everybody.Count == 2);
        await Both("in the bedroom", Arrive, () => NightHands.IsPlaying && Crew.Now.Playing.Count == 2);
        await Same("at the start");
        await Both("the guest finds the key", FindKey, () => Now.HasKey, GiveKey);
        await Both("both get out", Stare, () => Now.Phase == NightPhase.Out, () => SetDoor(true));

        await Both("the host lets the car honk", Honk);
        await Both("the guest blinds him with a photo", Photo, IsHeAway, SendAway);
        await Both("the guest is caught", () => Taken(Guest), () => Night.Now.IsTied(Guest), CatchGuest);
        await Free("the host gets the guest down", true);
        await Both("back in the hall", BackInHall);
        await Both("the guest is caught for the last time", KillGuest, () => Crew.Now.IsGone(Guest), () => { if (IsHost) Night.Now.Die(Guest, Crew.Now.At(Guest)); });
        await Both("the demon goes away", CalmDown);
        await Same("with the guest dead");
        await Both("the host lays the body on the circle", CarryBody, () => Ritual.Now.Laid() != null, () =>
        {
            if (!IsHost) return;
            Bags.Now.Remove(BodyOf(Guest));
            Bags.Now.Lay(Goods.BodyOf(Guest), Ritual.Now.Middle);
        });
        await Both("the host brews", Brew, () => Bags.Now.Has(Host, Good.Brew), () => { if (IsHost) Bags.Now.Give(Host, Good.Brew); });
        await Both("the ritual, and the guest lives", ReviveGuest, () => !Night.Now.IsDead(Guest), () =>
        {
            if (!IsHost) return;
            if (BodyOf(Guest) is BagThing body) Bags.Now.Remove(body);
            Night.Now.Revive(Guest);
        });
        await Same("with the guest alive again");
        await Both("up to the hall, first the host", UpToHall);

        await Both("midnight, both see him change", Turns);
        await Both("one o'clock, the host at home and the guest outside", OneOClock, () => Now.Phase == NightPhase.Home && Night.Now.IsDead(Guest), EndOutside);
        await Same("after the first night");
        await SameNew("after the first night");

        await Both("the second night, and the guest is still dead", NextWithDead, () => IsRunning, () => SetDoor(true));
        await Both("nobody is left", NobodyLeft, () => IsOver() && Now.Dead == 0);
        await Same("at the end");
        await hands.Step("goodbye", async () =>
        {
            if (IsHost) await hands.Until("the guest to leave", () => NetPlayer.Everybody.Count == 1, 40f);
            return "";
        });
    }

    // The two whose key does something that both see.
    static async Task<string> ConnectTwo()
    {
        await Knock();
        if (IsHost) NetPlayer.Mine.Take(Speaker.Driver);
        // night-exe.sh starts the guest when it reads this.
        Say("on the network");
        await hands.Until("the other one", () => NetPlayer.Everybody.Count == 2, Patience);
        await hands.Wait(1f);
        for (int i = 0; !IsHost && i < Crew.Most && NetPlayer.Mine.Who != Speaker.Tourist; i++)
        {
            NetPlayer.Mine.TurnRpc(1);
            await hands.Wait(0.7f);
        }
        if (!IsHost) turnColour?.Invoke(NetPlayer.Mine, new object[] { 1 });
        await hands.Until("the driver and the tourist", () => NetPlayer.Of(Speaker.Driver) != null && NetPlayer.Of(Speaker.Tourist) != null, 10f);
        (me, other) = IsHost ? ((int)Speaker.Driver, (int)Speaker.Tourist) : ((int)Speaker.Tourist, (int)Speaker.Driver);
        hands.Must((int)NetPlayer.Mine.Who == me, $"is {NetPlayer.Mine.Who}");
        await hands.Wait(1f);
        if (IsHost)
        {
            NightSave.Choose(false);
            NetWorld.Now.StartRpc();
        }
        return $"{(Speaker)me}, with {(Speaker)other}";
    }

    static RoomSpot InHall(float aside)
    {
        RoomSpot inside = NightHands.Inside(NightRing.Hall);
        return NightHands.FreeAt(NightRing.Hall, inside.At + Quaternion.Euler(0f, inside.Turn, 0f) * new Vector3(aside, 0f, 0.8f));
    }

    // Walking there is for night-exe.sh.
    static async Task<string> BackInHall()
    {
        House.Now.Bring(InHall(IsHost ? 1f : -1f));
        await hands.Until("both in the hall", () => NightHands.Here == NightRing.Hall && Crew.Now.At(other).Room == NightRing.Hall, 5f);
        await hands.Wait(0.5f);
        return "";
    }

    // ---- Abilities, with the key itself

    static async Task<string> Honk()
    {
        await BackInHall();
        Hunter.Now.enabled = true;
        if (IsHost)
        {
            await hands.Until("the hunter to begin", () => Hunter.Now.State.Mood != HunterMood.Away, 10f);
            await hands.Push(Do.Skill);
        }
        await Heard("the horn", () => Skills.Now.State.Honks == 1, 15f);
        hands.Must(Skills.Now.Left(Host) == 0, $"the driver still has {Skills.Now.Left(Host)}");
        if (IsHost) hands.Must(Hunter.Now.State.Mood == HunterMood.Listens, $"he {Hunter.Now.State.Mood} and does not go to look");
        return $"he {Hunter.Now.State.Mood} in {NightHands.Name(Hunter.Now.State.At.Room)}";
    }

    static async Task<string> Photo()
    {
        bool IsBlind() => Hunter.Now.State.Dazed > 0f && Skills.Now.State.Flashes[Guest] > 0;
        if (IsHost)
        {
            Hunter.Now.State.At = Before(Crew.Now.At(Guest));
            await Heard("the flash", IsBlind, 12f);
            // The guest has to see him lie as well.
            await hands.Wait(1f);
            SendAway();
            await hands.Until("him going away", IsHeAway, 3f);
            return "saw him go down";
        }
        bool isNear() => Hunter.Now.State.At.Room == NightHands.Here && (Hunter.Now.State.At.At - NightHands.At.At).magnitude < SkillRules.FlashReach;
        await hands.Until("him in the hall", isNear, 8f);
        for (int i = 0; i < SkillRules.Photos && !IsBlind(); i++)
        {
            NightHands.LookAt(House.Now.World(Hunter.Now.State.At) + Vector3.up * HeadHigh);
            await hands.Frame();
            await hands.Push(Do.Skill);
            for (float t = NightHands.Clock + 1f; !IsBlind() && NightHands.Clock < t;) await hands.Frame();
        }
        hands.Shoot("flash");
        int took = Skills.Now.State.Flashes[Guest];
        hands.Must(IsBlind(), $"{took} photos, and he is not blind");
        hands.Must(Skills.Now.Left(Guest) == SkillRules.Photos - took, $"{Skills.Now.Left(Guest)} photos left after {took}");
        await hands.Until("him going away", IsHeAway, 10f);
        return $"{took} photos";
    }

    // Once he was sent away he does not begin again in the same night.
    static bool IsHeAway() => Hunter.Now.State.Mood == HunterMood.Away;

    static void SendAway()
    {
        if (IsHost) Rules.GoAway();
    }

    // Floor that is in sight and not behind the host, too far to take him at once.
    static RoomSpot Before(RoomSpot him)
    {
        NpcGround ground = House.Now.Ground(him.Room);
        Vector3 toHost = Crew.Now.At(Host).At - him.At;
        foreach (float far in new[] { 5f, 4f, 3f })
            for (int i = 0; i < 16; i++)
            {
                Vector3 way = Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward;
                if (Vector3.Angle(way, toHost) > 50f && ground.Stands(him.At + way * far, 0.35f, out Vector3 floor) && ground.Sees(him.At, floor)) return new RoomSpot(him.Room, floor, i * 22.5f + 180f);
            }
        throw new NightHands.Trouble($"no floor for the demon before {him.At:0.0} in {NightHands.Name(him.Room)}");
    }

    // ---- Caught

    // He is put beside him. From there on everything is the game: the scare, the minion, the way to the hook, the ropes.
    static async Task<string> Taken(int whom)
    {
        hands.Must(carries != null, "this build has no minion");
        int where = Crew.Now.At(whom).Room;
        if (IsHost)
        {
            Hunter.Now.State.At = Beside(Crew.Now.At(whom));
            Grab(whom);
        }
        await Heard($"him with {(Speaker)whom}", () => Hunter.Now.State.Mood == HunterMood.Drags && Hunter.Now.State.Prey == whom, 10f);
        float begun = NightHands.Clock, carried = 0f;
        bool isShot = false;
        while (!Night.Now.IsTied(whom))
        {
            float since = NightHands.Clock - begun;
            if (since > 45f) throw new NightHands.Trouble("waited 45 s for the ropes");
            if (IsCarried(whom)) carried += Time.deltaTime;
            // The minion has him now, and the other one has to stay free.
            if (Hunter.Now.State.Mood is not (HunterMood.Drags or HunterMood.Away)) SendAway();
            if (!isShot && since > 5f)
            {
                isShot = true;
                hands.Shoot($"carried {(Speaker)whom}");
            }
            await hands.Frame();
        }
        float took = NightHands.Clock - begun;
        await hands.Wait(1.5f);
        hands.Must(carried > 1f, $"a minion had him for {carried:0.0} s");
        hands.Must(!IsCarried(whom), "the minion still has him");
        hands.Must(!Bags.Now.State.Things.Exists(t => t.Body == whom), "what he had did not fall");
        hands.Must(Now.Tied == 1 << whom, $"tied {Now.Tied}");
        Hangs(whom);
        hands.Must(HookRoom(whom) != where, "he hangs in the room where he was caught");
        hands.Must(Now.Lives[whom] == NightRules.Lives - 1, $"{Now.Lives[whom]} lives left");
        return $"in {NightHands.Name(where)}, {took:0.0} s until he hangs in {NightHands.Name(HookRoom(whom))}, {carried:0.0} s with the minion, {Now.Left:0} s left";
    }

    // ---- Dead

    static BagThing BodyOf(int body) => Bags.Now.State.Things.Find(t => t.What == Goods.BodyOf(body));

    static void MustWatch(int room)
    {
        hands.Must(Spectate.Now.IsOn && Spectate.Now.Body == Host, $"he watches {Spectate.Now.Body}");
        hands.Must(NightHands.Here == room && !NightHands.Mine.HasControl, $"he watches in {NightHands.Name(NightHands.Here)}, control {NightHands.Mine.HasControl}");
    }

    static async Task<string> KillGuest()
    {
        RoomSpot stood = Crew.Now.At(Guest);
        if (IsHost)
        {
            Now.Lives[Guest] = 1;
            Hunter.Now.State.At = Beside(stood);
            Grab(Guest);
        }
        await Heard("the last blow", () => LastBlow.Now.Has(Guest), 5f);
        await hands.Wait(2.5f);
        hands.Shoot("last blow");
        await hands.Until("the guest to be dead", () => Crew.Now.IsGone(Guest), 10f);
        if (IsHost) SendAway();
        await hands.Until("his body to lie there", () => BodyOf(Guest) != null, 2f);
        await hands.Wait(1f);
        RoomSpot lies = BodyOf(Guest).At;
        hands.Must(IsRunning, $"{Now.Phase} while the host lives");
        hands.Must(lies.Room == stood.Room && (lies.At - stood.At).magnitude < 3f, $"his body lies in {NightHands.Name(lies.Room)} at {lies.At:0.0}, he stood at {stood.At:0.0}");
        hands.Shoot("dead");
        if (!IsHost) MustWatch(Crew.Now.At(Host).Room);
        else hands.Must(NightHands.Mine.HasControl && !Crew.Now.Bodies[Guest].gameObject.activeSelf, "the dead one still stands there");
        return $"his body lies in {NightHands.Name(lies.Room)}";
    }

    // ---- Back again, see Ritual

    static async Task Hold(Good good)
    {
        BagThing thing = NightHands.Mines.Find(t => t.What == good) ?? throw new NightHands.Trouble($"he has no {good}");
        if (Bags.Now.State.Chosen[me] != thing.Slot) await hands.Push(Do.Slot1 + thing.Slot);
        await hands.Until($"the {good} in his hand", () => Bags.Now.Held(me) == good, 2f);
    }

    static async Task<string> CarryBody()
    {
        if (IsHost)
        {
            BagThing body = BodyOf(Guest);
            await hands.Take(body.Id);
            await Hold(body.What);
            await hands.Go(NightRing.Ritual);
            await hands.Click(Ritual.Now.Look);
        }
        await Heard("the body on the circle", () => Ritual.Now.Laid() != null);
        await hands.Wait(0.5f);
        hands.Shoot("on the circle");
        if (!IsHost) MustWatch(NightRing.Ritual);
        return "";
    }

    static async Task<string> Brew()
    {
        if (IsHost)
        {
            if (NightHands.Here != NightRing.Ritual) House.Now.Bring(NightHands.Inside(NightRing.Ritual));
            // What Gerald sells for it; that he does is for TryBreak.
            if (!Bags.Now.Give(Host, Good.SoulWick)) throw new NightHands.Trouble("no slot for the Soul wick");
            await Hold(Good.SoulWick);
            for (int i = 1; i <= Ritual.Things; i++)
            {
                await hands.Click(Kettle.Now);
                await hands.Until($"thing {i} in the kettle", () => Ritual.Now.State.Thrown == i, 2f);
            }
            await hands.Says(Kettle.Now);
            try
            {
                await hands.Down(Do.Use);
                await hands.Until("the brew", () => Ritual.Now.State.HasBrew, 18f);
            }
            finally { await hands.Up(); }
            await hands.Click(Kettle.Now);
        }
        await Heard("the brew with the host", () => Bags.Now.Has(Host, Good.Brew));
        return "";
    }

    static async Task<string> ReviveGuest()
    {
        if (IsHost)
        {
            await Hold(Good.Brew);
            await hands.Click(Ritual.Now.Look);
        }
        await Heard("the ritual", () => Ritual.Now.State.Plays);
        await hands.Wait(6f);
        hands.Shoot("ritual");
        hands.Must(RitualScene.Now.Body == Guest && RitualScene.Now.By == Host, $"the scene is of {RitualScene.Now.Body} by {RitualScene.Now.By}");
        await hands.Until("the guest to live", () => !Night.Now.IsDead(Guest), RitualScene.Lasts);
        await hands.Until("the end of it, and the control", () => !Ritual.Now.IsPlaying && NightHands.Mine.HasControl, 8f);
        await hands.Wait(0.5f);
        hands.Shoot("alive");
        hands.Must(Now.Lives[Guest] == NightRules.Lives, $"{Now.Lives[Guest]} lives");
        hands.Must(BodyOf(Guest) == null && !Bags.Now.Has(Host, Good.Brew), "his body or the brew is still there");
        hands.Must(!Spectate.Now.IsOn && Crew.Now.At(Guest).Room == NightRing.Ritual, $"watches {Spectate.Now.IsOn}, the guest is in {NightHands.Name(Crew.Now.At(Guest).Room)}");
        if (IsHost) hands.Must(Crew.Now.Bodies[Guest].gameObject.activeInHierarchy, "the guest lives and is not shown");
        return "both can walk";
    }

    static async Task<string> UpToHall()
    {
        if (!IsHost)
        {
            await hands.WalkTo(NightHands.Inside(NightRing.Ritual), 0.4f);
            await Heard("the host in the hall", () => Crew.Now.At(Host).Room == NightRing.Hall, 40f);
        }
        await hands.Go(NightRing.Hall);
        return "";
    }

    // The film left the clock at a minute to one.
    static async Task<string> OneOClock()
    {
        if (IsHost) BringHome();
        else House.Now.Bring(InHall(-1f));
        await hands.Until("each in his place", () => Crew.Now.At(Host).Room == NightHands.Home && Crew.Now.At(Guest).Room == NightRing.Hall, 5f);
        int number = Now.Number;
        if (IsHost)
        {
            Now.Late = 2f;
            // Also tells the guest.
            Night.Now.Earn(0);
        }
        await Heard("one o'clock", () => LastBlow.Now.Has(Guest), 8f);
        await hands.Until("the night to be over", () => Now.Phase == NightPhase.Home && Crew.Now.IsGone(Guest), 15f);
        await hands.Wait(1.5f);
        hands.Shoot("after one");
        hands.Must(Now.Number == number && Now.Dead == 1 << Guest, $"night {Now.Number}, dead {Now.Dead}");
        hands.Must(BodyOf(Guest)?.At.Room == NightRing.Hall, "his body does not lie in the hall");
        if (!IsHost) MustWatch(NightHands.Home);
        else
        {
            hands.Must(IsHome && NightHands.Mine.HasControl, "the host cannot walk after the night");
            hands.Must(NightSave.Has && NightSave.Kept.Number == number && NightSave.Kept.Dead == 1 << Guest, "that the guest is dead was not kept");
        }
        return $"night {number} over, the guest is dead";
    }

    static void EndOutside()
    {
        if (!IsHost) return;
        if (!Night.Now.IsDead(Guest)) Night.Now.Die(Guest, Crew.Now.At(Guest));
        EndIt();
    }

    static async Task<string> NextWithDead()
    {
        int number = Now.Number;
        if (IsHost)
        {
            await hands.ClickDoor(NightHands.Home, DoorOut);
            await hands.Go(NightRing.Hall);
        }
        await Heard("the clock to run", () => Now.Phase == NightPhase.Out, 25f);
        hands.Must(Now.Number == number + 1 && Now.Dead == 1 << Guest, $"night {Now.Number} after night {number}, dead {Now.Dead}");
        await hands.Until("both in the hall", () => NightHands.Here == NightRing.Hall, 15f);
        if (!IsHost) MustWatch(NightRing.Hall);
        return $"night {Now.Number}, his body lies in {NightHands.Name(BodyOf(Guest).At.Room)}";
    }

    static async Task<string> NobodyLeft()
    {
        int had = 0;
        if (IsHost)
        {
            Night.Now.Earn(51);
            had = Now.Money;
            Now.Lives[Host] = 1;
            Hunter.Now.enabled = true;
            Hunter.Now.State.At = Beside(Crew.Now.At(Host));
            Grab(Host);
        }
        await Heard("the last blow", () => LastBlow.Now.Has(Host), 5f);
        await hands.Until("the night to be over", () => Now.Phase == NightPhase.Home, 15f);
        await hands.Until("him to get up in his bed", () => NightHands.Mine.HasControl, 8f);
        await hands.Wait(1f);
        hands.Shoot("awake again");
        hands.Must(IsHome && !Spectate.Now.IsOn && Now.Dead == 0, $"in {NightHands.Name(NightHands.Here)}, watches {Spectate.Now.IsOn}, dead {Now.Dead}");
        hands.Must(Crew.Now.Bodies[other].gameObject.activeInHierarchy, "the other one is not shown");
        hands.Must(!Bags.Now.State.Things.Exists(t => Goods.IsBody(t.What)), "a body still lies there");
        if (IsHost) hands.Must(Now.Money == had / 2, $"{had} coins became {Now.Money}");
        return $"both awake, {Now.Money} coins, {Now.Lost} lost";
    }

    // ---- What Seen does not have

    static Task<bool> SameNew(string when) => hands.Step($"abilities and name colours the same {when}", async () =>
    {
        var lines = new List<string> { $"used {string.Join(" ", Skills.Now.State.Used)}, honks {Skills.Now.State.Honks}, flashes {string.Join(" ", Skills.Now.State.Flashes)}" };
        if (colour != null) lines.Add($"colours {string.Join(" ", NetPlayer.Everybody.OrderBy(p => p.OwnerClientId).Select(p => colour.GetValue(p)))}");
        string mine = string.Join("; ", lines), theirs = await Swap(mine);
        hands.Must(mine == theirs, $"at the {OtherRole}: {theirs}");
        return mine;
    });
}
#endif
