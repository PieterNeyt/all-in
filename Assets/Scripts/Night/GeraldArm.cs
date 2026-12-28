using System;
using UnityEngine;

// One arm of his. The hand goes to a place in a curve, slow at both ends, and stays on it when it moves. Everything in the space of the window.
[Serializable]
public class GeraldArm
{
    const float WristBends = 78f, Nearest = 0.15f, Folded = 0.08f, ElbowThick = 0.035f;
    static readonly Vector3 Below = new Vector3(0.27f, 0.99f, -0.42f), InTin = new Vector3(0.27f, 1.235f, -0.09f);
    const int PocketPlace = 900, TinPlace = 901;

    public float Side;
    public Transform Shoulder, Elbow, Hand;
    public Face.Shape Fingers;
    // By GeraldThing; nothing for those of the other hand.
    public Transform[] Things;

    // Metres, and how large the hand is: they grow. By GeraldBody.
    [NonSerialized] public float Upper = 0.3f, Lower = 0.27f, Size = 1f;
    [NonSerialized] public GeraldThing Has;
    // What comes in from the room or goes to it, instead of from below: he takes it and lets it go where everybody sees it.
    [NonSerialized] public bool IsOpenly, IsGiving;
    [NonSerialized] public Transform Goods;

    GeraldSpring3 wrist, bend;
    GeraldSpring open, pinch;
    Quaternion turn = Quaternion.identity, from;
    Vector3 start;
    int place = -1;
    float size = 1f, gone, lasts = 1f, lifted, shownOpen = -1f, shownPinch = -1f;
    bool isLate;

    public Vector3 Wrist => wrist.Now;
    public float Shown => shownOpen;
    public bool IsAt(int wanted) => place == wanted;
    // For so many seconds already.
    public bool IsThere(int wanted, float seconds) => place == wanted && !isLate && gone >= lasts + seconds;

    public Vector3 OffsetOf(GeraldTouch with) => Size * (with switch
    {
        GeraldTouch.Palm => new Vector3(0f, -0.06f, 0.018f),
        GeraldTouch.Tips => new Vector3(0f, -0.16f, 0.018f),
        GeraldTouch.Pinch => new Vector3(Side * 0.026f, -0.104f, 0.067f),
        GeraldTouch.Point => new Vector3(Side * 0.0195f, -0.141f, 0.091f),
        GeraldTouch.Rag => new Vector3(0f, -0.085f, 0.074f),
        _ => new Vector3(0f, -0.092f, 0.028f),
    });

    public static Quaternion TurnOf(Vector3 fingers, Vector3 palm) => Quaternion.LookRotation(Vector3.ProjectOnPlane(palm, fingers), -fingers);

    // Things only come and go where nobody sees it: below his plank, or in the tin.
    GeraldHand Fetching(GeraldHand wanted, GeraldThing thing)
    {
        bool isCoin = thing == GeraldThing.Coin;
        wanted.Place = isCoin ? TinPlace : PocketPlace;
        wanted.At = isCoin ? InTin : new Vector3(Below.x * Side, Below.y, Below.z);
        wanted.With = isCoin ? GeraldTouch.Pinch : GeraldTouch.Fist;
        (wanted.Fingers, wanted.Palm) = isCoin ? (new Vector3(0f, -1f, 0.12f), new Vector3(-0.5f, 0f, -1f)) : (new Vector3(0f, -1f, 0.2f), new Vector3(-Side, 0f, 0f));
        (wanted.Elbow, wanted.Open, wanted.Pinch) = (new Vector3(Side, 0.1f, -0.6f), isCoin ? 0f : 0.35f, isCoin ? 1f : 0f);
        return wanted;
    }

    public void Show(GeraldHand wanted, Vector3 shoulder, Quaternion body, float haste, float delta, bool isCut)
    {
        isLate = false;
        if (wanted.Holds != Has && !IsOpenly)
        {
            isLate = true;
            GeraldThing thing = Has != GeraldThing.None ? Has : wanted.Holds;
            float speed = wanted.Haste;
            wanted = Fetching(wanted, thing);
            wanted.Haste = Mathf.Max(1.15f, speed);
            if (isCut || place == wanted.Place && gone >= lasts) Take(Has != GeraldThing.None ? GeraldThing.None : thing);
        }
        Quaternion to = TurnOf(wanted.Fingers, wanted.Palm);
        Vector3 at = wanted.At - to * OffsetOf(wanted.With);
        if (place != wanted.Place)
        {
            (place, gone, start, from) = (wanted.Place, 0f, wrist.Now, turn);
            lasts = (0.3f + 0.85f * Vector3.Distance(start, at)) / Mathf.Max(0.3f, wanted.Haste * haste);
        }
        gone += delta;
        float t = Mathf.Clamp01(gone / lasts), s = t * t * t * (t * (t * 6f - 15f) + 10f), far = Vector3.Distance(start, at);
        // From below, or to there: around the edge of his plank. Otherwise only a little out of the straight line.
        bool isAround = Mathf.Min(start.y, at.y) < GeraldPlace.Plank - 0.02f && Mathf.Max(start.y, at.y) > GeraldPlace.Plank;
        Vector3 line = (start + at) / 2f, over = isAround ? new Vector3(Side * 0.31f, GeraldPlace.Plank + 0.02f, GeraldPlace.Edge - 0.085f) - line : new Vector3(Side * 0.03f, 0.01f, 0f) * Mathf.Min(1f, far / 0.35f);
        Vector3 goes = Vector3.Lerp(start, at, s) + over * (4f * s * (1f - s)), joint = Shoulder.parent.localPosition + body * shoulder;
        // In front of his own shoulder and not through it.
        Vector3 near = goes - joint;
        if (near.magnitude < Nearest) goes.z += Mathf.Sqrt(Nearest * Nearest - near.x * near.x - near.y * near.y) - near.z;
        if (isCut)
        {
            (gone, s) = (lasts, 1f);
            goes = at;
            wrist.Rest(at);
            bend.Rest(wanted.Elbow);
            turn = to;
        }
        wrist.Step(goes, 26f, 0.9f, delta);
        turn = Quaternion.Slerp(turn, Quaternion.Slerp(from, to, s), 1f - Mathf.Exp(-20f * delta));
        // An elbow that would go through the plank goes out and up.
        Vector3 pole = bend.Step(wanted.Elbow, 6f, 1f, delta).normalized + new Vector3(Side * 0.7f, 1f, -0.3f) * lifted;

        Shoulder.localPosition = shoulder;
        (Elbow.localPosition, Hand.localPosition, Hand.localScale) = (Vector3.down * Upper, Vector3.down * Lower, Vector3.one * Size);
        Quaternion inside = Quaternion.Inverse(body);
        Vector3 way = wrist.Now - joint;
        if (way.magnitude < Folded) way = way.normalized * Folded;
        Reaching.Solve(inside * way, inside * pole, Upper, Lower, out Quaternion upper, out Quaternion lower);
        (Shoulder.localRotation, Elbow.localRotation) = (upper, lower);
        Vector3 elbow = joint + body * upper * Vector3.down * Upper;
        float deep = Mathf.Min(GeraldPlace.Plank + ElbowThick - elbow.y, elbow.z - GeraldPlace.Edge + ElbowThick);
        lifted = Mathf.Clamp(lifted + (deep > 0f ? deep * 90f : -0.6f) * delta, 0f, 2f);
        Quaternion arm = body * upper * lower, hand = turn;
        float bent = Vector3.Angle(arm * Vector3.down, hand * Vector3.down);
        if (bent > WristBends) hand = Quaternion.Slerp(Quaternion.FromToRotation(hand * Vector3.down, arm * Vector3.down) * hand, hand, WristBends / bent);
        Hand.localRotation = Quaternion.Inverse(arm) * hand;

        // Fingers are there just before the hand.
        float o = open.Step(wanted.Open, 13f, 0.9f, delta), p = pinch.Step(wanted.Pinch, 13f, 0.95f, delta);
        if (isCut) (open.Now, pinch.Now) = (o, p) = (wanted.Open, wanted.Pinch);
        if (Mathf.Abs(o - shownOpen) > 0.004f || Mathf.Abs(p - shownPinch) > 0.004f) Fingers.Show(shownOpen = Mathf.Clamp(o, 0f, 1.05f), shownPinch = Mathf.Clamp(p, 0f, 1.05f));
        if (Has != GeraldThing.Goods) return;
        size = Mathf.MoveTowards(size, IsGiving ? 0f : 1f, delta / 0.16f);
        if (size > 0f) Goods.localScale = Vector3.one * size;
        else Take(GeraldThing.None);
    }

    public void Take(GeraldThing thing)
    {
        if (Has != GeraldThing.None && Has != GeraldThing.Goods) Things[(int)Has].gameObject.SetActive(false);
        if (Has == GeraldThing.Goods) UnityEngine.Object.Destroy(Goods.gameObject);
        Has = thing;
        if (Has == GeraldThing.None) return;
        (Has == GeraldThing.Goods ? Goods : Things[(int)Has]).gameObject.SetActive(true);
        size = 1f;
    }

    // Out of somebody else's hand.
    public void Appear()
    {
        Take(GeraldThing.Goods);
        size = 0.05f;
    }

    // For whoever measures.
    public Vector3 PointOf(GeraldTouch with) => wrist.Now + turn * OffsetOf(with);
}
