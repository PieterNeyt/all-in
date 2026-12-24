# Papers only for you: changes to existing files

On the live Assets, before or after watch, small and surface. Dry run from the project root: `node AgentScripts/fixes.js Drafts/Round10/notes/FIXES.md`

## Assets/Scripts/Stage.cs

OLD
```
    void Say(StoryState now)
```
NEW
```
    // Also with the subtitles off.
    public bool IsSaying => line.Text != null && since < line.Shown;

    void Say(StoryState now)
```

## Assets/Scripts/Teller.cs

OLD
```
    protected WaitUntil Quiet() => new WaitUntil(() => IsQuiet);
```
NEW
```
    protected WaitUntil Quiet() => new WaitUntil(() => IsQuiet);

    // About something that this part of the story does not know.
    public void Remark(string group) => Say(group, 0f);
```

## Assets/Scripts/Story.cs

OLD
```
    const float Last = 3.5f;
```
NEW
```
    const float Last = 8f;
```

OLD
```
        yield return new WaitForSeconds(Last);
```
NEW
```
        // He is gone, and both find something in their pocket.
        PrivateNotes.Now.Bring(NotePlace.Chained);
        yield return new WaitForSeconds(Last);
```

## Assets/Scripts/Dinner.cs

OLD
```
        Say("dinner.serve", 0.7f);
        yield return Eating();
```
NEW
```
        Say("dinner.serve", 0.7f);
        yield return Eating();
        // Time to find what lies under the plate.
        PrivateNotes.Now.Bring(NotePlace.Table);
        yield return Lull(FindsPaper);
```

OLD
```
        yield return Lull(4f);
        Say("dinner.armour", 0f);
        yield return Eating();
```
NEW
```
        yield return Lull(4f);
        LetSlip(0);
        yield return Eating();
        Say("dinner.armour", 0.8f);
        yield return Eating();
        LetSlip(1);
        yield return Eating();
```

OLD
```
    IEnumerator Eating()
```
NEW
```
    // Half of what one of them was asked in the castle.
    void LetSlip(int which)
    {
        string group = PrivateNotes.Now.Slip(which);
        if (group != "") Say(group, 0.8f);
    }

    IEnumerator Eating()
```

OLD
```
    const float HeldAtMost = 5.6f,
```
NEW
```
    const float FindsPaper = 7f, HeldAtMost = 5.6f,
```

## Assets/Scripts/DinnerScreen.cs

OLD
```
        Text title = Paper.Write(paper, "TO BE CONTINUED"
```
NEW
```
        for (float t = 0f; t < Darkens; t += Time.deltaTime)
        {
            dark.color = new Color(0f, 0f, 0f, t / Darkens);
            yield return null;
        }
        dark.color = Color.black;
        yield return PrivateNotes.Now.TellAll();
        Text title = Paper.Write(paper, "TO BE CONTINUED"
```

OLD
```
            dark.color = new Color(0f, 0f, 0f, t / 2f);
            title.color = new Color(0.93f, 0.88f, 0.75f, Mathf.Clamp01(t - 0.8f));
```
NEW
```
            title.color = new Color(0.93f, 0.88f, 0.75f, Mathf.Clamp01(t - 0.8f));
```

OLD
```
    public const float Dragging = 2.6f, Lifting = 0.9f;
```
NEW
```
    const float Darkens = 1.5f;
    public const float Dragging = 2.6f, Lifting = 0.9f;
```

## Assets/Scripts/Chapters.cs

OLD
```
        Unpack(PlayerPrefs.GetString(CarriedKey + Next, ""));
```
NEW
```
        Unpack(PlayerPrefs.GetString(CarriedKey + Next, ""));
        PrivateNotes.GoBack(Next);
```

OLD
```
        Choose(Now);
```
NEW
```
        // The papers of tonight count, also those of the part that goes on.
        string papers = PrivateNotes.Kept;
        Choose(Now);
        PrivateNotes.Kept = papers;
```

OLD
```
        if (!isGoingOn) PlayerPrefs.DeleteKey(KeptKey);
```
NEW
```
        if (!isGoingOn)
        {
            PlayerPrefs.DeleteKey(KeptKey);
            PrivateNotes.Remember(scene.name);
        }
```

## Assets/Scripts/Guide.cs

OLD
```
    CastleState Now => castle.State;
```
NEW
```
    // The paper of the host lies over everything.
    public static bool IsReading { get; private set; }

    CastleState Now => castle.State;
```

OLD
```
        if (page.activeSelf != isShown) page.SetActive(isShown);
```
NEW
```
        if (page.activeSelf != isShown) page.SetActive(isShown);
        IsReading = isShown && IsOpen;
```

OLD
```
        if (Keys.Down(Do.Note)) (open, untilPaper)
```
NEW
```
        if (PrivateNotes.IsTapped) (open, untilPaper)
```

## Assets/Scripts/GuidePaper.cs

OLD
```
        letter.text = GuideRules.Letter;
```
NEW
```
        letter.text = PrivateNotes.OnPlan;
```

## Assets/Scripts/Partner.cs

OLD
```
    readonly List<Vector3> trail = new List<Vector3>();
```
NEW
```
    // Low by itself (NoteMate).
    [System.NonSerialized] public bool Ducks;

    readonly List<Vector3> trail = new List<Vector3>();
```

OLD
```
        bool isLow = leader.Crouched > 0.5f || IsLow(
```
NEW
```
        bool isLow = Ducks || leader.Crouched > 0.5f || IsLow(
```

## Assets/Scripts/Hud.cs

OLD
```
    SecretNotes notes;
    EscapeGame escape;
```
NEW
```
    EscapeGame escape;
```

OLD
```
(book, notes, escape) = (FindAnyObjectByType<Guestbook>(), FindAnyObjectByType<SecretNotes>(), FindAnyObjectByType<EscapeGame>());
```
NEW
```
(book, escape) = (FindAnyObjectByType<Guestbook>(), FindAnyObjectByType<EscapeGame>());
```

OLD
```
(Do.Note, " Read your note")
```
NEW
```
(Do.Note, " hold: Show your friend the paper")
```

OLD
```
        Do.Note => notes != null && notes.HasNote,
```
NEW
```
        Do.Note => PrivateNotes.Now.CanShow,
```

## Assets/Scripts/HowPages.cs

OLD
```
        new Page("A secret note is for you alone. Keep quiet.", Note, Do.Note),
```
NEW
```
        new Page("A paper only for you. Do it or do not. Hold to show your friend.", Note, Do.Note),
```

## Assets/Editor/HallScene.cs

OLD
```
        NotesSetup.Add();
        NetStage net = NetSetup.AddStage(partner, way.Doors, company.Select(f => (f.View.Gait, (Behaviour)f)).ToArray(), story);
```
NEW
```
        NetStage net = NetSetup.AddStage(partner, way.Doors, company.Select(f => (f.View.Gait, (Behaviour)f)).ToArray(), story);
```
