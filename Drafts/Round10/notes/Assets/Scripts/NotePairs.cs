using System;

// Where a pair of papers belongs. The first one comes as soon as the chain is on.
public enum NotePlace { Chained, Castle, Table }

// What the body of the computer does about its paper. Natural: how it walks along already is enough.
public enum NoteDeed { None, Natural, Tug, Jump, Crouch, Stand, Stare, LookUp, Nod, Shake, Eat, LookAtHost }

// What one of the two is in this moment, and how often something happened in it.
public struct NoteBody
{
    public float Speed, Up;
    // Small: one of the tiny rooms.
    public bool IsLow, IsAtFriend, IsAtHost, IsInSmall;
    // First: through a door before the other one. Backs: turned right round, fast. LeftHost: looked at him, and away again too soon.
    public int Jumps, Tugs, Nods, Shakes, Backs, Firsts, Opened, LeftHost, Bites, Stood;
}

public struct NoteMoment
{
    public NoteBody Me, Friend;
    public float Apart;
    // From behind the friend this is 0, from in front 180. The other one is how far I turned away from them.
    public float BehindFriend, AwayFromFriend;
    // Degrees that I went around the friend in this moment.
    public float Circled;
    // Both went into another room.
    public int Moves;
    public int Room;
    public bool HavePlates, IsNearSmall;
}

// One wish of the host, and the game can see whether it happens. Either While or Times counts, up to Enough.
public class Note
{
    public string Words;
    public NoteDeed Does;
    public float Seconds = 45f, Enough = 1f;
    // In seconds.
    public Func<NoteMoment, bool> While;
    public Func<NoteMoment, float> Times;
    // Without a break.
    public bool InOneGo;
    // May not happen. Enough is then what is forgiven.
    public bool IsNever;
}

// Two papers that get in the way of each other.
public class NotePair
{
    const float Still = 0.15f, Tight = 1.35f, Close = 0.85f, Running = 3.2f, Raised = 25f;
    const int Gallery = 9;

    public readonly string Name;
    public readonly NotePlace Place;
    public readonly Note[] Notes;
    public readonly Func<NoteMoment, bool> Fits;

    // The group of what the host says about it at the table.
    public string Slip => "slip." + Name;
    // The computer only gets a paper that it can do something about, and that leaves the player something to do.
    public bool IsForComputer => Notes[0].Does != NoteDeed.None || Notes[1].Does != NoteDeed.None;

    NotePair(string name, NotePlace place, Note a, Note b, Func<NoteMoment, bool> fits = null) => (Name, Place, Notes, Fits) = (name, place, new[] { a, b }, fits);

    static NotePair Both(string name, Note same) => new NotePair(name, NotePlace.Chained, same, same);
    static NotePair Castle(string name, Note a, Note b) => new NotePair(name, NotePlace.Castle, a, b);

    // The place in this list goes over the line and into what is kept: only add at the end, 64 at most.
    public static readonly NotePair[] All =
    {
        // Both get the same words, and each thinks to be the only one.
        Both("first.tug", new Note { Words = "Give the chain one small tug. Then look innocent.", Does = NoteDeed.Tug, Times = m => m.Me.Tugs }),
        Both("first.stare", new Note { Words = "Look at your friend for five seconds. Do not explain.", Does = NoteDeed.Stare, While = m => m.Me.IsAtFriend, Enough = 5f }),
        Both("first.nod", new Note { Words = "Nod at your friend, twice. They will know what it means.", Does = NoteDeed.Nod, Times = m => m.Me.Nods, Enough = 2f }),
        Both("first.close", new Note { Words = "Stand close to your friend. Closer than polite.", While = m => m.Apart < Close, Enough = 4f }),

        Castle("room",
            new Note { Words = "Stay in this room for twenty more seconds. Invent a reason.", Does = NoteDeed.Stand, Seconds = 26f, IsNever = true, Times = m => m.Moves },
            new Note { Words = "This room is not good for your friend. Have them out of it within half a minute.", Seconds = 34f, Times = m => m.Moves }),
        Castle("wall",
            new Note { Words = "Stop and admire a wall for eight seconds. It has tried so hard.", Does = NoteDeed.Stand, While = m => m.Me.Speed < Still && !m.Me.IsAtFriend, Enough = 7f, InOneGo = true },
            new Note { Words = "Do not let your friend stand still. That is how it starts.", IsNever = true, While = m => m.Friend.Speed < Still, Enough = 6f, InOneGo = true }),
        new NotePair("painting", NotePlace.Castle,
            new Note { Words = "Choose one painting. Look at it for eight seconds. They like to be chosen.", Does = NoteDeed.Stand, While = m => m.Room == Gallery && m.Me.Speed < Still && !m.Me.IsAtFriend, Enough = 7f, InOneGo = true },
            new Note { Words = "Do not let your friend linger at the paintings. They linger back.", IsNever = true, While = m => m.Room == Gallery && m.Friend.Speed < Still, Enough = 6f, InOneGo = true },
            m => m.Room == Gallery),
        Castle("sight",
            new Note { Words = "Do not let your friend out of your sight. Half a minute will do.", Seconds = 36f, IsNever = true, While = m => m.AwayFromFriend > 75f, Enough = 5f },
            new Note { Words = "Get behind your friend and stay there for five seconds. They will not mind.", Does = NoteDeed.Natural, While = m => m.BehindFriend < 60f, Enough = 5f, InOneGo = true }),
        Castle("race",
            new Note { Words = "Be the first one through the next door. It is expecting you.", Times = m => m.Me.Firsts },
            new Note { Words = "Nobody goes through a door before you do. Not tonight.", IsNever = true, Times = m => m.Friend.Firsts }),
        Castle("afteryou",
            new Note { Words = "Let your friend go through the next door first. Insist.", Times = m => m.Friend.Firsts },
            new Note { Words = "Never be the first one through a door. Somebody has to be. Not you.", IsNever = true, Times = m => m.Me.Firsts }),
        Castle("slack",
            new Note { Words = "Do not pull the chain tight for a while. It is asleep.", Does = NoteDeed.Natural, Seconds = 30f, IsNever = true, While = m => m.Apart > Tight, Enough = 2f },
            new Note { Words = "Walk ahead. Too far ahead. The chain enjoys a good stretch.", While = m => m.Apart > Tight, Enough = 3f }),
        Castle("crouch",
            new Note { Words = "Get your friend to crouch. You may demonstrate.", Does = NoteDeed.Crouch, While = m => m.Friend.IsLow, Enough = 0.6f },
            new Note { Words = "Do not bend your knees. Whatever your friend does with theirs.", IsNever = true, While = m => m.Me.IsLow, Enough = 0.5f }),
        Castle("jump",
            new Note { Words = "Get your friend to jump. Once is enough. Do not explain.", Does = NoteDeed.Jump, Times = m => m.Friend.Jumps },
            new Note { Words = "Do not jump. The floor is thinner than it looks.", IsNever = true, Times = m => m.Me.Jumps }),
        Castle("eyes",
            new Note { Words = "Look at your friend until they ask why. Eight seconds is usual.", Does = NoteDeed.Stare, While = m => m.Me.IsAtFriend, Enough = 7f },
            new Note { Words = "Your friend has something on their face. Avoid looking at it.", IsNever = true, While = m => m.Me.IsAtFriend, Enough = 3f }),
        Castle("pace",
            new Note { Words = "Walk. Do not run. Somebody below you is finally asleep.", IsNever = true, While = m => m.Me.Speed > Running, Enough = 1.5f },
            new Note { Words = "Run for a while. Take your friend along. It is good for the chain.", While = m => m.Me.Speed > Running, Enough = 4f }),
        Castle("near",
            new Note { Words = "Keep an arm's length away from your friend. It is not personal.", Does = NoteDeed.Natural, Seconds = 36f, IsNever = true, While = m => m.Apart < Close, Enough = 3f },
            new Note { Words = "Stand closer to your friend. Closer. They will say when.", While = m => m.Apart < Close, Enough = 4f }),
        Castle("tug",
            new Note { Words = "Tug the chain three times. If anybody asks, it was not you.", Does = NoteDeed.Tug, Times = m => m.Me.Tugs, Enough = 3f },
            new Note { Words = "Something may tug the chain. Do not tug back. That is how it learns.", IsNever = true, Times = m => m.Me.Tugs }),
        Castle("agree",
            new Note { Words = "Nod at your friend three times. Slowly. They will understand.", Does = NoteDeed.Nod, Times = m => m.Me.Nods, Enough = 3f },
            new Note { Words = "Shake your head at your friend, three times. Do not say about what.", Does = NoteDeed.Shake, Times = m => m.Me.Shakes, Enough = 3f }),
        Castle("circle",
            new Note { Words = "Walk one whole circle around your friend. The chain will count.", Times = m => m.Circled, Enough = 330f },
            new Note { Words = "Keep your face towards your friend. Their back is not finished.", Does = NoteDeed.Stare, Seconds = 36f, IsNever = true, While = m => m.AwayFromFriend > 80f, Enough = 6f }),
        Castle("ceiling",
            new Note { Words = "Look up at the ceiling for five seconds. Say: ah.", Does = NoteDeed.LookUp, While = m => m.Me.Up > Raised, Enough = 4f },
            new Note { Words = "Do not look up. Not even if your friend does. Especially not then.", IsNever = true, While = m => m.Me.Up > Raised, Enough = 0.8f }),
        Castle("shoulder",
            new Note { Words = "Look over your shoulder a few times. It helps me practise.", Times = m => m.Me.Backs, Enough = 4f },
            new Note { Words = "Do not look behind you. I would have to start again.", Does = NoteDeed.Natural, Seconds = 36f, IsNever = true, Times = m => m.Me.Backs }),
        Castle("doors",
            new Note { Words = "Do not open any door for half a minute. They have talked about your hands.", Seconds = 36f, IsNever = true, Times = m => m.Me.Opened },
            new Note { Words = "Let your friend open the next door. You have done enough.", Times = m => m.Friend.Opened }),
        Castle("host",
            new Note { Words = "If you see me, do not be the first to look away. It is not polite.", IsNever = true, Times = m => m.Me.LeftHost },
            new Note { Words = "If you see me, look at your shoes. I am not dressed for guests.", Does = NoteDeed.Natural, IsNever = true, While = m => m.Me.IsAtHost }),
        Castle("back",
            new Note { Words = "Turn your back on your friend for eight seconds. Trust is lovely.", While = m => m.AwayFromFriend > 110f, Enough = 7f },
            new Note { Words = "Make your friend look at you. Do not tell them that you want it.", Does = NoteDeed.Jump, While = m => m.Friend.IsAtFriend, Enough = 3f }),

        new NotePair("eat", NotePlace.Table,
            new Note { Words = "Eat everything on your plate. It has come a long way.", Does = NoteDeed.Eat, Times = m => m.Me.Bites, Enough = 5f },
            new Note { Words = "Do not touch your plate. Say you had a late lunch.", Does = NoteDeed.Natural, IsNever = true, Times = m => m.Me.Bites },
            m => m.HavePlates),
        new NotePair("guest", NotePlace.Table,
            new Note { Words = "Look at me during dinner. I like to be included.", Does = NoteDeed.LookAtHost, While = m => m.Me.IsAtHost, Enough = 4f },
            new Note { Words = "Do not look at me. I have something on my face. It is my face.", Does = NoteDeed.Natural, IsNever = true, While = m => m.Me.IsAtHost, Enough = 1.5f }),
        new NotePair("taste", NotePlace.Table,
            new Note { Words = "Nod three times, as if you like it. The cook is watching.", Does = NoteDeed.Nod, Times = m => m.Me.Nods, Enough = 3f },
            new Note { Words = "Shake your head three times. The cook can take it. He has before.", Does = NoteDeed.Shake, Times = m => m.Me.Shakes, Enough = 3f }),
        new NotePair("chair", NotePlace.Table,
            new Note { Words = "Stand up. Say: sorry, wrong chair. Sit down again.", Times = m => m.Me.Stood },
            new Note { Words = "Do not leave your chair before I leave mine. It would miss you.", IsNever = true, Times = m => m.Me.Stood }),
        new NotePair("chew", NotePlace.Table,
            new Note { Words = "Watch your friend eat. All of it.", Does = NoteDeed.Stare, While = m => m.Me.IsAtFriend, Enough = 6f },
            new Note { Words = "Take three bites. If somebody is watching, chew slower.", Times = m => m.Me.Bites, Enough = 3f },
            m => m.HavePlates),

        new NotePair("small", NotePlace.Castle,
            new Note { Words = "There is a small door close to you. Step inside. Apologise.", While = m => m.Me.IsInSmall },
            new Note { Words = "The small rooms are private. Keep your friend out of them.", Does = NoteDeed.Natural, IsNever = true, While = m => m.Friend.IsInSmall },
            m => m.IsNearSmall),
    };
}
