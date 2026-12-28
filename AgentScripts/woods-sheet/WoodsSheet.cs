using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

// Makes the sounds of the woods with the code of the game, measures them, and lets WoodsSoundScore play a whole visit of somebody who walks along. woods-sheet.sh runs it.
public static class WoodsSheet
{
    const int Rate = Track.Rate, Frame = Rate / 60;
    static readonly Dictionary<string, Track[]> known = new Dictionary<string, Track[]>();

    static Track Read(string path)
    {
        byte[] all = File.ReadAllBytes(path);
        int at = 12;
        while (BitConverter.ToInt32(all, at) != 0x61746164) at += 8 + BitConverter.ToInt32(all, at + 4);
        int size = BitConverter.ToInt32(all, at + 4) / 4;
        var track = new Track(size / (float)Rate);
        for (int i = 0; i < Math.Min(size, track.Length); i++) (track.Left[i], track.Right[i]) = (BitConverter.ToInt16(all, at + 8 + i * 4) / 32768f, BitConverter.ToInt16(all, at + 10 + i * 4) / 32768f);
        return track;
    }

    // One source: its loudness for each ear runs to the new one within a frame.
    class Source
    {
        public Track Clip;
        public int At;
        public bool Loops, IsHead;
        public Vector3 Place;
        public float Loud, Near;
        float left, right;
        public bool IsDone => !Loops && At >= Clip.Length;

        public void Give(Track to, int frame, float wantedLeft, float wantedRight)
        {
            // What begins, begins at once.
            if (!Loops && At == 0) (left, right) = (wantedLeft, wantedRight);
            for (int i = 0; i < Frame; i++, At++)
            {
                int n = frame * Frame + i;
                if (n >= to.Length || IsDone) break;
                float t = (i + 1f) / Frame;
                int k = At % Clip.Length;
                to.Left[n] += Clip.Left[k] * Mathf.Lerp(left, wantedLeft, t);
                to.Right[n] += Clip.Right[k] * Mathf.Lerp(right, wantedRight, t);
            }
            (left, right) = (wantedLeft, wantedRight);
        }
    }

    static readonly (WoodsStage stage, float lasts)[] stages =
    {
        (WoodsStage.Throat, WoodsTimes.Throat), (WoodsStage.Silence, WoodsTimes.Silence), (WoodsStage.Rings, 48f), (WoodsStage.Holes, 27f), (WoodsStage.Rim, 32f), (WoodsStage.Tree, 88f), (WoodsStage.Hush, WoodsTimes.Hush), (WoodsStage.Chase, WoodsTimes.Chase), (WoodsStage.Over, 4f)
    };

    // Somebody who walks, stands still now and then, and runs back in the end.
    static Vector3 Eye(WoodsStage stage, float t)
    {
        Vector3 up = new Vector3(0f, 1.6f, 0f);
        switch (stage)
        {
            case WoodsStage.Silence: return up + new Vector3(0f, 0f, 6f * t / WoodsTimes.Silence);
            case WoodsStage.Rings:
                float rest = Mathf.Clamp01((t - 22f) / 2.5f) * 2.5f + Mathf.Clamp01((t - 35f) / 2.5f) * 2.5f;
                return up + new Vector3(0f, 0f, 6f + 52f * (t - rest) / 43f);
            case WoodsStage.Holes: return up + new Vector3(0f, 0f, t < 21f ? 58f + 9.5f * t / 21f : 67.5f + 5f * (t - 21f) / 6f);
            case WoodsStage.Rim: return up + Vector3.Lerp(new Vector3(0.8f, 0f, 72.5f), new Vector3(5f, 0f, 96f), t / 32f);
            case WoodsStage.Tree: return up + Vector3.Lerp(new Vector3(5f, 0f, 96f), new Vector3(5f, 0f, 119f), t / 24f);
            case WoodsStage.Hush: return up + new Vector3(5f, 0f, 119f);
            case WoodsStage.Chase: return up + WoodsChase.At(4f + Mathf.Max(0f, t - 4f) * 3.6f, out _);
            default: return up;
        }
    }

    // Four times all together, and once somebody lets go.
    static float Pulled(float t)
    {
        (float at, float much)[] line = { (0f, 0f), (34f, 0f), (40f, 0.26f), (46f, 0.26f), (52f, 0.52f), (56f, 0.52f), (59f, 0.3f), (66f, 0.6f), (72f, 0.77f), (77f, 0.77f), (85f, 1f) };
        for (int i = 1; i < line.Length; i++) if (t < line[i].at) return Mathf.Lerp(line[i - 1].much, line[i].much, Mathf.InverseLerp(line[i - 1].at, line[i].at, t));
        return 1f;
    }

    static void Play(string to, float calm)
    {
        var sheet = new Track(stages.Sum(s => s.lasts));
        var score = new WoodsSoundScore();
        var chance = new System.Random(5);
        Source[] loops = WoodsSoundScore.Names.Select(name => new Source { Clip = known[name][0], Loops = true }).ToArray();
        var begun = new List<Source>();
        int n = 0;
        float from = 0f;
        for (int f = 0; f * Frame < sheet.Length; f++)
        {
            float at = f / 60f;
            bool isNext = f == 0;
            while (n < stages.Length - 1 && at >= from + stages[n].lasts) (from, n, isNext) = (from + stages[n].lasts, n + 1, true);
            WoodsStage stage = stages[n].stage;
            float since = at - from;
            if (isNext) Console.WriteLine($"  {(int)at / 60}:{at % 60f:00.0} {stage}");
            Vector3 eye = Eye(stage, since), ahead = new Vector3(0f, 0f, stage == WoodsStage.Chase ? -1f : 1f);
            var now = new WoodsMoment(stage, since, stage == WoodsStage.Tree ? Pulled(since) : stage > WoodsStage.Tree ? 1f : 0f, eye.z / WoodsMap.Trunk.z, 1f / 60f, calm, eye, ahead);
            // In Over the woods are left, and only what began goes on.
            bool isIn = stage != WoodsStage.Over;
            if (isIn) score.Step(now);
            float things = isIn ? score.Things : 1f;
            if (isIn)
                foreach (WoodsSaid said in score.Said)
                {
                    Track[] clips = known[said.Name];
                    begun.Add(new Source { Clip = clips[chance.Next(clips.Length)], IsHead = said.From == WoodsFrom.Head, Place = said.At, Loud = said.Loud, Near = said.From is WoodsFrom.Gate or WoodsFrom.Giant or WoodsFrom.Trunk ? 14f : said.From == WoodsFrom.Around ? 5f : 2f });
                    if (said.Name == WoodsSoundScore.Cry || said.Name == WoodsSoundScore.Late) Console.WriteLine($"    {said.Name} at {(int)at / 60}:{at % 60f:00.0}, pulled {now.Pulled:0.00}");
                }
            for (int i = 0; i < loops.Length; i++)
            {
                float loud = isIn ? score.Loud[i] : 0f;
                bool isSong = i is (int)WoodsLoop.Ring or (int)WoodsLoop.Man or (int)WoodsLoop.Answer;
                if (isSong ? stage < WoodsStage.Rim : loud == 0f) loops[i].At = 0;
                if (i < WoodsSoundScore.Placed) loops[i].Give(sheet, f, loud, loud);
                else
                {
                    loops[i].Place = i is (int)WoodsLoop.Sap or (int)WoodsLoop.Tears ? WoodsMap.Trunk + new Vector3(0f, 2f, 0f) : new Vector3(-40f, 2f, 100f);
                    Hear(sheet, f, loops[i], loud * things, 2f, now);
                }
            }
            foreach (Source one in begun)
                if (one.IsHead) one.Give(sheet, f, stage == WoodsStage.Hush ? 0f : one.Loud, stage == WoodsStage.Hush ? 0f : one.Loud);
                else Hear(sheet, f, one, one.Loud * things, one.Near, now);
            begun.RemoveAll(s => s.IsDone);
        }
        sheet.Save(to);
        Check(Path.GetFileName(to), sheet);
    }

    // Straight, without the walls and the two ears of the game.
    static void Hear(Track sheet, int frame, Source one, float loud, float near, WoodsMoment now)
    {
        Vector3 way = one.Place - now.Eye;
        float far = way.magnitude, side = far < 0.1f ? 0f : 0.8f * (way.x * now.Ahead.z - way.z * now.Ahead.x) / far, left = loud * near / Math.Max(near, far);
        one.Give(sheet, frame, left * Mathf.Sqrt(1f - side), left * Mathf.Sqrt(1f + side));
    }

    // The step from the last sample to the first one. Above 1 it clicks.
    static float Seam(float[] side)
    {
        float most = 0f;
        for (int i = 1; i < side.Length; i++) most = Math.Max(most, Math.Abs(side[i] - side[i - 1]));
        return Math.Abs(side[0] - side[^1]) / most;
    }

    static void Check(string name, Track track)
    {
        const int Step = Rate / 100;
        int all = track.Length / Step - 1;
        float most = 0f;
        var loud = new float[all];
        for (int i = 0; i < all; i++)
            for (int k = i * Step; k < (i + 1) * Step; k++)
            {
                loud[i] += (track.Left[k] * track.Left[k] + track.Right[k] * track.Right[k]) / Step / 2f;
                most = Math.Max(most, Math.Max(Math.Abs(track.Left[k]), Math.Abs(track.Right[k])));
            }
        Console.WriteLine($"{name}: {track.Length / (float)Rate:0.0} s, highest sum {most:0.00}, every 4 s (dB) {string.Join(" ", Enumerable.Range(0, all / 400).Select(i => $"{10f * Math.Log10(loud.Skip(i * 400).Take(400).Average() + 1e-10f):0}"))}");
        float at = 0f;
        foreach ((WoodsStage stage, float lasts) in stages)
        {
            float peak = 0f, when = 0f;
            for (int k = (int)(at * Rate); k < Math.Min(track.Length, (int)((at + lasts) * Rate)); k++) if (Math.Max(Math.Abs(track.Left[k]), Math.Abs(track.Right[k])) is float now && now > peak) (peak, when) = (now, k / (float)Rate - at);
            float[] part = loud.Skip((int)(at * 100f)).Take((int)(lasts * 100f)).ToArray();
            at += lasts;
            Console.WriteLine($"    {stage}: peak {peak:0.00} at {when:0.0} s, average {10f * Math.Log10(part.Average() + 1e-10f):0} dB, loudest tenth {10f * Math.Log10(Enumerable.Range(0, part.Length / 10).Max(i => part.Skip(i * 10).Take(10).Average()) + 1e-10f):0} dB, quietest tenth {10f * Math.Log10(Enumerable.Range(0, part.Length / 10).Min(i => part.Skip(i * 10).Take(10).Average()) + 1e-10f):0} dB");
        }
    }

    public static void Main(string[] args)
    {
        (string castle, string to) = (args[0], args[1]);
        Console.WriteLine(WoodsSound.Make(args.Skip(2).ToArray()));
        foreach (var group in Directory.GetFiles("Assets/Sounds", "Woods*.wav").OrderBy(p => p, StringComparer.Ordinal).GroupBy(p => Mixer.Group(Path.GetFileNameWithoutExtension(p)))) known[group.Key] = group.Select(Read).ToArray();
        known["Room bedroom"] = new[] { Read($"{castle}/Room bedroom.wav") };
        foreach (string missing in WoodsSoundScore.All.Where(n => !known.ContainsKey(n))) Console.WriteLine($"MISSING {missing}");
        foreach (string unused in known.Keys.Where(n => !WoodsSoundScore.All.Contains(n))) Console.WriteLine($"NEVER HEARD {unused}");
        foreach (string name in WoodsSoundScore.Names)
        {
            Track loop = known[name][0];
            Console.WriteLine($"loop {name}: {loop.Length} samples, {SoundKit.Lufs(loop):0.0} LUFS, seam {Math.Max(Seam(loop.Left), Seam(loop.Right)):0.00} of the largest step inside");
        }
        Play($"{to}/woods.wav", 1f);
        Play($"{to}/woods-calm.wav", 0f);
    }
}
