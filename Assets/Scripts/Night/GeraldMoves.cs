using System;
using UnityEngine;

// What Gerald does, from one moment to the next: he answers what happens, and otherwise finds something to do. GeraldActs knows how it looks, GeraldBody does it. GeraldSenses calls Step every frame that he can be seen.
// After Voice, which only moves the mouth.
[DefaultExecutionOrder(21)]
public class GeraldMoves : MonoBehaviour
{
    // Seconds: every so often another chore, and how long he goes on looking at you after a line.
    public const float ChoreEvery = 15f;
    const float Lingers = 1.15f, GoodsLast = 0.7f, PeekLasts = 3.5f, WakesAt = 10.3f, WakeLasts = 3.2f, ReliefLasts = 2.6f;
    // From how many coins something is dear, and when it is the dearest there is.
    const float Dear = 6f, Dearest = 20f;
    // How big a thing is that he can hold up.
    const float Biggest = 0.15f;
    const int CoinsUp = 20, CoinsDown = 21, CoinsSweep = 22, CoinsBack = 23;
    static readonly Vector3 Heap = new Vector3(0.1f, GeraldPlace.Plank, -0.2f);

    public GeraldBody Body;
    public GeraldGrowth Growth;
    public GeraldGift Gift;
    // Those he lays on the plank when he counts.
    public GameObject[] Counted;

    // He heard something: stands still until it is over.
    [NonSerialized] public bool IsHushed;
    // By GeraldSenses: somebody is right in front of him, somebody wants something from him, that one says something now, and the demon is in the hall.
    [NonSerialized] public bool IsNear, IsAttending, IsTalkedTo, IsInDanger;

    GeraldAct answer = GeraldAct.Rest;
    GeraldAct doing = GeraldAct.Rest;
    GameObject brought;
    float since, worth, broughtWorth, goodsFor, goodsSince, hushed, duck = -1f, hides, peeks, relief, wake = 9f, attended, said, saying, listened, nodded = 9f;
    float side = 1f;
    int laid;
    bool isSwept, wasTalkedTo;
    Mime mime;
    Vector3 goods, eye;
    GeraldPose pose;

    public Face Face => Body.Face;
    public Transform Head => Body.Head;
    public GeraldPose Pose => pose;
    public GeraldAct Doing => doing;
    public bool IsDucked => duck >= 0f;

    void Awake() => eye = new Vector3(0f, 1.6f, 2f);

    // ---- What happens to him

    public void Greet() => Answer(GeraldAct.Greet);
    public void Wave() => Answer(GeraldAct.Wave);
    public void TooDear() => Answer(GeraldAct.TooDear);

    public void Sold(GameObject thing, int worth)
    {
        if (IsDucked) return;
        // He has only so many hands: the dearest is next.
        if (answer is GeraldAct.Sold or GeraldAct.Bought && since < GeraldActs.Length(answer))
        {
            if (brought == null || worth > broughtWorth) (brought, broughtWorth) = (thing, worth);
            return;
        }
        this.worth = worth;
        Answer(GeraldAct.Sold);
        Carry(thing);
    }

    public void Bought(GameObject thing)
    {
        if (IsDucked) return;
        Answer(GeraldAct.Bought);
        Carry(thing);
    }

    public void LooksAt(Vector3 place)
    {
        if (goodsFor <= 0f) goodsSince = 0f;
        (goods, goodsFor) = (transform.InverseTransformPoint(place), GoodsLast);
    }

    public void Poked() => (mime, said, saying) = (Mime.Flinch, 0f, 0.9f);

    // On every screen where the words are.
    public void Speaks(Lines.Entry entry, float seconds) => (mime, said, saying) = ((Mime)Enum.Parse(typeof(Mime), entry.act), 0f, seconds + Lingers);

    // He is gone before the scream is over.
    public void Scared()
    {
        if (IsDucked && peeks < 0f) return;
        (duck, peeks, hides, answer, brought) = (IsDucked ? 0.3f : 0f, -1f, 3.4f + 1.8f * UnityEngine.Random.value, GeraldAct.Rest, null);
    }

    void Answer(GeraldAct act)
    {
        if (!Gift.IsOn && !IsDucked && !IsHushed) (answer, since) = (act, 0f);
    }

    void Carry(GameObject thing)
    {
        GeraldArm hand = Body.Right;
        if (hand.Has == GeraldThing.Goods) hand.Take(GeraldThing.None);
        var holder = new GameObject("Held up").transform;
        holder.SetParent(hand.Hand, false);
        // Upright on a flat hand.
        holder.SetLocalPositionAndRotation(hand.OffsetOf(GeraldTouch.Palm) / hand.Size + new Vector3(0f, -0.012f, 0.002f), Quaternion.LookRotation(Vector3.down, Vector3.forward));
        GameObject copy = Instantiate(thing, Vector3.zero, Quaternion.identity);
        foreach (Collider solid in copy.GetComponentsInChildren<Collider>()) Destroy(solid);
        Renderer[] parts = copy.GetComponentsInChildren<Renderer>();
        Bounds all = parts[0].bounds;
        foreach (Renderer part in parts) all.Encapsulate(part.bounds);
        float big = Mathf.Min(1f, Biggest / Mathf.Max(all.size.x, all.size.y, all.size.z));
        copy.transform.SetParent(holder, false);
        copy.transform.localScale = Vector3.one * big;
        copy.transform.localPosition = new Vector3(-all.center.x, -all.min.y, -all.center.z) * big;
        holder.gameObject.SetActive(false);
        hand.Goods = holder;
    }

    // ---- Every frame

    // Nobody sees him: time goes on and nothing else. The next picture is there at once.
    public void Pass(float delta)
    {
        Count(delta);
        Body.Cut();
    }

    // Clock is the same for everybody. Eye is whom he has in front of him, in the world.
    public void Step(float delta, double clock, Vector3? eye)
    {
        Count(delta);
        if (eye != null) this.eye = transform.InverseTransformPoint(eye.Value);
        Choose(clock);
        Growth.Bend(ref pose, clock, IsNear && !Gift.IsOn, IsHushed || IsDucked || Gift.IsOn || said < saying);
        Voice voice = Voice.Of(Speaker.Gerald);
        if (voice != null) voice.Brows = Body.Brows;
        Body.Show(pose, delta);
    }

    void Count(float delta)
    {
        since += delta;
        said += delta;
        wake += delta;
        relief -= delta;
        goodsFor -= delta;
        goodsSince += delta;
        nodded += delta;
        attended = IsAttending ? attended + delta : 0f;
        if (IsHushed && hushed == 0f) side = UnityEngine.Random.value < 0.5f ? -1f : 1f;
        hushed = IsHushed ? hushed + delta : 0f;
        listened = IsTalkedTo ? listened + delta : 0f;
        if (wasTalkedTo && !IsTalkedTo) nodded = 0f;
        wasTalkedTo = IsTalkedTo;
        if (IsInDanger && !IsDucked && !Gift.IsOn) Scared();
        if (IsDucked) Hide(delta);
    }

    void Hide(float delta)
    {
        duck += delta;
        if (peeks < 0f)
        {
            if ((hides -= delta) <= 0f) peeks = 0f;
            return;
        }
        if ((peeks += delta) < PeekLasts) return;
        // Still there: down again, and longer.
        if (IsInDanger) (duck, peeks, hides) = (0.3f, -1f, 5f + 3f * UnityEngine.Random.value);
        else (duck, relief) = (-1f, ReliefLasts);
    }

    void Choose(double clock)
    {
        int slot = (int)(clock / ChoreEvery);
        uint seed = (uint)slot * 7919u + 13u;
        float now = (float)(clock % 4096.0), t = (float)(clock - slot * (double)ChoreEvery) - 1.6f * GeraldActs.Chance(seed, 20);
        pose = GeraldActs.Rest(t, seed, now);
        GeraldArm right = Body.Right;
        right.IsOpenly = right.IsGiving = false;
        if (Gift.IsOn)
        {
            (doing, answer, duck) = (GeraldAct.Gift, GeraldAct.Rest, -1f);
            Gift.Pose(ref pose, eye);
            return;
        }
        if (IsDucked)
        {
            doing = GeraldAct.Duck;
            GeraldActs.Duck(ref pose, duck, peeks >= 0f ? 1f : 0f, peeks >= 0f, Mathf.Max(0f, peeks >= 0f ? peeks : duck));
            return;
        }
        if (IsHushed)
        {
            doing = GeraldAct.Freeze;
            GeraldActs.Freeze(ref pose, hushed, side);
            return;
        }
        if (Answers()) return;
        bool isSpeaking = said < saying;
        if (goodsFor > 0f)
        {
            doing = GeraldAct.Goods;
            GeraldActs.ShowGoods(ref pose, goodsSince, goods, eye);
        }
        else if (IsAttending)
        {
            if (doing == GeraldAct.Doze && attended < 0.1f) wake = 0f;
            doing = GeraldAct.Rest;
            Attend(now);
        }
        else Work(slot, seed, t);
        if (wake < WakeLasts)
        {
            GeraldActs.Fill(ref pose, GeraldAct.Doze, WakesAt + wake, seed, Body, eye);
            if (wake > 0.5f) pose.Looks = eye;
        }
        if (isSpeaking) Say(seed);
        if (relief > 0f) Relax();
    }

    bool Answers()
    {
        if (answer == GeraldAct.Rest) return false;
        GeraldArm right = Body.Right;
        if (since >= GeraldActs.Length(answer))
        {
            answer = GeraldAct.Rest;
            if (brought == null) return false;
            GameObject next = brought;
            brought = null;
            Sold(next, (int)broughtWorth);
            if (answer == GeraldAct.Rest) return false;
        }
        doing = answer;
        float t = since;
        if (answer is GeraldAct.Sold or GeraldAct.Bought && right.Has is not (GeraldThing.None or GeraldThing.Goods))
        {
            // First what he was busy with goes away.
            since = 0f;
            pose.Looks = eye;
            return true;
        }
        if (answer == GeraldAct.Sold)
        {
            GeraldActs.WeighGoods(ref pose, t, Mathf.InverseLerp(Dear, Dearest, worth), eye);
            if (t < 4.3f && pose.Right.Holds == GeraldThing.Goods && right.Has == GeraldThing.None) right.Appear();
            right.IsOpenly = t < 4.3f;
        }
        else if (answer == GeraldAct.Bought)
        {
            // It still has to come up from below.
            if (t > 0.6f && t < 2f && right.Has != GeraldThing.Goods) since = t = 0.6f;
            GeraldActs.HandGoods(ref pose, t, eye);
            right.IsOpenly = right.IsGiving = t >= 2.35f && t < 2.75f;
        }
        else GeraldActs.Fill(ref pose, answer, t, 0u, Body, eye);
        return true;
    }

    // Somebody is there: he looks at you, now and then past you, and nods when you have said something.
    void Attend(float now)
    {
        bool isPast = attended > 2f && !IsTalkedTo && GeraldActs.Chance((uint)Mathf.FloorToInt(now / 1.3f), 31) > 0.74f;
        if (!isPast) (pose.Looks, pose.Follows) = (eye, 0.88f);
        // His eyes had you first, his body is the last to know.
        pose.Turn = Mathf.Atan2(eye.x, eye.z + 0.4f) * Mathf.Rad2Deg * 0.3f * Mathf.SmoothStep(0f, 1f, (attended - 0.25f) / 0.9f);
        pose.Brows = 0.5f * Mathf.Exp(-attended * 1.4f);
        pose.Lids = 0.08f;
        if (listened > 0.6f) (pose.Tilt, pose.Lean) = (-6f, pose.Lean + 3f);
        float s = Mathf.Clamp01((nodded - 0.15f) / 0.5f);
        pose.Nod += 8f * Mathf.Sin(s * Mathf.PI) * Mathf.Sin(s * Mathf.PI);
    }

    // All thirteen once, in another order every time.
    public static GeraldAct ChoreOf(int slot)
    {
        uint round = (uint)(slot / GeraldActs.Chores);
        int step = 1 + (int)(GeraldActs.Chance(round, 41) * 12f), from = (int)(GeraldActs.Chance(round, 42) * 13f);
        return (GeraldAct)((slot % GeraldActs.Chores * step + from) % GeraldActs.Chores);
    }

    void Work(int slot, uint seed, float t)
    {
        GeraldAct act = ChoreOf(slot);
        Do(IsNear && act is (GeraldAct.Doze or GeraldAct.Elbow) ? GeraldAct.Rest : act, t, seed);
        // With somebody in front of him he looks up from it.
        if (!IsNear) return;
        float glance = Mathf.Repeat(t, 4.7f);
        if (glance > 3.3f && glance < 4.3f) (pose.Looks, pose.Follows) = (eye, 0.55f);
    }

    void Do(GeraldAct act, float t, uint seed)
    {
        if (act == GeraldAct.Coins && t > 0.3f && t < ChoreEvery - 3.6f)
        {
            doing = act;
            CountCoins();
            return;
        }
        bool isBusy = t >= 0f && t < GeraldActs.Length(act);
        doing = isBusy ? act : GeraldAct.Rest;
        if (isBusy) GeraldActs.Fill(ref pose, act, t, seed, Body, eye);
    }

    // Out of the tin, a look at it, on the others; and when there are four of them back in again. Every hand waits for the other.
    void CountCoins()
    {
        GeraldArm right = Body.Right;
        (pose.Lean, pose.Slump, pose.Shift) = (5f, 0.7f, new Vector3(0.02f, 0f, -0.045f));
        pose.Left.Place = 24;
        (pose.Left.At, pose.Left.With, pose.Left.Fingers, pose.Left.Palm) = (new Vector3(-0.045f, GeraldPlace.Plank, -0.215f), GeraldTouch.Palm, new Vector3(0.35f, -0.1f, 0.9f), Vector3.down);
        (pose.Left.Open, pose.Left.Elbow) = (0.45f, new Vector3(-1f, -0.2f, -0.5f));
        GeraldHand hand = pose.Right;
        (hand.Fingers, hand.Palm, hand.Elbow, hand.Haste, hand.Open) = (new Vector3(-0.35f, -0.75f, 0.45f), new Vector3(-0.4f, -0.35f, -0.8f), new Vector3(1f, -0.1f, -0.4f), 1.15f, 0f);
        (hand.With, hand.Pinch, hand.Holds) = (GeraldTouch.Pinch, 1f, GeraldThing.Coin);
        if (laid < Counted.Length)
        {
            isSwept = false;
            Vector3 top = Heap + Vector3.up * (0.003f + 0.0035f * laid);
            // Only the first one gets a good look.
            bool isGood = right.Has == GeraldThing.Coin && (right.IsAt(CoinsDown) || right.IsThere(CoinsUp, laid == 0 ? 0.6f : 0.12f));
            (hand.Place, hand.At) = isGood ? (CoinsDown, top) : (CoinsUp, new Vector3(0.12f, laid == 0 ? 1.45f : 1.37f, -0.19f));
            if (right.Has == GeraldThing.Coin && right.IsThere(CoinsDown, 0.1f))
            {
                right.Take(GeraldThing.None);
                Counted[laid++].SetActive(true);
                nodded = 0f;
            }
        }
        else
        {
            (hand.Holds, hand.Pinch, hand.Open) = (GeraldThing.None, 0f, 0.25f);
            if (!isSwept)
            {
                (hand.Place, hand.At, hand.With, hand.Fingers, hand.Palm) = (CoinsSweep, Heap + Vector3.up * 0.016f, GeraldTouch.Palm, new Vector3(-0.3f, -0.1f, 0.9f), Vector3.down);
                if (right.IsThere(CoinsSweep, 0.15f))
                {
                    foreach (GameObject coin in Counted) coin.SetActive(false);
                    isSwept = true;
                }
            }
            else
            {
                (hand.Place, hand.At, hand.With, hand.Open) = (CoinsBack, new Vector3(0.27f, 1.31f, -0.1f), GeraldTouch.Fist, right.IsThere(CoinsBack, 0f) ? 0.7f : 0f);
                if (right.IsThere(CoinsBack, 0.45f)) laid = 0;
            }
        }
        pose.Right = hand;
        (pose.Looks, pose.Follows) = (right.PointOf(GeraldTouch.Pinch), 0.75f);
        float s = Mathf.Clamp01((nodded - 0.05f) / 0.35f);
        pose.Nod = 4f * Mathf.Sin(s * Mathf.PI);
    }

    // On top of what he does. He never laughs: he says it, and looks at you.
    void Say(uint seed)
    {
        float words = saying - Lingers, t = said, comes = Mathf.SmoothStep(0f, 1f, t / 0.35f), goes = 1f - Mathf.SmoothStep(0f, 1f, (t - words) / 0.5f), now = comes * goes;
        GeraldAct chore = mime switch
        {
            Mime.Polish => GeraldAct.Polish, Mime.Wipe => GeraldAct.Wipe, Mime.Write => GeraldAct.Write, Mime.Scratch => GeraldAct.Scratch, Mime.Scales => GeraldAct.Scales, Mime.Rain => GeraldAct.Rain, Mime.Behind => GeraldAct.Behind, Mime.Warm => GeraldAct.Warm, _ => GeraldAct.Rest,
        };
        if (chore != GeraldAct.Rest)
        {
            // He goes on with it as if nothing was said, and only then looks up.
            Do(chore, Mathf.Min(t, GeraldActs.Length(chore) * 0.8f), seed);
            if (t > words) (pose.Looks, pose.Follows, pose.IsStaring) = (eye, 0.7f, true);
            return;
        }
        bool isLingering = t > words - 0.2f;
        (pose.Looks, pose.Follows, pose.IsStaring) = (eye, 0.9f, isLingering);
        if (doing != GeraldAct.Goods && mime is not (Mime.Stops or Mime.Flinch)) pose.Turn = eye.x * 5f;
        switch (mime)
        {
            case Mime.Nod: pose.Nod += 9f * Twice(t, 0.45f); break;
            case Mime.Shake: pose.Shake += 13f * Mathf.Sin(t * 7.6f) * Mathf.SmoothStep(0f, 1f, t / 0.2f) * (1f - Mathf.SmoothStep(0f, 1f, (t - 0.9f) / 0.5f)); break;
            case Mime.Shrug:
                float up = Mathf.SmoothStep(0f, 1f, (t - 0.1f) / 0.35f) * (1f - Mathf.SmoothStep(0f, 1f, (t - 1.3f) / 0.5f));
                (pose.Shoulders, pose.Tilt, pose.Brows) = (0.95f * up, 9f * up, 0.6f * up);
                if (t < 1.7f && pose.Right.Holds == GeraldThing.None && pose.Left.Holds == GeraldThing.None) EmptyHands();
                break;
            case Mime.Lean:
                // Between you and him: closer, and a hand before it.
                (pose.Lean, pose.Slump, pose.Tilt, pose.Brows) = (pose.Lean + 4f * now, 0.75f, -7f * now, 0.4f * now);
                if (t < 0.55f) pose.Looks = GeraldPlace.Door;
                if (t < words && pose.Left.Holds == GeraldThing.None)
                {
                    pose.Left = new GeraldHand { Place = 210, At = Body.OfHead(new Vector3(-0.11f, 0.05f, 0.12f)), With = GeraldTouch.Palm, Fingers = Body.HeadTurn * new Vector3(0.25f, 0.95f, 0.15f), Palm = Body.HeadTurn * new Vector3(0.75f, 0f, -0.65f), Elbow = new Vector3(-1f, -0.3f, -0.9f), Open = 0.85f, Haste = 1f };
                }
                break;
            case Mime.Flinch:
                float jump = Mathf.Exp(-t * 3.2f) * Mathf.SmoothStep(0f, 1f, t / 0.06f);
                (pose.Haste, pose.Lean, pose.Shoulders, pose.Brows, pose.Nod) = (1f + 1.6f * jump, pose.Lean - 11f * jump, 0.9f * jump, jump, pose.Nod - 7f * jump);
                pose.Lids = t < 0.16f ? 1f : -0.2f * jump;
                break;
            case Mime.Stare:
                (pose.Lids, pose.IsStaring, pose.Tilt) = (-0.22f * comes, true, 15f * Mathf.SmoothStep(0f, 1f, t / 2.4f) * goes);
                break;
            case Mime.Squint: (pose.Squint, pose.Tilt, pose.Brows) = (0.62f * comes, -8f * comes, 0.5f * comes); break;
            // A second long.
            case Mime.SlowBlink: pose.Lids = Mathf.Max(pose.Lids, Mathf.Sin(Mathf.Clamp01((t - words + 0.35f) / 1.05f) * Mathf.PI)); break;
            // Everything stands still but his eyes.
            case Mime.Stops: (pose.IsStill, pose.Breath) = (true, 0.4f); break;
            case Mime.PutsDown:
                (pose.Left.Holds, pose.Right.Holds) = (GeraldThing.None, GeraldThing.None);
                (pose.Lean, pose.Slump, pose.Lids) = (6f, 0.6f, 0.2f);
                break;
            case Mime.Sigh:
                float in_ = Mathf.SmoothStep(0f, 1f, t / 0.7f) * (1f - Mathf.SmoothStep(0f, 1f, (t - 0.75f) / 0.9f));
                (pose.Shoulders, pose.Slump, pose.Nod, pose.Lids) = (0.7f * in_, 0.35f + 0.6f * comes * (1f - in_), 5f * comes * (1f - in_), 0.22f);
                break;
            // Not to you, but you may hear it.
            case Mime.LooksAway: if (t < words * 0.72f) (pose.Looks, pose.Follows, pose.IsStaring) = (new Vector3(-1.7f, 1.55f, 1.6f), 0.7f, false); break;
            case Mime.LooksUp: if (t < words * 0.7f) (pose.Looks, pose.Follows, pose.IsStaring) = (new Vector3(0.4f, 3.2f, 1f), 0.8f, false); break;
            case Mime.LooksDown: if (t < words * 0.72f) (pose.Looks, pose.Follows, pose.IsStaring, pose.Slump) = (new Vector3(0.02f, 0.75f, -0.05f), 0.85f, false, 0.7f); break;
            // The one that is not his.
            case Mime.Arm:
                if (t < words)
                {
                    pose.Left = new GeraldHand { Place = 211, At = new Vector3(-0.17f, 1.47f, -0.15f), With = GeraldTouch.Palm, Fingers = new Vector3(0.15f, 0.9f + 0.1f * Mathf.Sin(t * 3f), 0.3f), Palm = new Vector3(0.6f, 0f, -0.8f + 1.2f * Mathf.SmoothStep(0f, 1f, (t - 1f) / 0.8f)), Elbow = new Vector3(-1f, -0.2f, -0.4f), Open = 0.5f + 0.4f * Mathf.Sin(t * 4f), Haste = 1f };
                    if (t < words * 0.7f) (pose.Looks, pose.IsStaring, pose.Tilt) = (new Vector3(-0.17f, 1.5f, -0.15f), false, 7f);
                }
                break;
        }
    }

    static float Twice(float t, float each)
    {
        float s = t > 0f && t < 2f * each ? Mathf.Sin(t / each * Mathf.PI) : 0f;
        return s * s * (t < each ? 1f : 0.6f);
    }

    void EmptyHands()
    {
        pose.Left = new GeraldHand { Place = 212, At = new Vector3(-0.235f, 1.5f, -0.15f), With = GeraldTouch.Palm, Fingers = new Vector3(-0.4f, 0.1f, 0.9f), Palm = new Vector3(0.25f, 1f, 0f), Elbow = new Vector3(-1f, -0.4f, -0.4f), Open = 0.8f, Haste = 1f };
        pose.Right = new GeraldHand { Place = 213, At = new Vector3(0.24f, 1.45f, -0.15f), With = GeraldTouch.Palm, Fingers = new Vector3(0.4f, 0.1f, 0.9f), Palm = new Vector3(-0.25f, 1f, 0f), Elbow = new Vector3(1f, -0.4f, -0.4f), Open = 0.8f, Haste = 1f };
    }

    // It is over. Up again, and then all the air out.
    void Relax()
    {
        float t = ReliefLasts - relief;
        pose.Haste = Mathf.Min(pose.Haste, 0.62f + 0.38f * Mathf.SmoothStep(0f, 1f, t / ReliefLasts));
        (pose.Breath, pose.Shoulders) = (1.9f, 0.5f * (1f - Mathf.SmoothStep(0f, 1f, (t - 1f) / 0.8f)));
        if (t < 1.8f) (pose.Looks, pose.Follows) = (GeraldPlace.Door, 0.7f);
    }
}
