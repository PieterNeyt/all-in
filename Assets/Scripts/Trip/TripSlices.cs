using System;
using System.Collections.Generic;
using Unity.Burst;
using Unity.Collections;
using Unity.Jobs;
using UnityEngine;
using UnityEngine.Rendering;

// A wall with corners metres apart cannot bend. Makes copies of the meshes in the far half of a room, cut every Step along the way it folds, while the room still stands still.
public class TripSlices
{
    const float Step = 0.4f, Fine = 0.12f, Far = 3f;

    struct Piece
    {
        public MeshFilter Filter;
        public Mesh Whole, Cut;
        public NativeList<float> Corners;
        public NativeList<int> Order;
        public JobHandle Work;
    }

    readonly List<Piece> pieces = new List<Piece>();
    Mesh.MeshDataArray read;
    int put;

    // Line gives how far a place in the world lies past the first cut.
    public TripSlices(List<Renderer> parts, Vector4 line)
    {
        var filters = new List<MeshFilter>();
        var meshes = new List<Mesh>();
        var levels = new List<int>();
        foreach (Renderer part in parts)
        {
            if (part is not MeshRenderer || !part.TryGetComponent(out MeshFilter filter) || !filter.sharedMesh.isReadable) continue;
            Bounds bounds = part.bounds;
            float half = Mathf.Abs(line.x) * bounds.extents.x + Mathf.Abs(line.z) * bounds.extents.z, middle = Vector3.Dot(line, bounds.center) + line.w;
            if (half < Fine || middle + half < 0f) continue;
            filters.Add(filter);
            meshes.Add(filter.sharedMesh);
            // The models for further away; in all that moves nobody counts corners.
            levels.Add(Mathf.Min(middle - half < Far ? 1 : 2, filter.sharedMesh.lodCount - 1));
        }
        read = Mesh.AcquireReadOnlyMeshData(meshes);
        for (int i = 0; i < meshes.Count; i++)
        {
            Matrix4x4 at = filters[i].transform.localToWorldMatrix;
            var own = new Vector4(line.x * at.m00 + line.z * at.m20, line.x * at.m01 + line.z * at.m21, line.x * at.m02 + line.z * at.m22, line.x * at.m03 + line.z * at.m23 + line.w);
            var piece = new Piece { Filter = filters[i], Whole = meshes[i], Corners = new NativeList<float>(Allocator.Persistent), Order = new NativeList<int>(Allocator.Persistent) };
            piece.Work = new Slicing { Mesh = read[i], Level = levels[i], Line = own / Step, Least = Fine / Step, Corners = piece.Corners, Order = piece.Order }.Schedule();
            pieces.Add(piece);
        }
        JobHandle.ScheduleBatchedJobs();
    }

    // A share of them, so that no frame has to take them all. Lying flat they look the same as the whole ones.
    public void Put(float share)
    {
        if (put == pieces.Count) return;
        const MeshUpdateFlags quick = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;
        for (; put < pieces.Count * share; put++)
        {
            Piece piece = pieces[put];
            piece.Work.Complete();
            if (piece.Order.Length > 0)
            {
                int wide = piece.Whole.GetVertexBufferStride(0) / 4;
                piece.Cut = new Mesh { name = piece.Whole.name + " folded", hideFlags = HideFlags.HideAndDontSave };
                piece.Cut.SetVertexBufferParams(piece.Corners.Length / wide, piece.Whole.GetVertexAttributes());
                piece.Cut.SetVertexBufferData(piece.Corners.AsArray(), 0, 0, piece.Corners.Length, 0, quick);
                piece.Cut.SetIndexBufferParams(piece.Order.Length, IndexFormat.UInt32);
                piece.Cut.SetIndexBufferData(piece.Order.AsArray(), 0, 0, piece.Order.Length, quick);
                piece.Cut.SetSubMesh(0, new SubMeshDescriptor(0, piece.Order.Length), quick);
                piece.Cut.bounds = piece.Whole.bounds;
                piece.Cut.UploadMeshData(true);
                piece.Filter.sharedMesh = piece.Cut;
            }
            piece.Corners.Dispose();
            piece.Order.Dispose();
            pieces[put] = piece;
        }
        if (put == pieces.Count) read.Dispose();
    }

    public void Back()
    {
        Put(1f);
        foreach (Piece piece in pieces)
        {
            if (piece.Cut == null) continue;
            if (piece.Filter != null) piece.Filter.sharedMesh = piece.Whole;
            UnityEngine.Object.DestroyImmediate(piece.Cut);
        }
    }

    // Leaves Order empty when nothing had to be cut.
    [BurstCompile]
    struct Slicing : IJob
    {
        [ReadOnly] public Mesh.MeshData Mesh;
        public int Level;
        public Vector4 Line;
        public float Least;
        public NativeList<float> Corners;
        public NativeList<int> Order;
        int wide;

        public void Execute()
        {
            wide = Mesh.GetVertexBufferStride(0) / 4;
            NativeArray<float> from = Mesh.GetVertexData<float>();
            var index = new NativeArray<int>((int)Mesh.GetLod(0, Level).indexCount, Allocator.Temp);
            Mesh.GetIndices(index, 0, Level);
            bool isCut = false;
            for (int i = 0; i < index.Length && !isCut; i += 3) isCut = IsLong(from, index[i], index[i + 1], index[i + 2], out _, out _);
            if (!isCut) return;
            Corners.Capacity = from.Length * 2;
            Order.Capacity = index.Length * 2;
            Corners.AddRange(from);
            var shape = new NativeList<int>(8, Allocator.Temp);
            var low = new NativeList<int>(8, Allocator.Temp);
            var high = new NativeList<int>(8, Allocator.Temp);
            for (int i = 0; i < index.Length; i += 3)
            {
                shape.Clear();
                for (int k = 0; k < 3; k++) shape.Add(index[i + k]);
                if (IsLong(from, shape[0], shape[1], shape[2], out float least, out float most))
                    for (float cut = Mathf.Max(0f, Mathf.Floor(least) + 1f); cut < most; cut++)
                    {
                        low.Clear();
                        high.Clear();
                        for (int k = 0; k < shape.Length; k++)
                        {
                            int a = shape[k], b = shape[(k + 1) % shape.Length];
                            float at = Far(a) - cut, to = Far(b) - cut;
                            if (at <= 0f) low.Add(a);
                            if (at >= 0f) high.Add(a);
                            if (at * to >= 0f) continue;
                            int between = Between(a, b, at / (at - to));
                            low.Add(between);
                            high.Add(between);
                        }
                        Fill(low);
                        shape.CopyFrom(high.AsArray());
                    }
                Fill(shape);
            }
        }

        float Far(int corner) => Corners[corner * wide] * Line.x + Corners[corner * wide + 1] * Line.y + Corners[corner * wide + 2] * Line.z + Line.w;

        bool IsLong(NativeArray<float> from, int a, int b, int c, out float least, out float most)
        {
            float x = Of(from, a), y = Of(from, b), z = Of(from, c);
            (least, most) = (Mathf.Min(x, Mathf.Min(y, z)), Mathf.Max(x, Mathf.Max(y, z)));
            return most > 0f && most - least > Least && Mathf.Floor(most) > Mathf.Floor(least);
        }

        float Of(NativeArray<float> from, int corner) => from[corner * wide] * Line.x + from[corner * wide + 1] * Line.y + from[corner * wide + 2] * Line.z + Line.w;

        int Between(int a, int b, float share)
        {
            int made = Corners.Length / wide;
            for (int i = 0; i < wide; i++) Corners.Add(Mathf.Lerp(Corners[a * wide + i], Corners[b * wide + i], share));
            return made;
        }

        void Fill(NativeList<int> shape)
        {
            for (int k = 2; k < shape.Length; k++)
            {
                Order.Add(shape[0]);
                Order.Add(shape[k - 1]);
                Order.Add(shape[k]);
            }
        }
    }
}
