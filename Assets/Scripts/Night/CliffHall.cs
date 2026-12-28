using UnityEngine;

// The cliff: a corridor along +z with a side way to +x, whose floor falls away on all sides while you walk straight on. See Cliff.hlsl.
public class CliffHall : StrangeHall
{
    // The side way leaves the right wall at SideZ, SideHalf to both sides, and ends at SideEnd.
    public const float Long = 26f, SideZ = 13f, SideHalf = 1.5f, SideEnd = 14.1f;
    const float Flat = 1.1f, Sharp = 1f / 4.2f, Calm = 0.35f, Doors = 1f, Settles = 3.5f, Steepest = 1.62f;
    // Where somebody hangs: first only hands that let go at once, then one that stays and looks.
    public const float First = 11f, Second = 18.5f;
    const float LetsGo = 4.5f, Startles = 2.3f, Falls = 7f;

    static readonly int EyeId = Shader.PropertyToID("_CliffEye"), SharpId = Shader.PropertyToID("_CliffSharp");

    // The tips of the fingers are its origin, it looks along +z, at whoever comes.
    public Transform Hanging;

    static CliffHall shown;
    float fallen, way;
    bool hasCome, hasLetGo, isSecond;

    protected override void Straighten()
    {
        if (shown != this) return;
        shown = null;
        Shader.SetGlobalFloat(SharpId, 0f);
    }

    void LateUpdate()
    {
        if (IsShown) Haunt();
        else
        {
            (hasCome, isSecond) = (false, false);
            Hanging.gameObject.SetActive(false);
        }
    }

    // To the nearest door, below 0 outside.
    float Inside(Vector3 eye)
    {
        Vector3 at = transform.InverseTransformPoint(eye);
        return at.x < -ScrewHall.Half ? -1f : Mathf.Min(Mathf.Min(at.z, Long - at.z), SideEnd - at.x);
    }

    protected override bool Has(Vector3 eye) => SharpAt(eye) > 0f;

    // At the doors it lies flat, so that the next room does.
    float SharpAt(Vector3 eye) => Sharp * Mathf.SmoothStep(0f, 1f, (Inside(eye) - Doors) / Settles) * (Settings.CalmCamera.IsOn ? Calm : 1f);

    public override void Show(Vector3 eye)
    {
        shown = this;
        Vector3 at = transform.InverseTransformPoint(eye), floor = transform.TransformPoint(at.x, 0f, at.z);
        Shader.SetGlobalVector(EyeId, new Vector4(floor.x, floor.y, floor.z, Flat));
        Shader.SetGlobalFloat(SharpId, SharpAt(eye));
    }

    public static bool Stands => shown != null;

    // Whether the floor falls away for this eye.
    public static bool IsBent(Vector3 eye) => shown != null && shown.Has(eye);

    // As Cliff in Cliff.hlsl.
    public static Vector3 Bent(Vector3 place, Vector3 eye)
    {
        if (!IsBent(eye)) return place;
        float sharp = shown.SharpAt(eye), floor = shown.transform.position.y;
        var way = new Vector3(place.x - eye.x, 0f, place.z - eye.z);
        float far = Mathf.Max(way.magnitude, 0.0001f), past = Mathf.Max(far - Flat, 0f), angle = Mathf.Min(past * sharp, Steepest), rest = past - angle / sharp, high = place.y - floor;
        float along = Mathf.Min(far, Flat) + Mathf.Sin(angle) / sharp + high * Mathf.Sin(angle) + rest * Mathf.Cos(angle), up = (Mathf.Cos(angle) - 1f) / sharp + high * Mathf.Cos(angle) - rest * Mathf.Sin(angle);
        return new Vector3(eye.x, floor + up, eye.z) + way / far * along;
    }

    // Behind the edge of the floor.
    public static bool Hides(Vector3 place, Vector3 eye)
    {
        if (!IsBent(eye)) return false;
        float Rises(Vector3 at) => (at.y - eye.y) / Mathf.Max(new Vector2(at.x - eye.x, at.z - eye.z).magnitude, 0.0001f);
        float his = Rises(Bent(place, eye));
        var under = new Vector3(place.x, shown.transform.position.y, place.z);
        for (float t = 0.05f; t < 1f; t += 0.05f) if (Rises(Bent(Vector3.Lerp(new Vector3(eye.x, under.y, eye.z), under, t), eye)) > his) return true;
        return false;
    }

    // Way: 1 for whoever walks along +z, -1 for whoever comes from the other end.
    public void Hang(float at, float way)
    {
        this.way = way;
        Hanging.localPosition = Place(at);
        Hanging.localRotation = Quaternion.Euler(0f, way > 0f ? 180f : 0f, 0f);
        Hanging.gameObject.SetActive(true);
        (fallen, hasLetGo) = (0f, false);
    }

    Vector3 Place(float at) => new Vector3(0.1f, 0.015f, way > 0f ? at : Long - at);

    void Haunt()
    {
        Vector3 eye = transform.InverseTransformPoint(View.position);
        // As long as the floor lies flat one would see it lying there.
        if (!hasCome && SharpAt(View.position) > 0.9f * Sharp * (Settings.CalmCamera.IsOn ? Calm : 1f))
        {
            hasCome = true;
            Hang(First, eye.z < SideZ ? 1f : -1f);
        }
        if (!Hanging.gameObject.activeSelf) return;
        float place = isSecond ? Second : First, along = way > 0f ? eye.z : Long - eye.z;
        hasLetGo |= place - along < (isSecond ? Startles : LetsGo);
        if (!hasLetGo) return;
        fallen += Time.deltaTime;
        // It slides away over the edge, faster and faster.
        float gone = 0.5f * Falls * fallen * fallen + 0.6f * fallen;
        Hanging.localPosition = Place(place + gone);
        if (gone < 4.5f) return;
        if (isSecond) Hanging.gameObject.SetActive(false);
        else
        {
            isSecond = true;
            Hang(Second, way);
        }
    }
}
