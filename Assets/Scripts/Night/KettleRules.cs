using System;
using System.Linq;

// The recipe in the witch book. No scene and no network, so it can be tried without Unity.
public static class KettleRules
{
    // So many things go in, and once in between or at the end it has to be stirred.
    public const int Throws = 3, Steps = Throws + 1;
    // In a recipe, where otherwise the number of a Good stands.
    public const int Stir = (int)Good.None;
    // Seconds that it is busy with what was thrown in: nothing else goes in as long.
    public const float Swallows = 1.1f;
    // Seconds of stirring, by how many do it.
    public static readonly float[] Takes = { 0f, 9f, 5.5f, 4f, 3.5f };

    // Never the same thing twice.
    public static int[] Draw(Random random)
    {
        var steps = Enumerable.Range((int)Good.Salt, Good.Tail - Good.Salt + 1).OrderBy(_ => random.Next()).Take(Throws).ToList();
        steps.Insert(random.Next(2, Steps), Stir);
        return steps.ToArray();
    }

    // The last thing that went in and stayed in, or None.
    public static Good Tastes(int[] recipe, int step)
    {
        for (int i = step - 1; i >= 0; i--) if (recipe[i] != Stir) return (Good)recipe[i];
        return Good.None;
    }

    public static string NameOf(int step) => step == Stir ? "Stir" : Goods.Of((Good)step).Name;
}
