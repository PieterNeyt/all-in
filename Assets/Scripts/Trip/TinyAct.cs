using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// Dozens of tiny friends run out of little cracks in the walls, past your feet, trip, look back, and then all stop, turn to you and point up. Silence.
// One in three runs around your feet. The others cross what you look at right now, whether that is a floor, a table or a door.
public class TinyAct : TripAct
{
    // Seconds of an act of Whole seconds; a shorter act goes faster.
    const float Whole = 7f, Stops = 4.4f, Turns = 4.75f, Points = 5.75f;
    const int Most = 90, Around = 28, Rays = 40, Cracks = 9, MostCracks = 18, Tries = 5, Cells = 25, Friends = 4;
    const float Cell = 0.5f, Reach = 7f, Probe = 0.25f, Falls = 0.85f;

    struct Runner
    {
        public int Who;
        // Out of the wall, past the feet, to where he stops. In metres around where you stood.
        public Vector2 From, Past, To;
        // The first time he only runs across, from one door to another.
        public Vector2 First, Aside, Last;
        public float Long, Speed, Starts, FirstLong, FirstStarts, Tall, Trips, Looks, Chance;
    }

    // Runs across the picture again and again, and the last time he stops in it.
    struct Crosser
    {
        public int Who;
        public float Tall, Chance, Speed, Starts, Trips;
        public TinyWays.Way Way;
        public bool IsOut, IsLast;
    }

    readonly Crosser[] crossers = new Crosser[Most - Around];
    readonly List<Runner> runners = new List<Runner>();
    readonly float[] floor = new float[Cells * Cells];
    // Of each friend: running on one leg, running on the other, standing.
    readonly Matrix4x4[][] places = new Matrix4x4[Friends * 3][];
    readonly int[] counts = new int[Friends * 3];
    readonly Matrix4x4[] cracks = new Matrix4x4[MostCracks], opened = new Matrix4x4[MostCracks];
    readonly float[] openedAt = new float[MostCracks];
    readonly Mesh[] meshes = new Mesh[Friends * 3];
    Mesh crack;
    Material clay;
    Camera view;
    Light lamp, above, fill;
    Vector3 middle, ahead;
    int crackCount;
    System.Random chance;
    float last;

    public override void Begin(Tripping trip) => Begin(trip, TripThings.Now, trip.View.GetComponentInParent<Player>().transform.position.y);

    public void Begin(Tripping trip, TripThings things, float ground)
    {
        (last, clay, view) = (-1f, things.Clay, trip.View);
        Transform eye = trip.View.transform;
        middle = new Vector3(eye.position.x, ground, eye.position.z);
        ahead = Vector3.ProjectOnPlane(eye.forward, Vector3.up).normalized;
        chance = new System.Random((int)(trip.Seed & 0x7fffffff) + 71);
        for (int i = 0; i < Friends; i++) (meshes[i * 3], meshes[i * 3 + 1], meshes[i * 3 + 2]) = (things.Tiny[i], Mirrored(things.Tiny[i]), things.Dolls[i]);
        for (int i = 0; i < places.Length; i++) places[i] ??= new Matrix4x4[Most];
        crack = CrackShape();
        FeelFloor();
        Send();
        for (int i = 0; i < crossers.Length; i++) crossers[i] = new Crosser { Who = i % Friends, Tall = Between(chance, 0.165f, 0.2f), Chance = Between(chance, 0f, 1f), Starts = Between(chance, 0.05f, 0.9f) };
        lamp = Lamp("Tiny light", 62f, LightShadows.Soft);
        above = Lamp("Tiny light above", 40f, LightShadows.None);
        fill = Lamp("Tiny light near", 60f, LightShadows.None);
        (fill.type, fill.range) = (LightType.Point, 6f);
    }

    static Light Lamp(string name, float wide, LightShadows shadows)
    {
        var light = new GameObject(name).AddComponent<Light>();
        (light.type, light.spotAngle, light.innerSpotAngle, light.range, light.shadows, light.intensity) = (LightType.Spot, wide * 1.6f, wide * 0.5f, 9f, shadows, 0f);
        return light;
    }

    static float Between(System.Random chance, float a, float b) => Mathf.Lerp(a, b, (float)chance.NextDouble());

    // What is higher than a step is a table, and nobody runs on that.
    void FeelFloor()
    {
        for (int i = 0; i < floor.Length; i++)
        {
            Vector3 from = middle + new Vector3((i % Cells - Cells / 2) * Cell, 0.6f, (i / Cells - Cells / 2) * Cell);
            floor[i] = Physics.Raycast(from, Vector3.down, out RaycastHit hit, 1.3f, ~0, QueryTriggerInteraction.Ignore) && hit.normal.y > 0.7f && hit.point.y - middle.y < 0.3f ? hit.point.y - middle.y : 0f;
        }
    }

    float FloorAt(Vector2 at)
    {
        float x = Mathf.Clamp(at.x / Cell + Cells / 2, 0f, Cells - 1.001f), z = Mathf.Clamp(at.y / Cell + Cells / 2, 0f, Cells - 1.001f);
        int i = (int)x + (int)z * Cells;
        return Mathf.Lerp(Mathf.Lerp(floor[i], floor[i + 1], x % 1f), Mathf.Lerp(floor[i + Cells], floor[i + Cells + 1], x % 1f), z % 1f);
    }

    static Vector2 Way(float angle) => new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));

    void Send()
    {
        runners.Clear();
        // A star of looks along the floor: how far it is free in every direction. Whoever stays on such a line never runs through a wall.
        var free = new float[Rays];
        var normals = new Vector3[Rays];
        float front = Mathf.Atan2(ahead.x, ahead.z);
        for (int i = 0; i < Rays; i++)
        {
            Vector2 way = Way(front + i * 2f * Mathf.PI / Rays);
            bool isHit = Physics.SphereCast(middle + Vector3.up * Probe, 0.06f, new Vector3(way.x, 0f, way.y), out RaycastHit hit, Reach, ~0, QueryTriggerInteraction.Ignore);
            (free[i], normals[i]) = (isHit ? hit.distance : Reach, isHit && Mathf.Abs(hit.normal.y) < 0.2f ? hit.normal : Vector3.zero);
        }
        // Cracks where there is something to come out of; more of them where you look.
        var from = new List<int>();
        for (int spread = 5; spread >= 2 && from.Count < Cracks; spread--)
            for (int k = 0; k < Rays && from.Count < Cracks; k++)
            {
                int i = (k % 2 == 0 ? k / 2 : Rays - 1 - k / 2) % Rays;
                if (normals[i] == Vector3.zero || free[i] < 1.4f || from.Exists(f => Mathf.Min(Mathf.Abs(f - i), Rays - Mathf.Abs(f - i)) < spread)) continue;
                from.Add(i);
            }
        crackCount = 0;
        foreach (int i in from)
        {
            Vector2 at = Way(front + i * 2f * Mathf.PI / Rays) * (free[i] - 0.1f);
            Vector3 place = middle + new Vector3(at.x, FloorAt(at) + 0.012f, at.y);
            Crack(place, Quaternion.LookRotation(Vector3.ProjectOnPlane(normals[i], Vector3.up)), 0f);
        }
        if (from.Count == 0) from.Add(0);

        for (int n = 0; n < Around; n++)
        {
            var one = new Runner { Who = n % Friends, Tall = Between(chance, 0.165f, 0.2f), Chance = Between(chance, 0f, 1f) };
            // Three out of four stop where you look; nobody on top of another.
            for (int tries = 0; tries < 30; tries++)
            {
                int ray = (int)(Between(chance, -1f, 1f) * (n % 4 == 0 ? Rays / 2 : Rays / 7) + Rays) % Rays;
                float far = Mathf.Lerp(0.75f, Mathf.Min(free[ray] - 0.2f, 4.6f), Mathf.Pow(Between(chance, 0f, 1f), 0.8f));
                one.To = Way(front + (ray + Between(chance, -0.4f, 0.4f)) * 2f * Mathf.PI / Rays) * far;
                if (free[ray] > 1f && !runners.Exists(r => (r.To - one.To).sqrMagnitude < 0.05f)) break;
            }
            int source = from[chance.Next(from.Count)], other = from[chance.Next(from.Count)], end = from[chance.Next(from.Count)];
            Vector2 Door(int i) => Way(front + i * 2f * Mathf.PI / Rays) * (free[i] - 0.1f);
            Vector2 Feet() => Way(Between(chance, 0f, 2f * Mathf.PI)) * Between(chance, 0.32f, 0.85f);
            (one.From, one.Past, one.First, one.Aside, one.Last) = (Door(source), Feet(), Door(other), Feet(), Door(end));
            one.Speed = Between(chance, 1.7f, 2.7f);
            one.Trips = Between(chance, 0f, 1f) < 0.3f ? Between(chance, 0.35f, 0.7f) : -1f;
            one.Looks = Between(chance, 0.4f, 0.85f);
            one.Long = Length(one.From, one.Past, one.To);
            one.Starts = Stops - one.Long / one.Speed - (one.Trips > 0f ? Falls : 0f);
            one.FirstLong = Length(one.First, one.Aside, one.Last);
            one.FirstStarts = Mathf.Min(Between(chance, 0.1f, 1.4f), one.Starts - one.FirstLong / one.Speed - 0.1f);
            runners.Add(one);
        }
    }

    void Crack(Vector3 at, Quaternion turn, float t)
    {
        for (int i = 0; i < crackCount; i++) if (((Vector3)cracks[i].GetColumn(3) - at).sqrMagnitude < 0.2f) return;
        if (crackCount == MostCracks) return;
        openedAt[crackCount] = t;
        // Near your nose a small one is enough.
        float size = Mathf.Clamp((at - view.transform.position).magnitude * 0.3f, 0.3f, 1f) * Between(chance, 0.75f, 1.1f);
        cracks[crackCount++] = Matrix4x4.TRS(at, turn, new Vector3(size, 1f, size * 0.75f));
    }

    // A way through what is looked at now. When there is no time left for one more after it, he stops where you see him.
    void Launch(ref Crosser one, float t)
    {
        TinyWays.Way way = default;
        bool isFound = false;
        for (int i = 0; i < Tries && !isFound; i++) isFound = TinyWays.Find(view, chance, middle.y, out way) && !IsTaken(way.Seen);
        if (!isFound)
        {
            one.Starts = t + 0.1f;
            return;
        }
        // What is near fills the picture, and goes slower there.
        one.Speed = Between(chance, 0.9f, 1.3f) * Mathf.Clamp((way.Seen - view.transform.position).magnitude * 0.6f, 0.8f, 2f);
        one.Trips = Between(chance, 0f, 1f) < 0.3f ? Between(chance, 0.3f, 0.6f) : -1f;
        float whole = (way.To - way.From).magnitude / one.Speed + (one.Trips > 0f ? Falls : 0f), first = (way.Seen - way.From).magnitude;
        one.IsLast = t + whole + 1f > Stops;
        if (one.IsLast)
        {
            one.Trips = -1f;
            if ((Stops - t) * one.Speed < first)
            {
                way.From = Vector3.MoveTowards(way.Seen, way.From, (Stops - t) * one.Speed);
                way.FromEdge = false;
            }
            one.Starts = Stops - (way.Seen - way.From).magnitude / one.Speed;
            way.To = way.Seen;
        }
        else one.Starts = t;
        (one.Way, one.IsOut) = (way, true);
        if (way.FromEdge) return;
        Vector3 along = (way.Seen - way.From).normalized;
        Crack(way.From + (way.Out.y > 0.7f ? Vector3.zero : -way.Out * 0.035f) + way.Out * 0.012f, way.Out.y > 0.7f ? Quaternion.LookRotation(along + way.Out * 0.001f, way.Out) : Quaternion.LookRotation(Vector3.up, way.Out), one.Starts);
    }

    bool IsTaken(Vector3 at)
    {
        foreach (Crosser one in crossers) if (one.IsLast && (one.Way.Seen - at).sqrMagnitude < 0.022f) return true;
        return false;
    }

    static float Length(Vector2 a, Vector2 b, Vector2 c) => ((b - a).magnitude + (c - b).magnitude) * 1.04f;

    // Around the feet in one bow, and at the same speed all along.
    static Vector2 On(Vector2 a, Vector2 b, Vector2 c, float share)
    {
        float first = (b - a).magnitude, half = first / (first + (c - b).magnitude), t = share < half ? 0.5f * share / half : 0.5f + 0.5f * (share - half) / (1f - half);
        Vector2 bow = b * 2f - (a + c) / 2f, round = Vector2.Lerp(Vector2.Lerp(a, bow, t), Vector2.Lerp(bow, c, t), t);
        Vector2 straight = share < half ? Vector2.Lerp(a, b, share / half) : Vector2.Lerp(b, c, (share - half) / (1f - half));
        return Vector2.Lerp(straight, round, 0.35f);
    }

    static float Ease(float from, float to, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));

    public override void Show(Tripping trip, float at, float length)
    {
        float t = at * Whole / length;
        view = trip.View;
        Vector3 eye = view.transform.position;
        Vector2 feet = new Vector2(eye.x - middle.x, eye.z - middle.z);
        System.Array.Clear(counts, 0, counts.Length);
        foreach (Runner one in runners) Place(one, t, feet, eye);
        for (int i = 0; i < crossers.Length; i++)
        {
            if (!crossers[i].IsOut && t >= crossers[i].Starts && t < Stops - 0.15f) Launch(ref crossers[i], t);
            if (crossers[i].IsOut && t >= crossers[i].Starts) Cross(ref crossers[i], t, eye);
        }
        ShowLamps(t, eye);
        Draw(t);
        if (Application.isPlaying && t < Stops && Mathf.Floor(t * 9f) > Mathf.Floor(last * 9f))
        {
            Runner heard = runners[(int)(t * 9f) * 7 % runners.Count];
            Mixer.Here.Play("Shoe pat", middle + new Vector3(heard.Past.x, 0.05f, heard.Past.y), 0.22f);
        }
        last = t;
    }

    void Place(Runner one, float t, Vector2 feet, Vector3 eye)
    {
        bool isFirst = t < one.FirstStarts + one.FirstLong / one.Speed;
        float since = t - (isFirst ? one.FirstStarts : one.Starts), whole = isFirst ? one.FirstLong : one.Long, down = 0f;
        if (since < 0f) return;
        // Whoever trips slides on a bit, lies there, and is up again.
        if (!isFirst && one.Trips > 0f)
        {
            float falls = one.Trips * one.Long / one.Speed, lies = since - falls;
            down = Ease(0f, 0.12f, lies) * (1f - Ease(Falls - 0.25f, Falls, lies));
            since = lies < 0f ? since : falls + Mathf.Max(0f, lies - Falls) + 0.06f * Mathf.Clamp01(lies / 0.2f) * Mathf.Clamp01((Falls + 0.2f - lies) / 0.2f);
        }
        float share = Mathf.Clamp01(since * one.Speed / whole);
        Vector2 Here(float where) => isFirst ? On(one.First, one.Aside, one.Last, where) : On(one.From, one.Past, one.To, where);
        Vector2 place = Here(share), going = Here(Mathf.Min(1f, share + 0.02f)) - Here(Mathf.Max(0f, share - 0.02f));
        // They run around the feet, wherever those are now.
        Vector2 off = place - feet;
        float near = off.magnitude, room = 0.3f + 0.12f * one.Chance;
        if (near < room) place = feet + (near > 0.01f ? off / near : Vector2.right) * Mathf.Lerp(room, near, near / room * 0.5f);

        float still = isFirst ? 0f : Mathf.InverseLerp(Stops, Stops + 0.1f, t), step = since * one.Speed / (one.Tall * 0.75f) + one.Chance;
        float turn = Mathf.Atan2(going.x, going.y) * Mathf.Rad2Deg;
        // Once on the way he looks over his shoulder, and runs on backwards.
        if (!isFirst) turn += Glance(share, one.Looks, one.Chance);
        float grows = Mathf.Clamp01(since * one.Speed / 0.35f) * (isFirst ? Mathf.Clamp01((1f - share) * whole / 0.35f) : 1f);
        Stand(one.Who, one.Tall, one.Chance, middle + new Vector3(place.x, FloorAt(place), place.y), turn, step, down, still, grows, t, eye);
    }

    void Cross(ref Crosser one, float t, Vector3 eye)
    {
        TinyWays.Way way = one.Way;
        float since = t - one.Starts, whole = (way.To - way.From).magnitude, down = 0f;
        if (one.Trips > 0f)
        {
            float lies = since - one.Trips * whole / one.Speed;
            down = Ease(0f, 0.12f, lies) * (1f - Ease(Falls - 0.25f, Falls, lies));
            if (lies > 0f) since -= Mathf.Min(lies, Falls);
        }
        float went = since * one.Speed, share = Mathf.Clamp01(went / whole);
        if (went > whole && !one.IsLast)
        {
            (one.IsOut, one.Starts) = (false, t + 0.05f + 0.3f * one.Chance);
            return;
        }
        Vector3 going = way.To - way.From, at = way.From + going * share;
        float still = one.IsLast ? Mathf.InverseLerp(Stops, Stops + 0.1f, t) : 0f, comes = Mathf.Clamp01(went / 0.22f), goes = one.IsLast ? 1f : Mathf.Clamp01((whole - went) / 0.22f);
        // Up over the edge of the table, and down from it again.
        if (way.FromEdge) at.y -= one.Tall * (1f - comes);
        if (way.ToEdge) at.y -= one.Tall * (1f - goes);
        float grows = (way.FromEdge ? 1f : comes) * (way.ToEdge ? 1f : goes), turn = Mathf.Atan2(going.x, going.z) * Mathf.Rad2Deg + Glance(share, 0.3f + 0.4f * one.Chance, one.Chance);
        Stand(one.Who, one.Tall, one.Chance, at, turn, went / (one.Tall * 0.75f) + one.Chance, down, still, grows, t, eye);
    }

    static float Glance(float share, float from, float chance) => 150f * Mathf.Sin(Mathf.PI * Mathf.Clamp01((share - from) / 0.12f)) * (chance < 0.5f ? 1f : -1f);

    void Stand(int who, float tall, float own, Vector3 at, float turn, float step, float down, float still, float grows, float t, Vector3 eye)
    {
        // The wave goes from the nearest to the furthest.
        float beat = Turns + 0.07f * new Vector2(at.x - eye.x, at.z - eye.z).magnitude + 0.05f * own, faces = Ease(beat, beat + 0.2f, t);
        turn = Mathf.LerpAngle(turn, Mathf.Atan2(eye.x - at.x, eye.z - at.z) * Mathf.Rad2Deg, still * faces);
        float hop = Mathf.Abs(Mathf.Sin(step * Mathf.PI)) * 0.2f * tall * (1f - still) * (1f - down) + Mathf.Sin(Mathf.PI * Mathf.InverseLerp(Points, Points + 0.16f, t)) * 0.35f * tall;
        float lean = Mathf.Lerp(18f, -9f * faces, still), rock = Mathf.Sin(step * Mathf.PI) * 9f * (1f - still) * (1f - down);
        Quaternion pose = Quaternion.Euler(0f, turn, 0f) * Quaternion.Euler(Mathf.Lerp(lean, 86f, down), 0f, rock);
        int kind = who * 3 + (still > 0f && t < Points ? 2 : still > 0f || (int)step % 2 == 0 ? 0 : 1);
        places[kind][counts[kind]++] = Matrix4x4.TRS(at + Vector3.up * (hop + 0.02f * down), pose, Vector3.one * (Tall(kind) * tall * grows));
    }

    // The meshes are people of their own length; that of the doll, because an arm that points is no length.
    float Tall(int kind) => 1f / meshes[kind / 3 * 3 + 2].bounds.max.y;

    // A low light from aside: long shadows, and light on the faces that look at you. When they point it comes from where they point.
    void ShowLamps(float t, Vector3 eye)
    {
        float comes = Ease(0f, 0.8f, t), up = Ease(Points, Points + 0.35f, t);
        Vector3 floorHere = new Vector3(eye.x, middle.y, eye.z);
        lamp.transform.position = floorHere + ahead * 0.9f + Vector3.Cross(Vector3.up, ahead) * 2.3f + Vector3.up * 1.8f;
        lamp.transform.rotation = Quaternion.LookRotation(floorHere + ahead * 1.7f - lamp.transform.position);
        lamp.color = Color.HSVToRGB(Mathf.Repeat(0.11f - t * 0.03f, 1f), 0.25f, 1f);
        lamp.intensity = 34f * comes * (1f - 0.75f * up);
        // A little from where you look, or they are only black against the light.
        fill.transform.position = eye + Vector3.up * 0.3f;
        (fill.color, fill.intensity) = (lamp.color, 12f * comes * (1f - 0.7f * up));
        above.transform.SetPositionAndRotation(floorHere + ahead * 1.5f + Vector3.up * 3.6f, Quaternion.LookRotation(Vector3.down, ahead));
        above.color = new Color(0.8f, 0.9f, 1f);
        above.intensity = 75f * up;
    }

    void Draw(float t)
    {
        for (int i = 0; i < crackCount; i++) opened[i] = cracks[i] * Matrix4x4.Scale(new Vector3(1f, 1f, Ease(openedAt[i] - 0.1f, openedAt[i] + 0.25f, t)));
        var how = new RenderParams(clay) { camera = view, worldBounds = new Bounds(middle, Vector3.one * 16f), shadowCastingMode = ShadowCastingMode.On, receiveShadows = true };
        for (int i = 0; i < counts.Length; i++) if (counts[i] > 0) Graphics.RenderMeshInstanced(how, meshes[i], 0, places[i], counts[i]);
        how.shadowCastingMode = ShadowCastingMode.Off;
        if (crackCount > 0) Graphics.RenderMeshInstanced(how, crack, 0, opened, crackCount);
    }

    static Mesh Mirrored(Mesh from)
    {
        Mesh mirrored = Instantiate(from);
        Vector3 Flip(Vector3 v) => new Vector3(-v.x, v.y, v.z);
        mirrored.SetVertices(System.Array.ConvertAll(from.vertices, Flip));
        mirrored.SetNormals(System.Array.ConvertAll(from.normals, Flip));
        int[] order = from.triangles;
        for (int i = 0; i < order.Length; i += 3) (order[i], order[i + 1]) = (order[i + 1], order[i]);
        mirrored.SetTriangles(order, 0);
        return mirrored;
    }

    // A crack in the floor with light under it: hot in the middle, dark at the broken edges. As wide as x, and flat.
    static Mesh CrackShape()
    {
        const int steps = 12;
        const float half = 0.34f, wide = 0.075f;
        var chance = new System.Random(5);
        var corners = new List<Vector3>();
        var normals = new List<Vector3>();
        var colors = new List<Color>();
        var surfaces = new List<Vector4>();
        var order = new List<int>();
        void Add(float x, float z, Color color, float glow)
        {
            corners.Add(new Vector3(x, 0f, z));
            normals.Add(Vector3.up);
            colors.Add(color);
            surfaces.Add(new Vector4(0f, 0f, glow, 1f));
        }
        Color hot = new Color(1f, 0.42f, 0.08f), ember = new Color(0.55f, 0.07f, 0.01f), black = new Color(0.01f, 0.005f, 0.004f);
        for (int i = 0; i <= steps; i++)
        {
            float along = i / (float)steps * 2f - 1f, open = wide * (1f - along * along), bent = i % 2 == 0 ? 0.018f : -0.018f, x = along * half;
            float back = open * Between(chance, 0.6f, 1.2f), front = open * Between(chance, 0.6f, 1.2f);
            Add(x, bent - back - 0.018f, black, 0f);
            Add(x, bent - back, ember, 0.35f);
            Add(x, bent, hot, 0.75f);
            Add(x, bent + front, ember, 0.35f);
            Add(x, bent + front + 0.018f, black, 0f);
            for (int k = 0; k < 4 && i > 0; k++)
            {
                int a = (i - 1) * 5 + k, b = i * 5 + k;
                order.AddRange(new[] { a, a + 1, b + 1, a, b + 1, b });
            }
        }
        var mesh = new Mesh { name = "Tiny crack" };
        mesh.SetVertices(corners);
        mesh.SetNormals(normals);
        mesh.SetColors(colors);
        mesh.SetUVs(0, surfaces);
        mesh.SetUVs(2, new List<Vector4>(new Vector4[corners.Count]));
        mesh.SetTriangles(order, 0);
        return mesh;
    }

    public override void End(Tripping trip)
    {
        for (int i = 0; i < Friends; i++) DestroyImmediate(meshes[i * 3 + 1]);
        DestroyImmediate(crack);
        DestroyImmediate(lamp.gameObject);
        DestroyImmediate(above.gameObject);
        DestroyImmediate(fill.gameObject);
    }
}
