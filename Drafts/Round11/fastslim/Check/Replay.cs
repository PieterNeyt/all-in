// Asks Slim again what is on the tape, and writes all answers down: Replay <tape> <answers> [every how many] [threads]. Two versions are the same when their answers are.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

static class Replay
{
    class Job
    {
        public string Model;
        public Vector3[][] Poses;
        public Vector3[] Normals;
        public Vector4[][] Paints;
        public int[] Triangles;
        public readonly List<(int kind, float value, int fewest)> Asked = new List<(int, float, int)>();
        public MemoryStream Answer = new MemoryStream();
        public int Size;
        public bool HasShapes;
        public double Start, First, Later;
    }

    static float[] Floats(BinaryReader from, int each) { byte[] raw = from.ReadBytes(from.ReadInt32() * each * 4); var all = new float[raw.Length / 4]; Buffer.BlockCopy(raw, 0, all, 0, raw.Length); return all; }
    static int[] Ints(BinaryReader from) { byte[] raw = from.ReadBytes(from.ReadInt32() * 4); var all = new int[raw.Length / 4]; Buffer.BlockCopy(raw, 0, all, 0, raw.Length); return all; }
    static Vector3[] Threes(BinaryReader from) { float[] f = Floats(from, 3); var all = new Vector3[f.Length / 3]; for (int i = 0; i < all.Length; i++) all[i] = new Vector3(f[i * 3], f[i * 3 + 1], f[i * 3 + 2]); return all; }
    static Vector4[] Fours(BinaryReader from) { float[] f = Floats(from, 4); var all = new Vector4[f.Length / 4]; for (int i = 0; i < all.Length; i++) all[i] = new Vector4(f[i * 4], f[i * 4 + 1], f[i * 4 + 2], f[i * 4 + 3]); return all; }

    static void Write(Job job, int[] all) { var raw = new byte[all.Length * 4 + 4]; BitConverter.GetBytes(all.Length).CopyTo(raw, 0); Buffer.BlockCopy(all, 0, raw, 4, all.Length * 4); job.Answer.Write(raw, 0, raw.Length); }

    static void Do(Job job)
    {
        var watch = Stopwatch.StartNew();
        if (job.Asked.Count == 0)
        {
            foreach (Vector3 n in Slim.Soften(job.Poses[0], job.Normals, job.Triangles)) foreach (float f in new[] { n.x, n.y, n.z }) job.Answer.Write(BitConverter.GetBytes(f), 0, 4);
            job.Start = watch.Elapsed.TotalSeconds;
            return;
        }
        var slim = new Slim(job.Poses, job.Normals, job.Paints, job.Triangles);
        job.Start = watch.Elapsed.TotalSeconds;
        bool isLevels = job.Asked.Any(a => a.kind == 3);
        foreach ((int kind, float value, int fewest) in job.Asked)
        {
            if (kind == 2) slim.To(value, fewest);
            if (kind == 3) slim.Sweep(value);
            if (kind == 4) Write(job, slim.Triangles());
        }
        if (isLevels) job.Later = watch.Elapsed.TotalSeconds - job.Start; else job.First = watch.Elapsed.TotalSeconds - job.Start;
    }

    static void Main(string[] a)
    {
        int every = a.Length > 2 ? int.Parse(a[2]) : 1, threads = a.Length > 3 ? int.Parse(a[3]) : 1;
        var jobs = new List<Job>();
        var known = new HashSet<string>();
        var numbers = new Dictionary<int, Job>();
        double took = 0, again = 0;
        int read = 0, slims = 0;
        using (var to = File.Create(a[1]))
        using (var list = new StreamWriter(a[1] + ".txt"))
        using (var from = new BinaryReader(File.OpenRead(a[0])))
        {
            var batch = new List<Job>();
            // In batches, because the Mono of Unity cannot hold the whole tape.
            void Play()
            {
                if (jobs.Count == 0) foreach (Job j in batch.Where(j => j.Triangles.Length < 6000).Take(8)) { Do(j); j.Answer = new MemoryStream(); }
                var all = Stopwatch.StartNew();
                Parallel.ForEach(System.Collections.Concurrent.Partitioner.Create(0, batch.Count, 1), new ParallelOptions { MaxDegreeOfParallelism = threads }, r => Do(batch[r.Item1]));
                took += all.Elapsed.TotalSeconds;
                foreach (Job j in batch)
                {
                    j.Answer.WriteTo(to);
                    using (MD5 md5 = MD5.Create()) list.WriteLine($"{j.Model} {j.Triangles.Length / 3} triangles, {j.Poses.Length} shapes, {(j.Asked.Count == 0 ? "soften" : j.Asked.Any(q => q.kind == 3) ? "levels" : "full detail")}: {Convert.ToBase64String(md5.ComputeHash(j.Answer.ToArray()))}");
                    j.Answer = null;
                    if (!known.Add(KeyOf(j))) again += j.Start + j.First + j.Later;
                    (j.HasShapes, j.Size) = (j.Poses.Length > 1, j.Triangles.Length / 3);
                    (j.Poses, j.Normals, j.Paints, j.Triangles) = (null, null, null, null);
                }
                jobs.AddRange(batch);
                batch.Clear();
                numbers.Clear();
            }
            for (int kind; (kind = from.ReadByte()) != 0;)
            {
                if (kind != 1 && kind != 5) { int slim = from.ReadInt32(); float value = kind == 4 ? 0f : from.ReadSingle(); int fewest = kind == 2 ? from.ReadInt32() : 0; if (numbers.TryGetValue(slim, out Job asked)) asked.Asked.Add((kind, value, fewest)); continue; }
                if (batch.Sum(j => j.Triangles.Length) > 1000000) Play();
                var job = new Job { Model = from.ReadString(), Poses = new Vector3[kind == 1 ? from.ReadInt32() : 1][] };
                for (int i = 0; i < job.Poses.Length; i++) job.Poses[i] = Threes(from);
                job.Normals = Threes(from);
                if (kind == 1) job.Paints = new[] { Fours(from), Fours(from), Fours(from) };
                job.Triangles = Ints(from);
                bool isWanted = read++ % every == 0;
                if (isWanted) batch.Add(job);
                if (kind == 1 && isWanted) numbers[slims] = job;
                if (kind == 1) slims++;
            }
            Play();
        }
        Console.WriteLine($"{jobs.Count(j => j.Asked.Count > 0)} slims ({jobs.Count(j => j.HasShapes)} with shapes), {jobs.Sum(j => (long)j.Size) / 1000}k triangles in, {took:0.0} s on the clock with {threads} threads");
        Console.WriteLine($"soften {jobs.Where(j => j.Asked.Count == 0).Sum(j => j.Start):0.0} s, start {jobs.Where(j => j.Asked.Count > 0).Sum(j => j.Start):0.0} s, full detail {jobs.Sum(j => j.First):0.0} s, levels {jobs.Sum(j => j.Later):0.0} s");
        foreach (var g in jobs.GroupBy(j => j.Model).OrderByDescending(g => g.Sum(j => j.Start + j.First + j.Later)).Take(12)) Console.WriteLine($"   {g.Key}: {g.Sum(j => j.Start + j.First + j.Later):0.0} s, {g.Sum(j => j.Size) / 1000}k");
        foreach (Job j in jobs.OrderByDescending(j => j.Start + j.First + j.Later).Take(12)) Console.WriteLine($"   one {j.Model} of {j.Size} triangles{(j.HasShapes ? " with shapes" : "")}: start {j.Start:0.00} s, full {j.First:0.00} s, levels {j.Later:0.00} s");
        Console.WriteLine($"asked more than once: {jobs.Count - known.Count} jobs, {again:0.0} s");
    }

    static string KeyOf(Job j)
    {
        var raw = new MemoryStream();
        foreach (var pose in j.Poses) foreach (Vector3 p in pose) raw.Write(BitConverter.GetBytes(p.x + p.y * 3f + p.z * 7f), 0, 4);
        foreach (int t in j.Triangles) raw.Write(BitConverter.GetBytes(t), 0, 4);
        foreach (var pose in j.Paints ?? new Vector4[0][]) foreach (Vector4 p in pose) raw.Write(BitConverter.GetBytes(p.x + p.y * 3f + p.z * 7f + p.w * 13f), 0, 4);
        using (MD5 md5 = MD5.Create()) return (j.Asked.Count == 0) + Convert.ToBase64String(md5.ComputeHash(raw.ToArray()));
    }
}
