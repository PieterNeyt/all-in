using System;
using System.Collections.Generic;
using UnityEngine;

// What one of the two is doing in this moment. The counts only go up.
public struct NoteBody
{
    public float Speed, Forward; // metres per second, forward is below 0 when somebody walks backwards
    public float Turn, Up;
    public bool IsLow, InAir, IsAtFriend, IsAtHost;
    public int Rings, Jumps, Tugs, Opened, Shut, Spins, Nods, Shakes, Moves;
}

public struct NoteMoment
{
    public NoteBody Me, Friend;
    public float Apart;
    // From behind the friend this is 0, from in front 180. The other one is how far I turned away from them.
    public float BehindFriend, AwayFromFriend;
    // Since the paper came: how far I turned from where I looked then.
    public float Turned;
    public bool IsAlone, IsTied, IsHostHere, IsBellNear, IsDoorNear;
}

// One wish of the host. Exactly one of Hold, Count and Never is there, and the game can see all of them.
public class NoteTask
{
    public string Words;
    public float Seconds = 90f;
    public Func<NoteMoment, bool> Fits = _ => true;
    // Has to be so for this long without a break.
    public Func<NoteMoment, bool> Hold;
    public float For;
    // Has to go up this often.
    public Func<NoteMoment, int> Count;
    public int Times = 1;
    // May not happen until the time is over. The first seconds are for reading.
    public Func<NoteMoment, bool> Never;

    static bool HasPerson(NoteMoment m) => !m.IsAlone;

    public static readonly NoteTask[] All =
    {
        new NoteTask { Words = "Make your friend ring the bell. I will be grateful.", Fits = m => HasPerson(m) && m.IsBellNear, Count = m => m.Friend.Rings },
        new NoteTask { Words = "Ring the bell twice. Do not say why.", Fits = m => m.IsBellNear, Count = m => m.Me.Rings, Times = 2 },
        new NoteTask { Words = "Look at your friend for ten seconds. Do not explain.", Fits = m => m.Apart < 8f, Hold = m => m.Me.IsAtFriend, For = 10f },
        new NoteTask { Words = "Stand still for fifteen seconds. Somebody is counting.", Hold = m => m.Me.Speed < 0.1f, For = 15f },
        new NoteTask { Words = "Get your friend to jump. Twice would be lovely.", Fits = HasPerson, Count = m => m.Friend.Jumps, Times = 2 },
        new NoteTask { Words = "Do not jump for a minute. The floor is asleep.", Seconds = 60f, Never = m => m.Me.InAir },
        new NoteTask { Words = "Crouch next to your friend. Say nothing.", Hold = m => m.Me.IsLow && m.Apart < 1.7f, For = 4f },
        new NoteTask { Words = "Get your friend to crouch. Any reason will do.", Fits = m => HasPerson(m) && !m.Friend.IsLow, Hold = m => m.Friend.IsLow, For = 1f },
        new NoteTask { Words = "Look at the ceiling for five seconds. It likes that.", Hold = m => m.Me.Up > 50f, For = 5f },
        new NoteTask { Words = "Make your friend look at the ceiling. There is nothing there. Yet.", Fits = HasPerson, Hold = m => m.Friend.Up > 40f, For = 1.5f },
        new NoteTask { Words = "Turn around three times. Slowly or quickly. I am not strict.", Count = m => m.Me.Spins, Times = 3 },
        new NoteTask { Words = "Walk backwards for a while. I will watch the front.", Hold = m => m.Me.Forward < -0.8f, For = 2.5f },
        new NoteTask { Words = "Do not turn your back to your friend. Only for a minute.", Seconds = 60f, Fits = m => HasPerson(m) && m.Apart < 6f, Never = m => m.AwayFromFriend > 110f },
        new NoteTask { Words = "Stay right behind your friend. Until they notice.", Fits = m => m.Apart < 10f, Hold = m => m.BehindFriend < 55f && m.Apart < 3f && m.Apart > 0.5f, For = 10f },
        new NoteTask { Words = "Go and stand close. Closer than polite.", Hold = m => m.Apart < 0.8f, For = 4f },
        new NoteTask { Words = "Do not look at your friend for half a minute. You will see why.", Seconds = 36f, Fits = m => m.Apart < 8f, Never = m => m.Me.IsAtFriend },
        new NoteTask { Words = "Open a door. Somebody may want to come in.", Fits = m => m.IsDoorNear, Count = m => m.Me.Opened },
        new NoteTask { Words = "Shut a door. It has been cold in there for years.", Fits = m => m.IsDoorNear, Count = m => m.Me.Shut },
        new NoteTask { Words = "Tug the chain. Then look innocent.", Fits = m => m.IsTied, Count = m => m.Me.Tugs },
        new NoteTask { Words = "Let your friend pull the chain first. You may deserve it.", Fits = m => m.IsTied && HasPerson(m), Count = m => m.Friend.Tugs },
        new NoteTask { Words = "Leave the chain alone for a minute. It is tired.", Seconds = 60f, Fits = m => m.IsTied, Never = m => m.Me.Tugs > 0 },
        new NoteTask { Words = "Be in the air together. Once is enough.", Fits = HasPerson, Hold = m => m.Me.InAir && m.Friend.InAir, For = 0.05f },
        new NoteTask { Words = "Look at me, both of you. At the same time, please.", Fits = m => m.IsHostHere, Hold = m => m.Me.IsAtHost && m.Friend.IsAtHost, For = 2f },
        new NoteTask { Words = "Look away from me for ten seconds. I have to change something.", Fits = m => m.IsHostHere, Hold = m => !m.Me.IsAtHost, For = 10f },
        new NoteTask { Words = "Nod three times. I will know what it means.", Count = m => m.Me.Nods, Times = 3 },
        new NoteTask { Words = "Shake your head at your friend. Do not tell them about what.", Fits = m => m.Apart < 8f, Count = m => m.Me.Shakes, Times = 3 },
        new NoteTask { Words = "Go into another room and come back. Do not say what you saw.", Fits = m => m.IsDoorNear && !m.IsTied, Count = m => m.Me.Moves, Times = 2 },
        new NoteTask { Words = "Walk, for a minute. Running wakes him.", Seconds = 60f, Never = m => m.Me.Speed > 3f },
        new NoteTask { Words = "Get your friend to stand still for ten seconds. Do not say please.", Fits = m => HasPerson(m) && m.Friend.Speed > 0.5f, Hold = m => m.Friend.Speed < 0.1f, For = 10f },
        new NoteTask { Words = "Do not look behind you. Oh. Now you have to.", Hold = m => m.Turned > 140f, For = 0.4f },
        new NoteTask { Words = "Run to your friend. As if you had missed them.", Fits = m => m.Apart > 4f && !m.IsTied, Hold = m => m.Me.Forward > 3f && m.Apart < 2.5f, For = 0.1f },
        new NoteTask { Words = "Turn your back to your friend for eight seconds. Trust is lovely.", Fits = m => m.Apart < 5f, Hold = m => m.AwayFromFriend > 120f, For = 8f },
    };
}

public enum NoteEnd : byte { Open, Obeyed, Refused }

// The paper of one of the two.
[Serializable]
public class NoteSlip
{
    // Only goes up. 0: never got one.
    public int Number;
    public int Task;
    public NoteEnd End;
    // Which answer of the host, and what comes with it.
    public int Answer;
}

[Serializable]
public class NoteState
{
    public NoteSlip[] Slips = { new NoteSlip(), new NoteSlip() };
}

// Who gets a paper, what is on it, and whether it was done. No scene and no network, so it can be tried without Unity.
public class NoteRules
{
    public static float Soonest = 140f, Latest = 280f, Reading = 6f;

    public static readonly string[] Thanks =
    {
        "Thank you. I saw it. I see most things.", "How kind. There will be an extra egg.", "Well done. Do not tell the other one.", "You are my favourite. I said that to the last one too.", "Perfect. Your room will be a little warmer tonight.",
    };

    public static readonly string[] Pities =
    {
        "A pity. I had already told the others.", "You forgot. It is all right. I did not.", "No? Then I will ask somebody behind you.", "I understand. The last guest did not want to either.", "Never mind. It will be done tonight, by itself.",
    };

    public readonly NoteState Now;
    readonly System.Random chance;
    readonly List<int> left = new List<int>();
    NoteMoment start;
    // Whose paper is open, or -1.
    int holder = -1, last = -1, inARow;
    float untilNext, time, held;

    public NoteRules(NoteState now, int seed)
    {
        (Now, chance) = (now, new System.Random(seed));
        untilNext = Between(Soonest, Latest) * 0.7f;
    }

    public int Holder => holder;

    float Between(float a, float b) => a + (b - a) * (float)chance.NextDouble();

    // Seen from both. Quiet is when the story needs everybody. Gives whether a paper changed.
    public bool Step(NoteMoment first, NoteMoment second, int alone, bool isQuiet, float delta)
    {
        if (holder >= 0) return Check(holder == 0 ? first : second, delta);
        untilNext -= delta;
        if (untilNext > 0f || isQuiet) return false;
        // The computer cannot read.
        int whom = alone >= 0 ? alone : inARow >= 2 ? 1 - last : chance.Next(2);
        return Give(whom, whom == 0 ? first : second);
    }

    public bool Give(int whom, NoteMoment now)
    {
        if (left.Count == 0)
            for (int i = 0; i < NoteTask.All.Length; i++) left.Add(i);
        List<int> fits = left.FindAll(i => NoteTask.All[i].Fits(now));
        if (fits.Count == 0)
        {
            untilNext = 15f;
            return false;
        }
        int task = fits[chance.Next(fits.Count)];
        left.Remove(task);
        (inARow, last, holder) = (whom == last ? inARow + 1 : 1, whom, whom);
        (start, time, held) = (now, 0f, 0f);
        NoteSlip slip = Now.Slips[whom];
        (slip.Number, slip.Task, slip.End) = (slip.Number + 1, task, NoteEnd.Open);
        return true;
    }

    bool Check(NoteMoment now, float delta)
    {
        NoteTask task = NoteTask.All[Now.Slips[holder].Task];
        time += delta;
        now.Turned = Mathf.Abs(Mathf.DeltaAngle(start.Me.Turn, now.Me.Turn));
        now.Me = Since(now.Me, start.Me);
        now.Friend = Since(now.Friend, start.Friend);
        if (task.Never != null)
        {
            // What happened while reading does not count.
            if (time < Reading) start = Again(start, now);
            else if (task.Never(now)) return Close(NoteEnd.Refused);
            return time >= task.Seconds && Close(NoteEnd.Obeyed);
        }
        if (task.Hold != null)
        {
            held = task.Hold(now) ? held + delta : 0f;
            if (held >= task.For) return Close(NoteEnd.Obeyed);
        }
        else if (task.Count(now) >= task.Times) return Close(NoteEnd.Obeyed);
        return time >= task.Seconds && Close(NoteEnd.Refused);
    }

    static NoteBody Since(NoteBody now, NoteBody then)
    {
        now.Rings -= then.Rings;
        now.Jumps -= then.Jumps;
        now.Tugs -= then.Tugs;
        now.Opened -= then.Opened;
        now.Shut -= then.Shut;
        now.Spins -= then.Spins;
        now.Nods -= then.Nods;
        now.Shakes -= then.Shakes;
        now.Moves -= then.Moves;
        return now;
    }

    // Only the chain is counted in what may never happen.
    static NoteMoment Again(NoteMoment start, NoteMoment since)
    {
        start.Me.Tugs += since.Me.Tugs;
        return start;
    }

    bool Close(NoteEnd end)
    {
        NoteSlip slip = Now.Slips[holder];
        slip.End = end;
        slip.Answer = chance.Next(end == NoteEnd.Obeyed ? Thanks.Length : Pities.Length);
        holder = -1;
        untilNext = Between(Soonest, Latest);
        return true;
    }
}

// Counts jumps, turns, nods and head shakes from how a body moves.
public class NoteCounter
{
    const float NodSwing = 12f, ShakeSwing = 18f, Slow = 1.2f;

    // Counts how often something turns back far enough, within a short time.
    class Swing
    {
        float place, furthest, way, since;
        int turns;

        // There and back again is one.
        public int Times => (turns + 1) / 2;

        public void Go(float by, float most, float delta)
        {
            place += by;
            since += delta;
            if (way != 0f && since > Slow) (way, place, since, turns) = (0f, 0f, 0f, turns + turns % 2);
            if (way == 0f)
            {
                // Slowly looking somewhere else is not the beginning of anything.
                place = Mathf.MoveTowards(place, 0f, most * delta);
                if (Mathf.Abs(place) >= most) (way, furthest, since) = (Mathf.Sign(place), place, 0f);
            }
            else if ((place - furthest) * way > 0f) furthest = place;
            else if ((furthest - place) * way >= most) (way, furthest, since, turns) = (-way, place, 0f, turns + 1);
        }
    }

    readonly Swing nod = new Swing(), shake = new Swing();
    float turned, lastTurn, lastUp;
    int jumps, spins, moves, room = -1;
    bool wasInAir, isBegun;

    public void Go(ref NoteBody body, int nowRoom, float delta)
    {
        if (!isBegun) (lastTurn, lastUp, isBegun) = (body.Turn, body.Up, true);
        float by = Mathf.DeltaAngle(lastTurn, body.Turn), up = body.Up - lastUp;
        (lastTurn, lastUp) = (body.Turn, body.Up);
        turned += by;
        if (Mathf.Abs(turned) >= 350f) (spins, turned) = (spins + 1, 0f);
        // Whoever walks around does not turn around.
        turned = Mathf.MoveTowards(turned, 0f, 12f * delta);
        nod.Go(up, NodSwing, delta);
        shake.Go(by, ShakeSwing, delta);
        if (body.InAir && !wasInAir) jumps++;
        wasInAir = body.InAir;
        if (nowRoom >= 0 && nowRoom != room)
        {
            if (room >= 0) moves++;
            room = nowRoom;
        }
        (body.Jumps, body.Spins, body.Nods, body.Shakes, body.Moves) = (jumps, spins, nod.Times, shake.Times, moves);
    }
}
