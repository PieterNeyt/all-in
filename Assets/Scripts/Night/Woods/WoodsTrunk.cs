using System.Collections.Generic;
using UnityEngine;

// The man who grew into the tree. As soon as you come from the rim he looks at you; near him he begs. With every root that comes out of him he gets more of the face of whoever sits at this computer.
public class WoodsTrunk : WoodsPart
{
    // Of the face, in the order of WoodsTrunkFace.Shapes; after them the four friends, by number of the body.
    public enum Shape { Jaw, Stretch, Upper, Sneer, Press, Shut, Plead, Friend }
    // Metres. Looks: he opens his eyes. Begins: he begs. Sees: from here on he is worth moving.
    const float Looks = 34f, Begins = 7.2f, Sees = 40f;
    // Degrees that his head and his eyes get around.
    const float HeadTurns = 20f, EyeTurns = 32f;
    // One scream, and the shortest time between two: as in WoodsSoundScore, so that mouth and voice are one.
    const float Cries = 2.4f, CriesEvery = 2f;
    const float Falls = 0.5f;
    // Seconds until the colour has gone out of him, once his heart is taken.
    const float Drains = 3.2f;
    // In the Hush: until he has the wrist, and when he lets go.
    const float Takes = 0.45f, Speaks = 0.7f, LetsGo = 3.7f;
    const string Name = "THE FIRST GUEST", Colour = "#c9a37a";
    static readonly Line Hum = Said("Mmm... mmmh... mmm..."), Begs = Said("Take it out. Please."), Needs = Said("Now it needs another.");

    public GameObject Whole;
    public SkinnedMeshRenderer Body, Face;
    public Transform Head, Heart, HeartStrings, Shoulder;
    public Transform[] Eyes;
    // Where both eyes go when his face is that of a friend: two for every body. And what else makes it his.
    public Vector3[] FriendEyes;
    public GameObject[] Friends;
    public WoodsTrunkRoot[] Roots;
    public WoodsTrunkGrip Arm;
    public WoodsTrunkVeins Veins;
    // Glow is in his chest. Key shines on him from aside, Cold from behind his shoulder, Wide on the rings.
    public Light Lamp, Key, Cold, Wide;
    public WoodsTrunkPallor[] Pallors;
    // Of the heart: where it sits, how far it comes out, and how large it looks in there.
    public Vector3 HeartIn, HeartOut;
    public float HeartLarge;

    readonly Vector3[] eyesAt = new Vector3[2];
    readonly float[] held = new float[4];
    Quaternion hangs;
    Vector3 looksAt;
    float time, beats, awake, like, cried, untilLook, untilBlink, fallen, wild, pulled, talked, bared, torn, key, cold, wide;
    int jerks;
    bool hasHummed, hasBegged, hasSpoken;
    Line? line;
    List<Plan.Syllable> syllables;

    static Line Said(string text) => new Line { Who = Speaker.Guest, IsRead = true, Text = text };

    void Awake()
    {
        hangs = Head.localRotation;
        (key, cold, wide) = (Key.intensity, Cold.intensity, Wide.intensity);
        for (int i = 0; i < 2; i++) eyesAt[i] = Eyes[i].localPosition;
        Leave();
    }

    public override void Leave()
    {
        (time, beats, awake, like, cried, untilLook, untilBlink, fallen, wild, pulled, talked, bared, torn, jerks) = (0f, 0f, 0f, 0f, 60f, 0f, 5f, 0f, 0f, 0f, 60f, 0f, 0f, 0);
        (hasHummed, hasBegged, hasSpoken, line, looksAt) = (false, false, false, null, HeartIn + Vector3.forward * 5f);
        System.Array.Clear(held, 0, held.Length);
        Head.localRotation = hangs;
        foreach (WoodsTrunkPallor pallor in Pallors) pallor.Show(0f);
        Whole.SetActive(false);
    }

    public override void Show(WoodsMoment now)
    {
        Vector3 eye = transform.InverseTransformPoint(transform.parent.TransformPoint(now.Eye));
        float far = (eye - HeartIn).magnitude;
        bool isThere = now.IsFrom(WoodsStage.Holes) && far < Sees;
        if (Whole.activeSelf != isThere) Whole.SetActive(isThere);
        if (!isThere) return;
        bool isTree = now.Stage == WoodsStage.Tree, isHush = now.Stage == WoodsStage.Hush, isDead = now.Stage == WoodsStage.Chase;
        // In the Hush nothing moves but his arm.
        float delta = isHush ? 0f : now.Delta;
        time += delta;
        cried += delta;
        talked += now.Delta;
        WoodsState state = Woods.Now.State;

        Cry(now, isTree);
        Talk(now, state, far);
        awake = Mathf.MoveTowards(awake, now.IsFrom(WoodsStage.Rim) && !isDead && far < Looks ? 1f : awake, delta * 0.45f);
        torn = Mathf.MoveTowards(torn, state.Heart >= 0 ? 1f : 0f, now.Delta / Drains);
        float scream = cried < Cries ? Mathf.SmoothStep(0f, 1f, cried / 0.12f) * (1f - Mathf.SmoothStep(0f, 1f, (cried - 1.5f) / (Cries - 1.5f))) : 0f, breath = isDead ? 0f : awake * WoodsPlaceBreath.At(WoodsMap.Trunk), pull = 0f;
        for (int i = 0; i < held.Length; i++)
        {
            held[i] = Mathf.MoveTowards(held[i], isTree && state.Hands[i] >= 0 ? 1f : 0f, delta * 4f);
            pull = Mathf.Max(pull, held[i]);
        }
        beats += delta * (isDead ? 0f : Mathf.Lerp(0.85f, 1.9f, now.Pulled));
        float beat = isDead ? 0f : WoodsTrunkHeart.Beat(beats);

        // Without a heart his chest falls in: both shapes the other way.
        Body.SetBlendShapeWeight(0, 100f * breath * (1f - torn) - 90f * torn);
        Body.SetBlendShapeWeight(1, -75f * torn + 100f * Mathf.Clamp01(0.45f * pull * (0.8f + 0.2f * Mathf.Sin(time * 13f)) + 0.8f * scream));
        Look(eye, scream, now.Calm, delta, isDead);
        Pose(now, scream, breath, pull, isDead, delta);
        LayRoots(now, isTree, beat, delta);
        ShowHeart(now, state, beat);
        Reach(now, state);
        if (!isHush) Veins.Pulse(beats, isDead ? 0.15f : Mathf.Lerp(0.55f, 1f, now.Pulled));
        foreach (WoodsTrunkPallor pallor in Pallors) pallor.Show(torn);
        Shine(state, scream, beat);
    }

    void Shine(WoodsState state, float scream, float beat)
    {
        Lamp.intensity = state.Heart >= 0 ? 0f : 0.08f + 0.12f * beat + 0.06f * bared;
        Key.intensity = key * (1f + 0.3f * scream - 0.35f * torn);
        Cold.intensity = cold * (1f + 0.6f * torn);
        Wide.intensity = wide * (1f - 0.45f * torn);
    }

    // ---- When

    // Just as WoodsSoundScore counts them.
    void Cry(WoodsMoment now, bool isTree)
    {
        if (!isTree) return;
        int done = Mathf.FloorToInt(now.Pulled * WoodsSoundScore.Jerks + 0.001f);
        if (done > jerks && cried >= CriesEvery) cried = 0f;
        jerks = done;
    }

    void Talk(WoodsMoment now, WoodsState state, float far)
    {
        if (now.Stage == WoodsStage.Tree)
        {
            if (!hasHummed && now.Since > 2.5f && !hasBegged) hasHummed = Say(Hum);
            if (!hasBegged && far < Begins && now.Since > 6f && now.Pulled < 1f && cried > Cries) hasBegged = Say(Begs);
        }
        if (now.Stage == WoodsStage.Hush && !hasSpoken && state.Heart >= 0 && now.Since > Speaks) hasSpoken = Say(Needs);
    }

    bool Say(Line said)
    {
        (line, syllables, talked) = (said, Manner.Syllables(said), 0f);
        NightWords.Now.Read(said, Name, Colour);
        return true;
    }

    // ---- His face

    void Look(Vector3 eye, float scream, float calm, float delta, bool isDead)
    {
        // His eyes jump, and always a little too late.
        if ((untilLook -= delta) <= 0f && awake > 0.3f && !isDead) (looksAt, untilLook) = (eye, 0.12f + 0.5f * Mathf.PerlinNoise1D(time * 1.7f));
        Vector3 way = looksAt - Head.localPosition;
        Quaternion wanted = isDead ? hangs * Quaternion.Euler(24f, 0f, 6f) : Quaternion.Slerp(hangs, Quaternion.RotateTowards(hangs, Quaternion.LookRotation(way) * Quaternion.Euler(-9f * scream, 0f, 7f), HeadTurns), awake);
        Vector3 shake = new Vector3(Mathf.PerlinNoise1D(time * 21f) - 0.5f, Mathf.PerlinNoise1D(time * 24f + 7f) - 0.5f, Mathf.PerlinNoise1D(time * 19f + 3f) - 0.5f) * (9f * scream * calm);
        // Wood does not turn fast.
        Head.localRotation = Quaternion.Slerp(Head.localRotation, wanted * Quaternion.Euler(shake), 1f - Mathf.Exp(-(isDead ? 5f : 1.1f + 12f * scream) * delta));
        for (int i = 0; i < 2; i++)
        {
            Eyes[i].localPosition = Vector3.Lerp(eyesAt[i], FriendEyes[Crew.Now.Me * 2 + i], like);
            Vector3 to = Quaternion.Inverse(Head.localRotation) * (looksAt - Head.localPosition) / Head.localScale.x - Eyes[i].localPosition;
            Quaternion on = Quaternion.RotateTowards(Quaternion.identity, Quaternion.LookRotation(to), EyeTurns);
            // Rolled up when he screams, and when it is over.
            Eyes[i].localRotation = Quaternion.Slerp(on, Quaternion.Euler(-30f, 0f, 0f), isDead ? 1f : 0.55f * scream);
        }
    }

    void Pose(WoodsMoment now, float scream, float breath, float pull, bool isDead, float delta)
    {
        // He changes in the scream, not between two.
        float wanted = now.Stage == WoodsStage.Tree ? now.Pulled >= 1f ? 1f : jerks / (float)WoodsSoundScore.Jerks * 0.92f : like;
        like = Mathf.MoveTowards(like, wanted, delta * (cried < Cries ? 0.45f : 0.12f));
        if ((untilBlink -= delta) < -0.5f) untilBlink = 4f + 7f * Mathf.PerlinNoise1D(time * 3.1f);
        float blink = untilBlink < 0f ? Mathf.Sin(Mathf.Clamp01(-untilBlink / 0.5f) * Mathf.PI) : 0f, shut = isDead ? 0.35f : Mathf.Clamp01(Mathf.Max(1f - awake, blink) * (1f - scream)), words = 0f;
        if (line != null && talked < line.Value.Length) (words, _) = Plan.MouthOf(syllables, talked);
        float hums = now.Stage == WoodsStage.Tree && !isDead ? 0.05f + 0.04f * Mathf.Sin(time * 1.3f) : 0f, jaw = isDead ? 0.4f : Mathf.Max(scream, Mathf.Max(0.55f * words, hums + 0.1f * breath)), strain = pull * (1f - scream);
        Set(Shape.Jaw, jaw);
        Set(Shape.Stretch, 0.35f * strain + 0.3f * scream);
        Set(Shape.Upper, 0.75f * scream);
        Set(Shape.Sneer, 0.95f * scream + 0.45f * strain);
        Set(Shape.Press, 0.5f * strain * (1f - words));
        Set(Shape.Shut, shut);
        Set(Shape.Plead, isDead ? 0.5f : awake * (0.75f + 0.25f * strain));
        int me = Crew.Now.Me;
        for (int i = 0; i < Friends.Length; i++)
        {
            float much = i == me ? like : 0f;
            Face.SetBlendShapeWeight((int)Shape.Friend + i, 100f * much);
            // What he wears grows out from under the bark.
            bool isSeen = much > 0.15f;
            if (Friends[i].activeSelf != isSeen) Friends[i].SetActive(isSeen);
            if (!isSeen) continue;
            float size = Mathf.Lerp(0.62f, 1f, (much - 0.15f) / 0.6f);
            Friends[i].transform.localScale = Vector3.one * size;
            Friends[i].transform.localPosition = new Vector3(0f, 0.02f * (1f - size), 0f);
        }
    }

    void Set(Shape shape, float much) => Face.SetBlendShapeWeight((int)shape, 100f * much);

    // ---- His chest

    void LayRoots(WoodsMoment now, bool isTree, float beat, float delta)
    {
        // It moves faster back than anybody pulled.
        float speed = delta > 0f ? (pulled - now.Pulled) / delta : 0f;
        pulled = now.Pulled;
        wild = Mathf.MoveTowards(wild, isTree && speed > 0.02f ? 1f : 0f, delta * 5f);
        if (now.Pulled >= 1f || now.Stage > WoodsStage.Tree) fallen = Mathf.MoveTowards(fallen, 1f, delta / Falls);
        for (int i = 0; i < Roots.Length; i++)
        {
            bool isThere = i < Woods.Now.RootCount;
            if (Roots[i].Whole.activeSelf != isThere) Roots[i].Whole.SetActive(isThere);
            if (isThere) Roots[i].Lay(now.Pulled, held[i], wild, fallen, beat, time, i);
        }
    }

    // Free of the roots it comes out by itself, on its last strings. From then on it is as large as in the hand.
    void ShowHeart(WoodsMoment now, WoodsState state, float beat)
    {
        bool isHis = state.Heart < 0;
        if (Heart.gameObject.activeSelf != isHis) Heart.gameObject.SetActive(isHis);
        bared = Mathf.MoveTowards(bared, now.Pulled >= 1f && isHis ? 1f : 0f, now.Delta * 0.7f);
        float along = Mathf.SmoothStep(0f, 1f, bared);
        Heart.localPosition = Vector3.Lerp(HeartIn, HeartOut, along) + Vector3.down * (0.012f * along * Mathf.Sin(time * 2.2f));
        Heart.localScale = Vector3.one * (Mathf.Lerp(HeartLarge, 1f, along) * (1f + 0.07f * beat));
        bool hasStrings = !isHis || bared > 0.02f;
        if (HeartStrings.gameObject.activeSelf != hasStrings) HeartStrings.gameObject.SetActive(hasStrings);
        if (!hasStrings) return;
        if (!isHis)
        {
            // What it hung on is torn off, and hangs out of the hole.
            HeartStrings.localPosition = HeartIn + new Vector3(0f, -0.03f, -0.02f);
            HeartStrings.localRotation = Quaternion.LookRotation(new Vector3(0.08f * Mathf.Sin(time * 1.4f), -1f, 0.75f));
            HeartStrings.localScale = new Vector3(0.55f, 0.55f, 0.38f);
            return;
        }
        Vector3 from = HeartIn + Vector3.back * 0.05f, way = Heart.localPosition - from;
        HeartStrings.localPosition = from;
        HeartStrings.localRotation = Quaternion.LookRotation(way);
        HeartStrings.localScale = new Vector3(0.8f, 0.8f, way.magnitude);
    }

    void Reach(WoodsMoment now, WoodsState state)
    {
        float much = 0f;
        Vector3 to = HeartOut + Vector3.forward * 0.3f;
        if (state.Heart >= 0 && now.IsFrom(WoodsStage.Hush))
        {
            Vector3 taker = transform.InverseTransformPoint(House.Now.World(Crew.Now.At(state.Heart)));
            // The wrist of whoever stands there with the heart in his hands.
            to = Vector3.MoveTowards(taker, HeartIn, 0.35f);
            to.y = 1.2f;
            // Afterwards the arm hangs, dead.
            if (now.Stage == WoodsStage.Hush) much = now.Since < LetsGo ? Mathf.Clamp01(now.Since / Takes) : Mathf.Lerp(1f, 0.3f, (now.Since - LetsGo) / 0.4f);
            else much = 0.3f;
        }
        Arm.Reach((to - Shoulder.localPosition) / Shoulder.localScale.x, much, now.Calm);
    }
}
