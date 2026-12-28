using System;
using UnityEngine;

// None stops what somebody plays.
public enum Emote { None = -1, Finger, Thanks, Dead, Mime, Fishing, Toilet }

// Where a hand is, seen from his shoulder, from the middle of his chest, from his head or from his knee. X is outwards for both hands. In arms, for the head in heads, and for the knee in metres.
public struct EmoteHand
{
    public enum From { Shoulder, Chest, Head, Knee }

    public From Of;
    public Vector3 At, Fingers, Palm;
    // Which way the elbow points. Zero is as an arm hangs: out, down and a little back.
    public Vector3 Elbow;
    public bool IsShut;
}

// One moment of an act. The hips and the feet are in legs, from where he stood; the feet x outwards. Trunk and Head are pitch, turn and roll in degrees. Lies: from 0, on his feet, to 1, flat on the floor.
public class EmotePose
{
    public float At;
    public Vector3 Hips, Trunk, Head, LeftFoot, RightFoot;
    public float Lies, Knees, LeftToes, RightToes;
    // How far his toes point outwards, in degrees.
    public float Splay;
    public EmoteHand Left = EmotePoses.Hangs, Right = EmotePoses.Hangs;
    public float Open, Round, Brows, Blink, Thumb;

    public EmotePose But(float at, Action<EmotePose> change)
    {
        var made = (EmotePose)MemberwiseClone();
        made.At = at;
        change(made);
        return made;
    }
}

// How the little acts look, for bodies of every size. It only fills a Stance: Emotes puts it on the body.
public static class EmotePoses
{
    // What trembles or bobs, on top of the pose. In the same units.
    public struct Extra
    {
        public Vector3 Hips, Trunk, Head, Left, Right, LeftFoot, RightFoot;
    }

    // What is not in a Stance.
    public struct Look
    {
        public bool IsLeftShut, IsRightShut;
        public float Open, Round, Brows, Blink, Finger, Thumb;
    }

    // How long the finger takes to come up, and when it goes down again.
    const float Cranks = 0.4f, Cranked = 1.35f, FingerEnds = 3.3f;
    const float Sole = 0.085f, Room = 0.03f;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static readonly Vector3 Up = Vector3.up, Down = Vector3.down, Ahead = Vector3.forward, Behind = Vector3.back, In = Vector3.left, Out = Vector3.right;

    static EmoteHand Hand(EmoteHand.From of, Vector3 at, Vector3 fingers, Vector3 palm, bool isShut = false) => new EmoteHand { Of = of, At = at, Fingers = fingers, Palm = palm, IsShut = isShut };
    static EmoteHand With(EmoteHand hand, Vector3 elbow)
    {
        hand.Elbow = elbow;
        return hand;
    }
    static EmoteHand Arm(Vector3 at, Vector3 fingers, Vector3 palm, bool isShut = false) => Hand(EmoteHand.From.Shoulder, at, fingers, palm, isShut);

    public static readonly EmoteHand Hangs = Arm(V(0.14f, -1.05f, 0.08f), V(0f, -1f, 0.12f), In);
    static readonly EmoteHand OnKnee = Hand(EmoteHand.From.Knee, V(0f, 0.085f, -0.03f), V(-0.2f, -0.45f, 1f), V(0f, -1f, -0.4f));
    static readonly EmoteHand OnHip = Arm(V(0.22f, -0.72f, 0.1f), V(-1f, -0.35f, 0.35f), V(-0.35f, -0.1f, -1f));

    static readonly EmotePose Stands = new EmotePose();

    // ---- The acts ----

    static readonly EmotePose[] Dead = Row(
        Stands,
        // Something is wrong.
        Stands.But(0.2f, p => (p.Trunk, p.Head, p.Brows, p.Open) = (V(-4f, 0f, 0f), V(-6f, 0f, 0f), 1f, 0.3f)),
        Stands.But(0.42f, p => (p.Hips, p.Trunk, p.Head, p.Right, p.Left, p.Brows, p.Open) = (V(0f, -0.06f, -0.03f), V(20f, 6f, 0f), V(4f, 0f, 0f), Hand(EmoteHand.From.Chest, V(-0.12f, -0.22f, 0.02f), V(-1f, 0.15f, 0f), Behind), Arm(V(0.4f, -0.6f, 0.45f), V(0.2f, -0.2f, 1f), V(-0.2f, -1f, 0f)), 1f, 0.7f)),
        Stands.But(0.85f, p => (p.Hips, p.Trunk, p.Head, p.Right, p.Left, p.LeftFoot, p.Brows, p.Open) = (V(-0.2f, -0.12f, -0.02f), V(12f, 10f, 16f), V(0f, -10f, 12f), Dead1, Arm(V(0.75f, 0.1f, 0.6f), V(0.5f, 0.3f, 1f), V(0f, -1f, 0.3f)), V(0.22f, 0f, 0f), 1f, 0.5f)),
        Stands.But(1.25f, p => (p.Hips, p.Trunk, p.Head, p.Right, p.Left, p.LeftFoot, p.RightFoot, p.Brows, p.Open) = (V(0.22f, -0.14f, 0f), V(6f, -14f, -18f), V(-4f, 14f, -12f), Dead1, Arm(V(0.5f, 0.5f, 0.75f), V(0.2f, 0.8f, 0.7f), V(0f, -0.6f, 1f)), V(0.22f, 0f, 0f), V(0.22f, 0f, 0f), 1f, 0.8f)),
        // The back of his hand to his forehead, as in the opera, and there he stays for a moment.
        Stands.But(1.65f, p => (p.Hips, p.Trunk, p.Head, p.Right, p.Left, p.LeftFoot, p.RightFoot, p.Blink, p.Open) = (V(0f, -0.02f, 0.02f), V(-16f, 0f, 4f), V(-14f, 12f, 8f), Dead1, Hand(EmoteHand.From.Head, V(-0.05f, 0.62f, 0.98f), V(-1f, 0.25f, 0f), V(0f, 0.15f, 1f)), V(0.15f, 0f, 0f), V(0.15f, 0f, 0f), 1f, 0.5f)),
        Stands.But(2.15f, p => (p.Hips, p.Trunk, p.Head, p.Right, p.Left, p.LeftFoot, p.RightFoot, p.LeftToes, p.RightToes, p.Blink, p.Open) = (V(0f, 0.02f, 0.03f), V(-20f, 0f, 4f), V(-16f, 14f, 8f), Dead1, Hand(EmoteHand.From.Head, V(-0.05f, 0.62f, 0.98f), V(-1f, 0.25f, 0f), V(0f, 0.15f, 1f)), V(0.15f, 0f, 0f), V(0.15f, 0f, 0f), -10f, -10f, 1f, 0.8f)),
        // Straight down as a plank.
        Flat.But(2.5f, p => (p.LeftFoot, p.RightFoot, p.LeftToes, p.RightToes) = (V(0.15f, 0.42f, -0.1f), V(0.15f, 0.55f, -0.1f), -80f, -80f)),
        Flat.But(2.68f, p => p.Lies = 0.9f),
        Flat.But(2.82f, p => { }),
        Flat.But(4.05f, p => { }),
        // He would do it again.
        Flat.But(4.25f, p => (p.Right, p.Thumb) = (Arm(V(0.15f, -0.35f, 0.85f), V(0f, -1f, 0.25f), In, true), 0f)),
        Flat.But(4.4f, p => (p.Right, p.Thumb, p.Head) = (Arm(V(0.15f, -0.3f, 0.95f), V(0f, -1f, 0.25f), In, true), 1f, V(26f, 8f, 0f))),
        Flat.But(5.2f, p => (p.Right, p.Thumb, p.Head) = (Arm(V(0.15f, -0.3f, 0.95f), V(0f, -1f, 0.25f), In, true), 1f, V(26f, 8f, 0f))),
        Flat.But(5.38f, p => { }),
        Flat.But(5.8f, p => { }));

    static EmoteHand Dead1 => Hand(EmoteHand.From.Chest, V(-0.12f, -0.22f, 0.02f), V(-1f, 0.15f, 0f), Behind);

    static EmotePose Flat => new EmotePose
    {
        Hips = V(0f, 0f, -0.96f), Trunk = V(-89f, 0f, 0f), Head = V(4f, 22f, 0f), Lies = 1f, LeftFoot = V(0.12f, 0f, 0f), RightFoot = V(0.12f, 0f, 0f), LeftToes = -62f, RightToes = -62f, Blink = 1f, Open = 0.6f,
        Left = Arm(V(1.02f, 0.3f, -0.02f), V(1f, 0.3f, 0.05f), Ahead), Right = Arm(V(1.02f, 0.1f, -0.02f), V(1f, 0.1f, 0.05f), Ahead),
    };

    static EmoteHand Wall(float x, float y, float z = 0.8f) => Arm(V(x, y, z), V(0.05f, 1f, 0f), V(0f, 0f, 1f));
    static EmoteHand Beside(float x, float y) => Arm(V(x, y, 0.3f), V(0f, 1f, 0.1f), Out);
    static EmoteHand Roof(float y) => Arm(V(0.12f, y, 0.22f), V(-0.35f, 0f, -1f), Up);

    static readonly EmotePose[] Mime = Row(
        Stands,
        // His nose finds it first.
        Stands.But(0.22f, p => (p.Hips, p.Trunk, p.Head) = (V(0f, 0f, 0.1f), V(8f, 0f, 0f), V(4f, 0f, 0f))),
        Stands.But(0.34f, p => (p.Hips, p.Trunk, p.Head, p.Brows, p.Round) = (V(0f, -0.04f, -0.1f), V(-10f, 0f, 0f), V(-14f, 0f, 0f), 1f, 1f)),
        Stands.But(0.7f, p => (p.Left, p.Right, p.Head) = (Wall(0f, 0.15f), Wall(0f, 0.15f), V(4f, 0f, 0f))),
        Stands.But(0.95f, p => (p.Left, p.Right, p.Head, p.Trunk) = (Wall(0.3f, 0.45f), Wall(0f, 0.15f), V(0f, -14f, 0f), V(2f, -8f, 0f))),
        Stands.But(1.2f, p => (p.Left, p.Right, p.Head, p.Trunk) = (Wall(0.3f, 0.45f), Beside(0.85f, 0.15f), V(0f, 45f, 0f), V(0f, 16f, 0f))),
        Stands.But(1.45f, p => (p.Left, p.Right, p.Head, p.Trunk, p.Brows) = (Beside(0.85f, 0.15f), Beside(0.85f, 0.15f), V(0f, -45f, 0f), V(0f, -16f, 0f), 0.7f)),
        Stands.But(1.75f, p => (p.Left, p.Right, p.Head, p.Trunk, p.Brows, p.Open) = (Roof(0.92f), Roof(0.92f), V(-26f, 0f, 0f), V(-3f, 0f, 0f), 1f, 0.4f)),
        // It comes down, three times.
        Box(1.95f, 0f), Box(2.05f, -0.16f), Box(2.4f, -0.16f), Box(2.5f, -0.36f), Box(2.85f, -0.36f), Box(2.97f, -0.62f), Box(3.25f, -0.62f),
        Low.But(3.5f, p => (p.Left, p.Right, p.Open, p.Brows) = (Knocks, Knocks, 1f, 1f)),
        Low.But(4.55f, p => (p.Left, p.Right, p.Open, p.Brows) = (Knocks, Knocks, 1f, 1f)),
        // Wait.
        Low.But(4.75f, p => (p.Left, p.Right, p.Head) = (Wall(-0.1f, -0.1f, 0.6f), Wall(-0.1f, -0.1f, 0.6f), V(-20f, 0f, 0f))),
        Low.But(5.15f, p => (p.Left, p.Right, p.Head) = (Wall(-0.1f, -0.1f, 0.6f), Wall(-0.1f, -0.1f, 0.6f), V(-20f, 0f, 0f))),
        Low.But(5.4f, p => (p.Left, p.Right, p.Head) = (Wall(-0.1f, -0.1f, 0.6f), Handle(0f), V(-6f, 34f, 0f))),
        Low.But(5.62f, p => (p.Left, p.Right, p.Head) = (Wall(-0.1f, -0.1f, 0.6f), Handle(1f), V(-6f, 34f, 0f))),
        // There was a door in it.
        Stands.But(6.05f, p => (p.Right, p.Head, p.Trunk, p.Hips) = (Arm(V(0.95f, -0.1f, 0.35f), V(1f, 0f, 0.4f), V(-0.4f, 0f, 1f)), V(0f, 25f, 0f), V(-4f, 0f, 0f), V(0f, 0f, 0.08f))),
        Stands.But(6.4f, p => (p.Left, p.Right, p.Head, p.Trunk) = (OnHip, OnHip, V(-12f, 0f, 0f), V(-8f, 0f, 0f))),
        Stands.But(6.9f, p => (p.Left, p.Right, p.Head, p.Trunk) = (OnHip, OnHip, V(-12f, 0f, 0f), V(-8f, 0f, 0f))));

    static EmoteHand Knocks => Wall(0f, 0.12f, 0.62f);
    static EmoteHand Handle(float turned) => Arm(V(0.05f, -0.15f, 0.72f), Vector3.Lerp(V(-0.2f, 0.25f, 1f), V(-0.2f, -0.35f, 1f), turned), V(-0.25f, -1f, -0.2f), true);

    static EmotePose Box(float at, float low) => Stands.But(at, p =>
    {
        float much = low / -0.62f;
        (p.Hips, p.Trunk, p.Head, p.Knees, p.Brows, p.Open) = (V(0f, low, -0.3f * much), V(26f * much, 0f, 0f), V(-24f + 20f * much, 0f, 0f), 0.6f * much, 1f, 0.4f + 0.6f * much);
        p.Left = p.Right = Roof(Mathf.Lerp(0.92f, 0.62f, much));
    });
    static EmotePose Low => Box(0f, -0.62f).But(0f, p => (p.Head, p.Open) = (V(-22f, 0f, 0f), 0.1f));

    // Both fists on a rod that is not there. High is how far it is up.
    static void Rod(EmotePose p, float x, float y, float z)
    {
        p.Right = Arm(V(-0.32f + x, y, z), V(0f, 0.35f, 1f), V(-1f, -0.1f, 0.05f), true);
        p.Left = Arm(V(-0.2f - x, y - 0.12f, z - 0.16f), V(-0.5f, 0.2f, 1f), V(-0.6f, -0.8f, -0.1f), true);
    }

    static readonly EmotePose[] Fishing = Row(
        Stands,
        Stands.But(0.4f, p => { (p.Hips, p.Trunk, p.Head, p.LeftFoot) = (V(0.05f, -0.03f, -0.1f), V(-14f, 24f, 0f), V(8f, -22f, 0f), V(0f, 0f, 0.25f)); Rod(p, 0.25f, 0.5f, 0.2f); p.Left = With(p.Left, V(0.3f, -0.6f, 1f)); }),
        Stands.But(0.6f, p => { (p.Hips, p.Trunk, p.Head, p.LeftFoot) = (V(0.05f, -0.05f, -0.12f), V(-18f, 28f, 0f), V(10f, -26f, 0f), V(0f, 0f, 0.25f)); Rod(p, 0.25f, 0.55f, 0.15f); p.Left = With(p.Left, V(0.3f, -0.6f, 1f)); }),
        // Over his head, and not through it.
        Stands.But(0.7f, p => { (p.Hips, p.Trunk, p.Head, p.LeftFoot) = (V(0.03f, -0.06f, 0.02f), V(4f, 10f, 0f), V(-4f, -8f, 0f), V(0f, 0f, 0.25f)); Rod(p, 0.22f, 0.78f, 0.6f); }),
        Stands.But(0.84f, p => { (p.Hips, p.Trunk, p.Head, p.LeftFoot) = (V(0f, -0.08f, 0.14f), V(24f, -8f, 0f), V(-20f, 8f, 0f), V(0f, 0f, 0.25f)); Rod(p, 0f, 0.05f, 0.95f); }),
        // Nothing. He whistles.
        Waits(1.05f), Waits(1.55f),
        // It bites.
        Stands.But(1.65f, p => { (p.Hips, p.Trunk, p.Head, p.LeftFoot, p.Brows, p.Open) = (V(0f, -0.08f, 0.18f), V(26f, 0f, 0f), V(-26f, 0f, 0f), V(0f, 0f, 0.25f), 1f, 0.7f); Rod(p, 0f, 0.05f, 0.95f); }),
        Heaves(2f, 1f), Heaves(2.3f, 0.2f), Heaves(2.6f, 1f), Heaves(2.9f, 0.3f), Heaves(3.2f, 1.2f), Heaves(3.4f, 1.2f),
        // And the fish wins.
        Stands.But(3.52f, p => { (p.Hips, p.Trunk, p.Head, p.LeftFoot, p.RightFoot, p.RightToes, p.Brows, p.Open) = (V(0f, -0.06f, 0.42f), V(34f, 0f, 0f), V(-34f, 0f, 0f), V(0f, 0f, 0.45f), V(0f, 0f, 0f), 35f, 1f, 1f); Rod(p, 0f, 0.2f, 1.05f); }),
        Stands.But(3.72f, p => { (p.Hips, p.Trunk, p.Head, p.LeftFoot, p.RightFoot, p.LeftToes, p.Brows, p.Open) = (V(0f, -0.1f, 0.85f), V(42f, 0f, 0f), V(-40f, 0f, 0f), V(0f, 0f, 0.45f), V(0f, 0f, 0.95f), 35f, 1f, 1f); Rod(p, 0f, 0.3f, 1.05f); }),
        Belly(4.05f, 0f, 0.35f), Belly(4.18f, 0f, 0f), Belly(4.4f, 0f, 0f), Belly(4.55f, 0.22f, 0.12f), Belly(4.8f, 0.22f, 0f), Belly(4.95f, 0.4f, 0.1f),
        Belly(5.15f, 0.4f, 0f).But(5.15f, p => p.Head = V(-20f, 0f, 0f)),
        Belly(5.5f, 0.4f, 0f).But(5.5f, p => p.Head = V(-20f, 0f, 0f)),
        Belly(5.62f, 0.4f, 0f).But(5.62f, p => (p.Head, p.Blink, p.Open, p.Brows) = (V(6f, 0f, 0f), 1f, 0f, 0f)),
        Belly(6.1f, 0.4f, 0f).But(6.1f, p => (p.Head, p.Blink, p.Open, p.Brows) = (V(6f, 0f, 0f), 1f, 0f, 0f)));

    static EmotePose Waits(float at) => Stands.But(at, p => { (p.Hips, p.Trunk, p.Head, p.LeftFoot, p.Round) = (V(0f, -0.02f, 0f), V(-3f, 0f, 0f), V(-6f, 18f, 6f), V(0f, 0f, 0.25f), 1f); Rod(p, 0f, -0.3f, 0.72f); });
    static EmotePose Heaves(float at, float much) => Stands.But(at, p => { (p.Hips, p.Trunk, p.Head, p.LeftFoot, p.Brows, p.Blink, p.Open) = (V(0f, -0.1f - 0.08f * much, -0.06f - 0.22f * much), V(8f - 32f * much, 0f, 0f), V(-6f + 18f * much, 0f, 0f), V(0f, 0f, 0.3f), 0f, 0.6f * much, 0.35f); Rod(p, 0f, -0.1f, 0.68f); });
    // Far is how far he is dragged on, and kicks how high his feet come up.
    static EmotePose Belly(float at, float far, float kicks) => Stands.But(at, p =>
    {
        (p.Hips, p.Trunk, p.Head, p.Lies, p.Brows, p.Open) = (V(0f, 0f, 1.5f + far), V(87f, 0f, 0f), V(-46f, 0f, 0f), 1f, 1f, 1f);
        (p.LeftFoot, p.RightFoot, p.LeftToes, p.RightToes) = (V(0.05f, 0.05f + kicks, 0.52f + far), V(0.05f, 0.05f + kicks * 1.5f, 0.52f + far), 78f, 78f);
        p.Right = With(Arm(V(-0.2f, 1.02f, 0.02f), V(0f, 1f, 0.1f), V(-1f, 0f, 0.05f), true), V(1f, -0.2f, 0.25f));
        p.Left = With(Arm(V(-0.2f, 0.88f, 0.02f), V(0f, 1f, 0.1f), V(-1f, 0f, 0.05f), true), V(1f, -0.2f, 0.25f));
    });

    static readonly EmotePose[] Toilet = Row(
        Stands,
        // Is there nobody?
        Stands.But(0.2f, p => (p.Head, p.Trunk) = (V(6f, -58f, 0f), V(6f, -10f, 0f))),
        Stands.But(0.42f, p => (p.Head, p.Trunk) = (V(6f, -58f, 0f), V(6f, -10f, 0f))),
        Stands.But(0.6f, p => (p.Head, p.Trunk) = (V(6f, 58f, 0f), V(6f, 10f, 0f))),
        Stands.But(0.82f, p => (p.Head, p.Trunk) = (V(6f, 58f, 0f), V(6f, 10f, 0f))),
        Sits(1.15f, 0f), Sits(1.35f, 0f), Sits(1.5f, 1f), Sits(2.15f, 1f),
        // Nothing. Once more.
        Sits(2.3f, 0f).But(2.3f, p => (p.Head, p.Open) = (V(-22f, 0f, 14f), 0.3f)),
        Sits(2.6f, 0f).But(2.6f, p => (p.Head, p.Open) = (V(-22f, 0f, 14f), 0.3f)),
        Sits(2.72f, 1.25f), Sits(3.5f, 1.4f),
        Sits(3.6f, 0f).But(3.6f, p => (p.Hips, p.Head, p.Round, p.Brows, p.Blink) = (p.Hips + V(0f, 0.12f, 0f), V(-32f, 0f, 0f), 1f, 1f, 0f)),
        Sits(3.95f, 0f).But(3.95f, p => (p.Head, p.Round, p.Brows, p.Blink) = (V(-32f, 0f, 0f), 1f, 1f, 0f)),
        Eased(4.4f), Eased(4.75f),
        Eased(5f).But(5f, p => (p.Right, p.Head) = (Brow(-0.6f), V(-14f, -8f, 0f))),
        Eased(5.35f).But(5.35f, p => (p.Right, p.Head) = (Brow(0.75f), V(-14f, 10f, 0f))),
        Eased(5.5f).But(5.5f, p => (p.Right, p.Head) = (Arm(V(0.95f, -0.3f, 0.4f), V(0.8f, -0.8f, 0.3f), V(-0.4f, -0.6f, -0.3f)), V(-4f, 20f, 0f))),
        // He looks at it.
        Sits(5.8f, 0f).But(5.8f, p => (p.Hips, p.Trunk, p.Head) = (V(0f, -0.4f, -0.3f), V(54f, 0f, 0f), V(44f, 0f, 0f))),
        Sits(6.15f, 0f).But(6.15f, p => (p.Hips, p.Trunk, p.Head) = (V(0f, -0.4f, -0.3f), V(54f, 0f, 0f), V(44f, 0f, 0f))),
        Stands.But(6.32f, p => (p.Hips, p.Trunk, p.Head, p.Left, p.Right, p.Brows, p.Open) = (V(0f, 0.01f, 0.1f), V(-8f, 0f, 0f), V(0f, 0f, 0f), Shocked, Shocked, 1f, 1f)),
        Stands.But(6.75f, p => (p.Hips, p.Trunk, p.Head, p.Left, p.Right, p.Brows, p.Open) = (V(0f, 0.01f, 0.1f), V(-8f, 0f, 0f), V(0f, 0f, 0f), Shocked, Shocked, 1f, 1f)),
        // It was not him.
        Stands.But(7.05f, p => (p.Trunk, p.Head, p.Round) = (V(-5f, 0f, 0f), V(-16f, 34f, 8f), 1f)),
        Stands.But(7.6f, p => (p.Trunk, p.Head, p.Round) = (V(-5f, 0f, 0f), V(-16f, 34f, 8f), 1f)));

    static EmoteHand Shocked => Arm(V(0.45f, 0.55f, 0.35f), V(0.25f, 1f, 0f), Ahead);
    // The back of his hand along his forehead.
    static EmoteHand Brow(float x) => With(Hand(EmoteHand.From.Head, V(x, 0.5f, 0.95f), V(-1f, 0.2f, 0.1f), V(0.1f, 0.2f, 1f)), V(1f, -0.1f, 0.4f));
    static EmotePose Sits(float at, float strains) => Stands.But(at, p =>
    {
        (p.Hips, p.Trunk, p.Head, p.Knees) = (V(0f, -0.57f - 0.03f * strains, -0.36f), V(30f + 8f * strains, 0f, 0f), V(-20f + 26f * strains, 0f, 0f), 0.7f);
        (p.LeftFoot, p.RightFoot, p.Left, p.Right, p.Blink, p.Open) = (V(0.14f, 0f, 0f), V(0.14f, 0f, 0f), OnKnee, OnKnee, Mathf.Clamp01(strains), 0.1f);
    });
    static EmotePose Eased(float at) => Sits(at, 0f).But(at, p => (p.Trunk, p.Head, p.Open, p.Blink) = (V(12f, 0f, 0f), V(-34f, 0f, 0f), 0.5f, 0.8f));

    static EmotePose[] Row(params EmotePose[] keys) => keys;

    static EmotePose[] Of(Emote what) => what switch { Emote.Dead => Dead, Emote.Mime => Mime, Emote.Fishing => Fishing, _ => Toilet };

    // ---- What Emotes asks ----

    // In seconds. The thank you goes on until he walks away.
    public static float Lasts(Emote what) => what == Emote.Thanks ? float.PositiveInfinity : what == Emote.Finger ? FingerEnds + 0.1f : Of(what)[Of(what).Length - 1].At;

    // How many legs of free floor it takes, and on which side: 1 is before him, -1 behind him.
    public static (float legs, int side) Needs(Emote what) => what == Emote.Dead ? (1.95f, -1) : what == Emote.Fishing ? (2.9f, 1) : (0.4f, 1);

    // Everything but the arms goes on as it was: he can walk with it.
    public static bool IsArms(Emote what) => what == Emote.Finger;

    static float Rise(float t, float from, float lasts) => Mathf.SmoothStep(0f, 1f, (t - from) / lasts);

    // How many times he went down and up again. A whole one is up; at LowAt he is all the way down, and there he begins.
    public static float Bounces(float t) => LowAt + Mathf.Max(0f, t - 0.4f) * 2f;
    public const float LowAt = 0.35f;

    // From 0, up, to 1, down. It snaps down, and waits a moment at both ends.
    static float Deep(float bounces)
    {
        float p = Mathf.Repeat(bounces, 1f);
        return p < LowAt ? Rise(p, 0f, LowAt) : 1f - Rise(p, 0.47f, 0.38f);
    }

    static readonly Stance first = new Stance(), second = new Stance();
    static readonly EmotePose squat = new EmotePose();

    // Where he stood is before he began.
    public static Look Show(Stance now, Walker body, Emote what, float t, Vector3 place, Quaternion heading, Stance stood)
    {
        EmotePose a, b;
        float part = 0f;
        if (what == Emote.Thanks)
        {
            float down = Deep(Bounces(t)), leans = Mathf.Lerp(8f, 14f, down);
            // His head stays level, and he looks straight ahead: he means it.
            (squat.Hips, squat.Trunk, squat.Head, squat.Knees, squat.Splay) = (V(0f, Mathf.Lerp(-0.46f, -0.76f, down), Mathf.Lerp(-0.1f, -0.16f, down)), V(leans, 0f, 0f), V(-leans, 0f, 0f), 2.5f, 55f);
            // Elbows before the thighs, or the arms go through them.
            squat.LeftFoot = squat.RightFoot = V(0.36f, 0f, 0f);
            squat.Left = squat.Right = With(Arm(V(-0.15f, Mathf.Lerp(-1f, -0.8f, down), 0.4f), V(-0.1f, -1f, 0.15f), In), V(0.1f, -0.3f, 0.6f));
            a = b = squat;
        }
        else
        {
            EmotePose[] keys = Of(what);
            int next = 1;
            while (next < keys.Length - 1 && t > keys[next].At) next++;
            (a, b) = (keys[next - 1], keys[next]);
            part = Rise(t, a.At, b.At - a.At);
        }
        Extra extra = ExtraOf(what, t);
        Fill(first, body, a, place, heading, stood, extra);
        Fill(second, body, b, place, heading, stood, extra);
        now.Mix(first, second, part);
        var look = new Look { IsLeftShut = (part < 0.5f ? a : b).Left.IsShut, IsRightShut = (part < 0.5f ? a : b).Right.IsShut };
        for (int i = 0; i < 2; i++) KeepOut(now, body, i, i == 0 ? look.IsLeftShut : look.IsRightShut);
        (look.Open, look.Round, look.Brows, look.Blink, look.Thumb) = (Mathf.Lerp(a.Open, b.Open, part), Mathf.Lerp(a.Round, b.Round, part), Mathf.Lerp(a.Brows, b.Brows, part), Mathf.Lerp(a.Blink, b.Blink, part), Mathf.Lerp(a.Thumb, b.Thumb, part));
        return look;
    }

    static Extra ExtraOf(Emote what, float t)
    {
        var extra = new Extra();
        float Within(float from, float to, float soft) => Mathf.Clamp01((t - from) / soft) * Mathf.Clamp01((to - t) / soft);
        switch (what)
        {
            case Emote.Dead:
                // One leg does not know it yet.
                float twitch = Within(3.05f, 3.85f, 0.05f) * Mathf.Max(0f, Mathf.Sin((t - 3.05f) * 24f));
                extra.RightFoot = V(0f, 0.2f, -0.03f) * twitch;
                break;
            case Emote.Mime:
                float panic = Within(3.4f, 4.6f, 0.15f);
                extra.Left = V(0f, 0.05f, -0.16f) * (panic * (0.5f + 0.5f * Mathf.Sin(t * 42f)));
                extra.Right = V(0f, 0.05f, -0.16f) * (panic * (0.5f - 0.5f * Mathf.Sin(t * 42f)));
                extra.Head = V(0f, 38f, 0f) * (panic * Mathf.Sin(t * 15f));
                extra.Trunk = V(0f, 9f, 0f) * (panic * Mathf.Sin(t * 15f + 0.6f));
                break;
            case Emote.Fishing:
                // The left hand turns the reel, and the line pulls.
                float reels = Within(1.75f, 3.45f, 0.1f), turn = t * 20f;
                extra.Left = V(0f, Mathf.Sin(turn), Mathf.Cos(turn)) * (0.13f * reels);
                extra.Trunk = V(2f, 0f, 1.5f) * (reels * Mathf.Sin(t * 47f));
                break;
            case Emote.Toilet:
                float strains = Within(1.45f, 2.2f, 0.4f) + 1.7f * Within(2.68f, 3.55f, 0.5f);
                extra.Hips = V(0.006f * Mathf.Sin(t * 83f), 0.007f * Mathf.Sin(t * 97f), 0f) * strains;
                extra.Trunk = V(1.2f * Mathf.Sin(t * 91f), 0f, 1.6f * Mathf.Sin(t * 79f)) * strains;
                extra.Head = V(1.5f * Mathf.Sin(t * 101f), 3.5f * Mathf.Sin(t * 88f), 0f) * strains;
                break;
        }
        return extra;
    }

    // Both fists before his eyes: the right one turns a crank that is not there, and the finger comes up with it. Eye is where he looks from and to.
    public static Look Finger(Stance now, Walker body, float t, Vector3 eye, Quaternion looks)
    {
        float arm = body.ArmLength, up = Mathf.Floor(Mathf.Clamp01((t - Cranks) / (Cranked - Cranks)) * 5f) / 5f, shown = Rise(t, Cranked + 0.05f, 0.18f), gone = Rise(t, FingerEnds - 0.12f, 0.1f);
        float turn = Mathf.Min(t, Cranked) * 2.5f * 2f * Mathf.PI / (Cranked - Cranks), shakes = shown * (1f - gone) * Mathf.Sin(t * 34f) * 0.012f;
        Vector3 fist = eye + looks * (V(-0.3f, -0.18f + 0.05f * shown, 0.72f + 0.14f * shown) * arm + V(0f, shakes, 0f)), hand = fist + looks * (V(0.34f, 0.08f * Mathf.Sin(turn), -0.02f + 0.08f * Mathf.Cos(turn)) * arm);
        now.Hands[0] = ChoreHands.Flat(0, looks * V(0.03f, 1f, -0.05f), looks * V(0f, 0f, -1f));
        now.Elbows[0] = looks * V(0.1f, -1f, 0f);
        now.Hold(body, 0, fist, true);
        // Look at this.
        Quaternion cranks = ChoreHands.Flat(1, looks * V(-0.6f, 0.2f, 0.8f), looks * V(-0.6f, -0.6f, -0.3f)), offers = ChoreHands.Flat(1, looks * V(-0.75f, 0.5f, 0.45f), looks * V(-0.35f, 0.75f, -0.45f));
        now.Hands[1] = Quaternion.Slerp(cranks, offers, shown);
        now.Elbows[1] = looks * V(0.5f, -1f, 0f);
        now.Hold(body, 1, Vector3.Lerp(hand, fist + looks * (V(0.5f, -0.2f, -0.05f) * arm), shown), shown < 0.5f);
        return new Look { IsLeftShut = true, IsRightShut = shown < 0.5f, Brows = shown, Finger = up * (1f - gone) };
    }

    // ---- From a pose to a body ----

    public static float LegOf(Walker body) => body.Legs[0].Lower.localPosition.magnitude + body.Legs[0].End.localPosition.magnitude;

    static void Fill(Stance s, Walker body, EmotePose pose, Vector3 place, Quaternion heading, Stance stood, Extra extra)
    {
        float leg = LegOf(body);
        Vector3 hips = pose.Hips + extra.Hips;
        float stands = leg * (0.985f + hips.y) + Sole + 0.01f, lies = (pose.Trunk.x > 0f ? Girth.Belly(body) : Girth.Back(body)) + 0.01f;
        s.Hips = place + heading * V(hips.x * leg, 0f, hips.z * leg) + Up * Mathf.LerpUnclamped(stands, lies, pose.Lies);
        s.Turn = heading * Quaternion.Euler(pose.Trunk + extra.Trunk);
        s.Head = s.Turn * Quaternion.Euler(pose.Head + extra.Head);
        float sinks = 0f;
        for (int i = 0; i < 2; i++)
        {
            float side = Stance.Side(i);
            Vector3 foot = i == 0 ? pose.LeftFoot + extra.LeftFoot : pose.RightFoot + extra.RightFoot;
            s.Ankles[i] = stood.Ankles[i] + heading * V(side * foot.x * leg, foot.y * leg, foot.z * leg);
            s.Feet[i] = Quaternion.AngleAxis(side * pose.Splay, Up) * stood.Feet[i] * Quaternion.Euler(i == 0 ? pose.LeftToes : pose.RightToes, 0f, 0f);
            s.Knees[i] = heading * V(side * (0.15f + pose.Knees), 0f, 1f - pose.Lies) + Up * (pose.Lies * (pose.Trunk.x > 0f ? -1f : 1f));
            // Legs do not grow.
            Vector3 hip = s.Hip(body, i), flat = Vector3.ProjectOnPlane(s.Ankles[i] - hip, Up);
            float far = leg - 0.006f;
            if (pose.Lies == 0f) sinks = Mathf.Max(sinks, hip.y - s.Ankles[i].y - Mathf.Sqrt(Mathf.Max(0f, far * far - flat.sqrMagnitude)));
        }
        s.Hips -= Up * sinks;
        for (int i = 0; i < 2; i++) Reach(s, body, i, i == 0 ? pose.Left : pose.Right, i == 0 ? extra.Left : extra.Right, leg);
    }

    static void Reach(Stance s, Walker body, int i, EmoteHand hand, Vector3 more, float leg)
    {
        float side = Stance.Side(i), arm = body.ArmLength, high = body.Arms[i].Upper.localPosition.y;
        Vector3 at = hand.At + more;
        Quaternion basis = hand.Of == EmoteHand.From.Head ? s.Head : s.Turn;
        Vector3 Own(Vector3 way) => basis * V(side * way.x, way.y, way.z);
        Vector3 goal = hand.Of switch
        {
            EmoteHand.From.Shoulder => s.Shoulder(body, i) + Own(at * arm),
            EmoteHand.From.Chest => s.Hips + Own(V(at.x * arm, high + at.y * arm, Girth.Front(body, high + at.y * arm, 0f) + at.z * arm)),
            EmoteHand.From.Head => HeadOf(s, body) + Own(at * Girth.Head(body).thick),
            _ => Knee(s, body, i, leg) + Own(at),
        };
        s.Hands[i] = ChoreHands.Flat(i, Own(hand.Fingers), Own(hand.Palm));
        Vector3 elbow = hand.Elbow == Vector3.zero ? V(0.8f, -0.7f, -0.35f) : hand.Elbow;
        s.Elbows[i] = s.Turn * V(side * elbow.x, elbow.y, elbow.z);
        s.Hold(body, i, goal, hand.IsShut);
    }

    static Vector3 HeadOf(Stance s, Walker body) => s.Hips + s.Turn * body.Head.localPosition + s.Head * Up * Girth.Head(body).high;

    static Vector3 Knee(Stance s, Walker body, int i, float leg)
    {
        float a = body.Legs[i].Lower.localPosition.magnitude, b = leg - a;
        Vector3 hip = s.Hip(body, i), way = s.Ankles[i] - hip;
        float far = Mathf.Clamp(way.magnitude, 0.01f, leg - 0.002f), along = (a * a + far * far - b * b) / (2f * far);
        return hip + way.normalized * along + Vector3.ProjectOnPlane(s.Knees[i], way).normalized * Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
    }

    // Before the belly and around the head, never through them.
    static void KeepOut(Stance s, Walker body, int i, bool isShut)
    {
        Vector3 at = s.Held(body, i, isShut), own = Quaternion.Inverse(s.Turn) * (at - s.Hips);
        float aside = Mathf.Abs(own.x);
        if (own.y > -0.1f && own.y < body.Arms[i].Upper.localPosition.y + 0.02f && own.z > -0.02f && aside < Girth.Side(body, own.y)) own.z = Mathf.Max(own.z, Girth.Front(body, own.y, aside) + Room);
        Vector3 moved = s.Hips + s.Turn * own, middle = HeadOf(s, body), away = moved - middle;
        float least = Girth.Head(body).thick * 0.92f;
        if (away.magnitude < least && away.sqrMagnitude > 0.0001f) moved = middle + away.normalized * least;
        if ((moved - at).sqrMagnitude > 0.000001f) s.Hold(body, i, moved, isShut);
    }
}
