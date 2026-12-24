// Writes down everything that is asked of Slim, so that it can be asked again: of the old one and of the new one.
using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using UnityEngine;

public static class Tape
{
    public static string Model = "";
    static readonly BinaryWriter to = new BinaryWriter(File.Create(Environment.GetEnvironmentVariable("TAPE")));
    static int made;

    static void Write<T>(T[] all) where T : struct { to.Write(all.Length); to.Write(MemoryMarshal.AsBytes(all.AsSpan())); }

    public static int Shape(Vector3[][] poses, Vector3[] normals, Vector4[][] paints, IEnumerable<int> triangles)
    {
        to.Write((byte)1);
        to.Write(Model);
        to.Write(poses.Length);
        foreach (var p in poses) Write(p);
        Write(normals);
        foreach (var p in paints) Write(p);
        Write(new List<int>(triangles).ToArray());
        return made++;
    }
    public static void To(int slim, float error, int fewest) { to.Write((byte)2); to.Write(slim); to.Write(error); to.Write(fewest); }
    public static void Sweep(int slim, float size) { to.Write((byte)3); to.Write(slim); to.Write(size); }
    public static void Triangles(int slim) { to.Write((byte)4); to.Write(slim); }
    public static void Soften(Vector3[] points, Vector3[] normals, IEnumerable<int> triangles) { to.Write((byte)5); to.Write(Model); Write(points); Write(normals); Write(new List<int>(triangles).ToArray()); }
    public static void End() { to.Write((byte)0); to.Flush(); }
}
