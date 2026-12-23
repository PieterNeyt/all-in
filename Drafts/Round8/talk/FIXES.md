# Talk: exact blocks. Copy Chats.cs of this folder first

Made by `node Check/make.mjs`.

## Assets/Scripts/Plan.cs
OLD
```
    public string Text;
    // The friends chatter, the others take their time.
    public float Length => Text.Length / (Who >= Speaker.Host ? 15f : 19.5f) + 0.15f;
```
NEW
```
    public string Text;
    // In the game somebody reads along; in the film everything is said to the picture.
    public bool IsRead;
    // The friends chatter, the others take their time.
    public float Length => Text.Length / (Who >= Speaker.Host ? IsRead ? 14f : 15f : IsRead ? 16f : 19.5f) + 0.15f;
    // How long the words stay on the screen, and so how long nobody else speaks.
    public float Shown => Mathf.Max(1.8f, Text.Length / 13f + 0.5f);
```

## Assets/Scripts/Lines.cs
OLD
```
new Line { Who = Who, Text = variant
```
NEW
```
new Line { Who = Who, IsRead = true, Text = variant
```

## Assets/Scripts/Stage.cs
OLD
```
since < line.Length + 0.7f;
```
NEW
```
since < line.Shown;
```

## Assets/Scripts/StoryLinks.cs
OLD
```
entry.Say(variant).Length + 0.3f;
```
NEW
```
entry.Say(variant).Shown + Teller.Breath;
```

## Assets/Scripts/NpcCast.cs
OLD
```
Seconds = entry.Say(k).Length });
```
NEW
```
Seconds = entry.Say(k).Shown });
```

## Assets/Scripts/NpcCast.cs
OLD
```
world.Talk.Hush(line.Length, who,
```
NEW
```
world.Talk.Hush(line.Shown, who,
```

## Assets/Scripts/Teller.cs
OLD
```
using System.Collections.Generic;
using UnityEngine;
```
NEW
```
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
```

## Assets/Scripts/Teller.cs
OLD
```
    protected const float SurelyBlack = 0.6f;
```
NEW
```
    protected const float SurelyBlack = 0.6f;
    // Before somebody else speaks.
    public const float Breath = 0.25f;
```

## Assets/Scripts/Teller.cs
OLD
```
    readonly HashSet<Act> known = new HashSet<Act>();
```
NEW
```
    readonly HashSet<Act> known = new HashSet<Act>();
    // The ways of saying something that were used, also in the parts before this one.
    static readonly HashSet<(int line, int variant)> used = new HashSet<(int, int)>();
```

## Assets/Scripts/Teller.cs
OLD
```
        if (next.Count == 0 || Time.time < quietSince + next.Peek().Gap || Time.time < StoryLinks.ChatsUntil) return;
        Said now = next.Dequeue();
        Lines.Entry entry = Lines.All[now.Line];
        (State.Line, State.Variant) = (now.Line, UnityEngine.Random.Range(0, entry.Ways));
```
NEW
```
        if (next.Count == 0 || Time.time < StoryLinks.ChatsUntil) return;
        Said now = next.Peek();
        Lines.Entry entry = Lines.All[now.Line];
        if (Time.time < quietSince + (entry.Who == Lines.All[State.Line].Who ? now.Gap : Mathf.Max(now.Gap, Breath))) return;
        next.Dequeue();
        (State.Line, State.Variant) = (now.Line, Unused(now.Line, entry.Ways));
```

## Assets/Scripts/Teller.cs
OLD
```
        quietSince = Time.time + line.Length + 0.3f;
    }
```
NEW
```
        quietSince = Time.time + line.Shown;
    }

    // Every way of saying it once, before one comes back.
    static int Unused(int line, int ways)
    {
        if (used.Count(u => u.line == line) >= ways) used.RemoveWhere(u => u.line == line);
        int variant;
        do variant = UnityEngine.Random.Range(0, ways); while (!used.Add((line, variant)));
        return variant;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Forget() => used.Clear();
```

## Assets/Scripts/RoomGame.cs
OLD
```
    public static event Action<string> Wanted;

    public static void Say(string group) => Wanted?.Invoke(group);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Wanted = null;
```
NEW
```
    const float Listens = 1.5f;

    public static event Action<string> Wanted, Warned, Happened;

    static float busyUntil;

    public static void Say(string group) => Wanted?.Invoke(group);

    // Later is of no use: whoever speaks is cut off.
    public static void Warn(string group) => Warned?.Invoke(group);

    // Something to talk about, see Chats.
    public static void Tell(string what) => Happened?.Invoke(what);

    // Somebody has to listen, count or stand still now: nobody starts to chat.
    public static bool IsBusy => Time.time < busyUntil;
    public static void Work() => busyUntil = Time.time + Listens;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => (Wanted, Warned, Happened, busyUntil) = (null, null, null, 0f);
```

## Assets/Scripts/RoomGame.cs
OLD
```
    int lastStep = -1;
```
NEW
```
    int lastStep = -1, lastFails = -1;
```

## Assets/Scripts/RoomGame.cs
OLD
```
    protected abstract int Progress { get; }
```
NEW
```
    protected abstract int Progress { get; }
    // Goes up with everything that went wrong.
    protected virtual int Fails => 0;
```

## Assets/Scripts/RoomGame.cs
OLD
```
        if (isJudge) Decide(delta);
```
NEW
```
        if (isJudge)
        {
            Decide(delta);
            Report();
        }
```

## Assets/Scripts/RoomGame.cs
OLD
```
    void CatchUp()
    {
```
NEW
```
    void Report()
    {
        if (Seat(0) != null || Seat(1) != null) RoomTalk.Work();
        if (lastFails >= 0 && Fails > lastFails) RoomTalk.Tell("failed");
        lastFails = Fails;
    }

    void CatchUp()
    {
```

## Assets/Scripts/BathGame.cs
OLD
```
    protected override int Progress => State.Pulls;
```
NEW
```
    protected override int Progress => State.Pulls;
    protected override int Fails => State.Slips;
```

## Assets/Scripts/BathGame.cs
OLD
```
RoomTalk.Say("rooms.bath.behind");
```
NEW
```
RoomTalk.Warn("rooms.bath.behind");
```

## Assets/Scripts/ClockGame.cs
OLD
```
State.Hour + (State.Left > 0f ? 1 : 0);
```
NEW
```
State.Hour + (State.Left > 0f ? 1 : 0);
    protected override int Fails => State.Late;
```

## Assets/Scripts/ClockGame.cs
OLD
```
        if (rules.Step(delta)) Changed();
        for (int i
```
NEW
```
        if (rules.Step(delta)) Changed();
        // In a hurry, or while the castle holds its breath.
        if (State.Left > 0f || State.Breath > 0f) RoomTalk.Work();
        for (int i
```

## Assets/Scripts/GalleryGame.cs
OLD
```
(State.Carrier >= 0 ? 2 : State.Lifter >= 0 ? 1 : 0);
```
NEW
```
(State.Carrier >= 0 ? 2 : State.Lifter >= 0 ? 1 : 0);
    protected override int Fails => State.Caught;
```

## Assets/Scripts/GalleryGame.cs
OLD
```
        float fastest = 0f;
        for (int i
```
NEW
```
        float fastest = 0f;
        // The creak before they look has to be heard.
        if (State.Carrier >= 0) RoomTalk.Work();
        for (int i
```

## Assets/Scripts/GalleryGame.cs
OLD
```
        Sound("Hook rail", Photos[hung - 1].position);
```
NEW
```
        Sound("Hook rail", Photos[hung - 1].position);
        if (Decides && !IsCatchingUp) RoomTalk.Tell("carried");
```

## Assets/Scripts/LibraryGame.cs
OLD
```
    protected override int Progress => State.Found;
```
NEW
```
    protected override int Progress => State.Found;
    protected override int Fails => State.Wrong;
```

## Assets/Scripts/LibraryGame.cs
OLD
```
RoomTalk.Say("rooms.library.here");
```
NEW
```
RoomTalk.Warn("rooms.library.here");
```

## Assets/Scripts/LibraryGame.cs
OLD
```
RoomTalk.Say(off > 0f ? 
```
NEW
```
RoomTalk.Warn(off > 0f ? 
```

## Assets/Scripts/BentGame.cs
OLD
```
        if (!IsHere(0) || !IsHere(1)) return;
```
NEW
```
        if (!IsHere(0) || !IsHere(1)) return;
        // Here the silence is the game.
        if (!IsDone) RoomTalk.Work();
```

## Assets/Scripts/CastleRules.cs
OLD
```
    public int Talks;
```
NEW
```
    public int Talks;
    // One bit for every chat they had, see Chats.
    public int Chatted;
```

## Assets/Scripts/Moving.cs
OLD
```
State.Solved, State.Rugs, State.Talks);
```
NEW
```
State.Solved, State.Rugs, State.Talks, State.Chatted);
```

## Assets/Scripts/Evening.cs
OLD
```
LampEvery = 4f, TalkRest = 20f,
```
NEW
```
LampEvery = 4f, TalkRest = 15f, SlowAfter = 75f,
```

## Assets/Scripts/Evening.cs
OLD
```
StaredAt = 12f, VisitLasts = 30f;
```
NEW
```
StaredAt = 12f, VisitLasts = 30f, Loud = 0.8f, NobodySpeaks = 16f;
```

## Assets/Scripts/Evening.cs
OLD
```
    float silentUntil, stillFor, tautFor;
```
NEW
```
    float silentUntil, stillFor, tautFor, restUntil, slowFor;
    Chats chats;
    bool isChatting, wasSlammed;
    int chatRoom, chatHour, lastRoom = -1, wasSolved;
```

## Assets/Scripts/Evening.cs
OLD
```
    bool IsCalm => IsQuiet && Time.time > silentUntil && Now.Mouth == Mouth.Near;
```
NEW
```
    bool IsCalm => IsQuiet && Time.time > silentUntil && Now.Mouth == Mouth.Near && !RoomTalk.IsBusy && Now.Struck < Ring.Midnight;
    // Not while he stands there, and not while something waits behind a door.
    bool MayChat => IsCalm && Time.time > restUntil && !State.IsHostHere && Now.Port < 0 && !Castle.IsAtTable;
```

## Assets/Scripts/Evening.cs
OLD
```
        Tune.Slider("Castle/The host turns up after (s)"
```
NEW
```
        Tune.Slider("Castle/Friends find you slow after (s)", () => SlowAfter, v => SlowAfter = v, 5f, 300f);
        Tune.Slider("Castle/The host turns up after (s)"
```

## Assets/Scripts/Evening.cs
OLD
```
        RoomTalk.Wanted += Room;

```
NEW
```
        RoomTalk.Wanted += Room;
        RoomTalk.Warned += Warn;
        RoomTalk.Happened += Remember;
        (chats, wasSolved) = (new Chats(Now), CastleRules.Count(Now.Solved));

```

## Assets/Scripts/Evening.cs
OLD
```
    void OnDestroy() => RoomTalk.Wanted -= Room;
```
NEW
```
    void OnDestroy()
    {
        RoomTalk.Wanted -= Room;
        RoomTalk.Warned -= Warn;
        RoomTalk.Happened -= Remember;
    }
```

## Assets/Scripts/Evening.cs
OLD
```
        if (!Now.IsOver) Say(group, 0f);
    }
```
NEW
```
        if (Now.IsOver) return;
        if (isChatting) StopChat();
        Say(group, 0f);
    }

    void Warn(string group)
    {
        if (Now.IsOver) return;
        if (isChatting) StopChat();
        Interrupt();
        quietSince = Time.time;
        Say(group, 0f);
    }
```

## Assets/Scripts/Evening.cs
OLD
```
        StandStill();
        Discuss();
    }
```
NEW
```
        StandStill();
        Discuss();
        LookBack();
        Chat();
    }

    // ---- What they say about the two

    void Remember(string what) => chats.Ask(what != "failed" ? what : chats.IsSaid("failed1") ? "failed2" : "failed1", Time.time, 2f, 25f);

    void LookBack()
    {
        float now = Time.time;
        if (Now.Port < 0 && Now.Room != lastRoom)
        {
            (lastRoom, slowFor) = (Now.Room, 0f);
            chats.Enter(Now.Room, now);
        }
        int solved = CastleRules.Count(Now.Solved);
        if (solved > wasSolved)
        {
            (wasSolved, slowFor) = (solved, 0f);
            chats.Ask(solved >= Now.Needed ? "solved3" : solved == 1 ? "solved1" : "solved2", now, 3f, 30f);
        }
        if (Now.Port < 0 && Castle.IsPuzzling) slowFor += Time.deltaTime;
        if (slowFor > SlowAfter)
        {
            slowFor = 0f;
            chats.Ask(chats.IsSaid("slow1") ? "slow2" : "slow1", now, 0f, 40f, Now.Room);
        }
        if (Now.IsSlammed && !wasSlammed) chats.Ask("slam", now, 1.5f, 10f);
        wasSlammed = Now.IsSlammed;
        if (Players.Exists(p => Talk.Loudness(p.Who) > Loud)) chats.Ask("loud", now, 1.2f, 10f);
    }

    void Chat()
    {
        if (isChatting)
        {
            // Whoever speaks gets to the end of the sentence, but what it was about is over.
            if (IsQuiet || Now.Room != chatRoom || Now.Struck != chatHour || Now.Nook != Nook.None || State.IsHostHere || RoomTalk.IsBusy) StopChat();
            return;
        }
        // First they have to find out that the wall talks.
        if (Now.Talks == 0 || !MayChat || !(chats.Next(Time.time, Now.Room) is string group)) return;
        (isChatting, chatRoom, chatHour) = (true, Now.Room, Now.Struck);
        Say("castle." + group, 0f);
    }

    void StopChat()
    {
        Interrupt();
        (isChatting, restUntil) = (false, Time.time + TalkRest);
    }
```

## Assets/Scripts/Evening.cs
OLD
```
            if (told == Ring.Midnight) break;
```
NEW
```
            if (told == Ring.Midnight) break;
            silentUntil = Mathf.Max(silentUntil, Time.time + (told - 12) * Moving.Stroke + 3f);
```

## Assets/Scripts/Evening.cs
OLD
```
            yield return new WaitForSeconds(3f);
            yield return new WaitUntil(() => IsCalm);

```
NEW
```
            yield return new WaitForSeconds(3f);
            yield return new WaitUntil(() => MayChat);
            restUntil = float.MaxValue;

```

## Assets/Scripts/Evening.cs
OLD
```
            yield return new WaitForSeconds(TalkRest);
```
NEW
```
            restUntil = Time.time + TalkRest;
```

## Assets/Scripts/Evening.cs
OLD
```
        Now.FeltTug = true;
```
NEW
```
        Now.FeltTug = true;
        silentUntil = Mathf.Max(silentUntil, Time.time + NobodySpeaks);
```

## Assets/Scripts/Evening.cs
OLD
```
            silentUntil = Time.time + 30f;
```
NEW
```
            silentUntil = Mathf.Max(silentUntil, Time.time + 30f);
```

## Assets/Scripts/Dinner.cs
OLD
```
NearFront = -11f, Low = 0.6f;
```
NEW
```
NearFront = -11f, Low = 0.6f, ChatRest = 2.5f;
```

## Assets/Scripts/Dinner.cs
OLD
```
Say("dinner.late", 0.5f);
```
NEW
```
Say("dinner.late", 0f);
```

## Assets/Scripts/Dinner.cs
OLD
```
Say("dinner.drag", 0.2f);
```
NEW
```
Say("dinner.drag", 0f);
```

## Assets/Scripts/Dinner.cs
OLD
```
        for (float t = 0f; t < 14f && Now.Seats[0] < 0 && Now.Seats[1] < 0; t += Time.deltaTime) yield return null;
```
NEW
```
        for (float t = 0f; t < 14f && Now.Seats[0] < 0 && Now.Seats[1] < 0; t += Time.deltaTime)
        {
            if (t > 7f) Once("dinner.sit");
            yield return null;
        }
```

## Assets/Scripts/Dinner.cs
OLD
```
        yield return Lull(Mathf.Max(4f, EatsFor + since - Time.time));
```
NEW
```
        yield return Lull(4f);
        Say("dinner.armour", 0f);
        yield return Eating();
        yield return Lull(Mathf.Max(3f, EatsFor + since - Time.time));
```

## Assets/Scripts/Dinner.cs
OLD
```
if (IsQuiet) Say("dinner.hostplace", 0.4f);
```
NEW
```
if (IsQuiet) Once("dinner.hostplace", 0.4f);
```

## Assets/Scripts/Dinner.cs
OLD
```
if (IsQuiet) Say("dinner.notthatone", 0.4f);
```
NEW
```
if (IsQuiet) Once("dinner.notthatone", 0.4f);
```

## Assets/Scripts/Dinner.cs
OLD
```
            GiveHints();
            yield return null;
```
NEW
```
            Chat();
            GiveHints();
            yield return null;
```

## Assets/Scripts/Dinner.cs
OLD
```
        Say("dinner.permanent", 0.6f);
```
NEW
```
        Say("dinner.laid", 0.6f);
```

## Assets/Scripts/Dinner.cs
OLD
```
        Say("dinner.wrong" + mistakes, 0f);
```
NEW
```
        Say("dinner.wrong" + mistakes, 0f);
        if (mistakes < 3) Once("dinner.closer" + mistakes, 0.5f);
```

## Assets/Scripts/Dinner.cs
OLD
```
    void GiveHints()
    {
```
NEW
```
    // About what they do at the table, when nobody said anything for a moment.
    void Chat()
    {
        if (!IsQuiet || Time.time < quietSince + ChatRest) return;
        if (Now.Tips > 0 && Once("dinner.tipped") || Now.Wiped != 0 && Once("dinner.wiped")) return;
        if (Array.FindAll(new[] { 0, 1, 2, 3 }, Rules.IsRight).Length == 2) Once("dinner.tworight");
    }

    void GiveHints()
    {
```

## Assets/Scripts/Dinner.cs
OLD
```
== DinnerNews.CordBack && IsQuiet) Say("dinner.onthree", 0.4f);
```
NEW
```
== DinnerNews.CordBack && IsQuiet && !Once("dinner.onthree", 0.4f)) Table.Hint("One keeps pushing, the other pulls the cord", 5f);
            if (Now.Board > 0f && IsQuiet) Once("dinner.pushed", 0.6f);
```

## Assets/Editor/DinnerSetup.cs
OLD
```
        "fifth", "onthree", "photo",
```
NEW
```
        "sit", "armour", "tipped", "wiped", "tworight", "laid", "closer1", "closer2", "pushed", "fifth", "onthree", "photo",
```

## Assets/Resources/Parts/rooms2.json
OLD
```
"text":"There is something behind me. I am going to look.","variants":["Let go for a second. I heard feet."]
```
NEW
```
"text":"Behind me! Let go!","variants":["Feet! Let go!","Let go. It is here."]
```

## Assets/Resources/Parts/castle.json
OLD
```
    {"id":"castle.hour20.1","speaker":"Host","scene":"castle","trigger":"","text":"Eight. The oven is awake. So am I.","variants":[]},
```
NEW
```
    {"id":"castle.hour20.1","speaker":"Host","scene":"castle","trigger":"","text":"Eight. The oven is awake. So am I.","variants":[]},
    {"id":"castle.hour20.2","speaker":"Bro","scene":"castle","trigger":"","text":"Nobody told me there was an oven.","variants":[]},
```

## Assets/Resources/Parts/castle.json
OLD
```
    {"id":"castle.hour21.1","speaker":"Host","scene":"castle","trigger":"","text":"Nine. All that walking. It makes such a difference.","variants":[]},
```
NEW
```
    {"id":"castle.hour21.1","speaker":"Host","scene":"castle","trigger":"","text":"Nine. All that walking. It makes such a difference.","variants":[]},
    {"id":"castle.hour21.2","speaker":"Tourist","scene":"castle","trigger":"","text":"That is a compliment! Say thank you!","variants":[]},
```

## Assets/Resources/Parts/castle.json
OLD
```
    {"id":"castle.vent5.2","speaker":"Bro","scene":"castle","trigger":"","text":"I am asking for Pip.","variants":[]},
```
NEW
```
    {"id":"castle.vent5.2","speaker":"Bro","scene":"castle","trigger":"","text":"I am asking for Pip.","variants":[]},
    {"id":"castle.room0.1","speaker":"Tourist","scene":"castle","trigger":"","text":"Is that the big hall? It sounds so empty!","variants":[]},
    {"id":"castle.room0.2","speaker":"Host","scene":"castle","trigger":"","text":"It is not.","variants":[]},
    {"id":"castle.room2.1","speaker":"Tourist","scene":"castle","trigger":"","text":"Squish, squish! Somebody washed the carpet!","variants":[]},
    {"id":"castle.room2.2","speaker":"Bro","scene":"castle","trigger":"","text":"At night? Who washes a carpet at night?","variants":[]},
    {"id":"castle.room2.3","speaker":"Tourist","scene":"castle","trigger":"","text":"Somebody with something to wash!","variants":[]},
    {"id":"castle.room3.1","speaker":"Bro","scene":"castle","trigger":"","text":"Is that a library? Do they have my biography?","variants":[]},
    {"id":"castle.room3.2","speaker":"Tourist","scene":"castle","trigger":"","text":"Yes! It is very thin.","variants":[]},
    {"id":"castle.room3.3","speaker":"Bro","scene":"castle","trigger":"","text":"Lean, Pip. It is called lean.","variants":[]},
    {"id":"castle.room3.4","speaker":"Host","scene":"castle","trigger":"","text":"It has one chapter left.","variants":[]},
    {"id":"castle.room4.1","speaker":"Bro","scene":"castle","trigger":"","text":"Is it getting smaller in there, or am I growing?","variants":[]},
    {"id":"castle.room4.2","speaker":"Tourist","scene":"castle","trigger":"","text":"You are in here with me. You are the same size.","variants":[]},
    {"id":"castle.room4.3","speaker":"Bro","scene":"castle","trigger":"","text":"Look again. I did push-ups.","variants":[]},
    {"id":"castle.room5.1","speaker":"Tourist","scene":"castle","trigger":"","text":"I smell thyme! And bay leaves! What a fancy bath!","variants":[]},
    {"id":"castle.room5.2","speaker":"Bro","scene":"castle","trigger":"","text":"Pip. That is not a bath. That is a recipe.","variants":[]},
    {"id":"castle.room5.3","speaker":"Tourist","scene":"castle","trigger":"","text":"Then I hope there are potatoes!","variants":[]},
    {"id":"castle.room6.1","speaker":"Tourist","scene":"castle","trigger":"","text":"So many chairs! I heard them all turn around!","variants":[]},
    {"id":"castle.room6.2","speaker":"Bro","scene":"castle","trigger":"","text":"Obviously. I have that effect on furniture.","variants":[]},
    {"id":"castle.room6.3","speaker":"Tourist","scene":"castle","trigger":"","text":"But you are in here.","variants":[]},
    {"id":"castle.room6.4","speaker":"Bro","scene":"castle","trigger":"","text":"It is a strong effect.","variants":[]},
    {"id":"castle.room8.1","speaker":"Tourist","scene":"castle","trigger":"","text":"What is that enormous ticking?","variants":[]},
    {"id":"castle.room8.2","speaker":"Bro","scene":"castle","trigger":"","text":"My heart. It is huge. Doctors were jealous.","variants":[]},
    {"id":"castle.room8.3","speaker":"Tourist","scene":"castle","trigger":"","text":"It sounds late.","variants":[]},
    {"id":"castle.room9.1","speaker":"Bro","scene":"castle","trigger":"","text":"Is that the gallery? Which wall am I on?","variants":[]},
    {"id":"castle.room9.2","speaker":"Host","scene":"castle","trigger":"","text":"None yet. I am still measuring.","variants":[]},
    {"id":"castle.room9.3","speaker":"Bro","scene":"castle","trigger":"","text":"Wide, sir. Measure wide.","variants":[]},
    {"id":"castle.room11.1","speaker":"Bro","scene":"castle","trigger":"","text":"Do you smell that? That is protein.","variants":[]},
    {"id":"castle.room11.2","speaker":"Tourist","scene":"castle","trigger":"","text":"I smell candles. And a little bit of shoe.","variants":[]},
    {"id":"castle.room11.3","speaker":"Bro","scene":"castle","trigger":"","text":"Shoe is also protein.","variants":[]},
    {"id":"castle.solved1.1","speaker":"Tourist","scene":"castle","trigger":"","text":"A bell! Did you two win something?","variants":[]},
    {"id":"castle.solved1.2","speaker":"Bro","scene":"castle","trigger":"","text":"In my gym the bell means you lifted enough.","variants":[]},
    {"id":"castle.solved1.3","speaker":"Tourist","scene":"castle","trigger":"","text":"When did you hear it?","variants":[]},
    {"id":"castle.solved1.4","speaker":"Bro","scene":"castle","trigger":"","text":"Any day now.","variants":[]},
    {"id":"castle.solved2.1","speaker":"Host","scene":"castle","trigger":"","text":"Another candle. You are such bright guests.","variants":[]},
    {"id":"castle.solved2.2","speaker":"Bro","scene":"castle","trigger":"","text":"I am also bright, sir. In the right light.","variants":[]},
    {"id":"castle.solved2.3","speaker":"Host","scene":"castle","trigger":"","text":"We will find you one.","variants":[]},
    {"id":"castle.solved3.1","speaker":"Bro","scene":"castle","trigger":"","text":"That was the last candle! Now you come and get us!","variants":[]},
    {"id":"castle.solved3.2","speaker":"Host","scene":"castle","trigger":"","text":"First, dinner.","variants":[]},
    {"id":"castle.solved3.3","speaker":"Bro","scene":"castle","trigger":"","text":"...Pip. He is in our wall.","variants":[]},
    {"id":"castle.solved3.4","speaker":"Tourist","scene":"castle","trigger":"","text":"I know! I said good night to him.","variants":[]},
    {"id":"castle.failed1.1","speaker":"Bro","scene":"castle","trigger":"","text":"I heard that. What broke?","variants":[]},
    {"id":"castle.failed1.2","speaker":"Tourist","scene":"castle","trigger":"","text":"Nothing broke! It only sounded very wrong!","variants":[]},
    {"id":"castle.failed1.3","speaker":"Bro","scene":"castle","trigger":"","text":"I also sound like that when I do it right.","variants":[]},
    {"id":"castle.failed2.1","speaker":"Host","scene":"castle","trigger":"","text":"Do try again. Better guests have failed at that.","variants":[]},
    {"id":"castle.failed2.2","speaker":"Tourist","scene":"castle","trigger":"","text":"And did they learn it in the end?","variants":[]},
    {"id":"castle.failed2.3","speaker":"Host","scene":"castle","trigger":"","text":"They stopped asking.","variants":[]},
    {"id":"castle.slow1.1","speaker":"Tourist","scene":"castle","trigger":"","text":"They have been in there so long!","variants":[]},
    {"id":"castle.slow1.2","speaker":"Bro","scene":"castle","trigger":"","text":"They are resting between sets. Respect it.","variants":[]},
    {"id":"castle.slow1.3","speaker":"Tourist","scene":"castle","trigger":"","text":"How long do you rest?","variants":[]},
    {"id":"castle.slow1.4","speaker":"Bro","scene":"castle","trigger":"","text":"Since March.","variants":[]},
    {"id":"castle.slow2.1","speaker":"Host","scene":"castle","trigger":"","text":"No hurry. The sauce needs another hour.","variants":[]},
    {"id":"castle.slow2.2","speaker":"Bro","scene":"castle","trigger":"","text":"Sir, what is in the sauce?","variants":[]},
    {"id":"castle.slow2.3","speaker":"Host","scene":"castle","trigger":"","text":"Nobody you know.","variants":[]},
    {"id":"castle.loud.1","speaker":"Bro","scene":"castle","trigger":"","text":"Who screamed? That was really high.","variants":[]},
    {"id":"castle.loud.2","speaker":"Tourist","scene":"castle","trigger":"","text":"I thought it was you!","variants":[]},
    {"id":"castle.loud.3","speaker":"Bro","scene":"castle","trigger":"","text":"Mine are higher.","variants":[]},
    {"id":"castle.slam.1","speaker":"Bro","scene":"castle","trigger":"","text":"Easy on the doors! Some of us are hiding!","variants":[]},
    {"id":"castle.slam.2","speaker":"Tourist","scene":"castle","trigger":"","text":"From what?","variants":[]},
    {"id":"castle.slam.3","speaker":"Bro","scene":"castle","trigger":"","text":"From the doors, Pip.","variants":[]},
    {"id":"castle.carried.1","speaker":"Tourist","scene":"castle","trigger":"","text":"What did you carry just now? It was giggling!","variants":[]},
    {"id":"castle.carried.2","speaker":"Bro","scene":"castle","trigger":"","text":"Never carry a thing that giggles. I have a nephew.","variants":[]},
```

## Assets/Resources/Parts/dinner.json
OLD
```
    {"id":"dinner.entrance.1","speaker":"Bro","scene":"dining","trigger":"dinner.entrance","text":"Now that is an entrance.","variants":[]},
```
NEW
```
    {"id":"dinner.entrance.1","speaker":"Bro","scene":"dining","trigger":"dinner.entrance","text":"Now that is an entrance.","variants":[]},
    {"id":"dinner.entrance.2","speaker":"Tourist","scene":"dining","trigger":"","text":"You came in lying down! So relaxed!","variants":[]},
    {"id":"dinner.entrance.3","speaker":"Host","scene":"dining","trigger":"","text":"Guests who are on time may walk.","variants":[]},
    {"id":"dinner.sit.1","speaker":"Tourist","scene":"dining","trigger":"","text":"Come and sit! There is nobody on those two plates!","variants":[]},
    {"id":"dinner.sit.2","speaker":"Host","scene":"dining","trigger":"","text":"Not yet.","variants":[]},
```

## Assets/Resources/Parts/dinner.json
OLD
```
    {"id":"dinner.untie.2","speaker":"Bro","scene":"dining","trigger":"","text":"He kept me a seat. He dusted it. By hand.","variants":[]},
```
NEW
```
    {"id":"dinner.untie.2","speaker":"Bro","scene":"dining","trigger":"","text":"He kept me a seat. He dusted it. By hand.","variants":[]},
    {"id":"dinner.untie.3","speaker":"Tourist","scene":"dining","trigger":"","text":"My chair has a name on it! It is not mine.","variants":[]},
    {"id":"dinner.untie.4","speaker":"Host","scene":"dining","trigger":"","text":"It is a second-hand chair.","variants":[]},
```

## Assets/Resources/Parts/dinner.json
OLD
```
    {"id":"dinner.saving.1","speaker":"Host","scene":"dining","trigger":"dinner.saving","text":"I am saving myself for breakfast.","variants":[]},
```
NEW
```
    {"id":"dinner.saving.1","speaker":"Host","scene":"dining","trigger":"dinner.saving","text":"I am saving myself for breakfast.","variants":[]},
    {"id":"dinner.armour.1","speaker":"Bro","scene":"dining","trigger":"","text":"Do not look now. The third saucepan is staring at me.","variants":[]},
    {"id":"dinner.armour.2","speaker":"Tourist","scene":"dining","trigger":"","text":"That one has no head.","variants":[]},
    {"id":"dinner.armour.3","speaker":"Bro","scene":"dining","trigger":"","text":"I know what I felt.","variants":[]},
```

## Assets/Resources/Parts/dinner.json
OLD
```
    {"id":"dinner.noteating.1","speaker":"Host","scene":"dining","trigger":"dinner.noteating","text":"Not hungry? It does not mind waiting. It has stopped minding.","variants":[]},
```
NEW
```
    {"id":"dinner.noteating.1","speaker":"Host","scene":"dining","trigger":"dinner.noteating","text":"Not hungry? It does not mind waiting. It has stopped minding.","variants":[]},
    {"id":"dinner.noteating.2","speaker":"Bro","scene":"dining","trigger":"","text":"I am not eating either. I am chewing near it.","variants":[]},
```

## Assets/Resources/Parts/dinner.json
OLD
```
    {"id":"dinner.eatenall.1","speaker":"Host","scene":"dining","trigger":"dinner.eatenall","text":"All of it. He would be so proud.","variants":[]},
```
NEW
```
    {"id":"dinner.eatenall.1","speaker":"Host","scene":"dining","trigger":"dinner.eatenall","text":"All of it. He would be so proud.","variants":[]},
    {"id":"dinner.eatenall.2","speaker":"Tourist","scene":"dining","trigger":"","text":"Even the bit that waved!","variants":[]},
```

## Assets/Resources/Parts/dinner.json
OLD
```
    {"id":"dinner.anychair.1","speaker":"Host","scene":"dining","trigger":"dinner.anychair","text":"Take any chair. They are all somebody's.","variants":[]},
```
NEW
```
    {"id":"dinner.anychair.1","speaker":"Host","scene":"dining","trigger":"dinner.anychair","text":"Take any chair. They are all somebody's.","variants":[]},
    {"id":"dinner.anychair.2","speaker":"Bro","scene":"dining","trigger":"","text":"Not this one. I got it warm. It took all evening.","variants":[]},
```

## Assets/Resources/Parts/dinner.json
OLD
```
    {"id":"dinner.toast.1","speaker":"Host","scene":"dining","trigger":"dinner.toast","text":"To the guests. There is no dinner without them.","variants":[]},
```
NEW
```
    {"id":"dinner.toast.1","speaker":"Host","scene":"dining","trigger":"dinner.toast","text":"To the guests. There is no dinner without them.","variants":[]},
    {"id":"dinner.toast.2","speaker":"Tourist","scene":"dining","trigger":"","text":"To us! Wait. Are we the guests or the dinner?","variants":[]},
    {"id":"dinner.toast.3","speaker":"Host","scene":"dining","trigger":"","text":"Cheers.","variants":[]},
```

## Assets/Resources/Parts/dinner.json
OLD
```
    {"id":"dinner.rooms.2","speaker":"Bro","scene":"dining","trigger":"","text":"Finally! Something I am good at!","variants":[]},
```
NEW
```
    {"id":"dinner.rooms.2","speaker":"Bro","scene":"dining","trigger":"","text":"Finally! Something I am good at!","variants":[]},
    {"id":"dinner.rooms.3","speaker":"Tourist","scene":"dining","trigger":"","text":"You got locked in a shower once.","variants":[]},
    {"id":"dinner.rooms.4","speaker":"Bro","scene":"dining","trigger":"","text":"From the inside. Nobody trains for that.","variants":[]},
```

## Assets/Resources/Parts/dinner.json
OLD
```
    {"id":"dinner.seat.1","speaker":"Host","scene":"dining","trigger":"dinner.seat","text":"Four guests tonight. Seat them nicely.","variants":[]},
```
NEW
```
    {"id":"dinner.seat.1","speaker":"Host","scene":"dining","trigger":"dinner.seat","text":"Four guests tonight. Seat them nicely.","variants":[]},
    {"id":"dinner.seat.2","speaker":"Tourist","scene":"dining","trigger":"","text":"What if somebody sits in the wrong place?","variants":[]},
    {"id":"dinner.seat.3","speaker":"Host","scene":"dining","trigger":"","text":"Then we try again. I have plenty of chairs.","variants":[]},
    {"id":"dinner.tipped.1","speaker":"Host","scene":"dining","trigger":"","text":"Do put that chair back. Somebody is using it.","variants":[]},
    {"id":"dinner.tipped.2","speaker":"Tourist","scene":"dining","trigger":"","text":"There is nobody on it!","variants":[]},
    {"id":"dinner.tipped.3","speaker":"Host","scene":"dining","trigger":"","text":"Do not say that so loudly.","variants":[]},
    {"id":"dinner.wiped.1","speaker":"Host","scene":"dining","trigger":"","text":"Shoes on the table. We are getting there.","variants":[]},
    {"id":"dinner.wiped.2","speaker":"Bro","scene":"dining","trigger":"","text":"Getting where? Pip. Getting where?","variants":[]},
    {"id":"dinner.tworight.1","speaker":"Tourist","scene":"dining","trigger":"","text":"Two already! You are so good at this!","variants":[]},
    {"id":"dinner.tworight.2","speaker":"Bro","scene":"dining","trigger":"","text":"I loosened them up with my eyes.","variants":[]},
```

## Assets/Resources/Parts/dinner.json
OLD
```
    {"id":"dinner.notthatone.1","speaker":"Host","scene":"dining","trigger":"dinner.notthatone","text":"Not that one. It has had a long day.","variants":[]},
```
NEW
```
    {"id":"dinner.notthatone.1","speaker":"Host","scene":"dining","trigger":"dinner.notthatone","text":"Not that one. It has had a long day.","variants":[]},
    {"id":"dinner.notthatone.2","speaker":"Tourist","scene":"dining","trigger":"","text":"It snores just like you!","variants":[]},
    {"id":"dinner.notthatone.3","speaker":"Bro","scene":"dining","trigger":"","text":"I do not snore. I lift in my sleep.","variants":[]},
```

## Assets/Resources/Parts/dinner.json
OLD
```
    {"id":"dinner.wrong4.1","speaker":"Host","scene":"dining","trigger":"dinner.wrong4","text":"Now we are all very close.","variants":[]},
```
NEW
```
    {"id":"dinner.wrong4.1","speaker":"Host","scene":"dining","trigger":"dinner.wrong4","text":"Now we are all very close.","variants":[]},
    {"id":"dinner.closer1.1","speaker":"Bro","scene":"dining","trigger":"","text":"He was over there. Pip. He was over there.","variants":[]},
    {"id":"dinner.closer1.2","speaker":"Tourist","scene":"dining","trigger":"","text":"He must really like you!","variants":[]},
    {"id":"dinner.closer2.1","speaker":"Tourist","scene":"dining","trigger":"","text":"Now I can see every single tooth!","variants":[]},
    {"id":"dinner.closer2.2","speaker":"Bro","scene":"dining","trigger":"","text":"How many is every?","variants":[]},
```

## Assets/Resources/Parts/dinner.json
OLD
```
    {"id":"dinner.permanent.1","speaker":"Host","scene":"dining","trigger":"dinner.permanent","text":"There. Doesn't that feel permanent.","variants":[]},
```
NEW
```
    {"id":"dinner.permanent.1","speaker":"Host","scene":"dining","trigger":"dinner.permanent","text":"There. Doesn't that feel permanent.","variants":[]},
    {"id":"dinner.laid.1","speaker":"Host","scene":"dining","trigger":"","text":"Everybody in their place. I could cry.","variants":[]},
    {"id":"dinner.laid.2","speaker":"Bro","scene":"dining","trigger":"","text":"Why did my chair just click?","variants":[]},
```

## Assets/Resources/Parts/dinner.json
OLD
```
    {"id":"dinner.idle.1","speaker":"Bro","scene":"dining","trigger":"dinner.idle","text":"I would help, but I am very comfortable. And very scared.","variants":[]},
```
NEW
```
    {"id":"dinner.idle.1","speaker":"Bro","scene":"dining","trigger":"dinner.idle","text":"I would help, but I am very comfortable. And very scared.","variants":[]},
    {"id":"dinner.idle.2","speaker":"Host","scene":"dining","trigger":"","text":"That is the gravy.","variants":[]},
```

## Assets/Resources/Parts/dinner.json
OLD
```
    {"id":"dinner.pee.1","speaker":"Tourist","scene":"dining","trigger":"dinner.pee","text":"I have to pee, but I do not want to miss anything!","variants":[]},
```
NEW
```
    {"id":"dinner.pee.1","speaker":"Tourist","scene":"dining","trigger":"dinner.pee","text":"I have to pee, but I do not want to miss anything!","variants":[]},
    {"id":"dinner.pee.2","speaker":"Host","scene":"dining","trigger":"","text":"Do stay. The corridor is longer at night.","variants":[]},
```

## Assets/Resources/Parts/dinner.json
OLD
```
    {"id":"dinner.fifth.3","speaker":"Tourist","scene":"dining","trigger":"","text":"Aww. He is so humble.","variants":[]},
```
NEW
```
    {"id":"dinner.fifth.3","speaker":"Tourist","scene":"dining","trigger":"","text":"Aww. He is so humble.","variants":[]},
    {"id":"dinner.pushed.1","speaker":"Bro","scene":"dining","trigger":"","text":"Push from the legs! That is all I know about life.","variants":[]},
    {"id":"dinner.pushed.2","speaker":"Tourist","scene":"dining","trigger":"","text":"It is on your business card.","variants":[]},
```
