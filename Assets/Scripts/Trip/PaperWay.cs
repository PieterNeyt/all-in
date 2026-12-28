using UnityEngine;

// Where the spider goes: over the floor away from you, up the wall behind it, and over the ceiling back to you.
public class PaperWay
{
    // How far before a corner the body leaves the flat.
    const float Corner = 0.42f, Vault = 9f;

    readonly Vector3 start, ahead;
    readonly float toWall, high;
    // Of everything he walks.
    public readonly float Length;
    public Vector3 Across => Vector3.Cross(Vector3.up, ahead);

    // Ahead: from you through him. Back: how far from the wall he stops on the ceiling.
    public PaperWay(Vector3 start, Vector3 ahead, float toWall, float high, float back, float most)
    {
        (this.start, this.ahead, this.toWall, this.high) = (start, ahead, toWall, high);
        Length = Mathf.Min(toWall + high + back, most);
    }

    // On the surface itself.
    public Vector3 On(float s, out Vector3 away, out Vector3 along)
    {
        if (s < toWall)
        {
            (away, along) = (Vector3.up, ahead);
            return start + ahead * s;
        }
        if (s < toWall + high)
        {
            (away, along) = (-ahead, Vector3.up);
            return start + ahead * toWall + Vector3.up * (s - toWall);
        }
        (away, along) = (Vector3.down, -ahead);
        // A vault is not flat.
        Vector3 under = start + ahead * (toWall - (s - toWall - high)) + Vector3.up * (high * 0.6f);
        return under + Vector3.up * TripPlace.Free(under, Vector3.up, Vault);
    }

    // The body: this far from the surface, and round through the corners.
    public Vector3 Body(float s, float off, out Vector3 away, out Vector3 along)
    {
        for (int i = 0; i < 2; i++)
        {
            float corner = i == 0 ? toWall : toWall + high;
            if (Mathf.Abs(s - corner) >= Corner) continue;
            float t = Mathf.InverseLerp(corner - Corner, corner + Corner, s);
            Vector3 a = On(corner - Corner, out Vector3 awayA, out Vector3 alongA) + awayA * off, b = On(corner + Corner, out Vector3 awayB, out Vector3 alongB) + awayB * off;
            Vector3 middle = On(corner, out _, out _) + (awayA + awayB) * off;
            float angle = t * 90f * Mathf.Deg2Rad;
            (away, along) = (awayA * Mathf.Cos(angle) + awayB * Mathf.Sin(angle), alongA * Mathf.Cos(angle) + alongB * Mathf.Sin(angle));
            return Vector3.Lerp(Vector3.Lerp(a, middle, t), Vector3.Lerp(middle, b, t), t);
        }
        return On(s, out away, out along) + away * off;
    }
}
