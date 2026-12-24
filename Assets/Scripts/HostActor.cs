using UnityEngine;

// The body of the host on every machine: stands where the story says, and looks at whoever plays here. Without footsteps.
[DefaultExecutionOrder(10)]
public class HostActor : MonoBehaviour
{
    // The neck goes no further than this.
    static float MostTurned = 62f, HeadSpeed = 80f, Tilt = 11f;

    public struct Standing
    {
        public Vector3 At;
        public float Turn;
    }

    public Teller Story;
    public Gait Gait; // on another object, because he is not always there
    public Transform Viewer; // the camera of this machine

    // For a moment he stands here, whatever the story says. See ScareShow.
    [System.NonSerialized] public Standing? Elsewhere;

    readonly Vector3[] hands = { Folded(-1f), Folded(1f) }; // seen from the hips
    readonly Quaternion[] wrists = new Quaternion[2];
    Quaternion head = Quaternion.identity;
    Transform mouth;
    Vector3 posedAt; // lying down his body is not where he is

    static Vector3 Folded(float side) => new Vector3(side * 0.034f, 0.25f, 0.25f);

    // His voice is also heard when he is not there, so it does not hang on a body that is switched off. The castle has its own (CastleVoices).
    void Awake()
    {
        for (int i = 0; i < 2; i++) wrists[i] = Gait.Walker.Arms[i].End.localRotation;
        var voice = Gait.GetComponentInChildren<Voice>(true);
        if (voice == null) return;
        mouth = voice.transform;
        mouth.SetParent(transform, true);
    }

    void Start()
    {
        Tune.Slider("Host/Head/Tilt", () => Tilt, v => Tilt = v, -45f, 45f);
        Tune.Slider("Host/Head/Speed", () => HeadSpeed, v => HeadSpeed = v, 5f, 720f);
        Tune.Slider("Host/Head/Turns at most", () => MostTurned, v => MostTurned = v, 0f, 180f);
    }

    void Update()
    {
        StoryState state = Story.State;
        Transform body = Gait.transform;
        bool wasHere = Gait.gameObject.activeSelf;
        if (Elsewhere is Standing now) (state.IsHostHere, state.HostAt, state.HostTurn) = (true, now.At, now.Turn);
        if (wasHere != state.IsHostHere) Gait.gameObject.SetActive(state.IsHostHere);
        if (!state.IsHostHere) return;
        Gait.RunsBack = state.IsHostRunning;
        Quaternion turn = Quaternion.Euler(0f, state.HostTurn, 0f);
        // Further than a step: he was never in between. Running, a step is longer.
        bool isElsewhere = !wasHere || (state.HostAt - (HostPoses.IsOne(state.Gesture) ? posedAt : body.position)).magnitude > (state.IsHostRunning ? 3f : 1f);
        posedAt = isElsewhere ? state.HostAt : Vector3.Lerp(posedAt, state.HostAt, 1f - Mathf.Exp(-18f * Time.deltaTime));
        float soft = isElsewhere ? 1f : 1f - Mathf.Exp(-18f * Time.deltaTime);
        body.SetPositionAndRotation(Vector3.Lerp(body.position, state.HostAt, soft), Quaternion.Slerp(body.rotation, turn, soft));

        Vector3 from = Gait.Walker.Head.position, to = (state.HasHeard ? state.HeardAt : Viewer.position) - from;
        float across = Mathf.Clamp(Vector3.SignedAngle(body.forward, new Vector3(to.x, 0f, to.z), Vector3.up), -MostTurned, MostTurned);
        Vector3 ahead = Quaternion.AngleAxis(across, Vector3.up) * body.forward * new Vector2(to.x, to.z).magnitude;
        // Also while he walks: he does not look where he goes.
        (Gait.HasLook, Gait.LookAt) = (true, from + ahead + Vector3.up * to.y);
        Quaternion wanted = Quaternion.LookRotation(ahead + Vector3.up * to.y);
        head = isElsewhere ? wanted : Quaternion.RotateTowards(head, wanted, HeadSpeed * Time.deltaTime);
    }

    // After Gait. A living body sways and blinks; his head, hands and eyelids do not.
    void LateUpdate()
    {
        if (!Gait.gameObject.activeSelf) return;
        Walker walker = Gait.Walker;
        for (int i = 0; i < 2; i++) walker.Arms[i].End.localRotation = wrists[i];
        walker.Head.rotation = head * Quaternion.Euler(0f, 0f, Tilt);
        bool isPosed = HostPoses.IsOne(Story.State.Gesture);
        if (isPosed) HostPoses.Show(walker, Story.State.Gesture, posedAt, Story.State.HostTurn, walker.Head.rotation);
        if (mouth != null) mouth.position = walker.Head.position;
        for (int i = 0; i < 2; i++)
        {
            Gait.Face.Lids[i].localRotation = Gait.Face.LidRest[i];
            if (Gait.RunsBack || isPosed) continue;
            hands[i] = Vector3.Lerp(hands[i], Wanted(i), 1f - Mathf.Exp(-7f * Time.deltaTime));
            walker.Hand(i, walker.Body.TransformPoint(hands[i]), 0.5f);
        }
    }

    Vector3 Wanted(int i)
    {
        StoryState state = Story.State;
        Walker walker = Gait.Walker;
        float side = i == 0 ? -1f : 1f;
        switch (state.Gesture)
        {
            case Gesture.Point when i == 1:
                Vector3 shoulder = walker.Arms[1].Upper.position;
                return walker.Body.InverseTransformPoint(shoulder + (state.PointsAt - shoulder).normalized * 0.56f);
            case Gesture.Tie:
                // Around each other, quick and practised.
                float at = Time.time * 7f + i * Mathf.PI;
                return new Vector3(side * 0.05f + Mathf.Sin(at) * 0.05f, 0.1f + Mathf.Cos(at) * 0.035f, 0.33f);
            default:
                return Folded(side);
        }
    }
}
