using UnityEngine;

// He bends to the hole, does not want to, holds his other hand before his face, pushes the tooth in with the flat of his hand and is gone from there at once.
public class ToothAct : LockAct
{
    public const float Pushes = 1.7f;
    const float Sets = 1f, In = 1.5f;
    static readonly float[] nears = { 0f, 0.55f, 0.5f, 0.3f, 0.66f, 0.42f, 0.95f, 0.12f, 1.1f, 0.13f, 1.22f, 0.16f, 1.45f, 0f, 1.7f, 0f };
    static readonly float[] backs = { 0f, 0f, 0.14f, 0.1f, 0.4f, 0.5f, 0.7f, 0.62f, 1.4f, 0.55f }, sinks = { 0f, 0.1f, 0.2f, 0.22f, 0.45f, 0.1f, 0.8f, 0.14f, 1.4f, 0.05f }, leans = { 0f, 6f, 0.2f, -18f, 0.5f, -6f, 0.9f, 10f, 1.4f, 4f };
    // The flat side of the tooth goes in first; the hand is around its other end.
    static readonly Quaternion Holds = Quaternion.LookRotation(Vector3.up, Vector3.back), Shields = Quaternion.LookRotation(Vector3.right, new Vector3(0.35f, -1f, 0.1f));
    static readonly Vector3 Grip = new Vector3(0f, 0.012f, 0.05f);

    protected override float Ends => Pushes;
    protected override float Lasts => 1.4f;
    protected override float Backs => Track(backs, Since);
    protected override Vector3 LooksAt => Mouth == null ? At(0f, 1.6f, 0.1f) : Mouth.HoleAt;
    protected override float Stands(Walker walker) => 0.42f + Mathf.Max(0.66f * walker.ArmLength, Girth.Belly(walker) + 0.1f);
    protected override Vector3 Sway => Since < Lasts ? new Vector3(0f, -0.25f * (Track(sinks, Since) - 0.05f), 0f) : new Vector3(0.01f * Mathf.Sin(Done * 3f), -0.02f, 0.05f * Rise(Done, 0.5f, 1f) - 0.03f * Bump(Done, 0.66f, 0.1f));
    protected override void Rest(float delta) { }

    ToothMouth Mouth => ToothMouths.Now.On(Hung);

    protected override void Pose(Walker walker, Transform tool, float much, float delta)
    {
        ToothMouth mouth = Mouth;
        float near = Track(nears, Done), push = Rise(Done, 1.22f, In), flinch = Bump(Done, 0.62f, 0.09f), stands = Stands(walker), size = Size(walker);
        var left = new Foot { X = -0.04f - walker.Apart(1), Far = stands - 0.14f * size, Yaw = -12f };
        var right = new Foot { X = 0.05f + walker.Apart(1), Far = stands + 0.2f * size, Yaw = 24f, Heel = 16f * push };
        Stand(walker, new Trunk { X = 0.02f, Far = stands - 0.08f * push + 0.06f * flinch, Sinks = 0.07f + 0.05f * push, Pitch = 6f + 9f * push - 9f * flinch, Yaw = -8f - 10f * push, Roll = 3f * flinch }, left, right, much);

        // As the tooth will sit: its point down, its front to him.
        Transform bone = mouth.HoleBone, gold = mouth.Gold.transform;
        Vector3 goal = gold.position + Lock.forward * near + Lock.right * (0.02f * Mathf.Sin(Done * 9f) * near);
        Quaternion turn = Quaternion.Slerp(tool.rotation, gold.rotation * Quaternion.Euler(20f * near, 0f, 14f * near), much);
        Vector3 at = Vector3.Lerp(tool.position, goal, much), grip = at + turn * Grip;
        Close(walker, walker.Arms[0].Upper.position, grip, much);
        Look(walker, mouth.HoleAt, -14f * flinch + 10f * push, 0f, 9f * near, much);
        Vector3 got = Hand(walker, 1, grip, Facing * Holds, 1f, push < 0.4f);
        tool.SetPositionAndRotation(got - turn * Grip, turn);
        // Not that he sees less this way.
        Vector3 eyes = Eyes(walker), way = (mouth.HoleAt - eyes).normalized;
        Hand(walker, 0, eyes + way * (Girth.Head(walker).thick + 0.17f) + walker.transform.right * -0.16f + Vector3.down * 0.05f, Facing * Shields, Rise(Done, 0.3f, 0.7f) * much, false);
        if (Is(Sets)) Mixer.Here.Play("Teeth click", mouth.HoleAt, 0.7f);
    }

    // It shuts on nothing: he pulled his hand back in time, and shakes the slime off it.
    protected override void After(Walker walker, float much)
    {
        float t = Since, stands = Stands(walker), size = Size(walker), shakes = Mathf.Sin(t * 26f) * Bump(t, 0.85f, 0.25f), jumps = Bump(t, 0.24f, 0.14f);
        var left = new Foot { X = -0.04f - walker.Apart(1), Far = stands + size * Mathf.Lerp(-0.14f, 0.5f, Rise(t, 0.08f, 0.34f)), Up = 0.1f * Hop(t, 0.08f, 0.34f), Yaw = -12f };
        var right = new Foot { X = 0.05f + walker.Apart(1), Far = stands + size * Mathf.Lerp(0.2f, 0.74f, Rise(t, 0.22f, 0.5f)), Up = 0.09f * Hop(t, 0.22f, 0.5f), Yaw = 20f };
        Stand(walker, new Trunk { Far = stands + Backs * size, Sinks = Track(sinks, t), Pitch = Track(leans, t), Yaw = 8f * Mathf.Exp(-3f * t), Roll = 5f * Mathf.Sin(t * 8f) * Mathf.Exp(-3f * t) }, left, right, much);
        Look(walker, LooksAt, 0f, 14f * Bump(t, 0.85f, 0.25f), 0f, much);
        Free(walker, 1, new Vector3(0.18f + 0.3f * jumps, Mathf.Lerp(0.05f, -0.75f, Rise(t, 0.95f, 1.35f)) + 0.12f * shakes, 0.6f - 0.4f * Rise(t, 0.95f, 1.35f)), much);
        Free(walker, 0, new Vector3(0.2f + 0.35f * jumps, -0.8f + 0.8f * jumps, 0.25f + 0.2f * jumps), much);
    }
}
