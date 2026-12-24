using System;

// When does PictureSize say that it is stuck? A cost at the full picture of 900 lines, 35% of it not depending on pixels (a guess), 4% noise.
static class Stuck
{
    static void Main()
    {
        foreach ((int hertz, int fewest) in new[] { (60, 640), (60, 510), (144, 640) })
            foreach (float full in new[] { 10f, 20f, 23f, 25f, 30f, 40f, 60f })
            {
                var size = new PictureSize();
                var chance = new Random(1);
                size.Fit(900, fewest, hertz);
                size.Forget();
                float time = 0f, at = -1f;
                while (time < 60f && at < 0f)
                {
                    float gpu = full * (0.35f + 0.65f * size.Share * size.Share) * (0.96f + 0.08f * (float)chance.NextDouble()), turn = 1000f / hertz * size.Turns;
                    float frame = (float)Math.Ceiling(gpu / turn) * turn;
                    size.Add(gpu, frame);
                    time += frame / 1000f;
                    if (size.IsStuck) at = time;
                }
                Console.WriteLine($"{hertz} Hz, at least {fewest} lines, {full,2} ms: size {size.Share:0.00}, pace {size.Pace}, {(at < 0f ? "not stuck in 60 s" : $"stuck after {at:0.0} s")}");
            }
        // One long frame, or two seconds that are too slow, may do nothing.
        var hitch = new PictureSize();
        hitch.Fit(900, 640, 60);
        hitch.Forget();
        bool wasStuck = false;
        for (float t = 0f; t < 60f;)
        {
            float gpu = t % 10f < 2f ? 60f : 8f;
            hitch.Add(gpu, Math.Max(16.7f, gpu));
            t += Math.Max(16.7f, gpu) / 1000f;
            wasStuck |= hitch.IsStuck;
        }
        Console.WriteLine($"two slow seconds out of ten, for a minute: {(wasStuck ? "STUCK" : "never stuck")}");
    }
}
