using System;
using System.Collections.Generic;
using UnityEngine;

public enum Chapter { Arrival, Welcome, Upstairs, FriendsRoom, Bedroom, Tied, End }

// From Sit on it is where he watches from, see HostPoses.
public enum Gesture : byte { Folded, Point, Tie, Sit, SitOwn, Lean, PeepLeft, PeepRight, Hands, Lie, Soak, Back }

// What a guest can do that the host has something to say about. Each only once.
public enum Act { RangBell, TriedDoor, Crouched, LookedUnderBed }

// Everything that is different between two moments of the story, except the doors: those send themselves. The network host decides it, everybody else gets a copy.
public struct StoryState
{
    public Chapter Chapter;
    // How far a part after the first one is; every part counts for itself.
    public int Step;
    // The place of a line in the file. The mouth can stop before the line is over.
    public int Line, Variant;
    public float MouthStops;
    // These counts only go up; every machine shows what is new since last time.
    public int Spoken, Blinks, Tugs, Jumps;
    // HeardAt counts while HasHeard: he turned his head to where somebody was loud.
    public Vector3 HostAt, PointsAt, HeardAt;
    public float HostTurn;
    public Gesture Gesture;
    public bool IsHostHere, IsHostWalking, HasHeard, IsHushed, AreFriendsShutIn, AreFriendsBanging, IsHeld, IsTied;
    // He threw the door open, and then he runs away backwards.
    public bool IsDoorFlung, IsHostRunning;
    // Who is brought to the others now, one bit for every place in Players. They stand beside each other around FetchAt.
    public int Fetched;
    public Vector3 FetchAt;
    public float FetchTurn;
}

// What the story asks of a friend that is played by the computer. Only called on the machine that decides.
public interface INpc
{
    Speaker Who { get; }
    Transform Body { get; }
    // Walks along behind somebody, not in the way. Null: does what it likes.
    void Follow(Transform whom);
    // Walks there and stays. Must always get there, if need be while nobody looks.
    void GoInto(Vector3 place);
    // Walks there, turns the way the spot faces and does this for so long. Stays until it is sent somewhere else.
    void Perform(Transform spot, NpcAct act, float seconds);
    // Is somewhere else at once, only for testing.
    void Put(Vector3 place, float turn);
}

// Where the parts of the game meet. The happenings are heard on every machine, so sound and picture can hang on them.
public static class StoryLinks
{
    // The friends of the computer put themselves in here while they exist.
    public static readonly List<INpc> Friends = new List<INpc>();

    public static event Action<Chapter> Began;
    // The story starts a line: everybody else is quiet now.
    public static event Action<Speaker> Spoke;
    // A friend says something in between; only for the subtitle. The number is the variant.
    public static event Action<Lines.Entry, int> Chatted;
    public static event Action Ended;
    // Goes the other way: only the machine that decides listens.
    public static event Action<Act> Done;

    // One voice at a time: the story waits until a friend is done.
    public static float ChatsUntil { get; private set; }

    public static void Begin(Chapter chapter) => Began?.Invoke(chapter);
    public static void Speak(Speaker who) => Spoke?.Invoke(who);
    public static void Chat(Lines.Entry entry, int variant)
    {
        ChatsUntil = Time.time + entry.Say(variant).Shown + Teller.Breath;
        Chatted?.Invoke(entry, variant);
    }

    public static void End() => Ended?.Invoke();
    public static void Did(Act act) => Done?.Invoke(act);

    // The editor can keep statics between two games.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear()
    {
        Friends.Clear();
        (Began, Spoke, Chatted, Ended, Done) = (null, null, null, null, null);
        ChatsUntil = 0f;
    }
}
