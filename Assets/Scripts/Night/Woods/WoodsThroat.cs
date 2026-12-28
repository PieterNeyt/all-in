using UnityEngine;

// The way in and the way out. Inside it swallows whoever crawls through (WoodsFlesh.shader), and one of those in the wall is not dead yet. Outside it is the mouth of the Glutton: it lets them go at the beginning, and hangs open at the end.
public class WoodsThroat : WoodsPart
{
    // A wave every so many seconds, as WoodsSoundScore has it, how long it takes from deep inside to the lips, and how tight it gets.
    const float Gulps = 4.8f, GulpLasts = 2.3f, FirstGulp = 2.2f, Tight = 0.4f, Beats = 1.15f;
    // Metres to his face, and how long his lids take. His eyes come after you, always a little late.
    const float Wakes = 1.35f, Opens = 0.45f, Follows = 1.7f, Furthest = 34f, Upper = -60f, Lower = 15f;
    const float LampAhead = 2.1f;
    // How far his lower jaw comes up when he shuts. His lamp is seen from afar, but in between his teeth it would burn everything away: how much is left of it there, and from how far it is all of it.
    const float JawRises = 0.6f, LampInside = 0.45f, LampFrom = 1.5f, LampWhole = 9f;
    // Metres: still to be seen in the mist. In his own size: with every fold.
    const float Seen = 26f, Close = 3.5f;
    // From in between his teeth only the edge of his lips is left of his face.
    const float Within = 1.4f;
    // On the way back he is so much larger that everybody stands in him. How far he shuts with every bite, how much further for a moment, and how long that takes.
    const float Larger = 2f, Bite = 0.16f, Snaps = 0.3f, BiteLasts = 0.7f;

    public Transform Inside, Mouth;
    // Of the mouth: his lower teeth with his tongue, and what is behind him when there is no throat.
    public Transform Jaw, Gullet;
    // Of the one who opens his eyes: left and right.
    public Transform Sleeper;
    public Transform[] Balls, UpperLids, LowerLids;
    // Ahead in the flesh, at whoever crawls, and deep in the open mouth.
    public Light Ahead, Near, Deep;
    // Over the wet path, up to the trunk.
    public Light Beam;
    // The same light in the mist, see WoodsThroatGlow.shader.
    public Renderer Glow;
    public SkinnedMeshRenderer Lips;
    // Middle of the throat above its floor.
    public float Middle;

    static readonly int In = Shader.PropertyToID("_WoodsIn"), Out = Shader.PropertyToID("_WoodsOut"), Gulp = Shader.PropertyToID("_WoodsGulp"), Eye = Shader.PropertyToID("_WoodsEye"), Room = Shader.PropertyToID("_WoodsRoom");

    static readonly int Power = Shader.PropertyToID("_Power");

    float opened, ahead, near, deep, beam;
    bool isAwake;

    void Awake() => (ahead, near, deep, beam) = (Ahead.intensity, Near.intensity, Deep.intensity, Beam.intensity);

    public override void Show(WoodsMoment now)
    {
        bool isInside = now.Stage == WoodsStage.Throat || now.Stage == WoodsStage.Silence && now.Since < WoodsSpew.Shut, isLeaving = now.Stage == WoodsStage.Hush || now.Stage == WoodsStage.Chase;
        Inside.gameObject.SetActive(isInside);
        Mouth.gameObject.SetActive(isLeaving || now.Stage < WoodsStage.Holes && now.Eye.z < Seen);
        if (isInside) Swallow(now);
        if (!Mouth.gameObject.activeSelf) return;
        (Mouth.localPosition, Mouth.localScale) = isLeaving ? (WoodsMap.WayOut, Vector3.one * Larger) : (WoodsMap.Mouth, Vector3.one);
        Gullet.gameObject.SetActive(!isInside);
        Vector3 eye = (now.Eye - Mouth.localPosition) / Mouth.localScale.x;
        if (!isInside) Live(Mouth, eye, -99f, 0f, now.Since);
        float far = eye.magnitude;
        Lips.forceMeshLod = (short)(far < Within ? 2 : far < Close ? 0 : -1);
        float open = now.Stage switch
        {
            WoodsStage.Throat => 0f,
            WoodsStage.Silence => WoodsSpew.Open(now.Since),
            WoodsStage.Hush => Mathf.SmoothStep(0f, 0.35f, now.Since / WoodsTimes.Hush),
            WoodsStage.Chase => Mathf.SmoothStep(0.35f, 1f, now.Since / 1.5f) * Bitten(now.Since),
            _ => 0f,
        };
        Speak(open, now.Since);
        // Warm out of his throat, with his heart in it: that is where they have to go.
        float beat = isLeaving ? 0.55f + 0.45f * Mathf.Exp(-3f * Mathf.Repeat(now.Since, Beats)) : 0f;
        (Deep.intensity, Beam.intensity) = (deep * open * beat * Mathf.Lerp(LampInside, 1f, Mathf.InverseLerp(LampFrom, LampWhole, far)), now.Stage == WoodsStage.Chase ? beam * beat : 0f);
        Glow.enabled = now.Stage == WoodsStage.Chase;
        Glow.material.SetFloat(Power, beat * Mathf.Lerp(0.4f, 1f, open));
    }

    // How long there is left is only to be seen at him: with every bite he stays further shut.
    static float Bitten(float since)
    {
        float open = 1f;
        foreach (float bite in WoodsTimes.Bites)
        {
            float t = (since - bite) / BiteLasts;
            if (t > 0f) open -= Bite * Mathf.SmoothStep(0f, 1f, 2f * t) + (t < 1f ? Snaps * Mathf.Sin(t * Mathf.PI) : 0f);
        }
        return Mathf.Clamp01(open);
    }

    public override void Leave()
    {
        Inside.gameObject.SetActive(false);
        Mouth.gameObject.SetActive(false);
        (opened, isAwake) = (0f, false);
    }

    void Swallow(WoodsMoment now)
    {
        // The last wave throws everybody out.
        float since = now.Stage == WoodsStage.Throat ? now.Since : WoodsTimes.Throat + now.Since, gulp = Mathf.Repeat(since - FirstGulp, Gulps) / GulpLasts, beat = Mathf.Repeat(since, Beats);
        float wave = since < FirstGulp || gulp > 1f ? -99f : Mathf.Lerp(-WoodsMap.ThroatLong - 2f, 2.5f, gulp);
        Live(transform, now.Eye, wave, Tight * Mathf.Lerp(0.35f, 1f, now.Calm), since);
        Ahead.transform.localPosition = new Vector3(-0.35f * Mathf.Sin(now.Eye.z * 0.9f), Middle - 0.25f, Mathf.Min(now.Eye.z + LampAhead, -0.3f));
        Ahead.intensity = ahead * (0.75f + 0.35f * Mathf.Exp(-6f * beat));
        Near.transform.localPosition = now.Eye + new Vector3(0.12f, 0.14f, 0.1f);
        Near.intensity = near;
        Look(now);
    }

    // For WoodsFlesh.shader: whose flesh it is, and where the wave is in it.
    void Live(Transform whose, Vector3 eye, float wave, float tight, float since)
    {
        Shader.SetGlobalMatrix(In, whose.worldToLocalMatrix);
        Shader.SetGlobalMatrix(Out, whose.localToWorldMatrix);
        Shader.SetGlobalVector(Gulp, new Vector4(wave, tight, Mathf.Repeat(since, Beats), since));
        Shader.SetGlobalVector(Eye, eye);
        Shader.SetGlobalVector(Room, new Vector4(Middle, 0f, 0f, 0f));
    }

    // He only does it once somebody is right beside him, and never shuts them again.
    void Look(WoodsMoment now)
    {
        Vector3 to = transform.TransformPoint(now.Eye);
        isAwake |= (Sleeper.position - to).magnitude < Wakes;
        if (!isAwake) return;
        opened = Mathf.MoveTowards(opened, 1f, now.Delta / Opens);
        float lids = Mathf.SmoothStep(0f, 1f, opened);
        for (int i = 0; i < 2; i++)
        {
            UpperLids[i].localRotation = Quaternion.Euler(Upper * lids, 0f, 0f);
            LowerLids[i].localRotation = Quaternion.Euler(Lower * lids, 0f, 0f);
            Vector3 way = Balls[i].parent.InverseTransformPoint(to) - Balls[i].localPosition;
            Quaternion wanted = Quaternion.RotateTowards(Quaternion.identity, Quaternion.LookRotation(way), Furthest);
            Balls[i].localRotation = Quaternion.Slerp(Balls[i].localRotation, wanted, opened * (1f - Mathf.Exp(-Follows * now.Delta)));
        }
    }

    void Speak(float open, float since)
    {
        Jaw.localPosition = Vector3.up * (JawRises * (1f - open));
        float chews = 0.05f * Mathf.Sin(since * 1.9f) + 0.03f * Mathf.Sin(since * 3.1f);
        void Set(GluttonMouth.Shape shape, float much) => Lips.SetBlendShapeWeight((int)shape, 100f * much);
        Set(GluttonMouth.Shape.Jaw, Mathf.Clamp01(open + chews));
        Set(GluttonMouth.Shape.Left, 0.25f * Mathf.Sin(since * 0.8f));
        Set(GluttonMouth.Shape.Stretch, 0.3f * open);
        Set(GluttonMouth.Shape.Upper, 0.95f * open);
        Set(GluttonMouth.Shape.Lower, 0.85f * open);
        Set(GluttonMouth.Shape.Sneer, 0.4f + 0.6f * open);
        Set(GluttonMouth.Shape.Rear, open);
    }
}
