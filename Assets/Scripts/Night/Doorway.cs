using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// The numbers that Doorway.hlsl knows. Every room, and everything in it, keeps its own number for good; only the rooms that stand around the player get one of the few slots with planes and light, and House uses those again.
public static class Doorway
{
    // As in Doorway.hlsl. A slot is a bit of a float there, so there can be no more of them.
    public const int Slots = 24, Names = NightRing.Numbers;
    // Everywhere, nowhere, the first of a room, and the two of NightRing.Saw and NightRing.Duct.
    public const int Everywhere = 0, Nowhere = 1, First = 2, Saw = Slots - 2, Duct = Slots - 1;
    // The number of a lamp stands in its rendering layers from this bit on, and takes so many: LampLayers makes that they exist.
    public const int LampBit = 4, LampBits = 5;
    static readonly int NamesId = Shader.PropertyToID("_DoorwayNames"), Sides = Shader.PropertyToID("_DoorwaySides"), Lights = Shader.PropertyToID("_DoorwayLights");
    static readonly int[] slots = new int[Names];
    // The room of every lamp that belongs to one.
    static readonly Dictionary<Light, int> lamps = new Dictionary<Light, int>();
    static readonly Vector4[] packed = new Vector4[Names / 4];

    // Of a room; -1 is everywhere.
    public static int SlotOf(int room) => slots[room + 1];

    public static void Clear()
    {
        Array.Fill(slots, Nowhere);
        (slots[0], slots[NightRing.Saw + 1], slots[NightRing.Duct + 1]) = (Everywhere, Saw, Duct);
    }

    public static void Give(int room, int slot) => slots[room + 1] = slot;

    // Of a lamp that only shines into another room through the open door.
    public static void Mark(Light lamp, int room)
    {
        lamps[lamp] = room;
        Number(lamp, room);
    }

    static void Number(Light lamp, int room) => lamp.GetUniversalAdditionalLightData().renderingLayers = 1u | (uint)SlotOf(room) << LampBit;

    public static void Send()
    {
        foreach (Light gone in new List<Light>(lamps.Keys)) if (gone == null) lamps.Remove(gone);
        foreach (KeyValuePair<Light, int> lamp in lamps) Number(lamp.Key, lamp.Value);
        for (int i = 0; i < Names; i++) packed[i / 4][i % 4] = slots[i];
        Shader.SetGlobalVectorArray(NamesId, packed);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Begin()
    {
        lamps.Clear();
        Clear();
    }

    // One room without a castle around it: nothing cuts it and all light comes in.
    public static void ShowOnly(int room)
    {
        Clear();
        Give(room, First);
        Send();
        var planes = new Vector4[Slots * Sightlines.PerRoom];
        Sightlines.All(planes, 0, planes.Length);
        Shader.SetGlobalVectorArray(Sides, planes);
        var all = new float[Slots];
        Array.Fill(all, (1 << Slots) - 1);
        Shader.SetGlobalFloatArray(Lights, all);
    }
}
