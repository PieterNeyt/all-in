using UnityEngine;

// How his chest gives way: the shapes of the model and the places of neck and shoulders follow the same two bends.
public static class GeraldSpine
{
    const float Bends = 17f, Low = 0.08f, High = 0.5f;

    // In the space of the body, as far as they go at 1.
    public static Vector3 Breath(Vector3 p)
    {
        float chest = Mathf.Exp(-Mathf.Pow((p.y - 0.33f) / 0.13f, 2f)), top = Mathf.SmoothStep(0f, 1f, (p.y - 0.28f) / 0.2f);
        return new Vector3(p.x * 0.05f * chest, 0.011f * top, (p.z > 0f ? 0.014f : 0.004f) * chest);
    }

    public static Vector3 Slump(Vector3 p)
    {
        float much = Mathf.SmoothStep(0f, 1f, (p.y - Low) / (High - Low));
        Vector3 from = new Vector3(0f, Low, 0f), bent = from + Quaternion.Euler(Bends * much, 0f, 0f) * (p - from);
        return bent - p + Vector3.down * (0.02f * much);
    }
}
