using UnityEngine;

// Up in the air, where it takes far too long, and below you stands one claw, straight up.
public class BlowThrow : BlowAct
{
    const float Grips = 0.3f, Swings = 0.85f, Goes = 1.05f, Tops = 1.55f, Hangs = 2.35f, Strikes = 2.75f, Dies = 3.3f, Lowers = 4.4f, Lands = 5.2f;

    public override float Length => 6.5f;
    public override float Hits => Strikes;
    public override float Falls => Lands;
    public override Vector3 Stands => new Vector3(0.46f, 0f, 0.84f + Aside);
    public override (float left, float right, float back, float ahead) Floor => (-1.05f, 0.8f, -1.1f, 0.9f + Aside);
    public override float High => 3.4f;
    public override Vector3 Lies => new Vector3(0f, 0f, -0.5f);
    public override Vector3 LiesTo => Vector3.right;
    public override Vector3[] Films => new[] { new Vector3(2.1f, 0f, -0.5f), new Vector3(1.1f, 0f, -0.9f), new Vector3(-1.4f, 0f, -1.5f) };
    public override (float at, string name, float loud)[] Sounds => new[]
    {
        (0f, "Demon growls", 0.9f), (Grips, "Blow grips", 0.8f), (Goes, "Blow throws", 1f), (Goes, "Demon step", 0.8f), (1.6f, "Heartbeat", 1f), (2.1f, "Heartbeat", 0.9f), (Strikes, "Turn spine", 1f), (Strikes, "Blow through", 0.9f),
        (3.3f, "Heartbeat", 0.6f), (3.6f, "Blow last breath", 0.8f), (Lowers, "Turn stretch", 0.6f), (Lands, "Blow falls", 0.7f),
    };

    public override float Dead(float t) => Go(Dies, Dies + 0.8f, t);
    public override Vector3 Sprays => Stage.Way(0f, 2.6f, 0f);

    public override void Pose(float t)
    {
        float grips = Go(0.04f, Grips, t), swings = Go(Grips + 0.1f, Swings, t), flies = Mathf.Clamp01((t - Goes) / (Tops - Goes)), sinks = Drop(Hangs, Strikes, t), hit = Go(Strikes, Strikes + 0.1f, t), raises = Go(1.3f, 1.8f, t), lowers = Go(Lowers, Lands, t), leaves = Go(Lands - 0.12f, Lands + 0.1f, t), dead = Dead(t);
        float high = Him.ChestHigh, throws = Go(Swings, Goes, t);

        Vector3 floor = Comes(t, Grips);
        Demon.Shape(Mathf.Clamp01(0.25f + 0.55f * Go(1.7f, 2.4f, t) * (1f - hit) + 0.2f * hit));
        Demon.Stand(floor, Straight, Mathf.Lerp(SinksTo(high + 0.3f) + 0.1f * swings, 0f, throws) + 0.1f * Mathf.Exp(-6f * Mathf.Max(0f, t - Strikes)) * hit + 0.4f * lowers, Quaternion.Euler(24f + 12f * swings * (1f - throws) - 26f * raises + 22f * lowers, 14f * swings * (1f - raises), 0f));
        // By his clothes, with the tips of his claws, down, and up. Before him and not above him, or who comes down lands on his head.
        Vector3 grip = Stage.At(-0.04f, high - 0.08f - 0.22f * swings, Him.Belly + 0.27f), top = Stage.At(-0.05f, Mathf.Lerp(1.3f, 2.4f, raises), Mathf.Lerp(Him.Belly + 0.2f, 0.05f, raises)), down = Stage.At(-0.05f, 0.62f, -0.1f);
        Vector3 wrist = Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(Stage.At(-0.4f, 1.1f, 0.7f), grip, grips), top, throws) + Stage.Way(0f, 0f, 0.3f * Mathf.Sin(Go(Swings, 1.35f, t) * Mathf.PI)), down, lowers);
        Vector3 fingers = Vector3.Slerp(Stage.Way(0.1f, -0.6f, -0.8f), Stage.Way(0f, 1f, -0.05f), throws), curl = Vector3.Slerp(Stage.Way(0f, 0.6f, -0.8f), Stage.Way(0.3f, -0.4f, 1f), throws);
        if (grips > 0f) Demon.Claw(1, wrist, fingers, curl);
        Vector3 caught = Demon.Wrist(1) - Demon.Along(1) * 0.12f;
        // Out of him: he does not come along with it.
        if (leaves > 0f) Demon.Claw(1, wrist + Stage.Way(0.1f, 0.4f, 0.6f) * leaves, fingers, curl);
        Demon.Look(raises > 0f ? Him.ChestAt : Him.Eye, 12f * raises);

        // Over on his back: whoever flies sees the ceiling go by, and then what waits.
        Quaternion lies = Quaternion.LookRotation(Stage.Way(0.12f, 1f, 0f), Stage.Way(1f, -0.12f, 0f));
        Vector3 above = Stage.At(0f, 2.8f, 0f), chest = t < Hangs ? Vector3.Lerp(Stage.At(0f, high - 0.12f, 0f), above, 1f - (1f - flies) * (1f - flies)) + Vector3.down * (0.05f * Go(Tops, Hangs, t)) : Vector3.Lerp(above + Vector3.down * 0.05f, caught, sinks);
        Quaternion turns = Quaternion.Slerp(Stage.Turn, lies, Go(Goes, Hangs, t));
        Him.Stand(Stage.Origin, Stage.Turn, Quaternion.Euler(16f * swings, 0f, 0f), 0.16f * swings);
        Him.Keep();
        Him.Hang(Him.HipsUnderChest(chest, turns), turns, Mathf.Lerp(0.75f, 0.45f, hit) - 0.12f * Rings(t - Strikes, 9f, 2.5f), flies * (1f - hit) * 0.8f, t * 0.7f);
        Him.Blend(Go(Goes - 0.06f, Goes + 0.1f, t));
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            Him.Hold(i, Demon.Sleeve(1, 0.08f, Stage.Way(side, 0f, 0f)), grips * (1f - throws));
            // Nothing to hold on to.
            Him.Reach(i, Him.Shoulder(i) + Him.Turn * new Vector3(side * 0.7f, 0.4f + 0.25f * Mathf.Sin(t * 7f + i * 2f), 0.4f) * Him.Arm, flies * (1f - hit));
            // Over his head, away from the one below him.
            Him.Reach(i, Him.Shoulder(i) + Him.Turn * new Vector3(side * 0.7f, 0.45f, -0.5f) * Him.Arm, hit);
        }
        Him.Nod(Mathf.Lerp(-12f * flies, -48f, hit), 0f, 9f * dead);
        Him.Keep();
        Him.Lie(Stage.At(Lies), Stage.Turn * LiesTo, true, 40f);
        Him.Blend(Go(Lands - 0.3f, Lands + 0.05f, t));
        Him.Show(0.8f, 1f, dead, t);
    }

    public override BlowShot Film(float t)
    {
        if (t < (IsFewer ? 1.5f : 2.2f)) return Own(0, Vector3.Lerp(Demon.Mouth, Demon.Wrist(1) + Vector3.up * 0.1f, Go(1.5f, 1.9f, t)));
        if (t < 3.7f) return From(1, Stage.At(2.1f, 1f, -0.5f), Vector3.Lerp(Him.ChestAt, Demon.HeadAt, 0.45f), 58f);
        if (t < Lowers + 0.15f) return From(2, Him.FaceAt + Stage.Way(0.5f, -0.12f, -0.6f), Him.FaceAt, 42f, -6f);
        return From(3, Stage.At(-1.4f, 0.3f, -1.5f), Vector3.Lerp(Him.ChestAt, Stage.At(0f, 0.5f, 0f), Go(Lowers, Lands, t)), 54f);
    }
}
