using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// A map of every room as the cart of the cleaning lady sees it: black is solid, grey is too narrow for it, white is where it can stand; red are the doorways.
// bash AgentScripts/trial.sh Night SeeGround SeeGround.Maps "[]" 100
public static class SeeGround
{
    public static async Task<string> Maps()
    {
        for (float t = Time.realtimeSinceStartup + 60f; !(NightHands.IsPlaying && Crew.Now.Mine.HasControl) && Time.realtimeSinceStartup < t;) await Awaitable.NextFrameAsync();
        CartGround[] grounds = CartGround.Of(Maid.Now.Things, House.Now.Rooms.Length);
        const int size = 560, across = 4;
        var rooms = Enumerable.Range(0, grounds.Length).Where(i => grounds[i] != null).ToList();
        var all = new Texture2D(size * across, size * ((rooms.Count + across - 1) / across), TextureFormat.RGB24, false);
        var said = "";
        for (int k = 0; k < rooms.Count; k++)
        {
            CartGround ground = grounds[rooms[k]];
            Bounds room = House.Now.Rooms[rooms[k]].Bounds;
            float scale = (Mathf.Max(room.size.x, room.size.z) + 2f) / size;
            int level = ground.LevelOf(0f);
            // Where the middle between the big wheels comes, out of every door.
            var comes = new HashSet<(int, int)>[ground.Ports.Length];
            for (int port = 0; port < comes.Length; port++)
            {
                comes[port] = new HashSet<(int, int)>();
                if (ground.Ports[port].At.y > 1f) continue;
                var search = new CartWay(null, grounds) { Most = int.MaxValue };
                foreach (bool isHerOut in new[] { true, false })
                {
                    CartPose from = CartPose.In(ground.Ports[port], isHerOut);
                    if (!search.Fits(rooms[k], level, port, from.Axle, from.Turn, out _)) continue;
                    search.Begin(rooms[k], port, from, false, null, _ => false);
                    search.Step(int.MaxValue, out _);
                    foreach (int key in search.Seen) comes[port].Add((key / CartPose.Turns / 1024 - 512, key / CartPose.Turns % 1024 - 512));
                }
            }
            for (int x = 0; x < size; x++)
                for (int y = 0; y < size; y++)
                {
                    var at = new Vector3(room.center.x + (x - size / 2) * scale, 0f, room.center.z + (y - size / 2) * scale);
                    float gap = level < 0 ? 0f : ground.Gap(level, at, -1);
                    foreach (CartPort port in ground.Ports) if ((port.At - at).magnitude < 0.12f) gap = -1f;
                    var cell = (Mathf.RoundToInt(at.x / 0.2f), Mathf.RoundToInt(at.z / 0.2f));
                    Color shade = Color.white;
                    for (int port = 0; port < comes.Length; port++) if (comes[port].Contains(cell)) shade[port % 3] = 0.3f;
                    all.SetPixel(k % across * size + x, all.height - (k / across + 1) * size + y, gap < 0f ? Color.red : gap == 0f ? Color.black : gap < 0.4f ? Color.gray : shade);
                }
            said += $"{k}: {House.Now.Rooms[rooms[k]].Name}; ";
        }
        foreach (var door in House.Now.Doors)
        {
            CartPort port = grounds[door.Room].Ports[door.Port];
            Door.State was = door.Door.Now;
            door.Door.Show(new Door.State { IsOpen = true }, true);
            float inner = 9f, deep = 0f, outer = 0f;
            foreach (MeshRenderer part in door.Door.GetComponentsInChildren<MeshRenderer>())
            {
                if (!part.transform.IsChildOf(door.Door.Leaves[0]) && !part.transform.IsChildOf(door.Door.Leaves[1])) continue;
                foreach (Vector3 v in part.GetComponent<MeshFilter>().sharedMesh.vertices)
                {
                    Vector3 at = Quaternion.Euler(0f, -port.Turn, 0f) * (House.Now.Rooms[door.Room].transform.InverseTransformPoint(part.transform.TransformPoint(v)) - port.At);
                    if (at.y > 1f) continue;
                    (inner, deep, outer) = (Mathf.Min(inner, Mathf.Abs(at.x)), Mathf.Min(deep, at.z), Mathf.Max(outer, at.z));
                }
            }
            door.Door.Show(was, true);
            said += $"\n{House.Now.Rooms[door.Room].Name} {door.Port}: half {port.Wide / 2f:0.00}, leaves {port.Leaves:0.00}: inner {inner:0.00}, in to {deep:0.00}, out to {outer:0.00}, off {(door.Door.transform.position - House.Now.World(new RoomSpot(door.Room, port.At))).magnitude:0.00} scale {door.Door.transform.lossyScale.x:0.00}";
        }
        System.IO.Directory.CreateDirectory("Temp/Shots");
        System.IO.File.WriteAllBytes("Temp/Shots/ground.png", all.EncodeToPNG());
        return said;
    }
}
