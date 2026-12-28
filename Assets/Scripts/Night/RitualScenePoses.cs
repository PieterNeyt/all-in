using UnityEngine;
using static RitualSceneBeats;

// How he lies, hangs and gets up in the circle, and what his shadow does meanwhile. Places are those of the circle: the middle of its floor, z the way he faces in the end.
public static class RitualScenePoses
{
    // His hips when he lies, so that the whole of him lies around the middle. The feet end where OwnBody has them: behind the eyes.
    public const float HipsLie = -0.42f, Behind = -0.16f;
    // Of the chest in the air, and where on the trunk he is pulled.
    const float High = 1.55f, Axis = -0.12f, ChestAt = 0.72f, Sole = 0.085f;
    const float ShadeBehind = -0.65f;

    static readonly float[] Pitch = { Lifts, -90f, Up, -58f, 6.4f, -34f, Held, -24f, Spine, -28f, Bursts, -14f, Bursts + 0.3f, -62f, Drops, -80f };
    static readonly Stance lies = new Stance(), hangs = new Stance(), gasps = new Stance(), sits = new Stance(), crouches = new Stance(), stands = new Stance();

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static float Leg(Walker body) => body.Legs[0].Lower.localPosition.magnitude + body.Legs[0].End.localPosition.magnitude;

    // A hand along this way, with its palm to that side.
    static Quaternion Palm(int i, Vector3 along, Vector3 faces) => Quaternion.LookRotation(Stance.Side(i) * Vector3.Cross(faces, along), -along);

    public static void Real(Stance to, Walker body, Transform circle, float t)
    {
        if (t < Slams)
        {
            Lie(lies, body, 0f);
            Hang(hangs, body, t);
            to.Mix(lies, hangs, Height(t));
        }
        else if (t < Gasps)
        {
            float since = t - Slams;
            Lie(lies, body, 11f * Mathf.Exp(-9f * since) * Mathf.Abs(Mathf.Sin(13f * since)));
            to.Mix(lies, lies, 0f);
        }
        else
        {
            Lie(lies, body, 0f);
            Lie(gasps, body, 24f);
            Sit(sits, body);
            Crouch(crouches, body);
            Stand(stands, body);
            if (t < Gasped) to.Mix(lies, gasps, FilmTrack.Rise(t, Gasps, Gasped - Gasps));
            else if (t < Sits) to.Mix(gasps, sits, FilmTrack.Rise(t, Gasped, Sits - Gasped));
            else if (t < Crouches) to.Mix(sits, crouches, FilmTrack.Rise(t, Sits, Crouches - Sits));
            else to.Mix(crouches, stands, FilmTrack.Rise(t, Crouches, Stands - Crouches));
        }
        ToWorld(to, circle);
    }

    static void ToWorld(Stance to, Transform circle)
    {
        Quaternion turn = circle.rotation;
        (to.Hips, to.Turn, to.Head) = (circle.TransformPoint(to.Hips), turn * to.Turn, turn * to.Head);
        for (int i = 0; i < 2; i++)
        {
            (to.Ankles[i], to.Knees[i], to.Feet[i]) = (circle.TransformPoint(to.Ankles[i]), turn * to.Knees[i], turn * to.Feet[i]);
            (to.Wrists[i], to.Elbows[i], to.Hands[i]) = (circle.TransformPoint(to.Wrists[i]), turn * to.Elbows[i], turn * to.Hands[i]);
        }
    }

    // On his back, arms a little away from him, his head aside. Lifted: degrees that the chest comes up.
    static void Lie(Stance to, Walker body, float lifted)
    {
        float leg = Leg(body), arm = body.ArmLength;
        to.Hips = V(0f, Girth.Back(body), HipsLie);
        to.Turn = Quaternion.Euler(lifted - 90f, 0f, 0f);
        to.Head = to.Turn * Quaternion.Euler(-lifted * 0.5f, 26f * (1f - lifted / 24f), 0f);
        for (int i = 0; i < 2; i++)
        {
            float side = Stance.Side(i);
            Vector3 hip = to.Hip(body, i), shoulder = to.Shoulder(body, i), way = V(side * 0.7f, 0f, 0.71f);
            to.Ankles[i] = V(hip.x + side * 0.07f, 0.1f, hip.z + leg * 0.96f);
            to.Knees[i] = V(side * 0.35f, 1f, 0f);
            to.Feet[i] = Quaternion.Euler(-90f, 0f, 0f) * Quaternion.Euler(0f, side * 28f, 0f);
            Vector3 wrist = shoulder + way * (arm * 0.94f);
            to.Wrists[i] = V(wrist.x, 0.05f, wrist.z);
            to.Elbows[i] = V(side, 0.1f, -0.7f);
            to.Hands[i] = Palm(i, way, Vector3.up);
        }
    }

    // By his chest, everything else falls down from it.
    static void Hang(Stance to, Walker body, float t)
    {
        float leg = Leg(body), arm = body.ArmLength, crooked = Crooked(t), sway = Mathf.Sin(t * 1.3f);
        to.Turn = Quaternion.Euler(FilmTrack.At(Pitch, t) - 12f * crooked, 9f * Mathf.Sin(t * 0.7f), 2.5f * sway + 23f * crooked);
        to.Hips = V(0f, High + 0.025f * sway, Axis) - to.Turn * V(0f, body.Head.localPosition.y * ChestAt, 0f);
        to.Head = to.Turn * Quaternion.Euler(-36f, 6f * sway, 9f * Mathf.Sin(t * 0.9f + 1f));
        for (int i = 0; i < 2; i++)
        {
            float side = Stance.Side(i);
            to.Ankles[i] = to.Hip(body, i) + V(side * 0.03f + 0.04f * Mathf.Sin(t * 1.9f + i), -leg * 0.985f, 0.05f * Mathf.Sin(t * 1.5f + i * 2f));
            to.Knees[i] = V(side * 0.2f, 0f, 1f);
            to.Feet[i] = Quaternion.Euler(38f, side * 12f, 0f);
            to.Wrists[i] = to.Shoulder(body, i) + V(side * 0.05f + 0.03f * Mathf.Sin(t * 2.1f + i * 2f), -arm * 0.985f, 0.04f * Mathf.Sin(t * 1.7f + i));
            to.Elbows[i] = V(side * 0.3f, 0f, -1f);
            to.Hands[i] = Quaternion.Euler(0f, side * -14f, 0f);
        }
        Around(to, Turned(t));
    }

    // Turns all of him around the line he hangs on.
    static void Around(Stance to, float degrees)
    {
        Quaternion turn = Quaternion.Euler(0f, degrees, 0f);
        Vector3 Moved(Vector3 at) => turn * (at - V(0f, 0f, Axis)) + V(0f, 0f, Axis);
        (to.Hips, to.Turn, to.Head) = (Moved(to.Hips), turn * to.Turn, turn * to.Head);
        for (int i = 0; i < 2; i++)
        {
            (to.Ankles[i], to.Knees[i], to.Feet[i]) = (Moved(to.Ankles[i]), turn * to.Knees[i], turn * to.Feet[i]);
            (to.Wrists[i], to.Elbows[i], to.Hands[i]) = (Moved(to.Wrists[i]), turn * to.Elbows[i], turn * to.Hands[i]);
        }
    }

    // His feet come under him where he will stand.
    static void Plant(Stance to, Walker body, Vector3 knee)
    {
        for (int i = 0; i < 2; i++)
        {
            float side = Stance.Side(i);
            to.Ankles[i] = V(body.Apart(i), Sole, Behind);
            to.Knees[i] = V(side * knee.x, knee.y, knee.z);
            to.Feet[i] = Quaternion.Euler(0f, side * 7f, 0f);
        }
    }

    static void Sit(Stance to, Walker body)
    {
        (to.Hips, to.Turn) = (V(0f, 0.13f, HipsLie - 0.1f), Quaternion.Euler(8f, 0f, 0f));
        to.Head = Quaternion.Euler(24f, 0f, 0f);
        Plant(to, body, V(0.3f, 1f, 0.2f));
        for (int i = 0; i < 2; i++)
        {
            float side = Stance.Side(i);
            to.Wrists[i] = V(to.Shoulder(body, i).x + side * 0.12f, 0.06f, to.Hips.z - 0.12f);
            to.Elbows[i] = V(side, 0.2f, -0.6f);
            to.Hands[i] = Palm(i, V(side * 0.6f, 0f, -0.8f), Vector3.down);
        }
    }

    static void Crouch(Stance to, Walker body)
    {
        float leg = Leg(body);
        (to.Hips, to.Turn) = (V(0f, Sole + leg * 0.52f, Behind - leg * 0.24f), Quaternion.Euler(40f, 0f, 0f));
        to.Head = Quaternion.Euler(22f, 0f, 0f);
        Plant(to, body, V(0.3f, 0.2f, 1f));
        for (int i = 0; i < 2; i++)
        {
            float side = Stance.Side(i);
            to.Wrists[i] = V(body.Apart(i) * 1.3f, Sole + leg * 0.56f, Behind + leg * 0.2f);
            to.Elbows[i] = V(side, 0.1f, -0.5f);
            to.Hands[i] = Palm(i, V(0f, -0.5f, 0.87f), V(0f, -0.87f, -0.5f));
        }
    }

    static void Stand(Stance to, Walker body)
    {
        (to.Hips, to.Turn, to.Head) = (V(0f, Leg(body) * 0.985f + Sole + 0.01f, Behind), Quaternion.identity, Quaternion.identity);
        Plant(to, body, V(0f, 0f, 1f));
        for (int i = 0; i < 2; i++)
        {
            float side = Stance.Side(i);
            Vector3 shoulder = to.Shoulder(body, i);
            to.Wrists[i] = shoulder + V(side * Mathf.Abs(body.Arms[i].Upper.localPosition.x) * 0.45f, -body.ArmLength * 0.93f, 0f);
            to.Elbows[i] = V(0f, 0f, -1f);
            to.Hands[i] = Quaternion.Euler(-6f, side * -14f, 0f);
        }
    }

    // ---- The shadow

    // How hard a hand of the shadow pulls: at every joint that goes, left and right in turn.
    static float Tugs(int hand, float t)
    {
        float all = 0f;
        for (int i = hand; i < Breaks.Length; i += 2) all += Mathf.Sin(Mathf.Clamp01((t - Breaks[i].Out + 0.08f) / 0.7f) * Mathf.PI) + Mathf.Sin(Mathf.Clamp01((t - Breaks[i].Back + 0.08f) / 0.3f) * Mathf.PI);
        return Mathf.Min(all, 1f);
    }

    // It gets up before he does, stands behind him and pulls at him as at a puppet. While he hangs still it only bows its head.
    public static void Shade(Stance to, Walker body, Transform circle, float t)
    {
        float leg = Leg(body), arm = body.ArmLength, rises = FilmTrack.Rise(t, 1.6f, 2.4f), bows = FilmTrack.Rise(t, Held, 0.5f) * (1f - FilmTrack.Rise(t, Heals - 0.15f, 0.3f)), lets = FilmTrack.Rise(t, Drops, 0.25f);
        to.Turn = Quaternion.Euler(8f + 14f * bows, 5f * Mathf.Sin(t * 0.8f), 3f * Mathf.Sin(t * 0.6f));
        to.Hips = V(0.05f * Mathf.Sin(t * 0.5f), Sole + leg * Mathf.Lerp(0.45f, 0.97f, rises), ShadeBehind);
        to.Head = to.Turn * Quaternion.Euler(16f * bows, 0f, 34f * bows);
        for (int i = 0; i < 2; i++)
        {
            float side = Stance.Side(i), tug = Tugs(i, t);
            to.Ankles[i] = V(body.Apart(i) * 1.5f, Sole, ShadeBehind);
            (to.Knees[i], to.Feet[i]) = (V(side * 0.4f, 0f, 1f), Quaternion.Euler(0f, side * 18f, 0f));
            Vector3 raised = V(side * (0.62f + 0.2f * tug), 0.72f - 0.55f * tug, 0.12f + 0.2f * tug), hanging = V(side * 0.15f, -0.95f, 0.05f), way = Vector3.Slerp(hanging, raised, rises * (1f - lets)).normalized;
            to.Wrists[i] = to.Shoulder(body, i) + way * (arm * Mathf.Lerp(0.96f, 0.82f, tug));
            to.Elbows[i] = V(side, -0.5f, -0.2f);
            to.Hands[i] = Palm(i, (way + V(0f, -0.9f, 0.2f)).normalized, V(-side, 0f, 0f));
        }
        ToWorld(to, circle);
    }
}
