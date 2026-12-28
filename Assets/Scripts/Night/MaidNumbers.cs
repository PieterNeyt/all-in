// Everything of the cleaning lady that can be tuned, in one place: F1, tab Maid. In metres, seconds and metres a second.
public static class MaidNumbers
{
    public static float Walks = 1.44f, Drives = 1.9f, Mops = 4.5f;
    // Patches of dirt in the whole castle, and how long a patch stays wet.
    public static float Patches = 14f, Dries = 40f;
    // Of a wet patch, from its middle; and how fast somebody has to go to slip on it.
    public static float Wide = 1.075f, Fastest = 1f;
    // How long a slip takes from the first moment to his own feet, and how long he then slips nowhere.
    public static float Slips = 1.3f, Careful = 3f;
    // Between two times that she grumbles, and how far the demon hears that. Angry is when she has or loses somebody.
    public static float GrumblesLeast = 18f, GrumblesMost = 34f, Carries = 8f, AngryCarries = 11f;
    // How often she looks in a hiding place in a room that she cleans, how long she stands before it first, and how long she leaves them after somebody was in her cart.
    public static float Looks = 0.5f, Warns = 2.5f, Forgives = 45f;
    // How often it is the place where somebody is, when there is one in that room.
    public static float Finds = 0.6f;
    // How many times somebody has to throw himself from side to side to get out, and how long a friend pulls at him.
    public static float Rocks = 12f, Helps = 3f;
    // Of whom she sees: how near, how many degrees aside of where she looks, and how near she feels him behind her. She screams for so long, and then she runs, as long as he is this near.
    public static float SeesNear = 4f, SeesAside = 75f, Feels = 1.1f, WarnsFor = 1f, GivesUpAt = 8f, LungesFor = 6f;
    // How fast she runs and walks with him by the collar, and from how far she has him.
    public static float Lunges = 3.9f, Carrying = 1.8f, Grasps = 1.05f;

    public static void Tuned()
    {
        Tune.Slider("Maid/Walks", () => Walks, v => Walks = v, 0.3f, 4f);
        Tune.Slider("Maid/Drives with somebody", () => Drives, v => Drives = v, 0.3f, 4f);
        Tune.Slider("Maid/Mops (s)", () => Mops, v => Mops = v, 3f, 20f);
        Tune.Slider("Maid/Dirt in the castle", () => Patches, v => Patches = v, 0f, 24f);
        Tune.Slider("Maid/Slip/Stays wet (s)", () => Dries, v => Dries = v, 5f, 180f);
        Tune.Slider("Maid/Slip/Radius", () => Wide, v => Wide = v, 0.2f, 2f);
        Tune.Slider("Maid/Slip/Slower is safe", () => Fastest, v => Fastest = v, 0f, 4f);
        Tune.Slider("Maid/Slip/Lasts (s)", () => Slips, v => Slips = v, 0.8f, 4f);
        Tune.Slider("Maid/Slip/Not again for (s)", () => Careful, v => Careful = v, 0f, 20f);
        Tune.Slider("Maid/Grumble/At least every (s)", () => GrumblesLeast, v => GrumblesLeast = v, 3f, 120f);
        Tune.Slider("Maid/Grumble/At most every (s)", () => GrumblesMost, v => GrumblesMost = v, 3f, 120f);
        Tune.Slider("Maid/Grumble/Demon hears (m)", () => Carries, v => Carries = v, 0f, 30f);
        Tune.Slider("Maid/Grumble/Demon hears her angry (m)", () => AngryCarries, v => AngryCarries = v, 0f, 30f);
        Tune.Slider("Maid/Cart/Looks in a hiding place", () => Looks, v => Looks = v, 0f, 1f);
        Tune.Slider("Maid/Cart/Looks where somebody is", () => Finds, v => Finds = v, 0f, 1f);
        Tune.Slider("Maid/Cart/Stands before it (s)", () => Warns, v => Warns = v, 0.5f, 8f);
        Tune.Slider("Maid/Cart/Leaves them after that (s)", () => Forgives, v => Forgives = v, 0f, 180f);
        Tune.Slider("Maid/Cart/Rocks to get out", () => Rocks, v => Rocks = v, 1f, 30f);
        Tune.Slider("Maid/Cart/A friend pulls (s)", () => Helps, v => Helps = v, 0.5f, 10f);
        Tune.Slider("Maid/Attack/Sees from (m)", () => SeesNear, v => SeesNear = v, 0f, 10f);
        Tune.Slider("Maid/Attack/Screams first (s)", () => WarnsFor, v => WarnsFor = v, 0f, 4f);
        Tune.Slider("Maid/Attack/Runs", () => Lunges, v => Lunges = v, 0.5f, 7f);
        Tune.Slider("Maid/Attack/Gives up beyond (m)", () => GivesUpAt, v => GivesUpAt = v, 2f, 20f);
    }
}
