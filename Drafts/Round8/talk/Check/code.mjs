export function code(edit) {
    // ---- How long somebody has to read
    edit('Scripts/Plan.cs', `    public string Text;
    // The friends chatter, the others take their time.
    public float Length => Text.Length / (Who >= Speaker.Host ? 15f : 19.5f) + 0.15f;`, `    public string Text;
    // In the game somebody reads along; in the film everything is said to the picture.
    public bool IsRead;
    // The friends chatter, the others take their time.
    public float Length => Text.Length / (Who >= Speaker.Host ? IsRead ? 14f : 15f : IsRead ? 16f : 19.5f) + 0.15f;
    // How long the words stay on the screen, and so how long nobody else speaks.
    public float Shown => Mathf.Max(1.8f, Text.Length / 13f + 0.5f);`);
    edit('Scripts/Lines.cs', `new Line { Who = Who, Text = variant`, `new Line { Who = Who, IsRead = true, Text = variant`);
    edit('Scripts/Stage.cs', `since < line.Length + 0.7f;`, `since < line.Shown;`);
    edit('Scripts/StoryLinks.cs', `entry.Say(variant).Length + 0.3f;`, `entry.Say(variant).Shown + Teller.Breath;`);
    edit('Scripts/NpcCast.cs', `Seconds = entry.Say(k).Length });`, `Seconds = entry.Say(k).Shown });`);
    edit('Scripts/NpcCast.cs', `world.Talk.Hush(line.Length, who,`, `world.Talk.Hush(line.Shown, who,`);
    edit('Scripts/Teller.cs', `using System.Collections.Generic;
using UnityEngine;`, `using System.Collections.Generic;
using System.Linq;
using UnityEngine;`);
    edit('Scripts/Teller.cs', `    protected const float SurelyBlack = 0.6f;`, `    protected const float SurelyBlack = 0.6f;
    // Before somebody else speaks.
    public const float Breath = 0.25f;`);
    edit('Scripts/Teller.cs', `    readonly HashSet<Act> known = new HashSet<Act>();`, `    readonly HashSet<Act> known = new HashSet<Act>();
    // The ways of saying something that were used, also in the parts before this one.
    static readonly HashSet<(int line, int variant)> used = new HashSet<(int, int)>();`);
    edit('Scripts/Teller.cs', `        if (next.Count == 0 || Time.time < quietSince + next.Peek().Gap || Time.time < StoryLinks.ChatsUntil) return;
        Said now = next.Dequeue();
        Lines.Entry entry = Lines.All[now.Line];
        (State.Line, State.Variant) = (now.Line, UnityEngine.Random.Range(0, entry.Ways));`, `        if (next.Count == 0 || Time.time < StoryLinks.ChatsUntil) return;
        Said now = next.Peek();
        Lines.Entry entry = Lines.All[now.Line];
        if (Time.time < quietSince + (entry.Who == Lines.All[State.Line].Who ? now.Gap : Mathf.Max(now.Gap, Breath))) return;
        next.Dequeue();
        (State.Line, State.Variant) = (now.Line, Unused(now.Line, entry.Ways));`);
    edit('Scripts/Teller.cs', `        quietSince = Time.time + line.Length + 0.3f;
    }`, `        quietSince = Time.time + line.Shown;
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
    static void Forget() => used.Clear();`);

    // ---- What a room tells the evening
    edit('Scripts/RoomGame.cs', `    public static event Action<string> Wanted;

    public static void Say(string group) => Wanted?.Invoke(group);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Wanted = null;`, `    const float Listens = 1.5f;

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
    static void Clear() => (Wanted, Warned, Happened, busyUntil) = (null, null, null, 0f);`);
    edit('Scripts/RoomGame.cs', `    int lastStep = -1;`, `    int lastStep = -1, lastFails = -1;`);
    edit('Scripts/RoomGame.cs', `    protected abstract int Progress { get; }`, `    protected abstract int Progress { get; }
    // Goes up with everything that went wrong.
    protected virtual int Fails => 0;`);
    edit('Scripts/RoomGame.cs', `        if (isJudge) Decide(delta);`, `        if (isJudge)
        {
            Decide(delta);
            Report();
        }`);
    edit('Scripts/RoomGame.cs', `    void CatchUp()
    {`, `    void Report()
    {
        if (Seat(0) != null || Seat(1) != null) RoomTalk.Work();
        if (lastFails >= 0 && Fails > lastFails) RoomTalk.Tell("failed");
        lastFails = Fails;
    }

    void CatchUp()
    {`);
    edit('Scripts/BathGame.cs', `    protected override int Progress => State.Pulls;`, `    protected override int Progress => State.Pulls;
    protected override int Fails => State.Slips;`);
    edit('Scripts/BathGame.cs', `RoomTalk.Say("rooms.bath.behind");`, `RoomTalk.Warn("rooms.bath.behind");`);
    edit('Scripts/ClockGame.cs', `State.Hour + (State.Left > 0f ? 1 : 0);`, `State.Hour + (State.Left > 0f ? 1 : 0);
    protected override int Fails => State.Late;`);
    edit('Scripts/ClockGame.cs', `        if (rules.Step(delta)) Changed();
        for (int i`, `        if (rules.Step(delta)) Changed();
        // In a hurry, or while the castle holds its breath.
        if (State.Left > 0f || State.Breath > 0f) RoomTalk.Work();
        for (int i`);
    edit('Scripts/GalleryGame.cs', `(State.Carrier >= 0 ? 2 : State.Lifter >= 0 ? 1 : 0);`, `(State.Carrier >= 0 ? 2 : State.Lifter >= 0 ? 1 : 0);
    protected override int Fails => State.Caught;`);
    edit('Scripts/GalleryGame.cs', `        float fastest = 0f;
        for (int i`, `        float fastest = 0f;
        // The creak before they look has to be heard.
        if (State.Carrier >= 0) RoomTalk.Work();
        for (int i`);
    edit('Scripts/GalleryGame.cs', `        Sound("Hook rail", Photos[hung - 1].position);`, `        Sound("Hook rail", Photos[hung - 1].position);
        if (Decides && !IsCatchingUp) RoomTalk.Tell("carried");`);
    edit('Scripts/LibraryGame.cs', `    protected override int Progress => State.Found;`, `    protected override int Progress => State.Found;
    protected override int Fails => State.Wrong;`);
    edit('Scripts/LibraryGame.cs', `RoomTalk.Say("rooms.library.here");`, `RoomTalk.Warn("rooms.library.here");`);
    edit('Scripts/LibraryGame.cs', `RoomTalk.Say(off > 0f ? `, `RoomTalk.Warn(off > 0f ? `);
    edit('Scripts/BentGame.cs', `        if (!IsHere(0) || !IsHere(1)) return;`, `        if (!IsHere(0) || !IsHere(1)) return;
        // Here the silence is the game.
        if (!IsDone) RoomTalk.Work();`);

    // ---- The evening
    edit('Scripts/CastleRules.cs', `    public int Talks;`, `    public int Talks;
    // One bit for every chat they had, see Chats.
    public int Chatted;`);
    edit('Scripts/Moving.cs', `State.Solved, State.Rugs, State.Talks);`, `State.Solved, State.Rugs, State.Talks, State.Chatted);`);
    edit('Scripts/Evening.cs', `LampEvery = 4f, TalkRest = 20f,`, `LampEvery = 4f, TalkRest = 15f, SlowAfter = 75f,`);
    edit('Scripts/Evening.cs', `StaredAt = 12f, VisitLasts = 30f;`, `StaredAt = 12f, VisitLasts = 30f, Loud = 0.8f, NobodySpeaks = 16f;`);
    edit('Scripts/Evening.cs', `    float silentUntil, stillFor, tautFor;`, `    float silentUntil, stillFor, tautFor, restUntil, slowFor;
    Chats chats;
    bool isChatting, wasSlammed;
    int chatRoom, chatHour, lastRoom = -1, wasSolved;`);
    edit('Scripts/Evening.cs', `    bool IsCalm => IsQuiet && Time.time > silentUntil && Now.Mouth == Mouth.Near;`, `    bool IsCalm => IsQuiet && Time.time > silentUntil && Now.Mouth == Mouth.Near && !RoomTalk.IsBusy && Now.Struck < Ring.Midnight;
    // Not while he stands there, and not while something waits behind a door.
    bool MayChat => IsCalm && Time.time > restUntil && !State.IsHostHere && Now.Port < 0 && !Castle.IsAtTable;`);
    edit('Scripts/Evening.cs', `        Tune.Slider("Castle/The host turns up after (s)"`, `        Tune.Slider("Castle/Friends find you slow after (s)", () => SlowAfter, v => SlowAfter = v, 5f, 300f);
        Tune.Slider("Castle/The host turns up after (s)"`);
    edit('Scripts/Evening.cs', `        RoomTalk.Wanted += Room;
`, `        RoomTalk.Wanted += Room;
        RoomTalk.Warned += Warn;
        RoomTalk.Happened += Remember;
        (chats, wasSolved) = (new Chats(Now), CastleRules.Count(Now.Solved));
`);
    edit('Scripts/Evening.cs', `    void OnDestroy() => RoomTalk.Wanted -= Room;`, `    void OnDestroy()
    {
        RoomTalk.Wanted -= Room;
        RoomTalk.Warned -= Warn;
        RoomTalk.Happened -= Remember;
    }`);
    edit('Scripts/Evening.cs', `        if (!Now.IsOver) Say(group, 0f);
    }`, `        if (Now.IsOver) return;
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
    }`);
    edit('Scripts/Evening.cs', `        StandStill();
        Discuss();
    }`, `        StandStill();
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
    }`);
    edit('Scripts/Evening.cs', `            if (told == Ring.Midnight) break;`, `            if (told == Ring.Midnight) break;
            silentUntil = Mathf.Max(silentUntil, Time.time + (told - 12) * Moving.Stroke + 3f);`);
    edit('Scripts/Evening.cs', `            yield return new WaitForSeconds(3f);
            yield return new WaitUntil(() => IsCalm);
`, `            yield return new WaitForSeconds(3f);
            yield return new WaitUntil(() => MayChat);
            restUntil = float.MaxValue;
`);
    edit('Scripts/Evening.cs', `            yield return new WaitForSeconds(TalkRest);`, `            restUntil = Time.time + TalkRest;`);
    edit('Scripts/Evening.cs', `        Now.FeltTug = true;`, `        Now.FeltTug = true;
        silentUntil = Mathf.Max(silentUntil, Time.time + NobodySpeaks);`);
    edit('Scripts/Evening.cs', `            silentUntil = Time.time + 30f;`, `            silentUntil = Mathf.Max(silentUntil, Time.time + 30f);`);

    // ---- The dinner
    edit('Scripts/Dinner.cs', `NearFront = -11f, Low = 0.6f;`, `NearFront = -11f, Low = 0.6f, ChatRest = 2.5f;`);
    edit('Scripts/Dinner.cs', `Say("dinner.late", 0.5f);`, `Say("dinner.late", 0f);`);
    edit('Scripts/Dinner.cs', `Say("dinner.drag", 0.2f);`, `Say("dinner.drag", 0f);`);
    edit('Scripts/Dinner.cs', `        for (float t = 0f; t < 14f && Now.Seats[0] < 0 && Now.Seats[1] < 0; t += Time.deltaTime) yield return null;`, `        for (float t = 0f; t < 14f && Now.Seats[0] < 0 && Now.Seats[1] < 0; t += Time.deltaTime)
        {
            if (t > 7f) Once("dinner.sit");
            yield return null;
        }`);
    edit('Scripts/Dinner.cs', `        yield return Lull(Mathf.Max(4f, EatsFor + since - Time.time));`, `        yield return Lull(4f);
        Say("dinner.armour", 0f);
        yield return Eating();
        yield return Lull(Mathf.Max(3f, EatsFor + since - Time.time));`);
    edit('Scripts/Dinner.cs', `if (IsQuiet) Say("dinner.hostplace", 0.4f);`, `if (IsQuiet) Once("dinner.hostplace", 0.4f);`);
    edit('Scripts/Dinner.cs', `if (IsQuiet) Say("dinner.notthatone", 0.4f);`, `if (IsQuiet) Once("dinner.notthatone", 0.4f);`);
    edit('Scripts/Dinner.cs', `            GiveHints();
            yield return null;`, `            Chat();
            GiveHints();
            yield return null;`);
    edit('Scripts/Dinner.cs', `        Say("dinner.permanent", 0.6f);`, `        Say("dinner.laid", 0.6f);`);
    edit('Scripts/Dinner.cs', `        Say("dinner.wrong" + mistakes, 0f);`, `        Say("dinner.wrong" + mistakes, 0f);
        if (mistakes < 3) Once("dinner.closer" + mistakes, 0.5f);`);
    edit('Scripts/Dinner.cs', `    void GiveHints()
    {`, `    // About what they do at the table, when nobody said anything for a moment.
    void Chat()
    {
        if (!IsQuiet || Time.time < quietSince + ChatRest) return;
        if (Now.Tips > 0 && Once("dinner.tipped") || Now.Wiped != 0 && Once("dinner.wiped")) return;
        if (Array.FindAll(new[] { 0, 1, 2, 3 }, Rules.IsRight).Length == 2) Once("dinner.tworight");
    }

    void GiveHints()
    {`);
    edit('Scripts/Dinner.cs', `== DinnerNews.CordBack && IsQuiet) Say("dinner.onthree", 0.4f);`, `== DinnerNews.CordBack && IsQuiet && !Once("dinner.onthree", 0.4f)) Table.Hint("One keeps pushing, the other pulls the cord", 5f);
            if (Now.Board > 0f && IsQuiet) Once("dinner.pushed", 0.6f);`);
    edit('Editor/DinnerSetup.cs', `        "fifth", "onthree", "photo",`, `        "sit", "armour", "tipped", "wiped", "tworight", "laid", "closer1", "closer2", "pushed", "fifth", "onthree", "photo",`);
}
