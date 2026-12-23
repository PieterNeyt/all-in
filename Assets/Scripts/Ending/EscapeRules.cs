using System;

public enum EscapeStep { Frames, LastDoor, Yard, Breakfast, Morning, Away }

public enum EscapeWish : byte { TakeCamera, Browse, Flash, Shoot, Slide, Pass, Sandwich, Hold, LetGo, Wave, Sit, Stand }

// What somebody can hold on to, for as long as the key is down.
public enum EscapeGrip { None, WheelRight, WheelLeft, Gate }

// What the computer does when it plays the other body.
public enum EscapeErrand { Follow, Slide, Pass, Wheel, Gate, Sit }

[Serializable]
public struct EscapeAsk
{
    public EscapeWish What;
    public int Which;
}

// Everything both computers must know. Lists count the bodies: 0 and 1.
[Serializable]
public class EscapeState
{
    public EscapeStep Step;
    public int Holder = -1, Photo, Flashes;
    public bool HasSeenLast, HasShotPip;
    public bool[] Bolts = new bool[2]; // high, low
    public int Passing = -1;
    public bool[] IsOut = new bool[2];
    public bool HasSandwich;
    public EscapeGrip[] Grips = new EscapeGrip[2];
    public float Wheel, Gate; // 0 to 1
    public int[] Waves = new int[2];
    public int[] Seats = { -1, -1 };
    public int HostWave; // 0 no, 1 one hand, 2 looks at it, 3 the other
    public bool IsHostShown, IsOver;

    public bool IsGateOpen => Gate >= 1f;
}

// The way out, without Unity. Every answer says whether something changed.
public class EscapeRules
{
    public const int Photos = 6, HighBolt = 0, LowBolt = 1;
    public const float PassTime = 3.4f;
    public static float WheelTime = 5f, WheelFalls = 4f, GateStrong = 5f, GateWeak = 8f, GateFalls = 14f;

    public readonly EscapeState State;
    readonly int strong; // the body that is
    float passed;

    public EscapeRules(EscapeState state, int strong) => (State, this.strong) = (state, strong);

    int Album => State.HasShotPip ? Photos + 1 : Photos;

    bool IsBusy(int body) => State.Passing == body || State.Seats[body] >= 0 || State.Grips[body] != EscapeGrip.None;

    public bool Judge(EscapeAsk ask, int body)
    {
        switch (ask.What)
        {
            case EscapeWish.TakeCamera: return TakeCamera(body);
            case EscapeWish.Browse: return Browse(body, ask.Which);
            case EscapeWish.Flash: return Flash(body);
            case EscapeWish.Shoot: return Shoot(body);
            case EscapeWish.Slide: return Slide(body, ask.Which);
            case EscapeWish.Pass: return Pass(body);
            case EscapeWish.Sandwich: return Sandwich(body);
            case EscapeWish.Hold: return Hold(body, (EscapeGrip)ask.Which);
            case EscapeWish.LetGo: return LetGo(body);
            case EscapeWish.Wave: return Wave(body);
            case EscapeWish.Sit: return Sit(body, ask.Which);
            case EscapeWish.Stand: return Stand(body);
            default: throw new ArgumentException("Unknown wish " + ask.What);
        }
    }

    // It can go from hand to hand, but never lies down again, so it cannot get lost.
    bool TakeCamera(int body)
    {
        if (State.Holder == body || State.Step >= EscapeStep.Breakfast) return false;
        State.Holder = body;
        return true;
    }

    bool Browse(int body, int way)
    {
        int next = Math.Max(0, Math.Min(Album - 1, State.Photo + Math.Sign(way)));
        if (State.Holder != body || next == State.Photo) return false;
        State.Photo = next;
        State.HasSeenLast |= next == Photos - 1;
        return true;
    }

    bool Flash(int body)
    {
        if (State.Holder != body) return false;
        State.Flashes++;
        return true;
    }

    // With the painting in front of the lens.
    bool Shoot(int body)
    {
        if (!Flash(body)) return false;
        State.HasShotPip = true;
        State.Photo = Photos;
        return true;
    }

    // On the floor it goes off by itself.
    public bool FlashAlone()
    {
        if (State.Holder >= 0 || State.Step != EscapeStep.Frames) return false;
        State.Flashes++;
        return true;
    }

    // The high one is for who is tall, the low one is rusted and needs somebody strong.
    public bool CanSlide(int body, int bolt) => !State.Bolts[bolt] && (bolt == LowBolt) == (body == strong);

    bool Slide(int body, int bolt)
    {
        if (!CanSlide(body, bolt)) return false;
        State.Bolts[bolt] = true;
        if (State.Bolts[0] && State.Bolts[1] && State.Step == EscapeStep.Frames) State.Step = EscapeStep.LastDoor;
        return true;
    }

    public bool CanPass(int body) => State.Passing < 0 && !IsBusy(body) && (State.Step == EscapeStep.LastDoor || State.Step == EscapeStep.Yard);

    bool Pass(int body)
    {
        if (!CanPass(body)) return false;
        (State.Passing, passed) = (body, 0f);
        return true;
    }

    bool Sandwich(int body)
    {
        if (body == strong || State.HasSandwich) return false;
        return State.HasSandwich = true;
    }

    bool Hold(int body, EscapeGrip grip)
    {
        if (IsBusy(body) || State.Step != EscapeStep.Yard || State.IsGateOpen || !State.IsOut[body] || grip == EscapeGrip.None) return false;
        EscapeGrip other = State.Grips[1 - body];
        if (other != EscapeGrip.None && (other == EscapeGrip.Gate) == (grip == EscapeGrip.Gate)) return false;
        State.Grips[body] = grip;
        return true;
    }

    bool LetGo(int body)
    {
        if (State.Grips[body] == EscapeGrip.None) return false;
        State.Grips[body] = EscapeGrip.None;
        return true;
    }

    bool Wave(int body)
    {
        if (State.Step != EscapeStep.Yard) return false;
        State.Waves[body]++;
        return true;
    }

    // Everybody has a place in the van; at the table it does not matter which of the two.
    public bool CanSit(int body, int seat)
    {
        if (State.Passing == body || State.Seats[body] >= 0 || State.Seats[1 - body] == seat) return false;
        return State.Step == EscapeStep.Breakfast || State.Step == EscapeStep.Yard && State.IsGateOpen && State.IsOut[body] && seat == body;
    }

    bool Sit(int body, int seat)
    {
        if (!CanSit(body, seat)) return false;
        State.Seats[body] = seat;
        if (State.Seats[1 - body] >= 0) State.Step = State.Step == EscapeStep.Breakfast ? EscapeStep.Morning : EscapeStep.Away;
        return true;
    }

    // Until the other one sits too.
    bool Stand(int body)
    {
        if (State.Seats[body] < 0 || State.Step == EscapeStep.Morning || State.Step == EscapeStep.Away) return false;
        State.Seats[body] = -1;
        return true;
    }

    // Both stand before the door of the castle and it is open.
    public bool GoBackIn()
    {
        if (State.Step != EscapeStep.Yard || !State.IsGateOpen || !State.IsOut[0] || !State.IsOut[1] || State.Seats[0] >= 0 || State.Seats[1] >= 0 || State.Passing >= 0) return false;
        State.Step = EscapeStep.Breakfast;
        return true;
    }

    public bool Tick(float delta)
    {
        bool isChanged = false;
        if (State.Passing >= 0)
        {
            passed += delta;
            if (passed >= PassTime)
            {
                State.IsOut[State.Passing] = !State.IsOut[State.Passing];
                State.Passing = -1;
                if (State.Step == EscapeStep.LastDoor && State.IsOut[0] && State.IsOut[1]) State.Step = EscapeStep.Yard;
                isChanged = true;
            }
        }
        if (State.Step != EscapeStep.Yard || State.IsGateOpen) return isChanged;

        (float wheel, float gate) = (State.Wheel, State.Gate);
        bool isTurned = Array.IndexOf(State.Grips, EscapeGrip.WheelRight) >= 0;
        int pusher = Array.IndexOf(State.Grips, EscapeGrip.Gate);
        State.Wheel = Between(wheel + (isTurned ? delta / WheelTime : -delta / WheelFalls));
        if (State.Wheel >= 1f && pusher >= 0) State.Gate = Between(gate + delta / (pusher == strong ? GateStrong : GateWeak));
        else State.Gate = Between(gate - delta / GateFalls);
        // Once it is open it stays open.
        if (State.IsGateOpen) (State.Grips[0], State.Grips[1], State.Wheel) = (EscapeGrip.None, EscapeGrip.None, 1f);
        return isChanged || wheel != State.Wheel || gate != State.Gate;
    }

    static float Between(float value) => Math.Max(0f, Math.Min(1f, value));

    // This body is now somebody else's: what it was holding falls out of its hands.
    public bool Changes(int body) => LetGo(body);

    // Only when nobody sits behind this body. It never does the first half of something, only the second.
    public EscapeErrand For(int body)
    {
        int leader = 1 - body, own = body == strong ? LowBolt : HighBolt;
        if (State.Seats[leader] >= 0) return EscapeErrand.Sit;
        if (State.Step == EscapeStep.Frames && State.Bolts[1 - own] && !State.Bolts[own]) return EscapeErrand.Slide;
        if ((State.Step == EscapeStep.LastDoor || State.Step == EscapeStep.Yard) && State.IsOut[leader] != State.IsOut[body] && (State.Passing < 0 || State.Passing == body)) return EscapeErrand.Pass;
        if (State.Step != EscapeStep.Yard || State.IsGateOpen || !State.IsOut[body]) return EscapeErrand.Follow;
        if (State.Grips[leader] == EscapeGrip.WheelRight) return EscapeErrand.Gate;
        return State.Grips[leader] == EscapeGrip.Gate ? EscapeErrand.Wheel : EscapeErrand.Follow;
    }

    // For testing: as if everything before it was done.
    public void Jump(EscapeStep step)
    {
        bool isPast = step > EscapeStep.Frames, isOut = step > EscapeStep.LastDoor, isOpen = step > EscapeStep.Yard;
        State.Step = step;
        (State.Bolts[0], State.Bolts[1], State.IsOut[0], State.IsOut[1]) = (isPast, isPast, isOut, isOut);
        (State.Passing, State.Seats[0], State.Seats[1], State.Grips[0], State.Grips[1]) = (-1, -1, -1, EscapeGrip.None, EscapeGrip.None);
        State.Wheel = State.Gate = isOpen ? 1f : 0f;
        if (step == EscapeStep.Morning || step == EscapeStep.Away) (State.Seats[0], State.Seats[1]) = (0, 1);
    }
}
