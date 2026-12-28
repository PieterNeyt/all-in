using UnityEngine;

// A hand of the giant. On the prefabs "Giant hand R" and "Giant hand L", in ordinary metres: wrist at the origin, fingers along -y, palm towards +z, a sleeve up to the elbow above it.
public class GiantHand : MonoBehaviour
{
    // Every knuckle is two of these with half the bend each, so that the cloth goes around it without a fold.
    [System.Serializable]
    public struct Knuckle
    {
        public Transform First, Second;
        public Quaternion Straight;
        // Degrees: x bends towards the palm, y turns around the finger, z spreads.
        public Vector3 Rest, Hook, Close;
        // 0 for the thumb, 1 for the first finger; and 0, 1, 2 from the palm to the tip.
        public int Finger, Link;
    }

    // Between thumb and first finger, where whoever is picked up hangs.
    public Transform Grip;
    public Knuckle[] Knuckles;
    // At the wrist: the sleeve hangs on Fore with its elbow along +y, and Wrist takes half of every bend.
    public Transform Fore, Wrist;

    // From 0 to 1: all fingers curled as over the edge of a roof, thumb and first finger closed around the grip, and how much the fingers feel around.
    [System.NonSerialized] public float Curl, Pinch, Restless;

    // Turns the sleeve so that its elbow is this way in the world. Giant.Reach does it.
    public void Point(Vector3 toElbow)
    {
        Fore.rotation = Quaternion.FromToRotation(transform.up, toElbow) * transform.rotation;
        Wrist.localRotation = Quaternion.Slerp(Quaternion.identity, Fore.localRotation, 0.5f);
    }

    // Seconds: the time on a clock, not the time since the last frame.
    public virtual void Pose(float seconds)
    {
        for (int i = 0; i < Knuckles.Length; i++)
        {
            Vector3 bend = Vector3.Lerp(Vector3.Lerp(Knuckles[i].Rest, Knuckles[i].Hook, Curl), Knuckles[i].Close, Pinch);
            // One after the other they feel, lift and come down again, never twice the same way.
            float late = seconds * 1.7f - Knuckles[i].Finger * 0.8f - Knuckles[i].Link * 0.45f, own = Knuckles[i].Finger * 2.1f;
            float tap = Mathf.Sin(late) * (0.6f + 0.4f * Mathf.Sin(seconds * 0.61f + own)) + 0.3f * Mathf.Sin(late * 2.3f + own);
            // Whoever holds something keeps those two fingers shut.
            float free = Restless * (Knuckles[i].Finger < 2 ? 1f - 0.93f * Pinch : 1f);
            bend.x += tap * free * (Knuckles[i].Link == 0 ? 9f : 13f);
            bend.z += Mathf.Sin(seconds * 0.83f + own * 1.7f) * free * (Knuckles[i].Link == 0 ? 3f : 0f);
            Quaternion half = Quaternion.Euler(-bend.x * 0.5f, bend.y * 0.5f, bend.z * 0.5f);
            Knuckles[i].First.localRotation = Knuckles[i].Straight * half;
            Knuckles[i].Second.localRotation = half;
        }
    }
}
