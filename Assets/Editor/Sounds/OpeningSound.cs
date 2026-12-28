using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using static Instruments;

// All sound of the opening, calculated from the same plan as the picture. Placeholders, every note our own.
public static class OpeningSound
{
    public const string WorldPath = "Assets/Sounds/Opening world.wav";
    // Of everybody apart, because not everybody comes along: his steps and his cases.
    public const string CasePath = "Assets/Sounds/Opening case.wav";
    public static string VoicePath(int who) => $"Assets/Sounds/Opening voice {who}.wav";
    const string LineFolder = "Assets/Sounds/Opening";
    // The same words of the same friend are made once.
    public static string LinePath(int line) => $"{LineFolder}/Opening line {Array.FindIndex(DriveTalk.Lines, l => l.Who == DriveTalk.Lines[line].Who && l.Text == DriveTalk.Lines[line].Text)}.wav";
    // For film.sh, that records with everybody.
    const string TalkPath = "Temp/Opening talk.wav";
    const int Cast = (int)Speaker.Host + 1;
    const int Rate = Track.Rate;

    static float Rise(float from, float to, float at) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, at));
    static float Gust(float at, float seed) => Mathf.PerlinNoise(at * 0.35f, seed) * 0.7f + Mathf.PerlinNoise(at * 1.3f, seed + 4f) * 0.3f;

    // How far away the van sounds: sitting in it, standing next to it, or looking from a tower.
    static float VanLoud(float at) => Plan.ShotAt(at).View == View.Van ? 0.6f : at >= Plan.Arrival && at < Plan.Courtyard ? 0.16f : 0.8f;

    public static string Make()
    {
        Track[] New() => Enumerable.Range(0, Cast).Select(_ => new Track(Plan.Duration)).ToArray();
        Track[] voices = New(), deeds = New();
        Talk();

        var world = new Track(Plan.Duration);
        Track music = Score.Make(), things = Things(deeds);
        // All of it sinks below whoever talks, see Opening.
        world.Mix(Van(), VanLoud);
        world.Mix(Air(), at => Plan.ShotAt(at).View == View.Van ? 0.6f : 1.3f);
        world.Mix(music, _ => 0.5f);
        world.Mix(music.Echo(2.4f), _ => 0.22f);
        world.Mix(things, _ => 1f);
        world.Mix(things.Echo(3f), _ => 0.35f);
        for (int i = 0; i < world.Length; i++)
        {
            float at = i / (float)Rate, fade = Mathf.Clamp01(at / 1.5f) * Mathf.Clamp01((Plan.Duration - at) / 0.9f);
            world.Left[i] *= fade;
            world.Right[i] *= fade;
        }
        world.Save(WorldPath);
        for (int i = 0; i < Cast; i++)
        {
            voices[i].Mix(deeds[i], _ => 1f);
            voices[i].Mix(deeds[i].Echo(3f), _ => 0.35f);
            voices[i].Save(VoicePath(i));
        }

        foreach (string path in Enumerable.Range(0, Cast).Select(VoicePath).Prepend(WorldPath).Append(CasePath).Concat(Enumerable.Range(0, DriveTalk.Lines.Length).Select(LinePath).Distinct()))
        {
            AssetDatabase.ImportAsset(path);
            var importer = (AudioImporter)AssetImporter.GetAtPath(path);
            AudioImporterSampleSettings settings = importer.defaultSampleSettings;
            settings.loadType = path.StartsWith(LineFolder) ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.Streaming;
            settings.compressionFormat = AudioCompressionFormat.Vorbis;
            settings.quality = 0.7f;
            importer.defaultSampleSettings = settings;
            importer.SaveAndReimport();
        }
        return string.Join(", ", voices.Select((voice, i) => ($"voice {i}", voice)).Append(("world", world)).Select(t => $"{t.Item1}: peak {t.Item2.Left.Max(Mathf.Abs):F2}, average {Mathf.Sqrt(t.Item2.Left.Average(x => x * x)):F3}"));
    }

    // Every line apart, because every group in the van says something else.
    static void Talk()
    {
        System.IO.Directory.CreateDirectory(LineFolder);
        foreach (string old in System.IO.Directory.GetFiles(LineFolder, "*.wav")) System.IO.File.Delete(old);
        var film = new Track(Plan.Duration);
        int[] everybody = DriveTalk.For(new[] { 0, 1, 2, 3 }).SelectMany(t => t.Lines).ToArray();
        for (int i = 0; i < DriveTalk.Lines.Length; i++)
        {
            Line line = DriveTalk.Lines[i];
            float side = line.Who switch { Speaker.Driver => 0.2f, Speaker.Nerd => -0.2f, Speaker.Tourist => 0.12f, Speaker.Bro => -0.12f, _ => 0f };
            float[] words = Babble.Say(line, i + 1);
            if (line.Who == Speaker.Radio) Wire(words);
            var said = new Track(line.Length + 0.8f);
            said.Add(0f, words, 0.46f, side);
            said.Mix(said.Echo(1.6f), _ => line.Start > Plan.EngineOff ? 0.28f : 0.06f);
            said.Save(LinePath(i));
            if (everybody.Contains(i)) film.Add(line.Start, words, 0.46f, side);
        }
        var luggage = new Track(1.6f);
        Luggage(luggage, 0f);
        luggage.Save(CasePath);
        foreach (float start in new[] { 1.05f, 2f, 2.9f }) Luggage(film, Plan.Unload + start / Unpacking.Pace);
        film.Save(TalkPath);
    }

    // One case out of the van and into a hand.
    static void Luggage(Track into, float at)
    {
        into.Add(at, Rush(0.25f, 500f, 900f), 0.05f, 0.3f);
        into.Add(at + 0.35f / Unpacking.Pace, Tap(150f, 0.12f), 0.14f, 0.2f);
        into.Add(at + 0.85f / Unpacking.Pace, Tap(105f, 0.16f), 0.2f, -0.2f);
    }

    // Out of a small speaker: no lows, no highs, and it crackles.
    static void Wire(float[] words)
    {
        Filter band = new Filter(), hiss = new Filter();
        for (int i = 0; i < words.Length; i++)
        {
            band.Pass(words[i], 1500f, 1.1f);
            hiss.Pass(R(-1f, 1f), 3200f, 1.5f);
            float edge = Mathf.Clamp01(i / 1500f) * Mathf.Clamp01((words.Length - i) / 1500f);
            words[i] = (float)Math.Tanh(band.Band * 3f) * 0.6f + hiss.Band * 0.05f * edge + (R(0f, 1f) < 0.0004f ? R(-0.3f, 0.3f) : 0f);
        }
    }

    // An old engine: four uneven bangs, tyres on gravel, things that rattle.
    static Track Van()
    {
        var van = new Track(Plan.Duration);
        Filter pipe = new Filter(), box = new Filter(), tyreLeft = new Filter(), tyreRight = new Filter(), stone = new Filter();
        float[] bangs = { 1f, 0.72f, 0.94f, 0.63f };
        float turn = 0f, pace = 1f, hum = 48f, open = 900f, wide = 850f, stones = 0f;
        for (int i = 0; i < (int)((Plan.EngineOff + 1.2f) * Rate); i++)
        {
            float at = i / (float)Rate;
            if (i % 480 == 0) (pace, wide) = (Plan.PaceAt(at), Plan.ShotAt(at).View == View.Van ? 330f : 850f);
            float off = Rise(Plan.EngineOff, Plan.EngineOff + 0.9f, at);
            float wanted = Mathf.Lerp(23f, 58f, pace) * (1f + 0.09f * (Mathf.PerlinNoise(at * 0.6f, 2f) - 0.5f)) * (1f - off * 0.75f);
            hum += (wanted - hum) * 0.00006f;
            open += (wide - open) * 0.0008f;
            turn += hum / Rate;
            float t = turn % 1f, noise = R(-1f, 1f);
            float bang = bangs[(int)turn % 4] * (Mathf.Exp(-t * 5f) * Mathf.Sin(t * 2f * Mathf.PI * 2.5f) + noise * Mathf.Exp(-t * 9f) * 0.35f);
            pipe.Pass(bang, open, 0.8f);
            box.Pass(bang, 118f, 3f);
            float engine = (pipe.Low * 0.2f + box.Band * 0.1f) * (1f - off);
            tyreLeft.Pass(R(-1f, 1f), 480f, 0.8f);
            tyreRight.Pass(R(-1f, 1f), 520f, 0.8f);
            stones = R(0f, 1f) < 0.0011f * pace ? R(0.2f, 1f) : stones * 0.985f;
            stone.Pass(noise * stones, 2600f, 2f);
            van.Left[i] = engine + (tyreLeft.Band * 0.055f + stone.Band * 0.1f) * pace;
            van.Right[i] = engine + (tyreRight.Band * 0.055f + stone.Band * 0.07f) * pace;
        }
        return van;
    }

    // Everything that happens once: brakes, the gate, bells, crows, luggage, steps and doors.
    static Track Things(Track[] deeds)
    {
        var things = new Track(Plan.Duration);
        things.Add(Plan.GateMoves, GateSwing(Plan.GateShut - Plan.GateMoves), 0.33f, -0.1f);
        things.Add(Plan.GateShut, GateLock(), 0.29f);
        for (int i = 0; i < 6; i++) things.Add(Plan.EngineOff - 0.25f + i * 0.045f, Tap(1900f + i * 90f, 0.03f), 0.09f, 0.2f);
        foreach ((float at, float loud, float side) in new[] { (3.4f, 0.07f, -0.7f), (30.3f, 0.07f, 0.5f), (38.8f, 0.1f, -0.5f), (39.1f, 0.09f, 0.6f), (45.7f, 0.05f, 0.8f), (59.3f, 0.06f, -0.6f), (69.9f, 0.07f, 0.5f) })
            for (int i = 0; i < 3; i++) things.Add(at + i * 0.42f + R(0f, 0.06f), Caw(), loud * R(0.7f, 1f), side);
        foreach (float at in new[] { 0f, 0.23f, 0.5f, 0.62f, 0.98f }) things.Add(Plan.LightsFail + at, Tap(120f, 0.16f), 0.09f);
        // The boot, the luggage, every single step, and the doors.
        float Moment(float t) => Plan.Unload + t / Unpacking.Pace;
        things.Add(Moment(Unpacking.Gate + 0.4f), BootDrop(), 0.2f, 0.3f);
        // Those in front stop sooner, so the steps go on for whoever is last.
        foreach (Speaker who in new[] { Speaker.Driver, Speaker.Nerd, Speaker.Tourist, Speaker.Bro }) Steps(deeds[(int)who], who, Plan.Climb(Plan.LastInRow), Plan.Enter(Plan.LastInRow));
        Steps(deeds[(int)Speaker.Host], Speaker.Host, Plan.HostWalk);
        things.Add(Plan.DoorsMove, Creak(Plan.DoorsShut - Plan.DoorsMove), 0.13f);
        things.Add(Plan.DoorsShut, DoorShut(), 0.36f);
        return things;
    }

    static void Steps(Track own, Speaker who, params Walk[] walks)
    {
        foreach (Walk walk in walks)
        {
            int shot = Plan.ShotIndex(walk.Start + 0.01f);
            float end = shot + 1 < Plan.Shots.Length ? Plan.Shots[shot + 1].Start : Plan.DoorsMove, stride = walk.Stride > 0f ? walk.Stride : who == Speaker.Tourist ? 0.84f : 1.2f, before = walk.Gone(walk.Start);
            for (float at = walk.Start; at < end && walk.At(before).z < -13.4f; at += 0.01f)
            {
                float gone = walk.Gone(at);
                if (Mathf.Floor(gone / stride * 2f - 0.8f) > Mathf.Floor(before / stride * 2f - 0.8f)) own.Add(at, Tap(who == Speaker.Tourist ? 260f : who == Speaker.Nerd ? 190f : 110f, 0.07f), (who == Speaker.Driver ? 0.09f : 0.06f) * (walk.Start == Plan.Leave ? 0.6f : 1f), walk.Path[0].x * 0.4f);
                before = gone;
            }
        }
    }

    // Wind in the branches and dry leaves on every gust.
    static Track Air()
    {
        var air = new Track(Plan.Duration);
        foreach (bool isLeft in new[] { true, false })
        {
            float[] side = isLeft ? air.Left : air.Right;
            Filter low = new Filter(), whistle = new Filter(), leaves = new Filter();
            float gust = 0f, crackle = 0f, seed = isLeft ? 1f : 1.6f;
            for (int i = 0; i < side.Length; i++)
            {
                float at = i / (float)Rate, noise = R(-1f, 1f);
                if (i % 64 == 0) gust = Gust(at, seed) * Mathf.Lerp(1f, 1.45f, Rise(Plan.HostSpeaks + 3f, Plan.LightsFail + 0.9f, at));
                low.Pass(noise, 170f + gust * 420f, 1.1f);
                whistle.Pass(noise, 520f + gust * 500f, 14f);
                if (R(0f, 1f) < 0.004f * gust * gust) crackle = R(0.3f, 1f);
                crackle *= 0.994f;
                leaves.Pass(noise * (0.18f + crackle), 4300f, 0.9f);
                side[i] = low.Band * gust * 0.12f + whistle.Band * gust * gust * 0.03f + leaves.Band * gust * gust * 0.15f;
            }
        }
        return air;
    }
}
