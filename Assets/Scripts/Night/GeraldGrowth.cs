using UnityEngine;

// What every part that he gets back does to Gerald: it sits on him, he grows, straightens and changes in his manners. From 0 to 4 parts; after the fourth nothing more happens.
public class GeraldGrowth : MonoBehaviour
{
    // He holds up what he got as if it were the dearest thing there is, and only then puts it on.
    public const int Weighs = 20, All = 4;
    const float PutsOnAfter = 5f, GrowsIn = 2.5f, CoughEvery = 12f, CoughLasts = 1.7f;
    static readonly float[] Sizes = { 0.9f, 1.04f, 1.28f, 1.48f, 1.75f }, Widths = { 0.92f, 1f, 1.12f, 1.24f, 1.4f }, Swells = { 0f, 0.35f, 0.7f, 0.95f, 1.25f };
    // He grows out of his plank: what is there stays there.
    static readonly Vector3 Foot = new Vector3(0f, GeraldPlace.Plank, GeraldPlace.Bars);

    public GeraldMoves Moves;
    // From Good.Brain.
    public GameObject[] Worn;
    public Transform[] Lumps;
    public Transform Shirt, Shadow;
    public GameObject BarStraight, BarBent;
    // His hat, without and with his brain below it.
    public Vector3 HatLow, HatHigh;

    float stage, wait;
    int shown = -1, coughed = -1;
    Vector3 shirtSize;

    public float Stage => stage;

    public static int Count(int parts)
    {
        int count = 0;
        for (; parts != 0; parts &= parts - 1) count++;
        return count;
    }

    static float At(float[] of, float stage) => Mathf.Lerp(of[Mathf.FloorToInt(stage)], of[Mathf.Min(4, Mathf.FloorToInt(stage) + 1)], stage % 1f);

    void Awake() => shirtSize = Shirt.localScale;

    // Every frame on every computer. At once when nobody here has seen it happen.
    public void Show(int parts, bool atOnce)
    {
        int count = Count(parts);
        if (parts != shown)
        {
            atOnce |= shown < 0;
            wait += Time.deltaTime;
            if (!atOnce && wait < PutsOnAfter) return;
            if (!atOnce) Mixer.Here.Play("Wet slap", Moves.Head.position, 0.9f);
            (shown, wait) = (parts, 0f);
            for (int i = 0; i < Worn.Length; i++) Worn[i].SetActive((parts & 1 << i) != 0);
            Moves.Body.HatRest = Worn[0].activeSelf ? HatHigh : HatLow;
            bool isBent = count >= 3;
            if (isBent && !atOnce && !BarBent.activeSelf) Mixer.Here.Play("Gate groans", BarBent.transform.position, 0.6f);
            BarStraight.SetActive(!isBent);
            BarBent.SetActive(isBent);
            Shadow.gameObject.SetActive(isBent);
            if (atOnce) Size(count);
        }
        if (stage != count) Size(atOnce ? count : Mathf.MoveTowards(stage, count, Time.deltaTime / GrowsIn));
        if (Shadow.gameObject.activeSelf) MoveShadow();
    }

    void Size(float to)
    {
        stage = to;
        float size = At(Sizes, stage), wide = At(Widths, stage), swells = At(Swells, stage);
        transform.localScale = Vector3.one * size;
        transform.localPosition = Foot * (1f - size);
        Shirt.localScale = Vector3.Scale(shirtSize, new Vector3(wide, 1f, wide));
        foreach (Transform lump in Lumps) lump.localScale = Vector3.one * Mathf.Max(0.01f, swells);
    }

    // It sways when he sits still, and it takes its time.
    void MoveShadow()
    {
        float now = (float)(GeraldSenses.Clock % 4096.0);
        Shadow.localRotation = Quaternion.Euler(0f, 0f, 7f * Mathf.Sin(now * 0.37f));
        Shadow.localScale = new Vector3(1f + 0.07f * Mathf.Sin(now * 0.9f), 1f + 0.05f * Mathf.Sin(now * 0.23f), 1f);
    }

    // On top of what he does. IsBusy: he speaks, listens or hides, and coughs later.
    public void Bend(ref GeraldPose pose, double clock, bool isNear, bool isBusy)
    {
        float now = (float)(clock % 4096.0), weak = 1f - Mathf.Clamp01(stage), whole = Mathf.InverseLerp(1f, 3f, stage);
        if (weak > 0f && !pose.IsStill)
        {
            pose.Slump += 0.35f * weak;
            pose.Lean += 5f * weak;
            pose.Lids = Mathf.Max(pose.Lids, 0.24f * weak);
            pose.Nod += 2.6f * weak * Mathf.Sin(now * 37f) * (0.5f + 0.5f * Mathf.PerlinNoise(now * 0.6f, 8f));
            pose.Shake += 2f * weak * Mathf.Sin(now * 43f);
            pose.Shoulders = Mathf.Max(pose.Shoulders, 0.45f * weak);
            if (!isBusy) Cough(ref pose, clock, weak);
        }
        if (whole <= 0f) return;
        pose.Slump *= 1f - 0.75f * whole;
        pose.Lean -= 3f * whole;
        pose.Shoulders *= 1f - 0.5f * whole;
        // Greedy: he does not take his eyes off you any more.
        float greed = Mathf.Clamp01(stage - 2f);
        if (greed <= 0f || !isNear) return;
        (pose.IsStaring, pose.Lids, pose.Brows) = (true, pose.Lids - 0.16f * greed, pose.Brows - 0.7f * greed);
        pose.Lean += 6f * greed;
        pose.Breath = Mathf.Max(pose.Breath, 1.7f * greed);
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
