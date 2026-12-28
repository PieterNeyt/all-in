using UnityEngine;

// Whoever plays here goes to free a friend: a step to the place before him, hands under his shoulders or on the knot, and away again when he lets go or has let him down. After the bodies have moved, before the poses.
[DefaultExecutionOrder(30)]
public class Freer : MonoBehaviour
{
    const float Turns = 200f, Least = 0.12f, AsksAgain = 0.5f;

    public TiedPoses Poses;
    public Knots Knots;

    // Who hangs there, or -1.
    public int Friend { get; private set; } = -1;
    // His hands are on him.
    public bool IsThere { get; private set; }

    Vector3 from, place;
    float far, gone, untilAsk;
    bool isGoing;

    static Player Mine => Crew.Now.Mine;
    // Of the friend: a room can be put elsewhere while he goes.
    Transform Room => House.Now.Rooms[NightTied.Now.HookOf(Friend).Room].transform;

    public bool Begin(int body)
    {
        if (Friend >= 0 || Knots.IsTaken(body)) return false;
        Friend = body;
        (from, place) = (Room.InverseTransformPoint(Mine.transform.position), Room.InverseTransformPoint(Poses.Place(Crew.Now.Me, body)));
        far = Mathf.Max(Least, Vector3.Distance(from, place));
        (gone, isGoing, IsThere) = (0f, true, false);
        Mine.Seated = Mine.EyeHeight;
        Mixer.Here.Play("Cloth slides", Mine.transform.position, 0.4f);
        return true;
    }

    public void End()
    {
        if (IsThere) Knots.Leave(Friend);
        (isGoing, IsThere) = (false, false);
    }

    void LateUpdate()
    {
        if (Friend < 0) return;
        if (isGoing && !NightTied.IsHung(Friend)) (isGoing, IsThere) = (false, false);
        if (isGoing && (!Mine.HasControl || !Night.Now.IsLoose(Crew.Now.Me) || Hunter.Now.HoldsMe)) End();
        if (isGoing)
        {
            if (!IsThere) Go();
            // Another friend was first and is gone now, or the host lost him for a moment.
            else if (Knots.State.Helper[Friend] < 0 && (untilAsk -= Time.deltaTime) <= 0f) Reach();
            if (!Poses.IsAtIt(Crew.Now.Me)) Look();
        }
        // On his own feet again only when he stands.
        else if (!Poses.IsBusy(Crew.Now.Me))
        {
            Friend = -1;
            if (Night.Now.IsLoose(Crew.Now.Me) && !LastBlow.Now.Has(Crew.Now.Me)) Mine.Seated = 0f;
        }
    }

    void Go()
    {
        gone = Mathf.Min(1f, gone + Time.deltaTime * Freeing.Pace / far);
        Mine.Place(Room.TransformPoint(Vector3.Lerp(from, place, Mathf.SmoothStep(0f, 1f, gone))), Mine.transform.eulerAngles.y, Mine.State.Up);
        if (gone < 1f) return;
        IsThere = true;
        Reach();
    }

    void Reach()
    {
        untilAsk = AsksAgain;
        Knots.Help(Friend);
    }

    // The eyes go to where his hands will be by themselves, as long as he comes there.
    void Look()
    {
        Vector3 to = Quaternion.LookRotation(Poses.HoldOf(Friend) - Mine.Eye.position).eulerAngles;
        float step = Turns * Time.deltaTime;
        Mine.Place(Mine.transform.position, Mathf.MoveTowardsAngle(Mine.transform.eulerAngles.y, to.y, step), Mathf.MoveTowards(Mine.State.Up, -Mathf.DeltaAngle(0f, to.x), step));
    }
}
