using System;
using System.Linq;

static class Hides
{
    static void Main(string[] args)
    {
        const int Count = 60; World[] worlds = Enumerable.Range(0, Count).AsParallel().AsOrdered().Select(n => new World((uint)(n * 977 + 5))).ToArray();
        TryHide.Told Try(int n, int seed, float danger, (string how, float speed, float talks, int used) way, bool isSaid) => TryHide.Try(worlds[n], t => worlds[n].Time = t, worlds[n].Time + 100f, 1, 2, seed, danger, way.speed, way.talks, way.used, isSaid);
        if (args.Length > 0) { int shown = 0; for (int s = 0; shown < int.Parse(args[0]); s++) { TryHide.Told t = Try(s / 100, s, 0.5f, TryHide.Ways[0], true); if (t.Counts) { shown++; Console.Write(t.Say); } } return; }
        Console.WriteLine(TryHide.Head);
        foreach (float danger in new[] { 0.1f, 0.5f, 0.9f }) foreach (var way in TryHide.Ways)
            Console.WriteLine(TryHide.Say(danger, way.how, Enumerable.Range(0, Count).AsParallel().AsOrdered().SelectMany(n => Enumerable.Range(0, 150).Select(s => Try(n, n * 1000 + s, danger, way, false)).ToArray()).Where(t => t.Counts).ToList()));
    }
}
