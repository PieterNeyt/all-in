using UnityEngine;

// Somebody sits at the table of the upside room. It never moves while you look: whenever you look again it sits another way, and in the end the chair is empty and UpsideSteps walks. Everybody sees his own.
public class UpsideGuest : MonoBehaviour
{
    const float First = 2.5f, Glance = 0.7f, Away = 0.8f, Loud = 0.7f;

    public Room Room;
    public GameObject[] Poses;
    public Transform Chair;
    // Pushed back by whoever got up. In the room.
    public Vector3 LeftAt;
    public float LeftTurn;
    public UpsideSteps Steps;

    readonly Plane[] view = new Plane[6];
    Vector3 chairAt;
    Quaternion chairTurn;
    int pose;
    float seen, unseen;

    void Awake()
    {
        (chairAt, chairTurn) = (Chair.localPosition, Chair.localRotation);
        Sit();
    }

    void Sit()
    {
        Chair.SetLocalPositionAndRotation(chairAt, chairTurn);
        Steps.Walk(false);
        Take(0);
    }

    void Take(int next)
    {
        (pose, seen, unseen) = (next, 0f, 0f);
        for (int i = 0; i < Poses.Length; i++) Poses[i].SetActive(i == pose);
    }

    void Update()
    {
        if (!Room.IsShown)
        {
            if (pose > 0) Sit();
            return;
        }
        if (pose == Poses.Length) return;
        GeometryUtility.CalculateFrustumPlanes(Crew.Now.View, view);
        // Larger than it is, so that nothing changes in the corner of an eye.
        if (GeometryUtility.TestPlanesAABB(view, new Bounds(Chair.position - Vector3.up, Vector3.one * 2.6f)))
        {
            seen += Time.deltaTime;
            unseen = 0f;
            return;
        }
        unseen += Time.deltaTime;
        if (seen < (pose == 0 ? First : Glance) || unseen < Away) return;
        Take(pose + 1);
        if (pose < Poses.Length) return;
        Chair.SetLocalPositionAndRotation(LeftAt, Quaternion.Euler(0f, LeftTurn, 180f));
        Mixer.Here.Play("Chair scrapes", Chair.position, Loud);
        Steps.Walk(true);
    }
}
