using UnityEngine;

// The skull of somebody, and his jaw. For what Gore leaves behind and for whoever still sits in his chair (Skeleton).
public static class Skulls
{
    public static readonly Paint Tooth = Paint.Of("#d8cda6", 0.6f), YellowTooth = Paint.Of("#b99a56", 0.55f);
    static readonly float[] Sides = { -1f, 1f };

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Quaternion Turn(float x, float y, float z) => Quaternion.Euler(x, y, z);

    // Origin where the neck begins, 0.21 m high, looks along +z. The jaw is its own part, on its hinge.
    public static void SkullOf(Sculpt s, Paint paint, Vector3 at, Quaternion turn, bool hasSkin = false, float cell = 0.0095f)
    {
        var head = new Volume().Ball(V(0f, 0.135f, -0.018f), V(0.077f, 0.076f, 0.093f)).Ball(V(0f, 0.105f, 0.038f), V(0.057f, 0.056f, 0.046f), 0.03f).Block(V(0f, 0.06f, 0.056f), V(0.029f, 0.02f, 0.02f), 0.014f, 0.022f);
        foreach (float side in Sides)
        {
            head.Limb(V(side * 0.05f, 0.083f, 0.052f), V(side * 0.073f, 0.095f, 0.0f), 0.0125f, 0.0085f, 0.014f);
            head.Limb(V(side * 0.018f, 0.142f, 0.072f), V(side * 0.056f, 0.138f, 0.054f), 0.0125f, 0.011f, 0.016f);
            if (hasSkin) head.CarveBall(V(side * 0.03f, 0.113f, 0.088f), V(0.019f, 0.014f, 0.016f), 0.014f);
            else head.CarveBall(V(side * 0.031f, 0.112f, 0.083f), V(0.0205f, 0.02f, 0.036f), 0.007f, Turn(0f, 0f, side * 14f)).CarveBall(V(side * 0.0065f, 0.081f, 0.086f), V(0.0062f, 0.0125f, 0.022f), 0.004f, Turn(0f, 0f, side * 14f));
        }
        if (hasSkin) head.Limb(V(0f, 0.115f, 0.082f), V(0f, 0.088f, 0.097f), 0.007f, 0.0105f, 0.01f);
        head.CarveBall(V(0f, 0.02f, 0.0f), V(0.05f, 0.03f, 0.05f), 0.02f);
        head.Skin(s, paint, cell, at, turn);
        for (int i = 0; i < 8; i++) if (i != 5) ToothAt(s, i % 3 == 0 ? YellowTooth : Tooth, at, turn, (i - 3.5f) / 3.5f, 0.0405f, -1f);
    }

    // Along the bow of the mouth, from -1 to 1.
    static void ToothAt(Sculpt s, Paint paint, Vector3 at, Quaternion turn, float along, float y, float way)
    {
        float angle = along * 62f;
        Vector3 place = V(Mathf.Sin(angle * Mathf.Deg2Rad) * 0.029f, y, 0.042f + Mathf.Cos(angle * Mathf.Deg2Rad) * 0.032f);
        s.Box(paint, at + turn * place, V(0.0042f, 0.0085f, 0.0035f), 0.0028f, turn * Turn(way * 5f, angle, 3f * Mathf.Sin(along * 17f)), 1);
    }

    public static readonly Vector3 JawHinge = new Vector3(0f, 0.07f, 0.004f);

    // Around its hinge; turned forward it falls open.
    public static void JawOf(Sculpt s, Paint paint, float cell = 0.0095f)
    {
        var jaw = new Volume();
        foreach (float side in Sides) jaw.Limb(V(side * 0.057f, 0f, 0f), V(side * 0.05f, -0.045f, 0.004f), 0.0095f, 0.0115f).Limb(V(side * 0.05f, -0.045f, 0.004f), V(side * 0.02f, -0.056f, 0.066f), 0.0115f, 0.012f, 0.012f);
        jaw.Limb(V(-0.02f, -0.056f, 0.066f), V(0.02f, -0.056f, 0.066f), 0.0125f, 0.0125f, 0.012f).Skin(s, paint, cell);
        for (int i = 0; i < 7; i++) if (i != 1) ToothAt(s, i % 4 == 2 ? YellowTooth : Tooth, -JawHinge, Quaternion.identity, (i - 3f) / 3.5f, 0.027f, 1f);
    }
}
