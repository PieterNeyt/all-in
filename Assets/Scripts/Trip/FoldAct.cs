using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The far half of the room folds up like the page of a book, until its floor hangs above you. Up there you walk yourself, look at yourself, and climb down.
// Nothing solid moves. Whoever walks on pushes the hinge ahead of him, so the floor before his feet always lies flat.
public class FoldAct : TripAct
{
    // Seconds of an act of Whole seconds; a shorter act goes faster.
    const float Whole = 12f, Opens = 0.5f, Open = 2.4f, Rises = 1.3f, Lies = 4.3f, Grows = 2.6f, Walks = 3f, Stops = 5.5f, Drops = 6.5f, Climbs = 7f, Arrives = 10.1f, Shuts = 11.2f;
    const float Shine = 8f, Bright = 22f;
    const float Ahead = 1.3f, Nearest = 1f, Wall = 0.6f, Gap = 0.22f, Head = 2.3f, Leaves = 0.5f, Most = 10f;
    // The bounds take turns, and are so much wider for what moves in between.
    const int Turns = 4;
    const float Wider = 0.7f, Coarser = 1f;
    static readonly float[] Lanes = { 0f, 0.5f, -0.5f, 1f, -1f, 1.6f, -1.6f, 2.3f, -2.3f };

    // By number of the Speaker, the models of People.
    public GameObject[] Models;

    struct Part { public Renderer Renderer; public Bounds Rest; public ShadowCastingMode Shadow; public float Bias; }
    struct Lamp { public Transform At; public Vector3 Place; public Quaternion Turn; }

    readonly List<Part> parts = new List<Part>();
    readonly List<Renderer> moving = new List<Renderer>();
    readonly List<Renderer> unseen = new List<Renderer>();
    readonly List<Lamp> lamps = new List<Lamp>();
    readonly TripFolding fold = new TripFolding();
    TripSlices slices;
    OtherMe other;
    TripFog fog;
    Light glow;
    Room room;
    float wall, roof, lane, last, leftAt;
    // Where the bounds were last worked out for, and how many turns ago that was.
    Vector3 shape;
    int turns;

    public override void Begin(Tripping trip)
    {
        Vector3 eye = trip.View.transform.position;
        var player = trip.View.GetComponentInParent<Player>();
        Begin(trip, System.Array.Find(FindObjectsByType<Room>(FindObjectsSortMode.None), r => r.IsShown && r.Bounds.Contains(r.transform.InverseTransformPoint(eye))), player.Who);
        // These can walk in later. Without this they would be culled where they are, while they are seen up there.
        foreach (TripFriend friend in trip.Friends) Follow(friend.Root);
        foreach (DemonLook him in FindObjectsByType<DemonLook>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Follow(him);
    }

    void Follow(Component body) => moving.AddRange(body.GetComponentsInChildren<Renderer>(true));

    public void Begin(Tripping trip, Room here, Speaker who)
    {
        (room, last, leftAt, shape, turns) = (here, -1f, float.PositiveInfinity, Vector3.zero, 0);
        Transform view = trip.View.transform;
        Choose(view);
        other = new OtherMe(Models[(int)who], who);

        var all = new List<Renderer>();
        foreach (Renderer part in room.GetComponentsInChildren<Renderer>())
        {
            // What is not drawn may be gone before the act is.
            if (!part.enabled) continue;
            Bounds bounds = part.bounds;
            float half = Mathf.Abs(fold.Way.x) * bounds.extents.x + Mathf.Abs(fold.Way.z) * bounds.extents.z;
            if (fold.Of(bounds.center) + half < 0f) continue;
            // Dust, water and films of blood have shaders of their own, that do not fold.
            if (part.sharedMaterial.shader != Models[0].GetComponentInChildren<Renderer>().sharedMaterial.shader)
            {
                if (!part.forceRenderingOff) unseen.Add(part);
                continue;
            }
            // Shadows of what hangs over your head cost more than they show.
            if (part.shadowCastingMode == ShadowCastingMode.ShadowsOnly)
            {
                if (!part.forceRenderingOff) unseen.Add(part);
                continue;
            }
            all.Add(part);
            parts.Add(new Part { Renderer = part, Rest = bounds, Shadow = part.shadowCastingMode, Bias = part.meshLodSelectionBias });
        }
        slices = new TripSlices(all, new Vector4(fold.Way.x, 0f, fold.Way.z, -fold.Hinge));
        foreach (Light lamp in room.Lamps) if (fold.Of(lamp.transform.position) > 0f) lamps.Add(new Lamp { At = lamp.transform, Place = lamp.transform.position, Turn = lamp.transform.rotation });
        moving.AddRange(other.Parts);
        fog = new TripFog(Models[0].GetComponentInChildren<Renderer>().sharedMaterial);
        // In the middle of the bend, so that it reaches the floor and the page alike.
        glow = new GameObject("Fold light").AddComponent<Light>();
        (glow.type, glow.range, glow.shadows, glow.intensity) = (LightType.Point, Shine, LightShadows.None, 0f);
    }

    // The side with the most room, and rather the one that is looked at.
    void Choose(Transform view)
    {
        Vector3 eye = room.transform.InverseTransformPoint(view.position), look = room.transform.InverseTransformDirection(view.forward);
        float best = float.NegativeInfinity;
        Bounds bounds = room.Bounds;
        for (int i = 0; i < 4; i++)
        {
            Vector3 way = i switch { 0 => Vector3.forward, 1 => Vector3.back, 2 => Vector3.right, _ => Vector3.left };
            float far = Vector3.Dot(bounds.center - eye, way) + Mathf.Abs(Vector3.Dot(bounds.extents, way));
            float worth = Mathf.Min(far, Most) + 3f * Vector3.Dot(look, way);
            if (worth <= best) continue;
            best = worth;
            Vector3 across = new Vector3(way.z, 0f, -way.x);
            (fold.Way, wall) = (room.transform.TransformDirection(way), far - Wall);
            fold.Half = Mathf.Abs(Vector3.Dot(bounds.extents, across)) + 0.05f;
            fold.Middle = Vector3.Dot(room.transform.TransformPoint(bounds.center), fold.Across);
        }
        fold.Floor = room.transform.position.y;
        fold.Hinge = Vector3.Dot(view.position, fold.Way) + Ahead;
        wall += fold.Hinge - Ahead;
        roof = bounds.max.y + 0.6f;
        lane = Lane(Vector3.Dot(view.position, fold.Across));
    }

    // Where he can walk the furthest without going through a table.
    float Lane(float mine)
    {
        float best = mine, most = -1f;
        foreach (float aside in Lanes)
        {
            float across = mine + aside, free = -Mathf.Abs(aside) * 1.5f;
            if (Mathf.Abs(across - fold.Middle) > fold.Half - 1.2f) continue;
            for (float s = 0f; s < wall - fold.Hinge - 0.4f; s += 0.4f)
                if (!Physics.CheckCapsule(fold.At(s, across, 0.45f), fold.At(s, across, 1.5f), 0.3f, ~0, QueryTriggerInteraction.Ignore)) free += 0.4f;
            if (free > most) (best, most) = (across, free);
        }
        return best;
    }

    static float Ease(float from, float to, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));

    // Heavy when it comes off the floor, and it sways when it hangs.
    static float Rise(float t, bool isCalm)
    {
        float way = Mathf.Clamp01((t - Rises) / (Lies - Rises)), up = way * way * way * (way * (6f * way - 15f) + 10f);
        float since = Mathf.Max(0f, t - Lies + 0.25f);
        return isCalm ? up : up + 0.035f * Mathf.Sin(since * 5f) * Mathf.Exp(-since * 1.6f) * Mathf.Min(1f, since * 6f);
    }

    public override void Show(Tripping trip, float at, float length)
    {
        float t = at * Whole / length;
        Vector3 eye = trip.View.transform.position;
        if (float.IsInfinity(leftAt) && !room.Bounds.Contains(room.transform.InverseTransformPoint(eye))) leftAt = at;
        // Whoever walks out of the room leaves it as it is.
        float stays = 1f - Ease(leftAt, leftAt + Leaves, at), shuts = trip.IsCalm ? 0f : Mathf.Pow(Mathf.InverseLerp(Shuts, Whole, t), 2f);
        if (trip.IsCalm) stays *= 1f - Ease(Arrives, Whole, t);

        fold.Hinge = Mathf.Max(fold.Hinge, Vector3.Dot(eye, fold.Way) + Nearest);
        float page = wall - fold.Hinge, high = Mathf.Lerp(Mathf.Clamp(page * 0.3f, 2.35f, 2.9f), 0.95f, shuts);
        fold.Far = page + 1f;
        float full = Mathf.PI * high, much = Mathf.InverseLerp(1.2f, 3.2f, page) * stays;
        fold.Bend = Mathf.Max(0.2f, Mathf.Min(Mathf.PI * Mathf.Clamp(page * 0.3f, 2.35f, 2.9f), Mathf.Max(page * 0.5f, 3f), page * 0.75f));
        float up = Rise(t, trip.IsCalm) * much;
        fold.Angle = up < 0.001f ? 0f : Mathf.PI * up;
        fold.Round = Mathf.Lerp(fold.Bend, full, Mathf.Clamp01(up));
        fold.Lag = trip.IsCalm ? 0f : 0.16f * (Rise(t + 0.05f, false) - Rise(t - 0.05f, false)) / 0.1f * much;
        float open = Ease(Opens, Open, t) * stays;
        fold.TornFar = Mathf.Lerp(roof, high - Gap, open);
        // Not lower than whoever stands before you when the book shuts.
        fold.TornNear = Mathf.Max(fold.TornFar, Mathf.Lerp(roof, Head, open));
        fold.TornFrom = -(page - fold.Bend + 1.4f) * open;
        fold.Steep = 1.6f;
        fold.Glow = open;
        fold.Send();

        slices.Put(Mathf.InverseLerp(Opens, Rises - 0.1f, t));
        if (t > Rises - 0.1f && last <= Rises - 0.1f)
        {
            foreach (Renderer part in unseen) part.forceRenderingOff = true;
            foreach (Part part in parts) (part.Renderer.shadowCastingMode, part.Renderer.meshLodSelectionBias) = (ShadowCastingMode.Off, part.Bias + Coarser);
        }
        if (open > 0f) fog.Draw(trip.View, t);
        ShowOther(t, eye);
        ShowLamps();
        // At the end it comes to your side, so that his face is not dark.
        glow.transform.position = fold.At(Mathf.Lerp(0.3f, -0.9f, Ease(Arrives - 0.5f, Shuts, t)), Mathf.Lerp(fold.Middle, lane, 0.5f), high * 1.05f);
        glow.color = Color.HSVToRGB(Mathf.Repeat(0.09f - t * 0.035f, 1f), 0.3f, 1f);
        glow.intensity = Bright * Mathf.Sqrt(Mathf.Clamp01(up)) * open;
        Widen();
        foreach (Renderer part in moving)
        {
            part.ResetBounds();
            Bounds rest = part.bounds;
            if (Mathf.Abs(Vector3.Dot(rest.center, fold.Across) - fold.Middle) < fold.Half && fold.Of(rest.center) > -1f) part.bounds = fold.Folded(rest);
        }
        if (Application.isPlaying) Hear(t, eye);
        last = t;
    }

    // All at once, for a single picture.
    public void WidenAll()
    {
        foreach (Part part in parts) part.Renderer.bounds = fold.Folded(part.Rest);
    }

    void Widen()
    {
        var now = new Vector3(fold.Angle, fold.Hinge, fold.Round);
        if (now != shape) (shape, turns) = (now, 0);
        if (turns == Turns) return;
        turns++;
        for (int i = Time.frameCount % Turns; i < parts.Count; i += Turns)
        {
            Bounds bounds = fold.Folded(parts[i].Rest);
            bounds.Expand(Wider * 2f);
            parts[i].Renderer.bounds = bounds;
        }
    }

    void ShowOther(float t, Vector3 eye)
    {
        float page = wall - fold.Hinge, stops = fold.Bend * 0.8f, from = Mathf.Min(page - 0.5f, stops + 3.4f);
        // In bursts, and between them he hangs still.
        float climbed = 0f;
        const int bursts = 4;
        for (int i = 0; i < bursts; i++)
        {
            float start = Mathf.Lerp(Climbs, Arrives, i / (float)bursts), much = Mathf.InverseLerp(start, start + 0.55f, t);
            climbed += (1f - (1f - much) * (1f - much)) / bursts;
        }
        float walked = Mathf.Clamp01((t - Walks) / (Stops - Walks)), went = (from - stops) * (walked + 0.12f * Mathf.Sin(walked * Mathf.PI)) + (stops + 0.3f) * climbed;
        float s = from - went, isBent = s > fold.Bend || s < 0f ? 1f : fold.Round / fold.Bend, rears = Ease(Arrives, Shuts, t), crawls = Ease(Drops, Climbs, t) * (1f - 0.9f * rears), body = Mathf.Lerp(0.9f, 0.45f, crawls);
        other.Show(fold, new OtherMe.Moment
        {
            // Eye to eye at the end, however small you are.
            Grown = Ease(Grows, Walks + 0.3f, t) * Mathf.Lerp(1f, Mathf.Max(1f, (eye.y - fold.Floor - 0.2f) / other.Tall), rears), From = from, Went = went, Across = Mathf.Lerp(lane, Vector3.Dot(eye, fold.Across), Ease(Climbs + 1f, Arrives, t)), Eye = eye, Crawls = crawls,
            Looks = Ease(Stops - 0.1f, Stops + 0.45f, t), Reaches = rears, Opens = Ease(Arrives - 0.4f, Shuts, t),
            Stretched = Mathf.Lerp(1f, Mathf.Max(1f, isBent * (1f - fold.Angle * body / fold.Round)), Mathf.Min(Mathf.InverseLerp(fold.Bend + 0.3f, fold.Bend - 0.3f, s), Mathf.InverseLerp(-0.3f, 0.3f, s))),
        });
    }

    // The lamps of the page go up with it.
    void ShowLamps()
    {
        foreach (Lamp lamp in lamps)
        {
            float s = fold.Of(lamp.Place);
            if (s > 0f) lamp.At.SetPositionAndRotation(fold.Folded(lamp.Place), Quaternion.AngleAxis(fold.TurnAt(s), fold.Axis) * lamp.Turn);
        }
    }

    void Hear(float t, Vector3 eye)
    {
        bool IsNow(float moment) => last < moment && t >= moment;
        if (IsNow(Opens)) Mixer.Here.Play("Planks crack", fold.At(1f, fold.Middle, 3f), 0.35f);
        if (IsNow(Rises)) Mixer.Here.Play("Castle moves", fold.At(2f, fold.Middle, 1f), 0.5f);
        for (float step = Walks; step < Stops; step += 0.42f) if (IsNow(step)) Mixer.Here.Play("Step stone", eye + fold.Way * (Stops - step - 1f) + Vector3.up * 2.5f, 0.5f);
        if (IsNow(Drops)) Mixer.Here.Play("Bone cracks", eye + fold.Way * 3f + Vector3.up * 2f, 0.4f);
        for (int i = 0; i < 4; i++) if (IsNow(Mathf.Lerp(Climbs, Arrives, i / 4f))) Mixer.Here.Play("Body dragged", eye + fold.Way * 2.5f + Vector3.up * (2f - i * 0.5f), 0.35f);
    }

    public override void End(Tripping trip)
    {
        TripFolding.Sober();
        slices.Back();
        foreach (Lamp lamp in lamps) if (lamp.At != null) lamp.At.SetPositionAndRotation(lamp.Place, lamp.Turn);
        fog.Gone();
        foreach (Part part in parts)
        {
            part.Renderer.ResetBounds();
            (part.Renderer.shadowCastingMode, part.Renderer.meshLodSelectionBias) = (part.Shadow, part.Bias);
        }
        other.Gone();
        DestroyImmediate(glow.gameObject);
        moving.RemoveAll(part => part == null);
        foreach (Renderer part in moving) part.ResetBounds();
        foreach (Renderer part in unseen) part.forceRenderingOff = false;
        unseen.Clear();
        parts.Clear();
        moving.Clear();
        lamps.Clear();
    }
}
