using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

// Where an entrance could be if loot, hiding places and hooks made room, and what stands there.
//   unity command --project-path . script run --file AgentScripts/DuctPlaces.cs --entry DuctPlaces.Of --args '["Dining hall","Hearth"]'
public static class DuctPlaces
{
    static object Call(string name, params object[] with) => typeof(DuctSetup).GetMethod(name, BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, with);

    public static string Of(string name, string what)
    {
        Physics.SyncTransforms();
        Room room = UnityEngine.Object.FindFirstObjectByType<House>().Rooms.First(r => r != null && r.name.StartsWith(name));
        var kind = (DuctKind)Enum.Parse(typeof(DuctKind), what);
        Transform root = room.transform;
        object rays = typeof(DuctSetup).Assembly.GetType("RoomRays").GetMethod("Of", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic).Invoke(null, new object[] { root });
        MonoBehaviour[] things = room.GetComponentsInChildren<MonoBehaviour>(true).Where(b => b is Stash || b is HidePlace || b is Hook).ToArray();
        Pose[] doors = room.Ports.Select(p => new Pose(root.InverseTransformPoint(p.At.position), Quaternion.Inverse(root.rotation) * p.At.rotation)).ToArray();
        float half = ((Vector2)Call("SizeOf", kind)).x;
        var said = new List<string> { "bounds " + room.Bounds + " doors " + string.Join(" ", doors.Select(d => d.position.ToString("0.0"))) };
        var tried = new Dictionary<string, int>();
        for (int turn = 0; turn < 360; turn += 45)
        {
            foreach (Pose at in (IEnumerable<Pose>)Call("Walls", room, rays, Quaternion.Euler(0f, turn, 0f)))
            {
                string wrong = (string)Call("Wrong", room, rays, kind, at, doors, new Vector3[0]);
                if (wrong != "") { tried[turn + " " + wrong] = tried.TryGetValue(turn + " " + wrong, out int n) ? n + 1 : 1; continue; }
                var near = things.Select(t => (t, at: Quaternion.Inverse(at.rotation) * (root.InverseTransformPoint(t.transform.position) - at.position))).Where(t => Mathf.Abs(t.at.x) < half + 0.45f && Mathf.Abs(t.at.z) < 1.5f && Mathf.Abs(t.at.y) < 2.5f);
                said.Add($"{at.position:0.0} turned {turn}: " + string.Join(", ", near.Select(t => $"{t.t.GetType().Name} {t.t.transform.parent.name}/{t.t.name} {t.at:0.0}")));
            }
        }
        said.Add(string.Join(", ", tried.Select(t => $"{t.Value} x {t.Key}")));
        return "\n" + string.Join("\n", said);
    }
}
