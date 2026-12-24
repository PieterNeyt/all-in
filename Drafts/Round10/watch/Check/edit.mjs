// Writes FIXES.md: changes a copy of the game and turns every difference into the smallest block that fits once.
// node edit.mjs <copy>
import fs from 'fs'; import { execFileSync } from 'child_process';
const copy = process.argv[2], out = [], edits = {};
const S = 'Assets/Scripts/', E = 'Assets/Editor/';
let file, t;
const open = f => { file = f; t = edits[f]?.now ?? fs.readFileSync(`${copy}/${f}`, 'utf8').replace(/\r/g, ''); edits[f] ??= { was: t }; };
const save = () => { edits[file].now = t.replace(/\n\n\n+/g, '\n\n').replace(/;\n\n        Guest\.position/, ';\n        Guest.position'); };
const R = (a, b) => { const n = t.split(a).length - 1; if (n !== 1) throw Error(`${n} times in ${file}: ${a.slice(0, 80)}`); t = t.replace(a, () => b); };
// From here up to there, both once; there stays.
const Cut = (from, to, by = '') => { const i = t.indexOf(from), j = t.indexOf(to, i + 1); if (i < 0 || j < 0 || t.indexOf(from, i + 1) >= 0) throw Error(`${file}: ${from.slice(0, 60)}`); t = t.slice(0, i) + by + t.slice(j); };

open(S + 'StoryLinks.cs');
R('public enum Gesture : byte { Folded, Point, Tie }', '// From Sit on it is where he watches from, see HostPoses.\npublic enum Gesture : byte { Folded, Point, Tie, Sit, SitOwn, Lean, PeepLeft, PeepRight, Hands, Lie, Soak, Back }');
save();

open(S + 'Sight.cs');
R('    // Another player in between hides nobody.\n', `    // A face behind an edge, in a chair or behind bars: only what is well before it is in the way.
    public static bool SeesFace(Transform eye, Vector3 face, float within) => Vector3.Angle(eye.forward, face - eye.position) < within
        && (!Physics.Linecast(eye.position, Vector3.MoveTowards(face, eye.position, 0.4f), out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.collider is CharacterController);

    // Another player in between hides nobody.
`);
save();

open(S + 'HostActor.cs');
R('    Quaternion head = Quaternion.identity;\n', '    readonly Quaternion[] wrists = new Quaternion[2];\n    Quaternion head = Quaternion.identity;\n');
R(`        var voice = Gait.GetComponentInChildren<Voice>(true);`, `        for (int i = 0; i < 2; i++) wrists[i] = Gait.Walker.Arms[i].End.localRotation;
        var voice = Gait.GetComponentInChildren<Voice>(true);`);
R(`        walker.Head.rotation = head * Quaternion.Euler(0f, 0f, Tilt);
`, `        for (int i = 0; i < 2; i++) walker.Arms[i].End.localRotation = wrists[i];
        walker.Head.rotation = head * Quaternion.Euler(0f, 0f, Tilt);
        bool isPosed = HostPoses.IsOne(Story.State.Gesture);
        if (isPosed) HostPoses.Show(walker, Story.State.Gesture, posedAt, Story.State.HostTurn, walker.Head.rotation);
`);
R(`            if (Gait.RunsBack) continue;`, `            if (Gait.RunsBack || isPosed) continue;`);
R(`        float soft = isElsewhere`, `        posedAt = isElsewhere ? state.HostAt : Vector3.Lerp(posedAt, state.HostAt, 1f - Mathf.Exp(-18f * Time.deltaTime));
        float soft = isElsewhere`);
R(`    Transform mouth;
`, `    Transform mouth;
    Vector3 posedAt; // lying down his body is not where he is
`);
R('(state.HostAt - body.position).magnitude >', '(state.HostAt - (HostPoses.IsOne(state.Gesture) ? posedAt : body.position)).magnitude >');
save();

open(S + 'Teller.cs');
R('HostSpeed = 1.3f', 'HostSpeed = 1.9f');
R('noticed.Count > 0 && State.IsHostHere &&', 'noticed.Count > 0 && Answers && State.IsHostHere &&');
R('        (State.Line, State.Variant) = (now.Line, Unused(now.Line, entry.Ways));\n', '        if (!MayBeHeard(entry.Who)) return;\n        (State.Line, State.Variant) = (now.Line, Unused(now.Line, entry.Ways));\n');
R('    protected void Speak()\n', `    // Whether he says something about what the two do.
    protected virtual bool Answers => true;
    // A line of somebody who may not be heard now is not said at all.
    protected virtual bool MayBeHeard(Speaker who) => true;

    protected void Speak()
`);
R('if (!isTelling || !State.IsHostHere || State.IsHeld', 'if (!isTelling || !Answers || !State.IsHostHere || State.IsHeld');
R('untilListen > 0f || !State.IsHostHere || State.IsHeld', 'untilListen > 0f || !Answers || !State.IsHostHere || State.IsHeld');
save();

open(S + 'NpcCast.cs');
R('    // The other computer does the same with what NetWorld sends.\n    void Say(NpcLine line)\n    {\n', `    // Nobody hears a friend through a wall: one of the two has to have a clear line to the head.
    public static bool IsInTheOpen(List<Player> players, INpc friend) => players.Exists(p => Sight.SeesFace(p.Eye, friend.Body.position + Vector3.up * HeadHigh, 180f));

    // The other computer does the same with what NetWorld sends.
    void Say(NpcLine line)
    {
        if (!IsInTheOpen(Players, Array.Find(Friends, f => f.Who == line.Who))) return;
`);
R('    static NpcCast now;\n', '    const float HeadHigh = 1.4f;\n\n    static NpcCast now;\n');
save();

open(S + 'Story.cs');
R('    bool arePlaying;\n\n', '');
R('    // Called once on the machine that decides, when everybody can walk.\n', `    protected override bool MayBeHeard(Speaker who)
    {
        INpc friend = StoryLinks.Friends.Find(f => f.Who == who);
        return friend == null || NpcCast.IsInTheOpen(Players, friend);
    }

    // Called once on the machine that decides, when everybody can walk.
`);
R('const float FreeTime = 45f, Soonest = 25f, Upstairs = 1.5f;', 'const float FreeTime = 18f, Soonest = 6f, Upstairs = 1.5f;');
R('        arePlaying = true;\n', '');
R(`        // Everybody gets to the last squat, unless he is called.
        for (float t = 0f; (t < FreeTime || arePlaying) && !(t > Soonest && IsCalled); t += Time.deltaTime) yield return null;`, `        for (float t = 0f; t < FreeTime && !(t > Soonest && IsCalled); t += Time.deltaTime) yield return null;`);
R('        yield return Quiet();\n        arePlaying = false;\n', '');
R('        Say("rules", 0.6f);\n        yield return Quiet();\n    }', '        // He tells the rest on the way.\n        Say("rules", 0.6f);\n    }');
save();

open(S + 'CastleRules.cs');
R(', Eye, Vent }', ', Eye }');
R('// Where the voices of the friends come from.\npublic enum Mouth { Near, Door, Far }\n\n', '');
R('    public Mouth Mouth;\n    public bool HasCalled, FeltTug,', '    public bool FeltTug,');
Cut('    // How often the friends have talked through the walls.\n', '}\n\n// The doors and the clock', '    // One bit for every place where the host was seen, see HostSpots.\n    public ulong Watched;\n');
R(' : State.Mouth == Mouth.Door ? Nook.Vent : State.NooksMet', ' : State.NooksMet');
R(' && State.Nook != Nook.Vent) State.NooksMet++', ') State.NooksMet++');
Cut('\n    // Late, in a quiet corridor, a friend calls', '}\n', '');
R('    static bool IsCorridor(int room) => room == 2 || room == 4 || room == 11;\n', '');
{ const i = t.lastIndexOf('IsPlaceForFalseVoice'); if (i >= 0) throw Error('false voice'); }
save();

open(S + 'Moving.cs');
R('State.LampsOut, State.Mouth) = (false, Vector3.zero, 0f, 0, Mouth.Near);', 'State.LampsOut) = (false, Vector3.zero, 0f, 0);');
R('State.Rugs, State.Talks, State.Chatted);', 'State.Rugs, State.Watched);');
R('State.LampsOut, State.Mouth, State.FeltTug', 'State.LampsOut, State.FeltTug');
Cut('        bool areNear = State.Room == Ring.Hall', '    }\n');
t = t.replace(/^.*\bfriends;.*\n/m, m => { if (!/AudioSource/.test(m)) throw Error(m); const rest = m.replace(/,\s*friends\b|\bfriends,\s*/, ''); return rest === m ? '' : rest; });
save();

open(S + 'CastleVoices.cs');
R('// Puts every voice where it comes from, on both computers: a vent of the room you are in, the head of the host, or a crack.', '// Puts every voice where it comes from, on both computers: the head of the host, a vent of the room you are in, or a crack.');
R('    // From this hour on they are further away.\n    const int Further = 21;\n\n', '');
R('Transform Host, Bro, Tourist, Guest, HostHead;', 'Transform Host, Guest, HostHead;');
Cut('        bool isLate = ', '        Guest.position');
R(': In(near);', ': In(Vent(now.Room));');
Cut('    Vector3 BehindDoor(', '    // In front of the bars');
R('Transform Vent(int room, bool isFar)', 'Transform Vent(int room)');
R('        float most = 0f;\n', '        float closest = float.MaxValue;\n');
R(`            if (best != null && (isFar ? off <= most : off >= most)) continue;
            (best, most) = (vent, off);`, `            if (off < closest) (best, closest) = (vent, off);`);
save();

open(S + 'Evening.cs');
R('what the host, the friends and the castle say while the two walk around.', 'what the host says while the two walk around, and where he watches them from.');
R('    const int Talks = 5, FalseFrom = 22, TugFrom = 23;', '    const int TugFrom = 23;');
R('LampEvery = 4f, TalkRest = 15f, VisitShort = 40f, VisitLong = 75f;', 'LampEvery = 4f;');
R('Beside = 1.15f, FarAway = 3.5f, ShyAfter = 0.5f, StaredAt = 12f, VisitLasts = 30f, Loud = 0.8f, NobodySpeaks = 16f;', 'Beside = 1.15f, NobodySpeaks = 16f;\n    // Degrees from straight ahead: what somebody really looks at, and wider than the corners of any picture.\n    const float LooksAt = 32f, HalfView = 70f, Walking = 0.5f;');
R('    static readonly Vector3 Inside = new Vector3(0f, 0f, -1.4f);\n', '');
R('stillFor, tautFor, restUntil;', 'stillFor, tautFor;');
Cut('    Chats chats;\n', '    readonly Vector3[] stoodAt', '    Watching watching;\n');
R(' && Now.Mouth == Mouth.Near', '');
Cut('    // Not while he stands there, and not while something', '    public override void Begin()', '    protected override bool Answers => Now.IsOver;\n\n');
R('Tune.Button("Time/Castle/The host turns up", () => StartCoroutine(Visit()), this);', 'Tune.Button("Time/Castle/The host watches", () => watching.Hurry(), this);\n        Tune.Text("Time/Castle/Watching", () => watching.IsHere ? $"{watching.Pose} at {watching.At}" : $"seen {watching.TimesSeen} of {watching.Times}", this);');
Cut('        Tune.Slider("Castle/Friends are quiet for (s)"', '        TuneHost();', '        Tune.Slider("Castle/The host watches again after (s)", () => Watching.RestShort, v => Watching.RestShort = v, 1f, 120f);\n        Tune.Slider("Castle/or at most after (s)", () => Watching.RestLong, v => Watching.RestLong = v, 6f, 120f);\n');
R('        chats = new Chats(Now);\n', '        watching = new Watching(Environment.TickCount, Now.Watched, PlaceOf, LookAt);\n');
R('        StartCoroutine(Friends());\n        StartCoroutine(FalseVoice());\n        StartCoroutine(Visits());\n', '');
R('        LookBack();\n        Chat();\n', '        Watching();\n');
Cut('    // ---- What they say about the two\n', '    // ---- The clock\n');
R('State.IsHostHere) = (!isOnTime, true, false);', 'State.IsHostHere, State.Gesture) = (!isOnTime, true, false, Gesture.Folded);');
Cut('    // ---- The friends in the walls\n', '    // ---- What they do\n');
Cut('    // ---- The host turns up\n', '    IEnumerator Visits()');
t = t.slice(0, t.indexOf('    IEnumerator Visits()')) + `    // ---- The host watches

    void Watching()
    {
        bool isWalking = Players.Exists(p => p.Speed.magnitude > Walking);
        if (watching.Step(Time.deltaTime, isWalking, Now.Nook == Nook.None && Now.Struck < Ring.Midnight && !Castle.IsAtTable)) State.Blinks++;
        Now.Watched = watching.Used;
        State.IsHostHere = watching.IsHere;
        if (watching.IsHere) (State.HostAt, State.HostTurn, State.Gesture) = (watching.At, watching.Turn, watching.Pose);
    }

    Room RoomOf(HostSpot spot)
    {
        if (Castle.Here.Name == spot.Room) return Castle.Here;
        return Now.Port >= 0 && Now.Behind != Ring.Stone && Castle.Rooms[Now.Behind].Name == spot.Room ? Castle.Rooms[Now.Behind] : null;
    }

    Watching.Place? PlaceOf(HostSpot spot)
    {
        Room room = RoomOf(spot);
        if (room == null) return null;
        return new Watching.Place { At = room.transform.TransformPoint(spot.At), Turn = room.transform.eulerAngles.y + spot.Turn };
    }

    // He keeps his distance from both bodies, but what the computer sees nobody has seen.
    Watching.Look LookAt(HostSpot spot, Watching.Place place)
    {
        Vector3 face = place.At + Quaternion.Euler(0f, place.Turn, 0f) * HostPoses.FaceOf(spot.Pose);
        var look = new Watching.Look { IsHidden = true, Far = float.MaxValue, Aside = 180f, IsNextRoom = RoomOf(spot) != Castle.Here };
        foreach (Player player in Players)
        {
            look.Far = Mathf.Min(look.Far, Vector3.Distance(player.transform.position, place.At));
            if (NetStage.Now.Partner.enabled && player == NetStage.Now.Other) continue;
            look.IsSeen |= Sight.SeesFace(player.Eye, face, LooksAt);
            look.IsHidden &= !Sight.SeesFace(player.Eye, face, HalfView) && !Sight.Sees(player.Eye, place.At);
            look.Aside = Mathf.Min(look.Aside, Vector3.Angle(player.Eye.forward, face - player.Eye.position));
        }
        return look;
    }
}
`;
t = t.replace('    void Watching()\n', '    void LetHimWatch()\n').replace('        Watching();\n', '        LetHimWatch();\n');
R('using System.Collections;\n', 'using System;\nusing System.Collections;\n');
save();

open(E + 'CastleSetup.cs');
R('        Face bro = FaceOf("4 The gym bro");\n', '');
R('        voices.Bro = Mouth(Speaker.Bro, bro);\n        voices.Tourist = Mouth(Speaker.Tourist, FaceOf("3 The tiny tourist"));\n        voices.Guest = Mouth(Speaker.Guest, bro);\n        faces.gameObject.SetActive(false);\n',
`        voices.Guest = Mouth(Speaker.Guest, FaceOf("4 The gym bro"));
        faces.gameObject.SetActive(false);

        var own = moving.gameObject.AddComponent<HostChair>();
        (own.Story, own.Chair) = (evening, Put("Dining hall chair", moving.transform).gameObject);
        own.Chair.SetActive(false);
`);
R('(Nook.Vent, vented), ', '');
Cut('        Transform vented = Group("Wall with a vent");\n', '        Transform table = Group("Table");');
save();

open('Assets/Resources/Parts/castle.json');
t = t.split('\n').filter(l => !/"speaker":"(Bro|Tourist)"|"id":"castle\.(three|room\d+|solved\d|failed\d|slow\d|vent\d|count|right|false|real|loud|slam)\./.test(l)).join('\n').replace(/,\n  \]/, '\n  ]');
JSON.parse(t);
save();

// ---- To blocks
const tmp = `${copy}/../tmp`; fs.mkdirSync(tmp, { recursive: true });
let blocks = 0;
for (const [f, { was, now }] of Object.entries(edits)) {
    fs.writeFileSync(tmp + '/a', was); fs.writeFileSync(tmp + '/b', now);
    let d = ''; try { d = execFileSync('git', ['diff', '--no-index', '--no-color', '--minimal', '-U0', tmp + '/a', tmp + '/b'], { encoding: 'utf8', stdio: ['ignore', 'pipe', 'ignore'] }); } catch (e) { d = e.stdout; }
    const A = was.split('\n'), B = now.split('\n');
    let hunks = [...d.matchAll(/^@@ -(\d+)(?:,(\d+))? \+(\d+)(?:,(\d+))? @@/gm)].map(m => { const n = m[2] === undefined ? 1 : +m[2], k = m[4] === undefined ? 1 : +m[4]; const a = n ? +m[1] - 1 : +m[1], b = k ? +m[3] - 1 : +m[3]; return { a, ae: a + n, b, be: b + k }; });
    // Until what was there fits once, with a line around it when nothing went.
    const grown = [];
    for (const h of hunks) {
        const fits = () => h.ae > h.a && A.slice(h.a, h.ae).join('\n').trim() !== '' && ('\n' + was).split('\n' + A.slice(h.a, h.ae).join('\n') + '\n').length === 2 && was.split(A.slice(h.a, h.ae).join('\n') + '\n').length === 2;
        for (let up = true; !fits(); up = !up) { if (up && h.a > 0) { h.a--; h.b--; } else { h.ae++; h.be++; } }
        const last = grown.at(-1);
        if (last && h.a <= last.ae) { last.ae = Math.max(last.ae, h.ae); last.be = Math.max(last.be, h.be); } else grown.push(h);
    }
    out.push(`## ${f}\n`);
    for (const h of grown) { blocks++; out.push('OLD\n```\n' + A.slice(h.a, h.ae).join('\n') + '\n```\nNEW\n```\n' + (h.be > h.b ? B.slice(h.b, h.be).join('\n') + '\n' : '') + '```\n'); }
}
fs.writeFileSync(new URL('../FIXES.md', import.meta.url), `# Watch: changes to existing files\n\nDry run from the project root: \`node AgentScripts/fixes.js Drafts/Round10/watch/FIXES.md\`\n\n` + out.join('\n'));
console.log(blocks, 'blocks');
