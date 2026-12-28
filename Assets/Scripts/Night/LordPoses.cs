using UnityEngine;

// What the lord does with his body in every pose. Since: seconds in this pose; wave: his steps, one for two of them; runs: 0 walks, 1 runs.
// He stands and walks like the owner of the house, straight and without haste. Only what he does with his hands is quick.
public static class LordPoses
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static float Rise(float t, float from, float lasts) => FilmTrack.Rise(t, from, lasts);
    // Quick at first and then slow, as something that is let go.
    static float Snap(float t, float from, float lasts) => 1f - Mathf.Pow(1f - Mathf.Clamp01((t - from) / lasts), 3f);
    static float Hump(float t, float from, float lasts) => t <= from || t >= from + lasts ? 0f : Mathf.Sin(Mathf.PI * (t - from) / lasts);
    static float Wave(float t) => Mathf.Sin(t * 2f * Mathf.PI);

    // How soon he goes over into it, as a part of what is left in a second.
    public static float Quick(LordPose pose) => pose switch { LordPose.Grab => 17f, LordPose.Throw or LordPose.Tear => 14f, LordPose.Reach => 8f, LordPose.Roar or LordPose.Tugged => 9f, LordPose.Run => 6f, LordPose.Behead or LordPose.Pinned => 13f, LordPose.Hurl => 20f, LordPose.Lift or LordPose.Climb or LordPose.Block => 8f, _ => 4.5f };

    public static LordStance Of(LordPose pose, float since, float wave, float moves, float runs, float clock)
    {
        LordStance s = Upright(wave, moves, runs, clock);
        switch (pose)
        {
            case LordPose.Reach:
            {
                // One arm goes in, deep, and feels around; the other holds the edge.
                float feels = clock * 0.9f;
                (s.Sink, s.Ahead, s.Lean, s.Belly, s.Chest, s.Twist, s.Looks) = (0.42f, 0.12f, 34f, 14f, 16f, -34f, 1f);
                (s.Nod, s.Tilt, s.Spread, s.Jaw) = (8f, 16f, 1f, 0.25f);
                s = s.Right(V(0.12f + 0.14f * Wave(feels), -0.12f + 0.09f * Wave(feels * 1.7f), 1.36f), V(0.25f * Wave(feels), -0.12f, 1f), V(-0.35f, -1f, 0f), 0.14f + 0.12f * Wave(feels * 2.3f));
                return s.Left(V(0.42f, -0.42f, 0.32f), V(0.3f, 0.5f, 1f), V(0.1f, -0.6f, 0.8f), 0.5f);
            }
            case LordPose.Grab:
            {
                float back = Rise(since, 0f, 0.13f) * (1f - Rise(since, 0.13f, 0.1f)), shut = Snap(since, 0.24f, 0.12f), up = Rise(since, 0.55f, 0.5f);
                (s.Sink, s.Ahead, s.Lean, s.Belly, s.Chest, s.Looks) = (0.34f - 0.24f * up, 0.16f - 0.3f * back, 30f - 26f * up - 16f * back, 10f, 12f - 6f * up, 1f);
                (s.Nod, s.Tilt, s.Jaw, s.Spread) = (4f, 12f * up, 0.35f + 0.4f * shut * (1f - up), 1f - shut);
                Vector3 at = Vector3.Lerp(V(0.05f, -0.5f, 1.2f), V(-0.1f, -0.3f, 0.78f), up) + V(0.25f, 0.45f, -0.75f) * back;
                s = s.Right(at, V(-0.25f, 0.15f, 1f), V(-1f, -0.1f, 0f), 0.06f + 0.6f * shut);
                return s.Left(at + V(0.08f, 0f, -0.05f), V(-0.25f, 0.15f, 1f), V(-1f, -0.1f, 0f), 0.06f + 0.6f * shut * (1f - up));
            }
            case LordPose.Tear:
            {
                // Everything pulls together first, and then it gives.
                float pulls = Rise(since, 0.1f, 0.75f), gives = Snap(since, 0.95f, 0.22f), shakes = pulls * (1f - gives) * 0.016f * Mathf.Sin(clock * 71f);
                (s.Sink, s.Lean, s.Belly, s.Chest, s.Looks) = (0.24f + 0.08f * pulls - 0.12f * gives, 12f + 8f * pulls - 18f * gives, 8f + 8f * pulls - 14f * gives, 14f - 26f * gives, 1f - gives);
                (s.Jaw, s.Split, s.Ribs, s.Nod) = (0.3f + 0.5f * pulls, 0.25f * pulls + 0.6f * gives, 0.4f * pulls + 0.6f * gives, 10f - 24f * gives);
                float wide = Mathf.Lerp(-0.22f + 0.12f * pulls, 0.72f, gives) + shakes;
                return s.Hands(V(wide, Mathf.Lerp(-0.12f, 0.12f, gives), Mathf.Lerp(0.88f, 0.42f, gives)), V(0.25f + 0.5f * gives, 0.6f, 0.7f), V(-1f + 1.2f * gives, 0f, 0.5f), 0.92f);
            }
            case LordPose.Roar:
            {
                // First he takes in air, and then he falls open.
                float in_ = Rise(since, 0f, 0.42f) * (1f - Rise(since, 0.42f, 0.16f)), out_ = Snap(since, 0.44f, 0.24f), shakes = out_ * Mathf.Sin(clock * 53f);
                (s.Sink, s.Lean, s.Belly, s.Chest, s.Looks, s.Nod) = (0.08f + 0.26f * out_, 22f * out_ - 8f * in_, 12f * out_ - 8f * in_, 14f * out_ - 16f * in_, 0.7f, 4f - 14f * in_ + 0.8f * shakes);
                (s.Jaw, s.Split, s.Ribs, s.Spread, s.Tilt) = (0.15f + 0.85f * out_, out_ * (0.95f + 0.05f * shakes), out_, 1f, 0.8f * shakes);
                Vector3 at = Vector3.Lerp(V(0.3f, -0.95f, -0.15f), V(0.95f, -0.28f, 0.34f), out_) + V(0f, 0.012f, 0f) * shakes;
                return s.Hands(at, V(0.75f, 0.2f, 0.65f), V(-0.45f, 0f, 0.9f), 0.28f);
            }
            case LordPose.Throw:
            {
                // Out of the hips: far back, and then the whole arm.
                float winds = Rise(since, 0f, 0.38f) * (1f - Rise(since, 0.38f, 0.14f)), goes = Snap(since, 0.4f, 0.2f), after = Rise(since, 0.75f, 0.6f);
                (s.Sink, s.Ahead, s.Lean, s.Twist, s.Belly, s.Chest) = (0.3f * goes * (1f - after) + 0.12f, 0.24f * goes * (1f - after) - 0.12f * winds, 4f - 12f * winds + 26f * goes * (1f - after), 46f * winds - 52f * goes * (1f - after), 6f, 8f);
                (s.Looks, s.Jaw) = (1f, 0.2f + 0.4f * goes * (1f - after));
                Vector3 at = Vector3.Lerp(Vector3.Lerp(V(0.1f, -0.35f, 0.8f), V(0.62f, 0.22f, -0.72f), winds + goes), V(-0.45f, 0.12f, 1.28f), goes);
                s = s.Right(Vector3.Lerp(at, V(0.1f, -1.35f, 0.3f), after), V(0.1f, Mathf.Lerp(0.6f, -0.4f, after), 1f), V(-0.8f, -0.3f, 0.3f), Mathf.Lerp(0.9f, 0.1f, goes));
                return s.Left(Vector3.Lerp(V(0.3f, -0.5f, 0.9f) * winds + V(0.25f, -1.2f, 0f) * (1f - winds), V(0.35f, -1.1f, -0.55f), goes * (1f - after)), V(0.2f, -0.6f, 0.6f), V(-0.5f, 0f, 0.7f), 0.3f);
            }
            case LordPose.Behead:
            {
                // Down, one short pull, up to have a look at it, and then to his belt as if it is nothing.
                float down = Rise(since, 0f, 0.5f), pull = Snap(since, LordRules.Pulls - 0.12f, 0.24f), up = Rise(since, LordRules.Pulls, 0.55f), hangs = Rise(since, LordRules.Hangs - 0.65f, 0.6f), low = down * (1f - up), over = Rise(since, LordRules.Hangs + 0.25f, 0.55f);
                (s.Sink, s.Lean, s.Belly, s.Chest) = (0.1f + 0.62f * low, 4f + 50f * low, 5f + 15f * low, 6f + 14f * low - 9f * pull * (1f - up));
                (s.Looks, s.Nod, s.Tilt, s.Turn, s.Twist) = (1f - down, 20f * low + 10f * up * (1f - hangs) + 34f * hangs * (1f - over), 14f * up * (1f - hangs), 16f * up * (1f - over), -14f * low);
                (s.Jaw, s.Split, s.Lids) = (0.08f + 0.3f * pull * (1f - up), 0f, 0.1f);
                Vector3 reach = V(-0.16f, -0.95f, 0.95f) + V(0f, 0.22f, -0.1f) * pull, holds = V(-0.1f, -0.08f, 1.02f), belt = V(0.02f, -0.92f, 0.3f), rest = V(0.17f, -1.44f, 0.12f);
                Vector3 at = Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(rest, reach, down), holds, up), belt, hangs), rest, over);
                s = s.Right(at, Vector3.Slerp(V(-0.1f, -0.8f, 0.6f), V(-0.3f, 0.1f, 1f), up * (1f - hangs)), V(-0.7f, -0.6f, 0.1f), Mathf.Lerp(Mathf.Lerp(0.15f, 0.9f, Rise(since, 0.4f, 0.2f)), 0.3f, over));
                return s.Left(Vector3.Lerp(V(0.17f, -1.44f, 0.12f), V(0.1f, -0.95f, 0.75f), low), V(0.05f, -0.8f, 0.4f), V(-0.8f, 0f, 0.3f), 0.35f + 0.3f * low);
            }
            case LordPose.Lift:
            {
                // Down to it, and then over his head; there it trembles, and he looks for where.
                float down = Rise(since, 0f, 0.28f) * (1f - Rise(since, 0.3f, 0.4f)), up = Rise(since, 0.3f, 0.4f), shakes = up * 0.012f * Mathf.Sin(clock * 47f);
                (s.Sink, s.Lean, s.Belly, s.Chest, s.Looks) = (0.12f + 0.5f * down, 6f + 46f * down - 14f * up, 6f + 12f * down - 6f * up, 8f - 16f * up, up);
                (s.Jaw, s.Split, s.Nod) = (0.2f + 0.4f * up, 0.2f * up, 6f);
                return s.Hands(Vector3.Lerp(V(0.1f, -1.05f, 0.75f), V(0.08f, 0.78f, 0.06f + shakes), up), V(-0.1f, Mathf.Lerp(-0.3f, 0.9f, up), Mathf.Lerp(1f, 0.3f, up)), V(-1f, 0.2f, 0f), 0.6f);
            }
            case LordPose.Hurl:
            {
                float goes = Snap(since, 0f, 0.2f), after = Rise(since, 0.4f, 0.6f), low = goes * (1f - after);
                (s.Sink, s.Ahead, s.Lean, s.Belly, s.Chest, s.Looks, s.Jaw) = (0.1f + 0.24f * low, 0.26f * low, 4f + 34f * low, 5f + 12f * low, 6f + 14f * low, 1f, 0.2f + 0.5f * low);
                return s.Hands(Vector3.Lerp(Vector3.Lerp(V(0.08f, 0.78f, 0f), V(0.12f, -0.2f, 1.25f), goes), V(0.17f, -1.4f, 0.14f), after), V(0f, -0.4f, 1f), V(-0.4f, -1f, 0.2f), 0.6f - 0.45f * goes);
            }
            case LordPose.Pull:
            {
                // One hand up into the beams, twice a jerk, and then everything comes.
                float up = Rise(since, 0f, 0.35f), jerk = Hump(since, 0.55f, 0.3f) + Hump(since, 1.05f, 0.3f), gives = Snap(since, LordRules.Cracks - 0.35f, 0.25f), after = Rise(since, LordRules.Cracks + 0.1f, 0.5f), high = up * (1f - gives);
                (s.Sink, s.Lean, s.Chest, s.Twist, s.Looks) = (0.05f + 0.14f * jerk + 0.3f * gives * (1f - after), 2f - 10f * high + 24f * gives * (1f - after), 4f - 16f * high + 14f * gives * (1f - after), -16f * high + 20f * gives * (1f - after), 1f);
                (s.Jaw, s.Split) = (0.25f + 0.3f * jerk, 0.2f * jerk);
                s = s.Right(Vector3.Lerp(Vector3.Lerp(V(0.17f, -1.44f, 0.12f), V(0.1f, 1.08f - 0.22f * jerk, 0.3f), up), V(0.05f, -0.75f, 0.7f), gives), Vector3.Slerp(V(0f, 1f, 0.2f), V(0f, -0.7f, 0.7f), gives), V(0f, -0.2f, 1f), 0.75f);
                return s.Left(V(0.45f, -0.75f, 0.35f), V(0.6f, -0.1f, 0.8f), V(0f, -1f, 0.2f), 0.2f);
            }
            case LordPose.Listen:
            {
                // Quite still, with one hand behind where an ear was, and his head from one side to the other.
                float turns = Wave(since * 0.21f);
                (s.Sink, s.Lean, s.Belly, s.Chest, s.Looks) = (0.18f, 14f, 8f, 10f, 0f);
                (s.Turn, s.Tilt, s.Nod, s.Jaw, s.Twist) = (52f * turns, 20f * turns + 12f, 2f, 0.12f + 0.1f * Mathf.Max(0f, Wave(since * 0.9f)), -12f * turns);
                s = s.Right(V(0.16f, 0.24f, 0.24f), V(-0.2f, 1f, 0.2f), V(-0.3f, 0f, 1f), 0.25f);
                return s.Left(V(0.4f, -0.95f, 0.5f), V(0.3f, -0.4f, 1f), V(0f, -1f, 0f), 0.05f);
            }
            case LordPose.Climb:
            {
                // Hand over hand, with his feet behind him.
                float pulls = Wave(since * 2.6f);
                (s.Air, s.Sink, s.Lean, s.Chest, s.Looks, s.Nod, s.Jaw) = (1f, 0f, 8f, -12f, 0f, -34f, 0.3f);
                (s.FootL, s.FootR) = (V(0.14f, -0.95f + 0.2f * pulls, -0.15f - 0.2f * pulls), V(0.14f, -0.95f - 0.2f * pulls, -0.15f + 0.2f * pulls));
                s = s.Right(V(0.12f, 0.95f - 0.3f * pulls, 0.35f), V(0f, 1f, 0.3f), V(0f, -0.2f, 1f), 0.8f);
                return s.Left(V(0.12f, 0.95f + 0.3f * pulls, 0.35f), V(0f, 1f, 0.3f), V(0f, -0.2f, 1f), 0.8f);
            }
            case LordPose.Block:
            {
                // Low, a hand on each post, and he sways from one to the other: nobody comes past.
                float sways = Wave(since * 0.45f), lunges = Mathf.Max(0f, Wave(since * 0.63f + 0.2f));
                (s.Sink, s.Ahead, s.Lean, s.Belly, s.Chest, s.Twist, s.Roll, s.Looks) = (0.36f, 0.1f * lunges, 18f + 9f * lunges, 10f, 12f, 9f * sways, 7f * sways, 1f);
                (s.Tilt, s.Jaw, s.Split, s.Spread) = (14f * sways, 0.3f + 0.5f * lunges, 0.35f * lunges, 1f);
                return s.Hands(V(0.62f, 0.12f, 0.12f), V(0.5f, 0.6f, 0.4f), V(0f, 0f, 1f), 0.25f);
            }
            case LordPose.Pinned:
            {
                // Down on his hands under it. He pushes, it falls back, and at the end he throws it off.
                float down = Snap(since, 0.1f, 0.3f), pushes = down * Mathf.Max(0f, Wave(since * 0.8f - 0.35f)), shakes = pushes * Mathf.Sin(clock * 39f);
                (s.Sink, s.Ahead, s.Lean, s.Belly, s.Chest, s.Looks) = (0.86f * down - 0.18f * pushes, 0.1f, 72f * down - 14f * pushes, 14f, 10f - 12f * pushes, 0f);
                (s.Nod, s.Tilt, s.Turn, s.Jaw, s.Roll) = (-18f - 16f * pushes, 10f * shakes, 14f * Wave(since * 0.5f), 0.3f + 0.6f * pushes, 2f * shakes);
                return s.Hands(V(0.3f, -0.66f + 0.05f * pushes, 0.55f), V(0.2f, 0.1f, 1f), V(0f, -1f, 0f), 0.1f + 0.3f * pushes);
            }
            case LordPose.Pick:
            {
                // On his knees after every coin, one hand after the other.
                float left = Mathf.Max(0f, Wave(since * 1.3f)), right = Mathf.Max(0f, -Wave(since * 1.3f));
                (s.Sink, s.Lean, s.Belly, s.Chest, s.Looks, s.Nod, s.Jaw, s.Twist) = (0.74f, 48f, 14f, 14f, 0.8f, 12f, 0.35f, 14f * Wave(since * 1.3f));
                s = s.Right(V(0.12f, -0.95f + 0.4f * right, 0.8f - 0.55f * right), V(-0.1f, -0.7f, 0.7f), V(-0.4f, -0.8f, 0f), 0.2f + 0.7f * right);
                return s.Left(V(0.12f, -0.95f + 0.4f * left, 0.8f - 0.55f * left), V(-0.1f, -0.7f, 0.7f), V(-0.4f, -0.8f, 0f), 0.2f + 0.7f * left);
            }
            case LordPose.CarryBomb:
                Bears(ref s, wave, moves, 0f, clock);
                return s;
            case LordPose.Tugged:
                Bears(ref s, wave, moves, 1f, clock);
                return s;
            default: return s;
        }
    }

    static LordStance Upright(float wave, float moves, float runs, float clock)
    {
        float breath = Wave(clock * 0.23f), walks = moves * (1f - runs), step = Wave(wave);
        var s = new LordStance
        {
            Sink = 0.06f + 0.03f * walks + 0.2f * runs, Ahead = 0.1f * runs,
            Lean = 3f + 2f * walks + 24f * runs, Belly = 3f + 9f * runs, Chest = 5f - 1.6f * breath + 9f * runs + 3f * runs * Wave(wave * 2f),
            // The shoulders go against the hips, slowly and all the way.
            Twist = -(9f * walks + 15f * runs) * step, Roll = (3.4f * walks + 3f * runs) * Wave(wave + 0.25f),
            Nod = 3f + 1.2f * breath, Turn = 5f * Wave(clock * 0.061f) * (1f - moves), Tilt = 7f + 5f * Wave(clock * 0.047f), Looks = 1f,
            Jaw = 0.05f + 0.03f * breath + 0.32f * runs, Split = 0.05f * runs, Lids = 0.12f, Spread = 0.25f + 0.6f * runs,
        };
        float Hangs(int i) { float side = i == 0 ? 1f : -1f; return side * step; }
        Vector3 Hand(int i)
        {
            float swing = Hangs(i);
            Vector3 hangs = V(0.17f, -1.44f, 0.12f + 0.4f * walks * swing) + V(0.02f, 0.07f, 0f) * (walks * Mathf.Abs(swing));
            // Running, both of them are already with you: one after the other they take hold of the air.
            Vector3 claws = V(0.12f - 0.12f * swing, -0.5f + 0.34f * swing, 0.82f + 0.5f * swing);
            return Vector3.Lerp(hangs, claws, runs);
        }
        Vector3 Fingers(int i) => Vector3.Lerp(V(0.03f, -1f, 0.12f + 0.2f * walks * Hangs(i)), V(-0.1f, 0.1f + 0.35f * Hangs(i), 1f), runs);
        Vector3 Palm(int i) => Vector3.Lerp(V(-1f, 0f, -0.25f), V(-0.3f, -1f, 0.2f), runs);
        float Grip(int i) => Mathf.Lerp(0.3f, 0.2f - 0.12f * Hangs(i), runs);
        return s.Left(Hand(0), Fingers(0), Palm(0), Grip(0)).Right(Hand(1), Fingers(1), Palm(1), Grip(1));
    }

    // Something heavy before his belly. Pulls: they are at it, and he does not give it.
    static void Bears(ref LordStance s, float wave, float moves, float pulls, float clock)
    {
        float jerk = pulls * (0.6f * Mathf.Sin(clock * 9.3f) + 0.4f * Mathf.Sin(clock * 15.7f)), sways = moves * Wave(wave);
        (s.Sink, s.Ahead, s.Lean, s.Belly, s.Chest) = (0.2f + 0.14f * pulls, -0.04f - 0.16f * pulls, 2f - 16f * pulls + 2f * jerk, 6f, 12f + 6f * pulls);
        (s.Twist, s.Roll) = (5f * sways + 11f * jerk, 5f * sways + 4f * jerk);
        (s.Nod, s.Tilt, s.Jaw, s.Split, s.Ribs) = (10f + 6f * pulls, 6f + 8f * jerk, 0.08f + 0.55f * pulls, 0.16f * pulls + 0.05f * Mathf.Abs(jerk), 0.3f * pulls);
        Vector3 at = V(-0.1f, -1.0f + 0.04f * pulls, 0.6f - 0.05f * pulls);
        s = s.Hands(at, V(-0.55f, -0.35f, 0.8f), V(-0.75f, 0.65f, -0.1f), 0.34f + 0.12f * pulls);
    }
}
