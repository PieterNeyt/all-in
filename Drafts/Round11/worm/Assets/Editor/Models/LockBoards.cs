// The planks before the red doors: how long and wide, where, and how crooked. Numbers 2 and 3 leave the one gap that DemonWorm goes through, and no other plank crosses it.
public static class LockBoards
{
    public const int Loose = 4;

    // Half as long, wide, up, out of the door, degrees.
    public static readonly (float half, float wide, float up, float deep, float roll)[] All =
    {
        (1.52f, 0.2f, 0.2f, 0.05f, -4f), (1.45f, 0.22f, 0.45f, 0.084f, 3.5f), (1.6f, 0.19f, 0.7f, 0.05f, -1.2f), (1.5f, 0.2f, 1.39f, 0.05f, 1.4f), (1.55f, 0.23f, 1.6f, 0.16f, -3f),
        (1.56f, 0.21f, 2.36f, 0.084f, 31f), (1.6f, 0.19f, 2.3f, 0.118f, -33f), (1.44f, 0.24f, 2.62f, 0.05f, 5f), (1.5f, 0.2f, 3.1f, 0.05f, -3f),
    };
}
