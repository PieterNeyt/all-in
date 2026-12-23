using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Editor: babbles every line and every variant of lines.json into Assets/Resources/Voices, and the fists on the door. Again after every change of the lines.
public static class VoiceSound
{
    const string Folder = "Assets/Resources/Voices";

    public static string Make() => Make(false);

    // Only for lines without a voice, in seconds instead of minutes. A line that has only been changed keeps its old voice.
    public static string MakeNew() => Make(true);

    static string Make(bool isNewOnly)
    {
        // Lines that are gone would leave their voice behind.
        if (!isNewOnly) AssetDatabase.DeleteAsset(Folder);
        int count = 0;
        foreach (Lines.Entry entry in Directory.GetFiles("Assets/Resources/Parts", "*.json").Prepend("Assets/Resources/lines.json").SelectMany(path => Lines.Read(File.ReadAllText(path))))
            for (int i = 0; i < entry.Ways; i++)
            {
                if (isNewOnly && File.Exists($"Assets/Resources/{entry.Clip(i)}.wav")) continue;
                Speak(entry.Say(i), Seed(entry.id) + i).Save($"Assets/Resources/{entry.Clip(i)}.wav");
                count++;
            }
        Bangs().Save("Assets/Sounds/Door bangs.wav");
        AssetDatabase.Refresh();
        return $"{count} voices";
    }

    // The same id always sounds the same.
    static int Seed(string id)
    {
        int seed = 17;
        foreach (char letter in id) seed = seed * 31 + letter;
        return seed & 0xffffff;
    }

    static Track Speak(Line line, int seed)
    {
        var random = new System.Random(seed);
        var track = new Track(line.Length + 0.3f);
        track.Add(0f, Babble.Say(line, seed), 0.6f);
        // A small laugh where nothing was funny.
        if (line.Who == Speaker.Host && line.Length > 1.6f && random.NextDouble() < 0.3)
            track.Add((float)random.NextDouble() * (line.Length - 1f), Babble.Say(new Line { Who = Speaker.Host, Text = "ha ha ha ha" }, seed + 1), 0.22f);
        Level(track, LoudOf(line.Who));
        return track;
    }

    // The average of what sounds. Measured so that everybody comes to -16 LUFS whatever his tone, 6 more than you hear (Voice); the bro is louder, the guest softer.
    static float LoudOf(Speaker who) => who switch { Speaker.Driver => 0.126f, Speaker.Nerd => 0.138f, Speaker.Tourist => 0.104f, Speaker.Bro => 0.168f, Speaker.Host => 0.096f, Speaker.Guest => 0.086f, Speaker.Gerald => 0.126f, _ => throw new System.ArgumentOutOfRangeException(nameof(who)) };

    static void Level(Track track, float loud)
    {
        float sum = 0f;
        int count = 0;
        foreach (float x in track.Left)
        {
            if (Mathf.Abs(x) < 0.01f) continue;
            sum += x * x;
            count++;
        }
        float size = loud / Mathf.Sqrt(sum / count);
        for (int i = 0; i < track.Length; i++) (track.Left[i], track.Right[i]) = (track.Left[i] * size, track.Right[i] * size);
    }

    // Two fists on thick wood, more and more in a hurry, and then a moment of listening.
    static Track Bangs()
    {
        var random = new System.Random(4);
        var dry = new Track(7f);
        for (float at = 0.05f, wait = 0.42f; at < 4.6f; at += wait * Mathf.Lerp(0.85f, 1.2f, (float)random.NextDouble()), wait *= 0.93f)
        {
            var blow = new float[(int)(0.5f * Track.Rate)];
            Filter body = new Filter(), skin = new Filter();
            float tone = Mathf.Lerp(74f, 92f, (float)random.NextDouble());
            for (int i = 0; i < blow.Length; i++)
            {
                float t = i / (float)Track.Rate, noise = (float)random.NextDouble() * 2f - 1f;
                body.Pass(noise * Mathf.Exp(-t * 60f), tone * 2.3f, 5f);
                skin.Pass(noise * Mathf.Exp(-t * 170f), 900f, 1f);
                blow[i] = Mathf.Sin(2f * Mathf.PI * tone * t) * Mathf.Exp(-t * 17f) + body.Band * 0.8f + skin.Band * 0.35f;
            }
            dry.Add(at, blow, Mathf.Lerp(0.35f, 0.55f, (float)random.NextDouble()));
        }
        dry.Mix(dry.Echo(1.4f), _ => 0.3f);
        return dry;
    }
}
