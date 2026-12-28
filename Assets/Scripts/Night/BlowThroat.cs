using UnityEngine;

// By the throat, off the floor, face to face. One by one his fingers go straight before your eyes, and then they are in you.
public class BlowThroat : BlowAct
{
    const float Grips = 0.28f, Lifted = 1.35f, Shows = 1.7f, Strikes = 3.3f, Twists = 3.95f, Dies = 4.2f, Leaves = 5f, Lands = 5.55f;

    public override float Length => 6.9f;
    public override float Hits => Strikes;
    public override float Falls => Lands;
    public override Vector3 Stands => new Vector3(0f, 0f, 1.06f + Aside);
    public override (float left, float right, float back, float ahead) Floor => (-0.6f, 0.55f, -1.1f, 1.1f + Aside);
    public override Vector3 Lies => new Vector3(0f, 0f, -0.45f);
    public override Vector3 LiesTo => Vector3.back;
    public override Vector3[] Films => new[] { new Vector3(1.95f, 0f, 0.45f), new Vector3(-1.2f, 0f, -1.5f) };
    public override (float at, string name, float loud)[] Sounds => new[]
    {
        (0f, "Demon growls", 0.9f), (Grips, "Blow grips", 1f), (0.6f, "Turn stretch", 0.7f), (1f, "Blow chokes", 0.9f), (Shows, "Turn fingers", 0.8f), (2.5f, "Heartbeat", 0.9f), (3f, "Heartbeat", 0.9f),
        (Strikes, "Blow through", 1f), (Twists, "Bone cracks", 1f), (4.4f, "Heartbeat", 0.5f), (Leaves, "Blow leaves", 0.9f), (Leaves, "Demon breath", 0.8f), (Lands, "Blow falls", 0.8f),
    };

    public override float Dead(float t) => Go(Dies, Dies + 0.8f, t);
    // Out at his back.
    public override Vector3 Sprays => Stage.Way(0f, 0.3f, -1.8f);

    public override void Pose(float t)
    {
        float grips = Go(0.05f, Grips, t), lift = Go(0.45f, Lifted, t), shows = Go(Shows, Shows + 0.6f, t), hit = Drop(Strikes, Strikes + 0.08f, t), twist = Go(Twists, Twists + 0.12f, t), leaves = Go(Leaves - 0.05f, Leaves + 0.12f, t), dead = Dead(t), falls = Drop(Leaves + 0.03f, Lands, t);
        float low = Him.NeckHigh, high = Mathf.Max(low + 0.4f, 1.92f);

        Vector3 floor = Comes(t, Grips);
        Demon.Shape(Mathf.Clamp01(0.2f + 0.2f * shows + 0.5f * hit * (1f - twist)));
        Demon.Stand(floor, FacesHim(floor), SinksTo(low + 0.2f) * (1f - lift) + 0.25f * leaves, Quaternion.Euler(Mathf.Lerp(26f, 12f, lift) + 10f * hit + 8f * leaves, 12f * hit, 0f));
        // The long left one has his throat: the palm along the front of his neck, the fingers around it.
        Vector3 fingers = new Vector3(-0.75f, 0f, -0.66f), palm = new Vector3(-0.66f, 0f, 0.75f) * (Him.Throat + 0.045f) - fingers * 0.09f + Vector3.down * 0.03f;
        Vector3 throat = Stage.At(new Vector3(0f, Mathf.Lerp(low, high, lift), 0.04f * lift) + palm);
        if (grips > 0f) Demon.Claw(0, Vector3.Lerp(Stage.At(0.3f, 1.4f, 0.8f), throat, grips), Stage.Turn * fingers, Stage.Way(0.66f, 0f, -0.75f));
        Vector3 neck = Demon.Wrist(0) - Stage.Turn * palm;
        // He lets go, and who falls does not come along with it.
        if (leaves > 0f) Demon.Claw(0, throat + Stage.Way(0.12f, -0.05f, 0.65f) * leaves, Stage.Turn * fingers, Stage.Way(0.66f, 0f, -0.75f));
        Vector3 before = Stage.At(-0.24f, high + 0.02f, 0.5f), chest = Him.ChestAt;
        Vector3 wrist = Vector3.Lerp(Vector3.Lerp(Stage.At(-0.45f, 1f, 0.75f), before, shows), chest + Stage.Way(0f, 0f, 0.12f), hit) + Stage.Way(-0.4f, -0.2f, 0.75f) * leaves;
        if (shows > 0f) Demon.Claw(1, wrist, Vector3.Slerp(Stage.Way(0.15f, 1f, -0.1f), Stage.Way(0.02f, 0.05f, -1f), Mathf.Max(hit, 0.3f * Go(2.7f, Strikes, t))), Quaternion.AngleAxis(80f * twist, Stage.Way(0f, 0f, 1f)) * Vector3.down);
        Demon.Look(leaves > 0f ? Stage.At(0f, 0.3f, 0f) : Him.Eye, 20f * shows * (1f - hit) - 10f * hit);

        Him.Stand(Stage.Origin, Stage.Turn, Quaternion.Euler(-9f * grips, 0f, 0f));
        Him.Keep();
        Quaternion hangs = Stage.Bent(-6f + 13f * hit + 5f * Rings(t - Strikes, 11f, 3f), 5f * Rings(t - 0.5f, 5f, 0.8f), 4f * Rings(t - Twists, 14f, 4f));
        Him.Hang(Him.HipsUnderNeck(neck, hangs), hangs, 0f, lift * (1f - dead) * (1f - 0.5f * shows), t);
        Him.Blend(Mathf.Clamp01(lift * 1.6f));
        for (int i = 0; i < 2; i++) Him.Hold(i, Demon.Sleeve(0, 0.12f, Stage.Way(i == 0 ? -1f : 1f, 0f, 0f)), grips * (1f - dead));
        Him.Nod(-14f * lift * (1f - dead) + 30f * dead, 3f * Shiver(t, 1f) * lift * (1f - dead), 18f * dead);
        Him.Keep();
        Him.Lie(Stage.At(Lies), Stage.Turn * LiesTo, true, 50f);
        Him.Blend(falls);
        Him.Show(0.55f * grips + 0.35f * hit, 1f, dead, t);
    }

    public override BlowShot Film(float t)
    {
        if (t < (IsFewer ? 1.2f : 2.7f)) return Own(0, Vector3.Lerp(Demon.Mouth + Vector3.up * 0.08f, Demon.Wrist(1) + Vector3.up * 0.15f, 0.35f * Go(Shows, Shows + 0.5f, t)));
        if (t < 4.45f) return From(1, Stage.At(1.95f, 1.45f, 0.45f - 0.08f * (t - 2.7f)), Vector3.Lerp(Him.ChestAt, Demon.HeadAt, 0.4f), 52f);
        return From(2, Stage.At(-1.2f, 0.3f, -1.5f), Vector3.Lerp(Him.ChestAt + Vector3.up * 0.15f, Stage.At(0f, 0.6f, 0.4f), Go(Leaves, Lands, t)), 54f, -4f);
    }
}
