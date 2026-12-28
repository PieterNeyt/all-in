using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

// The feet of all candle flames stay on their wicks (measured every frame, and four pictures a quarter of a second apart), and a walk over the split stairs. bash AgentScripts/trial.sh Night TryLastLook TryLastLook.Run '["Wedding hall,Jester theatre"]' 300
public static class TryLastLook
{
    public static async Task<string> Run(string names)
    {
        var said = new StringBuilder("\n");
        var hands = new NightHands("Temp/Shots/lastlook_", 200f, line => said.AppendLine(line));
        try
        {
            await hands.Until("up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 40f);
            Hunter.Now.enabled = false;
            foreach (string name in names.Split(','))
            {
                int number = NightRooms.NumberOf(name);
                Room room = House.Now.Rooms[number];
                House.Now.Bring(House.Now.PortOf(number, 0));
                await hands.Wait(1.5f);
                Transform[] flames = room.GetComponentsInChildren<Flicker>().SelectMany(f => f.Flames).ToArray();
                // In its own parent: the chandelier itself may swing.
                Vector3 Foot(Transform flame)
                {
                    Bounds own = flame.GetComponentInChildren<MeshFilter>().sharedMesh.bounds;
                    return flame.localPosition + flame.localRotation * Vector3.Scale(flame.localScale, new Vector3(own.center.x, own.min.y, own.center.z));
                }
                var low = flames.Select(Foot).ToArray();
                var high = low.ToArray();
                for (float t = Time.time + 6f; Time.time < t; await hands.Frame())
                    for (int i = 0; i < flames.Length; i++) (low[i], high[i]) = (Vector3.Min(low[i], Foot(flames[i])), Vector3.Max(high[i], Foot(flames[i])));
                float most = flames.Length == 0 ? 0f : Enumerable.Range(0, flames.Length).Max(i => (high[i] - low[i]).magnitude * flames[i].parent.lossyScale.x);
                said.AppendLine($"{(most < 0.004f ? "OK" : "WRONG")} {name}: {flames.Length} flames, a foot moves at most {most * 1000f:0.0} mm");
                Transform near = flames.OrderByDescending(f => f.position.y).First();
                Player mine = NightHands.Mine;
                Transform view = Crew.Now.View.transform;
                Vector3 local = view.localPosition;
                Quaternion turn = view.localRotation;
                for (int k = 0; k < 4; k++)
                {
                    for (float t = Time.time + 0.25f; Time.time < t;)
                    {
                        view.position = near.position + new Vector3(0.45f, 0.12f, 0.45f);
                        view.LookAt(near.position);
                        await hands.Frame();
                    }
                    hands.Shoot($"{name} {k}");
                    await hands.Frame();
                }
                (view.localPosition, view.localRotation) = (local, turn);
            }
            int stairs = NightRooms.NumberOf("Split stairs");
            NpcGround ground = House.Now.Ground(stairs);
            Vector3 Inside(int port) => ground.Ports[port] - ground.PortsOut[port] * NpcMap.Inside;
            House.Now.Bring(new RoomSpot(stairs, Inside(0), 0f));
            await hands.Wait(1f);
            foreach (int port in new[] { 1, 0, 2, 0 })
                await hands.Step($"stairs to door {port}", async () => { float begun = Time.time; await hands.WalkTo(new RoomSpot(stairs, Inside(port), 0f), 0.4f); return $"{Time.time - begun:0.0} s"; });
        }
        catch (Exception e) { said.AppendLine("WRONG " + e); }
        finally { hands.LetGo(); }
        return said.ToString();
    }
}
