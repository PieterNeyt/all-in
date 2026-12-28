using System.Linq;
using UnityEngine;
using static Stonework;
using static Ironwork;

// What makes the torture room, the kitchen and the cellar worse: a machine for two, and a few things that somebody left. RoomScaresSetup puts them there.
public static class RoomScares
{
    public const string Machine = "Scare shock machine", Cable = "Scare shock cable", Slippers = "Scare wet slippers", Hoist = "Scare hoist", Bell = "Scare service bell", Hand = "Scare cook hand", Dish = "Scare compliments", Orders = "Scare order rail", Grinder = "Scare meat grinder", Aprons = "Scare aprons", Rocker = "Scare rocking chair", Shackles = "Scare shackles";

    // Of the machine: the middle of its wheel, how far out the handle is, and the middle of its dial.
    public static readonly Vector3 WheelAt = V(0f, 0.68f, 0.2f), DialAt = V(0f, 0.945f, 0.1f);
    public const float HandleOut = 0.155f, HandleHigh = 0.075f, MachineHigh = 0.92f;
    // Of the chair: the middle of the circle that its rockers are a part of.
    public const float RockerRound = 1.05f;
    // Of the rail: where the slips hang and how large they are.
    public static Vector3 SlipAt(int i) => V((i - 1.5f) * 0.27f, -0.03f, 0.022f);
    public static readonly Vector2 SlipSize = H(0.2f, 0.27f);
    const float HoistLong = 5.15f;

    static readonly Paint Case = Paint.Of("#3d2718", 0.4f).With(Pattern.Wood, "#170d07", 1f), Dull = Paint.Of("#5c5a57", 0.5f, 0.65f).With(Pattern.Metal, "#33291f", 3f), Wire = Paint.Of("#8a4f2a", 0.6f, 0.75f), Rubber = Paint.Of("#171516", 0.45f), Dial = Paint.Of("#b9ae93", 0.5f), Ink = Paint.Of("#1a1416", 0.2f), Red = Paint.Of("#7c1822", 0.5f), Leather = Paint.Of("#3f2617", 0.3f).With(Pattern.Leather, "#1a0f09", 4f),
        Cast = Paint.Of("#2b2a2c", 0.4f, 0.45f).With(Pattern.Metal, "#151315", 2f), Dead = Paint.Of("#8a8570", 0.25f).With(Pattern.Skin, "#4a4836", 1f), Nail = Paint.Of("#5a5240", 0.5f), Sleeve = Paint.Of("#8f8876", 0.04f).With(Pattern.Cloth, "#4d4738", 1.4f), Page = Paint.Of("#b8a888", 0.1f), Mince = Paint.Of("#7d2f2b", 0.65f), Fat = Paint.Of("#b89a84", 0.5f), Green = Paint.Of("#3f5a2c", 0.3f), Gold = Paint.Of("#b58a3a", 0.8f, 0.85f),
        Oilcloth = Paint.Of("#5d5a4c", 0.5f), Smeared = Paint.Of("#3a0b0c", 0.6f), Wool = Paint.Of("#3c3540", 0.03f).With(Pattern.Cloth, "#1d1920", 1.6f), Yarn = Paint.Of("#6d1a1f", 0.05f), Oak = Paint.Of("#4a3322", 0.25f).With(Pattern.Wood, "#1d120b", 1f), OldBone = Paint.Of("#9c9276", 0.3f), Rust = Paint.Of("#5b3a2a", 0.3f, 0.35f), Wet = Paint.Of("#0b0908", 0.95f);

    // What only stands or hangs there, by the name of the room. What moves has its place in RoomScaresSetup.
    public static RoomPlan.Spot[] In(string room) => room switch
    {
        "TortureRoom" => new[] { new RoomPlan.Spot(Hoist, V(0.8f, 7.4f, -2.4f), 20f) },
        "Kitchen" => new[] { new RoomPlan.Spot(Grinder, V(1.62f, 0f, 4.12f), 180f), new RoomPlan.Spot(Aprons, V(-4.45f, 1.85f, -4.5f), 0f) },
        "Cellar" => new[] { new RoomPlan.Spot(Shackles, V(2.62f, 1.72f, -2.6f), 0f) },
        _ => throw new System.ArgumentException("Nothing is made for " + room),
    };

    public static GameObject[] All() => new[] { MachineModel(), CableModel(), SlippersModel(), HoistModel(), BellModel(), HandModel(), DishModel(), OrdersModel(), GrinderModel(), ApronsModel(), RockerModel(), ShacklesModel() };

    static GameObject One(string name, Sculpt s)
    {
        var model = new Model(name);
        model.Part("Part", null, Vector3.zero, s);
        return model.Save();
    }

    static Vector3[] Line(int count, params Vector3[] path) => Curve(count, t => Flesh.Bent(path, t));

    // ---- The torture room

    // Origin on the floor, whoever turns it stands before +z. "Wheel" turns around z, "Needle" around z: 60 is nothing, -60 is all of it.
    static GameObject MachineModel()
    {
        Seed(2801);
        var model = new Model(Machine);
        var s = new Sculpt();
        const float top = 0.9f, half = 0.23f, deep = 0.16f;
        foreach (float x in Sides) foreach (float z in Sides) s.Prism(Case.Times(0.8f), V(x * 0.2f, 0f, z * 0.13f), H(0.017f, 0.017f), V(x * 0.2f, 0.5f, z * 0.13f), H(0.025f, 0.025f));
        s.Box(Case.Times(0.7f), V(0f, 0.16f, 0f), V(0.2f, 0.01f, 0.13f), 0.004f, null, 1);
        s.Box(Case, V(0f, 0.68f, 0f), V(half, 0.2f, deep), 0.012f, null, 1);
        s.Box(Case.Times(1.15f), V(0f, top - 0.01f, 0f), V(half + 0.025f, 0.014f, deep + 0.025f), 0.008f, null, 2);
        // The jars below it hold what the wheel makes.
        foreach (float x in Sides)
        {
            s.Lathe(Paint.Of("#2f3a34", 0.9f), V(x * 0.09f, 0.17f, 0f), Vector3.up, 14, H(0f, 0f), H(0.06f, 0f), H(0.06f, 0.17f), H(0.04f, 0.2f), H(0.04f, 0.22f), H(0f, 0.22f));
            s.Lathe(Dull, V(x * 0.09f, 0.18f, 0f), Vector3.up, 14, H(0.0625f, 0f), H(0.0625f, 0.1f), H(0.06f, 0.102f));
            Lean.Cord(s, Wire, 0.005f, 5, V(x * 0.09f, 0.39f, 0f), V(x * 0.09f, 0.49f, 0f));
        }
        // The coil and its two terminals.
        foreach (float x in Sides) s.Lathe(Rubber, V(x * 0.14f - 0.009f, 0.985f, -0.07f), Vector3.right, 18, H(0f, 0f), H(0.078f, 0f), H(0.078f, 0.018f), H(0f, 0.018f));
        s.Lathe(Wire, V(-0.13f, 0.985f, -0.07f), Vector3.right, 18, Enumerable.Range(0, 27).Select(i => H(i % 2 == 0 ? 0.059f : 0.065f, i * 0.01f)).ToArray());
        foreach (float x in Sides)
        {
            Lean.Cord(s, Brass, 0.007f, 6, V(x * 0.14f, 1.06f, -0.07f), V(x * 0.14f, 1.15f, -0.07f), V(x * 0.055f, 1.2f, -0.07f));
            DrugParts.Egg(s, Brass, V(x * 0.04f, 1.208f, -0.07f), Vector3.one * 0.022f, null, 6, 10);
        }
        // The dial leans towards whoever turns.
        Quaternion lean = Quaternion.Euler(-35f, 0f, 0f);
        s.Box(Case.Times(1.1f), DialAt - lean * V(0f, 0f, 0.035f) - V(0f, 0.012f, 0f), V(0.085f, 0.06f, 0.03f), 0.01f, lean, 1);
        s.Lathe(Brass, DialAt - lean * V(0f, 0f, 0.008f), lean * Vector3.forward, 24, H(0.074f, 0f), H(0.074f, 0.014f), H(0.064f, 0.014f), H(0.062f, 0.006f));
        s.Lathe(Dial, DialAt - lean * V(0f, 0f, 0.002f), lean * Vector3.forward, 24, H(0.064f, 0f), H(0f, 0.0002f));
        for (int i = 0; i <= 6; i++)
        {
            Vector3 way = lean * Quaternion.Euler(0f, 0f, 60f - i * 20f) * Vector3.up;
            Lean.Stroke(s, i > 3 ? Red : Ink, DialAt + way * 0.04f, DialAt + way * 0.056f, lean * Vector3.forward, i > 3 ? 0.004f : 0.0022f);
        }
        // Read by whoever sits.
        s.Box(Brass, V(0f, 0.74f, -deep - 0.004f), V(0.15f, 0.045f, 0.004f), 0.002f, null, 1);
        Write(s, Ink, "RELAX", V(0f, 0.74f, -deep - 0.009f), Vector3.back, Vector3.up, 0.05f, 0.0035f);
        foreach (float x in Sides) Lean.Head(s, Dull, V(x * 0.137f, 0.74f, -deep - 0.008f), Vector3.back, 0.007f, 0.004f);
        Smear(s, Dried, new[] { V(-0.12f, 0.8f, deep + 0.0015f), V(-0.14f, 0.7f, deep + 0.0015f), V(-0.13f, 0.6f, deep + 0.0015f) }, 0.016f);
        model.Part("Case", null, Vector3.zero, s);

        var wheel = new Sculpt();
        Ring(wheel, Cast, Vector3.zero, Vector3.forward, Vector3.right, HandleOut, HandleOut, 0.012f, 28, 7);
        for (int i = 0; i < 4; i++) Lean.Cord(wheel, Cast, 0.009f, 6, Vector3.zero, Quaternion.Euler(0f, 0f, i * 90f) * V(HandleOut, 0f, 0f));
        wheel.Lathe(Brass, V(0f, 0f, -0.045f), Vector3.forward, 14, H(0.022f, 0f), H(0.022f, 0.06f), H(0.012f, 0.066f), H(0f, 0.066f));
        wheel.Lathe(Case.Times(1.5f), V(HandleOut, 0f, 0.008f), Vector3.forward, 10, H(0f, 0f), H(0.011f, 0f), H(0.016f, 0.04f), H(0.015f, 0.09f), H(0.018f, 0.115f), H(0f, 0.122f));
        model.Part("Wheel", null, WheelAt, wheel);

        var needle = new Sculpt();
        Lean.Stroke(needle, Red, V(0f, -0.012f, 0f), V(0f, 0.05f, 0f), Vector3.forward, 0.0026f);
        needle.Lathe(Brass, Vector3.zero, Vector3.forward, 8, H(0.008f, 0f), H(0f, 0.004f));
        model.Part("Needle", model.Joint("Dial", null, DialAt + lean * V(0f, 0f, 0.003f), lean), Vector3.zero, needle, Quaternion.Euler(0f, 0f, 60f));
        return model.Save();
    }

    // In places of the treatment chair: over the floor from the machine, and up its back to the iron.
    static GameObject CableModel()
    {
        var s = new Sculpt();
        Lean.Cord(s, Rubber, Line(30, V(-0.86f, 0.3f, 0.42f), V(-0.8f, 0.02f, 0.28f), V(-0.62f, 0.013f, -0.1f), V(-0.42f, 0.013f, 0.02f), V(-0.24f, 0.05f, -0.4f), V(-0.1f, 0.4f, -0.45f), V(-0.1f, 0.81f, -0.57f), V(-0.1f, 1.21f, -0.78f), V(-0.13f, 1.4f, -0.62f)), _ => 0.011f, 6);
        // It was mended by somebody in a hurry.
        Lean.Cord(s, Page, new[] { V(-0.108f, 0.6f, -0.5f), V(-0.098f, 0.7f, -0.535f) }, _ => 0.0145f, 7);
        return One(Cable, s);
    }

    // The toes along +z. They never dry.
    static GameObject SlippersModel()
    {
        Seed(2803);
        var s = new Sculpt();
        foreach (float side in Sides) ComfortRoom.PutSlipper(s, V(side * 0.075f, 0.003f, 0f), side * 5f, false);
        s.Shade(0, (at, n, color) => color * (at.y < 0.03f ? 0.45f : 0.7f));
        foreach (float side in Sides) Puddle(s, Wet, V(side * 0.07f, 0.002f, -0.02f), 0.1f, 1.5f);
        return One(Slippers, s);
    }

    // Origin at the ceiling. A pulley and a harness for somebody who hangs over the drain; its lowest strap is above every head.
    static GameObject HoistModel()
    {
        Seed(2804);
        var s = new Sculpt();
        s.Box(Cast, V(0f, -0.02f, 0f), V(0.14f, 0.02f, 0.07f), 0.01f, null, 1);
        foreach (float x in Sides) s.Box(Cast, V(x * 0.045f, -0.13f, 0f), V(0.008f, 0.11f, 0.045f), 0.004f, null, 1);
        s.Lathe(Oak, V(-0.03f, -0.17f, 0f), Vector3.right, 16, H(0f, 0f), H(0.08f, 0f), H(0.06f, 0.02f), H(0.06f, 0.04f), H(0.08f, 0.06f), H(0f, 0.06f));
        const float bar = -HoistLong + 0.86f;
        foreach (float z in Sides) Lean.Cord(s, Dull, 0.006f, 4, V(0f, -0.17f, z * 0.07f), V(0f, bar + 0.3f, z * 0.02f));
        s.Lathe(Cast, V(0f, bar + 0.14f, 0f), Vector3.up, 10, H(0f, 0f), H(0.03f, 0.01f), H(0.045f, 0.06f), H(0.045f, 0.15f), H(0.02f, 0.19f), H(0f, 0.19f));
        s.Tube(Dull, Curve(12, t => V(Mathf.Sin(t * 4.4f) * 0.045f, bar + 0.09f + Mathf.Cos(t * 4.4f) * 0.045f, 0f)), t => 0.012f - 0.006f * t, 7);
        // The bar, and what hangs of it: two loops for the arms, a belt, and two for the legs.
        s.Tube(Oak, 0.021f, 9, V(-0.34f, bar, 0f), V(0.34f, bar, 0f));
        foreach (float x in Sides)
        {
            Hoop(s, Cast, V(x * 0.3f, bar, 0f), Vector3.right, 0.024f, 0.006f, 10, 5);
            Strap(s, V(x * 0.3f, bar, 0f), V(x * 0.27f, bar - 0.24f, 0.01f));
            Belt(s, V(x * 0.19f, bar - 0.36f, 0f), V(1f, 0.25f * x, 0f), 0.075f, 0.13f);
            Strap(s, V(x * 0.2f, bar - 0.49f, 0f), V(x * 0.13f, bar - 0.6f, 0f));
            Belt(s, V(x * 0.1f, bar - 0.74f, 0.02f), V(0.1f * x, 1f, 0.25f), 0.085f, 0.1f);
        }
        Belt(s, V(0f, bar - 0.55f, 0f), Vector3.up, 0.17f, 0.12f);
        s.Box(Brass, V(0f, bar - 0.55f, 0.125f), V(0.026f, 0.03f, 0.006f), 0.003f, null, 1);
        // It was full not long ago.
        s.Shade(0, (at, n, color) => at.y > bar - 0.1f ? color : Color.Lerp(color, Smeared.Color, 0.75f * Mathf.SmoothStep(0f, 1f, Field(at, 0.12f, 415) * 1.6f - 0.4f)));
        return One(Hoist, s);
    }

    static void Strap(Sculpt s, Vector3 from, Vector3 to) => s.Beam(Leather, from, to, 0.02f, 0.004f);

    // Flat leather, bent around what is not in it.
    static void Belt(Sculpt s, Vector3 middle, Vector3 axis, float along, float across)
    {
        Quaternion turn = Quaternion.LookRotation(axis.normalized, Mathf.Abs(axis.normalized.y) > 0.9f ? Vector3.forward : Vector3.up);
        foreach (float side in Sides)
            s.Sheet(side > 0f ? Leather : Leather.Times(0.6f), (r, c) =>
            {
                float a = (side > 0f ? c : 1f - c) * 2f * Mathf.PI;
                Vector3 way = V(Mathf.Cos(a), Mathf.Sin(a), 0f);
                return (middle + turn * V(way.x * (along + side * 0.002f), way.y * (across + side * 0.002f), (r - 0.5f) * 0.042f), turn * way * side);
            }, 2, 17);
    }

    // ---- The kitchen

    static GameObject BellModel()
    {
        var s = new Sculpt();
        s.Lathe(Cast, Vector3.zero, Vector3.up, 16, H(0.052f, 0f), H(0.052f, 0.007f), H(0.03f, 0.014f));
        s.Lathe(Brass, V(0f, 0.014f, 0f), Vector3.up, 18, H(0.047f, 0f), H(0.049f, 0.004f), H(0.044f, 0.022f), H(0.028f, 0.038f), H(0.008f, 0.044f), H(0.006f, 0.052f), H(0.012f, 0.055f), H(0.01f, 0.062f), H(0f, 0.064f));
        return One(Bell, s);
    }

    // The wrist is the origin, the fingers along +z, the palm down.
    static GameObject HandModel()
    {
        Seed(2805);
        var s = new Sculpt();
        Lean.Cord(s, Dead, Line(5, V(0f, 0.004f, -0.12f), V(0f, 0.006f, -0.05f), V(0f, 0f, 0.012f)), t => Mathf.Lerp(0.03f, 0.021f, t), 9);
        DrugParts.Hand(s, Dead, Vector3.zero, V(0f, -0.12f, 1f), Vector3.down, 0.42f, -1f);
        Flesh.Cord(s, Sleeve, 9, 14, t => V(0.004f * Mathf.Sin(t * 9f), 0.006f, Mathf.Lerp(-0.42f, -0.075f, t)), (t, c) => (0.056f - 0.012f * t) * (1f + 0.07f * Mathf.Sin(c * 6f * Mathf.PI + 5f * t)), Vector3.up, (at, n, t, c) => Color.Lerp(Sleeve.Color, Smeared.Color, 0.8f * Mathf.Clamp01(Field(at, 0.07f, 416) * 2f - 0.8f + 0.5f * t)));
        s.Lathe(Wet, V(0f, 0.006f, -0.08f), Vector3.forward, 12, H(0.044f, 0f), H(0f, 0.001f));
        return One(Hand, s);
    }

    // On the sill, read from +z: a plate with what was ordered, and a card.
    static GameObject DishModel()
    {
        Seed(2806);
        var s = new Sculpt();
        s.Lathe(Enamel, Vector3.zero, Vector3.up, 24, H(0f, 0f), H(0.06f, 0f), H(0.1f, 0.013f), H(0.101f, 0.017f), H(0.062f, 0.005f), H(0f, 0.005f));
        Puddle(s, Blood, V(-0.012f, 0.007f, 0.01f), 0.034f, 1.3f);
        // It has worn that ring for years.
        Vector3[] finger = { V(-0.045f, 0.015f, -0.004f), V(-0.02f, 0.017f, 0f), V(0.002f, 0.02f, 0.003f), V(0.022f, 0.017f, 0.007f), V(0.042f, 0.012f, 0.012f) };
        Lean.Cord(s, Dead, Line(8, finger), t => t > 0.99f ? 0.003f : new[] { 0.0105f, 0.0098f, 0.0085f, 0.0082f, 0.009f, 0.0078f, 0.0074f, 0.0066f, 0.003f }[Mathf.RoundToInt(t * 8f)], 9);
        s.Lathe(Smeared, finger[0], V(-1f, 0f, -0.1f), 9, H(0.0106f, 0f), H(0.004f, 0.002f), H(0f, 0.002f));
        s.Lathe(OldBone, finger[0], V(-1f, 0f, -0.1f), 7, H(0.004f, 0f), H(0.0035f, 0.007f), H(0f, 0.008f));
        s.Box(Nail, V(0.0365f, 0.0205f, 0.0105f), V(0.006f, 0.001f, 0.0045f), 0.001f, Quaternion.Euler(0f, -14f, -18f), 1);
        Hoop(s, Gold, V(-0.022f, 0.017f, 0f), V(1f, 0.06f, 0.1f), 0.0105f, 0.0021f, 14, 5);
        for (int i = 0; i < 7; i++) Lean.Stroke(s, Green.Times(R(0.8f, 1.3f)), V(-0.03f, 0.008f, 0.045f), V(-0.03f + R(-0.025f, 0.025f), 0.014f + R(0f, 0.014f), 0.045f + R(-0.012f, 0.02f)), Vector3.up, 0.005f);
        // Folded in two.
        var card = new WallFace(V(-0.13f, 0.03f, 0.02f), Vector3.right, V(0f, 1f, -0.3f).normalized, V(0f, 0.3f, 1f).normalized);
        s.Box(Page, card.At(0f, 0f), V(0.042f, 0.03f, 0.0008f), 0.0005f, Quaternion.LookRotation(card.Out, card.Up), 1);
        s.Box(Page.Times(0.7f), V(-0.13f, 0.03f, 0.001f), V(0.042f, 0.03f, 0.0008f), 0.0005f, Quaternion.LookRotation(V(0f, 0.3f, -1f), Vector3.up), 1);
        Write(s, Ink, "FOR", card.At(0f, 0.01f, 0.001f), card.Out, card.Up, 0.014f, 0.0013f);
        Write(s, Ink, "YOU", card.At(0f, -0.011f, 0.001f), card.Out, card.Up, 0.014f, 0.0013f);
        return One(Dish, s);
    }

    // Origin on the wall, front along +z. "Slip 0" to "Slip 3" hang on it by a nail each.
    static GameObject OrdersModel()
    {
        Seed(2807);
        var model = new Model(Orders);
        var s = new Sculpt();
        s.Box(Oak, V(0f, 0.01f, 0.01f), V(0.58f, 0.035f, 0.01f), 0.005f, null, 1);
        for (int i = 0; i < Crew.Most; i++) Lean.Head(s, Dull, V(SlipAt(i).x, SlipAt(i).y + 0.015f, 0.026f), Vector3.forward, 0.007f, 0.006f, 7);
        model.Part("Rail", null, Vector3.zero, s);
        for (int i = 0; i < Crew.Most; i++)
        {
            var slip = new Sculpt();
            // It curls away from the wall below.
            slip.Sheet(Page.Times(R(0.85f, 1.05f)), (r, c) => (V((c - 0.5f) * SlipSize.x, 0.02f - r * SlipSize.y, 0f), Vector3.forward), 2, 2);
            model.Part($"Slip {i}", null, SlipAt(i), slip, Quaternion.Euler(0f, 0f, R(-3f, 3f)));
        }
        return model.Save();
    }

    // Origin on the floor, front along +z. What comes out in front is fresh; what is still in the funnel wears a cuff.
    static GameObject GrinderModel()
    {
        Seed(2808);
        var s = new Sculpt();
        const float high = 0.98f;
        s.Lathe(Cast, Vector3.zero, Vector3.up, 20, H(0.2f, 0f), H(0.2f, 0.025f), H(0.09f, 0.06f), H(0.05f, 0.14f), H(0.045f, 0.62f), H(0.075f, 0.7f), H(0.075f, high - 0.09f));
        s.Lathe(Cast.Times(1.2f), V(0f, high, -0.17f), Vector3.forward, 20, H(0f, 0f), H(0.055f, 0f), H(0.1f, 0.03f), H(0.105f, 0.26f), H(0.122f, 0.265f), H(0.122f, 0.3f), H(0.105f, 0.305f));
        s.Lathe(Dull, V(0f, high, 0.135f), Vector3.forward, 20, H(0.105f, 0f), H(0f, 0.002f));
        // The funnel.
        s.Lathe(Cast.Times(1.1f), V(0f, high + 0.07f, -0.06f), Vector3.up, 18, H(0.06f, 0f), H(0.065f, 0.09f), H(0.15f, 0.2f), H(0.156f, 0.2f), H(0.15f, 0.195f), H(0.062f, 0.09f), H(0.058f, 0.05f), H(0f, 0.05f));
        // The crank.
        s.Tube(Cast, 0.014f, 7, V(0f, high, -0.16f), V(0f, high, -0.23f), V(0.17f, high - 0.12f, -0.235f));
        s.Lathe(Oak, V(0.17f, high - 0.12f, -0.23f), Vector3.back, 10, H(0.012f, 0f), H(0.019f, 0.04f), H(0.017f, 0.1f), H(0f, 0.11f));
        for (int i = 0; i < 17; i++)
        {
            float a = i * 2.4f, far = 0.082f * Mathf.Sqrt((i + 0.5f) / 17f), length = R(0.05f, 0.24f);
            Vector3 hole = V(Mathf.Cos(a) * far, high + Mathf.Sin(a) * far, 0.135f);
            Lean.Cord(s, i % 4 == 0 ? Fat : Mince.Times(R(0.8f, 1.2f)), Line(4, hole, hole + V(R(-0.01f, 0.01f), -0.015f, 0.045f), hole + V(R(-0.015f, 0.015f), -0.06f - length * 0.5f, 0.065f), hole + V(R(-0.02f, 0.02f), -length, 0.07f)), t => 0.0095f - 0.003f * t, 5);
        }
        // A bowl on an arm of the stand, and somebody's ring on top.
        const float bowl = 0.62f;
        s.Tube(Cast, 0.016f, 7, V(0f, bowl - 0.05f, 0.03f), V(0f, bowl - 0.05f, 0.21f));
        s.Lathe(Enamel, V(0f, bowl - 0.045f, 0.21f), Vector3.up, 22, H(0f, 0f), H(0.07f, 0f), H(0.14f, 0.085f), H(0.148f, 0.088f), H(0.14f, 0.09f), H(0.12f, 0.07f));
        for (int i = 0; i < 11; i++)
        {
            float a = R(0f, 6f), far = i < 8 ? 0.075f : 0.02f;
            Vector3 at = V(Mathf.Cos(i * 0.8f) * far, bowl + (i < 8 ? 0.032f : 0.062f), 0.21f + Mathf.Sin(i * 0.8f) * far);
            Vector3 way = V(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.045f;
            Lean.Cord(s, i % 4 == 1 ? Fat : Mince.Times(R(0.75f, 1.15f)), Line(4, at - way, at + V(0f, 0.02f, 0f), at + way, at + way * 0.6f + V(0f, -0.03f, 0f)), t => 0.02f * (1f - 0.7f * Mathf.Abs(t - 0.4f)), 6);
        }
        s.Lathe(Mince.Times(0.8f), V(0f, bowl + 0.015f, 0.21f), Vector3.up, 16, H(0.13f, 0f), H(0.09f, 0.03f), H(0f, 0.05f));
        Hoop(s, Gold, V(0.028f, bowl + 0.098f, 0.24f), V(0.3f, 0.5f, 1f), 0.011f, 0.0024f, 14, 5);
        // The cuff in the funnel.
        Flesh.Cord(s, Sleeve, 6, 12, t => Vector3.Lerp(V(-0.01f, high + 0.13f, -0.06f), V(0.035f, high + 0.34f, -0.075f), t), (t, c) => (0.042f + 0.012f * t) * (1f + 0.1f * Mathf.Sin(c * 6f * Mathf.PI + 3f * t)), Vector3.forward, (at, n, t, c) => Color.Lerp(Smeared.Color, Sleeve.Color, Mathf.Clamp01(1.5f * t - 0.1f)));
        s.Lathe(Wet, V(0.034f, high + 0.332f, -0.075f), V(0.2f, 1f, -0.07f), 12, H(0.05f, 0f), H(0f, -0.02f));
        s.Lathe(Gold, V(0.042f, high + 0.27f, -0.021f), Vector3.forward, 8, H(0.008f, 0f), H(0.006f, 0.004f), H(0f, 0.005f));
        Drips(s, Blood, V(-0.08f, high - 0.1f, 0.15f), V(0.08f, high - 0.1f, 0.15f), Vector3.forward, 4, 0.16f);
        Puddle(s, Dried, V(0.03f, 0.006f, 0.3f), 0.17f, 1.2f);
        return One(Grinder, s);
    }

    // Origin on the wall, where the hooks are; front along +z. Two aprons, and gloves that still hold their shape.
    static GameObject ApronsModel()
    {
        Seed(2809);
        var s = new Sculpt();
        s.Box(Oak, V(0f, 0f, 0.012f), V(0.42f, 0.04f, 0.012f), 0.006f, null, 1);
        for (int i = 0; i < 4; i++) Lean.Cord(s, Dull, Line(5, V(-0.33f + i * 0.22f, 0.005f, 0.022f), V(-0.33f + i * 0.22f, -0.02f, 0.06f), V(-0.33f + i * 0.22f, 0.02f, 0.075f)), _ => 0.006f, 5);
        foreach ((float x, float light, float seed) in new[] { (-0.22f, 1f, 1f), (0.11f, 0.8f, 4f) })
        {
            float HalfAt(float r) => r < 0.32f ? Mathf.Lerp(0.07f, 0.1f, r / 0.32f) : Mathf.Lerp(0.15f, 0.165f, (r - 0.32f) / 0.68f);
            s.Sheet(Oilcloth.Times(light), (r, c) =>
            {
                float across = (c - 0.5f) * 2f, y = -0.1f - 0.88f * r, bend = Mathf.Sin(across * 5f + seed + r * 2f);
                return (V(x + across * HalfAt(r), y, 0.045f + 0.012f * bend * r + 0.02f * (1f - across * across)), V(across * 0.5f - 0.25f * Mathf.Cos(across * 5f + seed + r * 2f) * r, 0f, 1f).normalized);
            }, 12, 9);
            foreach (float side in Sides) Lean.Cord(s, Sleeve.Times(0.6f), Line(5, V(x + side * 0.068f, -0.11f, 0.045f), V(x + side * 0.04f, -0.04f, 0.065f), V(x, 0.004f, 0.066f)), _ => 0.005f, 4);
            s.Shade(0, (at, n, color) => Mathf.Abs(at.x - x) > 0.17f || at.y > -0.12f || at.z < 0.03f ? color : Color.Lerp(color, Smeared.Color, Mathf.Clamp01(Field(at, 0.16f, 417 + (int)seed) * 2.4f - 0.35f + 0.5f * (at.y + 0.1f) / -0.9f)));
        }
        for (int i = 0; i < 2; i++)
        {
            Vector3 wrist = V(0.3f + i * 0.062f, -0.2f - i * 0.025f, 0.07f);
            Lean.Cord(s, Rubber, Line(4, V(0.33f, -0.01f, 0.068f), wrist + V(0f, 0.1f, 0f), wrist), t => Mathf.Lerp(0.012f, 0.028f, Mathf.Min(1f, t * 2f)) - (t > 0.9f ? 0.006f : 0f), 8);
            DrugParts.Hand(s, Rubber, wrist, Vector3.down, V(0f, 0f, -1f), 0.35f + 0.2f * i, i == 0 ? 1f : -1f);
        }
        return One(Aprons, s);
    }

    // ---- The cellar

    // The origin is the middle of the circle of its rockers, RockerRound above the floor; it looks along +z. Somebody's shawl, and what she was making.
    static GameObject RockerModel()
    {
        Seed(2810);
        var s = new Sculpt();
        const float seat = 0.43f, wide = 0.23f;
        foreach (float x in Sides)
        {
            // Below the middle, from the back to the toes.
            s.Tube(Oak, Curve(14, t => { float a = Mathf.Lerp(-32f, 25f, t) * Mathf.Deg2Rad; return V(x * wide, RockerRound - Mathf.Cos(a) * (RockerRound - 0.016f), Mathf.Sin(a) * RockerRound); }), _ => 0.016f, 6);
            Vector3 front = V(x * (wide - 0.02f), seat, 0.2f), back = V(x * (wide - 0.03f), seat, -0.2f), crown = V(x * (wide - 0.01f), 1.16f, -0.38f);
            s.Tube(Oak.Times(1.1f), Line(4, V(x * wide, 0.06f, 0.25f), V(x * (wide - 0.01f), 0.25f, 0.225f), front), t => 0.017f + 0.004f * Mathf.Sin(t * 9f), 7);
            s.Tube(Oak.Times(1.1f), Line(6, V(x * wide, 0.06f, -0.24f), back, V(x * (wide - 0.02f), 0.8f, -0.26f), crown), t => 0.018f - 0.004f * t, 7);
            // An arm, worn light where a hand was.
            s.Box(Oak.Times(1.5f), V(x * (wide + 0.02f), 0.66f, 0.01f), V(0.026f, 0.011f, 0.24f), 0.009f, Quaternion.Euler(-3f, 0f, 0f), 2);
            Lean.Cord(s, Oak, 0.012f, 6, V(x * (wide - 0.01f), seat, 0.17f), V(x * (wide + 0.015f), 0.65f, 0.19f));
        }
        foreach (float z in new[] { 0.235f, -0.225f }) Lean.Cord(s, Oak, 0.01f, 6, V(-wide, 0.22f, z), V(wide, 0.22f, z));
        for (int i = 0; i < 4; i++) s.Box(Oak.Times(R(0.95f, 1.25f)), V(0f, seat + 0.006f, -0.165f + i * 0.112f), V(wide + 0.005f, 0.011f, 0.053f), 0.006f, null, 1);
        for (int i = 0; i < 5; i++) Lean.Cord(s, Oak.Times(1.1f), Line(3, V(-0.14f + i * 0.07f, seat, -0.19f), V(-0.15f + i * 0.075f, 0.8f, -0.265f), V(-0.15f + i * 0.075f, 1.12f, -0.365f)), _ => 0.008f, 5);
        s.Box(Oak.Times(1.2f), V(0f, 1.15f, -0.375f), V(wide + 0.02f, 0.05f, 0.012f), 0.01f, Quaternion.Euler(-17f, 0f, 0f), 2);
        // The shawl over its back, down on both sides, with a fringe.
        Vector3 Shawl(float r, float c)
        {
            float across = (c - 0.5f) * 2f, over = (r - 0.42f) * 1.15f, fold = 0.012f * Mathf.Sin(c * 19f + 2f * r);
            float y = 1.215f - Mathf.Abs(over) - 0.05f * across * across, z = -0.385f + (over < 0f ? -0.026f - 0.02f * r : 0.03f + 0.3f * over) + fold * Mathf.Sign(over);
            return V(across * (0.21f + 0.05f * Mathf.Abs(over)), Mathf.Min(y, 1.21f), z);
        }
        foreach (float side in Sides)
            s.Sheet(side > 0f ? Wool : Wool.Times(0.6f), (r, c) =>
            {
                float at = side > 0f ? c : 1f - c;
                Vector3 p = Shawl(r, at), n = Vector3.Cross(Shawl(r, at + 0.02f) - p, Shawl(r + 0.02f, at) - p).normalized;
                n *= Mathf.Sign(n.z * (r < 0.42f ? -1f : 1f) + 0.001f) * side;
                return (p + n * 0.003f, n);
            }, 13, 14);
        for (int i = 0; i < 15; i++) { Vector3 p = Shawl(1f, i / 14f); Lean.Stroke(s, Wool.Times(1.2f), p, p + V(R(-0.01f, 0.01f), -0.06f, 0.008f), Vector3.forward, 0.004f); }
        // On the seat: a ball of wool, two needles, and a very small sock.
        DrugParts.Egg(s, Yarn, V(0.09f, seat + 0.062f, 0.02f), Vector3.one * 0.046f, null, 7, 11);
        for (int i = 0; i < 4; i++) Hoop(s, Yarn.Times(R(0.8f, 1.3f)), V(0.09f, seat + 0.062f, 0.02f), Quaternion.Euler(i * 50f, i * 70f, 0f) * Vector3.up, 0.0455f, 0.003f, 14, 4);
        Lean.Cord(s, Yarn.Times(1.15f), Line(5, V(-0.09f, seat + 0.045f, -0.04f), V(-0.09f, seat + 0.036f, 0.02f), V(-0.085f, seat + 0.036f, 0.045f), V(-0.05f, seat + 0.034f, 0.062f)), t => 0.021f - 0.004f * t, 8);
        foreach (float side in Sides) Lean.Cord(s, Dull, 0.003f, 5, V(-0.09f + side * 0.02f, seat + 0.05f, -0.03f), V(-0.09f - side * 0.09f, seat + 0.1f, -0.16f));
        Lean.Cord(s, Yarn, Line(8, V(-0.05f, seat + 0.02f, 0.05f), V(0f, seat + 0.02f, 0.13f), V(0.05f, seat + 0.02f, 0.09f), V(0.085f, seat + 0.03f, 0.05f)), _ => 0.003f, 4);
        s.Shade(0, (at, n, color) => color * Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(at.y / 0.35f)));
        s.Move(0, Vector3.down * RockerRound, Quaternion.identity, 1f);
        return One(Rocker, s);
    }

    // Origin on the wall, front along +z. One cuff was opened; in the other somebody stayed.
    static GameObject ShacklesModel()
    {
        Seed(2811);
        var s = new Sculpt();
        foreach (float x in Sides)
        {
            Vector3 plate = V(x * 0.27f, 0f, 0f), low = V(x * 0.2f, -0.42f, 0.055f);
            s.Box(Rust, plate + V(0f, 0f, 0.008f), V(0.05f, 0.05f, 0.008f), 0.006f, null, 1);
            foreach (float a in Sides) foreach (float b in Sides) Lean.Head(s, Dull, plate + V(a * 0.035f, b * 0.035f, 0.016f), Vector3.forward, 0.008f, 0.006f);
            Hoop(s, Rust, plate + V(0f, -0.018f, 0.032f), Vector3.right, 0.026f, 0.007f, 12, 5);
            const int links = 9;
            Vector3 from = plate + V(0f, -0.045f, 0.035f), step = (low - from) / links;
            for (int i = 0; i < links; i++) Lean.Link(s, Rust.Times(R(0.8f, 1.15f)), from + step * (i + 0.5f), step, step.magnitude * 0.62f, 0.006f, i % 2 == 1);
            bool isOpen = x < 0f;
            Vector3 middle = low - V(0f, 0.05f, 0f);
            s.Tube(Rust, Curve(16, t => middle + Quaternion.Euler(0f, 0f, 0f) * V(Mathf.Sin(t * (isOpen ? 4.3f : 6.283f)) * 0.045f, 0f, Mathf.Cos(t * (isOpen ? 4.3f : 6.283f)) * 0.045f)), _ => 0.011f, 6);
            if (isOpen) continue;
            // A lower arm that slid down as far as the cuff let it, and its hand above it.
            foreach (float side in Sides) TortureRoom.LongBone(s, middle + V(side * 0.014f, -0.09f, 0.004f), V(side * 0.05f, -1f, 0.02f).normalized, 0.25f, 0.5f, 0.75f);
            for (int i = 0; i < 6; i++) DrugParts.Egg(s, OldBone, middle + V((i % 3 - 1f) * 0.014f, 0.036f + i / 3 * 0.013f, 0.004f), Vector3.one * 0.009f, null, 3, 6);
            for (int i = 0; i < 4; i++)
            {
                Vector3 root = middle + V(-0.024f + i * 0.016f, 0.06f, 0.006f), way = V(-0.25f + i * 0.17f, 1f, 0.2f).normalized;
                Lean.Cord(s, OldBone, new[] { root, root + way * 0.028f, root + way * 0.05f, root + way * 0.056f + V(0f, 0.004f, 0.02f), root + way * 0.05f + V(0f, -0.012f, 0.036f) }, t => new[] { 0.0055f, 0.0035f, 0.0052f, 0.0036f, 0.002f }[Mathf.RoundToInt(t * 4f)], 5);
            }
        }
        // Counted for as long as one hand was free.
        for (int i = 0; i < 23; i++)
        {
            Vector3 at = V(-0.42f - i / 5 * 0.055f + i % 5 * 0.009f, -0.55f - i / 10 * 0.02f, 0.004f);
            if (i % 5 == 4) Lean.Stroke(s, OldBone, at + V(-0.042f, 0.004f, 0.001f), at + V(0.004f, 0.036f, 0.001f), Vector3.forward, 0.0016f);
            else Lean.Stroke(s, OldBone, at, at + V(R(-0.003f, 0.003f), R(0.034f, 0.044f), 0f), Vector3.forward, 0.0016f);
        }
        return One(Shackles, s);
    }
}
