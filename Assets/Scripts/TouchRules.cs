using UnityEngine;

// What can be touched, the same for every body: from the floor to above the head, whatever lies around the middle of the view. Without the scene, so it can be tried without Unity.
public static class TouchRules
{
    // In metres: how far on the plan, and how far below and above the feet.
    public const float Far = 2.2f, Below = 0.7f, Above = 3f;
    // In degrees. The last one keeps a little ahead so that it does not jump, and what cannot be done waits for what can.
    public const float Wide = 25f, Stays = 5f, Ahead = 6f, Refused = 12f;
    // A thing that lies in or against another one is still in sight.
    public const float Lies = 0.15f;
    // Up and down the eyes are less exact than aside.
    const float UpDown = 0.8f;

    public static bool IsInReach(Vector3 feet, Vector3 place)
    {
        Vector3 way = place - feet;
        return way.x * way.x + way.z * way.z <= Far * Far && way.y >= -Below && way.y <= Above;
    }

    // How far to go along the view until it is out of reach.
    public static float Along(Vector3 ahead) => Far * 0.98f / Mathf.Max(0.05f, new Vector2(ahead.x, ahead.z).magnitude);

    // How far from the middle of the view, for a place as the eyes see it: x to the right, y up and z ahead.
    public static float Off(Vector3 seen)
    {
        if (seen.z <= 0f) return float.PositiveInfinity;
        return new Vector2(Mathf.Asin(seen.x / seen.magnitude), Mathf.Atan2(seen.y, seen.z) * UpDown).magnitude * Mathf.Rad2Deg;
    }
}
