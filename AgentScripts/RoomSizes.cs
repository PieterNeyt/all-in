using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

// The doorways and the size of every room, for web-sim.sh: AgentScripts/web-sim/rooms.txt. Night scene open, not playing.
//   unity command --project-path . script run --file AgentScripts/RoomSizes.cs --entry RoomSizes.Write
public static class RoomSizes
{
    public static string Write()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        House house = Object.FindAnyObjectByType<House>();
        File.WriteAllLines("AgentScripts/web-sim/rooms.txt", house.Rooms.Select((room, i) => (room, i)).Where(r => r.room != null).Select(r =>
        {
            Vector3 middle = r.room.Bounds.center, size = r.room.Bounds.size;
            var ports = Enumerable.Range(0, NightRing.Ports(r.i)).Select(port => r.room.At(NightRing.PortName(r.i, port))).Select(at =>
            {
                Vector3 place = r.room.transform.InverseTransformPoint(at.position);
                return $"{place.x} {place.y} {place.z} {Mathf.Repeat(at.eulerAngles.y - r.room.transform.eulerAngles.y, 360f)}";
            });
            return $"{r.i} {middle.x} {middle.y} {middle.z} {size.x} {size.y} {size.z} {string.Join(" ", ports)}";
        }));
        return File.ReadAllText("AgentScripts/web-sim/rooms.txt");
    }
}
