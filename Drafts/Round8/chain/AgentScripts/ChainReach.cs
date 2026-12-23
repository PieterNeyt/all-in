using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// How far the two stand apart where both have to be somewhere at the same moment, along the floor, in the scenes as they are. Not in Play Mode.
public static class ChainReach
{
    const float Share = 0.85f, Cell = 0.15f, Step = 0.32f, FromHandle = 1.1f, Closest = 0.3f, Arm = 2.1f;

    static float Most => Chain.Length * Share;
    static readonly StringBuilder log = new StringBuilder();

    // Every place on every floor where a body fits, and the ways between them.
    class Floors
    {
        readonly Dictionary<Vector2Int, List<float>> heights = new Dictionary<Vector2Int, List<float>>();
        readonly Physique body;
        readonly PhysicsScene physics;
        readonly RaycastHit[] hits = new RaycastHit[64];
        readonly Collider[] inside = new Collider[8];

        public Floors(PhysicsScene physics, Bounds space, Physique body)
        {
            (this.physics, this.body) = (physics, body);
            Vector2Int from = At(space.min), to = At(space.max);
            for (int x = from.x; x <= to.x; x++) for (int z = from.y; z <= to.y; z++) heights[new Vector2Int(x, z)] = Tops(new Vector3(x * Cell, space.max.y, z * Cell), space.size.y + 1f);
        }

        static Vector2Int At(Vector3 place) => new Vector2Int(Mathf.RoundToInt(place.x / Cell), Mathf.RoundToInt(place.z / Cell));

        List<float> Tops(Vector3 from, float deep)
        {
            int count = physics.Raycast(from, Vector3.down, hits, deep, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            return hits.Take(count).Select(h => h.point.y).Distinct().Where(y => IsFree(new Vector3(from.x, y, from.z))).ToList();
        }

        // Crouched is enough.
        bool IsFree(Vector3 feet)
        {
            float low = Step + body.Radius, high = Mathf.Max(low, body.Low - body.Radius);
            return physics.OverlapCapsule(feet + Vector3.up * low, feet + Vector3.up * high, body.Radius, inside, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) == 0;
        }

        Vector3 Place(Vector3Int cell) => new Vector3(cell.x * Cell, heights[new Vector2Int(cell.x, cell.z)][cell.y], cell.z * Cell);

        // Where this can be touched from.
        public List<Vector3Int> Around(Vector3 handle)
        {
            var found = new List<Vector3Int>();
            Vector2Int middle = At(handle);
            int far = Mathf.CeilToInt(FromHandle / Cell);
            for (int x = -far; x <= far; x++)
                for (int z = -far; z <= far; z++)
                {
                    if (!heights.TryGetValue(middle + new Vector2Int(x, z), out List<float> floors)) continue;
                    for (int i = 0; i < floors.Count; i++)
                    {
                        var cell = new Vector3Int(middle.x + x, i, middle.y + z);
                        float flat = Flat(Place(cell), handle);
                        if (flat > Closest && flat < FromHandle && Vector3.Distance(Place(cell) + Vector3.up * body.Eye, handle) < Arm) found.Add(cell);
                    }
                }
            return found;
        }

        // The shortest way over the floor from any of these places to any of those.
        public float Way(List<Vector3Int> from, List<Vector3Int> to)
        {
            const float giveUp = 15f;
            var best = from.ToDictionary(c => c, c => 0f);
            var goals = new HashSet<Vector3Int>(to);
            var open = new SortedSet<(float far, int x, int y, int z)>(from.Select(c => (0f, c.x, c.y, c.z)));
            while (open.Count > 0)
            {
                (float far, int x, int y, int z) = open.Min;
                open.Remove(open.Min);
                var at = new Vector3Int(x, y, z);
                if (goals.Contains(at)) return far;
                if (far > giveUp) break;
                float high = Place(at).y;
                for (int i = -1; i <= 1; i++)
                    for (int k = -1; k <= 1; k++)
                    {
                        if (!heights.TryGetValue(new Vector2Int(x + i, z + k), out List<float> floors)) continue;
                        float next = far + Mathf.Sqrt(i * i + k * k) * Cell;
                        for (int j = 0; j < floors.Count; j++)
                        {
                            var there = new Vector3Int(x + i, j, z + k);
                            if (Mathf.Abs(floors[j] - high) > Step || best.TryGetValue(there, out float old) && old <= next) continue;
                            best[there] = next;
                            open.Add((next, there.x, there.y, there.z));
                        }
                    }
            }
            return float.PositiveInfinity;
        }
    }

    static float Flat(Vector3 a, Vector3 b) => new Vector2(a.x - b.x, a.z - b.z).magnitude;

    // Needed: both at the same moment. The others are for whoever makes a step: these two do not go together when it says apart.
    static void Tell(string what, float apart, bool isNeeded)
    {
        string verdict = apart <= Most ? "ok" : isNeeded ? "TOO FAR" : "apart";
        log.AppendLine($"{verdict,-8} {(float.IsInfinity(apart) ? "no way" : apart.ToString("0.00")),6}  {what}");
    }

    // unity command --project-path . script run --file AgentScripts/ChainReach.cs --entry ChainReach.Run
    public static string Run()
    {
        log.Clear();
        log.AppendLine($"chain {Chain.Length:0.00} m, at most {Most:0.00} m between two places that are needed at once");
        In("Castle", Castle);
        In("Dinner", Dinner);
        return log.ToString();
    }

    static void In(string name, Action<GameObject[], PhysicsScene> look)
    {
        Scene scene = EditorSceneManager.OpenPreviewScene($"Assets/Scenes/{name}.unity");
        try
        {
            GameObject[] roots = scene.GetRootGameObjects();
            foreach (CharacterController body in All<CharacterController>(roots)) body.enabled = false;
            Physics.SyncTransforms();
            log.AppendLine($"--- {name}");
            look(roots, scene.GetPhysicsScene());
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(scene);
        }
    }

    static IEnumerable<T> All<T>(GameObject[] roots) where T : Component => roots.SelectMany(r => r.GetComponentsInChildren<T>(true));

    static void Castle(GameObject[] roots, PhysicsScene physics)
    {
        foreach (Room room in All<Room>(roots))
        {
            // Chairs are measured by the pair.
            Handle[] handles = room.GetComponentsInChildren<Handle>(true).Where(h => !(h.Owner is ChairGame)).ToArray();
            if (room.GetComponentInChildren<ChairGame>(true) is ChairGame chairs)
                for (int i = 0; i < chairs.Below.Length; i++) Tell($"{room.Name}: pair {i + 1}, chair and chair", Flat(chairs.Crowd.At[chairs.Below[i]], chairs.Crowd.At[chairs.Beside[i]]), true);
            if (handles.Length == 0) continue;
            var space = new Bounds(room.transform.TransformPoint(room.Bounds.center), room.Bounds.size + Vector3.up * 2f);
            Floors big = new Floors(physics, space, Physique.Big), thin = new Floors(physics, space, Physique.Thin);
            for (int i = 0; i < handles.Length; i++)
                for (int k = i; k < handles.Length; k++)
                {
                    Vector3 a = Middle(handles[i]), b = Middle(handles[k]);
                    if (i != k) Tell($"{room.Name}: {NameOf(handles[i])} / {NameOf(handles[k])}", big.Way(big.Around(a), big.Around(b)), false);
                    else Tell($"{room.Name}: {NameOf(handles[i])}, places for the big one {big.Around(a).Count}, for the thin one {thin.Around(a).Count}", 0f, false);
                }
        }
    }

    static string NameOf(Handle handle) => handle.name.StartsWith("Touch") ? $"{handle.transform.parent.name}, {handle.name}" : handle.name;

    static Vector3 Middle(Handle handle) => handle.GetComponentInChildren<BoxCollider>(true) is BoxCollider box ? box.transform.TransformPoint(box.center) : handle.transform.position;

    static void Dinner(GameObject[] roots, PhysicsScene physics)
    {
        Transform[] chairs = All<DinnerTable>(roots).First().Chairs;
        // One sits down on the chain; then the host takes it off, and only then the other sits.
        Tell("the two plates", Flat(chairs[DinnerRules.PlateOfBig].position, chairs[DinnerRules.PlateOfNerd].position), false);
    }
}
