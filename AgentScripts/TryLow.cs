using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// Down the low door with a body over the shoulder. Temp/Shots/low.txt
public static class TryLow
{
    const string Log = "Temp/Shots/low.txt";

    public static async Task<string> Run()
    {
        File.WriteAllText(Log, "");
        void Tell(string line) => File.AppendAllText(Log, line + "\n");
        var hands = new NightHands("Temp/Shots/low_", 100f, Tell);
        try
        {
            await hands.Until("up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 40f);
            await hands.Wait(2f);
            Hunter.Now.enabled = false;
            foreach ((bool hasBody, bool simulates) in new[] { (false, false), (true, false), (true, true), (true, false) })
            {
                Physics.simulationMode = simulates ? SimulationMode.FixedUpdate : SimulationMode.Script;
                if (hasBody && !Bags.Now.IsHolding) Tell("given " + Bags.Now.Give(NightHands.Me, Good.NerdBody) + " held " + Bags.Now.Held(NightHands.Me));
                House.Now.Bring(new RoomSpot(NightRing.Hall, new Vector3(0f, 0f, 24f), 180f));
                await hands.Wait(1f);
                bool goes = true;
                _ = Watch();
                async Task Watch()
                {
                    Transform me = NightHands.Mine.transform;
                    float next = 0f;
                    while (goes)
                    {
                        await Task.Yield();
                        if (Time.time < next) continue;
                        next = Time.time + 0.15f;
                        Transform room = House.Now.Rooms[0].transform;
                        string hits = string.Join("; ", Physics.CapsuleCastAll(me.position + Vector3.up * 0.65f, me.position + Vector3.up * 1.3f, 0.3f, me.forward, 0.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).Where(h => !(h.collider is CharacterController)).Select(h => $"{h.distance:0.00} {Path(h.collider.transform)}{(Physics.GetIgnoreCollision(h.collider, me.GetComponent<CharacterController>()) ? " (passed)" : "")}"));
                        Tell($"   {room.InverseTransformPoint(me.position):0.00} {NightHands.Name(NightHands.Here)} {1f / Time.deltaTime:0} fps: {hits}");
                    }
                }
                await hands.Step($"body {hasBody}, simulated {simulates}", async () => { await hands.Through(NightRing.Hall, NightRing.Under); return "through"; });
                goes = false;
                await hands.Wait(0.3f);
            }
        }
        catch (Exception e) { Tell(e.Message); }
        finally { hands.LetGo(); }
        return "\n" + File.ReadAllText(Log);
    }

    static string Path(Transform t) => t.parent == null || t.parent.parent == null ? t.name : Path(t.parent) + "/" + t.name;
}
