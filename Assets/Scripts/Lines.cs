using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Everything that is said in the game, from Assets/Resources/lines.json and one file for every later part in Assets/Resources/Parts. The words are the plan, the voices only babble along.
public static class Lines
{
    [Serializable]
    public class Entry
    {
        public string id, speaker, scene, trigger, text;
        // Only of Gerald: what he does with it (Mime), and the id of what he adds after a silence.
        public string act, then;
        public string[] variants;

        public Speaker Who => (Speaker)Enum.Parse(typeof(Speaker), speaker);
        // The id is a group and a number: welcome.3
        public string Group => id.Substring(0, id.LastIndexOf('.'));
        public int Ways => 1 + (variants == null ? 0 : variants.Length);
        public Line Say(int variant) => new Line { Who = Who, IsRead = true, Text = variant == 0 ? text : variants[variant - 1] };
        // Below a Resources folder.
        public string Clip(int variant) => $"Voices/{id} {variant}";
    }

    [Serializable]
    class Book
    {
        public Entry[] lines;
    }

    static Entry[] all;

    public static Entry[] All => all ??= Read(Resources.Load<TextAsset>("lines").text).Concat(Resources.LoadAll<TextAsset>("Parts").OrderBy(p => p.name, StringComparer.Ordinal).SelectMany(p => Read(p.text))).ToArray();

    public static Entry[] Read(string json) => JsonUtility.FromJson<Book>(json).lines;

    // All of these give places in All, because a place is small enough to send to the others.
    public static int ById(string id) => Where($"id '{id}'", e => e.id == id)[0];

    public static List<int> ByGroup(string group) => Where($"group '{group}'", e => e.Group == group);

    public static List<int> ByTrigger(string trigger) => Where($"trigger '{trigger}'", e => e.trigger == trigger);

    // In the order of the file.
    static List<int> Where(string what, Predicate<Entry> isRight)
    {
        var found = new List<int>();
        for (int i = 0; i < All.Length; i++) if (isRight(All[i])) found.Add(i);
        if (found.Count == 0) throw new KeyNotFoundException($"No line in lines.json with {what}");
        return found;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => all = null;
}
