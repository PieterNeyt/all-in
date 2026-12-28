using UnityEngine;

// The door of the last night looks at whoever is nearest. When it opens, all its eyes go to one player, it holds its breath, and then the flesh tears.
public class MirrorDoor : MonoBehaviour
{
    // From the first look to wide open, in seconds.
    public const float Opening = 7f, Tears = 2.4f;
    // Further it would go into the stones.
    const float Stares = 1.6f, Wide = 88f, MostAside = 42f;

    public Transform Leaf;
    // Who stands behind you in the glass, and yourself: MirrorSelf draws that.
    public Transform Behind, Self;
    // Left and right; every other hand is in the left one.
    public Transform[] Cells;
    // The flesh on the frame, and the half that goes along with the leaf.
    public Transform[] Held, Torn, Eyes, Lids, Hands;
    public SkinnedMeshRenderer Living;
    public Vector3[] Runs;
    public GluttonSlime Slime;

    Quaternion[] eyesAt, lidsAt, handsAt;
    Vector3[] handsFrom;
    Vector3 behindFrom;
    float follows;

    static float Own(int i, float what) => Mathf.Repeat(Mathf.Sin(i * 12.9898f + what * 78.233f) * 43758.5453f, 1f);

    void Prepare()
    {
        behindFrom = Behind.localPosition;
        eyesAt = System.Array.ConvertAll(Eyes, e => e.localRotation);
        lidsAt = System.Array.ConvertAll(Lids, e => e.localRotation);
        handsAt = System.Array.ConvertAll(Hands, e => e.localRotation);
        handsFrom = System.Array.ConvertAll(Hands, e => e.localPosition);
    }

    // Who it looks at, and how long it has been opening; 0 is shut.
    public void Show(float time, float delta, Vector3 target, float opening)
    {
        if (eyesAt == null) Prepare();
        Vector3 to = transform.InverseTransformPoint(target);
        bool isStaring = opening > 0f;
        for (int i = 0; i < Eyes.Length; i++) Look(i, time, delta, to, isStaring);
        float still = Mathf.SmoothStep(1f, 0f, opening / 0.5f), beat = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(time * 4.4f)), 5f);
        for (int i = 0; i < Hands.Length; i++)
        {
            // They pull at the bars, and let go when it opens.
            float pull = Mathf.Sin(time * (0.7f + Own(i, 3f)) + i * 2f) * still, gone = Mathf.SmoothStep(0f, 1f, (opening - Stares - 0.12f * i) / 0.3f);
            Hands[i].localPosition = handsFrom[i] + new Vector3(0f, 0.012f * pull, -0.3f * gone);
            Hands[i].localRotation = handsAt[i] * Quaternion.Euler(0f, 5f * pull, 7f * pull);
        }
        float torn = Mathf.Clamp01((opening - Tears) / 0.5f), open = Mathf.Clamp01((opening - Tears) / (Opening - Tears));
        Leaf.localRotation = Quaternion.Euler(0f, Wide * open * open * (3f - 2f * open), 0f);
        foreach (Transform flesh in Held) flesh.localScale = new Vector3(1f - 0.35f * torn, 1f, 1f + 0.12f * beat * still + 0.5f * torn);
        foreach (Transform flesh in Torn) flesh.localScale = new Vector3(1f - 0.45f * torn, 1f, 1f + 0.12f * beat * still);
        // Always a little too late, and closer every time you come closer.
        follows = Mathf.Lerp(follows, Mathf.Clamp(to.x * 0.4f, -0.4f, 0.4f), 1f - Mathf.Exp(-delta * 1.5f));
        Behind.localPosition = behindFrom + new Vector3(follows + 0.24f, 0f, 0f);
        Behind.localScale = Vector3.one * Mathf.Lerp(1.12f, 0.8f, (to.z - 1f) / 4f);
        Slime.Show(delta, i => Runs[i]);
    }

    // Where furniture stands against the wall there is no cell.
    public void Has(int cell, bool isThere)
    {
        Cells[cell].gameObject.SetActive(isThere);
        for (int i = cell; i < Hands.Length; i += 2) Hands[i].localScale = isThere ? Vector3.one : Vector3.zero;
    }

    void Look(int i, float time, float delta, Vector3 to, bool isStaring)
    {
        // Each looks away now and then, until it matters.
        float every = 2.5f + 4f * Own(i, 1f), turn = Mathf.Floor(time / every + Own(i, 2f)), blink = Mathf.Repeat(time / every + Own(i, 2f), 1f) * every;
        Vector3 aim = to - Eyes[i].localPosition;
        if (!isStaring && Own(i, turn) < 0.25f) aim += new Vector3(Own(i, turn + 0.3f) - 0.5f, Own(i, turn + 0.6f) - 0.5f, 0f) * (2f * aim.magnitude);
        Quaternion goal = Quaternion.RotateTowards(eyesAt[i], Quaternion.LookRotation(aim), MostAside);
        Eyes[i].localRotation = Quaternion.Slerp(Eyes[i].localRotation, goal, 1f - Mathf.Exp(-delta * (isStaring ? 30f : 5f + 6f * Own(i, 4f))));
        float shut = isStaring ? 0f : Mathf.Clamp01(1f - Mathf.Abs(blink - 0.12f) / 0.1f);
        Lids[i].localRotation = lidsAt[i] * Quaternion.Euler(Mathf.Lerp(isStaring ? -14f : 22f * Own(i, 5f), 88f, shut), 0f, 0f);
    }
}
