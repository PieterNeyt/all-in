using UnityEngine;

// A wrist bends only so far. First a thing rolls and leans in the fist or turns on the palm, then the elbow goes aside and the lower arm turns along, and only then the hand gives in.
public class Wrist
{
    // In degrees: to the palm or the back of the hand, and to the thumb or the little finger. Easy is the share of it that costs nothing.
    const float Bends = 60f, Aside = 28f, Easy = 0.6f;
    // How far a hand is turned before the thing in it turns, and how oblique it may lie in there.
    const float Rolls = 20f, Turns = 8f, LeansInFist = 25f, LeansOnPalm = 12f;
    // How far the elbow goes out and in, and where it likes to be.
    const int Outwards = 88, Inwards = 32, Step = 8;
    const float Likes = 20f, Wide = 110f;
    // Every round the hand comes closer to where the thing is.
    const int Rounds = 4;
    // A second, and the most degrees in one.
    const float Quick = 22f, Fastest = 300f;

    int frame = -1;
    bool wasThere;
    Quaternion turned, before;
    float swung, swungBefore;

    // Held is from the wrist to what has to come at this place, as the hand is turned. Bend is the way the elbow likes to point, side is -1 for the left.
    public void Reach(Walker.Limb arm, Quaternion body, float side, Vector3 at, Quaternion turn, Vector3 held, Vector3 bend, bool isClosed)
    {
        if (frame != Time.frameCount) (wasThere, frame, before, swungBefore) = (frame == Time.frameCount - 1, Time.frameCount, turned, swung);
        Vector3 shoulder = arm.Upper.position;
        float a = arm.Lower.localPosition.magnitude, b = arm.End.localPosition.magnitude;
        Quaternion hand = turn;
        for (int i = 0; i < Rounds; i++)
        {
            Elbow elbow = Elbow.Of(shoulder, at - hand * held, bend, side, a, b);
            swung = Swing(elbow, turn, isClosed);
            hand = Turned(turn, elbow.Lower(swung), isClosed);
        }
        turned = Quaternion.Inverse(body) * hand;
        // Whoever stands between two ways to hold it does not jump from one into the other.
        if (wasThere && Application.isPlaying)
        {
            float soft = 1f - Mathf.Exp(-Quick * Time.deltaTime), most = Fastest * Time.deltaTime;
            (turned, swung) = (Quaternion.RotateTowards(before, Quaternion.Slerp(before, turned, soft), most), Mathf.MoveTowards(swungBefore, Mathf.Lerp(swungBefore, swung, soft), most));
        }
        hand = body * turned;
        Elbow last = Elbow.Of(shoulder, at - hand * held, bend, side, a, b);
        Vector3 along = last.Lower(swung);
        hand = Eased(hand, along);
        arm.Reach(last.End, last.Way(swung), last.Way(swung));
        Gait.Hinge(arm, Vector3.Cross(last.End - shoulder, last.Way(swung)).normalized);
        // As the open hand hangs on it, so the lower arm lies when nothing is held.
        arm.Lower.rotation = Quaternion.FromToRotation(hand * Vector3.down, along) * hand * Quaternion.Euler(0f, side * 14f, 0f);
        arm.End.rotation = hand;
    }

    // How much of what the hand had to give in goes on to the thing.
    public static Quaternion Gives(Quaternion hand, Quaternion turn, bool isClosed)
    {
        Vector3 axis = isClosed ? Vector3.forward : Vector3.right, wanted = turn * axis, real = hand * axis;
        float off = Vector3.Angle(wanted, real), leans = isClosed ? LeansInFist : LeansOnPalm;
        return off <= leans ? Quaternion.identity : Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(wanted, real), (off - leans) / off);
    }

    // In degrees: x to the palm or the back, y to the thumb or the little finger. Along goes from the elbow to the wrist.
    public static Vector2 Bend(Quaternion hand, Vector3 along)
    {
        Vector3 own = Quaternion.Inverse(hand) * along;
        return new Vector2(own.x, own.z).normalized * Vector3.Angle(own, Vector3.down);
    }

    // 1 is as far as a wrist goes.
    static float Strain(Quaternion hand, Vector3 along)
    {
        Vector2 bend = Bend(hand, along);
        return new Vector2(bend.x / Bends, bend.y / Aside).magnitude;
    }

    // Where the elbow can be: on a circle around the line from the shoulder to the wrist.
    struct Elbow
    {
        public Vector3 End;
        Vector3 middle, likes, aside;

        public static Elbow Of(Vector3 shoulder, Vector3 wrist, Vector3 bend, float side, float a, float b)
        {
            Vector3 to = wrist - shoulder, way = to.normalized, likes = Vector3.ProjectOnPlane(bend, way).normalized;
            float far = Mathf.Clamp(to.magnitude, Mathf.Abs(a - b) + 0.01f, a + b - 0.002f), along = (a * a + far * far - b * b) / (2f * far), round = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            return new Elbow { End = shoulder + way * far, middle = shoulder + way * along, likes = likes * round, aside = Vector3.Cross(way, likes) * (side * round) };
        }

        public Vector3 Way(float degrees) => likes * Mathf.Cos(degrees * Mathf.Deg2Rad) + aside * Mathf.Sin(degrees * Mathf.Deg2Rad);
        public Vector3 Lower(float degrees) => (End - middle - Way(degrees)).normalized;
    }

    // The middle of all ways that are easy for the wrist: there is no best one that it could jump to.
    static float Swing(Elbow elbow, Quaternion turn, bool isClosed)
    {
        float sum = 0f, all = 0f;
        for (int degrees = -Inwards; degrees <= Outwards; degrees += Step)
        {
            Vector3 along = elbow.Lower(degrees);
            float over = Mathf.Max(0f, Strain(Rolled(turn, along, isClosed), along) - Easy), off = (degrees - Likes) / Wide, good = Mathf.Pow(0.02f + 8f * over * over + off * off, -3f);
            (sum, all) = (sum + good * degrees, all + good);
        }
        return sum / all;
    }

    static Quaternion Turned(Quaternion turn, Vector3 along, bool isClosed) => Eased(Rolled(turn, along, isClosed), along);

    // Around the handle in the fist, or around what lies on the palm: that stays where it is.
    static Quaternion Rolled(Quaternion turn, Vector3 along, bool isClosed)
    {
        Vector3 own = Quaternion.Inverse(turn) * along;
        float across = isClosed ? own.x : -own.z, free = isClosed ? Rolls : Turns, off = Mathf.Atan2(across, -own.y) * Mathf.Rad2Deg;
        // In line with the handle there is no way to roll, and right behind it is as far one way as the other.
        float much = Mathf.SmoothStep(0f, 1f, new Vector2(across, own.y).magnitude / 0.7f) * Mathf.SmoothStep(1f, 0f, (Mathf.Abs(off) - 110f) / 70f);
        return turn * Quaternion.AngleAxis((off - Mathf.Clamp(off, -free, free)) * much, isClosed ? Vector3.forward : Vector3.right);
    }

    static Quaternion Eased(Quaternion hand, Vector3 along)
    {
        float strain = Strain(hand, along);
        return strain <= 1f ? hand : Quaternion.Slerp(Quaternion.FromToRotation(hand * Vector3.down, along) * hand, hand, 1f / strain);
    }
}
