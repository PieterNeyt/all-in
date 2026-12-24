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

    // Held in both arms: where one hand is, the other one is opposite. What is above Top may stick out beside the middle of the view.
    class Hug
    {
        public Vector3 At;
        public float Turn, Top, Aside;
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
        [Good.Crow] = On(Vector3.zero, Faces),
        [Good.MusicBox] = On(Vector3.zero, Quaternion.Euler(0f, 165f, 0f), 0.21f, 0.25f, 0.44f),
        [Good.Candlestick] = In(Mug, V(0f, 0.15f, 0f), Faces),
        [Good.Helmet] = On(Vector3.zero, Faces, 0.24f, 0.34f, 0.45f),
        [Good.Basin] = In(Mug, V(0.175f, 0.12f, 0f), Quaternion.identity, 0.3f, 0.24f),
        [Good.EyeJar] = On(Vector3.zero, Faces),
        [Good.GoldFrame] = In(Mug, V(-0.135f, 0.12f, 0f), Faces, 0.31f, 0.24f, 0.42f),
        [Good.Torch] = In(Ahead, V(0f, 0.034f, -0.05f), Quaternion.Euler(-4f, -6f, 0f)),
        [Good.Goggles] = In(Mug, V(0f, 0.02f, -0.11f), Quaternion.LookRotation(V(0f, 1f, 0f), Vector3.back)),
        [Good.Horn] = In(Ahead, V(0f, 0.05f, -0.03f), Quaternion.Euler(-10f, -8f, 0f)),
        [Good.Broom] = In(Ahead, V(0f, 0.034f, -0.37f), Quaternion.identity),
        [Good.Dynamite] = In(Mug, V(0f, 0.047f, 0f), Quaternion.Euler(-80f, 0f, 0f)),
        [Good.Spell] = In(Mug, V(0f, 0f, -0.1f), Quaternion.Euler(-80f, 0f, 0f)),
        [Good.Welder] = In(Over, V(0f, 0.33f, -0.02f), Quaternion.identity, 0.24f, 0.17f, 0.42f),
        [Good.Crowbar] = In(Ahead, V(0f, 0.012f, -0.15f), Quaternion.Euler(-35f, -10f, 0f)),
    };

    static readonly Dictionary<Good, Hug> hugs = new Dictionary<Good, Hug>
    {
        [Good.Skeleton] = new Hug { At = V(0.17f, 0.7f, -0.05f), Turn = 0f, Top = 0.78f, Aside = 0.2f },
        [Good.GoldChair] = new Hug { At = V(0.225f, 0.92f, -0.26f), Turn = 0f, Top = 1f },
        [Good.GoldClock] = new Hug { At = V(0.17f, 1.06f, 0.08f), Turn = 180f, Top = 1.15f, Aside = 0.16f },
        [Good.Bust] = new Hug { At = V(0.165f, 0.22f, 0.03f), Turn = 180f, Top = 0.32f, Aside = 0.2f },
    };

    public static bool IsInHand(Good what) => grips.ContainsKey(what);

    public static bool IsClosed(Good what) => grips.TryGetValue(what, out Grip grip) && !grip.IsOpen;

    // Low right in the view. Swing is how a broom stands on top of that.
    public static void Hold(Walker walker, Transform thing, Good what, Vector3 eye, Quaternion view, Quaternion swing)
    {
        Grip grip = grips[what];
        Quaternion turn = view * swing;
        Vector3 at = walker.Has(1, eye + view * grip.Place, turn * grip.Hand, !grip.IsOpen);
        thing.SetPositionAndRotation(at - turn * grip.Thing * grip.At, turn * grip.Thing);
    }

    const float Close = 0.06f, Below = 0.14f, Free = 0.08f;

    // Against the body with both hands on its sides, and its top below what you look at. What is taller than that is held to the left, so that the middle stays free.
    // Rocks goes from -1 to 1 with the steps, pressed is how far a wall pushes it back.
    public static void Before(Walker walker, Transform thing, Good what, Bounds size, Vector3 feet, float eye, float radius, Quaternion heading, float rocks, float pressed)
    {
        Hug hug = hugs[what];
        float low = Low(what, eye), over = Mathf.Clamp01((low + hug.Top - eye + Below) / 0.15f);
        Quaternion turn = heading * Quaternion.Euler(-4f, 0f, rocks * 2.5f + over * 6f) * Quaternion.Euler(0f, hug.Turn, 0f);
        Vector3 place = feet + heading * new Vector3(rocks * 0.02f - Mathf.Lerp(hug.Aside, size.extents.x + Free, over), 0f, Far(radius, size) - pressed) + Vector3.up * (low + Mathf.Abs(rocks) * 0.02f);
        thing.SetPositionAndRotation(place - turn * new Vector3(size.center.x, 0f, size.center.z), turn);
        Vector3 on = thing.TransformPoint(hug.At), other = thing.TransformPoint(V(-hug.At.x, hug.At.y, hug.At.z));
        if (Vector3.Dot(on - other, heading * Vector3.right) < 0f) (on, other) = (other, on);
        walker.Has(0, other, heading * Quaternion.LookRotation(V(0.12f, 1f, 0.1f), V(-0.35f, 0f, -1f)), false);
        walker.Has(1, on, heading * Mug, false);
    }

    // How high its underside hangs.
    public static float Low(Good what, float eye) => Mathf.Max(0.1f, eye - Below - hugs[what].Top);

    // To its middle. Closer than this one does not see his own hands.
    public static float Far(float radius, Bounds size) => Mathf.Max(radius, 0.32f) + Close + size.extents.z;
}
