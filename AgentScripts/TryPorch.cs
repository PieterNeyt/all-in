using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// Out of the front door in many castles: does whoever stands on the porch still count as being in the hall and as out? Then on foot.
//   bash AgentScripts/trial.sh Night TryPorch TryPorch.Run "[200]" 200
public static class TryPorch
{
    public static async Task<string> Run(int castles)
    {
        var hands = new NightHands("Temp/Shots/porch_", 190f, _ => { });
        var told = new List<string>();
        try
        {
            await hands.Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 40f);
            await hands.Wait(2f);
            Hunter.Now.enabled = false;
            foreach (Locks.Kind kind in Locks.All) Night.Now.Unlock(kind.Room);
            GreatDoor door = GreatDoor.Now;
            Transform hall = House.Now.Rooms[NightRing.Hall].transform;
            Vector3 at = hall.InverseTransformPoint(door.transform.position);
            door.State.IsOpen = true;
            await hands.Wait(4f);
            int wrong = 0, blocked = 0;
            var rooms = new Dictionary<string, int>();
            for (uint seed = 1; seed <= castles; seed++)
            {
                Night.Now.State.Left = Night.Length;
                NightHands.State.Order = House.Now.Deal(seed * 7919u, NightHands.State.Opened);
                House.Now.Bring(new RoomSpot(NightRing.Hall, at + Vector3.forward * 2f, 180f));
                await hands.Wait(0.15f);
                string taken = "";
                for (float x = -2.4f; x <= 2.4f; x += 0.4f)
                    for (float z = -3.4f; z <= -1f; z += 0.4f)
                    {
                        int room = House.Now.RoomAt(door.transform.TransformPoint(x, 0.05f, z));
                        if (room != NightRing.Hall) taken = NightHands.Name(room);
                    }
                if (taken != "") (wrong, rooms[taken]) = (wrong + 1, rooms.GetValueOrDefault(taken) + 1);
                float side = (seed % 3 - 1f) * 1.2f;
                if (!await hands.Straight(door.transform.TransformPoint(side, 0f, -1.1f), 0.25f)) blocked++;
            }
            told.Add($"{blocked} of {castles} castles stop you on the threshold");
            told.Add($"{wrong} of {castles} castles have a room on the porch: {string.Join(", ", rooms.Select(r => $"{r.Key} {r.Value}"))}");
            foreach (float x in new[] { 0f, -1f, 1f })
            {
                door.State.IsOpen = true;
                Night.Now.State.Left = Night.Length;
                House.Now.Bring(new RoomSpot(NightRing.Hall, at + new Vector3(0f, 0f, 2f), 180f));
                await hands.Wait(x == 0f ? 5f : 0.5f);
                bool isThere = await hands.Straight(door.transform.TransformPoint(x, 0f, -2.4f), 0.3f);
                await hands.Wait(0.5f);
                told.Add($"on foot to {x:0}: arrived {isThere}, here {NightHands.Name(NightHands.Here)}, at {door.transform.InverseTransformPoint(NightHands.Mine.transform.position):0.00}, counts as out {door.IsOut(Crew.Now.Me)}, over {door.State.IsOver}, order {string.Join(" ", NightHands.State.Order)}");
                Transform me = NightHands.Mine.transform;
                var own = me.GetComponent<CharacterController>();
                told.Add("   against " + string.Join(", ", Physics.OverlapCapsule(me.position + Vector3.up * 0.4f, me.position + Vector3.up * 1.5f, 0.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Where(c => c != own).Select(c => $"{c.GetComponentInParent<Room>()?.Name}/{c.transform.parent?.name}/{c.name} {door.transform.InverseTransformPoint(c.bounds.center):0.00} size {c.bounds.size:0.00}{(Physics.GetIgnoreCollision(c, own) ? " (passed)" : "")}")));
                hands.Shoot($"walk {x:0}");
                if (door.State.IsOver) break;
            }
        }
        catch (Exception e) { told.Add($"STOPPED {e.GetType().Name}: {e.Message}"); }
        finally { hands.LetGo(); }
        return "\n" + string.Join("\n", told);
    }
}
