// The clock of the woods, in seconds. Where no time is given, a stage lasts until everybody went on.
public static class WoodsTimes
{
    public const float Throat = 25f, Silence = 12f, FirstBreath = 5f;
    // From the heart coming out until the woods move again; within it the body speaks, all who stand before the gate turn at once.
    public const float Hush = 4.5f, Turn = 2f;
    // Until the mouth is shut: a moment after he got there himself, see WoodsChase. Whatever happens, it ends here.
    public const float Chase = 54f;
    // In the chase: the mouth shuts a little further every time, and at the last one it is over.
    public static readonly float[] Bites = { 34f, 40f, 45f, 49.5f, Chase - 0.5f };
    // How long the last one who was caught still sees who has him.
    public const float Taken = 2.4f;
    // A group that stands still: the woods go on by themselves after this long in one stage.
    public const float Longest = 100f;
    // With everybody at a root: until the heart is bare. And how fast all of it creeps back as soon as one lets go.
    public const float Pull = 30f, Creep = 5f;
    // Somebody who lets go again and again cannot keep the others here for ever.
    public const float TreeLongest = 240f;
}
