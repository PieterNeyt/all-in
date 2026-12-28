using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// The trailer as plan.mjs wrote it down. Nothing about a shot stands anywhere else.
[Serializable]
public class TrailerPlan
{
    [Serializable] public class View { public Vector3 from, to, fromEnd, toEnd; public float fov, fovEnd, shake, roll; public string eyes; public bool isEven; }
    // Turns: in how many seconds it gets its turn, from the mark before.
    [Serializable] public class Mark { public float t, x, y, z, turn, turns; }
    [Serializable] public class Gaze { public float t; public string to; }
    // How a piece of loot is held: where its middle is from his feet, how it is turned, where the right hand is on it (the left one opposite), how far the fingers go around it and how far he bends for it.
    [Serializable] public class Grasp { public Vector3 at, turned, hand; public float wraps, load; }
    // Where it lies in the room before it is picked up, and in how many seconds it comes up.
    [Serializable] public class Rest { public Vector3 at, turned; public float takes; }
    // Which second of the film of DemonTurn it begins at, and how fast that goes.
    [Serializable] public class Reel { public float from, speed; }
    [Serializable] public class Role { public string who, pose, holds, reaches, mood; public Grasp grasp; public Rest rest; public Reel reel; public List<Vector3> touches; public float eats; public string frees; public float holdsFrom, reachesFrom, danger, crouch; public bool isHeadless; public List<Gaze> looks; public List<Mark> marks; }
    [Serializable] public class Leaf { public string room, name; public float opens, shuts, takes, wide; }
    [Serializable] public class Step { public float t; public Vector3 shift, turned; }
    // A part of the room that moves; near tells which one when there are more with this name.
    [Serializable] public class Slide { public string name; public Vector3 near; public List<Step> marks; }
    [Serializable] public class Prop { public string model, hangsOn; public Vector3 at, turn; public float on, off, big; }
    // Something flat to stand on that has no collider of its own, as a carpet.
    [Serializable] public class Ground { public Vector3 low, high; }
    // How far gone the picture is, at the beginning and at the end.
    [Serializable] public class Dream { public bool isOn; public TripLook from, to; }
    // Glowing splinters that jump away: from at to atEnd in the time of the shot.
    [Serializable] public class Spray { public Vector3 at, atEnd, way; public float on, off, speed, lasts; public int count; }
    // Rats along these points, one behind the other: how many, how far apart in seconds and when the first one comes.
    [Serializable] public class Rats { public List<Vector3> points; public int count; public float from, apart; public bool isScared; }
    [Serializable] public class Join { public string room, port, to; }
    [Serializable] public class Glow { public Vector3 at, color; public float power, range, on, off; public string hangsOn; }
    [Serializable] public class Level { public float t, level, height; }
    [Serializable]
    public class Shot
    {
        public string name, set, room;
        public float start, end, faces;
        public View camera;
        public List<Role> cast;
        public List<Leaf> doors;
        public List<Slide> moves;
        public List<Prop> props;
        public List<Ground> grounds;
        public Dream dream;
        // Which second of TripFinale it is, and how many degrees the ceiling is open. Empty: the roof stays on.
        public List<Level> roof, tilt;
        // When the first finger comes over the wall, and when they all take hold.
        public float feels, grabs;
        // Of whoever is tied: the strands that gave way.
        public List<Level> worn;
        // What Gerald does meanwhile.
        public string mime;
        public List<Spray> sparks;
        // What Gerald gets in his hand, and when.
        public string sells;
        public float sellsAt;
        public List<Rats> rats;
        public List<Join> joins;
        public List<Glow> lights;
        // Welds: of which doors the crack is welded shut.
        public List<string> hides, shows, welds;
        // How bright the lamps of the rooms are.
        public List<Level> lamps;
        public int First => Mathf.RoundToInt(start * Rate);
        public int Frames => Mathf.RoundToInt(end * Rate) - First;
        public bool IsCard => set == "Card";
    }
    [Serializable] public class Word { public float start, stays; public string who, text; }
    [Serializable] public class Noise { public float at, loud, side; public string clip; }

    public const int Rate = 60;

    public float duration;
    public List<Shot> shots;
    public List<Word> lines;
    public List<Noise> sounds;

    public static TrailerPlan Read(string path) => JsonUtility.FromJson<TrailerPlan>(File.ReadAllText(path));

    public static Line LineOf(Word word) => new Line { Start = word.start, Who = (Speaker)Enum.Parse(typeof(Speaker), word.who), Text = word.text };

    // The marks before and after a moment, and how far it is between them. Before the first and after the last nothing moves.
    public static (T a, T b, float share) Between<T>(List<T> marks, float t, Func<T, float> at)
    {
        int next = marks.FindIndex(m => at(m) > t);
        if (next < 0) return (marks[marks.Count - 1], marks[marks.Count - 1], 0f);
        if (next == 0) return (marks[0], marks[0], 0f);
        return (marks[next - 1], marks[next], (t - at(marks[next - 1])) / (at(marks[next]) - at(marks[next - 1])));
    }

    public static float LevelAt(List<Level> marks, float t, Func<Level, float> value)
    {
        (Level a, Level b, float share) = Between(marks, t, m => m.t);
        return Mathf.Lerp(value(a), value(b), share);
    }
}
