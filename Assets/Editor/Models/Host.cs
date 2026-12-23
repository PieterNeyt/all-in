using UnityEngine;

// The host, before midnight. Same uniform as the visitor. Almost nothing is wrong with him.
public static class Host
{
    const float Body = 0.036f, Fine = 0.0145f, Tiny = 0.01f;
    const float Thigh = 0.47f, Shin = 0.45f, Upper = 0.31f, Lower = 0.3f, ChestSize = 0.8f;

    // Jaundiced, with something greenish around the eyes.
    static readonly Paint Skin = Paint.Of("#e2c95f", 0.5f), Tired = Paint.Of("#8f8148", 0.4f), Eye = Paint.Of("#efe6b4", 0.85f), Pupil = Paint.Of("#0c0a0a", 0.9f), Hair = Paint.Of("#15120f", 0.75f), Glove = Paint.Of("#eae6da", 0.15f), Shoe = Paint.Of("#121013", 0.85f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static GameObject Build()
    {
        var model = new Model("The Host");
        var pelvis = new Sculpt();
        new Volume().Limb(V(-0.07f, 0.02f, 0f), V(0.07f, 0.02f, 0f), 0.085f, 0.085f).Limb(Vector3.zero, V(0f, 0.11f, 0f), 0.09f, 0.09f, 0.05f).Skin(pelvis, Visitor.Dark, Body);
        Transform hips = model.Part("Hips", null, V(0f, Thigh + Shin + 0.085f, 0f), pelvis);
        // Bent forward a little, as if he listens too closely.
        Transform chest = model.Part("Chest", hips, V(0f, 0.08f, 0f), Visitor.Chest(), Quaternion.Euler(5f, 0f, 0f));
        chest.localScale = V(ChestSize * 0.98f, ChestSize, ChestSize * 1.05f);
        var throat = new Sculpt();
        new Volume().Limb(V(0f, -0.04f, 0f), V(0f, 0.15f, 0.005f), 0.05f, 0.044f).Ball(V(0f, 0.07f, 0.043f), V(0.012f, 0.018f, 0.012f), 0.012f).Skin(throat, Skin, Fine);
        Transform neck = model.Part("Neck", hips, V(0f, 0.08f + 0.655f * ChestSize, 0.055f), throat, Quaternion.Euler(4f, 0f, 0f));
        Head(model, model.Joint("Head", neck, V(0f, 0.1f, 0.01f), Quaternion.Euler(-3f, 0f, 11f)));

        foreach (float side in new[] { -1f, 1f })
        {
            string which = side < 0f ? " L" : " R";
            // One hand behind the back. The other has been waving for a while.
            bool isWaving = side > 0f;
            var sleeve = new Sculpt();
            new Volume().Limb(Vector3.zero, V(0f, -Upper, 0f), 0.056f, 0.044f).Skin(sleeve, Visitor.Cloth, Body * 0.85f);
            Transform upper = model.Part("Upper arm" + which, hips, V(side * 0.175f, 0.08f + 0.575f * ChestSize, 0.04f), sleeve, isWaving ? Quaternion.Euler(-12f, 0f, 62f) : Quaternion.Euler(28f, 0f, -14f));
            var cuff = new Sculpt();
            new Volume().Limb(Vector3.zero, V(0f, -Lower, 0f), 0.044f, 0.036f).Skin(cuff, Visitor.Cloth, Body * 0.8f);
            foreach (float y in new[] { 0.9f, 0.8f }) new Volume().Ring(V(0f, -Lower * y, 0f), 0.041f, 0.041f, 0.0085f).Skin(cuff, Visitor.Gold, Fine);
            Transform lower = model.Part("Lower arm" + which, upper, V(0f, -Upper, 0f), cuff, isWaving ? Quaternion.Euler(-10f, 0f, 104f) : Quaternion.Euler(-32f, 0f, 60f));
            // Fingers a little too long.
            Transform hand = model.Part("Hand" + which, lower, V(0f, -Lower, 0f), People.Hand(Glove, side), isWaving ? Quaternion.Euler(0f, -90f, 8f) : Quaternion.identity);
            hand.localScale = V(1.05f, 1.3f, 1.05f);

            var thigh = new Sculpt();
            new Volume().Limb(Vector3.zero, V(0f, -Thigh, 0f), 0.082f, 0.058f).Skin(thigh, Visitor.Dark, Body);
            Stripe(thigh, side, 0.079f, 0.057f, Thigh);
            Transform leg = model.Part("Upper leg" + which, hips, V(side * 0.075f, 0f, 0f), thigh, Quaternion.Euler(0f, side * 4f, side * 0.5f));
            var calf = new Sculpt();
            new Volume().Limb(Vector3.zero, V(0f, -Shin + 0.01f, 0f), 0.058f, 0.05f).Cut(V(0f, -Shin - 0.01f, 0f), Vector3.down).Skin(calf, Visitor.Dark, Body);
            Stripe(calf, side, 0.057f, 0.05f, Shin);
            Transform shin = model.Part("Lower leg" + which, leg, V(0f, -Thigh, 0f), calf);
            var shoe = new Sculpt();
            new Volume().Ball(V(0f, -0.04f, -0.01f), V(0.04f, 0.045f, 0.05f)).Limb(V(0f, -0.045f, 0.02f), V(0f, -0.057f, 0.15f), 0.038f, 0.026f, 0.03f).Cut(V(0f, -0.082f, 0f), Vector3.down).Skin(shoe, Shoe, 0.02f);
            model.Part("Foot" + which, shin, V(0f, -Shin, 0f), shoe);
        }
        return model.Save();
    }

    static void Stripe(Sculpt sculpt, float side, float from, float to, float length) => sculpt.Tube(Visitor.Gold, 0.005f, 5, V(side * from, -0.03f, 0f), V(side * to, -length + 0.02f, 0f));

    static void Head(Model model, Transform joint)
    {
        var head = new Volume()
            .Ball(V(0f, 0.225f, 0f), V(0.108f, 0.128f, 0.122f))
            .Ball(V(0f, 0.1f, 0.025f), V(0.082f, 0.105f, 0.086f), 0.06f)
            .Ball(V(0f, 0.008f, 0.062f), V(0.034f, 0.026f, 0.032f), 0.04f)
            .Limb(V(0f, 0.205f, 0.112f), V(0f, 0.14f, 0.148f), 0.011f, 0.019f, 0.014f);
        foreach (float side in new[] { -1f, 1f })
        {
            head.Ball(V(side * 0.07f, 0.145f, 0.07f), V(0.03f, 0.024f, 0.03f), 0.025f);
            head.CarveBall(V(side * 0.083f, 0.085f, 0.075f), V(0.02f, 0.035f, 0.03f), 0.035f);
            head.CarveBall(V(side * 0.045f, 0.2f, 0.125f), V(0.037f, 0.034f, 0.024f), 0.018f);
            head.Ball(V(side * 0.116f, 0.175f, -0.008f), V(0.014f, 0.042f, 0.028f), 0.012f, Quaternion.Euler(0f, side * 28f, side * -8f));
        }
        var skin = new Sculpt();
        head.Skin(skin, Skin, Fine);
        int jawed = skin.Count;
        (Vector3, Vector3) Face(float x, float y)
        {
            float angle = x / 0.092f;
            Vector3 point = head.Touch(V(Mathf.Sin(angle) * 0.4f, y, 0.02f + Mathf.Cos(angle) * 0.4f), V(-Mathf.Sin(angle), 0f, -Mathf.Cos(angle)));
            return (point, head.Normal(point));
        }
        // The grin of later, still folded up. Polite, and a few teeth too many.
        Sculpt Laugh(float drop)
        {
            var grin = new Sculpt();
            Grin.On(grin, Face, 0.076f, 0.068f, 0.036f, 0.026f, 16, "#e6dba6", 5, drop);
            return grin;
        }
        model.Living("Mouth", joint, Laugh(0f), Laugh(0f), ("Open", Laugh(0.03f)), ("Round", Laugh(0.008f)));
        foreach (float side in new[] { -1f, 1f })
        {
            var bag = new Vector3[6];
            var brow = new Vector3[5];
            for (int i = 0; i < bag.Length; i++)
            {
                float t = i / 5f;
                bag[i] = head.Touch(V(side * (0.02f + t * 0.052f), 0.166f - Mathf.Sin(t * Mathf.PI) * 0.009f, 0.5f), Vector3.back);
            }
            // Eyebrows that never come down.
            for (int i = 0; i < brow.Length; i++)
            {
                float t = i / 4f;
                brow[i] = head.Touch(V(side * (0.022f + t * 0.05f), 0.252f + Mathf.Sin(t * Mathf.PI) * 0.012f + (side > 0f ? 0.008f : 0f), 0.5f), Vector3.back);
            }
            skin.Tube(Tired, bag, t => Mathf.Lerp(0.004f, 0.0075f, Mathf.Sin(t * Mathf.PI)), 6);
            skin.Tube(Hair, brow, t => Mathf.Lerp(0.006f, 0.003f, t), 6);
        }
        // Oiled hair under the hat.
        new Volume().Ball(V(0f, 0.232f, -0.012f), V(0.115f, 0.13f, 0.122f)).CarveBall(V(0f, 0.17f, 0.12f), V(0.12f, 0.13f, 0.1f), 0.02f).CarveBall(V(0f, 0.06f, 0.02f), V(0.2f, 0.09f, 0.14f), 0.02f).Skin(skin, Hair, Fine);
        Visitor.Hat(skin);
        model.Living("Face", joint, skin, skin, ("Open", skin.Bent(jawed, Model.Jaw(0.068f))), ("Brows", skin.Bent(skin.Count, Model.Brows(0.26f))));

        foreach (float side in new[] { -1f, 1f })
        {
            var eye = new Sculpt();
            new Volume().Ball(Vector3.zero, Vector3.one * 0.03f).Skin(eye, Eye, Tiny);
            new Volume().Ball(V(0f, 0f, 0.0262f), V(0.0075f, 0.0075f, 0.005f)).Skin(eye, Pupil, 0.0038f);
            // One eye looks at you, the other at whoever stands behind you.
            model.Part(side < 0f ? "Eye L" : "Eye R", joint, V(side * 0.044f, 0.2f, 0.096f), eye, Quaternion.Euler(side > 0f ? -4f : 2f, side > 0f ? 9f : 1f, 0f));
            var lid = new Sculpt();
            new Volume().Ball(Vector3.zero, Vector3.one * 0.0335f).Cut(Vector3.zero, Vector3.down).Skin(lid, Tired, Tiny);
            model.Part(side < 0f ? "Lid L" : "Lid R", joint, V(side * 0.044f, 0.2f, 0.096f), lid, Quaternion.Euler(side > 0f ? -30f : -20f, 0f, 0f));
        }
    }
}
