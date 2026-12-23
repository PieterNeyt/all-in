using System.IO;
using UnityEditor;
using UnityEngine;

// Editor: babbles every line and every variant of lines.json into Assets/Resources/Voices, and the fists on the door. Again after every change of the lines.
public static class VoiceSound
{
    const string Folder = "Assets/Resources/Voices";

    public static string Make()
    {
        // Lines that are gone would leave their voice behind.
        AssetDatabase.DeleteAsset(Folder);
        int count = 0;
        foreach (Lines.Entry entry in Lines.Read(File.ReadAllText("Assets/Resources/lines.json")))
            for (int i = 0; i < entry.Ways; i++)
            {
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
        return track;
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
