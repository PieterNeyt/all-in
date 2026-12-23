using System;
using System.Collections.Generic;
using UnityEngine;

// The short bits of a friend: which one, where, with whom, and when it is over. What they look like is in NpcPose.
public partial class NpcMind
{
    const float ArmsReach = 0.72f, InTheirFace = 0.74f, Walks = 5f, Soonest = 7f, Latest = 15f, SlipAgain = 40f, SlipTurn = 72f;

    class Bit
    {
        public NpcAct Act;
        public float Seconds;
        public Vector3 Spot, Face;
        public NpcThing Thing;
        public NpcPerson Whom;
        public NpcMind With;
        public bool IsAsked, IsThere, HasBegun;
    }

    static readonly NpcAct[] OfBro = { NpcAct.Squats, NpcAct.Stretch, NpcAct.Mirror, NpcAct.Lift, NpcAct.Curl, NpcAct.TooClose, NpcAct.Pat, NpcAct.Spot, NpcAct.HighFive, NpcAct.StandStill },
        OfTourist = { NpcAct.Photo, NpcAct.CloseUp, NpcAct.Copy, NpcAct.Knight, NpcAct.Stamp, NpcAct.HighFive, NpcAct.StandStill };

    // When it was played last; after a while it is fun again.
    readonly Dictionary<NpcAct, float> played = new Dictionary<NpcAct, float>();
    Bit bit;
    NpcAct lastBit;
    float untilBit = 5f, untilSlip, slip;
    int heardLine;

    bool IsBro => Me.Who == Speaker.Bro;
    bool CanStart => bit == null && Act == NpcAct.None && Guard == null && seat == null && (Doing == NpcDoing.Stand || Doing == NpcDoing.Follow && Leader.Still > 0.5f);

    static bool IsOnTheSpot(NpcAct act) => act == NpcAct.Squats || act == NpcAct.Stretch || act == NpcAct.Photo || act == NpcAct.CloseUp || act == NpcAct.Copy;

    static float SecondsOf(NpcAct act) => act switch
    {
        NpcAct.Photo => 3f, NpcAct.Flex => 3.4f, NpcAct.Wink => 2.6f, NpcAct.Hips => 4f, NpcAct.Pictures => 6f, NpcAct.Squats => 9f, NpcAct.Lift => 7.6f,
        NpcAct.Mirror => 7.4f, NpcAct.Curl => 9.3f, NpcAct.TooClose => 5.8f, NpcAct.Pat => 4.4f, NpcAct.Stretch => 6.8f, NpcAct.CloseUp => 5f, NpcAct.Copy => 8.3f, NpcAct.Knight => 8f, NpcAct.Stamp => 8.2f,
        NpcAct.Spot => 8.4f, NpcAct.HighFive => 4.6f, NpcAct.StandStill => 9.4f,
        _ => throw new ArgumentOutOfRangeException(nameof(act), act, "This is no bit."),
    };

    // For the story: now, whatever else they had in mind. False when it cannot be done here.
    public bool Do(NpcAct act)
    {
        if (Leader == null || Glides || seat != null) return false;
        End();
        if (Act != NpcAct.None) Finish();
        Bit made = Plan(act, true);
        if (made == null) return false;
        made.IsAsked = true;
        if (made.With != null) made.With.bit.IsAsked = true;
        return true;
    }

    void StepBit(float delta)
    {
        untilBit -= delta;
        untilSlip -= delta;
        bool isNewLine = world.Talk.Count != heardLine;
        heardLine = world.Talk.Count;
        if (bit != null)
        {
            if (MustStop(isNewLine)) End();
            else Rehearse();
            return;
        }
        if (world.IsSerious || fear > 0.45f || !CanStart || world.Map.IsDoorway(Me.Place) || world.Talk.Speaking == Me.Who || world.IsSpokenTo(Me)) return;
        if (untilBit > 0f && (IsBro || untilBit > 7f || Copied() == null)) return;
        // Looks again soon when there was nothing here.
        untilBit = 2f;
        // Walking off is for when nobody wants something from them.
        bool isBusy = IsOrdered || world.Talk.Speaking != null || !Leader.IsPlayer || IsHostNear || Leader.Still < 1.5f || here == null || here.Room(Me.Place) < 1.25f;
        var ideas = new List<(NpcAct act, float worth)>();
        float all = 0f;
        foreach (NpcAct act in IsBro ? OfBro : OfTourist)
        {
            if (act == lastBit || isBusy && !IsOnTheSpot(act)) continue;
            float worth = (0.05f + (played.TryGetValue(act, out float at) ? Mathf.Clamp01((world.Time - at) / 150f) : 1f)) * (act == NpcAct.Copy ? 5f : 1f);
            ideas.Add((act, worth));
            all += worth;
        }
        while (ideas.Count > 0)
        {
            float pick = Between(0f, all);
            int i = 0;
            while (i < ideas.Count - 1 && (pick -= ideas[i].worth) > 0f) i++;
            if (Plan(ideas[i].act, false) != null) return;
            all -= ideas[i].worth;
            ideas.RemoveAt(i);
        }
    }

    // Where it can be done, or null.
    Bit Plan(NpcAct act, bool isAsked)
    {
        var made = new Bit { Act = act, Seconds = SecondsOf(act), Spot = Me.Place, Face = Me.Place + Turned(Vector3.forward, Me.Turn) * 3f };
        NpcMind copied = act == NpcAct.Copy ? Copied() : null;
        bool isRight = act switch
        {
            // In front of nothing these are still something.
            NpcAct.Mirror => AtThing(made, 1.15f, "mirror", "portrait") || isAsked,
            NpcAct.Lift => AtThing(made, ArmsReach, "heavy") || isAsked,
            NpcAct.Knight => BesideArmour(made) || isAsked,
            NpcAct.Copy => copied != null || isAsked,
            NpcAct.Pat => AtThing(made, ArmsReach, "table", "desk"),
            NpcAct.Stamp => AtThing(made, ArmsReach, "desk"),
            NpcAct.Curl => AtThing(made, 0.58f, "weight"),
            NpcAct.TooClose => InFace(made, isAsked),
            NpcAct.Spot or NpcAct.HighFive or NpcAct.StandStill => Together(made, isAsked),
            _ => true,
        };
        if (!isRight) return null;
        if (act == NpcAct.Photo) made.Face = SomethingWrong();
        if (copied != null) made.Face = copied.Me.Place;
        Take(made);
        return made;
    }

    void Take(Bit made)
    {
        if (Flat(made.Spot - Me.Place).magnitude < 0.08f) Stand(nature.Leash + 1.5f);
        else Go(NpcDoing.Perform);
        (bit, goal, thing, untilThought) = (made, made.Spot, made.Thing, 3f);
    }

    bool IsFree(Vector3 spot, NpcMind but, out Vector3 floor) => world.Map.Stands(spot, Shoulders, out floor) && Mathf.Abs(floor.y - Me.Place.y) < 0.6f && !world.Map.IsDoorway(floor) && !IsTaken(floor, but) && !IsBetweenPlayers(floor) && world.Map.On(floor) == here;

    bool AtThing(Bit made, float far, params string[] kinds)
    {
        float closest = Walks;
        foreach (NpcThing one in world.Things)
        {
            float away = Flat(one.Place - Me.Place).magnitude;
            if (away >= closest || one.Room != here || Array.IndexOf(kinds, one.Kind) < 0 || world.Friends.Exists(f => f != this && f.thing == one)) continue;
            // What stands free is taken from this side.
            Vector3 front = one.Kind == "weight" && away > 0.1f ? Flat(Me.Place - one.Place).normalized : one.Front;
            for (float more = 0f; more < 0.3f; more += 0.12f)
            {
                if (!IsFree(one.Place + front * (far + more), null, out Vector3 floor)) continue;
                (made.Spot, made.Face, made.Thing, closest) = (floor, one.Place, one, away);
                break;
            }
        }
        return made.Thing != null;
    }

    bool BesideArmour(Bit made)
    {
        foreach (NpcThing one in world.Things)
        {
            if (one.Kind != "armour" || one.Room != here || Flat(one.Place - Me.Place).magnitude > Walks) continue;
            foreach (float way in new[] { 0.95f, -0.95f })
            {
                if (!IsFree(one.Place + Vector3.Cross(Vector3.up, one.Front) * way + one.Front * 0.2f, null, out Vector3 floor)) continue;
                (made.Spot, made.Face, made.Thing) = (floor, floor + one.Front * 3f, one);
                return true;
            }
        }
        return false;
    }

    // The floor, the ceiling, or the wall where nothing hangs.
    Vector3 SomethingWrong()
    {
        float turn = Me.Turn + Between(50f, 160f) * (Between(0f, 1f) < 0.5f ? -1f : 1f), choice = Between(0f, 1f);
        return Me.Eye + Turned(Vector3.forward, turn) * 2f + Vector3.up * (choice < 0.35f ? -1.4f : choice < 0.7f ? 2f : 0f);
    }

    NpcMind Copied() => world.Friends.Find(f => f != this && (f.Act == NpcAct.Squats || f.Act == NpcAct.Mirror || f.Act == NpcAct.Flex) && Flat(f.Me.Place - Me.Place).magnitude < 6f && f.here == here);

    // A player who stands still. The story may also mean the host.
    bool InFace(Bit made, bool isAsked)
    {
        float closest = isAsked ? 9f : Walks;
        foreach (NpcPerson person in world.People)
        {
            float away = Flat(person.Place - Me.Place).magnitude;
            if (person == Me || !person.IsHere || away >= closest || !isAsked && (!person.IsPlayer || person.Still < 3f)) continue;
            foreach (float turn in new[] { 0f, 30f, -30f, 60f, -60f })
            {
                Vector3 spot = person.Place + Turned(Flat(person.View).normalized, turn) * InTheirFace;
                if (!world.Map.Stands(spot, Shoulders, out Vector3 floor) || Mathf.Abs(floor.y - Me.Place.y) > 0.6f || world.Map.IsDoorway(floor) || world.Map.On(floor) != here || world.People.Exists(p => p != person && p != Me && p.IsHere && Flat(p.Place - floor).magnitude < 1f)) continue;
                (made.Spot, made.Face, made.Whom, closest) = (floor, person.Place, person, away);
                break;
            }
        }
        return made.Whom != null;
    }

    // Both walk to the middle; only when somebody guards his back the bro stays where he is.
    bool Together(Bit made, bool isAsked)
    {
        NpcMind other = world.Friends.Find(f => f != this);
        if (other == null || other.Leader == null || other.here != here || Flat(other.Me.Place - Me.Place).magnitude > Walks || other.Glides || other.seat != null) return false;
        if (!isAsked && (!other.CanStart || other.IsOrdered || other.lastBit == made.Act || other.fear > 0.45f)) return false;
        NpcMind bro = IsBro ? this : other, pip = IsBro ? other : this;
        Vector3 way = Flat(pip.Me.Place - bro.Me.Place).normalized, middle = (bro.Me.Place + pip.Me.Place) / 2f, forPip;
        bool isBehind = made.Act == NpcAct.Spot;
        float apart = made.Act == NpcAct.HighFive ? 1.2f : 0.85f;
        if (!IsFree(isBehind ? bro.Me.Place : middle - way * apart / 2f, other, out Vector3 forBro) || !IsFree(forBro + way * (isBehind ? 0.9f : apart), other, out forPip)) return false;
        other.End();
        if (other.Act != NpcAct.None) other.Finish();
        var theirs = new Bit { Act = made.Act, Seconds = made.Seconds, With = this };
        made.With = other;
        (Bit his, Bit hers) = IsBro ? (made, theirs) : (theirs, made);
        (his.Spot, his.Face) = (forBro, isBehind ? forBro - way * 3f : forPip);
        (hers.Spot, hers.Face) = (forPip, forBro);
        other.Take(theirs);
        return true;
    }

    // Walks there, turns, waits for the other one, and goes.
    void Rehearse()
    {
        if (bit.HasBegun)
        {
            if (Act != bit.Act) End();
            return;
        }
        if (Doing == NpcDoing.Perform)
        {
            if (since > 6f) End();
            else if (Flat(goal - Me.Place).magnitude < 0.12f) Stand(nature.Leash + 1.5f);
            return;
        }
        if (Doing != NpcDoing.Stand || since > 7f || !bit.IsAsked && world.Map.IsDoorway(Me.Place))
        {
            End();
            return;
        }
        (faced, faces) = (bit.Face, true);
        bit.IsThere = Me.Speed.magnitude < 0.2f && Mathf.Abs(Mathf.DeltaAngle(Me.Turn, Heading(bit.Face - Me.Place))) < 10f;
        if (!bit.IsThere || bit.With != null && !bit.With.bit.IsThere) return;
        NpcMind other = bit.With;
        Start();
        if (other != null) other.Start();
    }

    void Start()
    {
        bit.HasBegun = true;
        (played[bit.Act], lastBit) = (world.Time, bit.Act);
        Begin(bit.Act, bit.Seconds);
        if (bit.Whom != null) Watch(bit.Whom, bit.Seconds);
        else if (bit.Act == NpcAct.Knight || bit.Act == NpcAct.Spot && IsBro) LookAhead(bit.Seconds);
        else if (bit.With != null) Watch(bit.With.Me, bit.Seconds);
        else if (bit.Thing != null) Watch(bit.Thing, bit.Seconds);
        else if (bit.Act == NpcAct.Photo) Watch(bit.Face, bit.Seconds);
    }

    // Spoken to, about to speak, frightened, or the others leave.
    bool MustStop(bool isNewLine)
    {
        // Two are only two as long as both take part.
        if (bit.With != null && (bit.With.bit == null || bit.With.bit.With != this) || fear > 0.6f) return true;
        // The story knows what is said when it asks.
        if (bit.IsAsked) return false;
        if (world.IsSerious || Guard != null || world.IsSpokenTo(Me)) return true;
        Speaker? who = world.Talk.Speaking;
        if (isNewLine && (who == Me.Who || world.Talk.IsNamed(Me.Who) || !IsOnTheSpot(bit.Act) && world.Friends.Exists(f => f.Me.Who == who))) return true;
        if (bit.Whom != null && Flat(bit.Whom.Place - bit.Face).magnitude > 0.7f) return true;
        return Leader.Still < 0.3f && Flat(Leader.Place - Me.Place).magnitude > 3f;
    }

    // Done or broken off, it makes no difference: the body finds its own way back.
    void End()
    {
        if (bit == null) return;
        Bit old = bit;
        bit = null;
        untilBit = Between(Soonest, Latest);
        if (old.HasBegun && Act == old.Act) Act = NpcAct.None;
        if (Doing == NpcDoing.Perform) Stand(nature.Leash + 1.5f);
        if (Doing == NpcDoing.Stand) (faces, thing) = (false, null);
        LookAhead(0.3f);
        if (old.With != null && old.With.bit != null && old.With.bit.With == this) old.With.End();
        // Out of their face again.
        if (old.HasBegun && old.Whom != null && Doing == NpcDoing.Stand && !IsOrdered) Go(NpcDoing.Follow);
    }

    // The degrees he walks turned away from where he goes: his shoulders do not fit through every door.
    float Slip(Vector3 ahead, float delta)
    {
        bool isIn = Act == NpcAct.Sideways, isAtDoor = IsBro && (Doing == NpcDoing.Follow || Doing == NpcDoing.Go) && !world.IsSerious && fear < 0.6f && world.Map.IsDoorway(Me.Place + ahead * 0.3f);
        if (isIn && !isAtDoor) (Act, untilSlip) = (NpcAct.None, SlipAgain);
        else if (isIn || isAtDoor && untilSlip < 0f)
        {
            Begin(NpcAct.Sideways, 1f);
            Watch(Me.Eye + ahead * 5f, 0.4f);
        }
        slip = Mathf.MoveTowards(slip, Act == NpcAct.Sideways ? SlipTurn : 0f, 260f * delta);
        return slip;
    }
}
