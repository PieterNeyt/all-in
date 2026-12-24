using UnityEngine;

// A leaf and somebody beside it, on the floor around the hinge: x along the leaf when it is shut, y to where it opens. Angles in degrees, 0 for shut.
// A leaf that folds has a second hinge halfway, on its back: its end slides along the hole to the hinge, so nothing comes at whoever stands before the middle.
public struct LeafRules
{
    // From the front of the planks to the pins on the back; and how far before the stone its end slides: close by at first, for whoever stands against the door.
    public const float Pins = 0.08f, Behind = 0.1f;
    const float End = 0.085f, EndLater = 0.1f, Later = 30f, Fine = 2f, Least = 0.0001f, Squeezes = 0.12f, SqueezesFor = 60f;

    public float Length;
    public bool Folds;

    // How far the second half turns back against the first.
    public float Fold(float turned)
    {
        if (!Folds) return 0f;
        float half = Length / 2f, angle = turned * Mathf.Deg2Rad, end = Mathf.Lerp(End, EndLater, turned / Later);
        float high = half * Mathf.Sin(angle) - Pins * Mathf.Cos(angle) - end;
        return Mathf.Max(0f, (Mathf.Atan2(Pins, half) + Mathf.Asin(Mathf.Clamp(high / new Vector2(half, Pins).magnitude, -1f, 1f))) * Mathf.Rad2Deg);
    }

    static Vector2 Turned(Vector2 at, float degrees)
    {
        float angle = degrees * Mathf.Deg2Rad, c = Mathf.Cos(angle), s = Mathf.Sin(angle);
        return new Vector2(at.x * c - at.y * s, at.x * s + at.y * c);
    }

    static Vector2 On(Vector2 at, Vector2 a, Vector2 b) => Vector2.Lerp(a, b, Vector2.Dot(at - a, b - a) / (b - a).sqrMagnitude);

    // The place on the leaf that is nearest to him, front or back.
    public Vector2 Nearest(Vector2 at, float turned)
    {
        float half = Folds ? Length / 2f : Length, back = -Fold(turned);
        Vector2 best = Vector2.positiveInfinity, pins = Turned(new Vector2(half, -Pins), turned);
        for (int i = 0; i < 2; i++)
        {
            float y = -i * Behind;
            Try(On(at, Turned(new Vector2(0f, y), turned), Turned(new Vector2(half, y), turned)));
            if (Folds) Try(On(at, pins + Turned(new Vector2(0f, y + Pins), back), pins + Turned(new Vector2(half, y + Pins), back)));
        }
        return best;

        void Try(Vector2 place)
        {
            if ((place - at).sqrMagnitude < (best - at).sqrMagnitude) best = place;
        }
    }

    // Below 0 he stands in it.
    public float Gap(Vector2 at, float turned, float round) => (at - Nearest(at, turned)).magnitude - round;

    // As far as it can turn on its way to next before it touches him.
    public float Wait(Vector2 at, float turned, float next, float round)
    {
        float gap = Gap(at, turned, round);
        while (turned != next)
        {
            float further = Mathf.MoveTowards(turned, next, Fine), left = Gap(at, further, round);
            if (left < 0f && left < gap - Least && !Slips(at, turned, next, round)) return turned;
            (turned, gap) = (further, left);
        }
        return turned;
    }

    // The end comes a hand forward before it goes aside. That goes past somebody's clothes, when he is free of it a moment later.
    bool Slips(Vector2 at, float turned, float next, float round)
    {
        for (float gone = 0f; gone < SqueezesFor && turned != next; gone += Fine)
        {
            turned = Mathf.MoveTowards(turned, next, Fine);
            float gap = Gap(at, turned, round);
            if (gap >= 0f && gone > 0f) return true;
            if (gap < -Squeezes) return false;
        }
        return false;
    }

    // Somebody walks against it: it falls back before him, unless that is towards him.
    public float GiveWay(Vector2 at, float turned, float round)
    {
        float next = turned, gap = Gap(at, turned, round);
        while (gap < 0f && next > 0f)
        {
            float further = Mathf.MoveTowards(next, 0f, Fine), left = Gap(at, further, round);
            if (left < gap) return turned;
            (next, gap) = (further, left);
        }
        return next;
    }

    // The step that brings him out of it.
    public Vector2 Step(Vector2 at, float turned, float round)
    {
        Vector2 away = at - Nearest(at, turned);
        return away.normalized * Mathf.Max(0f, round - away.magnitude);
    }
}
