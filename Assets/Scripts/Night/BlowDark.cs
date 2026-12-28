using UnityEngine;

// One o'clock, wherever you are: he comes up out of the floor before you, and it is over at once.
public class BlowDark : BlowAct
{
    const float Rises = 0.55f, Strikes = 1.1f, Lifts = 1.25f, Dies = 1.9f, Leaves = 2.6f, Lands = 3.05f;

    public override float Length => 4.2f;
    public override float Hits => Strikes;
    public override float Falls => Lands;
    public override Vector3 Stands => new Vector3(0.3f, 0f, 0.92f + Aside);
    public override (float left, float right, float back, float ahead) Floor => (-0.6f, 0.75f, -1.15f, 1f + Aside);
    public override Vector3 Lies => new Vector3(0f, 0f, -0.5f);
    public override Vector3 LiesTo => Vector3.back;
    public override Vector3[] Films => new[] { new Vector3(-1.8f, 0f, -0.35f) };
    public override (float at, string name, float loud)[] Sounds => new[]
    {
        (0f, "Portal opens", 0.8f), (0.35f, IsFewer ? "Demon breath" : "Demon growls", 1f), (Strikes, "Blow through", 1f), (1.6f, "Heartbeat", 0.8f), (2.1f, "Heartbeat", 0.5f), (Leaves, "Blow leaves", 0.9f), (Lands, "Blow falls", 0.8f),
    };

    public override float Dead(float t) => Go(Dies, Dies + 0.6f, t);
    public override Vector3 Sprays => Stage.Way(0f, 0.4f, -1.8f);

    public override void Pose(float t)
    {
        float wind = Go(Rises, 0.95f, t), hit = Drop(Strikes - 0.07f, Strikes + 0.02f, t), lift = Go(Lifts, 1.85f, t), leaves = Go(Leaves - 0.05f, Leaves + 0.1f, t), falls = Drop(Leaves + 0.03f, Lands, t), dead = Dead(t), high = Him.ChestHigh;

        Vector3 floor = Comes(t, Rises);
        Demon.Shape(Mathf.Clamp01(0.3f + 0.6f * hit * (1f - lift)));
        Demon.Stand(floor, Straight, SinksTo(high + 0.25f) * (1f - 0.8f * lift), Quaternion.Euler(24f + 8f * hit - 12f * lift, 18f * wind * (1f - hit) - 12f * hit, 0f));
        Vector3 back = Stage.At(-0.45f, high + 0.35f, 1.15f), through = Stage.At(0f, high, -0.24f), up = Stage.At(0f, Mathf.Max(high + 0.42f, 1.7f), -0.2f);
        Vector3 held = Vector3.Lerp(Vector3.Lerp(back, through, hit), up, lift), fingers = Vector3.Slerp(Stage.Way(0f, -0.1f, -1f), Stage.Way(0f, 0.45f, -1f), lift);
        if (wind > 0f) Demon.Claw(1, held, fingers, Vector3.down);
        Vector3 chest = Demon.Wrist(1) - Demon.Along(1) * 0.22f;
        // Out of him: he does not come along with it.
        if (leaves > 0f) Demon.Claw(1, Vector3.Lerp(held, Stage.At(0.1f, 1.1f, 0.9f + Aside), leaves), fingers, Vector3.down);
        Demon.Look(falls > 0f ? Stage.At(0f, 0.3f, 0f) : Him.Eye, 14f * wind);

        Him.Stand(Stage.At(0f, 0f, -0.07f * hit), Stage.Turn, Quaternion.Euler(-10f * Go(0.1f, 0.5f, t) * (1f - hit) + 24f * hit, 0f, 0f));
        Him.Keep();
        Quaternion hangs = Stage.Bent(16f + 4f * Rings(t - Strikes, 10f, 2.5f), 0f, -5f);
        Him.Hang(Him.HipsUnderChest(chest, hangs), hangs, 0f, 0.5f * lift * (1f - dead), t);
        Him.Blend(lift);
        for (int i = 0; i < 2; i++) Him.Reach(i, Vector3.Lerp(Him.Shoulder(i) + Stage.Way(i == 0 ? -0.25f : 0.25f, 0.1f, 0.45f) * Him.Arm, Demon.Sleeve(1, 0.34f + Him.Belly, Stage.Way(i == 0 ? -1f : 1f, 0f, 0f)), hit), Go(0.15f, 0.45f, t) * (1f - dead));
        Him.Nod(-8f + 26f * hit + 22f * dead, 0f, -12f * dead);
        Him.Keep();
        Him.Lie(Stage.At(Lies), Stage.Turn * LiesTo, true, -48f);
        Him.Blend(falls);
        Him.Show(0.6f + 0.3f * hit, 1f, dead, t);
    }

    public override BlowShot Film(float t)
    {
        if (t < 1.4f) return Own(0, Vector3.Lerp(Demon.Mouth, Demon.Wrist(1), 0.6f * Go(Strikes, Strikes + 0.15f, t)));
        return From(1, Stage.At(-1.8f, Mathf.Lerp(1.3f, 0.5f, Go(2.2f, 3.1f, t)), -0.35f), Vector3.Lerp(Vector3.Lerp(Him.ChestAt, Demon.HeadAt, 0.35f), Stage.At(0f, 0.4f, 0.1f), Go(Leaves, Lands, t)), 56f);
    }
}
