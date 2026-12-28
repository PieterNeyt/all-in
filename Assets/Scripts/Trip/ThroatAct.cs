using System;
using UnityEngine;
using UnityEngine.Rendering;

// The room turns to flesh from the farthest doorway on: ribs, teeth, a tongue that comes for you, and then it swallows. What the last wave has passed is stone again.
public class ThroatAct : TripAct
{
    public ThroatThings Things;

    // The hole of a doorway, as in Shared.OnArch: half its width, where the arch begins, how high its point is, and where its face lies seen from the port.
    public const float Half = 1.2f, Spring = 1.55f, Top = 3.3f, Round = ((Top - Spring) * (Top - Spring) + Half * Half) / (2f * Half);
    const float Face = -0.64f;
    const int Strands = 60, Doors = 4, PerSide = 14, Low = 8, PerDoor = PerSide * 2 + Low;
    // The act was timed for this many seconds.
    const float Timed = 11f;

    static readonly int AxisId = Shader.PropertyToID("_ThroatAxis"), RoomId = Shader.PropertyToID("_ThroatRoom"), SizeId = Shader.PropertyToID("_ThroatSize"), EyeId = Shader.PropertyToID("_ThroatEye"), MouthId = Shader.PropertyToID("_ThroatMouth"), TimeId = Shader.PropertyToID("_ThroatTime"), BareId = Shader.PropertyToID("_ThroatBare");

    readonly Vector4[] bare = new Vector4[5], hangs = new Vector4[Strands];
    readonly Matrix4x4[] slime = new Matrix4x4[Strands];
    Matrix4x4[][] teeth;
    int[] counts;
    TripRoom room;
    ThroatTongue tongue;
    Light lamp;
    Transform[] ports;
    Transform mouth;
    Vector3 axis, middle, half;
    float far, near, last, settled;

    public override void Begin(Tripping trip)
    {
        room = new TripRoom(TripRoom.Here);
        (last, settled) = (0f, 0f);
        Transform at = room.Room.transform, view = trip.View.transform;
        ports = Array.ConvertAll(room.Room.Ports, p => p.At);
        // The doorway you see best is the mouth, and the throat runs straight through the room towards it.
        Vector3 Way(Transform port) => Vector3.ProjectOnPlane(port.position - view.position, Vector3.up);
        mouth = ports[0];
        foreach (Transform port in ports) if (Worth(Way(port), view.forward) > Worth(Way(mouth), view.forward)) mouth = port;
        Vector3 way = at.InverseTransformDirection(Way(mouth));
        axis = at.TransformDirection(Mathf.Abs(way.x) > Mathf.Abs(way.z) ? new Vector3(Mathf.Sign(way.x), 0f, 0f) : new Vector3(0f, 0f, Mathf.Sign(way.z)));
        Bounds bounds = room.Room.Bounds;
        middle = at.TransformPoint(bounds.center);
        Vector3 size = at.InverseTransformDirection(axis);
        half = Mathf.Abs(size.x) > 0.5f ? new Vector3(bounds.extents.z, bounds.extents.y, bounds.extents.x) : bounds.extents;
        (far, near) = (half.z + 2.5f, -half.z - 3.5f);

        teeth = Array.ConvertAll(Things.Teeth, _ => new Matrix4x4[Doors * PerDoor]);
        counts = new int[Things.Teeth.Length];
        tongue = new ThroatTongue(Things.Tongue);
        tongue.Place(mouth, view.position, at.position.y);
        for (int i = 0; i < Strands; i++)
        {
            hangs[i] = at.TransformPoint(bounds.center + Vector3.Scale(bounds.extents * 0.86f, new Vector3(Part(trip, i, 1) * 2f - 1f, 1f, Part(trip, i, 2) * 2f - 1f)));
            hangs[i].w = Part(trip, i, 3);
        }

        // As a doctor looks down a throat: a small lamp beside the eye, so that everything wet shines.
        lamp = new GameObject("Throat lamp").AddComponent<Light>();
        (lamp.type, lamp.color, lamp.range, lamp.shadows, lamp.intensity) = (LightType.Point, new Color(1f, 0.74f, 0.62f), 13f, LightShadows.None, 0f);
        lamp.transform.SetParent(view, false);
        lamp.transform.localPosition = new Vector3(0.35f, 0.3f, 0.1f);
    }

    static float Worth(Vector3 way, Vector3 look) => Vector3.Dot(way.normalized, look) * 6f + Mathf.Min(way.magnitude, 9f);

    static float Part(Tripping trip, int i, int which) => Mathf.Repeat(Mathf.Sin(i * 12.9898f + which * 78.233f + trip.Seed % 977) * 43758.547f, 1f);

    static float Soft(float from, float to, float v) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, v));

    static float Bell(float v) => Mathf.Exp(-v * v);

    public override void Show(Tripping trip, float at, float length)
    {
        room.Update();
        float t = at * Timed / length, calm = trip.IsCalm ? 0.45f : 1f;
        // Nothing bends before the room is fine enough for it.
        if (room.IsReady) settled = Mathf.Min(1f, settled + Mathf.Clamp(at - last, 0f, 0.1f) / 1.2f);
        last = at;
        Vector3 eye = trip.View.transform.position;
        // Two waves: the first only tastes, the second swallows and leaves stone behind.
        bool isLast = t > 7.4f;
        float wave = isLast ? Mathf.Lerp(far, near, Mathf.Pow(Mathf.InverseLerp(7.9f, 10.8f, t), 1.25f)) : Mathf.Lerp(far, near, Mathf.InverseLerp(5.2f, 7.4f, t));
        float tight = (isLast ? 0.93f * Soft(7.6f, 8.3f, t) : 0.42f * Soft(5.2f, 5.7f, t) * Soft(7.4f, 6.9f, t)) * calm * settled;
        float grown = Mathf.Pow(Mathf.InverseLerp(0f, 3.6f, t), 1.3f) * (2f * half.z + half.x + 5f), bend = Soft(1.2f, 4.5f, t) * Mathf.SmoothStep(0f, 1f, settled);
        // Two thumps and a rest, with the heart of the music.
        float thump = Mathf.Repeat((trip.Seconds - TripRules.Quiet) / TripTune.GreenBeat + 0.12f, 1f), beat = Bell((thump - 0.12f) * 9f) + 0.6f * Bell((thump - 0.4f) * 9f);

        Shader.SetGlobalVector(AxisId, new Vector4(axis.x, axis.y, axis.z, 1f));
        Shader.SetGlobalVector(RoomId, new Vector4(middle.x, middle.y, middle.z, half.y));
        Shader.SetGlobalVector(SizeId, new Vector4(half.x, 0.85f * bend * calm, (0.24f + 0.03f * beat) * bend * calm, tight));
        Shader.SetGlobalVector(EyeId, new Vector4(eye.x, eye.y, eye.z, wave));
        Shader.SetGlobalVector(MouthId, new Vector4(mouth.position.x, mouth.position.y + 1.5f, mouth.position.z, grown));
        Shader.SetGlobalVector(TimeId, new Vector4(t, beat, isLast ? 1f : 0f, 0f));
        Bare(trip);

        float mine = Vector3.Dot(eye - middle, axis);
        lamp.intensity = Soft(0.8f, 3.5f, t) * (isLast ? Soft(mine - 3f, mine + 1f, wave) : 1f) * (5.5f + 0.7f * beat);

        var how = new RenderParams(Things.Clay) { camera = trip.View, worldBounds = new Bounds(middle, Vector3.one * 60f), shadowCastingMode = ShadowCastingMode.On, receiveShadows = true, rendererShaderUserValue = room.Number };
        float reach = Soft(2.9f, 5.4f, t) * Soft(8.5f, 7.6f, t);
        if (reach > 0.01f) Graphics.RenderMesh(how, tongue.Shape(eye, reach, t), 0, Matrix4x4.identity);
        how.shadowCastingMode = ShadowCastingMode.Off;
        ShowTeeth(how, eye, t, wave, isLast);
        ShowSlime(how, eye, t, wave, isLast);
        ShowUvula(how, t, wave, isLast);
    }

    // Friends and the demon stay who they are.
    void Bare(Tripping trip)
    {
        Array.Clear(bare, 0, bare.Length);
        for (int i = 0; i < trip.Friends.Count; i++) bare[i] = Feet(trip.Friends[i].Root.position, 2f);
        if (House.Now != null) bare[4] = Feet(House.Now.Him.transform.position, 3f);
        Shader.SetGlobalVectorArray(BareId, bare);
    }

    static Vector4 Feet(Vector3 at, float high) => new Vector4(at.x, at.y, at.z, high);

    // 1 until the last wave has gone by.
    float Left(Vector3 place, float wave, bool isLast) => isLast ? Soft(0.4f, -0.6f, Vector3.Dot(place - middle, axis) - wave) : 1f;

    // One side of the hole, from the floor to its point, and the way out of the hole.
    public static Vector3 OnArch(float side, float along, out Vector3 away)
    {
        away = new Vector3(side, 0f, 0f);
        if (along <= Spring) return new Vector3(side * Half, along, 0f);
        float angle = (along - Spring) / Round;
        away = new Vector3(side * Mathf.Cos(angle), Mathf.Sin(angle), 0f);
        return new Vector3(side * (Half - Round), Spring, 0f) + away * Round;
    }

    public static float ArchLength => Spring + Round * Mathf.Atan2(Top - Spring, Round - Half);

    void ShowTeeth(RenderParams how, Vector3 eye, float t, float wave, bool isLast)
    {
        Array.Clear(counts, 0, counts.Length);
        for (int d = 0; d < Mathf.Min(ports.Length, Doors); d++)
        {
            Transform port = ports[d];
            float later = 1.7f + Mathf.Min(1.2f, Vector3.Distance(port.position, mouth.position) * 0.08f), shown = Soft(later, later + 1.7f, t) * Left(port.position, wave, isLast);
            if (shown <= 0f) continue;
            Matrix4x4 face = Matrix4x4.TRS(port.position, port.rotation, Vector3.one) * Matrix4x4.Translate(new Vector3(0f, 0f, Face));
            // Whoever walks through a doorway is not bitten.
            float free = Mathf.InverseLerp(1.1f, 2.6f, Vector3.Distance(eye, port.position + Vector3.up * 1.6f)), bite = 0.5f + 0.5f * Mathf.Sin(t * 1.7f + d * 2f);
            Graphics.RenderMesh(how, Things.Gum, 0, face * Matrix4x4.Scale(new Vector3(1f, 1f, Mathf.Lerp(0.05f, 1f, shown))));
            for (int i = 0; i < PerDoor; i++)
            {
                float own = Mathf.Repeat(Mathf.Sin((i + d * 41) * 91.7f) * 4375.5f, 1f), grow = Soft(own * 0.5f, 0.5f + own * 0.5f, shown);
                if (grow <= 0f) continue;
                Vector3 foot, inward;
                float high;
                if (i < PerSide * 2)
                {
                    int n = i / 2;
                    foot = OnArch(i % 2 * 2f - 1f, Mathf.Lerp(0.35f, ArchLength - 0.07f, (n + 0.5f + (own - 0.5f) * 0.3f) / PerSide), out Vector3 away) + away * 0.05f;
                    inward = -away;
                    high = (0.34f + 0.3f * own + (n >= PerSide - 4 && n % 3 == 1 ? 0.35f : 0f)) * (0.88f + 0.12f * bite) * Mathf.Lerp(0.35f, 1f, free);
                }
                else
                {
                    (foot, inward) = (new Vector3(((i - PerSide * 2 + 0.5f) / Low * 2f - 1f) * 1.08f, -0.03f, 0.04f), Vector3.up);
                    high = (0.13f + 0.12f * own) * free;
                }
                Vector3 leans = (inward + new Vector3((own - 0.5f) * 0.35f, 0f, -0.25f - 0.3f * own)).normalized;
                int kind = (int)(own * 97f) % Things.Teeth.Length;
                float wide = 0.2f + 0.1f * Mathf.Repeat(own * 7f, 1f);
                teeth[kind][counts[kind]++] = face * Matrix4x4.TRS(foot + Vector3.back * (0.04f + 0.05f * own), Quaternion.FromToRotation(Vector3.up, leans), new Vector3(wide, high * grow, wide));
            }
        }
        for (int k = 0; k < Things.Teeth.Length; k++) if (counts[k] > 0) Graphics.RenderMeshInstanced(how, Things.Teeth[k], 0, teeth[k], counts[k]);
    }

    // Threads that hang from above, get longer, and swing after the wave.
    void ShowSlime(RenderParams how, Vector3 eye, float t, float wave, bool isLast)
    {
        Vector3 across = Vector3.Cross(axis, Vector3.up);
        for (int i = 0; i < Strands; i++)
        {
            Vector3 top = hangs[i];
            float own = hangs[i].w, grow = Soft(2.4f + own * 2f, 4.6f + own * 2f, t) * Left(top, wave, isLast), size = Mathf.Min(1f, grow * 5f) * Mathf.InverseLerp(1.5f, 3.5f, new Vector2(top.x - eye.x, top.z - eye.z).magnitude);
            float low = middle.y - half.y + Mathf.Lerp(1.9f, 3.4f, Mathf.Repeat(own * 13f, 1f)) + 0.12f * Mathf.Sin(t * 0.8f + own * 30f);
            float swing = Mathf.Sin(t * 1.6f + own * 20f) * 2.5f + 14f * Bell((Vector3.Dot(top - middle, axis) - wave) / 2.5f);
            slime[i] = Matrix4x4.TRS(top, Quaternion.AngleAxis(swing, across), new Vector3(size, (top.y - low) * grow, size));
        }
        Graphics.RenderMeshInstanced(how, Things.Slime, 0, slime);
    }

    void ShowUvula(RenderParams how, float t, float wave, bool isLast)
    {
        float along = half.z * 0.42f, size = half.y / 2.2f;
        Vector3 top = middle + axis * along + Vector3.up * half.y;
        float grow = Soft(2.6f, 4.4f, t) * Left(top, wave, isLast), swing = Mathf.Sin(t * 1.9f) * 7f + 40f * Bell((along - wave) / 2f);
        if (grow > 0f) Graphics.RenderMesh(how, Things.Uvula, 0, Matrix4x4.TRS(top, Quaternion.AngleAxis(swing, Vector3.Cross(axis, Vector3.up)), new Vector3(size, size * grow, size)));
    }

    public override void End(Tripping trip)
    {
        Shader.SetGlobalVector(AxisId, Vector4.zero);
        room.Restore();
        tongue.Free();
        TripRoom.Discard(lamp.gameObject);
    }
}
