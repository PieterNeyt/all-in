using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// On foot through every door of the web, both ways, with ALL doors of the room and of the rooms around it open: the most that can stand in each other. Table: Temp/Shots/web_walk.txt
//   bash AgentScripts/trial.sh Night TryWebWalk TryWebWalk.Run "[]" 300
public static class TryWebWalk
{
    const string Log = "Temp/Shots/web_walk.txt";
    static readonly HashSet<(int, int)> held = new HashSet<(int, int)>();

    public static async Task<string> Run()
    {
        File.WriteAllText(Log, "");
        held.Clear();
        var hands = new NightHands("Temp/Shots/web_walk_", 290f, line => File.AppendAllText(Log, line + "\n"));
        try
        {
            await hands.Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 40f);
            await hands.Wait(2f);
            Hunter.Now.enabled = false;
            foreach (Locks.Kind kind in Locks.All) Night.Now.Unlock(kind.Room);
            File.AppendAllText(Log, $"order {string.Join(" ", NightHands.State.Order)}\n");
            for (int room = 0; room < House.Now.Rooms.Length; room++)
            {
                if (House.Now.Rooms[room] == null || room == NightRing.Bedroom) continue;
                int own = room;
                await hands.Step($"room {NightHands.Name(room)}", () => Around(hands, own));
            }
            File.AppendAllText(Log, $"WEB WALK DONE, {hands.Wrongs} wrong\n");
        }
        catch (System.Exception e) { File.AppendAllText(Log, $"STOPPED {e.GetType().Name}: {e.Message}\n"); }
        finally { hands.LetGo(); }
        return "\n" + File.ReadAllText(Log);
    }

    static async Task<string> Around(NightHands hands, int room)
    {
        int crossed = 0, blocked = 0, dark = 0, deep = 0;
        for (int port = 0; port < House.Ports(room); port++)
        {
            int behind = House.Now.Behind(room, port, out int own);
            if (behind == NightRing.Stone || behind == NightRing.Bedroom) continue;
            NightHands.State.Left = Night.Length;
            RoomSpot door = House.Now.PortOf(room, port);
            Vector3 way = Quaternion.Euler(0f, door.Turn, 0f) * Vector3.forward;
            House.Now.Bring(new RoomSpot(room, door.At - way * 1.4f, door.Turn));
            Hold(room);
            await hands.Wait(0.3f);
            Hold(room);
            await hands.Until("the leaves", () => House.Now.DoorOf(room, port).Swung > 0.9f, 8f);
            foreach (int near in Beside(room).Append(room))
                for (int i = 0; i < House.Ports(near); i++)
                {
                    if (!House.Now.IsDoorOpen(near, i)) continue;
                    if (near != room) deep++;
                    if (!House.Now.DarkOf(near, i).activeSelf) continue;
                    if (near == room) hands.Must(false, $"black behind the open door {NightRing.PortName(room, i)}");
                    else { dark++; hands.Must(false, $"black next door in {NightHands.Name(near)}, {NightRing.PortName(near, i)}"); }
                }
            // Just past the threshold: what of a room two doors away would have stopped him.
            Vector3 past = House.Now.World(new RoomSpot(room, door.At + way * 0.35f));
            if (Physics.OverlapCapsule(past + Vector3.up * 0.5f, past + Vector3.up * 1.4f, 0.34f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Any(c => c.GetComponentInParent<Room>() is Room other && other != House.Now.Rooms[room] && other != House.Now.Rooms[behind])) blocked++;
            bool isThere = await hands.Straight(House.Now.World(new RoomSpot(room, door.At + way * 1.4f)), 0.3f);
            await hands.Wait(0.05f);
            hands.Must(isThere && NightHands.Here == behind, $"stopped going out of {NightRing.PortName(room, port)} to {NightHands.Name(behind)} at {NightHands.At.At:0.00} in {NightHands.Name(NightHands.Here)}, against {Near()}");
            crossed++;
        }
        return $"{crossed} doors on foot; {blocked} with a room two doors away right behind the door; {dark} of {deep} open doors next door black";
    }

    static string Near()
    {
        Transform me = NightHands.Mine.transform;
        var own = me.GetComponent<CharacterController>();
        return string.Join(", ", Physics.OverlapCapsule(me.position + Vector3.up * 0.5f, me.position + Vector3.up * 1.5f, 0.5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Where(c => c != own).Select(c => $"{c.GetComponentInParent<Room>()?.Name}/{c.transform.parent?.name}/{c.name}{(Physics.GetIgnoreCollision(c, own) ? " (passed)" : "")}"));
    }

    static IEnumerable<int> Beside(int room) => Enumerable.Range(0, House.Ports(room)).Select(port => House.Now.Behind(room, port, out _)).Where(b => b != NightRing.Stone && b != NightRing.Bedroom);

    // Left alone they fall shut after six seconds, so again for every door.
    static void Hold(int room)
    {
        foreach (int near in Beside(room).Append(room).ToArray())
            for (int port = 0; port < House.Ports(near); port++)
            {
                int behind = House.Now.Behind(near, port, out _);
                if (behind != NightRing.Stone && behind != NightRing.Bedroom) House.Now.Open(near, port, true);
            }
    }
}
