using System;
using UnityEngine;

// The man of the tree, once his heart is gone. One finger. A long time nothing. Two jerks, with too long between them. Then he tears himself out of the wood and comes, and he does not stop when you look.
// Where he is follows from WoodsChase, so he is at the same place for everybody. His walk is nearly right: one leg is late, and what jerks are his shoulders and his jaw. His head stays still, on one of you.
public class WoodsHellMan : WoodsPart
{
    // Seconds since the heart is out: when the finger moves, the two jerks, and from when the fits come, faster and faster.
    const float Finger = 1.3f, FingerTakes = 0.9f, Jerk = 6.3f, Again = 8.1f, Fits = 8.8f, Out = WoodsTimes.Hush + WoodsChase.Loose;
    // Metres of two steps, how much later the lame leg is, how high a foot goes and how far apart they are.
    const float Stride = 2.7f, Lame = 0.6f, Lifts = 0.34f, Aside = 0.17f, Stance = 0.56f;
    // Where he hangs in the tree, along the way, and how far he falls forward before he stands.
    const float InTree = -5.6f, HipHigh = 1.02f;
    const float Ankle = 0.09f;

    public WoodsTrunk Trunk;
    public Transform Loose, Hole;
    // What he pulls along out of the tree.
    public Transform[] Trails;
    public Light Eyeshine;

    // For WoodsSounds: he jerks in the wood (how hard), he is loose, a foot comes down, he is held.
    public static Action<float> Jerked;
    public static Action TornLoose;
    public static Action<Vector3> Stepped;
    // Where he is now.
    public static Vector3 At { get; private set; }

    readonly VampirePose pose = new VampirePose();
    readonly int[] landed = new int[2];
    VampireRig rig;
    Transform head;
    SkinnedMeshRenderer face;
    Vector3 trunkBody;
    float before;
    bool isOut;

    void Awake()
    {
        rig = new VampireRig(Loose);
        trunkBody = Trunk.Body.transform.localPosition;
        Leave();
    }

    public override void Leave()
    {
        if (head != null) Destroy(head.gameObject);
        head = null;
        (isOut, before) = (false, 0f);
        Loose.gameObject.SetActive(false);
        Hole.gameObject.SetActive(false);
        Tree(true);
    }

    void Tree(bool isThere)
    {
        Trunk.Body.gameObject.SetActive(isThere);
        Trunk.Head.gameObject.SetActive(isThere);
        foreach (Transform bone in Trunk.Arm.Bones) bone.gameObject.SetActive(isThere);
        if (isThere) Trunk.Body.transform.localPosition = trunkBody;
    }

    public override void Show(WoodsMoment now)
    {
        if (now.Stage is not (WoodsStage.Hush or WoodsStage.Chase)) return;
        float since = now.Stage == WoodsStage.Hush ? now.Since : WoodsTimes.Hush + now.Since;
        if (since < Out) Strain(since, now);
        else
        {
            if (!isOut) TearLoose();
            Walk(now.Since, now);
        }
        before = since;
    }

    // ---- Still in the wood

    static float Kick(float t, float at, float takes) => t < at || t > at + takes ? 0f : Mathf.Exp(-5f * (t - at) / takes) * Mathf.Sin((t - at) * 41f);

    void Strain(float since, WoodsMoment now)
    {
        // The first finger, and nothing else of him.
        if (since > Finger && since < Finger + FingerTakes)
        {
            float t = (since - Finger) / FingerTakes, bend = Mathf.Sin(Mathf.PI * t) * (t > 0.45f && t < 0.6f ? 0.4f : 1f);
            Trunk.Arm.Bones[3].localRotation *= Quaternion.Euler(-46f * bend, 0f, 0f);
            Trunk.Arm.Bones[4].localRotation *= Quaternion.Euler(-60f * bend, 0f, 0f);
        }
        float hard = Kick(since, Jerk, 0.5f) + 1.2f * Kick(since, Again, 0.6f), wild = 0f;
        if (since > Fits)
        {
            // Each fit is nearer to the one before it.
            float t = (since - Fits) / (Out - Fits), beat = Mathf.Repeat(4.5f * t * t + 1.5f * t, 1f);
            wild = (0.35f + 0.65f * t) * Mathf.Exp(-3f * beat);
            hard += wild * Mathf.Sin(since * 53f);
        }
        void Heard(float at, float how) { if (before < at && since >= at) Jerked?.Invoke(how); }
        Heard(Jerk, 0.5f);
        Heard(Again, 0.8f);
        for (float t = Fits; t < Out; t += 0.42f) Heard(t, 1f);
        if (Mathf.Abs(hard) < 0.001f) return;
        float much = hard * Mathf.Lerp(0.4f, 1f, now.Calm);
        Trunk.Body.transform.localPosition = trunkBody + new Vector3(0.05f * much, 0.03f * Mathf.Abs(much), 0.1f * Mathf.Abs(much));
        Trunk.Head.localRotation *= Quaternion.Euler(-26f * Mathf.Abs(much), 34f * much, 21f * much);
        Trunk.Arm.Bones[0].localRotation *= Quaternion.Euler(-34f * Mathf.Abs(much), 0f, 28f * much);
        Trunk.Face.SetBlendShapeWeight((int)WoodsTrunk.Shape.Jaw, 100f * Mathf.Clamp01(0.3f + Mathf.Abs(much)));
        Trunk.Face.SetBlendShapeWeight((int)WoodsTrunk.Shape.Shut, 0f);
    }

    void TearLoose()
    {
        isOut = true;
        // His own face goes with him.
        head = Instantiate(Trunk.Head, rig.Head);
        head.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        head.localScale = Vector3.one * 1.12f;
        face = head.GetComponentInChildren<SkinnedMeshRenderer>();
        Trunk.Body.transform.localPosition = trunkBody;
        Tree(false);
        Loose.gameObject.SetActive(true);
        Hole.gameObject.SetActive(true);
        (landed[0], landed[1]) = (int.MinValue, int.MinValue);
        TornLoose?.Invoke();
    }

    // ---- Behind you

    static Vector3 OnWay(float along, float aside)
    {
        Vector3 at = WoodsChase.At(along, out Vector3 ahead);
        return at + new Vector3(ahead.z, 0f, -ahead.x) * aside;
    }

    void Walk(float since, WoodsMoment now)
    {
        // Out of the tree on his face, on his hands, and then up.
        float rises = Mathf.InverseLerp(WoodsChase.Loose, WoodsChase.Comes, since), down = Mathf.SmoothStep(0f, 1f, rises / 0.25f) * (1f - Mathf.SmoothStep(0f, 1f, (rises - 0.5f) / 0.45f));
        float along = since < WoodsChase.Comes ? Mathf.Lerp(InTree, WoodsChase.Begins, Mathf.SmoothStep(0f, 1f, rises * 1.3f)) : WoodsChase.ManAt(since), held = 0f;
        if (since >= WoodsChase.Comes) WoodsChase.ManAt(since, out held);
        Vector3 at = OnWay(along, 0f), soon = OnWay(along + 1.4f, 0f) - at;
        float turn = Mathf.Atan2(soon.x, soon.z) * Mathf.Rad2Deg;
        At = at;
        // Everything below is in the space of the woods.
        Loose.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        Quaternion facing = Quaternion.Euler(0f, turn, 0f);
        Vector3 right = facing * Vector3.right, ahead3 = facing * Vector3.forward;

        // Shoulders and jaw jerk every few seconds, and when he is held much more.
        float fit = Mathf.Max(held, Mathf.Exp(-5f * Mathf.Repeat(since * 0.31f + 0.17f * Mathf.Sin(since), 1f))) * Mathf.Lerp(0.5f, 1f, now.Calm);
        float twitch = fit * Mathf.Sin(since * 44f), other = fit * Mathf.Sin(since * 37f + 1f), cycle = along / Stride;
        float lame = Mathf.Sin(cycle * 2f * Mathf.PI);
        // Right before you he bends down, to look into your face.
        float grabs = Mathf.SmoothStep(0f, 1f, 1.6f - (now.Eye - at - Vector3.up * 1.6f).magnitude * 0.6f);
        pose.Hips = at + Vector3.up * (HipHigh - 0.34f * grabs - 0.06f * Mathf.Max(0f, lame) - 0.62f * down + 0.03f * Mathf.Abs(twitch)) + right * (0.06f * lame) + ahead3 * (0.5f * down);
        pose.Turn = facing * Quaternion.Euler(14f + 8f * grabs + 58f * down - 10f * held, 6f * lame, 7f * lame + 4f * twitch);
        pose.Chest = Quaternion.Euler(12f + 10f * down, -9f * lame + 14f * twitch, 8f * other);
        for (int k = 0; k < 2; k++)
        {
            float side = k == 0 ? -1f : 1f, own = cycle + (k == 0 ? 0f : Lame);
            int step = Mathf.FloorToInt(own);
            float part = own - step, goes = Mathf.SmoothStep(0f, 1f, (part - Stance) / (1f - Stance));
            float from = (step - (k == 0 ? 0f : Lame)) * Stride + Stride * 0.28f;
            Vector3 foot = OnWay(Mathf.Lerp(from, from + Stride, goes), side * Aside), up = Vector3.up * (Ankle + Lifts * (k == 0 ? 1f : 0.45f) * Mathf.Sin(Mathf.PI * goes));
            pose.Ankles[k] = Vector3.Lerp(foot + up, at - ahead3 * 0.7f + right * (side * Aside) + Vector3.up * 0.16f, down);
            pose.Knees[k] = ahead3 + right * (side * 0.25f);
            pose.Feet[k] = facing * Quaternion.Euler(part > Stance ? 26f * Mathf.Sin(Mathf.PI * goes) : 0f, side * 12f, 0f);
            // Both arms are out for you, one higher. They hang when he falls, and tear at what holds him.
            Vector3 reach = at + ahead3 * (0.95f + 0.1f * lame * side) + right * (side * 0.24f) + Vector3.up * ((k == 0 ? 1.52f : 1.3f) - 0.35f * grabs);
            reach += new Vector3(0.1f * twitch, 0.16f * other * side, 0f) + held * 0.24f * (Vector3.up * Mathf.Sin(since * 11f + k * 2f) + right * Mathf.Sin(since * 8f + k));
            pose.Wrists[k] = Vector3.Lerp(reach, at + ahead3 * 1.05f + right * (side * 0.34f) + Vector3.up * 0.1f, down);
            pose.Elbows[k] = right * (side * 0.5f) + Vector3.down;
            pose.Hands[k] = facing * Quaternion.Euler(-12f + 18f * twitch, 0f, side * -80f);
            pose.Curl[k] = Mathf.Lerp(0.25f, 0.8f, Mathf.Max(held, 0.5f + 0.5f * Mathf.Sin(since * 3f + k)));
            if (part < Stance && landed[k] != step && since > WoodsChase.Comes)
            {
                landed[k] = step;
                Stepped?.Invoke(foot);
            }
        }
        // He has whoever plays here: his face was the last thing.
        if (Woods.IsCaught(Crew.Now.Me)) NightEyes.Now.Hold(1f);
        // His head stays level, on one of you.
        Vector3 you = now.Eye - (at + Vector3.up * 1.75f);
        pose.Eyes = now.Eye;
        pose.Head = Quaternion.LookRotation(you) * Quaternion.Euler(8f - 14f * grabs, 0f, 9f);
        pose.Jaw = 0f;
        rig.Put(pose);

        float near = Mathf.Clamp01(1f - you.magnitude / 9f), scream = Mathf.Max(near, Mathf.Max(held, 1f - Mathf.Clamp01((since - WoodsChase.Loose) / 2.2f)));
        void Set(WoodsTrunk.Shape shape, float much) => face.SetBlendShapeWeight((int)shape, 100f * much);
        Set(WoodsTrunk.Shape.Jaw, Mathf.Clamp01(0.3f + 0.7f * scream + 0.3f * Mathf.Abs(twitch)));
        Set(WoodsTrunk.Shape.Stretch, 0.35f * scream);
        Set(WoodsTrunk.Shape.Upper, 0.5f * scream);
        Set(WoodsTrunk.Shape.Sneer, 0.4f + 0.6f * scream);
        Set(WoodsTrunk.Shape.Shut, 0f);
        Set(WoodsTrunk.Shape.Plead, 0f);
        Eyeshine.transform.localPosition = at + Vector3.up * 1.45f + ahead3 * 1.5f;
        Eyeshine.intensity = 1.6f + held;
        for (int i = 0; i < Trails.Length; i++) Trails[i].localRotation = Quaternion.Euler(70f - 30f * Mathf.Clamp01(rises) + 8f * Mathf.Sin(since * 3f + i), 180f + 26f * (i - 1.5f), 6f * twitch);
    }
}
