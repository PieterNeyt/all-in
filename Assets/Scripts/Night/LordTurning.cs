using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The soul is in him, and he is still Gerald. Then his fingers grow around a bar, his head grows with his horns and his teeth, the seam opens, and his back fills the window. The iron bends before it breaks, and he steps out of the wall and stands up straight for the first time. Then he turns his head to you.
// Eight shots, each with one thing to look at. All places are seen from his window: x to the right, z into the room.
public class LordTurning : LordFilm
{
    // Of the piece that begins at Bursts, see LastDayTune.
    public const float Beat = 25600f / 48000f;
    // The shots begin: Gerald, his hand, his face, that sinks out of the light, his back grows, the bars, out of the wall, you.
    const float Claws = 3.2f, Changes = 6.6f, Sinks = 11.4f, Grows = 14.6f, Bars = 18.4f;
    // The music breaks open at the last of the blows.
    public const float Bursts = 23.2f;
    const float Outside = Bursts + 0.25f, Yours = Bursts + 12f * Beat;
    // A whole number of beats after Bursts, so that the next film begins on one.
    public const float Ends = Bursts + 20f * Beat;
    // When: something goes through him; his light goes out for a blink, and after it he is the one who grows; his face opens; he pushes, holds and pushes harder; the first bar goes; he is through; he stands; he looks at you.
    const float Jolt1 = 0.5f, Jolt2 = 1.5f, Jolt3 = 2.3f, Dark = Changes + 0.75f, Opens = Changes + 3.5f, Pushes = Bars + 0.7f, Holds = Pushes + 0.9f, Blow1 = Bursts - 5f * Beat, Blow2 = Bursts - 3f * Beat, Loose1 = Bursts - 1.35f, Through = Outside + 2.7f, Stands = Yours - 0.6f, Turns = Yours + 1.1f;
    // What grows does it in jerks: of his fingers, of his head and of his back.
    static readonly float[] Fingers = { Claws + 0.7f, Claws + 1.1f, Claws + 1.45f, Claws + 1.8f, Claws + 2.2f }, Heads = { Changes + 1.3f, Changes + 2.05f, Changes + 2.8f }, Backs = { Grows + 0.7f, Grows + 1.5f, Grows + 2.3f };
    // Of what he is at the end: his hand, and his head beside that of Gerald (see LordHead.Size and GeraldShape), and his back.
    const float HandFrom = 0.72f, HeadFrom = 0.72f, BackFrom = 0.62f;

    // Assets/Models/Window hole.prefab
    public GameObject Hole;

    protected override EndStage When => EndStage.Turning;
    protected override float Lasts => Ends;
    protected override (float, string)[] Says => new[] { (Through + 0.4f, "lord.whole"), (Turns + 1.25f, "lord.time") };
    // The first moment of every shot, for whoever takes pictures of them.
    public static readonly float[] Shots = { 0f, Claws, Changes, Sinks, Grows, Bars, Outside, Yours };

    protected override Sound[] Sounds => new[]
    {
        new Sound(0.1f, "Ritual bass", 0.45f, 0.6f), new Sound(Jolt1, "Bone cracks 1", 0.5f, 0.9f), new Sound(Jolt2, "Turn neck 2", 0.6f, 0.9f), new Sound(Jolt3, "Bone cracks 2", 0.7f, 0.8f), new Sound(Claws + 0.1f, "Iron trembles 1", 0.35f, 0.7f),
        new Sound(Fingers[0], "Bone cracks 1", 0.5f, 0.9f), new Sound(Fingers[1], "Bone cracks 2", 0.5f, 1f), new Sound(Fingers[2], "Bone cracks 1", 0.6f, 0.8f), new Sound(Fingers[3], "Bone cracks 2", 0.6f, 0.75f), new Sound(Fingers[4], "Bone cracks 1", 0.7f, 0.6f), new Sound(Claws + 0.9f, "Turn stretch", 0.45f, 0.8f),
        new Sound(Changes + 0.1f, "Heart beats", 0.6f, 0.9f), new Sound(Dark, "Turn spine", 0.6f, 0.9f), new Sound(Heads[0], "Turn ribs", 0.7f, 0.8f), new Sound(Heads[1], "Turn stretch", 0.8f, 0.7f), new Sound(Heads[1] + 0.05f, "Bone cracks 2", 0.7f, 0.7f), new Sound(Heads[2], "Turn neck 1", 0.8f, 0.6f), new Sound(Heads[2] + 0.1f, "Turn tear", 0.6f, 0.8f), new Sound(Opens, "Turn tear", 0.9f, 0.6f),
        new Sound(Sinks + 0.3f, "Heart beats", 0.6f, 0.7f), new Sound(Sinks + 1.1f, "Mask creaks 2", 0.5f, 0.6f), new Sound(Sinks + 2.4f, "Turn neck 1", 0.7f, 0.7f), new Sound(Sinks + 3.1f, "Bone cracks 2", 0.7f, 0.6f),
        new Sound(Grows + 0.3f, "Turn stretch", 0.7f, 0.6f), new Sound(Grows + 0.9f, "Rope snaps", 0.6f, 1.2f), new Sound(Grows + 1.4f, "Turn spine", 0.8f, 0.7f), new Sound(Grows + 1.9f, "Rope snaps", 0.7f, 1f), new Sound(Grows + 2.2f, "Turn tear", 0.6f, 0.6f), new Sound(Grows + 2.75f, "Turn jaw", 0.7f, 0.7f),
        new Sound(Pushes, "Iron trembles 2", 0.8f, 0.7f), new Sound(Pushes + 0.35f, "Rope creaks 3", 0.7f, 0.5f), new Sound(Blow1, "Loot clangs 2", 1f, 0.6f), new Sound(Blow1 + 0.1f, "Planks crack 1", 0.8f, 0.8f), new Sound(Blow2, "Loot clangs 3", 1f, 0.5f), new Sound(Blow2 + 0.08f, "Planks crack 2", 1f, 0.7f),
        new Sound(Loose1, "Iron falls", 0.9f, 1.2f, true), new Sound(Bursts, "Gate bangs open", 1f, 0.8f, true), new Sound(Bursts, "Planks crack 3", 1f, 0.6f), new Sound(Bursts + 0.35f, "Planks fall", 0.9f, 0.9f), new Sound(Bursts + 0.75f, "Iron falls", 1f, 0.9f), new Sound(Bursts + 0.5f, "Porcelain breaks 2", 0.7f),
        new Sound(Outside + 0.6f, "Body dragged", 0.7f, 0.6f), new Sound(Outside + 1.2f, "Bone cracks 2", 0.8f, 0.7f), new Sound(Through + 0.2f, "Turn spine", 1f, 0.7f), new Sound(Through + 1.1f, "Turn ribs", 0.7f, 0.7f), new Sound(Stands - 0.5f, "Turn stretch", 0.8f, 0.6f),
        new Sound(Turns, "Turn neck 2", 0.9f, 0.6f),
    };

    static readonly Vector3 HandAt = V(0.06f, 1.72f, 0.12f);

    // What flies off when the window goes: where it was and how it lay.
    struct Loose
    {
        public Transform Thing;
        public Vector3 At;
        public Quaternion Turn;
    }

    static readonly int[] Order = { 0, 1, 2, 9, 3, 8, 4, 7, 5, 6 };
    // Of the bent bars, left and right: how far from the middle they are at their ends and where they are bent the most, and how high that is.
    const float BarEnds = 0.105f, BarBends = 0.2f, BarHigh = 1.78f, Iron = -0.1f, IronMiddle = 2f;
    // The iron of the window, as one thing in the hands of whoever pushes it, and the two bars that he has bent already.
    Transform grid, window, hole, hung;
    readonly Transform[] bars = new Transform[2];
    Loose[] loose, stones;
    (Transform thing, Transform parent, Vector3 at, Quaternion turn, Vector3 size)[] whole = new (Transform, Transform, Vector3, Quaternion, Vector3)[0];
    Renderer[] gerald;
    Transform[] stitches;
    Vector3[] stitchAt;
    Quaternion[] stitchTurn;
    BlowBlood splinters, crumbs;
    Puffs dust;
    FilmRoom room;
    // And where the head of Gerald was when he was last seen.
    Vector3 stepped, headAt;
    float lampBright, stamped = -9f;
    // From the change on he is not behind his window any more, until the last day begins again.
    bool isGone, isAway;

    Vector3 W(float x, float y, float z) => window.TransformPoint(x, y, z);
    Vector3 W(Vector3 at) => window.TransformPoint(at);
    float Heading => window.eulerAngles.y;
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static LordStance Rests => LordPoses.Of(LordPose.Stand, 0f, 0f, 0f, 0f, 0f);
    static float Hits(float t, float at) => Mathf.Exp(-Mathf.Pow((t - at) / 0.09f, 2f));
    // At once, and then slower.
    static float Snap(float t, float at, float lasts) => 1f - Mathf.Pow(1f - Mathf.Clamp01((t - at) / lasts), 3f);

    // For whoever checks it: how far his hands are from what they hold, and how many things were in the way.
    public float Apart { get; private set; }
    public int Aside => room == null ? 0 : room.Count;

    protected override void Update()
    {
        base.Update();
        bool isBefore = LastDay.Now.State.Stage < EndStage.Turning;
        if (isGone && isBefore) Mend();
        // A chase that was kept begins without this film, and he is out of his window all the same.
        if (!isGone && !isAway && LastDay.Now.IsWayBack) Leave(true);
        else if (isAway && isBefore) Leave(false);
    }

    static Renderer[] Seen(Transform he) => he.GetComponentsInChildren<Renderer>(true).Where(part => part.enabled).ToArray();

    void Leave(bool isAway)
    {
        this.isAway = isAway;
        GeraldBody small = Shop.Now.Gerald.Body;
        if (isAway) lampBright = small.Bright;
        small.Bright = isAway ? 0f : lampBright;
        if (isAway) gerald = Seen(Shop.Now.Gerald.transform);
        Ghost(isAway);
        Find(Shop.Now.transform, "Hung").gameObject.SetActive(!isAway);
    }

    protected override void Rooms(float t) => House.Now.Fly(NightRing.Bedroom);

    protected override void Set()
    {
        window = Shop.Now.transform;
        // Skipped halfway and begun again: it has to be whole first.
        if (isGone) Mend();
        isGone = true;
        Transform he = Shop.Now.Gerald.transform, night = Find(window, "Gerald night");
        MeshRenderer[] parts = window.GetComponentsInChildren<MeshRenderer>().Where(p => !p.transform.IsChildOf(he) && !p.transform.IsChildOf(night)).ToArray();
        // What hangs there was hung around the small Gerald.
        hung = Find(night, "Hung");
        whole = parts.Select(p => (p.transform, p.transform.parent, p.transform.localPosition, p.transform.localRotation, p.transform.localScale)).ToArray();
        // Around its middle, so that it bulges and turns around that.
        grid = Holder("Grid", window, V(0f, IronMiddle, Iron));
        for (int i = 0; i < 2; i++) bars[i] = Holder("Bar", grid, V(Side(i) * BarEnds, IronMiddle, Iron));
        foreach (MeshRenderer part in parts)
        {
            if (part.name is "Bar L" or "Bar R") part.transform.SetParent(bars[part.name == "Bar L" ? 0 : 1], true);
            else if (part.name == "Bars") part.transform.SetParent(grid, true);
        }
        // Made in the place of the window: only its own middle says where it is.
        loose = parts.Where(p => !p.name.StartsWith("Bar")).Select(p => Taken(p.transform, p.bounds.center)).ToArray();
        hole = Instantiate(Hole, window).transform;
        House.Mark(hole, NightRing.Bedroom);
        stones = hole.Cast<Transform>().Where(part => part.name.StartsWith("Stone")).Select(part => new Loose { Thing = part, At = part.localPosition, Turn = part.localRotation }).ToArray();
        hole.gameObject.SetActive(false);
        gerald = Seen(he);
        lampBright = Shop.Now.Gerald.Body.Bright;
        stitches = Him.Bones.Stitches;
        (stitchAt, stitchTurn) = (Array.ConvertAll(stitches, s => s.localPosition), Array.ConvertAll(stitches, s => s.localRotation));
        (splinters, crumbs) = (new BlowBlood(Hunter.Now.Look.Turn.Chip, Stage, 46, 5f), new BlowBlood(Hunter.Now.Look.Turn.Chip, Stage, 26, 8f));
        dust = new Puffs(44, new Color(0.3f, 0.27f, 0.25f), 0.5f);
        House.Mark(Stage, -1);
        room = new FilmRoom(NightRing.Bedroom, window.position, window.rotation, V(-1.5f, 0.05f, 0.45f), V(1.5f, 3.4f, 4.3f), window);
        Him.Stepped += Stamps;
    }

    static float Side(int i) => i == 0 ? -1f : 1f;
    static Transform Find(Transform on, string name) => on.GetComponentsInChildren<Transform>(true).First(t => t.name == name);

    Transform Holder(string name, Transform on, Vector3 at)
    {
        Transform made = new GameObject(name).transform;
        made.SetPositionAndRotation(W(at), window.rotation);
        made.SetParent(on, true);
        return made;
    }

    Loose Taken(Transform part, Vector3 middle)
    {
        Transform holder = Holder("Loose", window, window.InverseTransformPoint(middle));
        part.SetParent(holder, true);
        return new Loose { Thing = holder, At = holder.localPosition, Turn = holder.localRotation };
    }

    protected override void Clear()
    {
        Him.Stepped -= Stamps;
        Size(1f, 1f, 1f, 5f);
        room.Back();
        dust.Gone();
        LastDayMusic.Now.Left = 1f;
        Shop.Now.Gerald.Body.Bright = 0f;
        for (int i = 0; i < stitches.Length; i++)
        {
            stitches[i].SetLocalPositionAndRotation(stitchAt[i], stitchTurn[i]);
            stitches[i].gameObject.SetActive(false);
        }
        // Skipped: the window is broken all the same.
        Break(Ends);
        Ghost(true);
    }

    // His ropes, his scales and what else hangs before his face.
    void Hang(bool isThere)
    {
        hung.gameObject.SetActive(isThere);
        foreach (var part in whole) if (part.thing.name.StartsWith("Scales")) part.thing.gameObject.SetActive(isThere);
    }

    // Of what he is at the end. Of his fingers so many are as long as they get.
    void Size(float back, float head, float hand, float fingers)
    {
        Him.Bones.Chest.localScale = Vector3.one * back;
        Him.Bones.Head.localScale = Vector3.one * (head / back);
        for (int i = 0; i < 2; i++)
        {
            Him.Bones.Arms[i].End.localScale = Vector3.one * hand;
            for (int f = 0; f < 5; f++)
            {
                float grown = Mathf.LerpUnclamped(0.5f, 1f, Mathf.Clamp(fingers - f, 0f, 1.2f));
                Him.Bones.Fingers[i * 10 + f * 2].localScale = V(1f, Mathf.LerpUnclamped(0.72f, 1f, grown * 2f - 1f), 1f);
                Him.Bones.Fingers[i * 10 + f * 2 + 1].localScale = V(1f, grown, 1f);
            }
        }
    }

    // In jerks, each a little too far: how many of them there have been.
    static float Jerks(float t, float[] at)
    {
        float sum = 0f;
        foreach (float one in at) if (t > one) sum += 1f - Mathf.Exp(-(t - one) * 9f) * Mathf.Cos((t - one) * 17f);
        return sum;
    }

    void Ghost(bool isGone)
    {
        // Not forceRenderingOff: the room gives that back as soon as somebody looks into it again.
        foreach (Renderer part in gerald) if (part != null) part.enabled = !isGone;
    }

    // As it was, for a last day that begins again.
    void Mend()
    {
        isGone = false;
        foreach (var part in whole)
        {
            part.thing.SetParent(part.parent, false);
            part.thing.SetLocalPositionAndRotation(part.at, part.turn);
            part.thing.localScale = part.size;
        }
        foreach (Loose one in loose) Destroy(one.Thing.gameObject);
        foreach (Transform bar in bars) Destroy(bar.gameObject);
        Destroy(grid.gameObject);
        Destroy(hole.gameObject);
        Hang(true);
        Shop.Now.Gerald.Body.Bright = lampBright;
        Ghost(false);
    }

    void Stamps(Vector3 at, float hard)
    {
        if (Since < Outside + 0.8f) return;
        (stepped, stamped) = (at, Since);
        Mixer.Here.Play("Loot thuds", at, 0.9f * hard);
    }

    // ---- What happens

    protected override void Play(float t, float delta)
    {
        room.Hide();
        bool isGerald = t < Claws || t >= Changes && t < Dark, isDark = t >= Dark - 0.07f && t < Dark + 0.09f;
        Ghost(!isGerald);
        Shop.Now.Gerald.Body.Bright = isGerald && !isDark ? lampBright : 0f;
        Hang(false);
        // One bar of nothing before the blow, and one beat when he looks at you.
        LastDayMusic.Now.Left = t < Bursts ? 1f - Rise(t, Bursts - 0.8f, 0.3f) : 1f - Rise(t, Turns - 0.25f, 0.2f) * (1f - Rise(t, Turns + Beat, 0.35f));
        Break(t);
        Him.Pinned = Mathf.Lerp(0.6f, 0.2f, Rise(t, Sinks + 1f, 0.6f));
        Him.Prey = View.transform.position;
        Apart = 0f;
        float head = Jerks(t, Heads) / Heads.Length, back = Jerks(t, Backs) / Backs.Length;
        Size(Mathf.LerpUnclamped(BackFrom, 1f, t < Grows ? 0f : back), Mathf.LerpUnclamped(HeadFrom, 1f, head), Mathf.LerpUnclamped(HandFrom, 1f, Jerks(t, Fingers) / Fingers.Length), t < Changes ? Jerks(t, Fingers) : 5f);
        if (isGerald) Suffers(t);
        else if (t < Changes) Holding(t);
        else if (t < Sinks) Changing(t, head);
        else if (t < Grows) Sinking(t);
        else if (t < Bars) Growing(t);
        else if (t < Outside) Pushing(t);
        else Coming(t);
        for (int i = 0; i < stitches.Length; i++) Snaps(i, t);
        splinters.Show(t - Bursts, W(0f, 1.8f, 0.15f), window.rotation * V(0f, 0.7f, 2.2f), window.position.y);
        crumbs.Show(t - Blow1, W(0.12f, 2.95f, 0.05f), window.rotation * V(0f, -0.2f, 0.5f), window.position.y);
        dust.Draw(View, NightRing.Bedroom, i => Dust(i, t));
        Shines(t);
    }

    // Behind the iron: his feet are hidden, so only his head counts.
    void Behind(LordStance s, Vector3 head)
    {
        Him.Show(s, W(0f, -1.4f, -0.6f), Heading, 0f);
        HeadTo(W(head));
    }

    // Where bar i is bent the most, now.
    Vector3 OnBar(int i, float lower = 0f) => bars[i].TransformPoint(Side(i) * BarBends * (1f - 0.35f * lower / 0.3f), BarHigh - IronMiddle - lower, 0.11f);

    // From the inside around it, with his fingers outwards.
    void Clutches(int i, float much, float lower = 0f)
    {
        Vector3 out_ = window.right * Side(i), at = OnBar(i, lower);
        LordGrip.Take(i, at, window.forward + out_ * 0.25f + Vector3.up * 0.2f, out_ - window.forward * 0.2f, much);
        if (much >= 1f) Apart = Mathf.Max(Apart, LordGrip.Gap(i, at));
    }

    // Still himself, and something goes through him. After GeraldBody, that sets all of him again in the next frame.
    void Suffers(float t)
    {
        Him.Show(Rests, W(0f, -9f, -0.6f), Heading, 0f);
        GeraldBody he = Shop.Now.Gerald.Body;
        headAt = window.InverseTransformPoint(he.Head.position);
        float jolts = 0f, side = 0f, shakes = Mathf.Sin(t * 41f) * Rise(t, 0.3f, 2.5f);
        foreach (float at in new[] { Jolt1, Jolt2, Jolt3, Dark - 0.15f })
        {
            float hit = Snap(t, at, 0.12f) * (1f - Rise(t, at + 0.15f, 0.6f));
            (jolts, side) = (jolts + hit, -side + hit);
        }
        he.Body.localRotation *= Quaternion.Euler(9f * jolts, 0f, 7f * side + 0.8f * shakes);
        he.Head.localRotation *= Quaternion.Euler(-20f * jolts, 14f * side + 1.5f * shakes, 22f * side);
        he.Face.Mouth.Show(Mathf.Clamp01(0.15f + jolts), 0f);
        he.Face.Skin.Show(Mathf.Clamp01(jolts), Mathf.Clamp01(0.3f + jolts));
    }

    // Between the bars, with nothing before it: one finger after the other grows, and then they shut.
    void Holding(float t)
    {
        LordStance s = Rests;
        float shuts = Rise(t, Fingers[4] + 0.45f, 0.35f), twitches = 0f;
        foreach (float at in Fingers) twitches += Hits(t, at + 0.05f);
        (s.Lean, s.Nod, s.Lids, s.Small, s.Spread) = (8f, 20f, 0.8f, 1f, 0.7f);
        s = s.Hands(V(-0.1f, -0.9f, 0.1f), Vector3.down, Vector3.left, 0.2f).Right(V(-0.1f, -0.5f, 0.4f), Vector3.up, Vector3.forward, 0.06f + 0.2f * twitches + 0.55f * shuts);
        Behind(s, V(-0.8f, 1.7f, -0.95f));
        LordGrip.Take(1, W(HandAt + V(0.008f * Mathf.Sin(t * 43f), 0f, 0f)), Vector3.up + window.right * 0.12f, window.forward);
    }

    // The head of Gerald becomes his: where it was, as big as it was, and then bigger, until it opens.
    void Changing(float t, float head)
    {
        LordStance s = Rests;
        float jerks = 0f, opens = Snap(t, Opens, 0.25f) * (1f - 0.75f * Rise(t, Opens + 0.55f, 0.5f)), hurts = 1f - Rise(t, Opens - 0.2f, 0.5f), shakes = Mathf.Sin(t * 47f) * 0.004f;
        for (int i = 0; i < Heads.Length; i++) jerks += Hits(t, Heads[i] + 0.06f) * (i % 2 == 0 ? 1f : -1f);
        (s.Beg, s.Small, s.Lids) = (hurts, 1f - Mathf.Clamp01(head), 0.25f * hurts);
        (s.Jaw, s.Split, s.Looks) = (0.12f + 0.75f * Mathf.Clamp01(Mathf.Abs(jerks)) + 0.5f * opens, 0.62f * opens, 1f);
        (s.Nod, s.Tilt, s.Turn) = (4f - 16f * Mathf.Abs(jerks), 26f * jerks, 12f * jerks);
        Behind(s, Vector3.Lerp(headAt, V(shakes, 1.8f, -0.62f), Rise(t, Heads[0], Heads[2] - Heads[0])));
    }

    // His face goes back out of the light, until there are only two eyes.
    void Sinking(float t)
    {
        LordStance s = Rests;
        float back = Rise(t, Sinks + 0.9f, 2.2f), breath = Mathf.Sin((t - Sinks) * 3.4f), goes = Rise(t, Sinks + 0.5f, 1.2f), cracks = Hits(t, Sinks + 2.45f);
        (s.Beg, s.Lids, s.Jaw) = (1f - goes, Mathf.Lerp(0.35f, 0f, goes), 0.08f + 0.05f * breath);
        (s.Nod, s.Tilt, s.Lean, s.Looks) = (8f - 6f * back, 12f - 20f * Snap(t, Sinks + 2.4f, 0.1f) * back + 6f * cracks, 6f, 1f);
        Behind(s, V(0f, 1.8f + 0.012f * breath, Mathf.Lerp(-0.62f, -1.15f, back)));
    }

    // Behind his own head his back comes up, and the seam between his halves opens and shuts.
    void Growing(float t)
    {
        LordStance s = Rests;
        float grows = Rise(t, Grows + 0.2f, 2.8f), jerks = Hits(t, Backs[0] + 0.05f) + Hits(t, Backs[1] + 0.05f) + Hits(t, Backs[2] + 0.05f), opens = Rise(t, Backs[2], 0.3f) * (1f - Rise(t, Backs[2] + 0.8f, 0.22f));
        (s.Lean, s.Belly, s.Chest) = (Mathf.Lerp(4f, 30f, grows), Mathf.Lerp(0f, 26f, grows) + 6f * jerks, Mathf.Lerp(0f, 34f, grows) + 9f * jerks);
        (s.Roll, s.Twist, s.Tilt) = (7f * jerks, 10f * jerks, 10f * grows - 16f * jerks);
        (s.Split, s.Ribs, s.Jaw, s.Looks) = (0.06f * grows + 0.55f * opens, 0.35f * opens, 0.12f + 0.4f * opens, 0.3f);
        s.Nod = 26f * (1f - opens);
        Behind(s, V(-0.05f + 0.03f * jerks, Mathf.Lerp(1.72f, 1.8f, grows), Mathf.Lerp(-0.62f, -0.5f, grows)));
        for (int i = 0; i < 2; i++) Clutches(i, i == 1 ? 1f : Rise(t, Grows + 0.4f, 0.5f), 0.3f);
    }

    // How hard he pushes. In between he only holds on.
    static float Force(float t) => 0.35f * Rise(t, Pushes, 0.5f) - 0.12f * Rise(t, Holds, 0.4f) + 0.3f * Snap(t, Blow1 - 0.05f, 0.3f) + 0.3f * Snap(t, Blow2 - 0.05f, 0.3f) + 0.17f * Rise(t, Bursts - 0.55f, 0.5f);

    void Pushing(float t)
    {
        LordStance s = Rests;
        float force = Force(t), winds = 0f, gone = Snap(t, Bursts, 0.25f), shakes = Mathf.Sin(t * 61f) * force * 0.01f;
        foreach (float blow in new[] { Blow1, Blow2, Bursts }) winds += Rise(t, blow - 0.45f, 0.28f) * (1f - Snap(t, blow - 0.1f, 0.12f));
        (s.Lean, s.Belly, s.Chest) = (16f + 12f * force - 10f * winds, 14f, 18f - 8f * winds);
        (s.Jaw, s.Split, s.Nod, s.Tilt, s.Looks) = (0.15f + 0.45f * force, 0.1f + 0.12f * force, 10f - 14f * winds, 8f * Mathf.Sin(t * 1.7f), 0.5f);
        (s.GripL, s.GripR) = (0.85f * (1f - gone), 0.85f * (1f - gone));
        Behind(s, V(shakes, 1.92f, -0.62f + 0.16f * force - 0.12f * winds + 0.1f * gone));
        for (int i = 0; i < 2; i++) if (i == 0 || t < Loose1) Clutches(i, t < Bursts ? 1f : 1f - Snap(t, Bursts, 0.1f));
        // The one that let go first: his hand grabs the frame.
        if (t >= Loose1) LordGrip.Take(1, W(0.42f, 1.9f, -0.02f), window.forward + window.right * 0.4f, window.right, Snap(t, Loose1 + 0.1f, 0.25f) * (1f - gone));
    }

    // Seen from the seat: how far he is out of the wall.
    static float Far(float t) => Mathf.Lerp(-1.05f, 1.35f, FilmTrack.At(new[] { Outside, 0f, Outside + 1.1f, 0.42f, Through, 1f }, t));

    // Through the wall as one goes through a door that is too low, and then every bone of him up.
    void Coming(float t)
    {
        float far = Far(t), low = 1f - Rise(t, Through - 0.5f, Stands - Through + 0.5f), straight = Rise(t, Stands - 0.8f, 0.7f), cracks = Hits(t, Through + 0.25f) + Hits(t, Through + 1.1f) + Hits(t, Stands - 0.45f), turns = Rise(t, Turns - 0.15f, 1.25f), notices = Rise(t, Turns + 1.1f, 0.12f);
        LordStance s = Rests;
        (s.Sink, s.Lean, s.Belly, s.Chest) = (0.8f * low - 0.04f * straight, 52f * low - 3f * straight, 22f * low - 4f * straight, 26f * low - 7f * straight - 5f * cracks);
        (s.Twist, s.Roll) = (9f * cracks * (low > 0.5f ? 1f : -1f), 6f * Mathf.Sin(t * 2.1f) * low);
        // Before that he looks past everybody.
        (s.Looks, s.Turn, s.Nod, s.Tilt) = (turns, -34f * (1f - turns), 14f * low - 8f * straight * (1f - turns) + 5f * turns, 12f * cracks + 15f * notices);
        (s.Jaw, s.Split, s.Ribs, s.Spread, s.Lids) = (0.1f + 0.2f * low + 0.1f * notices, 0.12f * low + 0.05f, 0.45f * Mathf.Sin(Mathf.Clamp01((t - Stands + 1.1f) / 1.2f) * Mathf.PI), 0.6f, 0.05f);
        s = s.Hands(Vector3.Lerp(V(0.12f, -1.44f, 0.06f), V(0.1f, -1f, 0.55f), low), Vector3.Slerp(Vector3.down, V(0.1f, -0.7f, 0.6f), low), V(-1f, 0f, -0.2f), 0.24f);
        Him.Show(s, W(0.04f * Mathf.Sin(t * 2.1f) * low, 0f, far), Heading, t < Through ? 0.9f : 0f);
        for (int i = 0; i < 2; i++)
        {
            // On both sides of the hole, until he is past it.
            float from = Outside + 0.15f + 0.3f * i, much = Snap(t, from, 0.3f) * (1f - Rise(t, Outside + 1.35f + 0.25f * i, 0.4f));
            LordGrip.Take(i, W(Side(i) * 0.68f, 1.75f + 0.25f * i, 0.24f), window.forward * 0.4f + window.right * Side(i), -window.forward, much);
        }
    }

    // Each of them holds until it is alone, whips out and falls.
    void Snaps(int i, float t)
    {
        int turn = Array.IndexOf(Order, i % Order.Length);
        float since = t - (Grows + 0.85f + 1.35f * Mathf.Pow(turn / (Order.Length - 1f), 0.75f));
        bool isThere = t >= Dark && since < 0.5f;
        stitches[i].gameObject.SetActive(isThere);
        if (!isThere) return;
        float side = i % 2 == 0 ? 1f : -1f, flies = Mathf.Max(0f, since);
        stitches[i].localPosition = stitchAt[i] + V(side * 0.34f * flies, 0.25f * flies - 3.4f * flies * flies, 0.55f * flies);
        stitches[i].localRotation = Quaternion.Euler(500f * flies, 260f * side * flies, 700f * side * flies) * stitchTurn[i];
    }

    // ---- The window: it bends, it crumbles, one bar goes, and then all of it

    void Break(float t)
    {
        float since = t - Bursts, floor = window.position.y, force = t < Pushes ? 0f : Force(t);
        hole.gameObject.SetActive(since >= 0f);
        for (int i = 0; i < loose.Length; i++)
        {
            Transform thing = loose[i].Thing;
            if (since <= 0f)
            {
                float jumps = 0.02f * (Hits(t, Blow1 + 0.04f) + 1.4f * Hits(t, Blow2 + 0.04f));
                thing.SetLocalPositionAndRotation(loose[i].At + Vector3.up * jumps * (0.4f + Own(i, 1f)), loose[i].Turn * Quaternion.Euler(jumps * 160f * (Own(i, 2f) - 0.5f), 0f, jumps * 160f * (Own(i, 3f) - 0.5f)));
                continue;
            }
            Fly(loose[i], i, since, floor);
        }
        for (int i = 0; i < stones.Length; i++) if (since > 0f) Fly(stones[i], i + 40, since, floor + 0.02f);
        for (int i = 0; i < 2; i++)
        {
            Vector3 rests = V(Side(i) * BarEnds, 0f, 0f);
            float leaves = t - Loose1;
            if (i == 1 && leaves > 0f)
            {
                // Over the shoulder of whoever looks.
                Flies(bars[i], W(V(BarEnds, IronMiddle, 0.05f)), window.rotation, window.rotation * V(0.62f, 0.9f, 4.4f), V(260f, 40f, 130f), leaves, floor + 0.05f);
                continue;
            }
            // Wider in the middle, while its ends stay in the stone.
            bars[i].localPosition = rests;
            bars[i].localRotation = Quaternion.Euler(0f, 0f, 0.4f * Mathf.Sin(t * 57f + i) * force);
            bars[i].localScale = V(1f + 0.55f * force, 1f, 1f + 1.1f * force);
        }
        if (since <= 0f)
        {
            float bulges = 0.02f * force + 0.07f * Rise(t, Blow2, 0.1f);
            grid.SetLocalPositionAndRotation(V(0f, IronMiddle, Iron + bulges), Quaternion.Euler(bulges * 40f, 0f, 0.4f * Mathf.Sin(t * 57f) * force));
            grid.localScale = V(1f + 0.06f * force, 1f, 1f);
            return;
        }
        Flies(grid, W(0f, IronMiddle, 0.14f), window.rotation * Quaternion.Euler(6f, 0f, 0f), window.rotation * V(-1.5f, 1f, 1.5f), V(112f, 60f, 96f), since, floor + 0.05f);
    }

    // To both sides, so that nothing lies where he puts his feet.
    void Fly(in Loose one, int i, float since, float floor)
    {
        float aside = one.At.x >= 0f ? 1f : -1f;
        Vector3 speed = V(aside * (0.9f + 1.1f * Own(i, 4f)), 0.4f + 1.5f * Own(i, 5f), 0.5f + 1.5f * Own(i, 6f)), spin = V(Own(i, 7f) - 0.3f, Own(i, 8f) - 0.5f, Own(i, 9f) - 0.5f) * 420f;
        Flies(one.Thing, W(one.At), window.rotation * one.Turn, window.rotation * speed, spin, since, floor + 0.04f);
    }

    // From the ends of the bars at every blow, a wall of it when it goes, and a little under his feet.
    (Vector3, float, float) Dust(int i, float t)
    {
        float since, lasts;
        Vector3 from, way;
        if (i < 14)
        {
            float blow = i < 7 ? Blow1 : Blow2;
            (since, lasts, from, way) = (t - blow, 1.6f, V((Own(i, 1f) - 0.5f) * 0.8f, i % 2 == 0 ? 2.95f : 1.15f, 0f), V((Own(i, 2f) - 0.5f) * 0.4f, -0.25f, 0.35f));
        }
        else if (i < 38) (since, lasts, from, way) = (t - Bursts, 3f + 3f * Own(i, 3f), V((Own(i, 1f) - 0.5f) * 1.3f, 0.5f + 2.3f * Own(i, 4f), 0.1f), V((Own(i, 2f) - 0.5f) * 1.4f, 0.25f * Own(i, 5f), 0.35f + 0.9f * Own(i, 6f)));
        else (since, lasts, from, way) = (t - stamped, 1.3f, window.InverseTransformPoint(stepped) + V(0f, 0.05f, 0f), Quaternion.Euler(0f, i * 60f, 0f) * V(0f, 0.08f, 0.5f));
        if (since <= 0f || since >= lasts) return (Vector3.zero, 0f, 0f);
        float gone = since / lasts, slows = 1f - Mathf.Exp(-2.4f * since);
        return (W(from + way * slows), 0.35f + (i is >= 14 and < 38 ? 1.5f : 0.6f) * Mathf.Sqrt(gone), (i is >= 14 and < 38 ? 0.55f : 0.35f) * (1f - gone) * Mathf.Clamp01(since * 12f));
    }

    // ---- Light, only of the film: one small lamp at what it is about, and a cold one behind it

    void Shines(float t)
    {
        Lord he = Him;
        Vector3 face = he.Face, side = window.right, ahead = window.forward;
        void Lit(Vector3 sheen, float strong, Vector3 rim, float cold)
        {
            (he.Sheen.transform.position, he.Sheen.intensity) = (sheen, strong);
            (he.Rim.transform.position, he.Rim.intensity) = (rim, cold);
        }
        (Key.transform.position, Key.color, Key.range, Key.intensity) = (W(0.5f, 2.6f, 0.8f), new Color(1f, 0.72f, 0.45f), 5f, 0.25f);
        if (t < Claws) (Key.intensity, he.Sheen.intensity, he.Rim.intensity) = (0.5f, 0f, 0f);
        else if (t < Changes)
        {
            Vector3 hand = W(HandAt);
            Lit(hand - side * 0.45f + Vector3.up * 0.1f + ahead * 0.6f, 2f, hand + side * 0.3f + Vector3.up * 0.3f - ahead * 0.35f, 3.5f);
            Key.intensity = 0.08f;
        }
        else if (t < Sinks)
        {
            // From below, where his lantern stood, and it goes out for a blink.
            bool isDark = t >= Dark - 0.07f && t < Dark + 0.09f;
            Lit(W(0.3f, 1.6f, 0.15f), isDark || t < Dark ? 0f : 1.5f, W(-0.4f, 2.6f, -1f), isDark || t < Dark ? 0f : 2.5f);
            (Key.transform.position, Key.intensity) = (W(0.25f, 1.75f, 0.4f), isDark ? 0f : t < Dark ? 1.4f : 0.4f);
        }
        else if (t < Grows)
        {
            // The light stays where it was, and he goes out of it. What is left is only at his eyes.
            float back = Rise(t, Sinks + 0.9f, 1.7f);
            Lit(Vector3.Lerp(W(0.3f, 1.6f, 0.15f), he.Bones.Head.TransformPoint(0f, 0.27f, 0.42f), back), Mathf.Lerp(1.3f, 0.09f, back), face - ahead * 0.5f + Vector3.up * 0.5f, 0.9f * (1f - back));
            Key.intensity = 0.1f * (1f - back);
        }
        else if (t < Bars) Lit(W(0.1f, 1.7f, 1.15f), 4.5f, he.Bones.Chest.position - side * 0.5f + Vector3.up * 0.75f - ahead * 0.45f, 6f);
        else if (t < Outside)
        {
            Key.intensity = 0.7f;
            Lit(face + side * 0.5f - Vector3.up * 0.2f + ahead * 1.3f, 5.5f, face - side * 0.5f + Vector3.up * 0.6f - ahead * 0.5f, 5f);
        }
        else if (t < Yours)
        {
            // Out of the hole, through the dust, along both sides of him.
            Lit(W(1.4f, 0.5f, 2.4f), 2.2f, W(-0.35f, 2.3f, 0.3f), 13f);
            (Key.transform.position, Key.color, Key.intensity) = (W(0.7f, 1f, 0.35f), new Color(0.72f, 0.82f, 1f), 1.6f);
        }
        else
        {
            Lit(face + side * 0.8f - Vector3.up * 0.35f + ahead * 1f, 1.5f + 1.1f * Rise(t, Turns, 1f), face - side * 0.7f + Vector3.up * 0.5f - ahead * 0.6f, 8f);
            Key.intensity = 0.5f;
        }
        House.MarkLamp(Key, NightRing.Bedroom);
    }

    // ---- From where it is seen

    protected override void Shot(float t, out Vector3 at, out Quaternion turn, out float wide)
    {
        Vector3 looks;
        float shake = 0f;
        if (t < Claws)
        {
            float near = Rise(t, 0f, Claws);
            (at, looks, wide) = (W(Vector3.Lerp(V(0.03f, 1.86f, 0.95f), V(0.02f, 1.92f, 0.55f), near)), W(0f, 1.98f, -0.45f), 46f);
        }
        else if (t < Changes)
        {
            float near = Rise(t, Claws, Changes - Claws);
            (at, looks, wide) = (W(Vector3.Lerp(V(-0.04f, 1.8f, 0.92f), V(0f, 1.8f, 0.8f), near)), W(HandAt + V(0f, 0.09f, 0f)), 38f);
        }
        else if (t < Sinks)
        {
            // Between the bars: nothing is before his face.
            float back = Rise(t, Heads[0], Heads[2] - Heads[0]);
            (at, looks, wide) = (W(Vector3.Lerp(V(0f, 2f, 0.02f), V(0f, 1.98f, 0.06f), back)), W(0f, Mathf.Lerp(2.05f, 2.03f, back), -0.5f), Mathf.Lerp(48f, 54f, back));
            shake = 0.5f * (Knock(t, Heads[1], 1f) + Knock(t, Heads[2], 1f) + Knock(t, Opens, 1.5f));
        }
        else if (t < Grows)
        {
            float near = Rise(t, Sinks, Grows - Sinks);
            (at, looks, wide) = (W(Vector3.Lerp(V(0f, 1.98f, 0.06f), V(0f, 2f, -0.02f), near)), W(0f, 2.05f, -0.9f), 46f);
        }
        else if (t < Bars)
        {
            float near = Rise(t, Grows, Bars - Grows);
            (at, looks, wide) = (W(Vector3.Lerp(V(0.06f, 1.5f, 0.6f), V(0.04f, 1.45f, 0.78f), near)), W(0f, 1.9f, -0.6f), 58f);
            shake = 0.4f * (Knock(t, Backs[0], 1f) + Knock(t, Backs[1], 1f) + Knock(t, Backs[2], 1.4f));
        }
        else if (t < Outside)
        {
            float back = Rise(t, Loose1, 1.2f);
            (at, looks, wide) = (W(Vector3.Lerp(V(-0.22f, 1.62f, 1f), V(-0.4f, 1.5f, 1.6f), back)), W(0f, 1.92f, -0.2f), 54f);
            shake = Knock(t, Blow1, 1f) + Knock(t, Blow2, 1.5f) + Knock(t, Bursts, 3f);
        }
        else if (t < Yours)
        {
            // On the floor, and it does not go along with him: he grows out of the picture.
            float back = Rise(t, Outside, Yours - Outside);
            (at, looks, wide) = (W(Vector3.Lerp(V(0.7f, 0.17f, 3.35f), V(0.6f, 0.14f, 3.75f), back)), W(0f, 1.25f, 0.9f), 58f);
            shake = Knock(t, Bursts, 2f) + 0.8f * Knock(t, stamped, 1f);
        }
        else
        {
            float near = Rise(t, Yours, Ends - Yours);
            (at, looks, wide) = (W(Vector3.Lerp(V(0.75f, 1.62f, 4f), V(0.6f, 1.64f, 3.55f), near)), W(0f, 2.5f, 1.4f), Mathf.Lerp(46f, 38f, near));
        }
        turn = Quaternion.LookRotation(looks - at) * Quaternion.Euler(shake, shake * 0.5f, shake * 0.3f);
    }
}
