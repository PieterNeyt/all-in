using System;

// What Gerald remembers of you from one evening to the next. Kept with the game.
[Serializable]
public class GeraldMemory
{
    // Bits by body: whom the demon had in the last night, and who had a shroom that he already said something about.
    public int Caught, Tripped;
    // Nights in a row without anything to sell, how often somebody asked for something without the coins, and a bit for every Good that he sold you.
    public int Empty, Poor;
    public int Bought;
    // What of the first night he has explained already, a bit for each of GeraldNotices.Lessons.
    public int Taught;
    // He was in town, and he said how many nights you are here already.
    public bool WasAway, HasCounted;
}
