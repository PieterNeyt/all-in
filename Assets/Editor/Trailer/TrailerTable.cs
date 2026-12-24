using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

// music/timing.txt: when what is heard. Nothing about time stands anywhere else.
public class TrailerTable
{
    public class Part { public string Kind; public float Start, End, Beats, Loud, Beat; }
    public class Hit { public float At, Loud; public string Kind; }
    // Loud is how much softer (room) or how loud (rise).
    public class Span { public float Start, End, Loud; }

    public float Length;
    public readonly List<Part> Parts = new List<Part>();
    public readonly List<Hit> Hits = new List<Hit>();
    public readonly List<Span> Rises = new List<Span>(), Hushes = new List<Span>(), Rooms = new List<Span>();

    public static TrailerTable Read(string path)
    {
        var table = new TrailerTable();
        foreach (string line in File.ReadAllLines(path).Select(l => l.Split('#')[0].Trim()).Where(l => l != ""))
        {
            string[] words = line.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            float N(int i) => float.Parse(words[i], CultureInfo.InvariantCulture);
            if (words[0] == "length") table.Length = N(1);
            else if (words[0] == "part") table.Parts.Add(new Part { Kind = words[1], Start = N(2), End = N(3), Beats = N(4), Loud = N(5), Beat = (N(3) - N(2)) / N(4) });
            else if (words[0] == "hit") table.Hits.Add(new Hit { At = N(1), Kind = words[2], Loud = N(3) });
            else if (words[0] == "rise") table.Rises.Add(new Span { Start = N(1), End = N(2), Loud = N(3) });
            else if (words[0] == "hush") table.Hushes.Add(new Span { Start = N(1), End = N(2) });
            else if (words[0] == "room") table.Rooms.Add(new Span { Start = N(1), End = N(2), Loud = N(3) });
            else if (words[0] != "still") throw new InvalidDataException($"What is this line: {line}");
        }
        return table;
    }
}
