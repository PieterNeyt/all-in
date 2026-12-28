using UnityEngine;

// The same sums as TripFold.hlsl, for everything that is not a corner of a mesh: lamps, edges, and where somebody up there looks.
public class TripFolding
{
    static readonly int Page = Shader.PropertyToID("_FoldPage"), Line = Shader.PropertyToID("_FoldLine"), RoomOf = Shader.PropertyToID("_FoldRoom"), Tear = Shader.PropertyToID("_FoldTear");
    const int Marks = 96;

    // Along the floor of the far half, away from whoever watches.
    public Vector3 Way;
    public float Hinge, Floor, Middle, Half, Far;
    // Radians, metres of floor in the bend, length of the bend, how much the end lags.
    public float Angle, Bend, Round, Lag;
    // Heights above the floor at which the room is torn, behind the hinge from where it rises, how steeply, how bright.
    public float TornFar, TornNear, TornFrom, Steep, Glow;

    // Every few centimetres of floor: where it went (along the way, up) and which way is up there.
    readonly Vector4[] marks = new Vector4[Marks];

    public Vector3 Across => new Vector3(Way.z, 0f, -Way.x);
    public float Of(Vector3 place) => Vector3.Dot(place, Way) - Hinge;
    // A place on the floor of the room as it really is.
    public Vector3 At(float s, float across, float up = 0f) => Way * (Hinge + s) + Across * across + Vector3.up * (Floor + up);

    public void Send()
    {
        Shader.SetGlobalVector(Page, new Vector4(Angle, Bend, Round, Lag));
        Shader.SetGlobalVector(Line, new Vector4(Way.x, Way.z, Hinge, Floor));
        Shader.SetGlobalVector(RoomOf, new Vector4(Middle, Half, Far, TornFar));
        Shader.SetGlobalVector(Tear, new Vector4(TornNear, TornFrom, Steep, Glow));
        for (int i = 0; i < Marks; i++) marks[i] = Floors(Far * i / (Marks - 1));
    }

    public static void Sober()
    {
        Shader.SetGlobalVector(Page, Vector4.zero);
        Shader.SetGlobalVector(Tear, Vector4.zero);
    }

    Vector4 Floors(float s)
    {
        if (s <= 0f || Angle <= 0f) return new Vector4(s, 0f, 0f, 1f);
        float round = Round / Angle, turn = Angle * Mathf.Min(s, Bend) / Bend, past = Mathf.Max(0f, s - Bend), lag = Lag * past, sine = Mathf.Sin(turn), cosine = Mathf.Cos(turn);
        float x = round * sine + cosine * past + sine * lag * past * 0.5f, y = round - round * cosine + sine * past - cosine * lag * past * 0.5f;
        return new Vector4(x, y, -Mathf.Sin(turn - lag), Mathf.Cos(turn - lag));
    }

    // How far a place is turned over, in degrees around Axis.
    public float TurnAt(float s) => s <= 0f || Angle <= 0f ? 0f : (Angle * Mathf.Min(s, Bend) / Bend - Lag * Mathf.Max(0f, s - Bend)) * Mathf.Rad2Deg;
    public Vector3 Axis => Vector3.Cross(Way, Vector3.up);

    public Vector3 Folded(Vector3 place)
    {
        float s = Of(place), up = place.y - Floor;
        if (s <= 0f) return place;
        Vector4 at = Floors(s);
        return place + Way * (at.x + at.z * up - s) + Vector3.up * (at.y + at.w * up - up);
    }

    // Around everything a box can become. For the culling, that knows nothing of shaders.
    public Bounds Folded(Bounds box)
    {
        float half = Mathf.Abs(Way.x) * box.extents.x + Mathf.Abs(Way.z) * box.extents.z, middle = Of(box.center), from = middle - half, to = middle + half;
        float low = box.min.y - Floor, high = box.max.y - Floor;
        Vector2 least = new Vector2(float.MaxValue, float.MaxValue), most = -least;
        if (from < 0f) (least, most) = (new Vector2(from, low), new Vector2(Mathf.Min(to, 0f), high));
        float step = Far / (Marks - 1);
        int first = Mathf.Clamp(Mathf.FloorToInt(from / step), 0, Marks - 1), last = Mathf.Clamp(Mathf.CeilToInt(to / step), 0, Marks - 1);
        for (int i = first; i <= last; i++)
        {
            Vector4 at = marks[i];
            Vector2 a = new Vector2(at.x + at.z * low, at.y + at.w * low), b = new Vector2(at.x + at.z * high, at.y + at.w * high);
            (least, most) = (Vector2.Min(least, Vector2.Min(a, b)), Vector2.Max(most, Vector2.Max(a, b)));
        }
        Vector3 across = Across * Vector3.Dot(box.center, Across), wide = new Vector3(Mathf.Abs(Across.x) * box.size.x, 0f, Mathf.Abs(Across.z) * box.size.z);
        Vector3 centre = Way * (Hinge + (least.x + most.x) / 2f) + across + Vector3.up * (Floor + (least.y + most.y) / 2f);
        return new Bounds(centre, new Vector3(Mathf.Abs(Way.x), 0f, Mathf.Abs(Way.z)) * (most.x - least.x) + wide + Vector3.up * (most.y - least.y) + Vector3.one * 0.1f);
    }
}
