using UnityEngine;

// The hands of the host: one gesture for every moment, instead of waving forever.
public class Manners : MonoBehaviour
{
    enum Gesture { Wave, Welcome, Folded, ThisWay }

    public Transform Hips;
    public Walker.Limb[] Arms; // left, right

    static readonly (float at, Gesture what)[] Order =
    {
        (0f, Gesture.Wave), (Plan.HostSpeaks + 0.25f, Gesture.Welcome), (Plan.HostSpeaks + 2.4f, Gesture.Folded), (Plan.Stairs - 0.6f, Gesture.ThisWay), (Plan.HostEnters - 0.3f, Gesture.Folded), (Plan.HostWaves, Gesture.Wave),
    };

    struct Hand
    {
        public Vector3 Place, Fingers, Palm, Elbow;
    }

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // Measured from the hips.
    static Hand Of(Gesture what, float side, float at)
    {
        bool isRight = side > 0f;
        float sway = Mathf.Sin(at * 6.2f);
        switch (what)
        {
            case Gesture.Wave when isRight:
                return new Hand { Place = V(0.37f + sway * 0.05f, 0.83f, 0.24f), Fingers = V(0.08f + sway * 0.34f, 1f, 0f), Palm = V(0f, 0f, 1f), Elbow = V(0.7f, -1f, -0.1f) };
            case Gesture.Welcome:
                float wide = Mathf.Sin(at * 1.7f) * 0.02f;
                return new Hand { Place = V(side * (0.5f + wide), 0.42f + wide, 0.3f), Fingers = V(side * 0.8f, 0.25f, 0.6f), Palm = V(0f, 0.9f, 0.45f), Elbow = V(side * 0.4f, -1f, -0.3f) };
            case Gesture.ThisWay when isRight:
                return new Hand { Place = V(0.56f, 0.4f, 0.16f), Fingers = V(1f, 0.05f, 0.1f), Palm = V(0f, 1f, 0.35f), Elbow = V(0.2f, -1f, -0.3f) };
            case Gesture.Folded:
                return new Hand { Place = V(side * 0.034f, 0.25f, 0.25f), Fingers = V(-side * 0.03f, 0.85f, 0.4f), Palm = V(-side, 0f, 0f), Elbow = V(side, -0.7f, -0.2f) };
            default:
                return new Hand { Place = V(side * 0.05f, 0.17f, 0.2f), Fingers = V(-side, 0.05f, 0.1f), Palm = V(0f, 0f, -1f), Elbow = V(side, -0.4f, -0.3f) };
        }
    }

    public void Show(float at)
    {
        int now = System.Array.FindLastIndex(Order, o => o.at <= at);
        float blend = now == 0 ? 1f : Mathf.SmoothStep(0f, 1f, (at - Order[now].at) / 0.55f);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            Hand to = Of(Order[now].what, side, at), from = now == 0 ? to : Of(Order[now - 1].what, side, at);
            Vector3 place = Vector3.Lerp(from.Place, to.Place, blend) + Vector3.forward * Mathf.Sin(blend * Mathf.PI) * 0.08f, elbow = Vector3.Lerp(from.Elbow, to.Elbow, blend);
            Arms[i].Reach(Hips.TransformPoint(place), Hips.TransformDirection(elbow), Hips.forward);
            Arms[i].End.rotation = Hips.rotation * Quaternion.Slerp(Turn(from, side), Turn(to, side), blend);
        }
    }

    // The hand model hangs with its fingers down, the palm towards the leg and the thumb in front.
    static Quaternion Turn(Hand hand, float side)
    {
        Vector3 up = -hand.Fingers.normalized, across = -side * Vector3.ProjectOnPlane(hand.Palm, up).normalized;
        return Quaternion.LookRotation(Vector3.Cross(across, up), up);
    }
}
