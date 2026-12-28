using UnityEngine;

// He was before you and is gone. Then his claw comes out of your chest, from behind. Time stands still, he lifts you, and your eyes go out.
public class BlowFist : BlowAct
{
    const float Gone = 0.35f, Strikes = 1.25f, Through = 1.32f, Goes = 2.5f, Lifts = 2.6f, Dies = 4.1f, Leaves = 5.1f, Lands = 5.75f;
    // How much of time is left while it stands still.
    const float Still = 0.05f;

    public override float Length => 7.2f;
    public override float Hits => Strikes;
    public override float Falls => Lands;
    public override Vector3 Stands => new Vector3(-0.42f, 0f, -0.8f - 0.6f * Aside);
    public override (float left, float right, float back, float ahead) Floor => (-0.95f, 0.55f, -0.95f - Aside, 1.2f);
    public override Vector3 Lies => new Vector3(0f, 0f, 0.55f);
    public override Vector3 LiesTo => Vector3.forward;
    public override Vector3[] Films => new[] { new Vector3(1.75f, 0f, 1.35f), new Vector3(0.4f, 0f, 1f), new Vector3(1.25f, 0f, 1.9f) };
    public override (float at, string name, float loud)[] Sounds => new[]
    {
        (0.05f, "Turn drone", 0.5f), (0.7f, "Demon breath", 0.8f), (Strikes, "Blow through", 1f), (1.75f, "Heartbeat", 1f), (2.35f, "Heartbeat", 0.9f), (2.65f, "Turn stretch", 0.6f), (3.05f, "Heartbeat", 0.75f),
        (3.95f, "Heartbeat", 0.55f), (4.2f, "Blow last breath", 0.8f), (Leaves, "Blow leaves", 1f), (Lands, "Blow falls", 0.8f), (6.1f, "Demon growls", 0.6f),
    };

    static float Slowed(float t) => t < Through ? t : t < Goes ? Through + (t - Through) * Still : t - (Goes - Through) * (1f - Still);
    public override float Flies(float t) => Slowed(t) - Strikes;
    public override float Dead(float t) => Go(Dies, Dies + 0.9f, t);
    // A long blink: when your eyes open the place before you is empty.
    public override float Shut(float t) => Mathf.Max(base.Shut(t), Go(0.04f, 0.14f, t) * (1f - Go(0.42f, 0.62f, t)));

    public override void Pose(float t)
    {
        float hit = Mathf.Clamp01((t - Strikes) / (Through - Strikes)), wind = Go(0.75f, 1.2f, t) * (1f - hit), lift = Go(Lifts, Lifts + 1.1f, t), leaves = Drop(Leaves, Leaves + 0.14f, t), looks = Go(1.55f, 2.4f, t), dead = Dead(t), falls = Drop(Leaves + 0.08f, Lands, t);
        // His wrist comes out this far before the middle of him.
        float high = Him.ChestHigh, comes = Him.Belly + 0.12f;

        Vector3 floor = Comes(t, Gone);
        Demon.Shape(Mathf.Clamp01(0.15f + 0.45f * hit - 0.3f * looks + 0.25f * lift));
        Demon.Stand(floor, Quaternion.Slerp(FacesHim(floor), Straight, Go(0.1f, Gone, t)), SinksTo(high + 0.25f) * (1f - 0.75f * lift), Quaternion.Euler(24f + 12f * hit - 14f * lift, 20f * wind - 20f * hit * (1f - lift), 0f));
        Vector3 back = Stage.At(0.42f, high + 0.3f, -1.1f), through = Stage.At(0.02f, high, comes), up = Stage.At(0.02f, Mathf.Max(high + 0.5f, 1.78f), Mathf.Min(comes, 0.42f));
        Vector3 held = Vector3.Lerp(Vector3.Lerp(back, through, hit), up, lift), fingers = Vector3.Slerp(Stage.Way(0f, -0.12f, 1f), Stage.Way(0f, 0.5f, 1f), lift);
        if (t > Gone) Demon.Claw(1, held, fingers, Vector3.down);
        Demon.Look(t < Strikes ? Stage.At(0f, Him.EyeHigh, 0f) : Him.FaceAt, 9f * hit + 14f * lift);

        // The blow takes him along, and there he stays.
        Him.Stand(Stage.At(0f, 0f, 0.09f * hit), Stage.Turn, Quaternion.Euler(-15f * hit + 21f * looks, 4f * hit, 3f * hit));
        Him.Keep();
        Vector3 along = Demon.Along(1), chest = Demon.Wrist(1) - along * Mathf.Lerp(comes, Him.Belly - 0.02f, lift);
        // Out of him: he does not come along with it.
        if (leaves > 0f) Demon.Claw(1, Vector3.Lerp(held, Stage.At(0f, 1.1f, -1f), leaves), fingers, Vector3.down);
        Quaternion hangs = Stage.Bent(12f + 3f * Rings(t - Lifts, 6f, 1.2f), 0f, 5f);
        Him.Hang(Him.HipsUnderChest(chest, hangs), hangs, 0f, 0.35f * lift * (1f - dead), t);
        Him.Blend(lift);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            Him.Reach(i, Him.Shoulder(i) + Stage.Way(side * 0.5f, 0.12f, 0.6f) * Him.Arm, hit * (1f - looks));
            // Both hands on what comes out of him.
            Him.Hold(i, Demon.Sleeve(1, 0.05f, Stage.Way(side, 0f, 0f)), looks * (1f - dead) * (1f - leaves));
        }
        Him.Nod(-26f * hit * (1f - looks) + 42f * looks * (1f - lift) + 8f * lift * (1f - dead) + 46f * dead, 0f, 13f * dead);
        Him.Keep();
        Him.Lie(Stage.At(Lies), Stage.Turn * LiesTo, false, 68f);
        Him.Blend(falls);
        Him.Show(0.75f * hit * (1f - 0.4f * looks), hit, dead, Slowed(t));
    }

    public override BlowShot Film(float t)
    {
        if (t < 2f) return Own(0, Vector3.Lerp(Stage.At(0f, Him.EyeHigh - 0.05f, 3f), Demon.Wrist(1), Go(Through + 0.05f, 1.75f, t)));
        if (t < 3.7f) return From(1, Stage.At(1.75f - 0.12f * (t - 2f), 1.15f, 1.35f), Him.ChestAt, 50f);
        if (t < Leaves) return From(2, Him.FaceAt + Stage.Way(0.36f, 0.04f, 0.78f - 0.08f * (t - 3.7f)), Him.FaceAt, 38f, 4f);
        return From(3, Stage.At(1.25f, 0.24f, 1.9f), Vector3.Lerp(Him.ChestAt, Stage.At(0f, 0.45f, -0.1f), Go(Leaves, Lands, t)), 52f);
    }
}
