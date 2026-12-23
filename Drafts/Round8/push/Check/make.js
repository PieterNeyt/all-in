// Writes FIXES.md: node Check/make.js
const fs=require('fs'),path=require('path');const out=[];
const B=(f,o,n)=>out.push(`Assets/Scripts/${f}\n\nOLD\n\`\`\`\n${o}\n\`\`\`\nNEW\n\`\`\`\n${n}\n\`\`\`\n`);
require('./make1.js')(B);
const T='DinnerTable.cs';
B(T,'State.Step == DinnerStep.Puzzle && Stage.Me.Physique.IsStrong ? $"Sit down      {Prompts.Key(Do.Crouch)} Crouch first: Tip the chair" : "Sit down",','"Sit down",');
B(T,'                if (isPuzzle && isStrong && IsLow(Stage.Me)) return DinnerWish.Tip;\n                return State.Step >= DinnerStep.Table && State.Step < DinnerStep.Fifth && !IsLow(Stage.Me) ? DinnerWish.Sit : (DinnerWish?)null;',
`                // Low he is after the sign below it. The other one of the two is there for whoever keeps the key down.
                if (isPuzzle && isStrong && IsLow(Stage.Me)) return DinnerWish.Tip;
                return State.Step >= DinnerStep.Table && State.Step < DinnerStep.Fifth ? DinnerWish.Sit : (DinnerWish?)null;`);
B(T,'    public string Prompt(DinnerThing thing) => Wish(thing) is DinnerWish wish ? wish switch',
`    public string Prompt(DinnerThing thing)
    {
        string more = More(thing);
        return Words(thing) + (more == "" ? "" : $"      {Prompts.Key(Do.Use)} hold: {more}");
    }

    // For the big one at a chair of the puzzle: sitting down and tipping it are both there.
    public string More(DinnerThing thing) => thing.Kind != DinnerUse.Chair || State.Step != DinnerStep.Puzzle || !Stage.Me.Physique.IsStrong ? "" : Wish(thing) switch { DinnerWish.Sit => "Tip the chair", DinnerWish.Tip => "Sit down", _ => "" };

    public void TouchMore(DinnerThing thing) => Ask(new DinnerAsk { Wish = Wish(thing) == DinnerWish.Sit ? DinnerWish.Tip : DinnerWish.Sit, Which = thing.Which });

    public bool IsPush(DinnerThing thing) => Wish(thing) == DinnerWish.Push;

    public void LetGo() => Ask(new DinnerAsk { Wish = DinnerWish.LetGo });

    string Words(DinnerThing thing) => Wish(thing) is DinnerWish wish ? wish switch`);
B(T,'Which = which, IsLow = IsLow(Stage.Me) });','Which = which });');
B(T,'    public int Which;\n    public bool IsLow;','    public int Which;');
B(T,'Rules.Tip(ask.Which, isStrong, ask.IsLow)','Rules.Tip(ask.Which, isStrong)');
const R='DinnerRules.cs';
B(R,'    // Only somebody strong, and only from below there is something to see.\n    public bool Tip(int chair, bool isStrong, bool isLow)','    // Only somebody strong.\n    public bool Tip(int chair, bool isStrong)');
B(R,'!isStrong || !isLow || IsTaken(chair)','!isStrong || IsTaken(chair)');
B('Dinner.cs','"Crouch at an empty chair and tip it over. There is a sign below"','"Tip an empty chair over. There is a sign below"');
B('Dinner.cs','$"The big one: {Prompts.Key(Do.Crouch)} Crouch at a chair, then {Prompts.Key(Do.Use)} Tip it over"','$"The big one at a chair: {Prompts.Key(Do.Use)} hold: Tip it over"');
B('DinnerThing.cs','    public void Use(Player player) => Table.Touch(this);',`    public bool IsHeld => Table.IsPush(this);
    public string More => Table.More(this);

    public void Use(Player player) => Table.Touch(this);

    public void LetGo(Player player) => Table.LetGo();

    public void UseMore(Player player) => Table.TouchMore(this);`);
const W='DinnerShow.cs';
B(W,'    Moving[] chairs, plates;','    const float Upright = 0.5f, HalfChair = 0.39f;\n\n    Moving[] chairs, plates;\n    Collider[][] solids;\n    CharacterController[] people;\n    bool[] loose;');
B(W,'        plates = new Moving[HostPlates.childCount];','        (solids, loose) = (Array.ConvertAll(Chairs, c => c.GetComponentsInChildren<Collider>()), new bool[Chairs.Length]);\n        plates = new Moving[HostPlates.childCount];');
B(W,'            tips[i] = Mathf.Lerp(tips[i], i == State.Tipped && tipping > 0f ? TipBack : 0f, Soft(6f));',`            // It does not come back onto somebody, and as long as it moves it lets everybody through.
            bool isFilled = !isTaken && IsSomebodyAt(i);
            tips[i] = Mathf.Lerp(tips[i], !isTaken && (i == State.Tipped && tipping > 0f || tips[i] < -Upright && isFilled) ? TipBack : 0f, Soft(6f));
            Loosen(i, !isTaken && (tips[i] < -Upright || turned > 0f && turned < 1f || loose[i] && isFilled));`);
B(W,'    void MoveChairs(float delta)\n    {',`    // Where the chair stands when it is upright.
    bool IsSomebodyAt(int chair)
    {
        Matrix4x4 at = (Chairs[chair].parent.localToWorldMatrix * Matrix4x4.TRS(chairs[chair].Rest, chairs[chair].Turn, Vector3.one)).inverse;
        foreach (Player player in NetStage.Now.Bodies)
        {
            Vector3 off = at.MultiplyPoint3x4(player.transform.position);
            float room = HalfChair + player.Physique.Radius;
            if (Mathf.Abs(off.x) < room && Mathf.Abs(off.z) < room) return true;
        }
        return false;
    }

    // Eyes and hands still find it. Every frame, because a body that is put somewhere forgets it.
    void Loosen(int chair, bool isLoose)
    {
        if (!isLoose && !loose[chair]) return;
        loose[chair] = isLoose;
        people ??= Array.ConvertAll(NetStage.Now.Bodies, b => b.GetComponent<CharacterController>());
        foreach (CharacterController person in people)
            if (person.enabled) foreach (Collider solid in solids[chair]) if (solid.enabled) Physics.IgnoreCollision(solid, person, isLoose);
    }

    void MoveChairs(float delta)
    {`);
B(T,'TakeKey, OpenCrack }','TakeKey, OpenCrack, LetGo }');
B(T,'            DinnerWish.Pull => Rules.Pull(),','            DinnerWish.Pull => Rules.Pull(),\n            DinnerWish.LetGo => Rules.LetGo(isStrong),');
B(T,'        DinnerWish.Push => "Push",','        DinnerWish.Push => State.Board < 1f ? "Push" : "Keep it there. Your friend pulls the cord",');
B(T,'            if (Rules.Step(','            (Rules.IsBlockedAhead, Rules.IsBlockedBehind) = (IsSomebodyBeside(1f), IsSomebodyBeside(-1f));\n            if (Rules.Step(');
B(T,'    void GetUp()\n    {',`    // Against the end of the sideboard, which slides along its wall.
    bool IsSomebodyBeside(float way)
    {
        Vector3 end = Board.position + Board.parent.forward * way * BoardHalf;
        foreach (Player body in Stage.Bodies)
        {
            Vector3 off = Board.parent.InverseTransformDirection(body.transform.position - end);
            if (Mathf.Abs(off.x) < 0.3f + body.Physique.Radius && off.z * way > -0.2f && off.z * way < body.Physique.Radius + 0.12f) return true;
        }
        return false;
    }

    void GetUp()
    {`);
B(T,'SomeWay = 0.5f, Reach = 3.5f;','SomeWay = 0.5f, Reach = 3.5f, BoardHalf = 1.12f;');
B(R,'Together = 2.2f, Holds = 6f, SlidesBack = 0.12f,','Together = 3f, Holds = 10f, SlidesBack = 0.08f,');
B(R,'    const float Shove = 0.2f, ShoveRest = 0.55f, ComputerShoves = 0.9f, ComputerPulls','    const float PushTime = 3.5f, ShoveEvery = 1.1f, ComputerPulls');
B(R,'    float sinceShove = 1000f, sincePull = 1000f, sinceHelp, untilSlide;','    // Somebody stands against one of its ends.\n    public bool IsBlockedAhead, IsBlockedBehind;\n    float sinceShove = 1000f, sincePull = 1000f, sinceHelp, untilSlide, pushing, untilShove, open;');
B(R,`!isStrong || sinceShove < ShoveRest) return false;
        (State.Board, State.Shoves, sinceShove) = (Math.Min(1f, State.Board + Shove), State.Shoves + 1, 0f);
        return Done();
    }`,`!isStrong) return false;
        pushing = Effort.Lasts;
        return Done();
    }

    public bool LetGo(bool isStrong)
    {
        if (isStrong) pushing = 0f;
        return false;
    }`);
B(R,'            if (State.Board > 0f && sinceShove > Holds && (untilSlide -= delta) <= 0f)',`            pushing -= delta;
            untilShove -= delta;
            open = State.Board >= Open ? open + delta : 0f;
            if (pushing > 0f)
            {
                sinceShove = 0f;
                if (State.Board < 1f && !IsBlockedAhead)
                {
                    State.Board = Math.Min(1f, State.Board + delta / PushTime);
                    if (untilShove <= 0f) (State.Shoves, untilShove) = (State.Shoves + 1, ShoveEvery);
                    if ((untilSlide -= delta) <= 0f || State.Board >= 1f) (untilSlide, hasChanged) = (SlideStep, true);
                }
            }
            else if (State.Board > 0f && sinceShove > Holds && !IsBlockedBehind && (untilSlide -= delta) <= 0f)`);
B(R,'!isStrongPlayed && sinceShove > ComputerShoves) hasChanged |= Push(true);','!isStrongPlayed) Push(true);');
B(R,'isStrongPlayed && State.Board >= Open && sinceShove > ComputerPulls && sinceShove < Together)','isStrongPlayed && open > ComputerPulls && sinceShove < Together)');
const L='LibraryGame.cs';
B(L,'        if (State.Pusher == Me) return "Let go";\n','');
B(L,'"Climb the ladder" : "Push the ladder";\n    }','"Climb the ladder" : "Push the ladder, and walk along";\n    }\n\n    public override bool IsHeldAt(int handle) => handle == Ladders && Me == Strong && !IsDone && State.Rider != Me;\n\n    public override void LetGo(int handle)\n    {\n        if (State.Pusher == Me) Ask(new LibraryAsk { What = LibraryWish.Leave });\n    }');
B(L,'        else if (State.Rider == Me || State.Pusher == Me) Ask(','        else if (State.Rider == Me) Ask(');
B(L,'        if (IsAlone && ask.What == LibraryWish.Leave) rules.Leave(1 - body);','        // The thin one of the computer stays up there for a while, until he is pushed again.\n        if (IsAlone && ask.What == LibraryWish.Leave) untilDown = body == Strong ? StaysUp : 0.01f;');
B(L,'    void Push(float delta)\n    {',`    void Push(float delta)
    {
        if (untilDown > 0f)
        {
            untilDown -= delta;
            if (State.Pusher == Me || State.Rider == Me) untilDown = 0f;
            else if (untilDown <= 0f && IsAlone && rules.Leave(1 - Me)) Changed();
        }`);
B(L,'    const float ReadsWithin = 2.4f;','    const float ReadsWithin = 2.4f, StaysUp = 8f;\n    float untilDown;');
fs.writeFileSync(path.join(__dirname,'../FIXES.md'),'# Pushing, chairs, a way out: blocks\nNew files: Effort.cs, WayOut.cs (plain classes, on no object).\n\n'+out.join('\n'));
