using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;

// How far somebody has come, and what has to be remembered on the way. Each part is a scene. With two only the host remembers.
public static class Chapters
{
    const string ReachedKey = "Chapter reached", NowKey = "Chapter now", CarriedKey = "Carried into ", KeptKey = "Kept";

    public static readonly (string name, string scene)[] All =
    {
        ("THE ARRIVAL", "Start"), ("THE HALL", "Hall"), ("THE CASTLE", "Castle"), ("DINNER", "Dinner"), ("THE CELLAR", "Cellar"), ("BELOW", "Below"), ("THE WAY OUT", "Escape"), ("HOME", "Home"),
    };

    static string before;
    static bool isGoingOn;

    // The furthest ever.
    public static int Reached => PlayerPrefs.GetInt(ReachedKey, 0);
    // Where this night is. 0: there is no night to go on with.
    public static int Now => PlayerPrefs.GetInt(NowKey, 0);
    // The scene that was chosen in the menu.
    public static string Next { get; private set; } = All[0].scene;

    public static int IndexOf(string scene) => Array.FindIndex(All, c => c.scene == scene);

    // Everything is as it was when this part began.
    public static void Choose(int part)
    {
        (Next, isGoingOn) = (All[part].scene, false);
        Unpack(PlayerPrefs.GetString(CarriedKey + Next, ""));
        PrivateNotes.GoBack(Next);
    }

    // The part of this night, and in it as far as it was kept.
    public static void Continue()
    {
        // The papers of tonight count, also those of the part that goes on.
        string papers = PrivateNotes.Kept;
        Choose(Now);
        PrivateNotes.Kept = papers;
        isGoingOn = true;
    }

    // What a part wants to have back after Continue. Only the part of this night has something.
    public static void Keep(string words)
    {
        PlayerPrefs.SetString(KeptKey, words);
        PlayerPrefs.Save();
    }

    // For the Awake of that part. Nothing: it begins at its beginning.
    public static string Kept => isGoingOn ? PlayerPrefs.GetString(KeptKey, "") : "";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Begin()
    {
        (before, isGoingOn) = ("", false);
        SceneManager.sceneLoaded -= Enter;
        SceneManager.sceneLoaded += Enter;
    }

    // Before the first Start in the new scene.
    static void Enter(Scene scene, LoadSceneMode _)
    {
        if (Passage.IsPassingBy) return;
        // The night is over.
        if (scene.name == Session.Menu && before == All[All.Length - 1].scene) PlayerPrefs.SetInt(NowKey, 0);
        before = scene.name;
        int part = IndexOf(scene.name);
        if (part < 1 || !Session.Decides) return;
        if (!isGoingOn)
        {
            PlayerPrefs.DeleteKey(KeptKey);
            PrivateNotes.Remember(scene.name);
        }
        isGoingOn = false;
        PlayerPrefs.SetInt(NowKey, part);
        PlayerPrefs.SetInt(ReachedKey, Mathf.Max(part, Reached));
        PlayerPrefs.SetString(CarriedKey + scene.name, Pack());
        PlayerPrefs.Save();
        if (NetWorld.Now != null) NetWorld.Now.Carry(Pack());
    }

    static FieldInfo[] Facts => typeof(Carried).GetFields(BindingFlags.Public | BindingFlags.Static);

    // The names of what is true.
    static string Pack() => string.Join(",", Facts.Where(f => (bool)f.GetValue(null)).Select(f => f.Name));

    public static void Unpack(string words)
    {
        string[] names = words.Split(',');
        foreach (FieldInfo fact in Facts) fact.SetValue(null, names.Contains(fact.Name));
    }
}
