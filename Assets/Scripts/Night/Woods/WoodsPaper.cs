using UnityEngine;

// The same sums as WoodsFold.hlsl, for what is not a corner of a mesh. All in the space of the woods.
public class WoodsPaper
{
    const int Creases = 4;
    // Metres between two creases, metres that one takes, how far it turns, and how flat a tree is pressed.
    public const float Strip = 7f, Takes = 5f, Flat = 0.5f;
    const float Turns = 58f;

    static readonly int Fold = Shader.PropertyToID("_WoodsFold"), Paper = Shader.PropertyToID("_WoodsPaper"), Line = Shader.PropertyToID("_FoldLine");

    float front, angle;

    public float Crease => Mathf.Ceil(front / Strip) * Strip;
    // How far the first crease has turned, 0 to 1.
    public float First => Mathf.SmoothStep(0f, 1f, (Crease - front) / Takes);
    // Nothing is drawn past here.
    public float End => Crease + Strip * (Creases - First);

    public void Send(float front, float much, Vector3 woods)
    {
        (this.front, angle) = (front, Turns * much * Mathf.Deg2Rad);
        Shader.SetGlobalVector(Fold, new Vector4(front, angle, Strip, Takes));
        Shader.SetGlobalVector(Paper, new Vector4(woods.z, woods.y, Flat, 1f));
        Shader.SetGlobalVector(Line, new Vector4(0f, 1f, 0f, 0f));
    }

    public static void Open() => Shader.SetGlobalVector(Paper, Vector4.zero);

    // Along the way and up.
    Vector2 At(float z, float up)
    {
        float left = z - Crease, turn = 0f;
        if (left <= 0f) return new Vector2(z, up);
        Vector2 at = new Vector2(Crease, 0f), along = Vector2.right;
        for (int k = 0; k < Creases && left > 0f; k++)
        {
            turn += angle * (k == 0 ? First : 1f);
            along = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
            float strip = Strip * (k == Creases - 1 ? 1f - First : 1f);
            at += along * Mathf.Min(left, strip);
            left -= strip;
        }
        return at + new Vector2(-along.y, along.x) * (up * Mathf.Clamp01((End - z) / Mathf.Max(Strip * Mathf.Min(First, 1f - First), 0.001f)) * Mathf.Lerp(1f, Flat, Mathf.Clamp01(turn / angle)));
    }

    // Around everything a box can become, for the culling.
    public Bounds Of(Bounds box)
    {
        Vector2 least = Vector2.one * float.MaxValue, most = -least;
        void Take(float z)
        {
            foreach (float up in new[] { box.min.y, box.max.y })
            {
                Vector2 at = At(z, up);
                (least, most) = (Vector2.Min(least, at), Vector2.Max(most, at));
            }
        }
        Take(box.min.z);
        Take(box.max.z);
        // Right before and right behind every crease in it.
        for (int k = 0; k <= Creases; k++)
        {
            float crease = Crease + k * Strip;
            if (crease <= box.min.z || crease >= box.max.z) continue;
            Take(crease - 0.01f);
            Take(crease + 0.01f);
        }
        return new Bounds(new Vector3(box.center.x, (least.y + most.y) / 2f, (least.x + most.x) / 2f), new Vector3(box.size.x, most.y - least.y, most.x - least.x) + Vector3.one * 0.2f);
    }
}
