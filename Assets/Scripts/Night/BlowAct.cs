using UnityEngine;

// One way to kill somebody. Everything follows from the seconds since it began, so it is the same on every computer and for whoever comes in halfway.
public abstract class BlowAct
{
    // The first ones are chosen by chance. Dark is for one o'clock, Hook for whoever hangs upside down.
    public const int Chosen = 5, Dark = 5, Hook = 6;

    public static BlowAct Of(int how) => how switch
    {
        0 => new BlowFist(),
        1 => new BlowThroat(),
        2 => new BlowFloor(),
        3 => new BlowBite(),
        4 => new BlowThrow(),
        Dark => new BlowDark(),
        Hook => new BlowHook(),
        _ => throw new System.ArgumentOutOfRangeException(nameof(how)),
    };

    public BlowStage Stage;
    public BlowBody Him;
    public BlowDemon Demon;
    // What a blow makes for itself hangs here, and goes with it.
    public Transform On;
    // Where the demon comes from, in places of the stage.
    public Vector3 Starts;
    // How far the front of whoever dies comes out: the wider he is, the further away the demon stays.
    public float Belly;
    protected float Aside => Mathf.Max(0f, Belly - 0.15f);
    // He was not here: he comes up out of the floor.
    public bool IsFromBelow;
    // Without the jump scares he stays out of your face.
    public bool IsFewer;

    public abstract float Length { get; }
    // When it is done, and when the body comes down on the floor.
    public abstract float Hits { get; }
    public abstract float Falls { get; }
    // The demon, on the stage. And from where it is filmed there: only to choose a stage with room for it.
    public abstract Vector3 Stands { get; }
    public abstract Vector3[] Films { get; }
    // The floor that both of them pass over, arms and legs too, less what LastBlow keeps free around it; and how high it gets.
    public abstract (float left, float right, float back, float ahead) Floor { get; }
    public virtual float High => 2.4f;
    // Where his hips come to lie, out of the way of the feet of the demon, and the way to his head.
    public abstract Vector3 Lies { get; }
    public abstract Vector3 LiesTo { get; }
    public abstract (float at, string name, float loud)[] Sounds { get; }

    public abstract void Pose(float t);
    public abstract BlowShot Film(float t);

    // He is dead from here on, from 0 to 1.
    public abstract float Dead(float t);
    // The time for blood in the air.
    public virtual float Flies(float t) => t - Hits;
    public virtual Vector3 Sprays => Stage.Way(0f, 0.4f, 1.6f);
    public virtual float Shut(float t) => Go(Length - 0.8f, Length - 0.15f, t);
    public virtual float Lamp(float t) => Mathf.Lerp(1.5f, 0.45f, Dead(t)) * Go(0f, 0.3f, t);
    public virtual float Wounds(float t) => Go(Hits, Hits + 0.25f, t);

    protected static float Go(float from, float to, float t) => Mathf.SmoothStep(0f, 1f, (t - from) / (to - from));
    // Fast at the end, like something that falls or strikes.
    protected static float Drop(float from, float to, float t) => Mathf.Pow(Mathf.Clamp01((t - from) / (to - from)), 2f);
    protected static float Shiver(float t, float seed) => Mathf.Sin(t * 47f + seed) * Mathf.Sin(t * 31f + seed * 2.3f);
    // Swings out after a blow.
    protected static float Rings(float since, float quick, float dies) => since < 0f ? 0f : Mathf.Exp(-since * dies) * Mathf.Sin(since * quick);

    // His feet on the way to where he stands. Around whoever stands in the middle, never through him.
    protected Vector3 Comes(float t, float takes)
    {
        if (IsFromBelow) return Stage.At(Stands + Vector3.down * (2.5f * (1f - Go(0f, takes, t))));
        float s = Go(0f, takes, t), from = Mathf.Atan2(Starts.x, Starts.z) * Mathf.Rad2Deg, to = Mathf.Atan2(Stands.x, Stands.z) * Mathf.Rad2Deg;
        float turn = Mathf.LerpAngle(from, to, s), far = Mathf.Lerp(new Vector2(Starts.x, Starts.z).magnitude, new Vector2(Stands.x, Stands.z).magnitude, s);
        return Stage.At(Quaternion.Euler(0f, turn, 0f) * new Vector3(0f, Mathf.Lerp(Starts.y, Stands.y, s), Mathf.Max(0.6f, far)));
    }

    protected Quaternion FacesHim(Vector3 floor) => Quaternion.LookRotation(Vector3.ProjectOnPlane(Stage.Origin - floor, Vector3.up));

    // Straight at him and not turned to him: with one shoulder before him their heads stay beside each other.
    protected Quaternion Straight => Stands.z < 0f ? Stage.Turn : Stage.Turn * Quaternion.Euler(0f, 180f, 0f);

    // How deep he sinks so that his shoulders come this high while he leans forward.
    protected static float SinksTo(float shoulders) => Mathf.Clamp(1.72f - shoulders, 0f, 0.62f);

    protected static BlowShot Own(int cut, Vector3 at, float tilt = 0f) => new BlowShot { Cut = cut, IsOwn = true, At = at, Tilt = tilt };
    protected static BlowShot From(int cut, Vector3 eye, Vector3 at, float view, float tilt = 0f) => new BlowShot { Cut = cut, Eye = eye, At = at, View = view, Tilt = tilt };
}
