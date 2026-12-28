using System;
using System.Collections.Generic;
using UnityEngine;

// Eight seconds in which Gerald gets a part of himself back: he takes it, puts it where it belongs, it clicks, nothing happens for a moment, and then all of him does, and the window with him.
// Shop says which part and since when; everything here follows from that, so every computer shows the same. Friends in the bedroom see it from before the window, without a cut.
// After everybody who moves the view.
[DefaultExecutionOrder(49)]
public class GeraldGift : MonoBehaviour
{
    // Seconds. Grown is when he has his new body, and what comes after that is only his face.
    public const float Lasts = 8.4f, Has = 0.95f, Lifts = 1.5f, Puts = 2.45f, Clicks = 3.1f, Grows = 3.95f, Grown = 5.9f;
    // Which scene this is for SkipVote.
    const int Scene = 11;
    const float ViewComes = 1.1f, ViewGoes = 7.35f, Late = 0.3f;
    // Nobody stands between the view and him.
    const float Before = 2.1f;

    static readonly string[] Puttings = { "Gerald brain in", "Gerald leg in", "Gerald heart in", "Gerald behind in" };
    static readonly (float at, string name, float loud)[] Sounds = { (Grows, "Gerald grows", 0.85f), (Clicks + 0.02f, "Window shakes", 0.45f), (Grows + 0.25f, "Window shakes", 0.8f) };

    public GeraldMoves Moves;
    // From Good.Brain: the same thing as they brought, in the size that goes through his bars.
    public GameObject[] Parts;
    public Transform Stall;
    public Sparks Crumbs;

    readonly List<(Transform thing, Vector3 rest)> goods = new List<(Transform, Vector3)>();
    readonly List<Renderer> hidden = new List<Renderer>();
    readonly Vector3[] gripped = new Vector3[2];
    Vector3 stallRest;
    int part;
    float since = Lasts, before = Lasts, zoom, crumbled;
    bool isGory = true, hasView, hadControl, isAsking;

    public bool IsOn => since < Lasts;
    // The part is in him.
    public bool IsIn => since >= Clicks;
    // How far his new body is, a little too far at first.
    public static float GrownAt(float since)
    {
        float t = Mathf.Clamp01((since - Grows) / (Grown - Grows));
        if (t <= 0f || t >= 1f) return t;
        // In three pushes, each with a rest.
        float pushes = t + 0.055f * Mathf.Sin(t * 6f * Mathf.PI);
        return Mathf.SmoothStep(0f, 1f, pushes) + 0.07f * Mathf.Sin(Mathf.Clamp01((t - 0.55f) / 0.45f) * Mathf.PI);
    }

    void Awake()
    {
        stallRest = Stall.localPosition;
        foreach (Ware ware in GetComponentsInChildren<Ware>(true)) goods.Add((ware.transform, ware.transform.localPosition));
    }

    static float Rise(float t, float from, float lasts) => FilmTrack.Rise(t, from, lasts);
    static float Hump(float t) => t <= 0f || t >= 1f ? 0f : Mathf.Sin(t * Mathf.PI);

    // Every frame, before he moves.
    public void Show(Good with, float since)
    {
        (before, this.since) = (this.since, Mathf.Max(0f, since));
        part = with - Good.Brain;
        isGory = Settings.Gore.IsOn;
        if (!IsOn || since >= Clicks || part < 0)
        {
            foreach (GameObject one in Parts) if (one.activeSelf) one.SetActive(false);
            return;
        }
        for (int i = 0; i < Parts.Length; i++) if (Parts[i].activeSelf != (i == part)) Parts[i].SetActive(i == part);
        Parts[part].transform.SetLocalPositionAndRotation(At(since), Turned(since));
        Parts[part].transform.localScale = Vector3.one * (Mathf.Lerp(0.72f, 1f, Rise(since, 0.1f, 0.9f)) * (1f - 0.3f * Rise(since, Puts, Clicks - Puts)));
    }

    // ---- Where the part is, in the space of the window

    GeraldBody He => Moves.Body;
    float Eyes => He.OfHead(new Vector3(0f, 0.176f, 0f)).y;

    // Where it belongs.
    Vector3 Home => part switch
    {
        0 => He.OfHead(new Vector3(0f, 0.27f, 0.015f)),
        1 => new Vector3(0.13f, 0.98f, -0.4f),
        2 => He.OfChest(new Vector3(0.075f, -0.05f, 0.1f)),
        _ => new Vector3(0.02f, 1.02f, -0.6f),
    };

    // Beside him or above him, from where it is pushed.
    Vector3 Aims => part switch { 0 => He.OfHead(new Vector3(0f, 0.5f, 0.06f)), 1 => new Vector3(0.16f, 1.42f, -0.27f), 2 => He.OfChest(new Vector3(0.06f, -0.03f, 0.27f)), _ => new Vector3(0.24f, Mathf.Min(1.36f, Eyes - 0.24f), -0.34f) };

    Vector3 At(float t)
    {
        Vector3 offered = new Vector3(0.02f, 1.36f, 0.62f), between = new Vector3(0.01f, 1.45f, 0.02f), held = new Vector3(0.01f, 1.42f, -0.225f), shown = new Vector3(0.02f, Mathf.Max(1.44f, Eyes - 0.2f), -0.215f);
        Vector3 way = FilmTrack.Through(new[] { Key(offered, 0f), Key(between, 0.55f), Key(held, Has), Key(shown, Lifts), Key(shown + new Vector3(0f, 0.012f, 0f), Puts - 0.35f), Key(Aims, Puts), Key(Vector3.Lerp(Aims, Home, 0.22f), Puts + 0.3f), Key(Home, Clicks) }, t);
        return way;
    }

    static Vector4 Key(Vector3 at, float t) => new Vector4(at.x, at.y, at.z, t);

    Quaternion Turned(float t)
    {
        float look = Mathf.Sin((t - Has) * 2.6f) * Rise(t, Has, 0.4f) * (1f - Rise(t, Puts - 0.4f, 0.3f));
        Quaternion shown = Quaternion.Euler(4f * look, 22f * look, 5f * look), home = part switch { 1 => Quaternion.Euler(12f, 0f, 0f), 2 => Quaternion.Euler(-8f, 10f, 12f), 3 => Quaternion.Euler(0f, 180f, 0f), _ => Quaternion.identity };
        return Quaternion.Slerp(shown, home, Rise(t, Puts - 0.3f, 0.5f));
    }

    // Half of it, for the hand on each side.
    static readonly float[] Half = { 0.115f, 0.062f, 0.066f, 0.165f };

    // ---- What he does

    static GeraldHand Hand(int place, Vector3 at, Vector3 fingers, Vector3 palm, float side, float open, float haste, GeraldTouch with = GeraldTouch.Palm) =>
        new GeraldHand { Place = place, At = at, With = with, Fingers = fingers.normalized, Palm = palm, Open = open, Elbow = new Vector3(side, -0.6f, -0.3f), Haste = haste };

    public void Pose(ref GeraldPose p, Vector3 eye)
    {
        float t = since;
        p = new GeraldPose { Lean = 9f, Slump = 0.4f, Follows = 0.85f, Breath = 1.3f, Lamp = 1f, Haste = 1.5f, IsStaring = true };
        Vector3 it = At(Mathf.Min(t, Clicks));
        float wants = 1f - Rise(t, Has, 0.4f), holds = Rise(t, Has, 0.4f) * (1f - Rise(t, Puts - 0.2f, 0.3f)), pushes = Hump((t - Puts) / (Clicks - Puts + 0.25f));
        if (t < Clicks + 0.35f)
        {
            // Both hands out between his bars before anybody has offered it to him.
            for (int i = 0; i < 2; i++)
            {
                float side = i * 2f - 1f;
                Vector3 beside = part == 1 ? new Vector3(side * 0.06f, side * 0.13f, 0.01f) : new Vector3(side * Half[part], -0.02f, 0f), at = it + beside;
                at.z = Mathf.Min(at.z, 0.05f);
                if (at.z > -0.12f) at.x = Mathf.Clamp(at.x, -0.155f, 0.155f);
                // Behind him he lets go of it: he knows where it goes.
                if (t < Puts + 0.35f || part is 0 or 2) gripped[i] = at;
                else gripped[i] = new Vector3(side * (He.Build.Wide + 0.05f), 1.22f, -0.3f);
                Vector3 fingers = part == 0 && t > Puts - 0.2f ? new Vector3(-side * 0.35f, 0.9f, 0f) : new Vector3(-side * 0.2f, 0.25f, 0.95f);
                GeraldHand hand = Hand(240 + i, gripped[i], fingers, new Vector3(-side, 0.1f, 0f), side, 0.55f + 0.4f * wants, 1.9f);
                if (i == 0) p.Left = hand; else p.Right = hand;
            }
            (p.Looks, p.Lids, p.Brows) = (it, -0.28f, 0.9f);
            p.Lean += 5f * wants - 5f * holds + 6f * pushes * (part == 2 ? -1f : 1f);
            p.Shoulders = 0.35f * holds + 0.8f * pushes;
            p.Tilt = 10f * holds * Mathf.Sin((t - Has) * 1.9f);
            p.Nod = part == 0 ? 10f * Rise(t, Puts - 0.3f, 0.3f) : -3f * holds;
            if (part == 3) p.Shift = new Vector3(0f, 0.05f * Hump((t - Puts) / 0.5f) - 0.03f * Rise(t, Clicks - 0.12f, 0.12f), 0f);
            if (part == 1) p.Roll = -9f * pushes;
            if (t > Clicks) Click(ref p, t);
            return;
        }
        if (t < Grows)
        {
            // It fits. He listens to himself.
            (p.IsStill, p.Breath, p.Haste) = (true, 0f, 2f);
            (p.Looks, p.Lids, p.Brows, p.Tilt, p.Lean) = (eye, -0.3f, 0.7f, 7f, 5f);
            (p.Left, p.Right) = (Bar(-1f), Bar(1f));
            return;
        }
        float grows = Rise(t, Grows, 0.25f) * (1f - Rise(t, Grown - 0.35f, 0.7f)), pushed = Mathf.Abs(Mathf.Sin((t - Grows) / (Grown - Grows) * 3f * Mathf.PI));
        (p.Left, p.Right) = (Bar(-1f), Bar(1f));
        p.Haste = Mathf.Lerp(1.1f, 2f, grows);
        // Head back, chest out, and every push goes through all of him.
        p.Looks = Vector3.Lerp(eye, new Vector3(0f, 3.4f, 0.5f), grows);
        p.Nod = (-16f - 12f * pushed) * grows * (isGory ? 1f : 0.6f);
        (p.Shoulders, p.Lean, p.Slump) = ((0.3f + 0.6f * pushed) * grows, 9f - 13f * grows, 0.4f - 0.3f * grows);
        p.Shake = grows * 5f * Mathf.Sin(t * 29f) * (isGory ? 1f : 0.4f);
        p.Roll = grows * 5f * Mathf.Sin((t - Grows) * 4.6f);
        (p.Lids, p.Brows, p.Breath) = (Mathf.Lerp(0f, 0.8f * pushed, grows), 0.9f * grows, 1.2f + 1.4f * grows);
        // Soft and slow, for whoever cannot stand flashes.
        p.Lamp = 1f - grows * 0.42f * (0.5f + 0.5f * Mathf.Sin((t - Grows) * 6.5f));
        if (t > Grown - 0.1f) After(ref p, t, eye);
    }

    static GeraldHand Bar(float side)
    {
        GeraldHand hand = Hand(side < 0f ? 242 : 243, new Vector3(side * GeraldPlace.BarAt(1.52f), 1.52f, GeraldPlace.Bars), new Vector3(-side * 0.1f, 0.4f, 0.9f), new Vector3(-side, 0.05f, 0f), side, 0f, 1.8f, GeraldTouch.Fist);
        hand.Bar = (int)side;
        return hand;
    }

    void Click(ref GeraldPose p, float t)
    {
        float hit = Mathf.Exp(-(t - Clicks) * 7f);
        (p.Nod, p.Shoulders, p.Haste, p.Lids) = (-13f * hit, 0.9f * hit, 2.4f, -0.3f);
        p.Shift = new Vector3(0f, (part is 1 or 3 ? -0.03f : 0.015f) * hit, -0.025f * hit);
    }

    // What he makes of himself: every body its own way.
    void After(ref GeraldPose p, float t, Vector3 eye)
    {
        float s = t - Grown;
        int count = Mathf.RoundToInt(Moves.Growth.Stage);
        (p.Looks, p.Follows) = (eye, 0.92f);
        if (count == 1)
        {
            // He counts his fingers, and thanks them.
            if (s < 1f) (p.Looks, p.Left, p.Right) = (new Vector3(0f, 1.42f, -0.2f), Palms(-1f, 1.42f), Palms(1f, 1.42f));
            else (p.Left, p.Right, p.Nod) = (Fold(-1f), Fold(1f), 9f * Mathf.Abs(Mathf.Sin((s - 1f) * 7f)) * (1f - Rise(s, 1.9f, 0.4f)));
            p.Brows = 0.9f;
        }
        else if (count == 2)
        {
            // Down at them, from a height that is new for him too.
            p.Lean = -2f;
            if (s < 0.9f) (p.Looks, p.Follows) = (new Vector3(-0.3f, 0.7f, 0f), 1f);
            (p.Slump, p.Tilt, p.Lids) = (0f, 9f * Rise(s, 1f, 0.8f), -0.15f);
        }
        else if (count == 3)
        {
            // Come here, all of you.
            float wide = Rise(s, 0.1f, 0.5f) * (1f - Rise(s, 1.9f, 0.6f));
            (p.Left, p.Right) = (Welcome(-1f, wide), Welcome(1f, wide));
            (p.Lean, p.Tilt, p.Brows, p.Shift) = (9f + 5f * Rise(s, 0.6f, 0.8f), -8f, 0.8f, new Vector3(0f, 0f, 0.03f));
        }
        else
        {
            // Nothing. He breathes out once, and then his eyes open.
            (p.Lean, p.Slump, p.Nod, p.Breath, p.Haste, p.Brows) = (2f, 0f, 14f * (1f - Rise(s, 0.9f, 0.9f)), 0.5f, 0.7f, -0.3f);
            p.Lids = Mathf.Lerp(1f, 0f, Rise(s, 0.95f, 0.5f));
            p.Lamp = 0.75f + 0.25f * Rise(s, 1.6f, 0.8f);
        }
    }

    static GeraldHand Palms(float side, float high) => Hand(side < 0f ? 244 : 245, new Vector3(side * 0.085f, high, -0.2f), new Vector3(-side * 0.15f, 0.55f, 0.75f), new Vector3(0f, 0.75f, -0.6f), side, 0.9f, 1.3f);
    static GeraldHand Fold(float side) => Hand(side < 0f ? 246 : 247, new Vector3(side * 0.012f, 1.4f, -0.17f), new Vector3(0f, 0.95f, 0.3f), new Vector3(-side, 0f, 0f), side, 0.75f, 1.4f);
    static GeraldHand Welcome(float side, float wide) => wide < 0.05f ? Bar(side) : Hand(side < 0f ? 248 : 249, new Vector3(side * Mathf.Lerp(0.16f, 0.27f, wide), 1.5f, side < 0f ? -0.17f : -0.13f), new Vector3(side * 0.5f, 0.4f, 0.75f), new Vector3(-side * 0.25f, 0.6f, 0.75f), side, 0.95f, 1.2f);

    // From 0 to 1: how hard the window shakes.
    float Quake => Mathf.Max(0.5f * Hump((since - Clicks) / 0.5f), Rise(since, Grows, 0.3f) * (1f - Rise(since, Grown - 0.5f, 0.9f)));

    // ---- Every frame, after everybody

    void Update()
    {
        if (!IsOn) return;
        if (Session.Decides && isAsking && SkipVote.Now.IsSkipped) Shop.Now.EndGift();
    }

    void LateUpdate()
    {
        Shake();
        if (!IsOn)
        {
            if (isAsking) SkipVote.Now.End();
            isAsking = false;
            LeaveView();
            return;
        }
        if (!isAsking)
        {
            isAsking = true;
            SkipVote.Now.Begin(Scene);
        }
        bool isSeen = House.Now.Here == Night.Now.Bedroom;
        if (isSeen) Hear();
        // He says nothing, but it goes through his mouth.
        if (since < Grown + 0.6f)
        {
            float open = 0.35f * Hump((since - 0.2f) / 1.6f) + 0.9f * Mathf.Max(Hump((since - Clicks) / 0.4f), Rise(since, Grows, 0.2f) * (1f - Rise(since, Grown - 0.4f, 0.7f)));
            Moves.Face.Mouth.Show(open, 0f);
            Moves.Face.Skin.Show(open, Moves.Body.Brows);
        }
        if (isSeen && Crew.Now.IsIn && !Night.Now.IsDead(Crew.Now.Me) && !Hunter.Now.HoldsMe && !Passage.IsShut) Film();
        else LeaveView();
    }

    bool IsNow(float at) => before < at && since >= at && since - at < Late;

    void Hear()
    {
        Vector3 there = Moves.Head.position;
        foreach ((float at, string name, float loud) in Sounds) if (IsNow(at)) Mixer.Here.Play(name, there, loud);
        if (IsNow(Has - 0.1f)) Mixer.Here.Play("Wet slap", there, isGory ? 0.5f : 0.15f);
        if (IsNow(Clicks - 0.28f)) Mixer.Here.Play(Puttings[part], there, isGory ? 0.95f : 0.7f);
        if (IsNow(Grows + 0.5f) && Moves.Growth.Goes > 2) Mixer.Here.Play("Bar gives way", there, 0.8f);
    }

    void Shake()
    {
        float hard = IsOn ? Quake * (isGory ? 1f : 0.7f) : 0f, now = since;
        if (hard <= 0f && Stall.localPosition == stallRest) return;
        Stall.localPosition = stallRest + new Vector3(Mathf.Sin(now * 61f), Mathf.Abs(Mathf.Sin(now * 47f)), Mathf.Sin(now * 53f)) * (0.0055f * hard);
        for (int i = 0; i < goods.Count; i++)
        {
            float hops = Mathf.Abs(Mathf.Sin(now * (17f + i % 5 * 2.3f) + i * 1.7f));
            goods[i].thing.localPosition = goods[i].rest + Vector3.up * (0.017f * hard * hops * hops);
        }
        if (!IsOn) return;
        crumbled += hard * Time.deltaTime * 26f;
        int some = (int)crumbled;
        crumbled -= some;
        if (some > 0) Crumbs.Throw(some);
    }

    // ---- The view: out of his own eyes to before the window, back a little as he gets larger, and home again

    static readonly Vector4[] Ways = { new Vector4(0.24f, 1.62f, 1.12f, 0f), new Vector4(0.2f, 1.6f, 0.98f, Has), new Vector4(0.17f, 1.6f, 0.82f, Clicks), new Vector4(0.12f, 1.54f, 0.82f, Grows), new Vector4(-0.06f, 1.42f, 1.02f, Grown), new Vector4(0f, 1.46f, 0.94f, Lasts) };

    void Film()
    {
        Camera view = Crew.Now.View;
        Player mine = Crew.Now.Mine;
        if (!hasView) (hasView, zoom) = (true, view.fieldOfView);
        if (mine.HasControl) (hadControl, mine.HasControl) = (true, false);
        Hide();
        float own = Mathf.Max(1f - Rise(since, 0f, ViewComes), Rise(since, ViewGoes, Lasts - ViewGoes)), eyes = Eyes;
        Vector3 at = FilmTrack.Through(Ways, since), looks = Vector3.Lerp(new Vector3(0.02f, 1.47f, -0.3f), new Vector3(0f, eyes - 0.12f, -0.4f), Rise(since, Lifts - 0.5f, 1f));
        // Where it goes in, for a moment.
        if (part >= 0) looks = Vector3.Lerp(looks, new Vector3(Home.x * 0.5f, Mathf.Clamp(Home.y, 1.3f, 1.9f), -0.35f), 0.6f * Rise(since, Puts - 0.3f, 0.5f) * (1f - Rise(since, Grows - 0.2f, 0.6f)));
        Quaternion turn = transform.rotation * Quaternion.LookRotation(looks - at);
        if (!Settings.CalmCamera.IsOn) turn *= Quaternion.Euler(0.55f * Quake * Mathf.Sin(since * 31f), 0.45f * Quake * Mathf.Sin(since * 27f), 0.5f * Quake * Mathf.Sin(since * 23f));
        view.transform.SetPositionAndRotation(Vector3.Lerp(transform.TransformPoint(at), mine.Eye.position, own), Quaternion.Slerp(turn, mine.Eye.rotation, own));
        view.fieldOfView = Mathf.Lerp(56f, zoom, own);
    }

    // Friends who stand in front of it, and your own body, which the view has left.
    void Hide()
    {
        foreach (int body in Crew.Now.Playing)
        {
            Vector3 stands = transform.InverseTransformPoint(Crew.Now.Bodies[body].transform.position);
            if (Mathf.Abs(stands.x) > 1.2f || stands.z > Before) continue;
            foreach (Renderer one in Crew.Now.Bodies[body].GetComponentsInChildren<Renderer>())
            {
                if (one.forceRenderingOff) continue;
                one.forceRenderingOff = true;
                hidden.Add(one);
            }
        }
    }

    void LeaveView()
    {
        if (!hasView) return;
        hasView = false;
        foreach (Renderer one in hidden) if (one != null) one.forceRenderingOff = false;
        hidden.Clear();
        Crew.Now.View.fieldOfView = zoom;
        if (!Spectate.Now.IsOn) Crew.Now.View.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        if (hadControl && !Hunter.Now.HoldsMe && !GreatDoor.IsEnd && Night.Now.State.Phase != NightPhase.Stare) Crew.Now.Mine.HasControl = true;
        hadControl = false;
    }
}
