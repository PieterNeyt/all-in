using UnityEngine;

// The plans of the tiny rooms behind the small doors. Each has a single idea about the host, or about who slept here before.
public static partial class TinyRooms
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);
    static Bounds Box(float x0, float x1, float y0, float y1, float z0, float z1) => TinyRoom.Box(x0, x1, y0, y1, z0, z1);
    static TinyRoom.Prop Prop(string model, int lod, Vector3 at, float turn = 0f, float size = 1f, string part = null) => new TinyRoom.Prop { Model = model, Lod = lod, At = at, Turn = turn, Size = size, Part = part };
    static TinyRoom.Line Line(string words, Vector3 at, float turn, Written.Hand by, float size, float wide) => new TinyRoom.Line { Words = words, At = at, Turn = turn, By = by, Size = size, Wide = wide };

    // Where the middle of the bedroom lies in the small one, and how small that is.
    const float Third = 0.36f, ThirdX = 0.85f, ThirdZ = 2.3f;
    static Vector3 InThird(float x, float z) => V(ThirdX + x * Third, 0f, ThirdZ + z * Third);

    const int Steps = 11;
    const float StepWide = 0.26f, StepHigh = 0.18f;
    public const float StepsFrom = 0.85f, StairTop = Steps * StepHigh, StairEnd = StepsFrom + Steps * StepWide;

    // From the chair behind the wall between the pillows, in the plan of its room. It goes through the head of the bed as well.
    public static readonly Vector2 Peep = new Vector2(1.98f, 1.42f);
    public const float PeepHalf = 0.055f;

    public static readonly TinyRoom[] All =
    {
        // He sleeps under the stairs, like a broom.
        new TinyRoom
        {
            Name = "Host's room", Room = "Hall", At = V(2.02f, 0f, 22f), Floor = Floor.Wood, Yaw = 180f, Half = 0.45f, High = 2.04f, Wall = 0.15f, Leaf = 0.08f, X0 = -0.47f, X1 = 2.3f, Z1 = 2.75f, Top = 2.35f, Lamp = V(1.95f, 1.15f, 1.6f), Power = 1.3f,
            Props = new[] { Prop("Nightstand", 1, V(2.02f, 0f, 1.62f), -90f, 0.9f), Prop("Castle pillow", 2, V(1.98f, 0.55f, 2.4f), 90f) },
            Lines = new[] { Line("22:00 They sleep. 23:00 Listen at the doors. 03:00 Stand beside the bed. 06:00 Smile.", V(0.5f, 1.62f, 2.725f), 0f, Written.Hand.Host, 0.0042f, 0.4f), Line("Five stars! We never left.", V(1.35f, 1.5f, 2.715f), 0f, Written.Hand.Round, 0.0045f, 0.3f) },
            Solids = new[] { Box(0.35f, 2.3f, 0f, 0.5f, 2.05f, 2.75f), Box(1.78f, 2.3f, 0f, 0.55f, 1.36f, 1.88f) },
        },
        // Somebody sat behind the wall and wrote down how you slept.
        new TinyRoom
        {
            Name = "Watching room", Room = "Bedroom", At = V(-2.66f, 0f, 4.47f), Floor = Floor.Wood, Yaw = 0f, Half = 0.44f, High = 2.02f, Wall = 0.6f, Leaf = 0.06f, X0 = -0.46f, X1 = 2.75f, Z1 = 2.35f, Top = 2.25f, Lamp = V(1f, 1.9f, 1.9f), Power = 0.9f,
            Props = new[] { Prop("Library chair", 1, V(1.98f, 0f, 1.35f), 180f) },
            Lines = new[] { Line("01:10 They sleep. 02:40 The big one talks. 04:00 Still two. 05:30 One looked at me. 18:00 Awake. Both. Good.", V(1.25f, 1.55f, 2.325f), 0f, Written.Hand.Host, 0.0045f, 0.52f) },
            Solids = new[] { Box(1.72f, 2.24f, 0f, 0.5f, 1.1f, 1.7f), Box(2.4f, 2.75f, 0f, 0.7f, 0.75f, 1.3f) },
        },
        // Every guest hung up a coat. Nobody took one home.
        new TinyRoom
        {
            Name = "Cloakroom", Room = "Entrance corridor", At = V(2.5f, 0f, 0f), Yaw = 90f, Half = 0.5f, High = 2.1f, Wall = 0.5f, Leaf = 0.2f, X0 = -0.52f, X1 = 2.3f, Z1 = 2.5f, Top = 2.45f, Lamp = V(1.4f, 2.15f, 1.2f), Power = 1.5f,
            Props = new[]
            {
                Prop("Cellar coat brown", 2, V(-0.12f, 1.75f, 2.36f), 180f), Prop("Cellar coat green", 2, V(0.36f, 1.75f, 2.36f), 180f), Prop("Cellar coat yellow", 2, V(0.84f, 1.75f, 2.36f), 180f, 0.62f),
                Prop("Cellar coat green", 2, V(2.18f, 1.75f, 0.85f), -90f), Prop("Cellar coat brown", 2, V(2.18f, 1.75f, 1.35f), -90f, 1.12f), Prop("Cellar shoes", 2, V(-0.12f, 0f, 2.28f), 180f), Prop("Cellar shoes", 2, V(0.84f, 0f, 2.3f), 180f, 0.6f),
            },
            Lines = new[]
            {
                Line("1962", V(-0.12f, 1.985f, 2.462f), 0f, Written.Hand.Neat, 0.0038f, 0.2f), Line("1978", V(0.36f, 1.985f, 2.462f), 0f, Written.Hand.Neat, 0.0038f, 0.2f), Line("1978, small", V(0.84f, 1.985f, 2.462f), 0f, Written.Hand.Neat, 0.003f, 0.2f),
                Line("Tonight, thin", V(1.32f, 1.985f, 2.462f), 0f, Written.Hand.Host, 0.003f, 0.2f), Line("Tonight, wide", V(1.8f, 1.985f, 2.462f), 0f, Written.Hand.Host, 0.003f, 0.2f),
            },
        },
        // The stairs of the servants go up to a wall. Somebody still brings the food there.
        new TinyRoom
        {
            Name = "Dead stairs", Room = "Arched corridor", At = V(2f, 0f, -2.625f), Yaw = 90f, Half = 0.44f, High = 2.02f, Wall = 0.5f, Leaf = 0.2f, X0 = -0.46f, X1 = StairEnd + 1.2f, Z1 = 1.75f, Top = StairTop + 2.15f, Lamp = V(StairEnd + 0.5f, StairTop + 1.75f, 0.75f), Power = 1.8f, Reach = 5.5f,
            Lines = new[] { Line("Breakfast this way", V(0.3f, 1.62f, 1.722f), 0f, Written.Hand.Neat, 0.0058f, 0.5f), Line("They knock back.", V(StairEnd + 1.17f, StairTop + 1.05f, 1.1f), 90f, Written.Hand.Faded, 0.0055f, 0.5f) },
            Solids = new[] { Box(StairEnd, StairEnd + 1.2f, 0f, StairTop, 0.5f, 1.75f) },
        },
        // Your room again. This is how it looks from where he is.
        new TinyRoom
        {
            Name = "Smaller bedroom", Room = "Shrinking corridor", At = V(2f, 0f, 7.3f), Floor = Floor.Wood, Yaw = 90f, Half = 0.45f, High = 2.02f, Wall = 0.5f, Leaf = 0.44f, X0 = ThirdX - 6f * Third, X1 = ThirdX + 6f * Third, Z1 = ThirdZ + 5f * Third, Top = 6f * Third, Opens = 150f,
            Lamp = V(ThirdX + 0.9f, 1.75f, ThirdZ), Power = 1.7f, Reach = 5f,
            Props = new[]
            {
                Prop("Bedroom bed", 3, InThird(0f, 4.6f), 180f, Third), Prop("Bedroom wardrobe", 3, InThird(4.15f, -4.7f), 0f, Third), Prop("Bedroom desk", 3, InThird(3.1f, 4.7f), 180f, Third), Prop("Bedroom chair", 3, InThird(3.05f, 3.36f), 14f, Third),
                Prop("Bedroom table", 3, InThird(-2f, 4.1f), 0f, Third), Prop("Bedroom night chair", 3, InThird(-3.55f, 3f), 78f, Third), Prop("Bedroom stool", 3, InThird(1.9f, 4.12f), 200f, Third), Prop("Bedroom rug", 3, InThird(2.85f, 1.5f), -7f, Third),
            },
            Solids = new[] { Box(ThirdX - 0.53f, ThirdX + 0.53f, 0f, 0.5f, ThirdZ + 0.55f, ThirdZ + 1.8f) },
        },
        // Two of them, face to face, and a rule.
        new TinyRoom
        {
            Name = "Room for two", Room = "BathHouse", At = V(5.4f, 0f, 5.49f), Floor = Floor.Tiles, Yaw = 0f, Half = 0.42f, High = 2.02f, Wall = 0.52f, Leaf = 0.46f, X0 = -1.1f, X1 = 1.4f, Z1 = 2.55f, Top = 2.25f, Opens = 105f, Lamp = V(0.15f, 2f, 1.6f), Light = new Color(0.72f, 0.86f, 0.74f), Power = 1.5f,
            Props = new[] { Prop("Toilet", 1, V(-0.74f, 0f, 1.75f), 90f, 1f, "Bowl"), Prop("Toilet", 1, V(-0.74f, 0f, 1.75f), 90f, 1f, "Seat"), Prop("Toilet", 1, V(-0.74f, 0f, 1.75f), 90f, 1f, "Lid"), Prop("Toilet", 1, V(1.04f, 0f, 1.75f), -90f, 1f, "Bowl"), Prop("Toilet", 1, V(1.04f, 0f, 1.75f), -90f, 1f, "Seat") },
            Lines = new[] { Line("Please do not talk to the other guest.", V(0.15f, 1.62f, 2.522f), 0f, Written.Hand.Neat, 0.0052f, 0.5f) },
            Solids = new[] { Box(-1.1f, -0.42f, 0f, 0.45f, 1.53f, 1.97f), Box(0.72f, 1.4f, 0f, 0.45f, 1.53f, 1.97f) },
        },
        // All the watches they handed in. They hold their breath when somebody is there.
        new TinyRoom
        {
            Name = "Closet of watches", Room = "Clock room", At = V(0f, 0f, 6.95f), Yaw = 0f, Half = 0.42f, High = 2.04f, Wall = 0.57f, Leaf = 0.25f, X0 = -0.44f, X1 = 1.35f, Z1 = 2.2f, Top = 2.3f, Hum = "Clock gears", Lamp = V(0.45f, 2.05f, 1.2f), Power = 1.5f,
            Lines = new[] { Line("You will not need them here.", V(0.45f, 1.98f, 2.172f), 0f, Written.Hand.Host, 0.005f, 0.9f), Line("Yours", V(0.34f, 1.02f, 2.172f), 0f, Written.Hand.Host, 0.0035f, 0.2f), Line("Yours too", V(0.62f, 1.02f, 2.172f), 0f, Written.Hand.Host, 0.0035f, 0.2f) },
        },
        // What was cut out of the portraits hangs here to dry.
        new TinyRoom
        {
            Name = "Drying room", Room = "Portrait gallery", At = V(3.5f, 0f, 0f), Yaw = 90f, Half = 0.46f, High = 2.1f, Wall = 0.53f, Leaf = -0.02f, X0 = -0.48f, X1 = 2.1f, Z1 = 2.7f, Top = 2.4f, Prompt = "Push the canvas", Lamp = V(1.1f, 2.2f, 1.1f), Light = new Color(0.95f, 0.5f, 0.36f), Power = 1.5f,
            Lines = new[] { Line("Two more, tonight.", V(1.62f, 1.84f, 1.985f), 0f, Written.Hand.Host, 0.0034f, 0.3f) },
        },
    };
}
