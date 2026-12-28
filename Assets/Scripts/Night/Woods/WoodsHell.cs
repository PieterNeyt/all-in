using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Hell behind the edge of the world: how far the sky hangs open, how all of it looks, the dead that drift, and the one who sits behind the sea. He is asleep until somebody stands at the edge.
public class WoodsHell : WoodsPart
{
    // How far the sky is open among the trees that come back, and seconds until it is once somebody sees it.
    const float Ajar = 0.32f, Opens = 5f;
    // Of the giant: seconds to lift his head, how far it turns and how slowly, how far he comes over the sea in the chase, and how far he sinks while he melts.
    const float Wakes = 7f, HeadTurns = 42f, HeadSpeed = 9f, Leans = 26f, Sinks = 38f;
    // He reaches when somebody has stood at the edge for a while, and again on the way back.
    const float Reaches = 9f, ReachTakes = 7f, ReachesAgain = 15f;
    // Metres a second of the dead, and how many metres until they come back.
    const float Drifts = 1.1f, DriftFar = 60f;

    // Of the glow of the sea on the trees, from far off.
    const float Shines = 2600f;

    static readonly int Hell = Shader.PropertyToID("_WoodsHell");

    // All of it that only stands there, by WoodsHellSetup.
    public GameObject World;
    public Transform Giant, Head, Jaw, Hand, Strands;
    public Light Beside;
    public Transform[] Ghosts;

    Volume look;
    VolumeProfile profile;
    float open, melt, loud, awake, reach;
    Quaternion headRest;
    Vector3 giantAt, handAt;
    Vector3[] ghostsAt;
    bool isIn;

    void Awake()
    {
        (headRest, giantAt, handAt) = (Head.localRotation, Giant.localPosition, Hand.localPosition);
        ghostsAt = System.Array.ConvertAll(Ghosts, g => g.localPosition);
        World.SetActive(false);
    }

    // For the sounds: how loud he roars now, from 0 to 1.
    public float Loud => loud;

    public override void Show(WoodsMoment now)
    {
        if (!isIn) Begin();
        bool isSeen = now.SeesHell, isChase = now.Stage == WoodsStage.Chase;
        if (World.activeSelf != isSeen) World.SetActive(isSeen);
        open = Mathf.MoveTowards(open, isSeen ? 1f : now.Stage == WoodsStage.Throat ? 0f : Ajar, now.Delta / Opens);
        melt = isChase ? Mathf.SmoothStep(0f, 1f, now.Since / 34f) : 0f;
        look.weight = open * Mathf.Lerp(0.75f, 1f, melt);
        if (isSeen)
        {
            Rise(now, isChase);
            Drift(now);
            Beside.intensity = Shines * open * (1f + 0.8f * loud);
        }
        Shader.SetGlobalVector(Hell, new Vector4(open, melt, loud, 1f));
    }

    public override void Leave()
    {
        if (!isIn) return;
        isIn = false;
        Destroy(look);
        Destroy(profile);
        World.SetActive(false);
        (open, melt, loud, awake, reach) = (0f, 0f, 0f, 0f, 0f);
        (Head.localRotation, Giant.localPosition, Hand.localPosition) = (headRest, giantAt, handAt);
        Shader.SetGlobalVector(Hell, Vector4.zero);
    }

    // Another game: hot lights, black shadows, no colour left but fire.
    void Begin()
    {
        isIn = true;
        profile = ScriptableObject.CreateInstance<VolumeProfile>();
        var colours = profile.Add<ColorAdjustments>(true);
        (colours.contrast.value, colours.saturation.value, colours.postExposure.value) = (24f, -12f, 0.12f);
        var parts = profile.Add<SplitToning>(true);
        (parts.shadows.value, parts.highlights.value, parts.balance.value) = (new Color(0.36f, 0.13f, 0.12f), new Color(0.92f, 0.56f, 0.28f), -10f);
        var bloom = profile.Add<Bloom>(true);
        (bloom.threshold.value, bloom.intensity.value, bloom.scatter.value, bloom.tint.value) = (1.05f, 0.75f, 0.74f, new Color(1f, 0.62f, 0.4f));
        profile.Add<Vignette>(true).intensity.value = 0.33f;
        var film = profile.Add<FilmGrain>(true);
        (film.intensity.value, film.response.value) = (0.38f, 0.6f);
        look = gameObject.AddComponent<Volume>();
        (look.isGlobal, look.priority, look.sharedProfile, look.weight) = (true, 40f, profile, 0f);
    }

    static float Pulse(float t, float from, float takes) => t < from || t > from + takes ? 0f : Mathf.Sin(Mathf.PI * Mathf.Sqrt((t - from) / takes));

    void Rise(WoodsMoment now, bool isChase)
    {
        bool isAwake = now.IsFrom(WoodsStage.Tree) || now.Eye.x < -3f || now.Stage == WoodsStage.Rim && now.Since > 14f;
        awake = Mathf.MoveTowards(awake, isAwake ? 1f : 0.12f, now.Delta / Wakes);
        float lifted = Mathf.SmoothStep(0f, 1f, awake), roar = now.Stage switch
        {
            WoodsStage.Rim => Pulse(now.Since, 15f, 5f),
            WoodsStage.Hush => 0f,
            WoodsStage.Chase => Mathf.Max(Pulse(now.Since, WoodsChase.Loose, 4.5f), Mathf.Max(Pulse(now.Since, 19f, 5f), Pulse(now.Since, 33f, 7f))),
            _ => 0f,
        };
        loud = Mathf.MoveTowards(loud, roar, now.Delta * 2f);

        // He looks at whoever sits here, and takes his time.
        Vector3 way = now.Eye - Giant.localPosition - Head.localPosition * Giant.localScale.x;
        Quaternion wanted = Quaternion.RotateTowards(Quaternion.identity, Quaternion.Inverse(Giant.localRotation) * Quaternion.LookRotation(way), HeadTurns) * Quaternion.Euler(-16f * loud, 0f, 7f * Mathf.Sin(now.Since * 0.21f) * now.Calm);
        Quaternion asleep = headRest * Quaternion.Euler(38f, 0f, 8f);
        Head.localRotation = Quaternion.RotateTowards(Head.localRotation, Quaternion.Slerp(asleep, wanted, lifted), HeadSpeed * (1f + 2f * loud) * now.Delta);
        Jaw.localRotation = Quaternion.Euler(4f + 5f * lifted + 34f * loud + 1.5f * Mathf.Sin(Time.time * 0.8f), 0f, 0f);

        // In the chase he comes after them himself, but he runs out before he is there.
        float comes = isChase ? Mathf.SmoothStep(0f, 1f, (now.Since - 6f) / 14f) : 0f, sinks = melt * melt;
        Giant.localPosition = giantAt + new Vector3(Leans * comes, 1.2f * Mathf.Sin(Time.time * 0.55f) + 7f * lifted - Sinks * sinks, 0f);
        Strands.localScale = new Vector3(1f, Mathf.Lerp(0.12f, 1.25f, melt), 1f);

        float since = now.Stage == WoodsStage.Rim ? now.Since - Reaches - 8f : isChase ? now.Since - ReachesAgain : -1f;
        reach = Mathf.Max(0f, since > 0f && since < ReachTakes ? Mathf.Sin(Mathf.PI * since / ReachTakes) : 0f);
        // Out of the sea, over it, and down.
        Hand.localPosition = handAt + new Vector3(9f * reach, 31f * Mathf.SmoothStep(0f, 1f, reach * 1.4f), 0f);
        Hand.localRotation = Quaternion.Euler(0f, 90f, 0f) * Quaternion.Euler(Mathf.Lerp(-30f, 62f, Mathf.Clamp01(since / ReachTakes)), 0f, 5f * Mathf.Sin(Time.time * 2f));
    }

    void Drift(WoodsMoment now)
    {
        for (int i = 0; i < Ghosts.Length; i++)
        {
            float far = Mathf.Repeat(Time.time * Drifts * (1f + 0.13f * i) + i * 17f, DriftFar);
            Vector3 at = ghostsAt[i] + new Vector3(far, 0.9f * Mathf.Sin(Time.time * 0.5f + i), 3f * Mathf.Sin(far * 0.16f + i * 2f));
            // Up out of the sea, and then over the ground.
            at.y += Mathf.Lerp(-7f, 0f, Mathf.SmoothStep(0f, 1f, far / 16f));
            Vector3 to = now.Eye - at;
            Ghosts[i].localPosition = at;
            Ghosts[i].localRotation = Quaternion.LookRotation(new Vector3(to.x, 0f, to.z)) * Quaternion.Euler(14f, 0f, 0f);
        }
    }
}
