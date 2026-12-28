using UnityEngine;

// A friend who comes to free somebody from a cross: he stands before him and works on the knot before his belly. And how whoever is loose comes down on his feet, rubs his wrists and stands.
// The counterpart of Freeing. Places are those of the cross.
public static class CrossFreeing
{
    // In seconds, after the ropes fall: he drops, he rubs his wrists, and he stands.
    const float Drops = 0.6f, Rubs = 0.75f, Stands = 0.7f, Ahead = 0.4f, Sole = 0.085f;
    public const float Lasts = Drops + Rubs + Stands;

    static readonly Stance drops = new Stance(), rubs = new Stance();

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);

    // Where the feet of a helper stand: his hands get to the knot, and his belly does not.
    public static Vector3 Place(Walker helper, Walker friend) => V(0f, Freeing.OnFloor, CrossBody.Feet(friend).z + TiedBody.Belly(friend, 0.15f) + Mathf.Max(Ahead, TiedBody.Belly(helper, 0.15f) + 0.16f));

    // One hand holds the knot while the other pulls a strand out, and they take turns.
    public static void Work(Stance to, Walker helper, Walker friend, Transform cross, Vector3 knot, float worn, float time)
    {
        Vector3 place = cross.TransformPoint(Place(helper, friend)), up = Vector3.up, way = -cross.forward, right = Vector3.Cross(up, way);
        Quaternion faces = Quaternion.LookRotation(way);
        float part = worn - Mathf.Floor(worn), tug = Mathf.Sin(Mathf.Clamp01((part - 0.2f) / 0.7f) * Mathf.PI);
        int busy = 1 - (int)worn % 2;
        to.Hips = place + up * (TiedBody.HipsHigh(helper) - Freeing.OnFloor - 0.02f) - way * 0.04f;
        to.Turn = faces * Quaternion.Euler(Freeing.Bow(helper, to.Hips.y - knot.y, Vector3.Dot(knot - to.Hips, way)) + 0.6f * Mathf.Sin(time * 2.1f) - tug * 4f, (busy == 0 ? -6f : 6f) * tug, 0f);
        for (int i = 0; i < 2; i++)
        {
            float side = Stance.Side(i), pulls = busy == i ? tug : 0f;
            to.Ankles[i] = place + up * (Sole - Freeing.OnFloor) + right * (side * (Mathf.Abs(helper.Legs[i].Upper.localPosition.x) * 1.3f + 0.02f)) - way * (0.1f - 0.12f * i);
            (to.Knees[i], to.Feet[i]) = (way + right * (side * 0.2f), faces * Quaternion.Euler(0f, side * 9f, 0f));
            to.Elbows[i] = faces * V(side, -0.9f, -0.45f);
            to.Hands[i] = faces * Quaternion.LookRotation(V(-0.35f * side, 0.75f, 0.6f), V(0.25f * side, 0.3f, -0.93f));
            to.Hold(helper, i, knot + faces * V(side * (0.035f + 0.13f * pulls), 0.022f + 0.1f * pulls, -0.012f - 0.07f * pulls), true);
        }
        to.Head = Quaternion.RotateTowards(to.Turn, Quaternion.LookRotation(knot - up * 0.12f - (to.Hips + to.Turn * helper.Head.localPosition)), 62f);
    }

    // Hung is how he was when the ropes fell, stands how he stands at last. Floor is before the cross. Since counts seconds.
    public static void Rise(Stance to, Stance hung, Stance stands, Walker body, Vector3 floor, Quaternion faces, float since)
    {
        Vector3 up = Vector3.up, way = faces * Vector3.forward, right = faces * Vector3.right;
        float leg = TiedBody.LegOf(body), rub = Mathf.Sin(since * 11f);
        // Through his knees, and then half up with his wrists before him.
        drops.Turn = faces * Quaternion.Euler(30f, 0f, 0f);
        drops.Hips = floor + up * (Sole + leg * 0.6f) - way * (0.12f * leg);
        rubs.Turn = faces * Quaternion.Euler(14f + 2f * Mathf.Sin(since * 3f), 0f, 0f);
        rubs.Hips = floor + up * (Sole + leg * 0.9f) - way * (0.05f * leg);
        drops.Head = rubs.Head = Quaternion.LookRotation(way - up * 0.5f);
        Vector3 chest = rubs.Hips + rubs.Turn * V(0f, body.Arms[0].Upper.localPosition.y - 0.09f, TiedBody.Belly(body, 0.3f) + 0.16f);
        for (int i = 0; i < 2; i++)
        {
            float side = Stance.Side(i);
            drops.Ankles[i] = rubs.Ankles[i] = floor + right * (side * Mathf.Abs(body.Legs[i].Upper.localPosition.x) * 1.4f) + up * Sole;
            drops.Knees[i] = rubs.Knees[i] = way + right * (side * 0.35f);
            drops.Feet[i] = rubs.Feet[i] = faces * Quaternion.Euler(0f, side * 10f, 0f);
            (drops.Elbows[i], drops.Hands[i]) = (faces * V(side, -0.2f, -0.6f), faces * Quaternion.Euler(-35f, side * 20f, 0f));
            drops.Wrists[i] = drops.Hips + drops.Turn * V(side * (Mathf.Abs(body.Arms[i].Upper.localPosition.x) + 0.2f), 0.12f, 0.24f);
            // The right hand goes round and round the left wrist.
            rubs.Elbows[i] = faces * V(side, 0f, -0.3f);
            rubs.Hands[i] = faces * (i == 0 ? Quaternion.LookRotation(V(0.2f, 1f, 0f), V(-0.9f, 0f, -0.35f)) : Quaternion.LookRotation(V(0f, 0.5f, 0.9f), V(0.8f, 0.3f, -0.4f)) * Quaternion.Euler(0f, 14f * rub, 0f));
            rubs.Wrists[i] = chest + faces * (i == 0 ? V(-0.05f, 0f, 0f) : V(0.07f + 0.018f * rub, 0.015f, 0.045f));
        }
        if (since < Drops) to.Mix(hung, drops, Ease(since / Drops));
        else if (since < Drops + Rubs) to.Mix(drops, rubs, Ease((since - Drops) / (Rubs * 0.5f)));
        else to.Mix(rubs, stands, Ease((since - Drops - Rubs) / Stands));
    }
}
