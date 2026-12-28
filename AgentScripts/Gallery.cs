using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// In play: whether whoever hunts can go up to the gallery of the library, to the head of the passage, and to everywhere else up there.
//   unity command --project-path . script run --file AgentScripts/Gallery.cs --entry Gallery.Of
public static class Gallery
{
    public static string Of()
    {
        const int library = 3;
        NpcGround ground = House.Now.Ground(library);
        Vector3 from = new Vector3(0f, 0f, -7f);
        DuctEnd end = Ducts.Now.Ends.First(e => e.Room == library && e.Kind == DuctKind.Bookcase);
        var way = new List<Vector3>();
        string said = $"\nto the bookcase at {end.Front.At:0.0}: {ground.Route(from, end.Front.At, way)}, {way.Count} corners, ends at {(way.Count > 0 ? way[way.Count - 1] : Vector3.zero):0.0}";
        int free = 0, reached = 0;
        var not = new List<string>();
        for (int turn = 0; turn < 360; turn += 5)
        {
            Vector3 at = Quaternion.Euler(0f, turn, 0f) * new Vector3(0f, 4.7f, 7.3f);
            if (!ground.Stands(at, 0.34f, out Vector3 floor) || Mathf.Abs(floor.y - 4.7f) > 0.3f) { not.Add(turn + " no room"); continue; }
            free++;
            way.Clear();
            if (ground.Route(from, at, way)) reached++; else not.Add(turn + " no way");
        }
        return said + $"\nround the gallery: {free} of 72 places wide enough for the widest, {reached} within reach of a hunter; {string.Join(", ", not)}";
    }
}
