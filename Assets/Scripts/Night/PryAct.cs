using UnityEngine;

// The hook of the crowbar goes over the loose plank, he tries it once, and then he hangs his whole weight on it three times. The plank stays bent a little more each time, until it breaks and he tumbles back.
public class PryAct : LockAct
{
    const float Sets = 0.8f, Regrips = 2.62f;
    // How hard he pulls. Below 0 he sways to the door first, to come away from it with more.
    static readonly float[] pulls = { 0.8f, 0f, 1f, -0.1f, 1.24f, 0.34f, 1.48f, 0.02f, 1.72f, -0.22f, 2.1f, 0.74f, 2.32f, 0.66f, 2.56f, 0.05f, 2.84f, -0.24f, 3.24f, 0.9f, 3.46f, 0.78f, 3.7f, 0.12f, 3.96f, -0.28f, 4.4f, 0.86f, 4.6f, 0.8f, 4.95f, 1.06f, 5.1f, 1.06f };
    // How far the plank stays bent.
    static readonly float[] bends = { 1f, 0f, 1.24f, 0.05f, 1.75f, 0.05f, 2.1f, 0.24f, 2.9f, 0.24f, 3.24f, 0.46f, 4.05f, 0.46f, 4.45f, 0.6f, 5f, 0.75f };
    // After it broke, from the moment it does: how far he is back, how deep, how he leans, and both arms: outside, up and ahead.
    static readonly float[] backs = { 0f, 0.16f, 0.2f, 0.42f, 0.55f, 0.74f, 0.85f, 0.68f, 1.3f, 0.66f }, sinks = { 0f, 0.14f, 0.2f, 0.08f, 0.42f, 0.26f, 0.75f, 0.1f, 1.3f, 0.05f }, leans = { 0f, -8f, 0.16f, -24f, 0.42f, -4f, 0.62f, 18f, 1f, 5f, 1.3f, 3f };
    static readonly float[] outs = { 0f, 0.15f, 0.18f, 0.5f, 0.5f, 0.62f, 0.9f, 0.3f, 1.3f, 0.14f }, ups = { 0f, 0.05f, 0.2f, 0.68f, 0.45f, 0.35f, 0.7f, -0.15f, 1.3f, -0.9f }, aheads = { 0f, 0.8f, 0.2f, 0.45f, 0.5f, 0.45f, 0.75f, 0.55f, 1.3f, 0.14f };
    // In degrees: the bar when it only hangs there, when he pulls, and both halves of the plank when they break.
    const float Hangs = 4f, Tilts = 15f, Bends = 6.5f, HandFar = 0.31f;
    // On its half of the plank: where the hook is, on the upper edge. On the model: the inside of the hook, and where both hands are.
    static readonly Vector3 Edge = new Vector3(1.42f, 0.118f, 0f), Hook = new Vector3(0f, 0.095f, 0.262f), LeftGrip = new Vector3(0f, 0.0118f, -0.15f), RightGrip = new Vector3(0f, 0.0118f, -0.3f);

    readonly Sparks splinters;

    public PryAct(Sparks splinters) => this.splinters = splinters;

    protected override float Ends => 5f;
    protected override float Lasts => 1.2f;
    protected override float Backs => Track(backs, Since);
    protected override Vector3 LooksAt => At(0f, 1.36f, 0.2f);
    protected override void Rest(float delta) { }

    static float Pull(float t) => Track(pulls, t);

    // His belly stays out of the way of his hands.
    protected override float Stands(Walker walker) => HandFar + Mathf.Max(0.74f * walker.ArmLength + 0.12f, Girth.Belly(walker) + 0.21f);

    protected override Vector3 Sway
    {
        get
        {
            if (Since < Lasts) return new Vector3(0f, -0.35f * Track(sinks, Since), 0f);
            float pull = Pull(Done - 0.1f);
            return new Vector3(0.012f * Mathf.Sin(Done * 2.1f), -0.03f * pull, -0.06f * pull) + (Vector3)Random.insideUnitCircle * (0.0025f * Mathf.Max(0f, pull - 0.6f));
        }
    }

    // One foot before the other.
    Foot Front(Walker walker) => new Foot { X = -0.05f - 1f * walker.Apart(1), Far = Stands(walker) - 0.16f * Size(walker), Yaw = -10f };
    Foot Rear(Walker walker) => new Foot { X = 0.05f + 1f * walker.Apart(1), Far = Stands(walker) + 0.36f * Size(walker), Yaw = 32f };

    protected override void Pose(Walker walker, Transform tool, float much, float delta)
    {
        float pull = Pull(Done), tremble = Mathf.Max(0f, pull - 0.5f) * (Mathf.PerlinNoise(Time.time * 14f, 4f) - 0.5f);
        // Knees first, then the hips, the shoulders after them and the head last.
        float knees = Pull(Done + 0.14f), shoulders = Pull(Done - 0.07f), head = Mathf.Max(0f, Pull(Done - 0.13f)), dips = Bump(Done, 1.75f, 0.13f) + Bump(Done, 2.88f, 0.15f) + 1.3f * Bump(Done, 4f, 0.17f);
        var trunk = new Trunk
        {
            X = 0.02f * Mathf.Sin(Done * 2.1f) + 0.03f * pull, Far = Stands(walker) + 0.2f * Size(walker) * pull, Sinks = 0.09f + 0.09f * Mathf.Max(0f, knees) + 0.1f * dips,
            Pitch = 13f - 20f * shoulders + 5f * dips + 3f * tremble, Yaw = -6f + 17f * shoulders, Roll = -4f * shoulders + 3f * tremble,
        };
        // The one behind looks for a better hold twice, and its heel comes up when he sways to the door.
        Foot left = Front(walker), right = Rear(walker);
        left.Heel = 14f * Mathf.Max(0f, pull - 0.8f);
        right.Far += Size(walker) * (0.05f * Rise(Done, 2.5f, 2.72f) + 0.06f * Rise(Done, 3.62f, 3.86f));
        (right.Up, right.Heel) = (0.05f * (Hop(Done, 2.5f, 2.72f) + Hop(Done, 3.62f, 3.86f)), 22f * Mathf.Clamp01(0.6f - 1.4f * pull));
        Stand(walker, trunk, left, right, much);

        float bow = (Track(bends, Done) + 0.4f * Mathf.Max(0f, pull) + 0.15f * tremble) * much;
        Hung.Fall.Bend(0, Quaternion.Euler(0f, -Bends * bow, 0f));
        Hung.Fall.Bend(1, Quaternion.Euler(0f, Bends * bow, 0f));

        // Over the edge from the front, and then down behind it with a knock.
        Vector3 up = Lock.up, ahead = Lock.forward, hook = Hung.Fall.Half(0).TransformPoint(Edge) + up * (0.13f * (1f - Rise(Done, 0.55f, Sets))) + ahead * (0.12f * (1f - Rise(Done, 0.2f, 0.58f)));
        Quaternion turn = Quaternion.AngleAxis(-Hangs - Tilts * pull - 2f * tremble - 12f * (1f - Rise(Done, 0.3f, Sets)), Lock.right) * Quaternion.LookRotation(up, -ahead);
        tool.SetPositionAndRotation(Vector3.Lerp(tool.position, hook - turn * Hook, much), Quaternion.Slerp(tool.rotation, turn, much));

        // The lower hand lets go once and takes the bar again.
        float open = Hop(Done, Regrips, Regrips + 0.3f);
        Vector3 one = tool.TransformPoint(LeftGrip), other = tool.TransformPoint(RightGrip), bar = tool.forward;
        Close(walker, one, other, much);
        Look(walker, hook, 34f * head, 14f * head, 9f * head + 4f * tremble, much);
        Hand(walker, 0, one, Quaternion.LookRotation(bar, ahead + Lock.right * 0.5f), much, true);
        Hand(walker, 1, other + (ahead * 0.07f - Lock.right * 0.1f + up * 0.03f) * open, Quaternion.LookRotation(bar, ahead - Lock.right * 0.5f), 1f, open < 0.4f);
        Hear(hook);
    }

    // Two steps back, the arms up, and then he has himself again.
    protected override void After(Walker walker, float much)
    {
        float t = Since, stands = Stands(walker), size = Size(walker), second = Rise(t, 0.3f, 0.58f);
        Foot left = Front(walker), right = Rear(walker);
        (left.Far, left.Up) = (Mathf.Lerp(left.Far, stands + 0.6f * size, Rise(t, 0.04f, 0.3f)), 0.1f * Hop(t, 0.04f, 0.3f));
        (right.Far, right.Up, right.Yaw) = (Mathf.Lerp(right.Far + 0.11f * size, stands + 0.86f * size, second), 0.09f * Hop(t, 0.3f, 0.58f), Mathf.Lerp(32f, 14f, second));
        Stand(walker, new Trunk { X = 0.03f * Mathf.Sin(t * 7f) * Mathf.Exp(-t), Far = stands + Backs * size, Sinks = Track(sinks, t), Pitch = Track(leans, t), Yaw = 11f * Mathf.Exp(-3f * t), Roll = 9f * Mathf.Sin(t * 8f) * Mathf.Exp(-2.5f * t) }, left, right, much);
        Look(walker, LooksAt, 20f * Mathf.Exp(-5f * t), -10f * Bump(t, 0.2f, 0.15f), 6f * Mathf.Sin(t * 7f) * Mathf.Exp(-2f * t), much);
        for (int i = 0; i < 2; i++)
        {
            float own = t - 0.05f * i;
            Free(walker, i, new Vector3(Track(outs, own), Track(ups, own) + (i == 0 ? 0.08f : 0f), Track(aheads, own)), much);
        }
    }

    void Hear(Vector3 at)
    {
        if (Is(Sets)) Mixer.Here.Play("Loot clangs", at, 0.3f);
        if (Is(1.05f)) Mixer.Here.Play("Creak", at, 0.4f).pitch = 1.3f;
        if (Is(1.85f) || Is(2.98f) || Is(4.12f))
        {
            Mixer.Here.Play("Creak", at, 0.7f).pitch = 1.5f - 0.15f * Done;
            Mixer.Here.Play("Strains", Crew.Now.Bodies[Body].Eye.position, 0.5f);
        }
        if (Is(2.05f)) Crack(at, 0.4f, 3);
        if (Is(3.2f)) Crack(at, 0.55f, 5);
        if (Is(4.4f)) Crack(at, 0.7f, 7);
        if (Is(4.75f)) Crack(at, 0.85f, 7);
    }

    void Crack(Vector3 at, float loud, int bits)
    {
        Mixer.Here.Play("Planks crack", at, loud);
        Splinter(Lock, bits);
    }

    public void Splinter(Transform door, int count)
    {
        splinters.Ground = door;
        splinters.transform.SetPositionAndRotation(door.TransformPoint(0.14f, 1.5f, 0.2f), Quaternion.LookRotation(door.forward + Vector3.up * 0.5f));
        splinters.Throw(count);
    }
}
