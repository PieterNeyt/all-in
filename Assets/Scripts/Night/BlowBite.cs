using UnityEngine;

// He takes you by both arms and brings you to his mouth. It opens, and does not stop opening.
public class BlowBite : BlowAct
{
    const float Grips = 0.25f, Lifted = 1f, Strikes = 1.95f, Throws = 3.75f, Lands = 4.3f, Dies = 2.7f;

    public override float Length => 5.9f;
    public override float Hits => Strikes;
    public override float Falls => Lands;
    public override Vector3 Stands => new Vector3(0f, 0f, 0.96f + Aside);
    public override (float left, float right, float back, float ahead) Floor => (-0.6f, 0.7f, -1.4f, 1f + Aside);
    public override Vector3 Lies => new Vector3(0.2f, 0f, -0.6f);
    public override Vector3 LiesTo => new Vector3(0.45f, 0f, -0.89f);
    public override Vector3[] Films => new[] { new Vector3(-1.85f, 0f, 0.3f), new Vector3(1.3f, 0f, -1.6f) };
    public override (float at, string name, float loud)[] Sounds => new[]
    {
        (0f, "Demon breath", 1f), (Grips, "Blow grips", 0.9f), (0.7f, "Heartbeat", 0.9f), (1.05f, "Turn jaw", 0.9f), (1.4f, "Heartbeat", 0.9f), (Strikes, IsFewer ? "Demon growls" : "Demon screams", 0.7f), (Strikes, "Blow bites", 1f),
        (2.35f, "Blow shakes", 1f), (2.8f, "Blow shakes", 1f), (3.25f, "Blow shakes", 0.9f), (Throws, "Blow throws", 1f), (Lands, "Blow falls", 1f), (4.6f, "Demon growls", 0.9f),
    };

    public override float Dead(float t) => Go(Dies, Dies + 0.7f, t);
    public override Vector3 Sprays => Stage.Way(-0.9f, 0.9f, -0.6f);

    public override void Pose(float t)
    {
        float grips = Go(0.04f, Grips, t), lift = Go(0.35f, Lifted, t), hit = Drop(Strikes - 0.05f, Strikes + 0.07f, t), throws = Go(Throws, Throws + 0.16f, t), falls = Drop(Throws + 0.06f, Lands, t), dead = Dead(t);
        // Three times to and fro, and every time less is left that holds on.
        float shakes = Mathf.Sin((t - 2.1f) * 13f) * Go(2.1f, 2.3f, t) * (1f - Go(3.4f, Throws, t)), high = Mathf.Max(Him.NeckHigh + 0.12f, 1.72f);

        Vector3 floor = Comes(t, Grips);
        float open = Mathf.Lerp(0.2f, 1f, Go(1f, 1.8f, t)) * (1f - 0.72f * hit) + 0.75f * Go(Throws + 0.2f, 4.7f, t) * (1f - Go(5.1f, 5.6f, t));
        Demon.Shape(Mathf.Clamp01(open));
        Demon.Stand(floor, FacesHim(floor), SinksTo(Him.NeckHigh + 0.2f) * (1f - lift) + 0.08f * hit, Quaternion.Euler(Mathf.Lerp(26f, 16f, lift) - 10f * Go(1.2f, 1.8f, t) * (1f - hit) + 16f * hit * (1f - throws), 26f * shakes, 6f * shakes));

        // His neck comes into the mouth, and goes where that goes.
        Quaternion hangs = Stage.Bent(-4f - 12f * hit, 22f * shakes, 24f * shakes - 7f * hit);
        Vector3 held = Stage.At(0f, Mathf.Lerp(Him.NeckHigh, high, lift), 0f), neck = Vector3.Lerp(held, Demon.Mouth + Stage.Way(0.03f, -0.05f, -0.09f), hit);
        Him.Stand(Stage.Origin, Stage.Turn, Quaternion.Euler(-8f * grips, 0f, 0f));
        Him.Keep();
        Him.Hang(Him.HipsUnderNeck(neck, hangs), hangs, 0.8f * hit, lift * (1f - dead), t);
        Him.Blend(Mathf.Clamp01(lift * 1.6f));
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            // Against him, his elbows down between the claws that hold him.
            float pushes = grips * (1f - throws) * (1f - dead);
            Him.Reach(i, Demon.HeadAt + Stage.Way(side * (0.2f + 0.8f * dead), -0.12f, -0.16f), pushes);
            if (pushes > 0f) Him.Bends(i, new Vector3(side * 0.15f, -1f, Mathf.Lerp(-1f, 0f, pushes)));
        }
        Him.Nod(-22f * lift * (1f - hit) + 24f * dead, -34f * hit, -38f * hit);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            // His left is on the right of whoever looks at him.
            Vector3 arm = Him.Shoulder(1 - i) + Him.Turn * new Vector3(-side * (Him.ArmWide + 0.055f), -0.1f, 0.12f);
            Vector3 wrist = Vector3.Lerp(Vector3.Lerp(Stage.At(-side * 0.5f, 1.2f, 0.7f), arm, grips), Stage.At(-side * 0.75f, 1.15f, 0.6f), throws);
            if (grips > 0f) Demon.Claw(i, wrist, Him.Turn * new Vector3(side * 0.05f, 0.1f, -1f), Him.Turn * new Vector3(side, -0.2f, 0f));
        }
        Demon.Look(throws > 0f ? Vector3.Lerp(Stage.At(0f, 0.9f, -0.6f), Stage.At(0f, 4f, -1.5f), Go(Throws, 4.7f, t)) : hit > 0f ? Stage.At(0.1f, high - 0.1f, -0.6f) : Him.Eye, 16f * Go(1f, 1.7f, t) * (1f - hit) + 34f * hit * (1f - throws) + 10f * shakes);

        Him.Keep();
        Him.Lie(Stage.At(Lies), Stage.Turn * LiesTo, true, -62f);
        Him.Blend(falls);
        Him.Show(0.5f + 0.5f * hit, 1f, dead, t);
    }

    public override BlowShot Film(float t)
    {
        if (t < (IsFewer ? 0.9f : Strikes + 0.02f)) return Own(0, Demon.Mouth);
        if (t < Throws + 0.05f) return From(1, Stage.At(-1.85f, 1.35f, 0.3f), Vector3.Lerp(Him.ChestAt, Demon.HeadAt, 0.5f), 50f);
        return From(2, Stage.At(1.3f, 0.28f, -1.6f), Vector3.Lerp(Him.ChestAt, Stage.At(0f, 0.95f, 0.4f), Go(Throws, 4.6f, t)), 56f, 5f);
    }
}
