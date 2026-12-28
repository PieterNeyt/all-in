using UnityEngine;

// How he is built with so many parts back, and how he holds himself. The models of GeraldStages are made to the same sizes. Metres and degrees.
public struct GeraldShape
{
    public const int Stages = 5;

    // Where his hips are above the floor and behind the bars.
    public float High, Deep;
    // Of the body that the models were first made for: his length above the hips, and half his shoulders.
    public float Tall, Wide;
    public float Head, Hand, Upper, Lower;
    // On top of whatever he does, and how much of a round back is left of it.
    public float Lean, Roll, Slump, Round, Shoulders, Lids, Tilt;
    // Degrees of trembling, how much he sways, how fast he goes about it, and how far his one eye wanders.
    public float Trembles, Sways, Haste, Strays;
    // How much of the time he looks at you and at nothing else.
    public float Stares;

    static readonly GeraldShape[] All =
    {
        // A wreck, hung over his plank.
        new GeraldShape { High = 0.865f, Deep = -0.46f, Tall = 0.9f, Wide = 0.13f, Head = 0.97f, Hand = 0.92f, Upper = 0.29f, Lower = 0.27f, Lean = 6f, Roll = 5f, Slump = 0.42f, Round = 1f, Shoulders = 0.4f, Lids = 0.2f, Tilt = 9f, Trembles = 1f, Sways = 1.3f, Haste = 0.8f, Strays = 8f },
        // Tied together again.
        new GeraldShape { High = 0.95f, Deep = -0.47f, Tall = 1f, Wide = 0.17f, Head = 1f, Hand = 1f, Upper = 0.3f, Lower = 0.27f, Lean = 0f, Roll = 0f, Slump = 0f, Round = 0.9f, Shoulders = 0f, Lids = 0f, Tilt = 0f, Trembles = 0.18f, Sways = 1f, Haste = 1f, Strays = 6f },
        // On his feet, and there was more of him than anybody thought.
        new GeraldShape { High = 1.03f, Deep = -0.48f, Tall = 1.24f, Wide = 0.215f, Head = 1.03f, Hand = 1.14f, Upper = 0.35f, Lower = 0.32f, Lean = -4f, Roll = 0f, Slump = -0.08f, Round = 0.4f, Shoulders = -0.1f, Lids = -0.03f, Tilt = 0f, Trembles = 0f, Sways = 0.5f, Haste = 1f, Strays = 5f, Stares = 0.25f },
        // Everybody's friend, and always too close.
        new GeraldShape { High = 1.02f, Deep = -0.445f, Tall = 1.27f, Wide = 0.255f, Head = 1.13f, Hand = 1.24f, Upper = 0.36f, Lower = 0.33f, Lean = 1f, Roll = -3f, Slump = 0.06f, Round = 0.5f, Shoulders = 0.1f, Lids = -0.12f, Tilt = -9f, Trembles = 0f, Sways = 0.9f, Haste = 1.12f, Strays = 4f, Stares = 0.7f },
        // Hardly anything moves any more.
        new GeraldShape { High = 1.13f, Deep = -0.5f, Tall = 1.4f, Wide = 0.3f, Head = 1.08f, Hand = 1.2f, Upper = 0.41f, Lower = 0.38f, Lean = -7f, Roll = 0f, Slump = -0.1f, Round = 0.12f, Shoulders = -0.25f, Lids = 0.2f, Tilt = 0f, Trembles = 0f, Sways = 0.12f, Haste = 0.62f, Strays = 0f, Stares = 1f },
    };

    public static GeraldShape Of(int parts)
    {
        int count = GeraldGrowth.Count(parts);
        GeraldShape s = All[count];
        if (count == 0) return s;
        // Up on two feet. Without it he hangs on a crutch from the moment that he is too heavy for his board.
        if (GeraldGrowth.Has(parts, Good.Leg)) (s.High, s.Sways, s.Roll) = (s.High + (count == 1 ? 0.13f : 0.05f), s.Sways * 0.6f, s.Roll * 0.5f);
        else if (count > 1) (s.Roll, s.Sways) = (s.Roll + 6f, s.Sways + 0.35f);
        // His thoughts were what held the one eye straight.
        if (GeraldGrowth.Has(parts, Good.Brain)) (s.Strays, s.Lids, s.Trembles) = (0f, s.Lids - 0.05f, s.Trembles * 0.4f);
        // Never at ease: half of what he sits on is missing.
        if (!GeraldGrowth.Has(parts, Good.Behind)) s.Sways += 0.3f;
        return s;
    }

    public static GeraldShape Between(in GeraldShape a, in GeraldShape b, float t)
    {
        float Mix(float from, float to) => Mathf.LerpUnclamped(from, to, t);
        return new GeraldShape
        {
            High = Mix(a.High, b.High), Deep = Mix(a.Deep, b.Deep), Tall = Mix(a.Tall, b.Tall), Wide = Mix(a.Wide, b.Wide), Head = Mix(a.Head, b.Head), Hand = Mix(a.Hand, b.Hand), Upper = Mix(a.Upper, b.Upper), Lower = Mix(a.Lower, b.Lower),
            Lean = Mix(a.Lean, b.Lean), Roll = Mix(a.Roll, b.Roll), Slump = Mix(a.Slump, b.Slump), Round = Mix(a.Round, b.Round), Shoulders = Mix(a.Shoulders, b.Shoulders), Lids = Mix(a.Lids, b.Lids), Tilt = Mix(a.Tilt, b.Tilt),
            Trembles = Mix(a.Trembles, b.Trembles), Sways = Mix(a.Sways, b.Sways), Haste = Mix(a.Haste, b.Haste), Strays = Mix(a.Strays, b.Strays), Stares = Mix(a.Stares, b.Stares),
        };
    }

    public static GeraldShape OfStage(int stage) => All[stage];
    public Vector3 Hips => new Vector3(0.02f, High, Deep);
    public Vector3 Neck => new Vector3(0f, 0.55f * Tall, 0.03f);
    public Vector3 Shoulder(float side) => new Vector3(side * Wide, 0.44f * Tall, 0f);
}
