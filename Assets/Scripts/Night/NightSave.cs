using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The night that was kept on this computer. With more players only the one of the host counts.
public static class NightSave
{
    [Serializable]
    public class Game
    {
        public int Number, Money, Opened, Dead;
        public uint GeraldSeed;
        public bool HasTurned;
        public string[] Names, Words;

        public void GiveTo(NightRules rules) => rules.GoOn(Number, Money, Opened | Night.Now.Free, GeraldSeed, Dead);
    }

    // The scene that castle builds.
    public const string Scene = "Night";
    const string Key = "Night kept";

    // Chosen in the menu.
    public static bool IsGoingOn { get; private set; }
    public static bool Has => PlayerPrefs.HasKey(Key);
    public static Game Kept => JsonUtility.FromJson<Game>(PlayerPrefs.GetString(Key));

    // What was kept is only gone when the new game keeps something itself.
    public static void Choose(bool goOn) => IsGoingOn = goOn;

    static IEnumerable<IKept> Things => UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include).OfType<IKept>();

    public static void Keep(NightState state)
    {
        IKept[] things = Things.ToArray();
        var game = new Game { Number = state.Number, Money = state.Money, Opened = state.Opened, Dead = state.Dead, GeraldSeed = state.GeraldSeed, HasTurned = state.HasTurned, Names = things.Select(t => t.KeptName).ToArray(), Words = things.Select(t => t.Keep()).ToArray() };
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(game));
        PlayerPrefs.Save();
    }

    // They got out.
    public static void Drop()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }

    public static void GiveBack()
    {
        Game kept = Kept;
        foreach (IKept thing in Things)
        {
            int i = Array.IndexOf(kept.Names, thing.KeptName);
            if (i >= 0) thing.GiveBack(kept.Words[i]);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => IsGoingOn = false;
}
