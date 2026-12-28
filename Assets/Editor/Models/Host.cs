using UnityEngine;

// The host, before midnight. Same uniform as the visitor. He wears a friendly face over his own, tied at the back with a neat bow.
public static class Host
{
    const float Body = 0.026f, Fine = 0.0138f, Tiny = 0.0105f;
    const float Thigh = 0.47f, Shin = 0.45f, Upper = 0.31f, Lower = 0.3f, ChestSize = 0.8f;

    // Painted wood, the colour of old piano keys. What is under it has not seen the sun for a long time.
    static readonly Paint Mask = Paint.Of("#a89e85", 0.2f), Own = Paint.Of("#4d483c", 0.12f).Worn(Pattern.Leather, 0.45f, 6f), Rouge = Paint.Of("#6e2a24"), Inside = Paint.Of("#070506", 0.05f), Crack = Paint.Of("#2a2016", 0.05f),
        White = Paint.Of("#a59c80", 0.45f), Iris = Paint.Of("#6f7a72", 0.5f), Pupil = Paint.Of("#050404", 0.6f), Hair = Paint.Of("#141110", 0.34f), Silk = Paint.Of("#2a0d10", 0.22f),
        Glove = Paint.Of("#a8a293", 0.06f).Worn(Pattern.Cloth, 0.6f, 6f), Shoe = Paint.Of("#121013", 0.42f), Linen = Paint.Of("#a39d8c", 0.06f), Brass = Visitor.Gold;

    static readonly float[] Sides = { -1f, 1f };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static GameObject Build()
    {
        var model = new Model("The Host");
        var pelvis = new Sculpt();
        new Volume().Limb(V(-0.07f, 0.02f, 0f), V(0.07f, 0.02f, 0f), 0.085f, 0.085f).Limb(Vector3.zero, V(0f, 0.11f, 0f), 0.09f, 0.09f, 0.05f).Crease(0.012f, 0.007f, V(0.02f, 0.0f, 0.09f), V(0.1f, 0.03f, 0.06f)).Crease(0.012f, 0.007f, V(-0.02f, 0.0f, 0.09f), V(-0.1f, 0.03f, 0.06f)).Dress(pelvis, Visitor.Dark, Body);
        Transform hips = model.Part("Hips", null, V(0f, Thigh + Shin + 0.085f, 0f), pelvis);
        // Bent forward a little, as if he listens too closely.
        Transform chest = model.Part("Chest", hips, V(0f, 0.08f, 0f), Visitor.Chest(), Quaternion.Euler(5f, 0f, 0f));
        chest.localScale = V(ChestSize * 0.98f, ChestSize, ChestSize * 1.05f);
        Transform neck = model.Part("Neck", hips, V(0f, 0.08f + 0.655f * ChestSize, 0.055f), Throat(), Quaternion.Euler(4f, 0f, 0f));
        Head(model, model.Joint("Head", neck, V(0f, 0.1f, 0.01f), Quaternion.Euler(-3f, 0f, 11f)));

        foreach (float side in Sides)
        {
            string which = side < 0f ? " L" : " R";
            // One hand behind the back. The other has been waving for a while.
            bool isWaving = side > 0f;
            var sleeve = new Sculpt();
            new Volume().Limb(Vector3.zero, V(0f, -Upper, 0f), 0.056f, 0.044f).Rumple(-Upper, 0.06f, 0.009f, 0.036f, side).Rumple(-0.02f, 0.05f, 0.008f, 0.04f, side + 2f).Dress(sleeve, Visitor.Cloth, Body * 0.9f);
            Transform upper = model.Part("Upper arm" + which, hips, V(side * 0.175f, 0.08f + 0.575f * ChestSize, 0.04f), sleeve, isWaving ? Quaternion.Euler(-12f, 0f, 62f) : Quaternion.Euler(28f, 0f, -14f));
            var cuff = new Sculpt();
            new Volume().Limb(Vector3.zero, V(0f, -Lower, 0f), 0.044f, 0.036f).Rumple(0f, 0.055f, 0.009f, 0.036f, side + 1f).Dress(cuff, Visitor.Cloth, Body * 0.9f);
            foreach (float y in new[] { 0.9f, 0.8f }) new Volume().Ring(V(0f, -Lower * y, 0f), 0.041f, 0.041f, 0.0085f).Dress(cuff, Brass, Fine);
            // A clean white edge, always exactly as wide.
            cuff.Hoop(Linen, V(0f, -Lower * 1.005f, 0f), 0.033f, 0.0068f);
            Transform lower = model.Part("Lower arm" + which, upper, V(0f, -Upper, 0f), cuff, isWaving ? Quaternion.Euler(-10f, 0f, 104f) : Quaternion.Euler(-32f, 0f, 60f));
            // Fingers a little too long, in gloves that were white this morning.
            Sculpt glove = People.Glove(Glove, side);
            glove.Shade(0, (p, _, c) => Color.Lerp(c, Paint.Of("#241310").Color, 0.8f * Mathf.SmoothStep(0f, 1f, (-0.128f - p.y + 0.012f * Needle.Blotch(p, 90f)) / 0.034f)));
            Transform hand = model.Part("Hand" + which, lower, V(0f, -Lower, 0f), glove, isWaving ? Quaternion.Euler(0f, -90f, 8f) : Quaternion.identity);
            hand.localScale = V(1.05f, 1.3f, 1.05f);

            var thigh = new Sculpt();
            new Volume().Limb(Vector3.zero, V(0f, -Thigh, 0f), 0.082f, 0.058f).Rumple(-Thigh, 0.06f, 0.008f, 0.036f, side).Crease(0.008f, -0.005f, V(0f, -0.05f, 0.08f), V(0f, -Thigh + 0.06f, 0.062f)).Dress(thigh, Visitor.Dark, Body);
            Stripe(thigh, side, 0.079f, 0.057f, Thigh);
            Transform leg = model.Part("Upper leg" + which, hips, V(side * 0.075f, 0f, 0f), thigh, Quaternion.Euler(0f, side * 4f, side * 0.5f));
            var calf = new Sculpt();
            // Pressed so sharply that the crease can be seen in the dark.
            new Volume().Limb(Vector3.zero, V(0f, -Shin + 0.01f, 0f), 0.058f, 0.05f).Rumple(0f, 0.06f, 0.008f, 0.036f, side + 1f).Crease(0.008f, -0.006f, V(0f, -0.07f, 0.058f), V(0f, -Shin, 0.051f)).Cut(V(0f, -Shin - 0.01f, 0f), Vector3.down).Dress(calf, Visitor.Dark, Body);
            Stripe(calf, side, 0.057f, 0.05f, Shin);
            Transform shin = model.Part("Lower leg" + which, leg, V(0f, -Thigh, 0f), calf);
            var shoe = new Sculpt();
            new Volume().Ball(V(0f, -0.04f, -0.01f), V(0.04f, 0.045f, 0.05f)).Limb(V(0f, -0.045f, 0.02f), V(0f, -0.057f, 0.15f), 0.038f, 0.026f, 0.03f)
                .Crease(0.004f, 0.004f, V(-0.04f, -0.06f, 0.075f), V(-0.02f, -0.02f, 0.095f), V(0.02f, -0.02f, 0.095f), V(0.04f, -0.06f, 0.075f)).Cut(V(0f, -0.076f, 0f), Vector3.down).Dress(shoe, Shoe, 0.0165f);
            new Volume().Limb(V(0f, -0.076f, -0.012f), V(0f, -0.076f, 0.148f), 0.044f, 0.031f).Cut(V(0f, -0.085f, 0f), Vector3.down).Cut(V(0f, -0.074f, 0f), Vector3.up).Skin(shoe, Inside, 0.018f);
            model.Part("Foot" + which, shin, V(0f, -Shin, 0f), shoe);
        }
        return model.Save();
    }

    static void Stripe(Sculpt sculpt, float side, float from, float to, float length) => sculpt.Tube(Brass, 0.005f, 5, V(side * from, -0.03f, 0f), V(side * to, -length + 0.02f, 0f));

    // Strings and a throat, and a collar that is too tight for both.
    static Sculpt Throat()
    {
        var sculpt = new Sculpt();
        var neck = new Volume().Limb(V(0f, -0.04f, 0f), V(0f, 0.15f, 0.005f), 0.047f, 0.041f).Ball(V(0f, 0.07f, 0.043f), V(0.012f, 0.018f, 0.012f), 0.012f);
        foreach (float side in Sides) neck.Limb(V(side * 0.014f, -0.04f, 0.036f), V(side * 0.036f, 0.14f, 0.012f), 0.0095f, 0.009f, 0.01f);
        neck.Dress(sculpt, Own, Fine);
        sculpt.Hoop(Linen, V(0f, 0.034f, 0.001f), 0.05f, 0.0075f);
        return sculpt;
    }

    // Face and mask have the same shape, the mask lies just over it.
    public static Volume Shape()
    {
        var head = new Volume()
            .Ball(V(0f, 0.225f, 0f), V(0.108f, 0.128f, 0.122f))
            .Ball(V(0f, 0.1f, 0.025f), V(0.082f, 0.105f, 0.086f), 0.06f)
            .Ball(V(0f, 0.008f, 0.062f), V(0.034f, 0.026f, 0.032f), 0.04f);
        foreach (float side in Sides)
        {
            head.Ball(V(side * 0.07f, 0.145f, 0.07f), V(0.03f, 0.024f, 0.03f), 0.025f);
            head.CarveBall(V(side * 0.083f, 0.085f, 0.075f), V(0.02f, 0.035f, 0.03f), 0.035f);
        }
        return head;
    }

    public static Volume HairShape() => new Volume().Ball(V(0f, 0.232f, -0.012f), V(0.115f, 0.13f, 0.122f)).Fold(p => 0.003f * (0.5f - Needle.Round(p.x * 210f + p.z * 25f))).CarveBall(V(0f, 0.17f, 0.12f), V(0.12f, 0.13f, 0.1f), 0.02f).CarveBall(V(0f, 0.06f, 0.02f), V(0.2f, 0.09f, 0.14f), 0.02f);

    public static Volume MaskShape() => MaskShape(out _);

    static Volume MaskShape(out Vector3[][] slots)
    {
        Volume mask = Shape();
        mask.Limb(V(0f, 0.212f, 0.11f), V(0f, 0.14f, 0.142f), 0.0095f, 0.015f, 0.012f);
        foreach (float side in Sides)
        {
            // A carved smile line and the slots of a jaw that can move.
            mask.CarveBall(V(side * 0.045f, 0.202f, 0.138f), V(0.038f, 0.028f, 0.02f), 0.016f);
            mask.Crease(0.006f, 0.0045f, mask.Front(side * 0.019f, 0.15f, side * 0.044f, 0.133f, side * 0.066f, 0.108f));
        }
        mask.Fold(_ => -0.0045f);
        slots = new Vector3[2][];
        for (int k = 0; k < 2; k++) slots[k] = mask.Front(Sides[k] * 0.034f, 0.06f, Sides[k] * 0.031f, 0.035f, Sides[k] * 0.026f, 0.01f, Sides[k] * 0.021f, -0.012f);
        foreach (Vector3[] slot in slots) mask.Crease(0.0042f, 0.007f, slot);
        // Holes for the eyes, cut a little too large.
        foreach (float side in Sides) mask.CarveBall(V(side * 0.045f, 0.2f, 0.12f), V(0.029f, 0.0225f, 0.06f), 0.004f, Quaternion.Euler(0f, 0f, side * 9f));
        return mask.Cut(V(0f, 0.15f, 0.022f), V(0f, 0.16f, -1f), 0.003f);
    }

    static void Head(Model model, Transform joint)
    {
        Volume own = Shape(), mask = MaskShape(out Vector3[][] slots);
        foreach (float side in Sides)
        {
            own.CarveBall(V(side * 0.045f, 0.2f, 0.125f), V(0.04f, 0.036f, 0.04f), 0.012f);
            own.Ball(V(side * 0.116f, 0.175f, -0.012f), V(0.014f, 0.042f, 0.028f), 0.012f, Quaternion.Euler(0f, side * 28f, side * -8f));
            own.CarveBall(V(side * 0.128f, 0.178f, -0.002f), V(0.008f, 0.026f, 0.014f), 0.006f, Quaternion.Euler(0f, side * 28f, side * -8f));
        }

        var skin = new Sculpt();
        own.Dress(skin, Own, Fine * 1.1f);
        int from = skin.Count;
        mask.Dress(skin, Mask, Fine * 0.92f, 0.95f);
        skin.Shade(from, (p, n, c) =>
        {
            // The back of the wood is dark, and so is the edge that nobody was meant to see.
            float back = Mathf.SmoothStep(0f, 1f, (0.045f - p.z + 0.16f * (p.y - 0.15f)) / 0.02f);
            // Old varnish: yellow where hands have held it, grey where they never came.
            Color wood = Color.Lerp(c, Paint.Of("#57492f").Color, 0.5f * Needle.Blotch(p, 34f) * Needle.Blotch(p, 90f) + 0.75f * back);
            float cheek = new Vector2((Mathf.Abs(p.x) - 0.062f) / 0.026f, (p.y - 0.142f) / 0.021f).magnitude;
            return Color.Lerp(wood, Rouge.Color, 0.42f * Mathf.SmoothStep(1f, 0f, (cheek - 0.45f) / 0.65f));
        });
        foreach (float side in Sides) skin.Stain(from, "#17100d", 0.85f, V(side * 0.045f, 0.2f, 0.112f), V(0.034f, 0.028f, 0.022f));
        foreach (Vector3[] slot in slots) skin.Line(mask, Inside, 0.0032f, slot);
        // It has been dropped once.
        skin.Line(mask, Crack, 0.0022f, mask.Front(0.03f, 0.323f, 0.036f, 0.302f, 0.031f, 0.284f, 0.041f, 0.266f, 0.039f, 0.25f, 0.047f, 0.236f));
        skin.Line(mask, Crack, 0.0016f, mask.Front(0.031f, 0.284f, 0.02f, 0.276f, 0.016f, 0.266f));
        int jawed = skin.Count;

        (Vector3, Vector3) Face(float x, float y)
        {
            float angle = x / 0.092f;
            Vector3 point = mask.Touch(V(Mathf.Sin(angle) * 0.4f, y, 0.02f + Mathf.Cos(angle) * 0.4f), V(-Mathf.Sin(angle), 0f, -Mathf.Cos(angle)));
            return (point, mask.Normal(point));
        }
        // The grin of later, still folded up. Polite, and a few teeth too many.
        Sculpt Laugh(float drop)
        {
            var grin = new Sculpt();
            Grin.On(grin, Face, 0.076f, 0.068f, 0.036f, 0.023f, 17, "#a89c78", 5, drop);
            return grin;
        }
        model.Living("Mouth", joint, Laugh(0f), Laugh(0f), ("Open", Laugh(0.03f)), ("Round", Laugh(0.008f)));
        // Eyebrows that never come down, in one stroke of the brush each.
        foreach (float side in Sides)
        {
            var brow = new float[14];
            for (int i = 0; i < 7; i++)
            {
                float t = i / 6f;
                (brow[i * 2], brow[i * 2 + 1]) = (side * (0.02f + t * 0.054f), 0.248f + Mathf.Sin(t * Mathf.PI) * 0.015f + (side > 0f ? 0.009f : 0f));
            }
            skin.Tube(Hair, mask.Front(brow), t => Mathf.Lerp(0.0045f, 0.0012f, Mathf.Abs(t * 1.6f - 0.6f)), 5);
        }
        // Oiled hair under the hat, combed in straight lines.
        HairShape().Dress(skin, Hair, Fine);
        Visitor.Hat(skin);
        Ribbon(skin);
        model.Living("Face", joint, skin, skin, ("Open", skin.Bent(jawed, Model.Jaw(0.068f))), ("Brows", skin.Bent(skin.Count, Model.Brows(0.26f))));

        foreach (float side in Sides)
        {
            // Far behind the holes, and never quite where they should be. One looks at you, the other at whoever stands behind you.
            Vector3 at = V(side * 0.044f, 0.2f, 0.086f);
            model.Part(side < 0f ? "Eye L" : "Eye R", joint, at, PersonHead.Eye(0.029f, White, Iris, Pupil, 24f, 8.5f, 0.85f), Quaternion.Euler(side > 0f ? -4f : 2f, side > 0f ? 9f : 1f, 0f));
            var lid = new Sculpt();
            new Volume().Ball(Vector3.zero, Vector3.one * 0.0325f).Cut(Vector3.zero, Vector3.down).Skin(lid, Own.Times(0.6f), Tiny);
            model.Part(side < 0f ? "Lid L" : "Lid R", joint, at, lid, Quaternion.Euler(side > 0f ? -36f : -26f, 0f, 0f));
        }
    }

    // From the edge of the mask around the head, and tied by somebody who takes his time.
    static void Ribbon(Sculpt sculpt)
    {
        Vector3 knot = V(0f, 0.205f, -0.139f);
        void Band(params Vector3[] path) { foreach (float up in new[] { -0.0045f, 0f, 0.0045f }) sculpt.Tube(Silk, System.Array.ConvertAll(path, p => p + V(0f, up, 0f)), _ => 0.0028f, 5); }
        foreach (float side in Sides)
        {
            var around = new Vector3[9];
            for (int i = 0; i < around.Length; i++)
            {
                float angle = Mathf.Lerp(64f, 180f, i / 8f) * Mathf.Deg2Rad;
                around[i] = V(side * Mathf.Sin(angle) * 0.1205f, Mathf.Lerp(0.222f, 0.205f, i / 8f), -0.012f + Mathf.Cos(angle) * 0.1255f);
            }
            Band(around);
            // One loop and one end on each side, all four the same length.
            Band(knot, knot + V(side * 0.022f, 0.02f, -0.012f), knot + V(side * 0.045f, 0.018f, -0.01f), knot + V(side * 0.05f, 0.004f, -0.004f), knot + V(side * 0.03f, -0.006f, -0.006f), knot);
            Band(knot, knot + V(side * 0.012f, -0.024f, -0.008f), knot + V(side * 0.021f, -0.052f, -0.002f), knot + V(side * 0.024f, -0.082f, 0.004f));
        }
        sculpt.Box(Silk, knot + V(0f, 0f, -0.004f), V(0.0085f, 0.0085f, 0.006f), 0.004f, null, 1);
    }
}
