using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// The stair to the witch room: walked down and up with and without a body on the shoulder, and measured for two beside each other. Temp/Shots/stair.txt and stair_*.png
public static class TryStair
{
    const string Log = "Temp/Shots/stair.txt";
    // Half the distance between two who walk beside each other, and how wide and high one is.
    const float Beside = 0.46f, Wide = 0.32f, High = 1.8f;

    public static async Task<string> Run()
    {
        File.WriteAllText(Log, "");
        void Tell(string line) => File.AppendAllText(Log, line + "\n");
        var hands = new NightHands("Temp/Shots/stair_", 200f, Tell);
        try
        {
            await hands.Until("up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 40f);
            await hands.Wait(1.5f);
            Hunter.Now.enabled = false;
            foreach (bool hasBody in new[] { false, true })
            {
                if (hasBody) Tell("given " + Bags.Now.Give(NightHands.Me, Good.BroBody) + " held " + Bags.Now.Held(NightHands.Me));
                House.Now.Bring(new RoomSpot(NightRing.Hall, new Vector3(0f, 0f, 24f), 180f));
                await hands.Wait(0.8f);
                hands.Shoot(hasBody ? "door with body" : "door");
                await hands.Step($"down, body {hasBody}", async () => { await hands.Through(NightRing.Hall, NightRing.Under); hands.Shoot("below the door"); return "through"; });
                await hands.Step($"to the kettle, body {hasBody}", async () => { await hands.WalkTo(NightHands.FreeAt(NightRing.Ritual, new Vector3(0f, 0f, -1.2f)), 0.4f); hands.Shoot("below"); return "below"; });
                await hands.Step($"up, body {hasBody}", async () => { await hands.Through(NightRing.Ritual, NightRing.Front(NightRing.Ritual)); return "in the hall"; });
            }
            await hands.Step("two beside each other", async () =>
            {
                House.Now.Bring(new RoomSpot(NightRing.Hall, new Vector3(0f, 0f, 24f), 180f));
                Door door = House.Now.DoorOf(NightRing.Hall, NightRing.Under);
                if (!door.Now.IsOpen) await hands.Click(door);
                House.Now.Bring(new RoomSpot(NightRing.Hall, new Vector3(0f, 0f, 25f), 180f));
                await hands.Until("open", () => door.Swung >= 1f, 5f);
                await hands.Wait(1.5f);
                hands.Shoot("open door");
                return Measure(hands);
            });
        }
        catch (Exception e) { Tell(e.ToString()); }
        finally { hands.LetGo(); }
        return "\n" + File.ReadAllText(Log);
    }

    // Two solids side by side, from the hall through the door to the room.
    static string Measure(NightHands hands)
    {
        Transform room = House.Now.Rooms[NightRing.Ritual].transform;
        int places = 0;
        string hits = "";
        float narrowest = 9f;
        for (float z = RitualStairEnd + 1.6f; z > -0.6f; z -= 0.1f)
        {
            Vector3 above = room.TransformPoint(new Vector3(0f, 0f, z));
            float floor = room.position.y + Mathf.Clamp01((z - 0.77f) / (RitualStairEnd - 1.1f - 0.77f)) * 7f + 0.35f;
            foreach (float side in new[] { -Beside, Beside })
            {
                Vector3 at = above + room.right * side;
                at.y = floor;
                places++;
                Collider hit = Physics.OverlapCapsule(at + Vector3.up * Wide, at + Vector3.up * (High - Wide), Wide, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).FirstOrDefault(c => !(c is CharacterController));
                if (hit != null) hits += $"z {z:0.0} side {side}: {hit.name} of {hit.transform.parent?.name}; ";
            }
            above.y = floor + 1f;
            float wide = 0f;
            foreach (int way in new[] { -1, 1 }) wide += Physics.Raycast(above, room.right * way, out RaycastHit wall, 5f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? wall.distance : 5f;
            narrowest = Mathf.Min(narrowest, wide);
        }
        hands.Must(hits == "", hits);
        return $"{places} places, narrowest {narrowest:0.00} m";
    }

    static float RitualStairEnd => House.Now.Rooms[NightRing.Ritual].Ports[0].At.localPosition.z;
}
