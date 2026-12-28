#if ALLIN_TOUR
using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Only in the test build: the end at the front door, a host and a guest, castle after castle in one run. AgentScripts/night-end.sh starts it.
// Every castle has one of the cases below; the guest lights the fuse in the even ones. The next castle comes by AGAIN on the sheet, once by the main menu.
public static partial class NightTour
{
    const float LongestEnd = 2900f;
    const int Castles = 20, Cases = 10;
    static readonly string[] cases = { "the guest first", "the host first", "the guest stays inside", "the host stays inside", "the guest hangs", "the guest is dead", "the host is dead", "he hunts at the porch", "large loot", "out of the rooms beside the door" };

    static int castle;
    static GreatDoor Front => GreatDoor.Now;
    static int Case => castle % Cases;
    // Who goes out first, or alone.
    static bool IsGuestFirst => Case is 0 or 3 or 6 or 7 or 8;
    static bool IsFirst => IsGuestFirst != IsHost;
    static bool IsLateLeft => Case is 2 or 3 or 4;
    static bool IsSomebodyDead => Case is 5 or 6;
    static bool AmDead => Case == 5 && !IsHost || Case == 6 && IsHost;
    static float FarOut(int body) => Front.transform.InverseTransformPoint(House.Now.World(Crew.Now.At(body))).z;

    // -end host|guest folder
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void BeginEnd() => Run("-end", LongestEnd, PlayEnd);

    static async Task PlayEnd()
    {
        AutoQuality.IsHeld = true;
        await Both("on the network", ConnectTwo, () => Session.IsTogether && NetPlayer.Everybody.Count == 2);
        for (castle = 0; castle < Castles; castle++)
        {
            string at = $"{castle + 1} {cases[Case]}: ";
            await Both(at + "in the bedroom", Arrive, () => NightHands.IsPlaying && Crew.Now.Playing.Count == 2);
            await Both(at + "to the hall", Deal, () => IsRunning && NightHands.Here == NightRing.Hall, () => { SetDoor(true); if (NightHands.IsPlaying) House.Now.Bring(InHall(IsHost ? 1f : -1f)); });
            await Both(at + "the fuse and the bang", Blow, () => Front.State.IsOpen, () => { if (IsHost) Front.State.IsOpen = true; });
            await Both(at + "the first one outside", FirstOut, () => Front.IsOut(First) || Front.State.IsOver, () => { if (IsFirst) House.Now.Bring(Porch); });
            if (Case == 7)
            {
                await Both(at + "he comes", Hunted);
                await Both(at + "he goes away", Gone, () => !Night.Now.IsTied(Host) && Hunter.Now.State.Mood == HunterMood.Away, () => { if (IsHost) { Rules.GoAway(); Night.Now.Untie(Host); } });
            }
            await Both(at + "the end", End, () => Front.State.IsOver, () => { if (!AmDead && !Night.Now.IsTied(me)) House.Now.Bring(Porch); });
            await Both(at + "the sheet", Sheet);
            await SameEnd(at + "the same end at both");
            if (castle == Castles - 1) break;
            if (castle == Castles / 2 - 1)
            {
                await Both(at + "MAIN MENU of the host takes both there", HostHome, () => AtMenu() && !Session.IsTogether, Session.Home);
                await hands.Wait(IsHost ? 1f : 4f);
                await Both(at + "on the network again", ConnectTwo, () => Session.IsTogether && NetPlayer.Everybody.Count == 2);
            }
            else await Both(at + "AGAIN takes both to the gate", OnceMore, () => AtMenu() && NetPlayer.Everybody.Count == 2);
        }
        await Both("MAIN MENU of the guest, and then of the host", GuestHome);
    }

    static Vector3 AtDoor => House.Now.Rooms[NightRing.Hall].transform.InverseTransformPoint(Front.transform.position);
    static RoomSpot Before(float aside, float far) => NightHands.FreeAt(NightRing.Hall, AtDoor + new Vector3(aside, 0f, far));
    static bool AtMenu() => SceneManager.GetActiveScene().name == Session.Menu && !Passage.IsUnderWay && !Passage.IsShut;
    static PaperButton Button(string words) => UnityEngine.Object.FindObjectsByType<PaperButton>().FirstOrDefault(b => b.GetComponentInChildren<Text>()?.text == words);

    // Another castle every time, also with rooms beside the front door.
    static async Task<string> Deal()
    {
        hands.Must(!Front.State.IsOpen && !Front.State.IsOver, "the front door is open already");
        if (IsHost)
        {
            foreach (Locks.Kind kind in Locks.All) Night.Now.Unlock(kind.Room);
            Now.Order = House.Now.Deal((uint)(castle + 101) * 7919u, Now.Opened);
            Night.Now.Earn(0);
            await hands.Wait(1f);
            GiveKey();
            await hands.Until("the key", () => Now.HasKey, 3f);
            SetDoor(true);
        }
        await Heard("the clock to run", () => Now.Phase == NightPhase.Out, 30f);
        await hands.Wait(0.3f);
        House.Now.Bring(InHall(IsHost ? 1f : -1f));
        await hands.Until("both in the hall", () => Crew.Now.At(Host).Room == NightRing.Hall && Crew.Now.At(Guest).Room == NightRing.Hall, 10f);
        return $"order {string.Join(" ", Now.Order)}";
    }

    const int PortBeside = NightRing.FrontRight;
    static bool HasRoomBeside => House.Now.Behind(NightRing.Hall, PortBeside, out _) != NightRing.Stone;

    static async Task<string> Blow()
    {
        bool isMine = castle % 2 == 0 != IsHost;
        int whose = castle % 2 == 0 ? Guest : Host;
        if (IsHost && !Bags.Now.Give(whose, Good.Dynamite)) throw new NightHands.Trouble("no slot for the dynamite");
        House.Now.Bring(isMine ? Before(0f, 1.8f) : Before(IsHost ? 2f : -2f, 6f));
        await Heard("the dynamite", () => Bags.Now.Has(whose, Good.Dynamite), 5f);
        await hands.Wait(0.4f);
        if (isMine)
        {
            await Hold(Good.Dynamite);
            await hands.Says(Front);
            await hands.Push(Do.Use);
        }
        await Heard("the fuse", () => Front.State.Left >= 0f || Front.State.IsOpen, 15f);
        if (Case == 9 && HasRoomBeside) await hands.Through(NightRing.Hall, PortBeside);
        else if (isMine) await hands.WalkTo(Before(IsHost ? 2f : -2f, 6f), 0.5f);
        await Heard("the bang", () => Front.State.IsOpen, 12f);
        await hands.Wait(1f);
        hands.Must(NightHands.Mine.HasControl, "he cannot walk after the bang");
        if (Case == 8)
        {
            if (IsHost) hands.Must(Bags.Now.Give(Guest, Good.GoldChair) && Bags.Now.Give(Host, Good.GoldClock), "nothing large in their arms");
            await Heard("something large with both", () => Bags.Now.Has(Guest, Good.GoldChair) && Bags.Now.Has(Host, Good.GoldClock), 5f);
        }
        if (Case == 4)
        {
            CatchGuest();
            await Heard("the ropes", () => Night.Now.IsTied(Guest), 10f);
        }
        if (IsSomebodyDead)
        {
            int dies = Case == 5 ? Guest : Host;
            if (IsHost) Night.Now.Die(dies, Crew.Now.At(dies));
            await Heard("one dead", () => Crew.Now.IsGone(dies), 10f);
        }
        await hands.Wait(0.5f);
        return $"lit by the {(castle % 2 == 0 ? "guest" : "host")}, in {NightHands.Name(NightHands.Here)}, {Now.Phase}";
    }

    static int First => IsGuestFirst ? Guest : Host;
    static RoomSpot Porch => new RoomSpot(NightRing.Hall, AtDoor + Vector3.back * 2.2f);

    static async Task<string> FirstOut()
    {
        if (IsFirst)
        {
            await StepOut();
            if (IsSomebodyDead) return "";
            hands.Must(NightHands.Mine.HasControl && !Front.State.IsOver, "it ends while the other one is still inside");
            await LookBack();
            return "";
        }
        await Heard("the other one outside", () => Front.IsOut(First) || Front.State.IsOver, 30f);
        if (AmDead || Night.Now.IsTied(me)) return "";
        await hands.Wait(1.5f);
        hands.Must(!Front.State.IsOver, "it ends while he is still inside");
        return await SeeOutside();
    }

    static async Task<string> End()
    {
        float begun = NightHands.Clock;
        if (IsLateLeft)
        {
            await Heard("the clock of who waits", () => Front.State.Ends >= 0f, 40f);
            hands.Shoot($"waits {castle + 1}");
            await hands.Until("the last seconds", () => Front.State.Ends < 10f, 60f);
            hands.Shoot($"last seconds {castle + 1}");
        }
        else if (!IsFirst && !AmDead) await StepOut();
        await hands.Until("the end", () => Front.State.IsOver, 15f);
        float took = NightHands.Clock - begun;
        hands.Must(!IsLateLeft || took > 40f, $"it waited only {took:0} s");
        return $"after {took:0} s, {(AmDead ? "dead" : $"at {Front.transform.InverseTransformPoint(NightHands.Mine.transform.position):0.0} of the door")}, the other one at {FarOut(other):0.0}";
    }

    static async Task StepOut()
    {
        if (NightHands.Here != NightRing.Hall)
        {
            House.Now.Behind(NightRing.Hall, PortBeside, out int own);
            await hands.Through(NightHands.Here, own);
        }
        float aside = IsHost ? 1.2f : -1.2f;
        await hands.Straight(House.Now.World(new RoomSpot(NightRing.Hall, AtDoor + new Vector3(aside, 0f, 1.5f))), 0.4f);
        try { await hands.Straight(Front.transform.TransformPoint(aside, 0f, -2.2f), 0.3f); }
        catch (NightHands.Trouble) when (Front.State.IsOver) { }
        await hands.Wait(0.3f);
        if (!Front.IsOut(me)) throw new NightHands.Trouble($"NOT OUT: in {NightHands.Name(NightHands.Here)} at {Front.transform.InverseTransformPoint(NightHands.Mine.transform.position):0.0} of the door");
    }

    static async Task LookBack()
    {
        foreach (float turn in new[] { 0f, IsHost ? -50f : 50f, 180f })
        {
            NightHands.LookAt(NightHands.Mine.Eye.position + Front.transform.rotation * Quaternion.Euler(0f, turn, 0f) * Vector3.forward * 5f);
            await hands.Wait(0.4f);
            hands.Shoot($"porch {castle + 1} {turn:0}");
            await hands.Wait(0.1f);
        }
    }

    static async Task<string> SeeOutside()
    {
        if (NightHands.Here != NightRing.Hall) return $"cannot see it from {NightHands.Name(NightHands.Here)}";
        await hands.WalkTo(Before(0f, 4f), 0.4f);
        Player him = Crew.Now.Bodies[other];
        NightHands.LookAt(him.Eye.position);
        await hands.Wait(0.4f);
        hands.Shoot($"sees him outside {castle + 1}");
        float off = (him.transform.position - House.Now.World(Crew.Now.At(other))).magnitude, z = Front.transform.InverseTransformPoint(him.transform.position).z;
        hands.Must(him.gameObject.activeInHierarchy && him.GetComponentsInChildren<Renderer>().Any(r => r.enabled && !r.forceRenderingOff), "whoever is outside is not drawn");
        hands.Must(off < 0.4f && z < -1.3f, $"he is drawn {off:0.0} m off, {z:0.0} m from the door");
        return $"sees him {z:0.0} m from the door";
    }

    // The guest is out and the host stands on the threshold, where he may still be taken.
    static async Task<string> Hunted()
    {
        if (IsHost)
        {
            Hunter.Now.enabled = true;
            await hands.Until("him", () => Hunter.Now.State.Mood != HunterMood.Away, 5f);
            House.Now.Bring(Before(0f, 1f));
            await hands.Straight(Front.transform.TransformPoint(1.2f, 0f, -0.9f), 0.3f);
            Hunter.Now.State.At = Before(0f, 6f);
        }
        float least = 100f;
        for (float t = NightHands.Clock + 7f; NightHands.Clock < t && Hunter.Now.State.Mood != HunterMood.Drags; await hands.Frame())
            if (Hunter.Now.State.Mood != HunterMood.Away && Hunter.Now.State.At.Room == NightRing.Hall) least = Mathf.Min(least, Front.transform.InverseTransformPoint(House.Now.World(Hunter.Now.State.At)).z);
        hands.Shoot($"he is there {castle + 1}");
        hands.Must(Hunter.Now.State.Mood != HunterMood.Drags || Hunter.Now.State.Prey == Host, "he took the one who is out");
        hands.Must(least > -1.3f, $"he came out, up to {least:0.0} m");
        hands.Must(!Front.State.IsOver, "it ends with the host on the threshold");
        return $"he {Hunter.Now.State.Mood} after {Hunter.Now.State.Prey}, came up to {least:0.0} m of the door";
    }

    static async Task<string> Gone()
    {
        if (IsHost && Hunter.Now.State.Mood != HunterMood.Drags) Rules.GoAway();
        await hands.Until("him gone", () => Hunter.Now.State.Mood == HunterMood.Away || Night.Now.IsTied(Host), 40f);
        if (!Night.Now.IsTied(Host)) return "";
        if (IsHost)
        {
            Rules.GoAway();
            await hands.PullLoose();
            await hands.Until("his feet", () => NightHands.Mine.HasControl && !NightHands.Mine.IsTied, 6f);
            House.Now.Bring(Before(1.2f, 2f));
        }
        await Heard("the host loose", () => !Night.Now.IsTied(Host), 40f);
        return "the host hung and got loose while the guest waited";
    }

    static string Written() => string.Join(" / ", UnityEngine.Object.FindAnyObjectByType<EndPage>().GetComponentsInChildren<Text>().Select(t => t.text));

    static async Task<string> Sheet()
    {
        await hands.Wait(1.5f);
        hands.Shoot($"last picture {castle + 1}");
        await hands.Until("the sheet", () => Button("MAIN MENU") != null, 6f);
        await hands.Wait(0.4f);
        hands.Shoot($"sheet {castle + 1}");
        string sheet = Written();
        int all = 1 << Host | 1 << Guest;
        int isOut = Case switch { 2 or 4 or 5 => 1 << Host, 3 or 6 => 1 << Guest, _ => all };
        hands.Must(Front.State.There == all && Front.State.Out == isOut, $"there {Front.State.There} and out {Front.State.Out}, should be {all} and {isOut}");
        hands.Must(Button("AGAIN") != null == IsHost, "AGAIN is not only for the host");
        hands.Must(Cursor.visible && !NightHands.Mine.HasControl, "no cursor, or he still walks");
        return sheet;
    }

    static Task<bool> SameEnd(string when) => hands.Step(when, async () =>
    {
        string mine = $"there {Front.State.There}, out {Front.State.Out}, caught {string.Join(" ", Front.State.Caught)}, {Front.State.Coins} coins, order {string.Join(" ", Now.Order)}", theirs = await Swap(mine);
        hands.Must(mine == theirs, $"at the {OtherRole}: {theirs}");
        return mine;
    });

    static async Task<string> OnceMore()
    {
        if (IsHost) Button("AGAIN").Used();
        await hands.Until("the gate", () => AtMenu() && NetPlayer.Everybody.Count == 2, 60f);
        await hands.Wait(1f);
        hands.Must(NetPlayer.Mine.Who == (Speaker)me, $"is {NetPlayer.Mine.Who} now");
        hands.Shoot($"gate {castle + 1}");
        if (IsHost)
        {
            await hands.Wait(2f);
            NightSave.Choose(false);
            NetWorld.Now.StartRpc();
        }
        return "";
    }

    static async Task<string> HostHome()
    {
        if (IsHost) Button("MAIN MENU").Used();
        await hands.Until("the menu", () => AtMenu() && !Session.IsTogether, 60f);
        await hands.Wait(1f);
        hands.Shoot($"menu {castle + 1}");
        return $"the game says \"{Session.Now.Problem}\"";
    }

    static async Task<string> GuestHome()
    {
        if (!IsHost) Button("MAIN MENU").Used();
        else
        {
            await hands.Until("the guest to leave", () => NetPlayer.Everybody.Count == 1, 40f);
            await hands.Wait(1f);
            hands.Must(Front.State.IsOver && Button("MAIN MENU") != null, "the sheet of the host is gone");
            Button("MAIN MENU").Used();
        }
        await hands.Until("the menu", () => AtMenu() && !Session.IsTogether, 60f);
        await hands.Wait(1f);
        hands.Shoot("menu at the end");
        return $"the game says \"{Session.Now.Problem}\"";
    }
}
#endif
