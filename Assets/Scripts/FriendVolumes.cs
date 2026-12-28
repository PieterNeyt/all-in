using System.Collections.Generic;

// How loud you want to hear each friend, only on this computer. Remembered by who is behind the computer, not by the character they play.
public static class FriendVolumes
{
    static readonly Dictionary<string, Setting> known = new Dictionary<string, Setting>();

    public static Setting Of(NetPlayer who)
    {
        string person = who.Person;
        if (!known.TryGetValue(person, out Setting volume)) known.Add(person, volume = new Setting("Voice of " + person, 0, 200, 10, 100, v => v + "%"));
        return volume;
    }
}
