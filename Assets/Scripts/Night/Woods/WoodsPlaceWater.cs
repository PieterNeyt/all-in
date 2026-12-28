using UnityEngine;

// Rain that falls upwards, out of the pools, and the mist between the trees. In the silence the drops hang still.
public class WoodsPlaceWater : WoodsPart
{
    // By WoodsPlaceRain and WoodsPlacePool: seconds that it has been rising, and how fast it goes now.
    static readonly int RiseId = Shader.PropertyToID("_WoodsRise"), StrengthId = Shader.PropertyToID("_Strength");
    const float Chased = 2.4f, Begins = 0.5f;

    // One mesh around whoever looks; the shader puts the drops in their place.
    public Renderer Rain;
    public Renderer[] Mists;
    // How strong every one of them is.
    public float[] Strengths;

    MaterialPropertyBlock block;
    float rise, speed;

    void Awake() => block = new MaterialPropertyBlock();

    public override void Show(WoodsMoment now)
    {
        Rain.enabled = now.Stage > WoodsStage.Throat;
        // Mist does not fold along with the trees.
        bool hasMist = now.Stage < WoodsStage.Chase;
        bool isWaiting = now.Stage == WoodsStage.Throat || now.Stage == WoodsStage.Silence && now.Since < WoodsTimes.FirstBreath, isStill = now.Stage == WoodsStage.Hush;
        // It stops at once, and it comes up slowly.
        speed = isStill || isWaiting ? 0f : Mathf.MoveTowards(speed, now.Stage == WoodsStage.Chase ? Chased : 1f, now.Delta * Begins);
        rise += now.Delta * speed;
        Shader.SetGlobalVector(RiseId, new Vector4(rise, speed));
        Rain.transform.localPosition = now.Eye;
        for (int i = 0; i < Mists.Length; i++)
        {
            block.SetFloat(StrengthId, isWaiting ? 0f : Strengths[i] * (0.75f + 0.25f * Mathf.Sin(rise * 0.4f + i * 2.1f)));
            Mists[i].SetPropertyBlock(block);
            Mists[i].enabled = hasMist;
        }
    }

    public override void Leave() => rise = speed = 0f;
}
