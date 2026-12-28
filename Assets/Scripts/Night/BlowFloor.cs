using System;
using UnityEngine;

// The floor under your feet is gone and full of arms. They have time. He only comes to push you under, and what comes up again is not breathing.
public class BlowFloor : BlowAct
{
    const float Opens = 0.2f, Grips = 0.95f, Pulls = 1.15f, Tips = 1.75f, Pushes = 3.55f, Under = 4.25f, Back = 5.2f, Lands = 5.95f;
    const int Hands = 7;
    const float Wide = 0.85f;

    Transform[] arms, wrists;

    public override float Length => 7.2f;
    public override float Hits => Under;
    public override float Falls => Lands;
    public override Vector3 Stands => new Vector3(0f, 0f, 1.45f);
    public override (float left, float right, float back, float ahead) Floor => (-0.55f, 0.6f, -0.75f, 1.45f);
    public override Vector3 Lies => Vector3.zero;
    public override Vector3 LiesTo => Vector3.forward;
    public override Vector3[] Films => new[] { new Vector3(1.55f, 0f, 0.95f), new Vector3(0.9f, 0f, -1.3f) };
    public override (float at, string name, float loud)[] Sounds => new[]
    {
        (0.1f, "Portal opens", 0.8f), (Grips, "Blow hands", 0.9f), (Pulls, "Body dragged", 0.9f), (1.5f, "Turn fingers", 0.7f), (Tips + 0.2f, "Wet slap", 0.7f), (2f, "Muffled scream", 0.8f), (2.5f, "Demon breath", 0.9f), (3f, "Heartbeat", 0.9f), (3.4f, "Heartbeat", 0.9f),
        (3.8f, "Heartbeat", 0.9f), (Under, "Blow sinks", 1f), (4.6f, "Heartbeat", 0.4f), (Back, "Turn breath", 0.6f), (Lands, "Blow falls", 0.6f), (6.3f, "Portal shuts", 0.6f),
    };

    public override float Dead(float t) => t >= Under + 0.3f ? 1f : 0f;
    // Nobody bleeds here.
    public override float Flies(float t) => -1f;
    public override float Wounds(float t) => 0f;
    // His own eyes go under with him.
    public override float Shut(float t) => Mathf.Max(base.Shut(t), Go(Under - 0.12f, Under - 0.02f, t) * (1f - Go(Under + 0.1f, Under + 0.35f, t)));

    public override void Pose(float t)
    {
        float pushes = Go(Pushes - 0.5f, Pushes, t), under = Drop(Under - 0.2f, Under, t), back = Go(Back, Lands, t), falls = Go(Tips, Tips + 0.5f, t), shuts = Go(6f, 6.7f, t);
        // In jerks, and every one is less deep than the last.
        float pulled = 0.4f * Go(Pulls, Pulls + 0.18f, t) + 0.3f * Go(1.6f, 1.78f, t) + 0.18f * Go(2.35f, 2.5f, t) + 0.12f * Go(3f, 3.15f, t);

        Vector3 floor = Comes(t, 0.6f);
        Demon.Shape(Mathf.Clamp01(0.2f + 0.3f * pushes * (1f - under) + 0.08f * Shiver(t * 0.2f, 1f)));
        float bows = Go(1.6f, 2.6f, t) * (1f - 0.5f * Go(4.5f, 5.2f, t));
        Demon.Stand(floor, FacesHim(floor), 0.12f + 0.5f * bows, Quaternion.Euler(20f + 26f * bows + 8f * under, 0f, 0f));
        Demon.Look(Him.Eye, 22f * bows * (1f - pushes));
        if (arms == null) Make();
        Hole(Go(Opens, Grips, t) * (1f - shuts));

        // Down to his chest, then over on his arms, clawing at a floor that still is one.
        float deep = (Him.HipsHigh + 0.12f) * pulled;
        Quaternion leans = Stage.Bent(Mathf.Lerp(8f * Go(Grips, Pulls, t), 34f, falls), 5f * Shiver(t * 0.3f, 2f) * falls, 0f);
        Vector3 hips = Stage.At(0f, Him.HipsHigh - deep, -0.12f * falls);
        Him.Stand(Stage.Origin, Stage.Turn, Quaternion.identity);
        Him.Keep();
        Him.Hang(hips, leans, 0.2f, 0.3f * pulled, t);
        Him.Blend(Go(Pulls, Pulls + 0.15f, t));
        for (int i = 0; i < 2; i++)
        {
            // One hand after the other, and both slide back.
            float claws = Mathf.Repeat(t * 1.6f + i * 0.5f, 1f), side = i == 0 ? -1f : 1f;
            Him.Reach(i, Stage.At(side * 0.24f, 0.1f + 0.1f * Mathf.Sin(Mathf.Min(claws * 3f, 1f) * Mathf.PI), 0.68f - 0.24f * claws), falls);
        }
        Him.Nod(24f * Go(Grips, Pulls, t) * (1f - falls), 0f, 0f);
        Him.Look(Demon.HeadAt, falls * (1f - 0.4f * pushes));
        if (t >= Under - 0.2f)
        {
            Him.Keep();
            Him.Hang(hips + Vector3.down * 1.7f, leans, 0.2f, 0f, t);
            Him.Blend(under);
        }
        // On his back, as the water gives somebody back.
        if (t >= Back)
        {
            Him.Lie(Stage.Origin + Vector3.down * (0.6f * (1f - back)), Stage.Turn * LiesTo, true, 24f * back);
        }
        Him.Show(0.7f * falls, 1f, Dead(t), t);

        // His claw on the head of whoever still holds on.
        Vector3 crown = Him.Crown + Stage.Way(0f, 0.03f, 0.14f);
        if (pushes > 0f && t < Back) Demon.Claw(1, Vector3.Lerp(Stage.At(-0.3f, 1f, 1f), t < Under ? crown : Stage.At(0f, 0.12f, 0.3f), pushes), Stage.Way(0f, t < Under ? 0f : -0.35f, -1f), Vector3.down);
        Hold(t, back, shuts);
    }

    void Hole(float open)
    {
        MeshRenderer shade = Demon.Shade;
        shade.gameObject.SetActive(open > 0f);
        // From above only its inside is drawn: a flat black place.
        shade.transform.SetPositionAndRotation(Stage.At(0f, 0.012f, 0f), Stage.Turn);
        shade.transform.localScale = new Vector3(Wide * open, 0.006f, Wide * open);
    }

    void Make()
    {
        (arms, wrists) = (new Transform[Hands], new Transform[Hands]);
        for (int i = 0; i < Hands; i++)
        {
            Walker.Limb arm = Demon.Arms[i % 2];
            arms[i] = UnityEngine.Object.Instantiate(arm.Lower, On);
            wrists[i] = Array.Find(arms[i].GetComponentsInChildren<Transform>(true), t => t.name == arm.End.name);
            foreach (MeshRenderer skin in arms[i].GetComponentsInChildren<MeshRenderer>(true)) skin.renderingLayerMask = DemonLook.Unlit;
        }
    }

    // Straight up out of the dark, on him, and slowly away when it is done.
    void Hold(float t, float back, float shuts)
    {
        for (int i = 0; i < Hands; i++)
        {
            Transform arm = arms[i], wrist = wrists[i];
            wrist.localPosition = Demon.Arms[i % 2].End.localPosition;
            float around = i * 2f * Mathf.PI / Hands + 0.4f, comes = Go(0.35f + 0.06f * i, Grips + 0.03f * i, t);
            arm.gameObject.SetActive(comes > 0f && shuts < 1f);
            Vector3 root = new Vector3(Mathf.Sin(around), 0f, Mathf.Cos(around)) * 0.5f, body = Stage.In(Him.ChestAt);
            // While he stands at his knees; later at his back and shoulders, always from below.
            Vector3 low = root * 0.45f + new Vector3(0f, 0.3f + 0.07f * (i % 3), 0f), upon = new Vector3(body.x + root.x * 0.55f, Mathf.Max(0.12f, body.y + 0.08f + 0.05f * (i % 3)), body.z + root.z * 0.5f), over = root * 0.62f + new Vector3(0f, 0.24f, 0f), closed = root * 0.4f + new Vector3(0f, 0.05f, 0f);
            Vector3 at = Vector3.Lerp(Vector3.Lerp(low, upon, Go(1.6f + 0.08f * i, 2.3f + 0.08f * i, t)), closed, Go(Under - 0.15f, Under + 0.25f, t));
            at = Vector3.Lerp(at, over, back);
            at += Vector3.down * (1.1f * (1f - comes) + 0.9f * shuts + 0.5f * Go(Under + 0.1f, Under + 0.5f, t) * (1f - Go(Back - 0.25f, Back + 0.1f, t)));
            at += new Vector3(0.02f * Mathf.Sin(t * 2.3f + i), 0.015f * Mathf.Sin(t * 3.1f + i * 2f), 0f);
            Vector3 way = (Stage.At(at) - Stage.At(root + Vector3.down * 0.55f)).normalized, inwards = Stage.At(0f, at.y, 0f) - Stage.At(at);
            arm.rotation = Quaternion.LookRotation(-Vector3.ProjectOnPlane(inwards, way), -way);
            arm.position = Stage.At(at) - way * wrist.localPosition.magnitude;
            // The hand bends over what it has.
            Vector3 fingers = Vector3.Slerp(way, inwards.normalized, 0.6f * comes);
            wrist.rotation = Quaternion.LookRotation(-Vector3.ProjectOnPlane(Vector3.down, fingers), -fingers);
        }
    }

    public override BlowShot Film(float t)
    {
        if (t < 2.1f) return Own(0, Vector3.Lerp(Stage.At(0f, 0.1f, 0.35f), Demon.HeadAt, Go(1.5f, 1.95f, t)));
        if (t < Pushes - 0.05f) return From(1, Stage.At(1.55f - 0.1f * (t - 2.1f), 0.5f, 0.95f), Vector3.Lerp(Him.ChestAt, Him.FaceAt, 0.5f) + Vector3.up * 0.12f, 52f);
        if (t < Under + 0.05f) return Own(2, Demon.HeadAt);
        return From(3, Stage.At(0.9f, 2.1f - 0.12f * (t - Under), -1.3f), Stage.At(0f, 0.15f, 0.15f), 54f);
    }
}
