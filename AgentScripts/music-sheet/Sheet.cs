using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Makes the music of the trips and of the last day with the code of the game, and plays a whole trip and a whole last day with the rules of the game. music-sheet.sh runs it.
public static class Sheet
{
    const int Rate = Track.Rate, Frame = Rate / 60;
    const float MusicLoud = 0.35f;
    static readonly Dictionary<string, Track> known = new Dictionary<string, Track>();
    static string castle;

    static Track Read(string path)
    {
        byte[] all = File.ReadAllBytes(path);
        int at = 12, from = 0, size = 0;
        while (at + 8 <= all.Length)
        {
            string name = System.Text.Encoding.ASCII.GetString(all, at, 4);
            int long_ = BitConverter.ToInt32(all, at + 4);
            if (name == "data") { (from, size) = (at + 8, long_); break; }
            at += 8 + long_ + long_ % 2;
        }
        var track = new Track((size / 4 + 0.5f) / Rate);
        for (int i = 0; i < Math.Min(track.Length, size / 4); i++) (track.Left[i], track.Right[i]) = (BitConverter.ToInt16(all, from + i * 4) / 32768f, BitConverter.ToInt16(all, from + i * 4 + 2) / 32768f);
        return track;
    }

    static Track Of(string name) => known.TryGetValue(name, out Track track) ? track : known[name] = Read(File.Exists($"Assets/Sounds/{name}.wav") ? $"Assets/Sounds/{name}.wav" : $"{castle}/{name}.wav");

    // One source of Unity: goes on from where it was, and its loudness runs to the new one within a frame.
    class Source
    {
        public Track Clip;
        public double At, Starts = double.PositiveInfinity;
        public bool Loops = true;
        float loud;
        public void Play(double when) => (At, Starts) = (0, when);
        public void Give(Track to, int frame, float volume, float pitch)
        {
            for (int i = 0; i < Frame; i++)
            {
                int n = frame * Frame + i;
                if (n >= to.Length || n / (double)Rate < Starts) continue;
                if (!Loops && At >= Clip.Length - 1) return;
                float now = Mathf.Lerp(loud, volume, (i + 1f) / Frame), part = (float)(At - Math.Floor(At));
                int a = (int)At % Clip.Length, b = (a + 1) % Clip.Length;
                to.Left[n] += Mathf.Lerp(Clip.Left[a], Clip.Left[b], part) * now;
                to.Right[n] += Mathf.Lerp(Clip.Right[a], Clip.Right[b], part) * now;
                At += pitch;
                if (Loops) At %= Clip.Length;
            }
            loud = volume;
        }
    }

    static Source New(string name) => new Source { Clip = Of(name) };

    // Stops is when it breaks off, as TripMusic does it.
    static void Trip(TripKind kind, bool hasFinale, string to, float stops = float.PositiveInfinity)
    {
        List<TripTurn> turns = TripRules.Turns(7, TripRules.ActsOf(kind, hasFinale));
        float[] begins = turns.Select(t => t.From).ToArray();
        float ending = begins[^1], wakes = Math.Min(stops, ending + turns[^1].Length);
        var sheet = new Track(wakes + 6f);
        Source[] layers = Array.ConvertAll(TripTune.Names[(int)kind], New);
        Source calm = New("Music calm");
        calm.Play(0);
        foreach (Source layer in layers) layer.Play(TripRules.Quiet);
        for (int f = 0; f * Frame < sheet.Length; f++)
        {
            float at = f / 60f;
            bool isOn = at < wakes;
            float heard = Math.Min(at, wakes), left = isOn ? 1f : Mathf.Clamp01(1f - (at - wakes) / 0.5f);
            for (int i = 0; i < layers.Length; i++) layers[i].Give(sheet, f, left * MusicLoud * TripTune.Loud(i, heard, begins, hasFinale), TripTune.Pitch(kind, heard));
            calm.Give(sheet, f, MusicLoud * Mathf.Clamp01(TripTune.Castle(heard, ending, hasFinale) + (isOn ? 0f : (at - wakes) / 2f)), 1f);
        }
        sheet.Save(to);
        Console.WriteLine($"{Path.GetFileName(to)}: {sheet.Length / (float)Rate:0.0} s, scenes at {string.Join(" ", begins.Select(b => $"{b:0.0}"))}, awake at {wakes:0.0}");
    }

    static void LastDay(string to)
    {
        const float Bursts = 7.45f;
        (EndStage stage, float lasts)[] stages = { (EndStage.Road, 88f), (EndStage.Mirror, 9f), (EndStage.Flight, 12f), (EndStage.Turning, 18.6f), (EndStage.Slaughter, 20f), (EndStage.Chase, 72f), (EndStage.Out, 5f) };
        var sheet = new Track(stages.Sum(s => s.lasts));
        var score = new LastDayScore(Bursts);
        Source[][] pieces = Array.ConvertAll(LastDayTune.Names, names => Array.ConvertAll(names, New));
        Source hit = New(LastDayTune.Hit);
        hit.Loops = false;
        int n = 0;
        float from = 0f;
        for (int f = 0; f * Frame < sheet.Length; f++)
        {
            float at = f / 60f;
            while (n < stages.Length - 1 && at >= from + stages[n].lasts) from += stages[n++].lasts;
            float since = at - from, done = stages[n].stage == EndStage.Road ? Mathf.Floor(since / 12.5f) / 7f : 1f;
            // He comes, he falls back, and he comes closer.
            float near = Mathf.Clamp01(0.5f - 0.5f * Mathf.Cos(since * 2f * Mathf.PI / 26f));
            bool isLast = stages[n].stage == EndStage.Chase && since > 54f;
            EndPhase before = score.Phase;
            double waited = score.Starts;
            if (score.Step(at, 1f / 60f, stages[n].stage, since, done, near, isLast))
            {
                if (at < waited) foreach (Source late in pieces[(int)before]) late.Starts = double.PositiveInfinity;
                foreach (Source layer in pieces[(int)score.Phase]) layer.Play(score.Starts);
                if (score.Phase == EndPhase.Broken) hit.Play(score.Starts);
                Console.WriteLine($"  {at,6:0.00} s {stages[n].stage}: {score.Phase} begins at {score.Starts:0.000}");
            }
            for (int p = 1; p < pieces.Length; p++) for (int i = 0; i < pieces[p].Length; i++) pieces[p][i].Give(sheet, f, MusicLoud * score.Loud((EndPhase)p, i), p == (int)score.Phase ? score.Pitch : 1f);
            hit.Give(sheet, f, MusicLoud * score.Loud(EndPhase.Broken, 0), 1f);
        }
        sheet.Save(to);
        Console.WriteLine($"{Path.GetFileName(to)}: {sheet.Length / (float)Rate:0.0} s");
    }

    public static void Main(string[] args)
    {
        castle = args[0];
        Console.WriteLine(LastDayTunes.Make(args.Skip(2).ToArray()));
        Console.WriteLine(TripTunes.Make(args.Skip(2).ToArray()));
        foreach (string[] names in LastDayTune.Names.Concat(TripTune.Names).Where(n => n.Length > 0))
        {
            int[] lengths = names.Select(name => Of(name).Length).Distinct().ToArray();
            Console.WriteLine($"{names[0]} and the others: {(lengths.Length == 1 ? "same length" : "NOT THE SAME LENGTH")}, {string.Join(" ", lengths)} samples; LUFS {string.Join(" ", names.Select(name => $"{SoundKit.Lufs(Of(name)):0.0}"))}; seam against the largest step inside {string.Join(" ", names.Select(name => $"{Seam(Of(name)):0.00}"))}");
        }
        foreach (TripKind kind in Enum.GetValues(typeof(TripKind))) Trip(kind, true, $"{args[1]}/trip-{kind.ToString().ToLowerInvariant()}.wav");
        Trip(TripKind.Green, false, $"{args[1]}/trip-landing.wav");
        Trip(TripKind.Red, true, $"{args[1]}/trip-stop.wav", 30f);
        LastDay($"{args[1]}/last-day.wav");
        foreach (string name in new[] { "trip-green", "trip-blue", "trip-red", "trip-landing", "trip-stop", "last-day" }) Check(name, Read($"{args[1]}/{name}.wav"));
    }

    // Where it breaks off (more than 26 dB down within 30 ms) and where it clicks (one hundredth with far sharper corners than everything around it).
    static void Check(string name, Track track)
    {
        const int Step = Rate / 100;
        int all = track.Length / Step - 1;
        float[] loud = new float[all], sharp = new float[all];
        for (int i = 0; i < all; i++)
            for (int k = Math.Max(2, i * Step); k < (i + 1) * Step; k++)
            {
                loud[i] += track.Left[k] * track.Left[k] / Step;
                sharp[i] = Math.Max(sharp[i], Math.Abs(track.Left[k] - 2f * track.Left[k - 1] + track.Left[k - 2]));
            }
        var falls = new List<float>();
        var clicks = new List<float>();
        for (int i = 3; i < all - 3; i++)
        {
            if (loud[i - 3] > 3e-6f && loud[i] < loud[i - 3] / 400f) falls.Add(i / 100f);
            float around = new[] { sharp[i - 3], sharp[i - 2], sharp[i + 2], sharp[i + 3] }.Max();
            if (sharp[i] > 0.004f && sharp[i] > 10f * around) clicks.Add(i / 100f);
        }
        Console.WriteLine($"{name}: breaks off at {(falls.Count == 0 ? "no moment" : string.Join(" ", falls))}, clicks at {(clicks.Count == 0 ? "no moment" : string.Join(" ", clicks))}, loudest every 4 s (dB) {string.Join(" ", Enumerable.Range(0, all / 400).Select(i => $"{10f * Math.Log10(loud.Skip(i * 400).Take(400).Average() + 1e-9f):0}"))}");
    }

    // The step from the last sample to the first one. Above 1 it clicks.
    static float Seam(Track track)
    {
        float most = 0f;
        for (int i = 1; i < track.Length; i++) most = Math.Max(most, Math.Abs(track.Left[i] - track.Left[i - 1]));
        return Math.Abs(track.Left[0] - track.Left[^1]) / most;
    }
}
