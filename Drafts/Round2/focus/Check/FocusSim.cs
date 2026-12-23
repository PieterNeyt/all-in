using System;
using UnityEngine;

// The rules of focus without Unity, after those of the keys and the pages.
public static class FocusSim
{
    static void Is(bool isSo, string what)
    {
        if (!isSo) throw new Exception("Not so: " + what);
    }

    static Bounds Box(float x, float y, float z, float wide, float high, float deep) => new Bounds(new Vector3(x, y, z), new Vector3(wide, high, deep));

    public static void Main(string[] args)
    {
        ComfortSim.Main(args);
        Keyboard.current = new Keyboard(true);
        Is(Keys.Cap(Do.Slot1) == "1" && Keys.Cap(Do.Focus) == "W", "1 is 1 on azerty, and focus has the name it has there");

        Bounds[] rooms = { Box(0f, 2f, 0f, 10f, 4f, 10f), Box(10.4f, 2f, 0f, 10f, 4f, 10f), Box(3f, 1f, 3f, 2f, 2f, 2f) };
        int RoomOf(float x, float y, float z) => FocusRules.RoomOf(rooms, new[] { new Vector3(x, y, z), new Vector3(x, y, z), new Vector3(x, y, z) }, 1.5f);
        Is(RoomOf(0f, 1f, 0f) == 0 && RoomOf(6f, 1f, 0f) == 1, "inside is inside, also just behind the wall");
        Is(RoomOf(5.1f, 1f, 0f) == 0 && RoomOf(5.3f, 1f, 0f) == 1, "in the wall it is the nearest");
        Is(RoomOf(3f, 1f, 3f) == 2, "a small room in a large one goes first");
        Is(RoomOf(0f, 1f, 30f) == -1, "far away is nowhere");

        Bounds drawer = Box(0f, 1f, 0f, 0.6f, 0.3f, 0.6f);
        Bounds[] parts = { Box(0f, 1f, 0f, 10f, 4f, 0.2f), Box(0f, 1f, 0f, 0.5f, 0.2f, 0.5f), Box(0f, 1f, 0.3f, 0.05f, 0.05f, 0.05f), Box(3f, 1f, 0f, 0.5f, 0.2f, 0.5f) };
        Is(string.Join(",", FocusRules.PartsOf(drawer, parts)) == "1,2", "what lies in it, not the wall and not the next one");
        Is(string.Join(",", FocusRules.PartsOf(Box(0f, 1f, 0f, 0.4f, 0.1f, 0.4f), new[] { parts[0], Box(0.1f, 1f, 0f, 0.7f, 0.5f, 0.7f) })) == "1", "otherwise the nearest that is not much larger");
        Is(FocusRules.PartsOf(drawer, new[] { parts[0], parts[3] }).Length == 0, "a lever on a bare wall gets a ring");
        Console.WriteLine("Focus: all right.");
    }
}
