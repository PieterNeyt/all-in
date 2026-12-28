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

    // Held in both arms. Where the right hand is under it and where it is at its side, seen from whoever holds it. What is above Top may stick out beside the middle of the view.
    class Hug
    {
        public Vector3 Under, Side;
        // Where the side of whoever holds it ends.
        public float Turn, Top, Aside;
    }

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // The thumb up and the fingers around it, as one holds a mug; the palm up, as a waiter; around something that points ahead; and over the handle of a crate.
    static readonly Quaternion Mug = Quaternion.LookRotation(V(-0.12f, 1f, 0.1f), V(0.35f, 0f, -1f)), Tray = Quaternion.LookRotation(Vector3.right, V(0f, -0.1f, -1f)), Ahead = Quaternion.LookRotation(V(-0.15f, 0.45f, 1f), V(0.9f, -0.2f, -0.45f)), Over = Quaternion.LookRotation(Vector3.left, V(0f, 0.4f, -1f));
    static readonly Quaternion Faces = Quaternion.Euler(0f, 180f, 0f), Leans = Quaternion.Euler(-42f, 0f, 0f);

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
        [Good.WoodHeart] = On(Vector3.zero, Faces, 0.19f, 0.23f, 0.42f),
        // Between the fingers with the eye up, and what is flat or stands lies on the palm.
        [Good.EyePen] = In(Mug, V(0.055f, 0.012f, 0f), Quaternion.Euler(0f, 180f, -80f)),
        [Good.EyeBook] = On(V(0f, -0.006f, 0f), Faces, 0.2f, 0.26f),
        [Good.Goblet] = In(Mug, V(0f, 0.045f, 0f), Faces),
        [Good.ServedHand] = On(V(0f, -0.006f, 0f), Faces, 0.22f, 0.28f, 0.44f),
        [Good.IronMask] = On(V(0f, -0.006f, 0f), Faces, 0.22f, 0.3f, 0.44f),
        [Good.RingFinger] = On(V(0f, -0.006f, 0f), Faces, 0.17f, 0.2f, 0.38f),
        [Good.Toad] = On(V(0f, -0.006f, 0f), Faces),
        [Good.Hourglass] = On(V(0f, -0.006f, 0f), Faces),
        [Good.HairySoap] = On(V(0f, -0.006f, 0f), Faces, 0.19f, 0.24f, 0.4f),
        [Good.Thumbscrew] = On(V(0f, -0.006f, 0f), Faces),
        // Its glass to whoever holds it.
        [Good.HandMirror] = In(Mug, V(0f, 0.008f, 0.068f), Quaternion.LookRotation(V(0f, -1f, 0f), V(-0.2f, 0f, -1f)), 0.2f, 0.18f),
        [Good.RestlessBottle] = On(V(0f, -0.006f, 0f), Faces),
        [Good.Wine] = In(Mug, V(0f, 0.2f, 0f), Faces, 0.2f, 0.14f),
        [Good.Rat] = On(V(0f, -0.006f, 0f), Faces, 0.19f, 0.25f),
        [Good.GraveCrown] = On(V(0f, -0.006f, 0f), Faces, 0.2f, 0.26f),
        [Good.FingerInkpot] = On(V(0f, -0.006f, 0f), Faces),
        [Good.Razor] = In(Mug, V(-0.06f, 0.012f, 0f), Quaternion.Euler(0f, 0f, 78f)),
        [Good.Axe] = In(Mug, V(0.02f, 0.02f, 0f), Quaternion.Euler(0f, 0f, 104f), 0.24f, 0.3f, 0.44f),
        [Good.Urn] = On(V(0f, -0.006f, 0f), Faces, 0.22f, 0.3f, 0.44f),
        [Good.Sceptre] = In(Mug, V(0.02f, 0.02f, 0f), Quaternion.Euler(0f, 0f, 104f), 0.24f, 0.28f, 0.44f),
        [Good.Cane] = In(Mug, V(0.2f, 0.03f, 0f), Quaternion.Euler(0f, 0f, 96f), 0.22f, 0.24f),
        [Good.Portrait] = On(V(0f, -0.006f, 0f), Faces),
        [Good.Wig] = On(V(0f, -0.006f, 0f), Faces, 0.22f, 0.3f, 0.44f),
        [Good.Lantern] = In(Over, V(0f, 0.226f, 0f), Faces, 0.22f, 0.15f, 0.42f),
        [Good.Spectacles] = On(V(0f, -0.006f, 0f), Faces, 0.17f, 0.2f, 0.38f),
        [Good.Paintbox] = On(V(0f, -0.006f, 0f), Faces),
        [Good.Gavel] = On(V(0.04f, -0.006f, 0f), Faces),
        [Good.Perfume] = On(V(0f, -0.006f, 0f), Faces),
        [Good.Cogwheel] = On(V(0f, -0.006f, 0f), Faces, 0.2f, 0.24f),
        [Good.Mortar] = On(V(0f, -0.006f, 0f), Faces),
        [Good.Signet] = On(V(0f, -0.006f, 0f), Faces, 0.17f, 0.2f, 0.38f),
        [Good.Medal] = On(V(0f, -0.006f, 0f), Faces, 0.17f, 0.2f, 0.38f),
        [Good.BabyShoe] = On(V(0f, -0.006f, 0f), Faces, 0.18f, 0.22f, 0.4f),
        [Good.GoldOrange] = On(V(0f, -0.006f, 0f), Faces, 0.2f, 0.26f),
        [Good.Collar] = On(V(0f, -0.006f, 0f), Faces, 0.22f, 0.3f, 0.44f),
        [Good.Violin] = On(V(0f, -0.006f, 0f), Faces, 0.22f, 0.3f, 0.44f),
        [Good.Rope] = In(Mug, V(0f, 0.03f, 0.13f), Quaternion.LookRotation(V(0f, 1f, 0f), V(0.35f, 0f, -1f)), 0.23f, 0.15f, 0.42f),
        [Good.Bell] = In(Mug, V(0f, 0.125f, 0f), Faces, 0.2f, 0.09f),
        [Good.Wedge] = In(Mug, V(0f, 0.018f, -0.03f), Quaternion.Euler(-70f, 0f, 0f)),
        [Good.Mouse] = On(V(0f, 0.004f, 0f), Faces, 0.18f, 0.22f, 0.4f),
        [Good.Yarn] = On(V(0f, 0.002f, 0f), Faces, 0.18f, 0.24f, 0.4f),
        [Good.Chalk] = In(Ahead, V(0f, 0.006f, -0.03f), Quaternion.Euler(-12f, 4f, 0f), 0.19f, 0.2f, 0.36f),
        [Good.LonelyHeart] = In(Mug, V(0f, 0.055f, 0f), Faces, 0.2f, 0.22f),
        [Good.Tonic] = In(Mug, V(0f, 0.045f, 0f), Faces),
        [Good.SoulWick] = In(Mug, V(0f, 0.022f, 0f), Quaternion.Euler(-80f, 0f, 0f)),
        [Good.GoldTooth] = In(Mug, V(0f, 0.012f, 0.02f), Quaternion.Euler(-80f, 0f, 0f)),
        [Good.Brew] = On(V(0f, -0.004f, 0f), Quaternion.identity),
        // Its face to the eyes, as one looks at a compass.
        [Good.Compass] = new Grip { Place = V(0.1f, -0.15f, 0.34f), At = V(0f, -0.003f, -0.008f), Hand = Leans * Tray, Thing = Leans, IsOpen = true },
        [Good.Salt] = On(V(0f, -0.004f, 0f), Faces),
        [Good.ToadSweat] = In(Mug, V(0f, 0.135f, 0f), Faces),
        [Good.ColdMoon] = In(Mug, V(0f, 0.085f, 0f), Faces),
        [Good.WidowsBlush] = In(Mug, V(0f, 0.125f, 0f), Faces),
        [Good.Nightshade] = In(Mug, V(0f, 0.07f, 0f), Faces, 0.2f, 0.26f),
        [Good.Thistle] = In(Mug, V(0f, 0.07f, 0f), Faces, 0.2f, 0.26f),
        [Good.Knuckles] = In(Mug, V(0f, 0.09f, 0f), Faces),
        [Good.Tail] = In(Mug, V(0f, 0.045f, 0f), Faces, 0.2f, 0.24f),
        [Good.GreenShroom] = In(Mug, V(0f, 0.03f, 0f), Faces),
        [Good.BlueShroom] = In(Mug, V(0f, 0.035f, 0f), Faces),
        [Good.RedShroom] = In(Mug, V(0f, 0.025f, 0f), Faces),
        [Good.Torch] = In(Ahead, V(0f, 0.034f, -0.05f), Quaternion.Euler(8f, 6f, 0f), 0.2f, 0.25f, 0.34f),
        [Good.Goggles] = In(Mug, V(0f, 0.02f, -0.11f), Quaternion.LookRotation(V(0f, 1f, 0f), Vector3.back)),
        [Good.Horn] = In(Ahead, V(0f, 0.05f, -0.07f), Quaternion.Euler(12f, 10f, 0f), 0.2f, 0.25f, 0.34f),
        [Good.Broom] = In(Ahead, V(0f, 0.034f, -0.37f), Quaternion.identity),
        [Good.Dynamite] = In(Mug, V(0f, 0.047f, 0f), Quaternion.Euler(-80f, 0f, 0f)),
        [Good.Spell] = In(Mug, V(0f, 0f, -0.1f), Quaternion.Euler(-80f, 0f, 0f)),
        [Good.Welder] = In(Over, V(0f, 0.33f, -0.02f), Quaternion.identity, 0.24f, 0.17f, 0.42f),
        [Good.Crowbar] = In(Ahead, V(0f, 0.012f, -0.2f), Quaternion.Euler(-40f, 4f, 0f), 0.2f, 0.25f, 0.34f),
    };

    static readonly Dictionary<Good, Hug> hugs = new Dictionary<Good, Hug>
    {
        [Good.Skeleton] = new Hug { Under = V(0.14f, 0.47f, -0.12f), Side = V(0.21f, 0.54f, -0.1f), Turn = 0f, Top = 0.78f, Aside = 0.36f },
        [Good.GoldChair] = new Hug { Under = V(0.17f, 0.4f, -0.2f), Side = V(0.25f, 0.45f, -0.2f), Turn = 0f, Top = 1f },
        [Good.GoldClock] = new Hug { Under = V(0.13f, 0.6f, -0.09f), Side = V(0.125f, 0.62f, -0.06f), Turn = 180f, Top = 1.15f, Aside = 0.14f },
        [Good.Bust] = new Hug { Under = V(0.08f, 0f, -0.08f), Side = V(0.105f, 0.02f, -0.03f), Turn = 180f, Top = 0.44f, Aside = 0.28f },
        [Good.Brain] = new Hug { Under = V(0.14f, 0.545f, -0.05f), Side = V(0.172f, 0.59f, -0.05f), Turn = 180f, Top = 0.8f, Aside = 0.2f },
        [Good.Leg] = new Hug { Under = V(0.07f, 0.52f, -0.05f), Side = V(0.115f, 0.6f, -0.05f), Turn = 180f, Top = 0.89f, Aside = 0.1f },
        [Good.GeraldHeart] = new Hug { Under = V(0.12f, 0f, -0.15f), Side = V(0.28f, 0.04f, 0f), Turn = 180f, Top = 0.36f },
        [Good.Behind] = new Hug { Under = V(0.16f, 0.02f, -0.1f), Side = V(0.225f, 0.11f, -0.08f), Turn = 180f, Top = 0.5f },
        [Good.BombPart] = new Hug { Under = V(0.13f, 0.01f, -0.09f), Side = V(0.27f, 0.14f, -0.05f), Turn = 180f, Top = 0.34f },
    };

    // By LuggageKinds.
    static readonly Hug[] cases =
    {
        new Hug { Under = V(0.13f, 0.46f, -0.08f), Side = V(0.15f, 0.5f, -0.05f), Turn = 180f, Top = 1.02f, Aside = 0.16f },
        new Hug { Under = V(0.13f, 0f, -0.1f), Side = V(0.2f, 0.06f, -0.1f), Turn = 180f, Top = 0.36f },
        new Hug { Under = V(0.14f, 0f, -0.08f), Side = V(0.235f, 0.08f, -0.05f), Turn = 180f, Top = 0.36f },
        new Hug { Under = V(0.11f, 0f, -0.1f), Side = V(0.185f, 0.06f, -0.1f), Turn = 180f, Top = 0.52f, Aside = 0.16f },
        new Hug { Under = V(0.2f, 0f, -0.12f), Side = V(0.34f, 0.1f, -0.08f), Turn = 180f, Top = 0.4f },
        new Hug { Under = V(0.15f, 0f, -0.05f), Side = V(0.255f, 0.1f, -0.03f), Turn = 180f, Top = 0.38f },
        new Hug { Under = V(0.15f, 0.42f, -0.08f), Side = V(0.155f, 0.46f, -0.06f), Turn = 180f, Top = 0.95f, Aside = 0.16f },
    };

    static Hug HugOf(LootThing thing, Good what) => what == Good.Proof ? cases[thing.Kind] : hugs[what];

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
            Quaternion held = walker.Gives(1, turn * grip.Hand, !grip.IsOpen) * turn * grip.Thing;
            thing.SetPositionAndRotation(at - held * grip.At, held);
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

    const float Close = 0.06f, Below = 0.14f, Lowest = 0.8f, Nearest = 0.45f;

    // Before the body, its top below what you look at, but never lower than his arms get. What is taller than that is held to the left, so that the middle stays free.
    // Rocks goes from -1 to 1 with the steps, pressed is how far a wall pushes it back.
    public static void Before(Walker walker, LootThing thing, Good what, Bounds size, Vector3 feet, float eye, float radius, Quaternion heading, float rocks, float pressed)
    {
        Hug hug = HugOf(thing, what);
        float low = Mathf.Max(Low(thing, what, eye), walker.Arms[0].Upper.position.y - feet.y - walker.ArmLength * Lowest - (hug.Under.y + hug.Side.y) / 2f);
        Quaternion turn = heading * Quaternion.Euler(-4f, 0f, rocks * 2.5f) * Quaternion.Euler(0f, hug.Turn, 0f);
        Vector3 ahead = heading * Vector3.forward, place = feet + heading * new Vector3(rocks * 0.02f - hug.Aside, 0f, Far(radius, size) - pressed) + Vector3.up * (low + Mathf.Abs(rocks) * 0.02f);
        thing.transform.SetPositionAndRotation(place - turn * new Vector3(size.center.x, 0f, size.center.z), turn);
        // Short arms take it closer, as far as the body lets them.
        thing.transform.position -= ahead * Mathf.Clamp(Mathf.Max(TooFar(walker, thing.transform, hug, 0), TooFar(walker, thing.transform, hug, 1)), 0f, Nearest);
        for (int i = 0; i < Tries; i++)
        {
            Vector3 way = Girth.Out(walker, thing.transform, size);
            float deep = way.magnitude;
            if (deep < 0.001f) return;
            thing.transform.position += ahead * (deep / Mathf.Max(0.3f, Vector3.Dot(way, ahead) / deep));
        }
    }

    // Both hands on it, wherever it is by now.
    public static void Clasp(Walker walker, LootThing thing, Good what)
    {
        Hug hug = HugOf(thing, what);
        Quaternion level = Level(thing.transform, hug);
        for (int i = 0; i < 2; i++)
        {
            float slant = Slant(walker, thing.transform, hug, i) * Mathf.Deg2Rad, side = i == 0 ? -1f : 1f;
            Vector3 palm = level * V(-side * Mathf.Sin(slant), Mathf.Cos(slant), 0f), thumb = V(side * Mathf.Cos(slant), Mathf.Sin(slant), 0f);
            walker.Has(i, Within(walker, i, On(walker, thing.transform, hug, i) - palm * Skin, level * Vector3.back), level * Quaternion.LookRotation(thumb, V(0f, -0.1f, -1f)), false);
        }
    }

    const float Skin = 0.012f, Reaches = 0.93f, Slides = 0.3f;

    static Quaternion Level(Transform thing, Hug hug) => thing.rotation * Quaternion.Euler(0f, -hug.Turn, 0f);

    static Vector3 Hand(Transform thing, Hug hug, int hand, float aside)
    {
        Vector3 at = Vector3.Lerp(hug.Under, hug.Side, aside);
        return thing.position + Level(thing, hug) * V(hand == 0 ? -at.x : at.x, at.y, at.z);
    }

    // Of the palm, in degrees: 0 is flat under it when the lower arm is level, 90 at the side of it when the arm hangs down. So the wrist stays straight.
    static float Slant(Walker walker, Transform thing, Hug hug, int hand)
    {
        Vector3 elbow = walker.Arms[hand].Upper.position + Vector3.down * (walker.Arms[hand].Lower.localPosition.magnitude * 0.9f);
        Vector3 along = (Quaternion.Inverse(Level(thing, hug)) * (Hand(thing, hug, hand, 0.5f) - elbow)).normalized;
        return Mathf.Atan2(Mathf.Abs(along.y), Mathf.Abs(along.x) + 0.25f) * Mathf.Rad2Deg;
    }

    static Vector3 On(Walker walker, Transform thing, Hug hug, int hand)
    {
        float aside = Mathf.Sin(Slant(walker, thing, hug, hand) * Mathf.Deg2Rad);
        return Hand(thing, hug, hand, aside * aside);
    }

    static float TooFar(Walker walker, Transform thing, Hug hug, int hand) => (On(walker, thing, hug, hand) - walker.Arms[hand].Upper.position).magnitude - walker.ArmLength * Reaches;

    // What is too far for this arm it holds nearer to himself.
    static Vector3 Within(Walker walker, int hand, Vector3 at, Vector3 nearer)
    {
        Vector3 from = at - walker.Arms[hand].Upper.position;
        float reach = walker.ArmLength * Reaches, along = -Vector3.Dot(from, nearer), round = along * along - from.sqrMagnitude + reach * reach;
        return from.magnitude <= reach ? at : at + nearer * Mathf.Clamp(along - Mathf.Sqrt(Mathf.Max(0f, round)), 0f, Slides);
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
    public static float Low(LootThing thing, Good what, float eye) => Mathf.Max(0.1f, eye - Below - HugOf(thing, what).Top);

    // To its middle. Closer than this one does not see his own hands.
    public static float Far(float radius, Bounds size) => Mathf.Max(radius, 0.32f) + Close + size.extents.z;
}
