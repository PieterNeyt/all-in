using UnityEngine;
using UnityEngine.Rendering;

// Dust that he shakes from the ceiling: a few trickles at once, every one of them follows from its age.
public class FallingDust
{
    const int Most = 6, Grains = 30;
    const float Lets = 0.9f, Slows = 2.5f, Slowest = 0.9f, Fastest = 2.4f, Longest = 9f;

    struct Trickle
    {
        public int Room, Count;
        public Vector3 Top;
        public float High, Age, Seed;
    }

    readonly Trickle[] all = new Trickle[Most];
    readonly Matrix4x4[] places = new Matrix4x4[Most * Grains];
    int next;

    public FallingDust()
    {
        for (int i = 0; i < Most; i++) all[i].Age = Longest;
    }

    public void Fall(int room, Vector4 from, float much)
    {
        all[next] = new Trickle { Room = room, Top = from, High = from.w, Count = Mathf.CeilToInt(Grains * Mathf.Lerp(0.35f, 1f, much)), Seed = Random.Range(0f, 100f) };
        next = (next + 1) % Most;
    }

    public void Step(float delta)
    {
        for (int i = 0; i < Most; i++) all[i].Age += delta;
    }

    public void Draw(Room room, int number, Mesh mesh, Material clay)
    {
        int count = 0;
        Matrix4x4 inside = room.transform.localToWorldMatrix;
        foreach (Trickle one in all)
            if (one.Room == number && one.Age < Longest) count = Fill(one, inside, count);
        if (count == 0) return;
        Graphics.RenderMeshInstanced(new RenderParams(clay) { rendererShaderUserValue = (uint)(number + 1), worldBounds = new Bounds(inside.MultiplyPoint3x4(room.Bounds.center), Vector3.one * room.Bounds.size.magnitude), shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true }, mesh, 0, places, count);
    }

    int Fill(Trickle one, Matrix4x4 inside, int count)
    {
        for (int i = 0; i < one.Count; i++)
        {
            float own = Mathf.Repeat(one.Seed + i * 0.618f, 1f), other = Mathf.Repeat(one.Seed * 3f + i * 0.755f, 1f), since = one.Age - own * own * Lets;
            if (since < 0f) continue;
            float down = Mathf.Lerp(Slowest, Fastest, other) * (since - (1f - Mathf.Exp(-Slows * since)) / Slows);
            if (down > one.High) continue;
            float turn = (one.Seed + i) * 2.4f, wide = 0.02f + 0.07f * own + 0.05f * since;
            Vector3 at = one.Top + new Vector3(Mathf.Cos(turn) * wide, -down, Mathf.Sin(turn) * wide);
            places[count++] = inside * Matrix4x4.TRS(at, Quaternion.Euler(turn * 90f, turn * 57f + since * 80f, 0f), Vector3.one * Mathf.Lerp(0.6f, 1.3f, other));
        }
        return count;
    }
}
