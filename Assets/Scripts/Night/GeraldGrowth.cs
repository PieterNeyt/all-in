using System;
using UnityEngine;

// What every part that he gets back makes of Gerald: another body (GeraldShape, and the models of GeraldStages), other clothes and other manners. The parts come in any order, so each also changes something of its own.
// Follows only from which parts he has and when the last one was given, so every computer shows the same.
public class GeraldGrowth : MonoBehaviour
{
    public const int All = 4;
    const float CoughEvery = 12f, CoughLasts = 1.7f, SitsEvery = 34f, SitsLasts = 5.5f;
    // On the skull, and pushed back when there is nothing in it.
    static readonly Vector3 HatOn = new Vector3(0f, 0.272f, -0.012f), HatBack = new Vector3(0f, 0.292f, -0.088f);
    static readonly Quaternion HatOnTurn = Quaternion.FromToRotation(Vector3.up, new Vector3(0.13f, 1f, -0.15f)), HatBackTurn = Quaternion.Euler(-31f, 0f, -11f);

    // What he wears in one of his bodies: on his chest and on his head.
    [Serializable]
    public class Clothes
    {
        public Transform Chest, Head, Beat, HeadVeins;
        // Cut for him without and with his behind; the first and the last only one way.
        public Face.Shape Cloth, Veins;
    }

    public GeraldMoves Moves;
    // By number of parts.
    public Clothes[] Dress;
    public Face.Shape[] Arms;
    public Face.Shape Beard;
    // The two in the middle. One gives way at the third part, the other at the last.
    public Face.Shape BarL, BarR;
    public Transform Shadow, Crutch, Chair;
    // On his hat, when he has become everybody's friend.
    public GameObject Flower;
    // Dull, clear, and the last ones.
    public Mesh[] EyeLooks;

    MeshFilter[] eyes;
    int fromParts, toParts;
    float part = -1f, stage, bentL = -1f, bentR = -1f;
    int coughed = -1, sat = -1;

    // How far he is, from 0 to 4.
    public float Stage => stage;
    // And where that ends.
    public int Goes => Count(toParts);

    public static int Count(int parts)
    {
        int count = 0;
        for (; parts != 0; parts &= parts - 1) count++;
        return count;
    }

    public static int BitOf(Good what) => 1 << what - Good.Brain;
    public static bool Has(int parts, Good what) => (parts & BitOf(what)) != 0;
    // Bodies that are different with one of the parts: 0 to 3 without it, 1 to 4 with it.
    public static int Look(int parts, Good with) => Has(parts, with) ? 3 + Count(parts) : Count(parts);

    // Every frame on every computer: from the parts he had to the ones he has. Given is the part that is put in now, Settled when that is over.
    public void Show(int before, int now, float grown, bool isIn)
    {
        if (before != fromParts || now != toParts || grown != part) Become(before, now, grown);
        Wear(before, now, grown, isIn);
        if (Shadow.gameObject.activeSelf) MoveShadow();
    }

    void Become(int before, int now, float grown)
    {
        (fromParts, toParts, part) = (before, now, grown);
        int from = Count(before), to = Count(now);
        stage = Mathf.Lerp(from, to, grown);
        GeraldBody he = Moves.Body;
        he.Build = GeraldShape.Between(GeraldShape.Of(before), GeraldShape.Of(now), grown);
        // His skin, his mouth and his shirt do not go further than they are made for.
        float t = Mathf.Clamp01(grown);
        he.Face.Skin.Become(Look(before, Good.Brain), Look(now, Good.Brain), t);
        he.Face.Mouth.Become(from, to, t);
        he.Shirt.Become(Look(before, Good.Behind), Look(now, Good.Behind), t);
        foreach (Face.Shape arm in Arms) arm.Become(from, to, t);
        Beard.Become(from, to, t);
        he.Left.Fingers.Become(from, to, t);
        he.Right.Fingers.Become(from, to, t);
        for (int i = 1; i < All; i++)
            if (i == from || i == to) foreach (Face.Shape cut in new[] { Dress[i].Cloth, Dress[i].Veins }) cut.Become(Has(before, Good.Behind) ? 1 : 0, Has(now, Good.Behind) ? 1 : 0, t);
        eyes ??= Array.ConvertAll(he.Face.Eyes, e => e.GetComponent<MeshFilter>());
        int seen = t < 0.5f ? before : now;
        foreach (MeshFilter eye in eyes) eye.sharedMesh = EyeLooks[seen == 15 ? 2 : Has(seen, Good.Brain) ? 1 : 0];
        Bend(BarR, ref bentR, Mathf.Clamp01(stage - 2f));
        Bend(BarL, ref bentL, Mathf.Clamp01(stage - 3f));
        Shadow.gameObject.SetActive(stage > 2.5f);
    }

    static void Bend(Face.Shape bar, ref float now, float to)
    {
        if (now == to) return;
        now = to;
        bar.Show(to, 0f);
    }

    static float Rise(float t, float from, float lasts) => Mathf.SmoothStep(0f, 1f, (t - from) / lasts);

    static void Size(Transform thing, float size)
    {
        bool isThere = size > 0.01f;
        if (thing.gameObject.activeSelf != isThere) thing.gameObject.SetActive(isThere);
        if (isThere) thing.localScale = Vector3.one * size;
    }

    void Wear(int before, int now, float grown, bool isIn)
    {
        int from = Count(before), to = Count(now);
        float off = 1f - Rise(grown, 0.46f, 0.16f), on = Rise(grown, 0.36f, 0.18f), clock = (float)(GeraldSenses.Clock % 4096.0);
        for (int i = 0; i < Dress.Length; i++)
        {
            float size = i == to && i == from ? 1f : i == to ? on : i == from ? off : 0f;
            Size(Dress[i].Chest, size);
            Size(Dress[i].Head, size);
            if (size <= 0.01f) continue;
            bool hasHeart = Has(isIn ? now : before, Good.GeraldHeart);
            float beat = Mathf.Repeat(clock, stage > 3.5f ? 1.7f : 1.02f), full = Hump(beat / 0.2f) + 0.55f * Hump((beat - 0.27f) / 0.24f);
            Size(Dress[i].Beat, hasHeart ? 1f + 0.24f * full : 0f);
            Size(Dress[i].Veins.Filter.transform, hasHeart ? 1f + 0.012f * full : 0f);
            Size(Dress[i].HeadVeins, hasHeart ? 1f + 0.006f * full : 0f);
        }
        GeraldBody he = Moves.Body;
        bool hadBrain = Has(before, Good.Brain), hasBrain = Has(now, Good.Brain);
        float sits = Mathf.Lerp(hadBrain ? 1f : 0f, hasBrain ? 1f : 0f, grown);
        he.HatRest = Vector3.Lerp(HatBack, HatOn, sits);
        he.Hat.localRotation = Quaternion.Slerp(HatBackTurn, HatOnTurn, sits);
        // In the end he grows out of his hat.
        float falls = to == All && from < All ? Mathf.Max(0f, grown - 0.3f) : 0f;
        he.HatRest += new Vector3(0.5f, 0.75f, -0.35f) * falls + Vector3.down * (2.6f * falls * falls);
        if (falls > 0f) he.Hat.localRotation *= Quaternion.Euler(-140f * falls, 0f, -200f * falls);
        he.IsBare = from == All || falls > 0f;
        bool isHat = !(from == All || to == All && grown >= 1f);
        if (he.Hat.gameObject.activeSelf != isHat) he.Hat.gameObject.SetActive(isHat);

        bool isFlowery = (grown > 0.4f ? to : from) >= 3;
        if (Flower.activeSelf != isFlowery) Flower.SetActive(isFlowery);

        // The board for whoever still sits, the crutch for whoever stands on one leg, and the chair for whoever has something to sit on.
        int feet = isIn ? now : before;
        bool stands = Has(feet, Good.Leg) || (grown > 0.4f ? to : from) > 1;
        if (he.Seat.gameObject.activeSelf == stands) he.Seat.gameObject.SetActive(!stands);
        bool leans = stands && !Has(feet, Good.Leg);
        if (Crutch.gameObject.activeSelf != leans) Crutch.gameObject.SetActive(leans);
        if (leans)
        {
            Crutch.localPosition = new Vector3(he.Build.Hips.x - he.Build.Wide - 0.055f, he.Build.High + 0.4f * he.Build.Tall, he.Build.Deep - 0.02f);
        }
        float chair = Mathf.Lerp(Has(before, Good.Behind) ? 1f : 0f, Has(now, Good.Behind) ? 1f : 0f, Rise(grown, 0.1f, 0.5f));
        Size(Chair, chair * he.Build.Tall / 1.24f);
        if (chair > 0f) Chair.localPosition = new Vector3(he.Build.Hips.x, he.Build.High, he.Build.Deep - 0.15f);
    }

    static float Hump(float t) => t <= 0f || t >= 1f ? 0f : Mathf.Sin(t * Mathf.PI);

    // It sways when he sits still, and it takes its time.
    void MoveShadow()
    {
        float now = (float)(GeraldSenses.Clock % 4096.0);
        Shadow.localRotation = Quaternion.Euler(0f, 0f, 7f * Mathf.Sin(now * 0.37f));
        Shadow.localScale = new Vector3(1f + 0.07f * Mathf.Sin(now * 0.9f), 1f + 0.05f * Mathf.Sin(now * 0.23f), 1f) * (stage > 3.5f ? 1.2f : 1f);
    }

    // On top of what he does. IsBusy: he speaks, listens or hides, and coughs later.
    public void Bend(ref GeraldPose pose, double clock, bool isNear, bool isBusy)
    {
        GeraldShape build = Moves.Body.Build;
        float now = (float)(clock % 4096.0);
        FollowBar(ref pose.Left);
        FollowBar(ref pose.Right);
        // Below his plank and in the middle of a scream everybody is the same.
        bool isHiding = Moves.IsDucked;
        if (isHiding) pose.Shift.y -= (build.High - GeraldShape.OfStage(1).High) + 0.6f * (build.Tall - 1f);
        pose.Slump = pose.Slump * build.Round + (isHiding ? 0f : build.Slump);
        pose.Lean += isHiding ? 0f : build.Lean;
        pose.Roll += build.Roll;
        if (pose.IsStill || isHiding) return;
        pose.Shoulders = pose.Shoulders * Mathf.Clamp01(build.Round + 0.3f) + build.Shoulders;
        pose.Lids += build.Lids;
        pose.Tilt += build.Tilt;
        // What he does with his hands for you goes at the pace that it always had.
        if (Moves.Doing <= GeraldAct.Rest) pose.Haste *= build.Haste;
        Tremble(ref pose, now, build.Trembles, isBusy, clock);
        Sit(ref pose, clock, isBusy);
        if (!isNear) return;
        float helps = Mathf.Clamp01(1f - Mathf.Abs(stage - 1f)), friend = Mathf.Clamp01(1f - Mathf.Abs(stage - 3f)), quiet = Mathf.Clamp01(stage - 3f);
        // Thank you. Thank you. Thank you.
        float thanks = Mathf.Repeat(now, 7.1f);
        if (!isBusy && thanks < 1.2f) pose.Nod += 7f * helps * Mathf.Abs(Mathf.Sin(thanks / 0.4f * Mathf.PI));
        if (friend > 0f)
        {
            // Closer than anybody asked him to come, with his head to one side and now and then a wink.
            float wink = Mathf.Repeat(now, 8.3f);
            (pose.IsStaring, pose.Brows) = (true, pose.Brows + 0.55f * friend);
            pose.Lean += 5f * friend;
            pose.Shift.z += 0.03f * friend;
            if (wink < 0.42f) (pose.Squint, pose.IsStaring) = (Mathf.Max(pose.Squint, 1.1f * friend * Hump(wink / 0.42f)), false);
        }
        if (quiet <= 0f) return;
        // He does not need to move his head for you. His eyes are enough.
        (pose.IsStaring, pose.Breath, pose.Follows) = (true, Mathf.Lerp(pose.Breath, 0.42f, quiet), Mathf.Lerp(pose.Follows, pose.Follows * 0.72f, quiet));
        pose.Nod += 5f * quiet;
        pose.Brows = Mathf.Lerp(pose.Brows, -0.35f, quiet);
    }

    // Hands on a bar that has given way since.
    void FollowBar(ref GeraldHand hand)
    {
        if (hand.Bar == 0) return;
        float bent = hand.Bar > 0 ? Mathf.Clamp01(stage - 2f) : Mathf.Clamp01(stage - 3f);
        hand.At += Vector3.Scale(GeraldPlace.Bent(hand.At.y) * bent, new Vector3(hand.Bar, 1f, 1f));
    }

    void Tremble(ref GeraldPose pose, float now, float much, bool isBusy, double clock)
    {
        if (much <= 0f) return;
        pose.Nod += 2.4f * much * Mathf.Sin(now * 37f) * (0.4f + 0.6f * Mathf.PerlinNoise(now * 0.6f, 8f));
        pose.Shake += 1.8f * much * Mathf.Sin(now * 43f);
        pose.Left.At.y += 0.0016f * much * Mathf.Sin(now * 51f);
        pose.Right.At.y += 0.0016f * much * Mathf.Sin(now * 47f);
        if (much > 0.5f && !isBusy) Cough(ref pose, clock, much);
    }

    // With his behind: down in his chair, every so often, and all the air out. Without it: from the one bone to the other.
    void Sit(ref GeraldPose pose, double clock, bool isBusy)
    {
        if (!Has(toParts, Good.Behind))
        {
            float shifts = Mathf.Repeat((float)(clock % 4096.0), 6.7f), hop = Hump(shifts / 0.8f);
            pose.Shift += new Vector3(0.022f * (Mathf.Repeat((float)(clock % 4096.0), 13.4f) < 6.7f ? 1f : -1f), 0.014f * hop, 0f);
            pose.Roll += 2.5f * hop;
            return;
        }
        int turn = (int)(clock / SitsEvery);
        float t = (float)(clock - turn * (double)SitsEvery), deep = Rise(t, 0f, 0.9f) * (1f - Rise(t, SitsLasts - 1.1f, 1.1f));
        if (isBusy || t > SitsLasts || Moves.Doing > GeraldAct.Rest) return;
        pose.Shift += new Vector3(0.012f * Mathf.Sin(t * 9f) * Hump((t - 0.7f) / 1.1f), -0.085f * deep, -0.03f * deep);
        pose.Shoulders += 0.5f * Hump((t - 0.8f) / 1.1f) - 0.25f * deep;
        pose.Lids = Mathf.Max(pose.Lids, 0.95f * Rise(t, 1.3f, 0.6f) * (1f - Rise(t, 3.4f, 0.7f)));
        pose.Nod -= 6f * Hump((t - 1f) / 2.6f);
        pose.Breath = Mathf.Max(pose.Breath, 1.8f * deep);
        if (sat == turn || t < 1.5f) return;
        sat = turn;
        Mixer.Here.Play("Gerald sighs", Moves.Head.position, 0.3f);
    }

    void Cough(ref GeraldPose pose, double clock, float weak)
    {
        int turn = (int)(clock / CoughEvery);
        float t = (float)(clock - turn * (double)CoughEvery) / CoughLasts;
        if (t > 1f) return;
        float deep = Mathf.Sin(t * Mathf.PI) * weak;
        pose.Nod += 15f * deep * Mathf.Abs(Mathf.Sin(t * 11f));
        pose.Slump += 0.4f * deep;
        pose.Shoulders = Mathf.Max(pose.Shoulders, 0.9f * deep);
        pose.Lids = Mathf.Max(pose.Lids, 0.8f * deep);
        if (coughed == turn) return;
        coughed = turn;
        Mixer.Here.Play("Retches", Moves.Head.position, 0.3f);
    }
}
