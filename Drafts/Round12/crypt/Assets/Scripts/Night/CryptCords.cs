using UnityEngine;

// The cords of the crypt, without the scene: who walks into which. Everything in the room itself.
public static class CryptCords
{
    // Hair moves under a cord, and an elbow gives a little.
    const float Under = 0.04f, Gives = 0.03f;

    // From: the hand. To: the bell. Tall: as high as the body stands now, so whoever crouches or is small walks under more of it.
    public static bool Touches(Vector3 from, Vector3 to, Vector3 feet, float tall, float radius)
    {
        Vector2 a = new Vector2(from.x, from.z), way = new Vector2(to.x, to.z) - a, me = new Vector2(feet.x, feet.z) - a;
        // The cord only climbs, so what counts is the lowest part of it within reach of the body.
        float long_ = way.magnitude, middle = Vector2.Dot(me, way) / long_, aside = Mathf.Abs(me.x * way.y - me.y * way.x) / long_, reach = radius - Gives;
        if (aside >= reach) return false;
        float half = Mathf.Sqrt(reach * reach - aside * aside), first = Mathf.Max(0f, middle - half);
        if (first > Mathf.Min(long_, middle + half)) return false;
        return Mathf.Lerp(from.y, to.y, first / long_) - feet.y < tall - Under;
    }
}
