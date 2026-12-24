using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

// Plays from the hall to the key after dinner. Run it on the host and on the guest at the same moment: each walks only its own body.
// Tells every step with its time, and HANGS with everything there is to know when nothing changes any more.
public static class TryTwo
{
    const float HangsAfter = 90f, GivesUpAfter = 180f, EnoughRooms = 5f, Stuck = 4f;

    static StringBuilder log;
    static List<Vector3> way;
    static int along, puts;
    static float begun, untilTouch, stuckFor, inStep;
    static bool isMidnight;
    static string scene, step;
    static Vector3 last;

    static float Now => Time.time - begun;

    public static async Task<string> Run(float speed, float most)
    {
        (log, way, along, puts, begun, untilTouch, stuckFor, isMidnight, scene, step) = (new StringBuilder(), new List<Vector3>(), 0, 0, Time.time, 0f, 0f, false, "", "");
        Say($"plays {NetPlayer.Mine.Who}, {(Session.Decides ? "host" : "guest")}, {NetPlayer.Everybody.Count} here");
        string was = "";
        float changed = Time.time;
        bool isTold = false;
        try
        {
            while (Now < most)
            {
                await Task.Yield();
                if (!Session.IsTogether)
                {
                    Say("the other computer is gone");
                    break;
                }
                // Every scene sets it back.
                Time.timeScale = speed;
                string now = Progress();
                if (now != was)
                {
                    Say(now);
                    (was, changed, isTold) = (now, Time.time, false);
                }
                if (Time.time - changed > HangsAfter && !isTold)
                {
                    isTold = true;
                    Say("HANGS\n" + Everything());
                }
                if (Time.time - changed > GivesUpAfter) break;
                if (IsDone())
                {
                    Say("DONE");
                    break;
                }
                NetStage stage = NetStage.Now;
                if (stage == null || Passage.IsShut || !stage.IsReady || stage.Me.Who != NetPlayer.Mine.Who) continue;
                Play(stage, stage.Me, Array.IndexOf(stage.Bodies, stage.Me));
            }
        }
        finally { Time.timeScale = 1f; }
        Say($"end, put past something in the way {puts} times\n" + Everything());
        return log.ToString();
    }

    static void Say(string words) => log.AppendLine($"{Now,6:0.0} s  {words}");

    // What is different when the game goes on.
    static string Progress()
    {
        string name = SceneManager.GetActiveScene().name + (Passage.IsShut ? " (dark)" : "");
        if (Find<Story>() is Story story) return $"{name} {story.State.Chapter}, line {story.State.Spoken}";
        if (Find<Moving>() is Moving castle) return $"{name} room {castle.State.Room}, door {castle.State.Port} to {castle.State.Behind} {(castle.State.IsOpen ? "open" : "shut")}, hour {castle.State.Hour}, struck {castle.State.Struck}, over {castle.State.IsOver}";
        if (!(Find<Dinner>() is Dinner dinner)) return name;
        DinnerState now = dinner.Table.State;
        return $"{name} {now.Step}, seats {now.Seats[0]} {now.Seats[1]}, lids {now.Lids.Count(l => l)}, cards {string.Join(" ", now.Cards)}, mistakes {now.Mistakes}, shoves {now.Shoves}, pulls {now.Pulls}, fifth {now.IsFifthOpen}, key {now.HasKey}, line {dinner.State.Spoken}";
    }

    static T Find<T>() where T : UnityEngine.Object => UnityEngine.Object.FindAnyObjectByType<T>();

    static bool IsDone() => Find<Dinner>() is Dinner dinner && (dinner.Table.State.IsContinued || dinner.Table.State.Step >= DinnerStep.WayBack);

    static string Everything()
    {
        NetStage stage = NetStage.Now;
        if (stage == null) return "  no stage in " + SceneManager.GetActiveScene().name;
        var all = new StringBuilder();
        foreach (Player body in stage.Bodies) all.AppendLine($"  {body.Who}{(body == stage.Me ? " (me)" : "")} at {body.transform.position:0.0}, control {body.HasControl}, seated {body.Seated}, in the air {body.InAir}, other computer {body.GetComponent<RemoteBody>() != null}");
        if (stage.Story != null) all.AppendLine("  story " + JsonUtility.ToJson(stage.Story.State));
        if (stage.Story != null && stage.Story.State.Spoken > 0) all.AppendLine("  last line " + Lines.All[stage.Story.State.Line].Say(stage.Story.State.Variant).Text);
        if (Find<Moving>() is Moving castle) all.AppendLine("  castle " + JsonUtility.ToJson(castle.State));
        if (Find<Dinner>() is Dinner dinner) all.AppendLine("  table " + JsonUtility.ToJson(dinner.Table.State));
        foreach (Door door in UnityEngine.Object.FindObjectsByType<Door>())
            if (!door.IsShut) all.AppendLine($"  open: {door.name} at {door.transform.position:0.0}, wants open {door.Now.IsOpen}, locked {door.Now.IsLocked}, somebody in it {door.IsSomebodyIn()}");
        return all.ToString();
    }

    static void Play(NetStage stage, Player me, int body)
    {
        string name = SceneManager.GetActiveScene().name;
        if (name != scene) (scene, along, stuckFor, untilTouch) = (name, 0, 0f, 0f);
        untilTouch -= Time.deltaTime;
        // The keyboard of this window stays out of it.
        me.HasControl = false;
        if (stage.Story != null && stage.Story.State.IsHeld) return;
        if (Find<Story>() is Story story) Hall(story, me, body);
        else if (Find<Moving>() is Moving castle) Castle(castle, stage, me, body);
        else if (Find<Dinner>() is Dinner dinner) Dine(dinner, me, body);
    }

    // ---- Walking

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    // True when it is there. Stuck: how long it has been walking against something.
    static bool Walk(Player me, Vector3 to, float near)
    {
        Vector3 off = Flat(to - me.transform.position);
        bool isThere = off.magnitude < near;
        if (!isThere) me.transform.rotation = Quaternion.LookRotation(off);
        me.Move(isThere ? Vector2.zero : Vector2.up, false, false, Time.deltaTime);
        float went = Flat(me.transform.position - last).magnitude;
        last = me.transform.position;
        stuckFor = isThere || went > 0.4f * Time.deltaTime ? Mathf.Max(0f, stuckFor - 2f * Time.deltaTime) : stuckFor + Time.deltaTime;
        return isThere;
    }

    // ---- The hall: after him along his own way, and in the bedroom to a place of their own

    static void Hall(Story story, Player me, int body)
    {
        StoryState now = story.State;
        if (now.IsHostHere && (way.Count == 0 || Vector3.Distance(way[way.Count - 1], now.HostAt) > 0.5f)) way.Add(now.HostAt);
        bool isInside = now.Chapter >= Chapter.Bedroom && !now.IsHostWalking && story.Bedroom.bounds.Contains(now.HostAt + Vector3.up);
        while (along < way.Count - 4 && Flat(way[along] - me.transform.position).magnitude < 0.6f) along++;
        Vector3 to = way.Count < 5 ? (now.IsHostHere && Flat(now.HostAt - me.transform.position).magnitude > 3f ? now.HostAt : me.transform.position)
            : isInside && along >= way.Count - 5 ? story.Starts[(int)Chapter.Tied].position + Vector3.right * (0.9f * body) : way[along];
        Walk(me, to, 0.25f);
    }

    // ---- The castle: through some doors, opened in turn by the host and by the guest, and then it is midnight

    static void Castle(Moving castle, NetStage stage, Player me, int body)
    {
        MovingState now = castle.State;
        float beside = body == 0 ? -0.35f : 0.35f;
        if (!now.IsBegun || now.IsOver) return;
        if (now.Port >= 0)
        {
            Transform open = castle.PortOf(now.Room, now.Port);
            Vector3 own = open.InverseTransformPoint(me.transform.position);
            if (now.Behind == Ring.Stone) Walk(me, open.TransformPoint(beside * 1.5f, 0f, -2f), 0.4f);
            else if (own.z < 0f && Mathf.Abs(own.x) > 0.6f) Walk(me, open.TransformPoint(beside, 0f, -1.4f), 0.3f);
            else if (own.z < 1.8f) Walk(me, open.TransformPoint(beside, 0f, 2.4f), 0.4f);
            else Walk(me, me.transform.position, 0.5f);
            Past(me, open.TransformPoint(beside, 0.05f, own.z < -1f ? -1.2f : 2f), "in the doorway");
            return;
        }
        int rooms = CastleRules.Count(now.Visited);
        if (rooms >= EnoughRooms)
        {
            if (Session.Decides && !isMidnight)
            {
                Say("midnight by hand");
                castle.SetClock(24);
            }
            isMidnight = true;
            Walk(me, me.transform.position, 0.5f);
            return;
        }
        int port = Choose(now);
        if (port < 0) return;
        Transform at = castle.PortOf(now.Room, port);
        Vector3 place = at.TransformPoint(beside * 1.5f, 0f, -1.3f);
        bool isThere = Walk(me, place, 0.4f);
        Past(me, place + Vector3.up * 0.05f, $"in room {now.Room} on the way to door {port}");
        // Host and guest in turn, so that both ways of asking are used.
        if (!isThere || untilTouch > 0f || rooms % 2 == 0 != Session.Decides || Flat(stage.Other.transform.position - place).magnitude > 2.5f) return;
        untilTouch = 3f;
        Say($"opens door {port} of room {now.Room}");
        castle.Doors.First(d => d.Room == now.Room && d.Port == port).Door.Use(me);
    }

    // The same on both computers: a room nobody has seen, otherwise the first that opens. No stone, no lock.
    static int Choose(MovingState now)
    {
        int best = -1;
        for (int port = 0; port < CastleRules.Ports(now.Room); port++)
        {
            int behind = CastleRules.Behind(now.Room, port, now.Hour, out _);
            if (behind == Ring.Stone || CastleRules.IsLocked(now, now.Room, port)) continue;
            if ((now.Visited >> behind & 1) == 0) return port;
            if (best < 0) best = port;
        }
        return best;
    }

    // This test knows no way around a table. Every time is told, because a player could be stuck there as well.
    static void Past(Player me, Vector3 place, string where)
    {
        if (stuckFor < Stuck) return;
        Say($"walks against something {where} at {me.transform.position:0.0}, put at {place:0.0}");
        (stuckFor, puts) = (0f, puts + 1);
        me.Place(place, me.transform.eulerAngles.y, 0f);
    }

    // ---- Dinner

    static void Dine(Dinner dinner, Player me, int body)
    {
        DinnerState now = dinner.Table.State;
        if (now.Fetch > 0) return;
        if (step != now.Step.ToString()) (step, inStep, stuckFor) = (now.Step.ToString(), 0f, 0f);
        inStep += Time.deltaTime;
        bool isSitting = now.Seats[body] >= 0;
        switch (now.Step)
        {
            case DinnerStep.Table:
                if (!isSitting) Touch(dinner, me, DinnerUse.Chair, body == 0 ? DinnerRules.PlateOfBig : DinnerRules.PlateOfNerd, 2.5f);
                else if (now.AreMealsOpen) Touch(dinner, me, DinnerUse.Plate, now.Seats[body], 3f);
                break;
            case DinnerStep.Toast:
                if (isSitting && inStep > 14f) Stand(dinner);
                break;
            case DinnerStep.Puzzle:
                if (isSitting) Stand(dinner);
                else Lay(dinner, now, me, body);
                break;
            case DinnerStep.Fifth:
                if (!now.IsFifthOut || now.HasKey) return;
                if (now.Board < DinnerRules.Reachable) Touch(dinner, me, DinnerUse.Sideboard, -1, 0.9f);
                else if (body == 0) Touch(dinner, me, DinnerUse.Cord, -1, 0.9f);
                else Touch(dinner, me, DinnerUse.Key, -1, 1.5f);
                break;
            case DinnerStep.Reward:
                if (now.HasKey && !dinner.HallDoor.Now.IsLocked)
                {
                    if (!dinner.HallDoor.Now.IsOpen && untilTouch <= 0f)
                    {
                        untilTouch = 3f;
                        dinner.HallDoor.Use(me);
                    }
                    Walk(me, dinner.Entrance.bounds.center, 0.5f);
                    Past(me, new Vector3(dinner.Entrance.bounds.center.x, me.transform.position.y + 0.05f, dinner.Entrance.bounds.center.z), "on the way out of the dining hall");
                }
                break;
        }
    }

    // Lids and cards are shared: the even ones for one, the odd ones for the other.
    static void Lay(Dinner dinner, DinnerState now, Player me, int body)
    {
        int held = Array.IndexOf(now.Cards, DinnerState.InHand - body);
        if (held >= 0)
        {
            int guest = DinnerRules.GuestOf[held];
            // First the board, then the sign below the chair, then the card.
            if (!now.IsKnown(held)) Touch(dinner, me, DinnerUse.Guest, guest, 1.5f);
            else Touch(dinner, me, DinnerUse.Chair, now.Right[held], 1.5f);
            return;
        }
        for (int lid = 0; lid < 4; lid++)
        {
            bool hasCard = now.Cards[now.Under[lid]] == DinnerState.UnderLid;
            if (lid % 2 != body || now.Lids[lid] && !hasCard) continue;
            Touch(dinner, me, DinnerUse.Lid, lid, 1.5f);
            return;
        }
    }

    // As close as walking straight brings it, and then the same as pressing the key.
    static void Touch(Dinner dinner, Player me, DinnerUse kind, int which, float every)
    {
        DinnerThing thing = UnityEngine.Object.FindObjectsByType<DinnerThing>().FirstOrDefault(t => t.Kind == kind && (which < 0 || t.Which == which));
        if (thing == null)
        {
            if (untilTouch <= 0f) Say($"there is no {kind} {which}");
            untilTouch = Mathf.Max(untilTouch, 20f);
            return;
        }
        bool isNear = me.Seated > 0f || Walk(me, thing.transform.position, 1.7f);
        if (!isNear && stuckFor < Stuck || untilTouch > 0f) return;
        untilTouch = every;
        string prompt = thing.Prompt;
        if (prompt != "" && kind != DinnerUse.Plate) Say($"{prompt} ({kind} {thing.Which}) from {Flat(thing.transform.position - me.transform.position).magnitude:0.0} m");
        thing.Use(me);
    }

    // The key for it is walking, and the keyboard is not ours.
    static void Stand(Dinner dinner)
    {
        if (untilTouch > 0f) return;
        untilTouch = 2f;
        MethodInfo ask = null;
        for (Type type = typeof(DinnerTable); ask == null; type = type.BaseType) ask = type.GetMethod("Ask", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly);
        ask.Invoke(dinner.Table, new object[] { new DinnerAsk { Wish = DinnerWish.Stand } });
    }
}
