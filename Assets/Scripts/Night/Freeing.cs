using UnityEngine;

// A friend who comes to free somebody from his hook: he stands before him, takes him by the shoulders and lifts, strand by strand, and lets him down.
// And how whoever is loose comes down: on his hands and a shoulder, over his side, on one knee and up. Only how it looks and where one is; when it happens is for KnotRules. Places are those of the hook.
public static class Freeing
{
    // How fast he goes to his place, in metres a second. In seconds, after the ropes fall: a friend lowers him, he rolls over, he kneels and he stands.
    public const float Pace = 2.4f, Lowers = 0.9f, Rolls = 0.55f, Kneels = 0.6f, Stands = 0.7f, OnFloor = 0.03f;
    // So long the friend keeps his hands on him.
    public const float Held = Lowers + Rolls * 0.5f;
    public const float Lasts = Lowers + Rolls + Kneels + Stands;

    const float Sole = 0.085f, Steepest = 72f, Bent = 0.95f, Ahead = 0.4f, HandFlat = 0.05f;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);

    // Where the feet of a helper stand: his hands get to the shoulders, and his belly does not touch.
    public static Vector3 Place(Walker helper, Walker friend) => V(0f, OnFloor, TiedBody.Belly(friend, 0.15f) + Mathf.Max(Ahead, TiedBody.Belly(helper, 0.15f) + 0.16f));

    // How far he bends forward until his hands get to something so far below his hips and before them.
    public static float Bow(Walker body, float below, float ahead)
    {
        Vector3 shoulder = body.Arms[0].Upper.localPosition;
        float arm = body.ArmLength * Bent, pitch = 4f;
        for (; pitch < Steepest; pitch += 0.25f)
        {
            float up = Mathf.Cos(pitch * Mathf.Deg2Rad) * shoulder.y + below, on = ahead - Mathf.Sin(pitch * Mathf.Deg2Rad) * shoulder.y;
            if (up * up + on * on < arm * arm) break;
        }
        return pitch;
    }

    // From 0 to 1: he lifts once for every strand, and it gives way at the top.
    public static float Heaves(float worn)
    {
        float part = worn - Mathf.Floor(worn);
        return Ease(part / 0.8f) * (1f - Ease((part - 0.85f) / 0.15f));
    }

    // A hand by the way of its fingers and of its palm.
    static Quaternion Hand(int i, Vector3 fingers, Vector3 palm) => Quaternion.LookRotation(Vector3.Cross(palm * -Stance.Side(i), -fingers), -fingers);

    // Hung is how the friend holds himself now, also on his way down. Strap is where he is tied.
    public static void Work(Stance to, Walker helper, Stance hung, Walker friend, Transform hook, Vector3 strap, float worn, float time)
    {
        Vector3 place = hook.TransformPoint(Place(helper, friend)), up = Vector3.up, way = -hook.forward, right = Vector3.Cross(up, way), middle = (hung.Shoulder(friend, 0) + hung.Shoulder(friend, 1)) / 2f;
        Quaternion faces = Quaternion.LookRotation(way);
        float leg = TiedBody.LegOf(helper), heaves = Heaves(worn), low = Ease(Mathf.InverseLerp(0.95f, 0.3f, middle.y - place.y)), breath = Mathf.Sin(time * 2.1f);
        // Out of his knees.
        to.Hips = place + up * (TiedBody.HipsHigh(helper) - OnFloor - 0.02f - leg * (0.42f * low + 0.06f * (1f - heaves))) - way * (0.04f + 0.18f * low);
        to.Turn = faces * Quaternion.Euler(Bow(helper, to.Hips.y - middle.y, Vector3.Dot(middle - to.Hips, way)) + breath * 0.6f - 3f * heaves, 0f, 0f);
        for (int i = 0; i < 2; i++)
        {
            float side = Stance.Side(i), apart = Mathf.Abs(helper.Legs[i].Upper.localPosition.x);
            to.Ankles[i] = place + up * (Sole - OnFloor) + right * (side * (apart * 1.4f + 0.03f)) - way * (0.14f - 0.16f * i);
            (to.Knees[i], to.Feet[i]) = (way + right * (side * 0.3f), faces * Quaternion.Euler(0f, side * 11f, 0f));
            to.Elbows[i] = faces * V(side, -0.8f, -0.3f);
            to.Hands[i] = faces * Hand(i, V(side * -0.2f, 0.25f, 0.95f), V(side * -0.75f, 0.65f, 0f));
            to.Hold(helper, i, hung.Shoulder(friend, i) + right * (side * 0.06f) - up * 0.05f - way * 0.02f, false);
        }
        // At his face, and now and then at the strand that has to give way.
        float looks = Ease(Mathf.Sin(worn * 2.1f - 0.9f) * 3f - 1.9f) * (1f - low);
        Vector3 eyes = to.Hips + to.Turn * helper.Head.localPosition, at = Vector3.Lerp(friend.Head.position + friend.Head.forward * 0.1f, strap, looks);
        to.Head = Quaternion.RotateTowards(to.Turn, Quaternion.LookRotation(at - eyes), 62f);
    }

    // ---- Down

    static readonly Stance lands = new Stance(), lies = new Stance(), kneels = new Stance();

    // Hung is how he was when the last strand gave way, stands how he stands at last. Floor is below the hook, and faces where his chest looks. Since counts seconds.
    // He goes over his right side, so that he looks the same way all the time.
    public static void Rise(Stance to, Stance hung, Stance stands, Walker body, Vector3 floor, Quaternion faces, float since)
    {
        if (since < Lowers)
        {
            Land(body, floor, faces);
            to.Mix(hung, lands, Ease(since / Lowers));
        }
        else if ((since -= Lowers) < Rolls)
        {
            Land(body, floor, faces);
            Lie(body, floor, faces);
            to.Mix(lands, lies, Ease(since / Rolls));
        }
        else if ((since -= Rolls) < Kneels)
        {
            Lie(body, floor, faces);
            Kneel(body, floor, faces);
            to.Mix(lies, kneels, Ease(since / Kneels));
        }
        else
        {
            Kneel(body, floor, faces);
            to.Mix(kneels, stands, Ease((since - Kneels) / Stands));
        }
    }

    static Quaternion Turned(Quaternion faces, Vector3 up) => Quaternion.LookRotation(Vector3.ProjectOnPlane(faces * Vector3.forward, faces * up), faces * up);

    // On both hands and his right shoulder, the legs still in the air.
    static void Land(Walker body, Vector3 floor, Quaternion faces)
    {
        float high = body.Arms[0].Upper.localPosition.y, leg = TiedBody.LegOf(body);
        Vector3 up = V(0.72f, -0.55f, 0.2f).normalized;
        lands.Turn = Turned(faces, up);
        lands.Hips = floor + faces * V(-0.28f, 0.24f - high * up.y, -0.05f);
        for (int i = 0; i < 2; i++)
        {
            float side = Stance.Side(i);
            lands.Ankles[i] = lands.Hips + faces * V(-0.32f, 0.42f - 0.22f * i, 0.3f - 0.2f * i) * leg;
            lands.Knees[i] = faces * V(0f, 0.5f, 1f);
            lands.Feet[i] = lands.Turn * Quaternion.Euler(25f, 0f, 0f);
            Vector3 hand = lands.Shoulder(body, i) + faces * V(0.24f, 0f, 0.2f - 0.12f * i);
            hand.y = floor.y + HandFlat;
            lands.Wrists[i] = hand;
            lands.Elbows[i] = faces * V(-0.4f, 0.6f, side * -0.5f);
            lands.Hands[i] = faces * Hand(i, V(0.6f, 0f, 0.8f), Vector3.down);
        }
        lands.Head = lands.Turn * Quaternion.Euler(24f, 0f, 0f);
    }

    // On his right side, the knees drawn up and a hand flat before him.
    static void Lie(Walker body, Vector3 floor, Quaternion faces)
    {
        float leg = TiedBody.LegOf(body), high = body.Arms[0].Upper.localPosition.y;
        lies.Turn = Turned(faces, V(0.95f, 0.2f, 0.1f).normalized);
        lies.Hips = floor + faces * V(-0.25f, Girth.Hips(body) + 0.02f, -0.1f);
        for (int i = 0; i < 2; i++)
        {
            lies.Ankles[i] = lies.Hips + faces * V(-0.42f * leg, 0f, 0.12f * leg);
            lies.Ankles[i].y = floor.y + 0.21f - 0.13f * i;
            lies.Knees[i] = faces * V(0.4f, 0.1f, 1f);
            lies.Feet[i] = lies.Turn * Quaternion.Euler(20f, 0f, 0f);
            Vector3 hand = lies.Hips + faces * V(high * (0.95f - 0.35f * i), 0f, 0.4f + 0.05f * i);
            hand.y = floor.y + HandFlat;
            lies.Wrists[i] = hand;
            lies.Elbows[i] = faces * V(-0.5f, 0.8f, -0.2f);
            lies.Hands[i] = faces * Hand(i, V(0.5f, 0f, 0.85f), Vector3.down);
        }
        lies.Head = lies.Turn * Quaternion.Euler(8f, 0f, 0f);
    }

    // The right knee on the floor, the left hand on the other one.
    static void Kneel(Walker body, Vector3 floor, Quaternion faces)
    {
        float leg = TiedBody.LegOf(body), apart = Mathf.Abs(body.Legs[0].Upper.localPosition.x) * 1.3f;
        kneels.Turn = faces * Quaternion.Euler(30f, 0f, 0f);
        kneels.Hips = floor + faces * V(0f, Sole + leg * 0.53f, -0.08f);
        kneels.Ankles[0] = floor + faces * V(-apart, Sole, 0.3f * leg);
        kneels.Ankles[1] = floor + faces * V(apart, Sole + 0.02f, -0.42f * leg);
        (kneels.Feet[0], kneels.Feet[1]) = (faces * Quaternion.Euler(0f, -8f, 0f), faces * Quaternion.Euler(58f, 0f, 0f));
        (kneels.Knees[0], kneels.Knees[1]) = (faces * V(-0.1f, 0.2f, 1f), faces * V(0.1f, -0.4f, 1f));
        for (int i = 0; i < 2; i++)
        {
            kneels.Elbows[i] = faces * V(Stance.Side(i), 0.1f, -0.4f);
            kneels.Hands[i] = faces * Hand(i, V(0f, -0.5f, 0.85f), V(0f, -0.85f, -0.5f));
        }
        Vector3 knee = TiedBody.Joint(kneels.Hip(body, 0), kneels.Ankles[0], kneels.Knees[0], body.Legs[0]);
        kneels.Hold(body, 0, knee + Vector3.up * 0.08f, false);
        kneels.Hold(body, 1, kneels.Hip(body, 1) + faces * V(0.02f, 0.02f, 0.3f * leg), false);
        kneels.Head = faces * Quaternion.Euler(12f, 0f, 0f);
    }

    // Where his eyes are when he holds himself like this.
    public static Vector3 Eye(Stance now, Walker body) => now.Hips + now.Turn * body.Head.localPosition + now.Head * V(0f, 0.17f, 0.1f) * body.Head.localScale.x;
}
