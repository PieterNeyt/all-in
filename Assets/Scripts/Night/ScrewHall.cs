using UnityEngine;

// The corkscrew: a corridor along +z that turns once around itself while you walk straight on, and after that lies straight, with a side way to +x. See Screw.hlsl.
public class ScrewHall : StrangeHall
{
    // In the corridor itself: from where to where it turns, and the height of its axis. The walls stand at Half, and the ceiling is Top high.
    public const float From = 1.5f, To = 17.5f, AxisHigh = 1.95f, Half = 1.6f, Top = 4f, Middle = (From + To) / 2f;
    // Outside this nothing turns: another room can stand against the wall. The height as in Screw.hlsl.
    const float Wall = 0.3f, High = 2.6f;
    const float LeansOver = 0.7f, Under = 1.3f, LooksUp = 35f, TurnsIn = 0.18f, Behind = 2.5f;
    // Metres you walk between two steps of whoever goes along above you.
    const float StepAbove = 1.5f, StepLoud = 0.4f, StepPitch = 0.8f;

    static readonly int FromId = Shader.PropertyToID("_ScrewFrom"), WayId = Shader.PropertyToID("_ScrewWay"), SideId = Shader.PropertyToID("_ScrewSide"), EyeId = Shader.PropertyToID("_ScrewEye"), AllId = Shader.PropertyToID("_ScrewAll"), CalmId = Shader.PropertyToID("_ScrewCalm");
    static ScrewHall shown;

    // Her feet are her origin, she looks along +z.
    public Transform Guest;

    float turned, stepped;
    bool hasBeenUnder;

    protected override void Straighten()
    {
        if (shown != this) return;
        shown = null;
        Shader.SetGlobalVector(WayId, Vector4.zero);
    }

    void LateUpdate()
    {
        if (!IsShown)
        {
            (turned, stepped, hasBeenUnder) = (0f, 0f, false);
            Guest.gameObject.SetActive(true);
            return;
        }
        Hang(View.position);
        Haunt();
    }

    static float Whole => Settings.CalmCamera.IsOn ? LeansOver : 2f * Mathf.PI;

    static float TurnAt(float along)
    {
        float t = Mathf.InverseLerp(From, To, along), leans = Mathf.Sin(t * Mathf.PI);
        return Whole * (Settings.CalmCamera.IsOn ? leans * leans : Mathf.SmoothStep(0f, 1f, t));
    }

    // Where the side way leaves the right wall, and where it ends.
    public const float SideZ = 20f, SideEnd = 3.1f;

    static bool IsInside(Vector3 at) => Mathf.Abs(at.x) < Half + Wall && Mathf.Abs(at.y - AxisHigh) < High && at.z > From && at.z < To;

    protected override bool Has(Vector3 eye) => IsInside(transform.InverseTransformPoint(eye));

    float Along(Vector3 eye) => transform.InverseTransformPoint(eye).z;

    public override void Show(Vector3 eye)
    {
        shown = this;
        Vector3 from = transform.TransformPoint(0f, AxisHigh, From), way = transform.forward, side = transform.right;
        Shader.SetGlobalVector(FromId, new Vector4(from.x, from.y, from.z, To - From));
        Shader.SetGlobalVector(WayId, new Vector4(way.x, way.y, way.z, Whole));
        Shader.SetGlobalVector(SideId, new Vector4(side.x, side.y, side.z, Half + Wall));
        Shader.SetGlobalFloat(EyeId, TurnAt(Along(eye)));
        Shader.SetGlobalFloat(AllId, Has(eye) ? 1f : 0f);
        Shader.SetGlobalFloat(CalmId, Settings.CalmCamera.IsOn ? 1f : 0f);
    }

    public static bool Stands => shown != null;

    // As Screw in Screw.hlsl.
    public static Vector3 Turned(Vector3 place, Vector3 eye)
    {
        if (shown == null) return place;
        Vector3 at = shown.transform.InverseTransformPoint(place);
        if (!IsInside(at) && !(shown.Has(eye) && (at.z <= From || at.z >= To))) return place;
        return Around(at, TurnAt(at.z) - TurnAt(shown.Along(eye)));
    }

    // From where this eye looks through a door at one of the ends, had the corridor been straight: the planes of House are.
    public static Vector3 EyeFor(Vector3 eye, Vector3 door) => shown == null || !shown.Has(eye) ? eye : Around(shown.transform.InverseTransformPoint(eye), TurnAt(shown.Along(eye)) - TurnAt(shown.Along(door)));

    static Vector3 Around(Vector3 at, float turn)
    {
        var axis = new Vector3(0f, AxisHigh, at.z);
        return shown.transform.TransformPoint(axis + Quaternion.AngleAxis(turn * Mathf.Rad2Deg, Vector3.forward) * (at - axis));
    }

    // Whatever turns, she hangs straight above whoever looks.
    public void Hang(Vector3 eye)
    {
        Quaternion around = Quaternion.AngleAxis(180f - (TurnAt(Middle) - TurnAt(Along(eye))) * Mathf.Rad2Deg, Vector3.forward);
        Vector3 down = around * Vector3.down;
        Guest.localPosition = new Vector3(0f, AxisHigh, Middle) + down * ToWall(down);
        // Upside down her left is right: this way she still looks away from whoever comes.
        Guest.localRotation = around * Quaternion.Euler(0f, 180f * turned, 0f);
    }

    // From the axis to the wall of the straight corridor.
    static float ToWall(Vector3 way)
    {
        float up = way.y > 0f ? Top - AxisHigh : AxisHigh;
        return Mathf.Min(Half / Mathf.Max(0.001f, Mathf.Abs(way.x)), up / Mathf.Max(0.001f, Mathf.Abs(way.y)));
    }

    void Haunt()
    {
        Vector3 eye = View.position;
        float along = Along(eye);
        // Until you are past her somebody goes along with you over the ceiling.
        if (Has(eye) && Guest.gameObject.activeSelf && Mathf.Abs(along - stepped) > StepAbove)
        {
            stepped = along;
            Mixer.Here.Step(transform.TransformPoint(0f, Top, along), StepLoud, Tread.Step, StepPitch);
        }
        if (!Guest.gameObject.activeSelf) return;
        float past = along - Middle, up = -Mathf.DeltaAngle(0f, View.eulerAngles.x);
        if (turned > 0f || Mathf.Abs(past) < Under && up > LooksUp) turned = Mathf.MoveTowards(turned, 1f, Time.deltaTime / TurnsIn);
        // Gone, as soon as nobody can see it happen. Whoever comes from the other end finds her as well.
        if (Mathf.Abs(past) > Behind && hasBeenUnder && Vector3.Dot(View.forward, transform.forward) * Mathf.Sign(past) > 0.3f) Guest.gameObject.SetActive(false);
        hasBeenUnder |= Mathf.Abs(past) < Under;
    }
}
