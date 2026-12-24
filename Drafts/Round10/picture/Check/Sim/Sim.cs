using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

// Plays made-up computers through the real PictureSize. A frame costs a part that stays and a part that goes with the pixels, plus noise, and is known four frames later.
static class Sim
{
    record Room(string Name, float Stays, float Pixels, float Seconds);

    static bool isWrong;

    static void Main()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        // Laptop screen, 2048 x 1280 at 120 Hz. Milliseconds at full size there, from the measurements at 2560 x 1280.
        Room hall = new("hall", 15f, 16f, 20f), corridor = new("corridor", 3f, 4f, 15f), dinner = new("dinner", 3.7f, 21f, 20f), first = new("first room", 4f, 5f, 15f), lighter = new("hall if others halve it twice", 4f, 9f, 20f);
        Play("The laptop as it is now, High", 1280, 780, 120, new[] { first, corridor, hall, corridor, dinner, first }, 2);
        Play("The laptop as it is now, Medium", 1280, 640, 120, new[] { first, corridor, hall, corridor, dinner, first }, 2);
        Play("The laptop after the other parts, High", 1280, 780, 120, new[] { first, corridor, lighter, corridor, new Room("dinner lighter", 3f, 11f, 20f), corridor }, 1);
        Play("The outside screen, 1080 at 60 Hz, High", 1080, 780, 60, new[] { first, corridor, hall, corridor, dinner }, 1);
        Play("In and out of the hall every 3 s", 1280, 780, 120, Enumerable.Range(0, 20).Select(i => (i % 2 == 0 ? corridor : lighter) with { Seconds = 3f }).ToArray(), 99);
        Play("Hitches of 80 ms twice a second", 1280, 780, 120, new[] { corridor with { Seconds = 60f } }, 0, hitch: 0.5f);
        Play("A slow laptop, 1080 at 60 Hz, Low", 1080, 510, 60, new[] { new Room("hall", 22f, 40f, 30f), new Room("corridor", 6f, 14f, 30f) }, 1);
        Play("A fast PC, 1440 at 144 Hz", 1440, 780, 144, new[] { new Room("hall", 2f, 3f, 30f), new Room("dinner", 1f, 4f, 30f) }, 0);
        Play("A fast PC, 2160 at 240 Hz", 2160, 780, 240, new[] { new Room("hall", 2f, 5f, 30f) }, 0);
        // Every cost close to a border, a minute each: this is where it would go up and down for ever.
        int most = 0;
        for (float stays = 0f; stays <= 16f; stays += 1f)
            for (float pixels = 1f; pixels <= 30f; pixels += 1f)
                foreach (int hertz in new[] { 60, 120, 144 })
                    most = Math.Max(most, Run(1280, 780, hertz, new[] { new Room("", stays, pixels, 60f) }, true, 0f, false).late);
        Console.WriteLine($"1530 rooms of a minute: at most {most} changes after the first 10 s");
        isWrong |= most > 6;
        Play("A card that does not say its time", 1280, 780, 120, new[] { corridor with { Seconds = 60f }, dinner with { Seconds = 60f } }, 99, knows: false);
        Console.WriteLine(isWrong ? "SIM NOT OK" : "SIM OK");
    }

    static void Play(string name, int lines, int fewest, int hertz, Room[] rooms, int allowed, float hitch = 0f, bool knows = true)
    {
        Console.WriteLine($"-- {name}");
        var (_, worst) = Run(lines, fewest, hertz, rooms, knows, hitch, true);
        if (worst <= allowed) return;
        isWrong = true;
        Console.WriteLine($"   NOT OK: {worst} changes in one room after it had settled, {allowed} allowed");
    }

    // Changes later than 10 s in a room for a long one, 5 s for a short one.
    static (int late, int worst) Run(int lines, int fewest, int hertz, Room[] rooms, bool knows, float hitch, bool tells)
    {
        var random = new Random(7);
        var size = new PictureSize();
        size.Fit(lines, fewest, hertz);
        size.Forget();
        float turn = 1000f / hertz;
        var waiting = new Queue<float>();
        int late = 0, worst = 0;
        double sinceHitch = 0;
        foreach (Room room in rooms)
        {
            double time = 0, settled = 0, sum = 0;
            int frames = 0, changes = 0, after = 0, counted = 0;
            while (time < room.Seconds * 1000)
            {
                float gpu = (room.Stays + room.Pixels * size.Share * size.Share) * (1f + 0.12f * (float)(random.NextDouble() + random.NextDouble() - 1.0));
                sinceHitch += gpu / 1000;
                float extra = hitch > 0f && sinceHitch > hitch ? 80f : 0f;
                if (extra > 0f) sinceHitch = 0;
                // Two frames wait in line, so a late one costs one turn and the average stays what the card can do.
                float least = size.Turns * turn, frame = Math.Max(least, gpu) + extra;
                waiting.Enqueue(gpu + extra);
                float known = waiting.Count > 4 ? waiting.Dequeue() : 0f;
                time += frame;
                frames++;
                if (time > room.Seconds * 500) (sum, counted) = (sum + frame, counted + 1);
                if (!size.Add(knows ? known : 0f, frame)) continue;
                changes++;
                settled = time;
                if (time > 10000) after++;
            }
            late += after;
            worst = Math.Max(worst, after);
            if (tells) Console.WriteLine($"   {room.Name,-30} {room.Stays + room.Pixels,5:0.0} ms at full size -> {size.Share:0.00} ({(int)(lines * size.Share)} lines), {1000 * counted / sum,4:0} fps (aims at {size.Pace}), {changes} changes, last after {settled / 1000:0.0} s");
        }
        return (late, worst);
    }
}
