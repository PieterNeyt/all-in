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

    public float Time { get; private set; }
    // Seconds since anything frightening. What is not right only comes when it is quiet.
    public float Calm;
    // For the simulation and the dev menu.
    public string LastWrong { get; private set; } = "";
    // The first after 3 to 5 minutes, then every 4 to 8, so nobody ever knows whether it was a mistake.
    public float UntilWrong;

    readonly System.Random chance;
    readonly HashSet<NpcThing> foretold = new HashSet<NpcThing>();

    public NpcWorld(NpcTalk talk, int seed)
    {
        (Talk, chance) = (talk, new System.Random(seed));
        UntilWrong = Between(180f, 300f);
        talk.Listener = who => Friends.Find(f => f.Me.Who != who && f.CanAnswer(Of(who)))?.Me.Who;
        talk.SceneOf = who => Of(who)?.Scene ?? "";
    }

    NpcMind Of(Speaker who) => Friends.Find(f => f.Me.Who == who);

    public float Between(float a, float b) => a + (b - a) * (float)chance.NextDouble();

    public void Step(float delta)
    {
        Time += delta;
        Calm += delta;
        foreach (NpcPerson person in People) person.Step(delta);
        foreach (NpcMind friend in Friends) friend.Step(delta);
        Wrong(delta);
        Talk.Step(delta);
    }

    // Kinds as in npc-triggers.md after "sound.". Loudness 1 is a door that slams.
    public void Hear(string kind, Vector3 place, float loudness)
    {
        if (loudness > 0.6f) Calm = 0f;
        foreach (NpcMind friend in Friends) friend.Hear(kind, place, loudness);
    }

    // Something the players do close by. The trigger as in npc-triggers.md.
    public void See(string trigger, Vector3 place)
    {
        foreach (NpcMind friend in Friends) friend.See(trigger, place);
    }

    // Now and then something is not right, and nobody says anything about it.
    void Wrong(float delta)
    {
        UntilWrong -= delta;
        if (UntilWrong > 0f || Calm < 20f || Friends.Exists(f => f.IsOrdered)) return;
        bool isDone = Foretell();
        // Waited long enough for a player to be on the way to something.
        if (!isDone && UntilWrong < -40f) isDone = chance.Next(3) > 0 ? Friends[chance.Next(Friends.Count)].StareAtWall() : StareTogether();
        if (!isDone) return;
        LastWrong = UntilWrong < -40f ? "stare" : "ahead";
        UntilWrong = Between(240f, 480f);
    }

    // A friend already talks about what a player is only just going to do.
    bool Foretell()
    {
        foreach (NpcPerson player in People)
        {
            if (!player.IsPlayer || player.Speed.magnitude < 0.6f) continue;
            foreach (NpcThing thing in Things)
            {
                Vector3 to = thing.Place - player.Place, eye = thing.Middle - player.Eye;
                to.y = 0f;
                if (foretold.Contains(thing) || to.magnitude < 1.6f || to.magnitude > 4f || Vector3.Angle(to, player.Speed) > 14f || Vector3.Angle(eye, player.View) > 14f) continue;
                NpcMind one = Friends.Find(f => (f.Me.Place - player.Place).magnitude < 6f && f.Act == NpcAct.None && Talk.Has(f.Me.Who, "ahead." + thing.Kind));
                if (one == null) continue;
                foretold.Add(thing);
                Talk.Ask(one.Me.Who, "ahead." + thing.Kind, 3f, 0f, 1f);
                return true;
            }
        }
        return false;
    }

    // Everybody looks at the same place, where there is nothing.
    bool StareTogether()
    {
        if (Friends.Exists(f => !f.IsIdle)) return false;
        NpcPerson leader = Friends[0].Leader;
        Vector3 point = leader.Eye - leader.View * 5f + Vector3.up * 0.4f;
        foreach (NpcMind friend in Friends) friend.StareAt(point, 2.6f);
        return true;
    }

    // Call it after a room has turned or moved with these people in it.
    public void Forget()
    {
        foreach (NpcPerson person in People) person.Trail.Clear();
        foreach (NpcMind friend in Friends) friend.Forget();
    }
}
