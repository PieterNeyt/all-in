using UnityEngine;

// How the host stands, runs and holds somebody when he fetches the guests himself. Everything from a few numbers, so that it is the same on both computers.
public static class CatchPose
{
    // The middle of his face, and the hips under it when he stands straight.
    public static readonly Vector3 Face = new Vector3(0f, 0.17f, 0.11f);
    // Metres for a left and a right step together, and which part of it a foot is on the floor.
    public const float Stride = 3.1f;
    const float OnFloor = 0.26f, Sole = 0.085f, Lean = 47f, Low = 0.2f;

    static float Side(int i) => i == 0 ? -1f : 1f;

    static float LegOf(Walker walker) => walker.Legs[0].Lower.localPosition.magnitude + walker.Legs[0].End.localPosition.magnitude;

    static float ArmOf(Walker walker) => walker.Arms[0].Lower.localPosition.magnitude + walker.Arms[0].End.localPosition.magnitude;

    // Much too straight, and quite still. The candle is in front of his chest.
    public static Vector3 Stand(Walker walker, Vector3 floor, Quaternion heading, Vector3 looksAt)
    {
        walker.Stand(floor, heading, floor + heading * new Vector3(walker.Apart(0) * 0.7f, 0f, 0f), floor + heading * new Vector3(walker.Apart(1) * 0.7f, 0f, 0f), Quaternion.Euler(-5f, 0f, 0f));
        walker.Head.rotation = Quaternion.LookRotation(looksAt - walker.Head.TransformPoint(Face)) * Quaternion.Euler(0f, 0f, 14f);
        Vector3 candle = walker.Body.position + heading * new Vector3(0.1f, 0.36f, 0.34f);
        walker.Hand(0, walker.Hanging(0));
        walker.Hand(1, candle, 0.5f);
        return candle;
    }

    // Which step it is now: a new number is a foot that comes down.
    public static int StepOf(float gone) => Mathf.FloorToInt(gone / Stride * 2f);

    // Bent far forward with both arms out, one shoulder lower. The head does not move at all.
    public static void Run(Walker walker, Vector3 floor, Quaternion heading, float gone, Vector3 looksAt)
    {
        float leg = LegOf(walker), phase = gone / Stride, wave = phase * 2f * Mathf.PI;
        walker.transform.SetPositionAndRotation(floor, heading);
        walker.Body.localPosition = new Vector3(0f, leg + Sole - Low, 0f);
        walker.Body.localRotation = Quaternion.Euler(Lean, Mathf.Sin(wave) * 9f, 7f + Mathf.Sin(wave) * 4f);
        // The hips give way for it.
        Vector3 still = floor + heading * new Vector3(0f, 1.42f, 0.56f);
        walker.Body.position += still - walker.Head.position;
        for (int i = 0; i < 2; i++)
        {
            float at = Mathf.Repeat(phase + i * 0.5f, 1f), reach = OnFloor * Stride / 2f, ahead, high = 0f, heel;
            if (at < OnFloor)
            {
                ahead = reach - at * Stride;
                heel = Mathf.Lerp(-8f, 42f, at / OnFloor);
            }
            else
            {
                float t = (at - OnFloor) / (1f - OnFloor);
                ahead = Mathf.Lerp(-reach, reach, Mathf.SmoothStep(0f, 1f, t));
                high = Mathf.Sin(Mathf.Pow(t, 0.75f) * Mathf.PI) * 0.4f * leg;
                heel = Mathf.Lerp(42f, -8f, t) + Mathf.Sin(t * Mathf.PI) * 45f;
            }
            Vector3 toes = floor + heading * new Vector3(walker.Apart(i) * 0.75f, high, ahead);
            Foot(walker, i, toes, heading, heel);
            // Reaching, not swinging. They shake a little with every step.
            Vector3 shoulder = walker.Arms[i].Upper.position, hand = shoulder + heading * new Vector3(Side(i) * 0.05f, (i == 0 ? 0.02f : 0.16f) + Mathf.Sin(wave * 2f + i) * 0.03f, 0.95f * ArmOf(walker));
            walker.Arms[i].Reach(hand, heading * new Vector3(Side(i), -0.6f, 0f), heading * Vector3.down);
        }
        walker.Head.rotation = Quaternion.LookRotation(looksAt - walker.Head.TransformPoint(Face)) * Quaternion.Euler(0f, 0f, 9f);
    }

    static void Foot(Walker walker, int i, Vector3 sole, Quaternion heading, float heel)
    {
        Quaternion turn = heading * Quaternion.Euler(heel, 0f, 0f);
        // Around the ball of the foot, so that a lifted heel does not push the toes into the floor.
        Vector3 ball = sole + heading * Vector3.forward * 0.1f;
        walker.Legs[i].Reach(ball + turn * new Vector3(0f, Sole, -0.1f), heading * Vector3.forward, heading * Vector3.forward);
        walker.Legs[i].End.rotation = turn;
    }

    // The middle of his face exactly there, and the rest of him under it as far as his feet. Gone moves his legs while he carries somebody.
    public static void Bend(Walker walker, Vector3 face, Vector3 looksAt, float floor, float tilt, Vector3[] hands, float gone = 0f, float running = 0f)
    {
        Vector3 way = looksAt - face;
        Quaternion look = Quaternion.LookRotation(way) * Quaternion.Euler(0f, 0f, tilt), heading = Quaternion.LookRotation(new Vector3(way.x, 0f, way.z));
        float leg = LegOf(walker), most = leg + Sole - 0.02f - running * 0.12f;
        walker.transform.rotation = heading;
        // From the hips to the face, straight up.
        walker.Body.localRotation = Quaternion.identity;
        walker.Head.rotation = heading;
        float tall = walker.Head.position.y - walker.Body.position.y, under = face.y - 0.17f - floor;
        float lean = Mathf.Clamp(Mathf.Acos(Mathf.Clamp((under - most) / tall, -0.2f, 1f)) * Mathf.Rad2Deg, 8f, 100f);
        walker.Body.localRotation = Quaternion.Euler(lean, 0f, 0f);
        walker.Head.rotation = look;
        walker.Body.position += face - walker.Head.TransformPoint(Face);
        Vector3 hips = walker.Body.position;
        for (int i = 0; i < 2; i++)
        {
            float at = Mathf.Repeat(gone / Stride + i * 0.5f, 1f), t = Mathf.InverseLerp(OnFloor, 1f, at), reach = OnFloor * Stride / 2f;
            float ahead = Mathf.Lerp(at < OnFloor ? reach - at * Stride : Mathf.Lerp(-reach, reach, Mathf.SmoothStep(0f, 1f, t)), 0f, 1f - running);
            float high = at < OnFloor ? 0f : Mathf.Sin(t * Mathf.PI) * 0.28f * leg * running;
            Vector3 sole = new Vector3(hips.x, floor, hips.z) + heading * new Vector3(walker.Apart(i), high, ahead + (1f - running) * (0.1f + Side(i) * 0.12f));
            Foot(walker, i, sole, heading, at < OnFloor ? 0f : Mathf.Sin(t * Mathf.PI) * 40f * running);
            walker.Arms[i].Reach(hands[i], heading * new Vector3(Side(i), -0.7f, 0f), heading * Vector3.forward);
        }
    }

    // Upside down over an edge: only the head, the hat and two hands come into the picture. The rest lies on top of whatever hides you.
    public static void Hang(Walker walker, Vector3 face, Vector3 looksAt, float tilt, Vector3[] hands)
    {
        Vector3 way = looksAt - face, flat = new Vector3(way.x, 0f, way.z).normalized;
        Vector3 back = (Vector3.up * 0.62f + flat * 0.78f).normalized;
        walker.transform.rotation = Quaternion.LookRotation(flat);
        walker.Body.rotation = Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.down, back), -back);
        walker.Head.rotation = Quaternion.LookRotation(way, Vector3.down) * Quaternion.Euler(0f, 0f, tilt);
        walker.Body.position += face - walker.Head.TransformPoint(Face);
        for (int i = 0; i < 2; i++)
        {
            walker.Legs[i].Reach(walker.Body.position + back * 0.8f + walker.transform.right * walker.Apart(i), Vector3.up, Vector3.down);
            walker.Arms[i].Reach(hands[i], walker.transform.right * Side(i) + Vector3.up, flat);
        }
    }

    // Whoever is held: the feet have lost the floor and the hands are around his wrists.
    public static void Dangle(Walker walker, float time, Vector3[] wrists)
    {
        for (int i = 0; i < 2; i++)
        {
            Walker.Limb limb = walker.Legs[i];
            float kick = Mathf.Sin(time * 11f + i * 2.4f), leg = LegOf(walker);
            Vector3 down = -walker.transform.up * (0.86f * leg) + walker.transform.forward * (kick * 0.22f + 0.08f) * leg + walker.transform.right * Side(i) * 0.04f;
            limb.Reach(limb.Upper.position + down, walker.transform.forward, walker.transform.forward);
            limb.End.rotation = walker.transform.rotation * Quaternion.Euler(32f + kick * 12f, 0f, 0f);
            walker.Arms[i].Reach(wrists[1 - i], walker.transform.right * Side(i) - Vector3.up, walker.transform.forward);
        }
    }

    // No eyelids to speak of, and a smile that opens too far.
    public static void Look(Face face, float open)
    {
        face.Mouth.Show(open, 0f);
        face.Skin.Show(open, 1f);
        for (int i = 0; i < 2; i++)
        {
            face.Eyes[i].localRotation = Quaternion.identity;
            face.Lids[i].localRotation = face.LidRest[i] * Quaternion.Euler(-16f, 0f, 0f);
        }
    }
}
