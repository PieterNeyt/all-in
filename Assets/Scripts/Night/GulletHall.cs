using UnityEngine;
using UnityEngine.Rendering;

// A corridor of stone that is a throat for whoever stands in it. The bending and the flesh are those of ThroatAct; here it never ends, and the floor softly helps you on.
public class GulletHall : StrangeHall
{
    const float Gulps = 6.5f, GulpLasts = 2.2f, Beats = 1.15f, Beyond = 1.5f, StoneLeft = 0.8f, HisHeight = 3f, Tight = 0.22f, Calm = 0.45f;
    // Metres a second it carries you on, and how much more while it swallows.
    const float Carries = 0.35f, Swallows = 0.8f;
    const int Strands = 26;

    static readonly int AxisId = Shader.PropertyToID("_ThroatAxis"), RoomId = Shader.PropertyToID("_ThroatRoom"), SizeId = Shader.PropertyToID("_ThroatSize"), EyeId = Shader.PropertyToID("_ThroatEye"), MouthId = Shader.PropertyToID("_ThroatMouth"), TimeId = Shader.PropertyToID("_ThroatTime"), BareId = Shader.PropertyToID("_ThroatBare"), ArmId = Shader.PropertyToID("_ThroatArm");
    static GulletHall shown;

    public ThroatThings Things;
    // Half the inside: across, up and along.
    public Vector3 Half;
    // The second throat, as _ThroatArm in TripWorld.hlsl.
    public Vector4 Arm;

    readonly Vector4[] bare = new Vector4[5];
    readonly Matrix4x4[] slime = new Matrix4x4[Strands];
    MeshRenderer skin;
    float beaten, gulped, way, dripped;

    float Soft => Settings.CalmCamera.IsOn ? Calm : 1f;
    Vector3 Middle => transform.TransformPoint(0f, Half.y, 0f);

    void Awake() => skin = GetComponentInChildren<MeshRenderer>();

    protected override bool Has(Vector3 eye) => false;

    protected override void Straighten()
    {
        if (shown != this) return;
        shown = null;
        Shader.SetGlobalVector(AxisId, Vector4.zero);
        Shader.SetGlobalVector(TimeId, Vector4.zero);
    }

    // From 0 to 1 while it swallows, below 0 in between.
    static float Gulp => Mathf.Repeat(Time.time, Gulps) < GulpLasts ? Mathf.Repeat(Time.time, Gulps) / GulpLasts : -1f;

    public override void Show(Vector3 eye)
    {
        // A trip has a throat of its own.
        if (Tripping.Now != null && Tripping.Now.IsOn)
        {
            Straighten();
            return;
        }
        shown = this;
        Vector3 axis = transform.forward, middle = Middle;
        float gulp = Gulp, ahead = way < 0f ? -1f : 1f, wave = gulp < 0f ? -99f : ahead * Mathf.Lerp(-Half.z - 2f, Half.z + 2f, gulp), beat = Mathf.Exp(-9f * Mathf.Repeat(Time.time, Beats));
        Shader.SetGlobalVector(AxisId, new Vector4(axis.x, axis.y, axis.z, 1f));
        Shader.SetGlobalVector(RoomId, new Vector4(middle.x, middle.y, middle.z, Half.y));
        Shader.SetGlobalVector(SizeId, new Vector4(Half.x, 0.7f * Soft, (0.2f + 0.04f * beat) * Soft, Settings.CalmCamera.IsOn ? 0f : Tight));
        Shader.SetGlobalVector(EyeId, new Vector4(eye.x, eye.y, eye.z, wave));
        Shader.SetGlobalVector(MouthId, new Vector4(middle.x, middle.y, middle.z, Half.z - StoneLeft));
        Shader.SetGlobalVector(ArmId, Arm);
        Shader.SetGlobalVector(TimeId, new Vector4(Time.time, beat, 0f, 1f));
    }

    void LateUpdate()
    {
        if (!IsShown || Tripping.Now != null && Tripping.Now.IsOn) return;
        Bare();
        Drip();
        Vector3 me = transform.InverseTransformPoint(Crew.Now.Mine.transform.position);
        bool isIn = Mathf.Abs(me.x) < Half.x && Mathf.Abs(me.z) < Half.z && me.y > -1f && me.y < 2f * Half.y;
        if (!isIn)
        {
            way = 0f;
            return;
        }
        // Further in the way you came.
        if (way == 0f) way = me.z < 0f ? 1f : -1f;
        Beat();
        if (Crew.Now.Mine.Walks && Mathf.Abs(me.z) < Half.z - Beyond) Crew.Now.Mine.StepAside(transform.forward * (way * Soft * (Carries + Swallows * Mathf.Max(0f, Mathf.Sin(Mathf.PI * Mathf.Max(0f, Gulp)))) * Time.deltaTime));
    }

    void Beat()
    {
        if (Time.time - beaten > Beats)
        {
            beaten = Time.time - Mathf.Repeat(Time.time, Beats);
            Mixer.Here.Play("Heartbeat", Middle, 0.5f);
        }
        if (Gulp < 0f || Time.time - gulped < GulpLasts) return;
        gulped = Time.time;
        Mixer.Here.Play("Mouth swallows", transform.TransformPoint(0f, 1f, way * Half.z * 0.5f), 0.6f);
    }

    // Everybody who walks here stays who he is.
    void Bare()
    {
        for (int i = 0; i < Crew.Most; i++)
        {
            Vector3 feet = Crew.Now.Bodies[i].transform.position;
            bare[i] = Crew.Now.IsPlaying(i) ? new Vector4(feet.x, feet.y, feet.z, 2f) : Vector4.zero;
        }
        RoomSpot him = Hunter.Now.State.At;
        bool isHere = Hunter.Now.State.Mood != HunterMood.Away && House.Now.Rooms[him.Room] == Room;
        Vector3 his = House.Now.World(him);
        bare[Crew.Most] = isHere ? new Vector4(his.x, his.y, his.z, HisHeight) : Vector4.zero;
        Shader.SetGlobalVectorArray(BareId, bare);
    }

    static float Part(int i, int which) => Mathf.Repeat(Mathf.Sin(i * 12.9898f + which * 78.233f) * 43758.547f, 1f);

    // Threads from above that get longer, let go and begin again. They keep away from the eye.
    void Drip()
    {
        Vector3 eye = View.position;
        for (int i = 0; i < Strands; i++)
        {
            float along = (Part(i, 1) * 2f - 1f) * (Half.z - 2f), across = (Part(i, 2) * 2f - 1f) * 0.75f, pace = 9f + 6f * Part(i, 3), grown = Mathf.Repeat(Time.time / pace + Part(i, 4), 1f);
            Vector3 top = transform.TransformPoint(across * Half.x, 2f * Half.y - 0.55f - 0.5f * Mathf.Abs(across), along);
            float thick = Mathf.InverseLerp(0f, 0.1f, grown) * Mathf.InverseLerp(1f, 0.93f, grown) * Mathf.InverseLerp(0.7f, 1.8f, new Vector2(top.x - eye.x, top.z - eye.z).magnitude);
            slime[i] = Matrix4x4.TRS(top, Quaternion.AngleAxis(2f * Mathf.Sin(Time.time + 6f * Part(i, 5)), transform.right), new Vector3(thick, thick * Mathf.Lerp(0.2f, 1f + 0.7f * Part(i, 6), grown), thick));
        }
        var how = new RenderParams(Things.Clay) { worldBounds = new Bounds(Middle, 2f * Vector3.one * Half.z), shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, rendererShaderUserValue = skin.GetShaderUserValue() };
        Graphics.RenderMeshInstanced(how, Things.Slime, 0, slime);
        if (Time.time < dripped) return;
        dripped = Time.time + 2f + 3f * Part(Mathf.FloorToInt(Time.time), 7);
        Mixer.Here.Play("Glutton drips", transform.TransformPoint(0f, 0f, (Part(Mathf.FloorToInt(Time.time), 8) * 2f - 1f) * (Half.z - 2f)), 0.35f);
    }
}
