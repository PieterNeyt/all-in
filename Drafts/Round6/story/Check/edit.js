// One-off: makes the drafts out of the originals.
const fs = require('fs');
const root = process.argv[2], to = root + '/Drafts/Round6/story/';
function edit(path, pairs) {
    let s = fs.readFileSync(root + '/' + path, 'utf8').replace(/\r\n/g, '\n');
    for (const [a, b] of pairs) {
        if (s.split(a).length !== 2) throw new Error(path + ': ' + (s.split(a).length - 1) + 'x ' + a.slice(0, 80));
        s = s.replace(a, () => b);
    }
    fs.writeFileSync(to + path, s);
}
edit('Assets/Scripts/StoryLinks.cs', [[`    void GoInto(Vector3 place);
`, `    void GoInto(Vector3 place);
    // Walks there, turns the way the spot faces and does this for so long. Stays until it is sent somewhere else.
    void Perform(Transform spot, NpcAct act, float seconds);
`]]);
edit('Assets/Scripts/Npc.cs', [[`    public void GoInto(Vector3 place) => mind.GoInto(place);
`, `    public void GoInto(Vector3 place) => mind.GoInto(place);

    public void Perform(Transform spot, NpcAct act, float seconds) => mind.Perform(spot.position, spot.eulerAngles.y, act, seconds);
`]]);
edit('Assets/Scripts/NpcMind.cs', [
    [`    Vector3? order, seat;
`, `    Vector3? order, seat;
    (float turn, NpcAct act, float seconds)? task; // what to do at the place of the order
`],
    [`        (chosen, order) = (whom, null);`, `        (chosen, order, task) = (whom, null, null);`],
    [`        (order, goal, orderedAt, lost, guarded) = (place, place, world.Time, 0f, 0f);
        if (Doing != NpcDoing.Rise) Go(NpcDoing.Go);
    }
`, `        (order, goal, orderedAt, lost, guarded, task) = (place, place, world.Time, 0f, 0f, null);
        if (Doing != NpcDoing.Rise) Go(NpcDoing.Go);
    }

    public void Perform(Vector3 place, float turn, NpcAct act, float seconds)
    {
        GoInto(place);
        task = (turn, act, seconds);
    }
`],
    [`        (seat, seatTurn, Seat, order, orderedAt, lost) = (place, turn, high, null, world.Time, 0f);`, `        (seat, seatTurn, Seat, order, task, orderedAt, lost) = (place, turn, high, null, null, world.Time, 0f);`],
    [`                    Stand(1e9f);
                    // Turned to who brought them here.
                    (faced, faces) = (Leader.Place, true);
`, `                    Stand(1e9f);
                    // Turned to who brought them here, or to what they came for.
                    (faced, faces) = (Leader.Place, true);
                    if (task == null) break;
                    faced = me + Turned(Vector3.forward, task.Value.turn) * 3f;
                    Begin(task.Value.act, task.Value.seconds);
`],
]);
edit('Assets/Scripts/Teller.cs', [
    [`HostSpeed = 1.8f,`, `HostSpeed = 1.3f,`],
    [`    // So many times as fast as he walks, and how long he waits for somebody before they are warned and brought.
    const float Fleeing = 5f, Warned = 4f, Brought = 7f;`, `    // How fast he runs away, and how long he waits for somebody before they are warned and brought.
    const float Fleeing = 9f, Warned = 4f, Brought = 7f;`],
    [`    readonly Queue<Act> noticed = new Queue<Act>();`, `    readonly List<Act> noticed = new List<Act>();`],
    [`    protected IEnumerator PointAt(Transform thing, string group)
    {
        (State.Gesture, State.PointsAt) = (Gesture.Point, thing.position);`, `    protected IEnumerator PointAt(Transform thing, string group)
    {
        yield return Face(() => thing.position);
        (State.Gesture, State.PointsAt) = (Gesture.Point, thing.position);`],
    [`        State.IsHostWalking = false;
        // Turns around on the spot, like something on a music box.
        for (float off = 180f, t = 0f; Mathf.Abs(off) > 1f && t < 2f; t += Time.deltaTime)
        {
            off = Mathf.DeltaAngle(State.HostTurn, TurnTo(Nearest(State.HostAt).transform.position));
            State.HostTurn += Mathf.Clamp(off, -HostTurning * Time.deltaTime, HostTurning * Time.deltaTime);
            yield return null;
        }
    }
`, `        State.IsHostWalking = false;
        yield return FaceNearest();
    }

    protected IEnumerator FaceNearest() => Face(() => Nearest(State.HostAt).transform.position);

    // Turns around on the spot, like something on a music box.
    IEnumerator Face(Func<Vector3> place)
    {
        for (float off = 180f, t = 0f; Mathf.Abs(off) > 1f && t < 2f; t += Time.deltaTime)
        {
            off = Mathf.DeltaAngle(State.HostTurn, TurnTo(place()));
            State.HostTurn += Mathf.Clamp(off, -HostTurning * Time.deltaTime, HostTurning * Time.deltaTime);
            yield return null;
        }
    }
`],
    [`gone + HostSpeed * Fleeing * Time.deltaTime`, `gone + Fleeing * Time.deltaTime`],
    [`!State.IsHushed) Say(noticed.Dequeue().ToString().ToLowerInvariant(), 0f);`, `!State.IsHushed)
        {
            Say(NameOf(noticed[0]), 0f);
            noticed.RemoveAt(0);
        }`],
    [`        if (isTelling && known.Add(act)) noticed.Enqueue(act);
    }
`, `        if (isTelling && known.Add(act)) noticed.Add(act);
    }

    static string NameOf(Act act) => act.ToString().ToLowerInvariant();

    protected bool HasDone(Act act) => known.Contains(act);

    // Says something about it now instead of later, when they did it and he has not said so yet.
    protected void SayAbout(Act act, float gap)
    {
        if (noticed.Remove(act)) Say(NameOf(act), gap);
    }
`],
]);
edit('Assets/Scripts/Story.cs', [
    [`    public Chapter From;
`, `    public Chapter From;

    bool arePlaying;
`],
    [`    const float FriendsWalk = 7f;
`, `    const float FriendsWalk = 7f;
    // Free time in the hall. Whoever calls him sees him sooner.
    const float FreeTime = 45f, Soonest = 25f, Upstairs = 1.5f;
    // How long the story waits for friends who cross the hall, and for guests who look at their room.
    const float FriendsCross = 7f, LookingAround = 5f;
`],
    [`    public Transform[] FriendPlaces; // inside their room, in the order of StoryLinks.Friends
`, `    public Transform[] FriendPlaces; // inside their room, in the order of StoryLinks.Friends
    // What the friends do in the hall, in the same order: a sofa, the cases of other guests, and listening to him.
    public Transform[] AtSofa, AtCases, AtWelcome;
    public Transform HisChair; // in the bedroom
`],
    [`    // One joke, and then it gets too quiet.
    IEnumerator Arrive()
    {
        Say("hall", 1.5f);
        yield return Quiet();
        State.IsHushed = true;
        yield return new WaitForSeconds(1.2f);
    }

    IEnumerator Welcome()
    {
`, `    // The friends keep themselves busy while the players look around, and then it gets too quiet.
    IEnumerator Arrive()
    {
        arePlaying = true;
        Coroutine playing = StartCoroutine(PlayAround());
        // Everybody gets to the last squat, unless he is called.
        for (float t = 0f; (t < FreeTime || arePlaying) && !(t > Soonest && IsCalled); t += Time.deltaTime) yield return null;
        StopCoroutine(playing);
        Interrupt();
        yield return Quiet();
        State.IsHushed = true;
        yield return new WaitForSeconds(1.2f);
    }

    bool IsCalled => HasDone(Act.RangBell) || Players.Exists(p => p.transform.position.y > Foot.position.y + Upstairs);

    IEnumerator PlayAround()
    {
        Say("hall", 0.8f);
        yield return Quiet();
        yield return new WaitForSeconds(1f);
        Send(AtSofa, NpcAct.Hips, NpcAct.Lift, 6f);
        Say("sofa", 0.5f);
        yield return Until(AtSofa);
        Say("lift", 0.7f);
        yield return Quiet();
        yield return new WaitForSeconds(1f);
        Send(AtCases, NpcAct.Photo, NpcAct.Hips, 3f);
        Say("cases", 0.6f);
        yield return Until(AtCases);
        Say("bell", 0.7f);
        yield return Quiet();
        yield return new WaitForSeconds(0.5f);
        Send(AtCases, NpcAct.Pictures, NpcAct.Squats, 20f);
        Say("squats", 0.9f);
        yield return Quiet();
        arePlaying = false;
    }

    void Send(Transform[] places, NpcAct tourist, NpcAct bro, float seconds)
    {
        for (int i = 0; i < StoryLinks.Friends.Count; i++) StoryLinks.Friends[i].Perform(places[i], StoryLinks.Friends[i].Who == Speaker.Bro ? bro : tourist, seconds);
    }

    WaitUntil Until(Transform[] places)
    {
        float latest = Time.time + FriendsCross;
        return new WaitUntil(() => IsQuiet && (AreFriendsAt(places) || Time.time > latest));
    }

    // Everybody can walk on while he explains.
    IEnumerator Welcome()
    {
`],
    [`        State.IsHushed = false;
        Say("welcome", 0.2f);
        yield return Quiet();
    }
`, `        State.IsHushed = false;
        SayAbout(Act.RangBell, 0f);
        Say("welcome", 0.2f);
        yield return Quiet();
        Send(AtWelcome, NpcAct.Hips, NpcAct.Squats, 40f);
        yield return FaceNearest();
        Say("rules", 0.6f);
        yield return Quiet();
    }
`],
    [`        Say("stairs", 0.6f);`, `        Say("stairs", 0.7f);`],
    [`        Say("clock", 0f);`, `        Say("clock", 0.4f);`],
    [`        Say("corridor", 1.4f);`, `        Say("corridor", 0.8f);`],
    [`        for (float t = 0f; t < FriendsWalk && !AreFriendsInside(); t += Time.deltaTime)`, `        for (float t = 0f; t < FriendsWalk && !AreFriendsAt(FriendPlaces); t += Time.deltaTime)`],
    [`        if (!AreFriendsInside()) yield return PutFriendsInside();`, `        if (!AreFriendsAt(FriendPlaces)) yield return PutFriendsInside();`],
    [`    // They still bang on their door while he walks on.
    IEnumerator ShowBedroom()
    {
        yield return Walk(ToBedroom);
        yield return Gather(Bedroom, Bound);
        State.AreFriendsBanging = false;
        yield return Quiet();
    }

    IEnumerator TieThem()
    {
        Say("bed", 0f);
        Coroutine shutting`, `    // They still bang on their door while he walks on. In the room the players look around, and he tells them what is his.
    IEnumerator ShowBedroom()
    {
        Say("yours", 0.5f);
        yield return Walk(ToBedroom);
        yield return Gather(Bedroom, Bound);
        State.AreFriendsBanging = false;
        yield return Quiet();
        Coroutine shutting = StartCoroutine(ShutAndLock(BedroomDoor));
        Say("bed", 0f);
        Say("room", 0.8f);
        yield return Quiet();
        yield return PointAt(HisChair, "chair");
        yield return FaceNearest();
        Say("look", 0.8f);
        yield return Quiet();
        yield return new WaitForSeconds(LookingAround);
        yield return Quiet();
        // Somebody can still stand in the door; from here on the next part shuts it.
        StopCoroutine(shutting);
    }

    IEnumerator TieThem()
    {
        Say("ready", 0f);
        Coroutine shutting`],
    [`    bool AreFriendsInside()
    {
        for (int i = 0; i < StoryLinks.Friends.Count; i++) if (Flat(StoryLinks.Friends[i].Body.position - FriendPlaces[i].position).magnitude > 0.6f) return false;`, `    static bool AreFriendsAt(Transform[] places)
    {
        for (int i = 0; i < StoryLinks.Friends.Count; i++) if (Flat(StoryLinks.Friends[i].Body.position - places[i].position).magnitude > 0.6f) return false;`],
]);
edit('Assets/Editor/StorySetup.cs', [
    [`        story.Bedroom = Inside(way.Bedroom);
`, `        story.AtSofa = new[] { At("Tourist at the sofa", V(7f, 0f, 6.9f), 120f), At("Bro at the sofa", V(7.9f, 0f, 5.6f), 90f) };
        story.AtCases = new[] { At("Tourist at the cases", V(-6.9f, 0f, 2.9f), -95f), At("Bro at the cases", V(-6.6f, 0f, 4.5f), 180f) };
        story.AtWelcome = new[] { At("Tourist at the welcome", V(-2f, 0f, 8.8f), 38f), At("Bro at the welcome", V(2.1f, 0f, 8.8f), -39f) };
        // The one in the corner, not the old one by the wall.
        Transform chair = way.Bedroom.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name.ToLowerInvariant().Contains("armchair"));
        if (chair == null) throw new InvalidOperationException("There is no armchair in the bedroom for the host to point at.");
        story.HisChair = At("His chair", chair.position + Vector3.up * 0.7f, 0f);
        story.Bedroom = Inside(way.Bedroom);
`],
    [`.Concat(story.FriendPlaces).Append(`, `.Concat(story.FriendPlaces).Concat(story.AtSofa).Concat(story.AtCases).Concat(story.AtWelcome).Append(`],
]);

// ---- The words
const L = (id, who, scene, text) => ({ id, who, scene, text });
const H = 'Host', B = 'Bro', T = 'Tourist';
const said = [
    ['hall', 'hall', [[T, 'Look! Somebody lit all the candles.'], [B, 'Twenty squats says we are alone in here.'], [T, 'Then who lit the candles?'], [B, 'Fans, Pip.']]],
    ['sofa', 'hall', [[B, 'Pip. That sofa is looking at my arms.'], [T, 'I think it wants you to sit down.']]],
    ['lift', 'hall', [[B, 'Nobody sits. We lift.'], [T, 'Is it moving?'], [B, 'No. But now it respects me.']]],
    ['cases', 'hall', [[T, 'Suitcases! Everybody must still be here.'], [B, 'Pip, wait. I count worse when you are far.']]],
    ['bell', 'hall', [[T, 'And a bell! Shall we ring it?'], [B, 'Not me. Bells ring back.']]],
    ['squats', 'hall', [[B, 'I will do my twenty now. To be safe.'], [B, 'One. Two. Nine.'], [T, 'You missed a few.'], [B, 'My legs remember them. Eighteen. Nineteen.']]],
    ['welcome', 'hall', [[H, 'That will be twenty.'], [B, 'AAAAH!']]],
    ['rules', 'hall', [[H, 'Welcome back. Excuse me. Welcome.'], [H, 'Three rules. One: dinner is at midnight. Be hungry.'], [B, 'Thirteen.'], [H, 'Twelve. On most nights.'], [H, 'Two: the front door is only for coming in.'],
        [H, 'Three: if your room is not where you left it, wait.'], [T, 'Wait for what?'], [H, 'For the room.'], [B, 'Fourteen. Is there a gym?'], [H, 'There are stairs.']]],
    ['stairs', 'stairs', [[H, 'This way, please. Two rooms, in pairs.'], [B, 'Every step is a squat, Pip. Say it.'], [T, 'Every step is a squat.'], [H, 'Twenty-four going up. I never count them going down.']]],
    ['clock', 'stairs', [[B, 'Bro. That is a massive clock.'], [H, 'It is never wrong. Only early.'], [T, 'It is looking at me!'], [H, 'It looks at everybody. It likes to keep count.']]],
    ['corridor', 'corridor', [[B, 'Do you lift, sir?'], [H, 'Guests, mostly.'], [T, 'How do you find your way in here?'], [H, 'I stand still. The house does the walking.'], [T, 'Look, somebody forgot their coats!'], [H, 'They did not need them any more.'],
        [B, 'What is even in that suitcase?'], [H, 'Do not tell me. I like to guess.'], [B, 'So. Do you come with the room?'], [H, 'I come with every room.']]],
    ['friends', 'friends', [[H, 'This one is for the two of you. The door sticks.'], [B, 'If anything happens, you get behind me.'], [T, 'You are behind me.'], [B, 'Exactly. Teamwork.']]],
    ['banging', 'friends', [[B, 'Bro. It is locked. Bro?'], [H, 'Old doors.']]],
    ['yours', 'corridor', [[H, 'Yours is at the end. Tonight.'], [B, 'I am being very brave in here!'], [T, 'You are under the bed!']]],
    ['bed', 'bedroom', [[H, 'Welcome to your room.']]],
    ['room', 'bedroom', [[H, 'The door shuts by itself. I only watch.'], [H, 'The desk is for letters home. I keep every one.'], [H, 'From the round window you see guests arrive.'], [H, 'I have never seen one leave.']]],
    ['chair', 'bedroom', [[H, 'That chair in the corner is mine.'], [H, 'I sit there at night. Do not get up for me.'], [H, 'One of you talks in their sleep. We get on well.']]],
    ['look', 'bedroom', [[H, 'Do look around. I have all night.']]],
    ['ready', 'bedroom', [[H, 'Comfortable? Good. Then one small thing.']]],
];
const old = fs.readFileSync(root + '/Assets/Resources/lines.json', 'utf8').replace(/\r\n/g, '\n').split('\n');
const triggers = Object.fromEntries(old.filter(l => l.includes('"id"')).map(l => JSON.parse(l.trim().replace(/,$/, ''))).map(e => [e.id, e.trigger]));
const groups = new Set(said.map(s => s[0]));
const isOld = l => { const m = l.match(/"id":"([a-z]+)\.\d+"/); return m && groups.has(m[1]); };
const lines = [];
for (const [group, scene, all] of said) all.forEach(([who, text], i) => lines.push(`    {"id":"${group}.${i + 1}","speaker":"${who}","scene":"${scene}","trigger":"${i === 0 ? triggers[group + '.1'] || 'after.quiet' : ''}","text":${JSON.stringify(text)},"variants":[]},`));
const at = old.findIndex(isOld), isAfter = l => l.includes('"id":"tie.1"');
const rest = old.filter(l => !isOld(l)), cut = rest.findIndex(isAfter);
if (at < 0 || cut < 0) throw new Error('lines');
const next = [...rest.slice(0, cut), ...lines, ...rest.slice(cut)].join('\n');
const parsed = JSON.parse(next).lines;
if (new Set(parsed.map(l => l.id)).size !== parsed.length) throw new Error('twice the same id');
fs.writeFileSync(to + 'Assets/Resources/lines.json', next);
console.log(parsed.length + ' lines');
