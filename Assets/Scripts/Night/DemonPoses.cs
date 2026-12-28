using UnityEngine;

// The moments on top of DemonGait: his weight when he starts, stops and turns, and one gesture at a time. Everything follows what is wanted with a lag of its own, so it can be broken off at any moment.
public class DemonPoses
{
    const float HeadLag = 0.09f, BodyLag = 0.13f, HandLag = 0.07f, LetsGo = 0.13f, TurnLag = 0.05f;
    // Degrees for every metre per second squared, how stiff he is and how soon he is still again; in turns he hangs into it.
    const float Leans = 2.1f, Stiff = 90f, Damped = 9f, LeansMost = 15f, Banks = 0.45f, BanksMost = 13f;
    // Over what a wrist cannot go, from the line of the forearm.
    const float WristMost = 72f;

    struct Pose
    {
        // Degrees over, round and aside; how far the hips sink and go back, in legs.
        public float Bow, Twist, Aside, Sink, Back;
        // Up, round and tilted, and how much of it.
        public Vector3 Head;
        public float HeadMuch;
    }

    struct Arm
    {
        // The wrist and where fingers, palm and elbow point. On him: from between his shoulders, in arms, along his chest. Otherwise in the world.
        public Vector3 At, Fingers, Palm, Elbow;
        public bool IsOnHim;
        public float Much;
    }

    Pose want, now, rate;
    readonly Arm[] arms = new Arm[2];
    readonly Vector3[] at = new Vector3[2], atRate = new Vector3[2];
    readonly Quaternion[] turns = new Quaternion[2];
    readonly float[] much = new float[2], muchRate = new float[2];
    float lean, leanRate, bank;
    Vector3 before;

    public float Bow => now.Bow + lean;
    public float Twist => now.Twist;
    public float Aside => now.Aside + bank;
    public float Bank => bank;
    public float Lean => lean;
    public float Sink => now.Sink + Mathf.Abs(lean) * 0.0035f;
    public float Back => now.Back;
    public Vector3 Head => now.Head;
    public float HeadMuch => now.HeadMuch;
    // Of the usual speed of his head.
    public float HeadQuick { get; private set; } = 1f;

    public void Forget(Vector3 going)
    {
        (now, rate, lean, leanRate, bank, before, HeadQuick) = (default, default, 0f, 0f, 0f, going, 1f);
        for (int i = 0; i < 2; i++) (much[i], muchRate[i], atRate[i]) = (0f, 0f, Vector3.zero);
    }

    static float In(float t, float from, float to) => Mathf.SmoothStep(0f, 1f, (t - from) / (to - from));
    // Comes from a to b, stays, goes from c to d.
    static float Stays(float t, float a, float b, float c, float d) => In(t, a, b) * (1f - In(t, c, d));

    void On(int i, float much, Vector3 at, Vector3 fingers, Vector3 palm, Vector3 elbow) => arms[i] = new Arm { At = at, Fingers = fingers, Palm = palm, Elbow = elbow, IsOnHim = true, Much = much };
    void To(int i, float much, Vector3 at, Vector3 fingers, Vector3 palm, Vector3 elbow) => arms[i] = new Arm { At = at, Fingers = fingers, Palm = palm, Elbow = elbow, Much = much };

    public void Step(float delta, in DemonAct act, float danger, Quaternion heading, Vector3 going, float turning, Vector3 place, float leg, float arm)
    {
        if (delta <= 0f) return;
        want = default;
        arms[0].Much = arms[1].Much = 0f;
        HeadQuick = 1f;
        Do(act, danger, heading, place, leg, arm);
        if (act.Does != DemonDoes.Looks) want.Head.z *= want.HeadMuch;
        Weigh(delta, heading, going, turning);
        now.Bow = Mathf.SmoothDamp(now.Bow, want.Bow, ref rate.Bow, BodyLag, Mathf.Infinity, delta);
        now.Twist = Mathf.SmoothDamp(now.Twist, want.Twist, ref rate.Twist, BodyLag, Mathf.Infinity, delta);
        now.Aside = Mathf.SmoothDamp(now.Aside, want.Aside, ref rate.Aside, BodyLag, Mathf.Infinity, delta);
        now.Sink = Mathf.SmoothDamp(now.Sink, want.Sink, ref rate.Sink, BodyLag, Mathf.Infinity, delta);
        now.Back = Mathf.SmoothDamp(now.Back, want.Back, ref rate.Back, BodyLag, Mathf.Infinity, delta);
        now.Head = Vector3.SmoothDamp(now.Head, want.Head, ref rate.Head, HeadLag, Mathf.Infinity, delta);
        now.HeadMuch = Mathf.SmoothDamp(now.HeadMuch, want.HeadMuch, ref rate.HeadMuch, HeadLag, Mathf.Infinity, delta);
    }

    // A push throws him the other way, and what weighs so much comes back past the middle once.
    void Weigh(float delta, Quaternion heading, Vector3 going, float turning)
    {
        float push = Mathf.Clamp(Vector3.Dot(going - before, heading * Vector3.forward) / delta, -14f, 14f);
        before = going;
        for (float left = delta; left > 0f; left -= 0.01f)
        {
            float step = Mathf.Min(left, 0.01f);
            leanRate += ((push * Leans - lean) * Stiff - leanRate * Damped) * step;
            lean = Mathf.Clamp(lean + leanRate * step, -LeansMost, LeansMost);
        }
        float inwards = Mathf.Clamp(-turning * Mathf.Deg2Rad * going.magnitude / 9.81f * Mathf.Rad2Deg * Banks, -BanksMost, BanksMost);
        bank = Mathf.Lerp(bank, inwards, 1f - Mathf.Exp(-6f * delta));
    }

    void Do(in DemonAct act, float danger, Quaternion heading, Vector3 place, float leg, float arm)
    {
        float t = act.Since;
        Vector3 forward = heading * Vector3.forward, right = heading * Vector3.right;
        int hand = act.Hand, other = 1 - hand;
        float side = hand == 0 ? -1f : 1f;
        switch (act.Does)
        {
            // His eyes have you at once. The head comes, then the shoulders (Hunter turns him slowly), then it tilts, and he breathes in before he goes.
            case DemonDoes.Looks:
            {
                HeadQuick = t < 0.28f ? 0f : 0.45f;
                want.Head.z = 17f * In(t, 0.75f, 1.45f) * (1f - In(t, 1.75f, 1.95f));
                want.Twist = -5f * In(t, 0.6f, 1.2f);
                float fills = Stays(t, 1.5f, 1.8f, 1.95f, 2.1f);
                // Early he first bows, as a host does, and does not take his eyes off you.
                float bows = Stays(t, 0.9f, 1.3f, 1.5f, 1.85f) * Mathf.InverseLerp(0.3f, 0.2f, danger);
                want.Bow = 33f * bows - 7f * fills;
                want.Back = 0.05f * fills;
                if (bows > 0f) On(1, Stays(t, 0.8f, 1.25f, 1.5f, 1.85f), new Vector3(0.02f, -0.52f, 0.4f), new Vector3(-0.95f, 0.15f, 0f), new Vector3(0f, 0f, -1f), new Vector3(0.7f, -0.6f, 0f));
                break;
            }
            case DemonDoes.Collar:
            {
                float holds = Stays(t, 0f, 0.55f, 2.35f, 2.8f), pulls = Stays(t, 0.65f, 0.8f, 1.5f, 1.65f), slides = In(t, 1.65f, 2.2f);
                // From ten on it goes with a jerk, as if somebody else pulled.
                float jerks = Stays(t, 1.05f, 1.1f, 1.2f, 1.45f) * Mathf.InverseLerp(0.2f, 0.35f, danger), rub = Mathf.Sin(t * 13f) * pulls;
                On(1, holds, new Vector3(0.12f + 0.02f * rub + 0.16f * jerks, -0.05f - 0.42f * slides, 0.34f), new Vector3(-0.6f, 0.75f, -0.15f), new Vector3(-0.5f, -0.2f, -0.8f), new Vector3(0.8f, -0.9f, 0f));
                On(0, holds * (1f - 0.9f * In(t, 1.9f, 2.3f)), new Vector3(-0.15f, -0.62f, 0.33f), new Vector3(0.75f, -0.35f, -0.1f), new Vector3(0.4f, -0.1f, -0.9f), new Vector3(-0.8f, -0.8f, 0f));
                want.Head = new Vector3(-11f * pulls + 9f * slides, 9f * rub * 0.4f + 26f * jerks, 5f * pulls + 14f * jerks);
                want.HeadMuch = 0.85f * Stays(t, 0.35f, 0.65f, 2.2f, 2.6f);
                want.Bow = -3f * pulls;
                break;
            }
            case DemonDoes.Dusts:
            {
                float holds = Stays(t, 0f, 0.5f, 1.95f, 2.4f), strokes = Mathf.Abs(Mathf.Sin(Mathf.Clamp(t - 0.55f, 0f, 1.05f) * Mathf.PI / 0.35f)), flick = Stays(t, 1.6f, 1.72f, 1.85f, 2.1f);
                On(1, holds, new Vector3(-0.14f + 0.03f * strokes + 0.3f * flick, -0.08f - 0.17f * strokes, 0.33f + 0.12f * flick), new Vector3(-0.95f + 0.6f * flick, 0.25f - 0.3f * strokes, -0.15f), new Vector3(-0.1f, -0.25f, -1f), new Vector3(0.7f, -0.9f, 0.2f));
                want.Head = new Vector3(24f, -38f, 5f);
                want.HeadMuch = Stays(t, 0.15f, 0.45f, 1.75f, 2.1f);
                want.Twist = -6f * holds;
                break;
            }
            // Hands folded behind him, up on his toes and back: the host who waits for a guest.
            case DemonDoes.HandsBack:
            {
                float holds = Stays(t, 0f, 0.7f, 2.5f, 3.1f);
                for (int i = 0; i < 2; i++)
                {
                    float out1 = i == 0 ? -1f : 1f;
                    On(i, holds, new Vector3(out1 * 0.12f, -0.83f + 0.04f * i, -0.3f), new Vector3(-out1 * 0.75f, -0.65f, 0f), new Vector3(0f, 0f, -1f), new Vector3(out1, 0f, -0.8f));
                }
                want.Bow = -4f * holds + 3.5f * holds * Mathf.Sin((t - 0.7f) * 3.2f);
                want.Head = new Vector3(-3f, 26f * Mathf.Sin((t - 0.6f) * 1.7f), 0f);
                want.HeadMuch = 0.8f * holds;
                break;
            }
            // The arm that is no longer his comes up by itself. The other one has to put it away.
            case DemonDoes.HoldsArm:
            {
                float rises = Stays(t, 0f, 0.6f, 1.5f, 2.1f), grabs = Stays(t, 0.75f, 1.05f, 2.5f, 2.9f), shakes = Mathf.Sin(t * 37f) * Mathf.Sin(t * 23f) * 0.03f * rises;
                On(0, Mathf.Max(rises, grabs), Vector3.Lerp(new Vector3(-0.34f, -0.8f, 0.2f), new Vector3(-0.3f + shakes, -0.34f + shakes, 0.62f), rises), new Vector3(0.2f, 0.45f, 0.85f), new Vector3(0.6f, 0.4f, 0.6f), new Vector3(-0.8f, -0.8f, 0f));
                arms[1] = new Arm { Much = grabs };
                want.Head = new Vector3(20f, -34f, -9f);
                want.HeadMuch = Stays(t, 0.3f, 0.5f, 2.2f, 2.35f);
                want.Aside = 7f * grabs;
                want.Twist = -14f * grabs;
                want.Bow = 9f * grabs;
                break;
            }
            case DemonDoes.Sniffs:
            {
                float goes = Stays(t, 0f, 0.4f, 1.7f, 2.1f), whiffs = Mathf.Max(0f, Mathf.Sin(t * 17f)) * Stays(t, 0.35f, 0.4f, 0.75f, 0.8f) + Mathf.Max(0f, Mathf.Sin(t * 17f)) * Stays(t, 1.1f, 1.15f, 1.6f, 1.65f);
                want.Bow = Mathf.Lerp(9f, 30f, danger) * goes;
                want.Sink = 0.13f * danger * goes;
                want.Head = new Vector3(-15f - 6f * whiffs, Mathf.Lerp(-34f, 30f, In(t, 0.8f, 1.1f)) * (hand == 0 ? 1f : -1f), 7f);
                want.HeadMuch = goes;
                break;
            }
            // Still from top to toe, one ear that way.
            case DemonDoes.Listens:
            {
                float goes = Stays(t, 0f, 0.22f, 2.1f, 2.6f);
                HeadQuick = 1.5f;
                want.Head = new Vector3(-2f, -side * 58f, -side * 19f);
                want.HeadMuch = goes;
                want.Bow = 11f * goes;
                want.Twist = -side * 9f * goes;
                want.Sink = 0.03f * goes;
                // A hand that asks for silence.
                On(hand, Stays(t, 0.1f, 0.5f, 1.9f, 2.4f), new Vector3(side * 0.4f, -0.3f, 0.5f), new Vector3(-side * 0.1f, 0.9f, 0.3f), new Vector3(-side * 0.2f, -0.3f, 1f), new Vector3(side * 0.6f, -1f, 0f));
                break;
            }
            // Much: how angry.
            case DemonDoes.Handle:
            {
                float goes = In(t, 0f, Mathf.Lerp(0.3f, 0.14f, act.Much));
                To(hand, goes, act.At + act.Out * (0.07f + 0.1f * arm), -act.Out + Vector3.down * 0.25f, Vector3.down - act.Out * 0.2f, right * (side * 0.7f) + Vector3.down);
                want.Bow = Mathf.Lerp(9f, 21f, act.Much) * goes;
                want.Twist = -side * 13f * goes;
                // First at the handle, then an ear to the wood.
                float hears = In(t, 0.45f, 0.75f) * (1f - act.Much);
                want.Head = new Vector3(Mathf.Lerp(20f, 0f, hears), side * Mathf.Lerp(9f, -40f, hears), side * -15f * hears);
                want.HeadMuch = goes * (1f - act.Much);
                break;
            }
            // The door of the bedroom a crack open, and one eye at it.
            case DemonDoes.Peeks:
            {
                float goes = Stays(t, 0f, 0.3f, 2.6f, 2.95f), looks = Stays(t, 0.6f, 1f, 2.4f, 2.7f);
                To(hand, goes, act.At + act.Out * (0.07f + 0.1f * arm), -act.Out + Vector3.down * 0.25f, Vector3.down - act.Out * 0.2f, right * (side * 0.7f) + Vector3.down);
                want.Bow = 9f * goes + 9f * looks;
                want.Twist = -side * 12f * goes;
                want.Head = new Vector3(4f, Mathf.Lerp(-16f, 16f, In(t, 1.3f, 2.1f)) * side, -side * 21f);
                want.HeadMuch = looks;
                break;
            }
            // Before a cupboard: an ear against the leaf, a hand that slides down it.
            case DemonDoes.Ear:
            {
                float goes = Stays(t, 0f, 0.6f, 2.75f, 3.1f), down = In(t, 1.3f, 2.6f);
                Vector3 leaf = act.At + right * (side * 0.27f) + Vector3.up * (Mathf.Lerp(1.42f, 1.62f, danger) - 0.42f * down);
                To(hand, goes, leaf + act.Out * (0.035f + 0.02f * danger), Vector3.up - right * (side * 0.25f), -act.Out, right * (side * 0.9f) + Vector3.down);
                want.Bow = Mathf.Lerp(14f, 3f, danger) * goes;
                want.Twist = side * 12f * goes;
                want.Head = new Vector3(3f, side * -66f, side * -9f);
                want.HeadMuch = goes;
                want.Sink = 0.04f * goes;
                break;
            }
            // Down on his haunches with a hand on the floor, and his head on its side.
            case DemonDoes.Under:
            {
                float goes = Stays(t, 0f, 0.95f, 2.35f, 2.95f), looks = In(t, 0.95f, 1.35f);
                want.Bow = (68f - 34f * Mathf.InverseLerp(0.65f, 1f, danger)) * goes;
                want.Sink = 0.5f * goes;
                want.Back = 0.17f * goes;
                want.Head = new Vector3(14f, Mathf.Lerp(-24f, 24f, In(t, 1.35f, 2.05f)) * side, side * -52f * looks);
                want.HeadMuch = goes;
                want.Aside = -side * 9f * goes;
                // In a duct it feels around, from one wall to the other.
                if (act.Much > 0f) To(hand, Stays(t, 0.25f, 0.9f, 2.25f, 2.7f), act.At + right * (0.2f * Mathf.Sin(t * 4.3f)) + act.Out * (0.12f * Mathf.Sin(t * 2.9f)), -act.Out + Vector3.down * 0.25f, Vector3.down, right * side + Vector3.up * 0.3f);
                else To(hand, Stays(t, 0.25f, 0.9f, 2.25f, 2.7f), place + heading * new Vector3(side * (0.34f + 0.24f * danger), 0.1f + 0.16f * danger, 0.42f), forward * 0.8f + right * (side * 0.35f) + Vector3.down * 0.55f, Vector3.down, right * side - forward * 0.4f);
                // The other one rests on his knee, and an arm that is too long for that goes to the floor beside him.
                float isLong = Mathf.InverseLerp(0.3f, 0.5f, danger);
                To(other, Stays(t, 0.2f, 0.7f, 2.4f, 2.85f), place + heading * Vector3.Lerp(new Vector3(-side * 0.23f, 0.66f * leg, 0.4f), new Vector3(-side * 0.68f, 0.26f, 0.12f), isLong), forward * 0.75f + right * (side * Mathf.Lerp(0.3f, -0.4f, isLong)) + Vector3.down * 0.5f, Vector3.down, right * -side - forward * 0.3f * isLong);
                break;
            }
            // Too narrow for him: only his arm goes in and feels around.
            case DemonDoes.Gap:
            {
                float goes = Stays(t, 0f, 0.8f, 2.4f, 2.95f), feels = Stays(t, 0.9f, 1.2f, 2.2f, 2.5f);
                Vector3 shoulder = place + right * (side * 0.12f) + Vector3.up * Mathf.Lerp(1.3f, 1.5f, danger);
                To(hand, goes, shoulder + forward * (arm * 0.62f + 0.22f + 0.06f * Mathf.Sin(t * 3.1f) * feels) + right * (0.09f * Mathf.Sin(t * 4.7f) * feels) + Vector3.up * (0.08f * Mathf.Sin(t * 2.3f) * feels), forward, right * -side, Vector3.down + right * (side * 0.6f));
                want.Bow = 14f * goes;
                want.Twist = -side * 32f * goes;
                want.Aside = -side * 6f * goes;
                want.Head = new Vector3(2f, side * 16f, side * 22f);
                want.HeadMuch = goes;
                break;
            }
            // Hunter takes him a step back, so that the leaf gets past him.
            case DemonDoes.Opens:
                To(hand, 1f - In(t, 0.5f, 0.7f), act.At, -act.Out, Vector3.down, right * side + Vector3.down);
                want.Bow = -5f + 24f * In(t, 0.35f, 0.6f);
                want.Twist = side * 20f;
                break;
            case DemonDoes.Trails:
            {
                // The tips of his fingers on the wall, the rest hangs behind.
                float reach = Mathf.Lerp(0.15f, 0.36f, danger);
                To(hand, act.Much, act.At + act.Out * (reach * 0.62f), -act.Out * 0.62f - forward * 0.7f, Vector3.down - forward * 0.3f, Vector3.down - forward * 0.5f + right * (side * 0.3f));
                want.Head = new Vector3(4f, side * 20f, side * -8f);
                want.HeadMuch = 0.6f * act.Much;
                want.Aside = -side * 3f * act.Much;
                break;
            }
            // Much: how close to the middle of the hole.
            case DemonDoes.Doorway:
            {
                float ducks = act.Much * Mathf.Lerp(0.18f, 1f, danger);
                want.Bow = 23f * ducks;
                want.Sink = 0.1f * ducks;
                want.Head = new Vector3(-6f, 0f, 12f * side);
                want.HeadMuch = 0.7f * ducks;
                // He pulls himself through by the post.
                if (danger < 0.45f || act.Hand < 0) break;
                Vector3 past = Vector3.Project(act.At - place, forward);
                float holds = Mathf.InverseLerp(-0.38f, -0.2f, Vector3.Dot(past, forward)) * Mathf.InverseLerp(0.72f, 0.5f, Vector3.Dot(past, forward));
                To(hand, holds, act.At - right * (side * 0.05f), Vector3.up + forward * 0.3f, right * side, Vector3.down + right * side);
                want.Twist = side * 9f * holds;
                break;
            }
            case DemonDoes.Reaches:
            {
                Vector3 way = (act.At - place - Vector3.up * 1.4f).normalized;
                To(hand, act.Much, place + Vector3.up * Mathf.Lerp(1.35f, 1.45f, danger) + right * (side * 0.1f) + way * (arm * 0.95f + 0.1f), way + Vector3.up * 0.15f, Vector3.down + way * 0.3f, right * side + Vector3.down * 0.5f);
                To(other, 0.45f * act.Much, place + Vector3.up * 1.1f - right * (side * 0.3f) + way * (arm * 0.6f), way + Vector3.up * 0.4f, right * side, right * -side + Vector3.down);
                want.Twist = -side * 20f * act.Much;
                want.Bow = 9f * act.Much;
                break;
            }
            // It closes on nothing. He pulls it back, looks, and both arms go down as if he would break something. Much: 1 when he stands still.
            case DemonDoes.Misses:
            {
                float grabs = Stays(t, 0f, 0.1f, 0.2f, 0.36f), pulls = Stays(t, 0.18f, 0.36f, 0.62f, 0.78f), lifts = Stays(t, 0.62f, 0.86f, 0.9f, 1.02f), slams = Stays(t, 0.9f, 1.04f, 1.3f, 1.8f), body = Mathf.Lerp(0.5f, 1f, act.Much);
                Vector3 hits = Vector3.Lerp(new Vector3(side * 0.12f, -0.12f, 0.98f), new Vector3(side * -0.08f, -0.42f, 0.5f), In(t, 0.14f, 0.34f));
                On(hand, Mathf.Max(grabs, pulls), hits, Vector3.Lerp(Vector3.forward, new Vector3(-side * 0.75f, 0.6f, 0.1f), In(t, 0.14f, 0.3f)), Vector3.Lerp(new Vector3(-side, -0.4f, 0f), new Vector3(0f, 0.2f, -1f), In(t, 0.14f, 0.3f)), new Vector3(side, -0.5f, 0f));
                for (int i = 0; i < 2 && t > 0.62f; i++)
                {
                    float out1 = i == 0 ? -1f : 1f;
                    On(i, Mathf.Max(lifts, slams), Vector3.Lerp(new Vector3(out1 * 0.42f, -0.12f, 0.5f), new Vector3(out1 * 0.42f, -0.88f, 0.22f), In(t, 0.9f, 1.04f)), new Vector3(0f, Mathf.Lerp(0.7f, -1f, In(t, 0.9f, 1.02f)), 0.5f), new Vector3(-out1, 0f, 0.2f), new Vector3(out1, -0.2f, -0.5f));
                }
                want.Bow = body * (19f * grabs - 9f * lifts + 27f * slams);
                want.Sink = body * (0.05f * grabs + 0.13f * slams);
                want.Twist = -side * 22f * (grabs - 0.5f * pulls);
                want.Head = new Vector3(Mathf.Lerp(26f, -8f, In(t, 0.66f, 0.86f)), -side * 10f * pulls + 13f * Mathf.Sin(t * 27f) * slams, side * 9f * pulls);
                want.HeadMuch = 0.9f * Stays(t, 0.2f, 0.34f, 1.35f, 1.7f);
                HeadQuick = 1.6f;
                break;
            }
        }
    }

    // After his chest has its place. How much of this arm is taken from what hangs or walks: 0 is nothing.
    public float Hand(int i, float delta, Walker walker, Transform chest, float arm, float danger, Vector3 hangs, ref Vector3 bend, out Quaternion turn)
    {
        Transform him = walker.transform;
        Arm one = arms[i];
        // The right one has the left one by its forearm.
        if (one.Much > 0f && one.Fingers == Vector3.zero)
        {
            Vector3 elbow = walker.Arms[0].Lower.position, wrist = walker.Arms[0].End.position, along = (wrist - elbow).normalized, over = Vector3.Cross(along, him.right).normalized;
            one = new Arm { At = Vector3.Lerp(elbow, wrist, 0.62f) + over * 0.045f + him.right * 0.075f, Fingers = -him.right - over * 0.3f, Palm = -over, Elbow = him.right + Vector3.down, Much = one.Much };
        }
        if (one.Much > 0f)
        {
            Quaternion axes = one.IsOnHim ? chest.rotation : Quaternion.identity;
            Vector3 there = one.IsOnHim ? (walker.Arms[0].Upper.position + walker.Arms[1].Upper.position) / 2f + axes * (one.At * arm) : one.At;
            Vector3 to = him.InverseTransformPoint(there), palm = Quaternion.Inverse(him.rotation) * axes * one.Palm, fingers = Quaternion.Inverse(him.rotation) * axes * one.Fingers;
            Quaternion turned = Quaternion.LookRotation(Vector3.Cross((i == 0 ? 1f : -1f) * palm, -fingers), -fingers);
            bool isNew = much[i] < 0.001f;
            at[i] = isNew ? to : Vector3.SmoothDamp(at[i], to, ref atRate[i], HandLag, Mathf.Infinity, delta);
            turns[i] = isNew ? turned : Quaternion.Slerp(turns[i], turned, 1f - Mathf.Exp(-delta / TurnLag));
            elbows[i] = isNew ? Quaternion.Inverse(him.rotation) * axes * one.Elbow : Vector3.Lerp(elbows[i], Quaternion.Inverse(him.rotation) * axes * one.Elbow, 1f - Mathf.Exp(-delta / TurnLag));
        }
        much[i] = Mathf.SmoothDamp(much[i], one.Much, ref muchRate[i], one.Much < much[i] ? LetsGo : HandLag, Mathf.Infinity, delta);
        (reached[i], turn) = (hangs, him.rotation * turns[i]);
        if (much[i] < 0.001f) return 0f;
        // Around his own body, not through it.
        float side = i == 0 ? -1f : 1f, half = Mathf.Sin(Mathf.Clamp01(much[i]) * Mathf.PI);
        reached[i] = Vector3.Lerp(hangs, him.TransformPoint(at[i]), much[i]) + him.rotation * new Vector3(side * 0.1f, 0f, at[i].z < -0.05f ? 0f : 0.09f) * (half * arm);
        bend = Vector3.Lerp(bend, him.rotation * elbows[i], much[i]);
        return Mathf.Clamp01(much[i]);
    }

    readonly Vector3[] elbows = new Vector3[2], reached = new Vector3[2];
    public Vector3 Reached(int i) => reached[i];

    // A wrist only bends so far.
    public static Quaternion Wrist(Quaternion forearm, Quaternion wanted)
    {
        Vector3 along = forearm * Vector3.down, fingers = wanted * Vector3.down;
        float over = Vector3.Angle(along, fingers) - WristMost;
        return over <= 0f ? wanted : Quaternion.AngleAxis(over, Vector3.Cross(fingers, along)) * wanted;
    }
}
