using System;
using UnityEngine;

// Something that stands loose in the throne room, on its solid: one click and it goes over, away from whoever pushes. The behind does not get over what lies there. BehindRun knows which ones fell.
public class ThronePillar : MonoBehaviour, IUsable
{
    public const float FallTime = 0.55f;
    // As low as a step: people walk over it.
    const float LiesHigh = 0.26f;

    public int Number;
    public Transform Model;
    public BoxCollider Solid;
    // In metres: how long it is when it lies, half how wide, and from its middle to the edge it goes over.
    public float Long, Wide, Edge;
    // Two posts and a cord: that only falls to the front or the back.
    public bool IsCord;
    public string Falls;

    // In the room.
    [NonSerialized] public Vector3 At;
    float turn, over;
    Vector3 middle, size;
    bool isShown, isSolid = true;

    public string Prompt => BehindRun.Now.HasFallen(Number) ? "" : IsCord ? "Push the cords over" : "Push it over";
    public void Use(Player player) => BehindRun.Now.Push(Number);

    void Awake() => (At, turn, middle, size) = (Model.localPosition, Model.localEulerAngles.y, Solid.center, Solid.size);

    public static Vector3 Way(float turn) => Quaternion.Euler(0f, turn, 0f) * Vector3.forward;

    // The way it falls when somebody stands there.
    public float Away(Vector3 from)
    {
        Vector3 way = At - from;
        if (!IsCord) return Mathf.Repeat(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, 360f);
        return Mathf.Repeat(Vector3.Dot(way, Way(turn)) >= 0f ? turn : turn + 180f, 360f);
    }

    public BehindBlock Block(float fell) => new BehindBlock { Middle = At + Way(fell) * (Edge + Long / 2f), Along = Way(fell), Long = Long / 2f, Wide = Wide };

    // Fell: the way in degrees, or -1.
    public void Show(int fell, bool isSeen, float delta)
    {
        float wanted = fell < 0 ? 0f : 1f;
        if (over != wanted || !isShown)
        {
            bool isMoving = isSeen && isShown && wanted == 1f;
            over = isMoving ? Mathf.MoveTowards(over, 1f, delta / FallTime) : wanted;
            Vector3 way = Way(Mathf.Max(0, fell)), foot = At + way * Edge;
            // Slowly at first, like everything that falls over.
            Quaternion lean = Quaternion.AngleAxis(90f * over * over * over, Vector3.Cross(Vector3.up, way)), stands = Quaternion.Euler(0f, turn, 0f);
            Model.SetLocalPositionAndRotation(foot + lean * (At - foot), lean * stands);
            if (isMoving && over == 1f) Mixer.Here.Play(Falls, Model.position + Model.up * (Long / 2f), 1f);
            isSolid = over == 0f;
            if (isSolid)
            {
                transform.SetLocalPositionAndRotation(At, stands);
                (Solid.center, Solid.size) = (middle, size);
            }
        }
        isShown = true;
        // Not solid while it falls, nor as long as whoever plays here stands where it lies.
        if (over == 1f && !isSolid && !IsInTheWay(fell))
        {
            isSolid = true;
            BehindBlock lies = Block(fell);
            transform.SetLocalPositionAndRotation(lies.Middle, Quaternion.Euler(0f, fell, 0f));
            (Solid.center, Solid.size) = (Vector3.up * (LiesHigh / 2f), new Vector3(lies.Wide * 2f, LiesHigh, lies.Long * 2f));
        }
        if (Solid.enabled != isSolid) Solid.enabled = isSolid;
    }

    bool IsInTheWay(int fell)
    {
        RoomSpot me = Crew.Now.At(Crew.Now.Me);
        return me.Room == BehindRun.Now.Seat.Room && Block(fell).Covers(me.At, 0.3f);
    }
}
