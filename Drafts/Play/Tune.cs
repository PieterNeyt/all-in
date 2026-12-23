using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

// The values of the game that can be changed while it runs. Every system adds its own, in Start or Awake:
//     Tune.Slider("Player/Walk", () => walkSpeed, v => walkSpeed = v, 0, 6);
// The name is tab/value or tab/group/value. The same name again takes the place of the first one.
// Whoever uses something of a scene gives itself as owner: then the row goes away together with it.
// Outside the editor and development builds these calls are left out by the compiler.
public static class Tune
{
    const string Editor = "UNITY_EDITOR", Development = "DEVELOPMENT_BUILD";

    public enum Kind { Slider, Toggle, Choice, Color, Button, Text }

    public class Entry
    {
        public string Name;
        public Kind Kind;
        public float Min, Max;
        public string[] Choices;
        // Every value is text, the same as in the file.
        public Func<string> Get;
        public Action<string> Set;
        public Action Press;
        public bool IsKept;
        public Object Owner;
        public bool HasOwner;

        public string Tab => Name.Substring(0, Name.IndexOf('/'));
        public string Label => Name.Substring(Name.LastIndexOf('/') + 1);
        public string Group => Name.IndexOf('/') == Name.LastIndexOf('/') ? "" : Name.Substring(Tab.Length + 1, Name.Length - Tab.Length - Label.Length - 2);
        public bool IsGone => HasOwner && Owner == null;
        public bool IsChanged => changes.ContainsKey(Name);
    }

    // Something in the world that the menu can show: words above a head, or the lines of a box.
    public class Mark
    {
        public string Name;
        public Transform At;
        public Func<string> Words;
        public Vector3 Middle, Size;
    }

    [Serializable]
    class Line { public string Name, Value, Was; }
    [Serializable]
    class Paper { public List<Line> Changed = new List<Line>(); }

    static readonly List<Entry> entries = new List<Entry>();
    static readonly List<Mark> marks = new List<Mark>();
    static readonly HashSet<string> shown = new HashSet<string>(), passing = new HashSet<string>();
    // What the code says, and what was made of it.
    static readonly Dictionary<string, string> defaults = new Dictionary<string, string>(), changes = new Dictionary<string, string>();
    static string path;

    public static IReadOnlyList<Entry> Entries => entries;
    public static int Version { get; private set; }
    public static int Changed => changes.Count;
    public static bool IsDirty { get; private set; }
    public static bool IsLoaded => path != null;

    [Conditional(Editor), Conditional(Development)]
    public static void Slider(string name, Func<float> get, Action<float> set, float min, float max, Object owner = null, bool keep = true)
    {
        if (get() < min || get() > max) throw new ArgumentException($"{name} is {get()}, outside {min} to {max}.");
        Add(new Entry { Name = name, Kind = Kind.Slider, Min = min, Max = max, Get = () => Write(get()), Set = t => set(Mathf.Clamp(Read(t), min, max)), IsKept = keep }, owner);
    }

    [Conditional(Editor), Conditional(Development)]
    public static void Toggle(string name, Func<bool> get, Action<bool> set, Object owner = null, bool keep = true) =>
        Add(new Entry { Name = name, Kind = Kind.Toggle, Get = () => get() ? "on" : "off", Set = t => set(t == "on"), IsKept = keep }, owner);

    [Conditional(Editor), Conditional(Development)]
    public static void Choice(string name, string[] choices, Func<int> get, Action<int> set, Object owner = null, bool keep = true) =>
        Add(new Entry { Name = name, Kind = Kind.Choice, Choices = choices, Get = () => choices[get()], Set = t => set(Mathf.Max(0, Array.IndexOf(choices, t))), IsKept = keep }, owner);

    [Conditional(Editor), Conditional(Development)]
    public static void Color(string name, Func<Color> get, Action<Color> set, Object owner = null, bool keep = true) =>
        Add(new Entry { Name = name, Kind = Kind.Color, Get = () => Write(get()), Set = t => set(ReadColor(t)), IsKept = keep }, owner);

    [Conditional(Editor), Conditional(Development)]
    public static void Button(string name, Action press, Object owner = null) => Add(new Entry { Name = name, Kind = Kind.Button, Press = press }, owner);

    // Only to read.
    [Conditional(Editor), Conditional(Development)]
    public static void Text(string name, Func<string> get, Object owner = null) => Add(new Entry { Name = name, Kind = Kind.Text, Get = get }, owner);

    // Words that hang above something. All with the same name go on and off together.
    [Conditional(Editor), Conditional(Development)]
    public static void Above(string name, Transform head, Func<string> words) => Add(new Mark { Name = name, At = head, Words = words });

    // The lines of a box that moves along with something.
    [Conditional(Editor), Conditional(Development)]
    public static void Box(string name, Transform at, Vector3 middle, Vector3 size) => Add(new Mark { Name = name, At = at, Middle = middle, Size = size });

    static void Add(Mark mark)
    {
        marks.RemoveAll(m => m.At == null);
        marks.Add(mark);
        if (entries.Exists(e => e.Name == mark.Name)) return;
        Toggle(mark.Name, () => shown.Contains(mark.Name), isOn =>
        {
            if (isOn) shown.Add(mark.Name);
            else shown.Remove(mark.Name);
            DevShow.Refresh();
        }, null, false);
    }

    public static bool HasShown => shown.Count > 0;
    public static IEnumerable<Mark> Shown => marks.Where(m => m.At != null && shown.Contains(m.Name));

    static void Add(Entry entry, Object owner)
    {
        if (entry.Name.IndexOf('/') < 1) throw new ArgumentException($"{entry.Name} has no tab.");
        (entry.Owner, entry.HasOwner) = (owner, !(owner is null));
        int at = entries.FindIndex(e => e.Name == entry.Name);
        if (at < 0) entries.Add(entry);
        else entries[at] = entry;
        Version++;
        if (entry.Set == null) return;
        // Only the first time: after that it can be a changed value that is read here.
        if (!defaults.ContainsKey(entry.Name)) defaults[entry.Name] = entry.Get();
        if (!entry.IsKept) passing.Add(entry.Name);
        if (!changes.TryGetValue(entry.Name, out string value)) return;
        // The code has taken it over.
        if (value == defaults[entry.Name])
        {
            changes.Remove(entry.Name);
            IsDirty = true;
        }
        else entry.Set(value);
    }

    public static void Drop(Object owner)
    {
        if (entries.RemoveAll(e => e.HasOwner && ReferenceEquals(e.Owner, owner)) > 0) Version++;
    }

    public static void Clean()
    {
        if (entries.RemoveAll(e => e.IsGone) > 0) Version++;
    }

    public static string Default(Entry entry) => defaults[entry.Name];

    public static void Change(Entry entry, string value)
    {
        entry.Set(value);
        string now = entry.Get();
        if (now == defaults[entry.Name]) changes.Remove(entry.Name);
        else changes[entry.Name] = now;
        IsDirty = true;
    }

    public static void Reset(Entry entry)
    {
        entry.Set(defaults[entry.Name]);
        changes.Remove(entry.Name);
        IsDirty = true;
    }

    // Also what is in the file and not in the game now.
    public static void ResetAll()
    {
        PutBack();
        changes.Clear();
        IsDirty = true;
    }

    // The editor keeps statics, the quality level and assets when the game stops, so at the end everything goes back.
    public static void PutBack()
    {
        for (int i = entries.Count - 1; i >= 0; i--)
            if (entries[i].Set != null && entries[i].IsChanged && !entries[i].IsGone) entries[i].Set(defaults[entries[i].Name]);
    }

    public static void Load(string file)
    {
        entries.Clear();
        marks.Clear();
        shown.Clear();
        passing.Clear();
        defaults.Clear();
        changes.Clear();
        was.Clear();
        (path, IsDirty) = (null, false);
        if (File.Exists(file))
            foreach (Line line in JsonUtility.FromJson<Paper>(File.ReadAllText(file)).Changed) (changes[line.Name], was[line.Name]) = (line.Value, line.Was);
        path = file;
    }

    // What the code said when the file was written, for values that are not in the game now.
    static readonly Dictionary<string, string> was = new Dictionary<string, string>();

    static string Was(string name) => defaults.TryGetValue(name, out string value) ? value : was[name];

    static IEnumerable<string> Kept => changes.Keys.Where(n => !passing.Contains(n)).OrderBy(n => n, StringComparer.Ordinal);

    public static void Save()
    {
        if (!IsDirty) return;
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(path, JsonUtility.ToJson(new Paper { Changed = Kept.Select(n => new Line { Name = n, Value = changes[n], Was = Was(n) }).ToList() }, true));
        IsDirty = false;
    }

    public static string Words() => string.Join("\n", Kept.Select(n => $"{n} = {changes[n]} (was {Was(n)})"));

    public static string Write(float value) => value.ToString("0.#####", CultureInfo.InvariantCulture);

    public static string Write(Color color) => "#" + ColorUtility.ToHtmlStringRGB(color);

    public static float Read(string text) => float.Parse(text, CultureInfo.InvariantCulture);

    public static Color ReadColor(string text) => ColorUtility.TryParseHtmlString(text, out Color color) ? color : throw new FormatException($"{text} is not a colour.");
}
