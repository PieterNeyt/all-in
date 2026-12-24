using System.Collections.Generic;
using UnityEngine;

// How every thing is held. A thing is put where the hand really is and never the other way round, so it cannot float beside it.
public static class Grips
{
    // Seen from the eye: where the hand has it, and how the hand and the thing are turned. At is where the hand is on the model.
    class Grip
    {
        public Vector3 Place, At;
        public Quaternion Hand, Thing;
        public bool IsOpen;
    }

    // Held in both arms, a hand on both sides. What is above Top may stick out beside the middle of the view.
    class Hug
    {
        // The outside of it from below to above: half as wide, how high, and where the side of whoever holds it ends.
        public Vector3[] Sides;
        // High is where the hands are, Deep how far from that end.
        public float High, Deep, Turn, Top, Aside;
    }

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // The thumb up and the fingers around it, as one holds a mug; the palm up, as a waiter; around something that points ahead; and over the handle of a crate.
    static readonly Quaternion Mug = Quaternion.LookRotation(V(-0.12f, 1f, 0.1f), V(0.35f, 0f, -1f)), Tray = Quaternion.LookRotation(Vector3.right, V(0f, -0.1f, -1f)), Ahead = Quaternion.LookRotation(V(-0.15f, 0.45f, 1f), V(0.9f, -0.2f, -0.45f)), Over = Quaternion.LookRotation(Vector3.left, V(0f, 0.4f, -1f));
    static readonly Quaternion Faces = Quaternion.Euler(0f, 180f, 0f);

    static Grip In(Quaternion hand, Vector3 at, Quaternion thing, float right = 0.2f, float below = 0.2f, float far = 0.4f) => new Grip { Place = V(right, -below, far), At = at, Hand = hand, Thing = thing };
    static Grip On(Vector3 at, Quaternion thing, float right = 0.2f, float below = 0.3f, float far = 0.42f) => new Grip { Place = V(right, -below, far), At = at, Hand = Tray, Thing = thing, IsOpen = true };

    static readonly Dictionary<Good, Grip> grips = new Dictionary<Good, Grip>
    {
        [Good.Cutlery] = In(Mug, V(-0.05f, 0.014f, 0f), Quaternion.Euler(0f, 0f, 78f)),
        [Good.Dentures] = On(V(0f, 0.004f, 0f), Quaternion.Euler(0f, 165f, 0f), 0.17f, 0.2f, 0.4f),
        [Good.Receiver] = In(Mug, V(-0.025f, 0.058f, 0f), Quaternion.Euler(0f, 0f, 80f)),
        [Good.PocketWatch] = In(Mug, V(0f, 0.006f, 0.07f), Quaternion.LookRotation(V(0f, -1f, -0.2f), V(-0.2f, 0.2f, -1f))),
        [Good.RoomKeys] = In(Mug, V(-0.03f, 0.01f, -0.012f), Quaternion.LookRotation(Vector3.right, V(0f, 0.2f, -1f)), 0.2f, 0.14f),
        [Good.Doll] = In(Mug, V(0f, 0.12f, 0f), Faces, 0.22f, 0.23f),
        [Good.Teapot] = In(Mug, V(0.127f, 0.112f, 0f), Quaternion.identity, 0.25f),
        [Good.Crow] = On(V(0f, -0.01f, 0f), Faces),
        [Good.MusicBox] = On(V(0f, -0.008f, 0f), Quaternion.Euler(0f, 165f, 0f), 0.21f, 0.25f, 0.44f),
        [Good.Candlestick] = In(Mug, V(0f, 0.15f, 0f), Faces),
        [Good.Helmet] = On(V(0f, -0.042f, 0.045f), Faces, 0.24f, 0.34f, 0.45f),
        [Good.Basin] = In(Mug, V(0.175f, 0.12f, 0f), Quaternion.identity, 0.3f, 0.24f),
        [Good.EyeJar] = On(V(0f, -0.01f, 0f), Faces),
        [Good.GoldFrame] = In(Mug, V(-0.135f, 0.12f, 0f), Faces, 0.31f, 0.24f, 0.42f),
        [Good.Egg] = On(Vector3.zero, Faces, 0.19f, 0.27f, 0.42f),
        [Good.Mask] = In(Mug, V(0f, 0.1f, 0f), Faces, 0.21f, 0.24f, 0.44f),
        [Good.Heart] = On(Vector3.zero, Faces, 0.19f, 0.23f, 0.42f),
        [Good.Rope] = In(Mug, V(0f, 0.03f, 0.13f), Quaternion.LookRotation(V(0f, 1f, 0f), V(0.35f, 0f, -1f)), 0.23f, 0.15f, 0.42f),
        [Good.Bell] = In(Mug, V(0f, 0.125f, 0f), Faces, 0.2f, 0.09f),
        [Good.Torch] = In(Ahead, V(0f, 0.034f, -0.05f), Quaternion.Euler(8f, 6f, 0f)),
        [Good.Goggles] = In(Mug, V(0f, 0.02f, -0.11f), Quaternion.LookRotation(V(0f, 1f, 0f), Vector3.back)),
        [Good.Horn] = In(Ahead, V(0f, 0.05f, -0.07f), Quaternion.Euler(12f, 10f, 0f)),
        [Good.Broom] = In(Ahead, V(0f, 0.034f, -0.37f), Quaternion.identity),
        [Good.Dynamite] = In(Mug, V(0f, 0.047f, 0f), Quaternion.Euler(-80f, 0f, 0f)),
        [Good.Spell] = In(Mug, V(0f, 0f, -0.1f), Quaternion.Euler(-80f, 0f, 0f)),
        [Good.Welder] = In(Over, V(0f, 0.33f, -0.02f), Quaternion.identity, 0.24f, 0.17f, 0.42f),
        [Good.Crowbar] = In(Ahead, V(0f, 0.012f, -0.2f), Quaternion.Euler(-40f, 4f, 0f)),
    };

    static readonly Dictionary<Good, Hug> hugs = new Dictionary<Good, Hug>
    {
        [Good.Skeleton] = new Hug { Sides = new[] { V(0.25f, 0.4f, -0.12f), V(0.222f, 0.52f, -0.12f), V(0.212f, 0.68f, -0.1f) }, High = 0.66f, Deep = 0.05f, Turn = 0f, Top = 0.78f, Aside = 0.2f },
        [Good.GoldChair] = new Hug { Sides = new[] { V(0.242f, 0.5f, -0.25f), V(0.242f, 0.8f, -0.268f), V(0.25f, 0.9f, -0.277f), V(0.262f, 0.96f, -0.285f) }, High = 0.92f, Deep = 0.03f, Turn = 0f, Top = 1f },
        [Good.GoldClock] = new Hug { Sides = new[] { V(0.165f, 0.12f, 0.118f), V(0.165f, 0.28f, 0.118f), V(0.122f, 0.38f, 0.085f), V(0.122f, 0.72f, 0.085f), V(0.172f, 0.87f, 0.115f), V(0.172f, 1.07f, 0.115f) }, High = 1.04f, Deep = 0.06f, Turn = 180f, Top = 1.15f, Aside = 0.16f },
        [Good.Bust] = new Hug { Sides = new[] { V(0.163f, 0.12f, 0.06f), V(0.18f, 0.19f, 0.06f), V(0.173f, 0.23f, 0.06f) }, High = 0.2f, Deep = 0.03f, Turn = 180f, Top = 0.32f, Aside = 0.2f },
    };

    public static bool IsInHand(Good what) => grips.ContainsKey(what);

    public static bool IsClosed(Good what) => grips.TryGetValue(what, out Grip grip) && !grip.IsOpen;

    static readonly Bounds Stick = new Bounds(V(0f, 0.034f, -0.06f), V(0.03f, 0.03f, 1.32f));
    const int Tries = 20;

    // A long arm brings it before the body, a short one lifts it over: the hand slides along as far as it reaches.
    static void Put(Walker walker, Transform thing, Good what, Vector3 hand, Quaternion turn)
    {
        Grip grip = grips[what];
        Bounds size = what == Good.Broom ? Stick : thing.GetComponent<LootThing>().Bounds;
        for (int i = 0; ; i++)
        {
            Vector3 at = walker.Has(1, hand, turn * grip.Hand, !grip.IsOpen);
            thing.SetPositionAndRotation(at - turn * grip.Thing * grip.At, turn * grip.Thing);
            Vector3 way = Girth.Out(walker, thing, size);
            if (i == Tries || way.sqrMagnitude < 1e-6f) return;
            hand = at + way * 1.4f;
        }
    }

    // Low right in the view. Swing is how a broom stands on top of that.
    public static void Hold(Walker walker, Transform thing, Good what, Vector3 eye, Quaternion view, Quaternion swing)
    {
        Grip grip = grips[what];
        // What does not point stays nearly level, or its underside goes into him when he looks down.
        Quaternion turn = (Points(what) ? view : Quaternion.Euler(Mathf.Clamp(Mathf.DeltaAngle(0f, view.eulerAngles.x), -40f, 25f), view.eulerAngles.y, 0f)) * swing;
        // Never all the way: then it would be behind the eyes.
        float needs = grip.Place.z + PastHand, room = Bags.Hits(eye + view * V(grip.Place.x, grip.Place.y, 0f), view * Vector3.forward, needs, out RaycastHit wall) ? wall.distance : needs;
        pulled = Mathf.MoveTowards(pulled, Mathf.Min(needs - room, MostPulled), Pulls * Time.deltaTime);
        Put(walker, thing, what, eye + view * (grip.Place + Vector3.back * pulled), turn);
    }

    const float PastHand = 0.12f, MostPulled = 0.25f, Pulls = 2.5f;
    // Of the own hand.
    static float pulled;

    // Where the hand of somebody else is, from his shoulder and for an arm of this length: low enough to see his face. Usual is Place in most grips.
    static readonly Vector3 FromShoulder = V(-0.03f, -0.2f, 0.3f), Usual = V(0.2f, -0.2f, 0.4f);
    const float UsualArm = 0.53f, UsualRadius = 0.22f;

    static bool Points(Good what) => what is Good.Torch or Good.Horn or Good.Crowbar;

    // As the others see it. What points goes along with the eyes; the rest stays level, or the jar would run out.
    public static void Carry(Walker walker, Transform thing, Good what, float radius, float up, Quaternion heading, Quaternion swing)
    {
        Grip grip = grips[what];
        Vector3 from = (FromShoulder + grip.Place - Usual) * (walker.ArmLength / UsualArm) + Vector3.forward * (radius - UsualRadius);
        Quaternion reach = heading * Quaternion.Euler(-Mathf.Clamp(up, -15f, 45f), 0f, 0f), turn = heading * Quaternion.Euler(-(Points(what) ? Mathf.Clamp(up, -70f, 70f) : Mathf.Clamp(up, -15f, 15f)), 0f, 0f) * swing;
        Put(walker, thing, what, walker.Arms[1].Upper.position + reach * from, turn);
    }

    const float Close = 0.06f, Below = 0.14f, Free = 0.08f, AboveShoulder = 0.1f;

    // Against the body with both hands on its sides, and its top below what you look at. What is taller than that is held to the left, so that the middle stays free.
    // Rocks goes from -1 to 1 with the steps, pressed is how far a wall pushes it back.
    public static void Before(Walker walker, Transform thing, Good what, Bounds size, Vector3 feet, float eye, float radius, Quaternion heading, float rocks, float pressed)
    {
        Hug hug = hugs[what];
        float low = Low(what, eye), over = Mathf.Clamp01((low + hug.Top - eye + Below) / 0.15f);
        Quaternion turn = heading * Quaternion.Euler(-4f, 0f, rocks * 2.5f + over * 6f) * Quaternion.Euler(0f, hug.Turn, 0f);
        Vector3 place = feet + heading * new Vector3(rocks * 0.02f - Mathf.Lerp(hug.Aside, size.extents.x + Free, over), 0f, Far(radius, size) - pressed) + Vector3.up * (low + Mathf.Abs(rocks) * 0.02f);
        thing.SetPositionAndRotation(place - turn * new Vector3(size.center.x, 0f, size.center.z), turn);
        // Short arms take it closer, as far as the body lets them.
        thing.position -= heading * Vector3.forward * Mathf.Clamp(Mathf.Max(TooFar(walker, thing, hug, 0), TooFar(walker, thing, hug, 1)), 0f, 0.3f);
        for (int i = 0; i < Tries; i++)
        {
            Vector3 way = Girth.Out(walker, thing, size);
            if (way.sqrMagnitude < 1e-6f) break;
            thing.position += heading * Vector3.forward * Mathf.Max(0.015f, Vector3.Dot(way, heading * Vector3.forward));
        }
        // Room for a hand between him and it.
        thing.position += heading * Vector3.forward * HandRoom * Mathf.Max(Pushes(walker, thing, hug, 0), Pushes(walker, thing, hug, 1));
        Quaternion level = turn * Quaternion.Euler(0f, -hug.Turn, 0f);
        for (int i = 0; i < 2; i++)
        {
            // What an arm cannot get around it pushes against.
            float pushes = Pushes(walker, thing, hug, i);
            walker.Has(i, Vector3.Lerp(On(walker, thing, hug, i), Against(walker, thing, hug, i), pushes), level * Quaternion.Slerp(i == 0 ? FlatLeft : FlatRight, i == 0 ? PushLeft : PushRight, pushes), false);
        }
    }

    // Fingers up and the palm ahead.
    static readonly Quaternion PushLeft = Quaternion.LookRotation(Vector3.right, V(0f, -1f, 0.1f)), PushRight = Quaternion.LookRotation(Vector3.left, V(0f, -1f, 0.1f));
    const float FromEdge = 0.075f, OffFace = 0.03f, HandRoom = 0.05f;

    static float Pushes(Walker walker, Transform thing, Hug hug, int hand) => Mathf.InverseLerp(0f, 0.03f, TooFar(walker, thing, hug, hand));

    static Vector3 Against(Walker walker, Transform thing, Hug hug, int hand)
    {
        Vector3 at = thing.InverseTransformPoint(On(walker, thing, hug, hand));
        return thing.TransformPoint(at + V(-Mathf.Sign(at.x) * FromEdge, 0f, Mathf.Sign(at.z) * OffFace));
    }

    // Fingers ahead and the palm on the side of it.
    static readonly Quaternion FlatLeft = Quaternion.LookRotation(V(0f, 1f, 0f), V(0.1f, 0f, -1f)), FlatRight = Quaternion.LookRotation(V(0f, 1f, 0f), V(-0.1f, 0f, -1f));
    const float Skin = 0.012f, BelowShoulder = -0.1f;

    static float TooFar(Walker walker, Transform thing, Hug hug, int hand) => (On(walker, thing, hug, hand) - walker.Arms[hand].Upper.position).magnitude - walker.ArmLength;

    // Where on the outside a hand lies: around the shoulder, and below his face when he crouches, and no further along it than the arm is long.
    static Vector3 On(Walker walker, Transform thing, Hug hug, int hand)
    {
        Vector3 shoulder = walker.Arms[hand].Upper.position;
        float bent = Mathf.InverseLerp(0.3f, 0.65f, -walker.Body.forward.y), high = Mathf.Min(hug.High, shoulder.y + Mathf.Lerp(AboveShoulder, BelowShoulder, bent) - thing.position.y), side = (hand == 0 ? -1f : 1f) * (hug.Turn == 0f ? 1f : -1f);
        Vector3[] sides = hug.Sides;
        int i = 0;
        while (i < sides.Length - 2 && sides[i + 1].y < high) i++;
        Vector3 at = Vector3.Lerp(sides[i], sides[i + 1], Mathf.InverseLerp(sides[i].y, sides[i + 1].y, high)), inwards = V(0f, 0f, -Mathf.Sign(at.z));
        at.x = side * (at.x + Skin);
        float deep = hug.Deep;
        while (deep > 0f && (thing.TransformPoint(at + inwards * deep) - shoulder).magnitude > walker.ArmLength) deep -= 0.01f;
        return thing.TransformPoint(at + inwards * deep);
    }

    // Of the height of the eyes, and from the middle of the thing to a hand.
    const float Hip = 0.5f, Aside = 0.15f, Under = 0.05f;
    static readonly Quaternion OtherTray = Quaternion.LookRotation(Vector3.left, V(0f, -0.1f, -1f));

    // Lying between two people, its foot at the first and its front up. Whoever is taller has the higher end.
    public static void Between(Walker a, Vector3 feetA, float eyeA, Walker b, Vector3 feetB, float eyeB, Transform thing, Bounds size)
    {
        Vector3 way = Vector3.ProjectOnPlane(feetB - feetA, Vector3.up).normalized, middle = (feetA + feetB) / 2f, half = way * size.extents.y;
        Vector3 from = new Vector3(middle.x, feetA.y + eyeA * Hip, middle.z) - half, to = new Vector3(middle.x, feetB.y + eyeB * Hip, middle.z) + half, along = (to - from).normalized;
        Quaternion turn = Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.up, along), along);
        thing.SetPositionAndRotation((from + to) / 2f - turn * size.center, turn);
        Ends(a, thing, size, way, size.min.y + Under);
        Ends(b, thing, size, -way, size.max.y - Under);
    }

    static void Ends(Walker who, Transform thing, Bounds size, Vector3 way, float high)
    {
        Quaternion heading = Quaternion.LookRotation(way);
        for (int i = 0; i < 2; i++)
        {
            // Its x lies the other way for the one at the head.
            float side = Mathf.Sign(Vector3.Dot(thing.right, heading * (i == 0 ? Vector3.left : Vector3.right))) * Aside;
            who.Has(i, thing.TransformPoint(new Vector3(side, high, size.min.z)), heading * (i == 0 ? OtherTray : Tray), false);
        }
    }

    // How high its underside hangs.
    public static float Low(Good what, float eye) => Mathf.Max(0.1f, eye - Below - hugs[what].Top);

    // To its middle. Closer than this one does not see his own hands.
    public static float Far(float radius, Bounds size) => Mathf.Max(radius, 0.32f) + Close + size.extents.z;
}
