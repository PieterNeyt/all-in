using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class LogLine
{
    public int Night;
    public string Name, Colour, Text;
    // Of use: it also stands on top.
    public bool IsPinned;
}

// Everything that was said to be read below the picture, with who said it and in which night. The key for it opens LogPage. Everybody has one of his own; that of the host is kept with the game.
public class Logbook : MonoBehaviour, IKept
{
    // More of them nobody reads back.
    const int Most = 200;

    [Serializable]
    class Pages
    {
        public List<LogLine> All = new List<LogLine>();
    }

    public static Logbook Now { get; private set; }

    Pages pages = new Pages();

    public List<LogLine> All => pages.All;

    void Awake() => Now = this;
    void OnDestroy() => Now = null;

    public string KeptName => "Logbook";
    public string Keep() => JsonUtility.ToJson(pages);
    public void GiveBack(string words) => pages = JsonUtility.FromJson<Pages>(words);

    public void Add(string name, string colour, string text, bool isPinned)
    {
        All.Add(new LogLine { Night = Night.Now.State.Number, Name = name, Colour = colour, Text = text, IsPinned = isPinned });
        if (All.Count > Most) All.RemoveAt(0);
    }

    void Update()
    {
        if (Keys.Down(Do.Log) && Crew.Now.IsIn && Crew.Now.Mine.HasControl && !LogPage.IsOver) LogPage.Open();
    }
}
