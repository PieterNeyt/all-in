using System;
using System.Linq;
using UnityEngine;

// The rooms of this castle in an order that is the same on both computers. A number instead of a room goes over the line.
public static class Rooms
{
    public static Room[] Of(Fixed castle) => castle.Links.SelectMany(l => new[] { l.A, l.B }).Append(castle.First).Distinct().OrderBy(r => r.name, StringComparer.Ordinal).ThenBy(r => r.transform.GetSiblingIndex()).ToArray();

    // Which one somebody or something stands in, or -1 between two of them.
    public static int At(Room[] rooms, Vector3 place) => Array.FindIndex(rooms, r => r.Bounds.Contains(r.transform.InverseTransformPoint(place + Vector3.up * 0.2f)));
}
