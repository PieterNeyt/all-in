using System;
using UnityEngine;

// Nothing to ask: only whoever decides changes it.
[Serializable]
public struct FateAsk { }

// Keeps the fate of the evening the same on both computers and on the disk. Outlives the scenes, as the private notes do.
public class FateLine : Post<Fate, FateAsk>
{
    const string KeptKey = "Fate", IntoKey = "Fate into ";

    public static FateLine Now { get; private set; }

    protected override string Line => "fate";

    // Before the first scene, because its first Awake may already ask.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Make()
    {
        Now = new GameObject("Fate").AddComponent<FateLine>();
        DontDestroyOnLoad(Now.gameObject);
        Kept = Kept;
    }

    static Fate NewNight() => new Fate { Copied = UnityEngine.Random.Range(0, 2) };

    // ---- What is kept, see Chapters

    public static string Kept
    {
        get => PlayerPrefs.GetString(KeptKey, "");
        set => Now.Begin(value == "" ? NewNight() : JsonUtility.FromJson<Fate>(value));
    }

    // A part begins: from here it can be played again. In the hall a new night begins.
    public static void Remember(string scene)
    {
        if (scene == "Hall") Now.Begin(NewNight());
        PlayerPrefs.SetString(IntoKey + scene, Kept);
    }

    // This part was chosen in the menu.
    public static void GoBack(string scene) => Kept = PlayerPrefs.GetString(IntoKey + scene, "");

    // ---- Only where it is decided

    void Begin(Fate fate)
    {
        State = fate;
        Mark();
    }

    public void Change(Action<Fate> how)
    {
        if (!Decides) throw new InvalidOperationException("Only the computer that decides changes the fate of the evening.");
        how(State);
        Mark();
    }

    void Mark()
    {
        PlayerPrefs.SetString(KeptKey, JsonUtility.ToJson(State));
        Changed();
    }

    protected override void Judge(FateAsk ask, int body) { }

    void Start()
    {
        Tune.Text("Fate/Tonight", () => JsonUtility.ToJson(State), this);
        Tune.Button("Fate/The Copy is the other friend", () => Change(f => f.Copied = 1 - f.Copied), this);
        Tune.Button("Fate/The Copy was let in", () => Change(f => (f.KnockHeard, f.KnockWasReal, f.KnockOpened) = (true, false, true)), this);
        Tune.Button("Fate/The real friend was left outside", () => Change(f => (f.KnockHeard, f.KnockWasReal, f.KnockOpened) = (true, true, false)), this);
        Tune.Button("Fate/A new night", () => Begin(NewNight()), this);
    }
}
