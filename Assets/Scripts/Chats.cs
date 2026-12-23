using System;
using System.Collections.Generic;

// What the friends and the host say to each other in the walls about what the two just did. Each once in an evening, and what comes too late is not said.
public class Chats
{
    struct Wish
    {
        public string Group;
        public int Room;
        public float From, Until;
    }

    const int Anywhere = -1;
    // The place in this list is the bit in Chatted, so new ones come at the end.
    static readonly string[] All =
    {
        "room0", "room2", "room3", "room4", "room5", "room6", "room8", "room9", "room11",
        "solved1", "solved2", "solved3", "failed1", "failed2", "slow1", "slow2", "loud", "slam", "carried",
    };

    readonly CastleState state;
    readonly List<Wish> wishes = new List<Wish>();

    public Chats(CastleState state) => this.state = state;

    static int BitOf(string group) => 1 << Array.IndexOf(All, group);

    public bool IsSaid(string group) => (state.Chatted & BitOf(group)) != 0;

    // Not every room has something.
    public void Enter(int room, float now)
    {
        if (Array.IndexOf(All, "room" + room) >= 0) Ask("room" + room, now, 1.5f, 12f, room);
    }

    // From so many seconds later, and then no longer than this.
    public void Ask(string group, float now, float late, float patience, int room = Anywhere)
    {
        wishes.RemoveAll(w => now > w.Until);
        if (IsSaid(group) || wishes.Exists(w => w.Group == group)) return;
        wishes.Add(new Wish { Group = group, Room = room, From = now + late, Until = now + late + patience });
    }

    // What is said now, in this room, or null.
    public string Next(float now, int room)
    {
        wishes.RemoveAll(w => now > w.Until || w.Room != Anywhere && w.Room != room);
        int next = wishes.FindIndex(w => now >= w.From);
        if (next < 0) return null;
        string group = wishes[next].Group;
        wishes.RemoveAt(next);
        state.Chatted |= BitOf(group);
        return group;
    }
}
