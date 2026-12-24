# Clip: nothing goes through each other. Changes to existing files

Goes after everything in parts2.txt.

## 1. What is carried stays out of the body, and hands lie on it

## Assets/Scripts/Night/Grips.cs

OLD
```
        public Vector3 At;
        public float Turn, Top, Aside;
```
NEW
```
        // The outside of it from below to above: half as wide, how high, and where the side of whoever holds it ends.
        public Vector3[] Sides;
        // High is where the hands are, Deep how far from that end.
        public float High, Deep, Turn, Top, Aside;
```

OLD
```
    // Held in both arms: where one hand is, the other one is opposite. What
```
NEW
```
    // Held in both arms, a hand on both sides. What
```

OLD
```
        [Good.Skeleton] = new Hug { At = V(0.17f, 0.7f, -0.05f), Turn = 0f, Top = 0.78f, Aside = 0.2f },
        [Good.GoldChair] = new Hug { At = V(0.225f, 0.92f, -0.26f), Turn = 0f, Top = 1f },
        [Good.GoldClock] = new Hug { At = V(0.17f, 1.06f, 0.08f), Turn = 180f, Top = 1.15f, Aside = 0.16f },
        [Good.Bust] = new Hug { At = V(0.165f, 0.22f, 0.03f), Turn = 180f, Top = 0.32f, Aside = 0.2f },
```
NEW
```
        [Good.Skeleton] = new Hug { Sides = new[] { V(0.25f, 0.4f, -0.12f), V(0.222f, 0.52f, -0.12f), V(0.212f, 0.68f, -0.1f) }, High = 0.66f, Deep = 0.05f, Turn = 0f, Top = 0.78f, Aside = 0.2f },
        [Good.GoldChair] = new Hug { Sides = new[] { V(0.242f, 0.5f, -0.25f), V(0.242f, 0.8f, -0.268f), V(0.25f, 0.9f, -0.277f), V(0.262f, 0.96f, -0.285f) }, High = 0.92f, Deep = 0.03f, Turn = 0f, Top = 1f },
        [Good.GoldClock] = new Hug { Sides = new[] { V(0.165f, 0.12f, 0.118f), V(0.165f, 0.28f, 0.118f), V(0.122f, 0.38f, 0.085f), V(0.122f, 0.72f, 0.085f), V(0.172f, 0.87f, 0.115f), V(0.172f, 1.07f, 0.115f) }, High = 1.04f, Deep = 0.06f, Turn = 180f, Top = 1.15f, Aside = 0.16f },
        [Good.Bust] = new Hug { Sides = new[] { V(0.163f, 0.12f, 0.06f), V(0.18f, 0.19f, 0.06f), V(0.173f, 0.23f, 0.06f) }, High = 0.2f, Deep = 0.03f, Turn = 180f, Top = 0.32f, Aside = 0.2f },
```

OLD
```
    // Low right in the view. Swing is how a broom stands on top of that.
```
NEW
```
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
```

OLD
```
        Vector3 at = walker.Has(1, eye + view * grip.Place, turn * grip.Hand, !grip.IsOpen);
        thing.SetPositionAndRotation(at - turn * grip.Thing * grip.At, turn * grip.Thing);
```
NEW
```
        Put(walker, thing, what, eye + view * grip.Place, turn);
```

OLD
```
        Vector3 at = walker.Has(1, walker.Arms[1].Upper.position + reach * from, turn * grip.Hand, !grip.IsOpen);
        thing.SetPositionAndRotation(at - turn * grip.Thing * grip.At, turn * grip.Thing);
```
NEW
```
        Put(walker, thing, what, walker.Arms[1].Upper.position + reach * from, turn);
```

OLD
```
        Vector3 on = thing.TransformPoint(hug.At), other = thing.TransformPoint(V(-hug.At.x, hug.At.y, hug.At.z));
        if (Vector3.Dot(on - other, heading * Vector3.right) < 0f) (on, other) = (other, on);
        // Whoever crouches takes it lower.
        (on.y, other.y) = (Mathf.Min(on.y, walker.Arms[1].Upper.position.y + AboveShoulder), Mathf.Min(other.y, walker.Arms[0].Upper.position.y + AboveShoulder));
        walker.Has(0, other, heading * Quaternion.LookRotation(V(0.12f, 1f, 0.1f), V(-0.35f, 0f, -1f)), false);
        walker.Has(1, on, heading * Mug, false);
    }
```
NEW
```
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
```

OLD
```
        [Good.Crow] = On(Vector3.zero, Faces),
```
NEW
```
        [Good.Crow] = On(V(0f, -0.01f, 0f), Faces),
```

OLD
```
        [Good.MusicBox] = On(Vector3.zero,
```
NEW
```
        [Good.MusicBox] = On(V(0f, -0.008f, 0f),
```

OLD
```
        [Good.Helmet] = On(Vector3.zero,
```
NEW
```
        [Good.Helmet] = On(V(0f, -0.042f, 0.045f),
```

OLD
```
        [Good.EyeJar] = On(Vector3.zero, Faces),
```
NEW
```
        [Good.EyeJar] = On(V(0f, -0.01f, 0f), Faces),
```

OLD
```
V(0f, 0.034f, -0.05f), Quaternion.Euler(-4f, -6f, 0f)),
```
NEW
```
V(0f, 0.034f, -0.05f), Quaternion.Euler(8f, 6f, 0f)),
```

OLD
```
V(0f, 0.05f, -0.03f), Quaternion.Euler(-10f, -8f, 0f)),
```
NEW
```
V(0f, 0.05f, -0.07f), Quaternion.Euler(12f, 10f, 0f)),
```

OLD
```
V(0f, 0.012f, -0.15f), Quaternion.Euler(-35f, -10f, 0f)),
```
NEW
```
V(0f, 0.012f, -0.2f), Quaternion.Euler(-40f, 4f, 0f)),
```

OLD
```
        Quaternion turn = view * swing;
```
NEW
```
        // What does not point stays nearly level, or its underside goes into him when he looks down.
        Quaternion turn = (Points(what) ? view : Quaternion.Euler(Mathf.Clamp(Mathf.DeltaAngle(0f, view.eulerAngles.x), -40f, 25f), view.eulerAngles.y, 0f)) * swing;
```

OLD
```
what is Good.Torch or Good.Horn or Good.Broom or Good.Crowbar;
```
NEW
```
what is Good.Torch or Good.Horn or Good.Crowbar;
```

## Assets/Scripts/Night/Embrace.cs

OLD
```
FurthestLag = 22f
```
NEW
```
FurthestLag = 10f
```

## Assets/Scripts/OwnBody.cs

OLD
```
    const float Loose = 50f, Furthest = 80f;
```
NEW
```
    const float Loose = 50f, Furthest = 80f, LooseHolding = 20f, LooseLaden = 12f, Further = 10f;
```

OLD
```
        going = Vector3.Lerp(going, new Vector3(moved.x, 0f, moved.z), 1f - Mathf.Exp(-12f * delta));
        last = place;
```
NEW
```
        going = Vector3.Lerp(going, new Vector3(moved.x, 0f, moved.z), 1f - Mathf.Exp(-12f * delta));
        last = place;
        // What he carries goes along with the view, so the body does too.
        bool isHolding = Gait.IsHolding || Gait.CaseHigh > 0f;
        float loose = Gait.Load > 0f ? LooseLaden : isHolding ? LooseHolding : Loose, furthest = loose < Loose ? loose + Further : Furthest;
```

OLD
```
Mathf.Clamp(across, -Loose, Loose);
```
NEW
```
Mathf.Clamp(across, -loose, loose);
```

OLD
```
(isTurning ? 6f : Loose);
```
NEW
```
(isTurning ? 6f : loose);
```

OLD
```
Mathf.DeltaAngle(turn, view), -Furthest, Furthest);
```
NEW
```
Mathf.DeltaAngle(turn, view), -furthest, furthest);
```

## Assets/Scripts/Gait.cs

OLD
```
place = shoulder - transform.right * (Aside - Mathf.Abs(Walker.Arms[0].Upper.localPosition.x))
```
NEW
```
place = shoulder - transform.right * (Mathf.Max(Aside, Girth.LeftLeg(Walker) + HalfCase) - Mathf.Max(0f, -transform.InverseTransformPoint(shoulder).x))
```

OLD
```
    const float Aside = 0.26f;
```
NEW
```
    const float Aside = 0.26f, HalfCase = 0.12f;
```

## 2. Whoever is tied lies on the bed, and the ropes lie on him

## Assets/Scripts/Night/TiedPoses.cs

OLD
```
            Quaternion lies = Tied.Heads[i].rotation * Quaternion.Euler(Slope - 90f, 0f, 0f);
            Vector3 neck = Tied.Heads[i].position + Vector3.up * (NightTied.EyesHigh - Behind);
            Walkers[i].transform.SetPositionAndRotation(neck - lies * Vector3.up * Crew.Now.Bodies[i].EyeHeight, lies);
```
NEW
```
            TiedBody.Lie(Walkers[i], Tied.Heads[i], Crew.Now.Bodies[i].EyeHeight);
```

OLD
```
    // From the eyes to the middle of the body, and the feet lie lower than the head on its pillow: in degrees.
    const float Behind = 0.12f, Slope = 3f, Begins = 4f;
```
NEW
```
    const float Begins = 4f;
```

## Assets/Editor/Models/BedroomNight.cs

OLD
```
        Single("Night ropes 0", m => m.Part("Ropes", null, Vector3.zero, Ropes(0.44f, new[] { -0.1f, 0.12f, 0.4f, 0.66f }, new[] { 0.43f, 0.46f, 0.27f, 0.19f }))),
        Single("Night ropes 1", m => m.Part("Ropes", null, Vector3.zero, Ropes(0.23f, new[] { -0.1f, 0.12f, 0.42f, 0.78f }, new[] { 0.28f, 0.29f, 0.25f, 0.16f }))),
        Single("Night ropes 2", m => m.Part("Ropes", null, Vector3.zero, Ropes(0.26f, new[] { -0.1f, 0.08f, 0.3f, 0.52f }, new[] { 0.27f, 0.37f, 0.24f, 0.18f }))),
        Single("Night ropes 3", m => m.Part("Ropes", null, Vector3.zero, Ropes(0.44f, new[] { -0.1f, 0.12f, 0.42f, 0.78f }, new[] { 0.33f, 0.27f, 0.29f, 0.14f }))),
```
NEW
```
        Single("Night ropes 0", m => m.Part("Ropes", null, Vector3.zero, BedRopes.Of(0, Rope, RopeEnd))),
        Single("Night ropes 1", m => m.Part("Ropes", null, Vector3.zero, BedRopes.Of(1, Rope, RopeEnd))),
        Single("Night ropes 2", m => m.Part("Ropes", null, Vector3.zero, BedRopes.Of(2, Rope, RopeEnd))),
        Single("Night ropes 3", m => m.Part("Ropes", null, Vector3.zero, BedRopes.Of(3, Rope, RopeEnd))),
```

OLD
```
    // Four times over whoever lies there. Origin on the blanket below the chest, the feet along +z.
    static Sculpt Ropes(float half, float[] at, float[] highs)
    {
        var s = new Sculpt();
        Vector3 Over(float t, float high, float z, float lean) { float a = t * Mathf.PI; return V(-half * Mathf.Cos(a) * (1f + 0.04f * Mathf.Sin(a * 3f)), high * Mathf.Pow(Mathf.Max(0f, Mathf.Sin(a)), 0.7f) - 0.02f, z + lean * (t - 0.5f)); }
        float[] leans = { 0.06f, -0.08f, 0.09f, -0.06f };
        for (int i = 0; i < at.Length; i++)
        {
            float z = at[i], lean = leans[i], high = highs[i] + 0.02f;
            // Twice around the chest and the belly.
            for (int turn = 0; turn < (i < 2 ? 2 : 1); turn++)
                Lean.Cord(s, Rope, Enumerable.Range(0, 11).Select(k => Over(k / 10f, high, z + turn * 0.026f, lean * (turn == 0 ? 1f : 0.8f))).ToArray(), _ => 0.013f, 5);
        }
        // The knot, on the belly.
        Vector3 knot = V(0.02f, highs[1] + 0.015f, at[1] + 0.01f);
        for (int i = 0; i < 3; i++) Lean.Cord(s, Rope, Enumerable.Range(0, 8).Select(k => knot + Quaternion.Euler(R(-40f, 40f), i * 62f, R(-30f, 30f)) * V(Mathf.Cos(k * Mathf.PI / 3.5f) * 0.03f, Mathf.Sin(k * Mathf.PI / 3.5f) * 0.024f, 0f)).ToArray(), _ => 0.012f, 4);
        foreach (float side in Sides)
        {
            Vector3 end = knot + V(side * 0.11f, -0.03f, 0.09f);
            Lean.Cord(s, Rope, new[] { knot, knot + V(side * 0.05f, 0.025f, 0.03f), end, end + V(side * 0.008f, -0.003f, 0.007f) }, t => t > 0.99f ? 0f : 0.011f, 4);
            for (int i = 0; i < 2; i++) Lean.Cord(s, RopeEnd, 0.004f, 3, end, end + V(side * 0.03f + R(-0.015f, 0.015f), -0.012f + R(-0.01f, 0.01f), 0.025f + R(-0.015f, 0.015f)));
        }
        return s;
    }
```
NEW
```
```

## Assets/Scripts/Night/Seen.cs: the ropes are tight, so there is less room to move

OLD
```
        body.transform.rotation *= Quaternion.Euler(0f, Mathf.Sin(time * 7f) * 9f * much, Mathf.Sin(time * 5.3f) * 2.5f * much);
```
NEW
```
        body.transform.rotation *= Quaternion.Euler(0f, Mathf.Sin(time * 7f) * 2.5f * much, Mathf.Sin(time * 5.3f) * 1f * much);
```

OLD
```
            body.Legs[i].Upper.localRotation *= Quaternion.Euler(-14f * knee, 0f, 0f);
```
NEW
```
            body.Legs[i].Upper.localRotation *= Quaternion.Euler(-3f * knee, 0f, 0f);
```

OLD
```
            body.Legs[i].Lower.localRotation *= Quaternion.Euler(30f * knee, 0f, 0f);
```
NEW
```
            body.Legs[i].Lower.localRotation *= Quaternion.Euler(5f * knee, 0f, 0f);
```

OLD
```
            body.Arms[i].Lower.localRotation *= Quaternion.Euler(-12f * much, 0f, 0f);
```
NEW
```

```

OLD
```
            body.Arms[i].End.localRotation *= Quaternion.Euler(Mathf.Sin(time * 15f + i) * 30f * much, 0f, 0f);
```
NEW
```
            body.Arms[i].End.localRotation *= Quaternion.Euler(-Mathf.Abs(Mathf.Sin(time * 7.5f + i)) * 35f * much, 0f, 0f);
```

## 3. Whoever is dragged lies on the floor and not in it

## Assets/Scripts/Night/DragPose.cs

OLD
```
    const float BackHigh = 0.13f, HeldHigh
```
NEW
```
    const float OffFloor = 0.02f, HeldHigh
```

OLD
```
up = HeldHigh - BackHigh;
```
NEW
```
up = HeldHigh - Girth.Back(body) - OffFloor;
```

OLD
```
Vector3.up * BackHigh, Quaternion
```
NEW
```
Vector3.up * (Girth.Back(body) + OffFloor), Quaternion
```

OLD
```
Vector3.up * (0.06f + 0.28f * up)
```
NEW
```
Vector3.up * (0.085f + 0.28f * up)
```
