using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public class LockWork
{
    // The door where somebody is at it, seen from the side where he stands; Body is -1 when nobody is.
    public int Room, Port, Body = -1;
    public float Done;
}

[Serializable]
public class LocksState
{
    // In the order of Locks.All.
    public LockWork[] Works = { new LockWork(), new LockWork(), new LockWork() };
}

[Serializable]
public struct LockAsk
{
    public int Room, Port;
}

// Owner: gerald. The three locks: a seal that wants to be read, metal that wants to be burnt and planks that want to be broken. A lock belongs to a room, so it hangs on every door to it.
public class Locks : Post<LocksState, LockAsk>
{
    public readonly struct Kind
    {
        public readonly int Room;
        public readonly Good Tool;
        public readonly float Seconds, Heard;
        // One click, or the key has to stay down.
        public readonly bool IsClick;
        public readonly string Does, Is;
        public Kind(int room, Good tool, float seconds, float heard, bool isClick, string does, string isNow) => (Room, Tool, Seconds, Heard, IsClick, Does, Is) = (room, tool, seconds, heard, isClick, does, isNow);
    }

    public static readonly Kind[] All =
    {
        new Kind(3, Good.Spell, 3.5f, 0f, true, "Read it aloud", "Sealed. It wants to hear the right words"),
        new Kind(5, Good.Welder, 4f, 12f, false, "Burn it open", "Welded shut. It takes a welder"),
        new Kind(12, Good.Crowbar, 5f, 12f, false, "Break the planks", "Boarded up. It takes a crowbar"),
    };

    // The key comes back every 0.4 s while it is held; a slow line gets a little more.
    const float LetsGo = 1.4f, Reach = 3f;

    public static Locks Now { get; private set; }

    readonly float[] last = new float[3];

    protected override string Line => "locks";

    void Awake() => Now = this;

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    // 0 for what opens no room.
    public static int RoomOf(Good tool) => Array.Find(All, k => k.Tool == tool).Room;
    // -1 when there is no lock on that door, or not any more.
    public static int KindOn(int room, int port)
    {
        int behind = House.Now.Behind(room, port, out _), which = Array.FindIndex(All, k => k.Room == behind);
        return which < 0 || Night.Now.IsOpened(behind) ? -1 : which;
    }

    public void Work(int room, int port) => Ask(new LockAsk { Room = room, Port = port });

    protected override void Judge(LockAsk ask, int body)
    {
        int which = KindOn(ask.Room, ask.Port);
        if (which < 0 || !CanWork(which, ask.Room, ask.Port, body)) return;
        LockWork work = State.Works[which];
        if (work.Body >= 0 && work.Body != body) return;
        last[which] = Time.time;
        if (work.Body == body) return;
        (work.Room, work.Port, work.Body, work.Done) = (ask.Room, ask.Port, body, 0f);
        if (All[which].Heard > 0f) Hunter.Now.Noise(Crew.Now.At(body), All[which].Heard);
        Changed();
    }

    static bool CanWork(int which, int room, int port, int body)
    {
        RoomSpot at = Crew.Now.At(body);
        return Bags.Now.Held(body) == All[which].Tool && !Night.Now.IsTied(body) && at.Room == room && Vector3.Distance(at.At, House.Now.PortOf(room, port).At) < Reach;
    }

    protected override void Update()
    {
        base.Update();
        for (int i = 0; i < All.Length; i++)
        {
            LockWork work = State.Works[i];
            if (work.Body < 0) continue;
            work.Done += Time.deltaTime;
            if (!Decides) continue;
            bool isGone = !Crew.Now.IsPlaying(work.Body) || !CanWork(i, work.Room, work.Port, work.Body) || !All[i].IsClick && Time.time - last[i] > LetsGo;
            if (!isGone && work.Done < All[i].Seconds) continue;
            if (!isGone)
            {
                Bags.Now.Spend(work.Body);
                Night.Now.Unlock(All[i].Room);
            }
            work.Body = -1;
            Changed();
        }
    }
}
