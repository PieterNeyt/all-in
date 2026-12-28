using UnityEngine;

// One o'clock, and you still hang there. He comes up before you, puts his head upside down to have a good look, and that is the last thing.
public class BlowHook : BlowAct
{
    const float Rises = 0.7f, Tilts = 1.25f, Strikes = 1.95f, Dies = 2.6f, Leaves = 3.1f, Snaps = 4f, Lands = 4.5f;

    // What he hangs on.
    public Hook Hangs;

    public override float Length => 5.6f;
    public override float Hits => Strikes;
    public override float Falls => Lands;
    public override Vector3 Stands => new Vector3(-0.28f, 0f, 1.08f + Aside);
    public override (float left, float right, float back, float ahead) Floor => (-0.65f, 0.55f, -0.8f, 1.1f + Aside);
    public override Vector3 Lies => Vector3.zero;
    public override Vector3 LiesTo => new Vector3(-0.38f, 0f, -0.92f);
    public override Vector3[] Films => new[] { new Vector3(1.8f, 0f, 0.6f) };
    public override (float at, string name, float loud)[] Sounds => new[]
    {
        (0f, "Portal opens", 0.8f), (0.5f, "Demon breath", 1f), (1f, "Turn neck", 0.8f), (1.4f, "Heartbeat", 0.9f), (1.75f, "Heartbeat", 0.9f), (Strikes, "Blow through", 1f), (Strikes, "Chain hoists", 0.6f),
        (2.7f, "Heartbeat", 0.5f), (Leaves, "Blow leaves", 0.9f), (3.4f, "Hook sways", 0.8f), (Snaps, "Rope snaps", 0.9f), (Lands, "Blow falls", 0.9f),
    };

    public override float Dead(float t) => Go(Dies, Dies + 0.7f, t);
    public override Vector3 Sprays => Stage.Way(0f, 0.2f, -1.7f);

    public override void Pose(float t)
    {
        float wind = Go(Tilts, 1.8f, t), hit = Drop(Strikes - 0.07f, Strikes + 0.02f, t), leaves = Go(Leaves, Leaves + 0.2f, t), dead = Dead(t);
        // Pushed away around his ankle, held there, and then he swings out.
        float swings = 13f * hit * (1f - leaves) + 5f * Rings(t - Leaves, 3.4f, 0.5f) + 5f * Rings(t - Strikes, 13f, 3.5f);
        Him.HangOn(Hangs, Quaternion.AngleAxis(swings, Stage.Way(1f, 0f, 0f)), t);
        if (t >= Snaps)
        {
            Him.Keep();
            Him.Lie(Stage.At(Lies), Stage.Turn * LiesTo, true, 52f);
            Him.Blend(Drop(Snaps, Lands, t));
        }
        Him.Show(0.4f + 0.5f * hit, 1f, dead, t);

        Vector3 chest = Him.ChestAt, floor = Comes(t, Rises);
        Demon.Shape(Mathf.Clamp01(0.25f + 0.6f * hit * (1f - leaves)));
        Demon.Stand(floor, Straight, SinksTo(Mathf.Max(Stage.In(chest).y, 1.1f) + 0.2f), Quaternion.Euler(22f + 8f * hit, -16f * wind * (1f - hit) + 10f * hit, 0f));
        Vector3 back = Stage.At(0.45f, 1.3f, 1.2f), through = chest + Stage.Way(0f, 0f, -0.12f);
        if (wind > 0f) Demon.Claw(0, Vector3.Lerp(Vector3.Lerp(back, through, hit), Stage.At(0.4f, 1f, 0.85f), leaves), Stage.Way(0f, 0.02f, -1f), Vector3.down);
        Demon.Look(Him.Eye, 118f * Go(0.8f, Tilts, t) * (1f - Go(3.3f, 3.9f, t)));
    }

    public override BlowShot Film(float t)
    {
        if (t < 2.25f) return Own(0, Demon.Mouth, 180f);
        return From(1, Stage.At(1.8f, 1.05f, 0.6f - 0.06f * (t - 2.25f)), Vector3.Lerp(Him.ChestAt, Demon.HeadAt, 0.35f * (1f - Go(Snaps, Lands, t))), 58f);
    }
}
