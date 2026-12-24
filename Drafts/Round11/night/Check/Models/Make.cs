using System.IO;
using System.Linq;
using UnityEngine;

// The models of the nights as numbers, for draw.mjs.
static class Make
{
    static void Main(string[] args)
    {
        foreach (GameObject thing in Bedroom.NightThings().Append(Bedroom.Things()[0]))
        {
            string parts = string.Join(",", thing.GetComponentsInChildren<MeshFilter>(true).Where(f => thing.name != "Bedroom bed" || f.name == "Blanket").Select(f =>
            {
                Mesh m = f.sharedMesh;
                Vector3 p = f.transform.localPosition;
                return $"{{\"name\":\"{f.name}\",\"t\":[{p.x:R},{p.y:R},{p.z:R}],\"place\":[{string.Join(",", m.points.Select(v => $"{v.x:0.#####},{v.y:0.#####},{v.z:0.#####}"))}],\"color\":[{string.Join(",", m.colors.Select(c => $"{c.r:0.###},{c.g:0.###},{c.b:0.###}"))}],\"tri\":[{string.Join(",", m.triangles)}]}}";
            }));
            File.WriteAllText($"{args[0]}/{thing.name}.json", $"[{parts}]");
        }
    }
}
