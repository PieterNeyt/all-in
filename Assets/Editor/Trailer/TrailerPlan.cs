using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

// The trailer as plan.mjs wrote it down. Nothing about a shot stands anywhere else.
[Serializable]
public class TrailerPlan
{
    [Serializable] public class View { public Vector3 from, to, fromEnd, toEnd; public float fov, fovEnd, shake, roll; public string eyes; public bool isEven; }
    [Serializable] public class Mark { public float t, x, y, z, turn; }
    [Serializable] public class Role { public string who, act, look, seat; public float actFrom, crouch; public List<Mark> marks; }
    [Serializable] public class Leaf { public string room, name; public float opens, shuts, takes, wide; }
    [Serializable] public class Join { public string room, port, to; }
    [Serializable] public class Glow { public Vector3 at, color; public float power, range, on, off; public string hangsOn; }
    [Serializable]
    public class Shot
    {
        public string name, set, room;
        public float start, end, lamps, lampsEnd, filmAt;
        public bool isTied;
        public View camera;
        public List<Role> cast;
        public List<Leaf> doors;
        public List<Join> joins;
        public List<Glow> lights;
        public int First => Mathf.RoundToInt(start * Rate);
        public int Frames => Mathf.RoundToInt(end * Rate) - First;
        public bool IsCard => set == "Card";
    }
    [Serializable] public class Word { public float start; public string who, text, clip; }
    [Serializable] public class Noise { public float at, loud, side; public string clip; }

    public const int Rate = 60;
    // A mark without a turn.
    public const float Ahead = 999f;

    public float duration;
    public List<Shot> shots;
    public List<Word> lines;
    public List<Noise> sounds;

    public static TrailerPlan Read(string path) => JsonUtility.FromJson<TrailerPlan>(File.ReadAllText(path));

    public Shot Find(string name) => shots.Find(s => s.name.StartsWith(name, StringComparison.Ordinal)) ?? throw new ArgumentException($"The plan has no shot {name}.");

    public static Line LineOf(Word word) => new Line { Start = word.start, Who = (Speaker)Enum.Parse(typeof(Speaker), word.who), Text = word.text };
}
