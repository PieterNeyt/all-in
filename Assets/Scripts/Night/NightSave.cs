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
        public int Number, Money, Dead;
        public uint GameSeed;
        // Rooms by name, because a later version has others.
        public string[] Opened, Stays;
        public KeptRoom[] Since;
        public KeptMeeting[] Met;
        public bool HasTurned, HasEnteredThrone, HasGluttonHad;
        public string[] Names, Words;

        // What has no lock any more in this version is open.
        public void GiveTo(NightRules rules)
        {
            bool[] opened = NightRooms.Of(Opened), free = NightRooms.Free;
            for (int i = 0; i < opened.Length; i++) opened[i] |= free[i];
            var since = new int[NightRing.Most];
            foreach (KeptRoom room in Since) if (NightRooms.Has(room.Name)) since[NightRooms.NumberOf(room.Name)] = room.Night;
            int[] met = Met.Where(m => NightRooms.Has(m.One) && NightRooms.Has(m.Other)).SelectMany(m => new[] { m.Night, NightRooms.NumberOf(m.One), NightRooms.NumberOf(m.Other) }).ToArray();
            rules.GoOn(Number, Money, opened, GameSeed, met, since, NightRooms.Of(Stays), Dead, HasEnteredThrone);
        }
    }

    [Serializable]
    public struct KeptRoom
    {
        public string Name;
        public int Night;
    }

    // Two rooms that hung together in that night.
    [Serializable]
    public struct KeptMeeting
    {
        public int Night;
        public string One, Other;
    }

    // The scene that castle builds.
    public const string Scene = "Night";
    const string Key = "Night kept by name";

    // Chosen in the menu.
    public static bool IsGoingOn { get; private set; }
    public static bool Has => PlayerPrefs.HasKey(Key);
    public static Game Kept => JsonUtility.FromJson<Game>(PlayerPrefs.GetString(Key));

    // What was kept is only gone when the new game keeps something itself.
    public static void Choose(bool goOn) => IsGoingOn = goOn;

    static IEnumerable<IKept> Things => UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Include).OfType<IKept>();

    // Stays: the rooms that may not go away now. At home the next night is dealt already, and it is kept as it was before that, so that the same one is dealt again.
    public static void Keep(NightState state, bool[] stays)
    {
        bool isDealt = state.Phase == NightPhase.Home;
        int[] since = isDealt ? state.Before : state.Since;
        IKept[] things = Things.ToArray();
        var game = new Game { Number = state.Number, Money = state.Money, Opened = NightRooms.NamesOf(state.Opened), Dead = state.Dead, GameSeed = state.GameSeed, Stays = NightRooms.NamesOf(isDealt ? state.Stays : stays),
            Since = since.Select((night, room) => new KeptRoom { Name = NightRooms.All[room].Name, Night = night }).ToArray(),
            Met = Enumerable.Range(0, state.Met.Length / 3).Select(i => new KeptMeeting { Night = state.Met[i * 3], One = NightRooms.All[state.Met[i * 3 + 1]].Name, Other = NightRooms.All[state.Met[i * 3 + 2]].Name }).ToArray(),
            HasTurned = state.HasTurned, HasEnteredThrone = state.HasEnteredThrone, HasGluttonHad = state.HasGluttonHad, Names = things.Select(t => t.KeptName).ToArray(), Words = things.Select(t => t.Keep()).ToArray() };
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(game));
        PlayerPrefs.Save();
    }

    // What is gambled away stays away for whoever goes on with this game later. Only changes a night that was kept already; gives what the purse there really changed.
    public static int Amend(uint gameSeed, int coins, string name, string words)
    {
        if (!Has || Kept is not Game game || game.GameSeed != gameSeed) return 0;
        int before = game.Money, i = Array.IndexOf(game.Names, name);
        game.Money = Math.Max(0, before + coins);
        if (i >= 0) game.Words[i] = words;
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(game));
        PlayerPrefs.Save();
        return game.Money - before;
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
