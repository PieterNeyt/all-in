using System;
using System.Collections.Generic;
using UnityEngine;

// Somebody the friends have to do with: a player, the host, or a friend.
public class NpcPerson
{
    const float Crumb = 0.3f;

    public Speaker Who;
    public bool IsPlayer, IsHere = true;
    public Vector3 Place, Eye, View = Vector3.forward;
    public float Turn; // degrees

    public Vector3 Speed { get; private set; }
    // The way somebody goes, or went last.
    public Vector3 Travel { get; private set; } = Vector3.forward;
    public float Still { get; private set; }
    public readonly List<Vector3> Trail = new List<Vector3>();

    Vector3 last;
    bool isKnown;

    public void Step(float delta)
    {
        Vector3 moved = Place - last;
        if (!isKnown || moved.magnitude > 1.5f)
        {
            // Put somewhere else: nobody can follow that way.
            Trail.Clear();
            (isKnown, moved, Speed) = (true, Vector3.zero, Vector3.zero);
            if (View.x != 0f || View.z != 0f) Travel = new Vector3(View.x, 0f, View.z).normalized;
        }
        last = Place;
        moved.y = 0f;
        Speed = Vector3.Lerp(Speed, moved / delta, 1f - Mathf.Exp(-8f * delta));
        Still = Speed.magnitude < 0.4f ? Still + delta : 0f;
        if (Speed.magnitude > 0.5f)
        {
            Vector3 way = Vector3.Lerp(Travel, Speed.normalized, 1f - Mathf.Exp(-4f * delta));
            Travel = way.magnitude > 0.1f ? way.normalized : Speed.normalized;
        }
        if (Trail.Count == 0 || Vector3.Distance(Trail[Trail.Count - 1], Place) > Crumb) Trail.Add(Place);
        if (Trail.Count > 80) Trail.RemoveAt(0);
    }

    // A place that many metres back along the way that was walked. False when the trail is shorter.
    public bool Behind(float metres, out Vector3 place)
    {
        place = Place;
        for (int i = Trail.Count - 1; i >= 0; i--)
        {
            float part = Vector3.Distance(place, Trail[i]);
            if (part >= metres)
            {
                place = Vector3.Lerp(place, Trail[i], metres / Mathf.Max(0.01f, part));
                return true;
            }
            metres -= part;
            place = Trail[i];
        }
        return false;
    }
}

// Something in a room that calls out to the friends, like the objects in The Sims.
public class NpcThing
{
    public string Kind; // from the list in npc-triggers.md
    public Vector3 Place, Middle; // on the floor, and where to look
    public Vector3 Front; // from the thing to whoever looks at it; for a chair the way it faces
    public float Seat = 0.46f;
    public NpcGround Room;
}

// How somebody is. The angle is from the way the leader goes.
public class NpcNature
{
    public float Near, Far, Leash, Angle, LateShort, LateLong, GlanceShort, GlanceLong;
    // How fast it grows per second; at 1 it is hard to resist.
    public float Curious, Restless, Tired, Jumpy;
    public Dictionary<string, float> Likes;
    // The place in a row through a corridor.
    public int Row;

    public float Taste(string kind) => Likes.TryGetValue(kind, out float much) ? much : 0.5f;

    public static readonly NpcNature Bro = new NpcNature
    {
        Near = 1.9f, Far = 2.6f, Leash = 3.4f, Angle = 60f, LateShort = 0.35f, LateLong = 0.8f, GlanceShort = 2.4f, GlanceLong = 5f, Curious = 0.022f, Restless = 0.009f, Tired = 0.0025f, Jumpy = 0.8f, Row = 0,
        Likes = new Dictionary<string, float> { ["mirror"] = 1.5f, ["armour"] = 1.4f, ["portrait"] = 1.1f, ["statue"] = 1.1f, ["heavy"] = 1.2f, ["food"] = 0.9f, ["book"] = 0.15f, ["carpet"] = 0.1f, ["door"] = 0.2f },
    };

    public static readonly NpcNature Tourist = new NpcNature
    {
        Near = 1.7f, Far = 2.6f, Leash = 3.6f, Angle = 115f, LateShort = 0.5f, LateLong = 1.2f, GlanceShort = 1.8f, GlanceLong = 4.2f, Curious = 0.045f, Restless = 0.007f, Tired = 0.004f, Jumpy = 0.45f, Row = 1,
        Likes = new Dictionary<string, float> { ["portrait"] = 1.3f, ["clock"] = 1.3f, ["statue"] = 1.1f, ["armour"] = 1.1f, ["candle"] = 0.8f, ["window"] = 0.9f, ["book"] = 0.8f, ["mirror"] = 0.8f, ["food"] = 0.9f, ["heavy"] = 0.3f, ["carpet"] = 0.7f },
    };
}

// Everything the friends know about together. Only on the machine that decides.
public class NpcWorld
{
    public readonly NpcMap Map = new NpcMap();
    public readonly List<NpcPerson> People = new List<NpcPerson>();
    public readonly List<NpcMind> Friends = new List<NpcMind>();
    public readonly List<NpcThing> Things = new List<NpcThing>();
    public readonly NpcTalk Talk;
    // Whether a player can see somebody who stands there.
    public Func<Vector3, bool> IsSeen = _ => true;
    // Whether a player talks to this one right now.
    public Func<NpcPerson, bool> IsSpokenTo = _ => false;
    // Dinner, a scare, or the silence before something: no bits.
    public bool IsSerious;

    public float Time { get; private set; }
    public NpcWorld(NpcTalk talk)
    {
        Talk = talk;
        talk.Listener = who => Friends.Find(f => f.Me.Who != who && f.CanAnswer(Of(who)))?.Me.Who;
        talk.SceneOf = who => Of(who)?.Scene ?? "";
        talk.IsHeard = who => People.Exists(p => p.IsPlayer && p.IsHere && (p.Place - Of(who).Me.Place).magnitude < 8f && Map.On(p.Place) == Map.On(Of(who).Me.Place));
    }

    NpcMind Of(Speaker who) => Friends.Find(f => f.Me.Who == who);

    public void Step(float delta)
    {
        Time += delta;
        foreach (NpcPerson person in People) person.Step(delta);
        foreach (NpcMind friend in Friends) friend.Step(delta);
        Talk.Step(delta);
    }

    // Kinds as in npc-triggers.md after "sound.". Loudness 1 is a door that slams.
    public void Hear(string kind, Vector3 place, float loudness)
    {
        foreach (NpcMind friend in Friends) friend.Hear(kind, place, loudness);
    }

    // Something the players do close by. The trigger as in npc-triggers.md.
    public void See(string trigger, Vector3 place)
    {
        foreach (NpcMind friend in Friends) friend.See(trigger, place);
    }

    // Call it after a room has turned or moved with these people in it.
    public void Forget()
    {
        foreach (NpcPerson person in People) person.Trail.Clear();
        foreach (NpcMind friend in Friends) friend.Forget();
    }
}
