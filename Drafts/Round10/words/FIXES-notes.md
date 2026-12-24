# Joining the private papers (part notes) to the plan and the rule of one text

After notes. Use this in place of its blocks for Guide.cs, GuidePaper.cs and Hud.cs, which do not fit on the small plan.

## Assets/Scripts/Guide.cs

OLD
```
        if (Keys.Down(Do.Note)) (open, untilPaper)
```
NEW
```
        if (PrivateNotes.IsTapped) (open, untilPaper)
```

## Assets/Scripts/Hud.cs

OLD
```
    SecretNotes notes;
```
NEW
```
```

OLD
```
(carrying, book, notes, escape) = (FindAnyObjectByType<Carrying>(), FindAnyObjectByType<Guestbook>(), FindAnyObjectByType<SecretNotes>(), FindAnyObjectByType<EscapeGame>());
```
NEW
```
(carrying, book, escape) = (FindAnyObjectByType<Carrying>(), FindAnyObjectByType<Guestbook>(), FindAnyObjectByType<EscapeGame>());
```

OLD
```
        To("Read your note", Do.Note, () => notes != null && notes.HasNote),
```
NEW
```
        To("hold: Show your friend the paper", Do.Note, () => PrivateNotes.Now.CanShow),
```

## Assets/Scripts/PrivateNotes.cs

OLD
```
    // In the castle the paper lies on the plan, instead of the letter that everybody has read.
    public static string OnPlan => Now.CanShow && Now.Mine.Open.Of.Place == NotePlace.Castle
        ? $"Only for you.\n\n{Now.Mine.Open.Note.Words}\n\nYou can show this to your friend: hold {Keys.Cap(Do.Note)}.\n\nI would not.\n\nYour host" : GuideRules.Letter;

```
NEW
```
```

OLD
```
        // In the castle the key is for the plan, and the paper lies on that.
        if (!IsTapped || castle != null || Mine.Last == null) return;
```
NEW
```
        // In the castle the plan comes along on the other side.
        if (!IsTapped || Mine.Last == null) return;
```

OLD
```
        bool may = isNight && !IsTooLate && stage.Me.HasControl && !words.IsSaying && !Guide.IsReading;
```
NEW
```
        bool may = isNight && !IsTooLate && stage.Me.HasControl && (!isOpen || Reading.May(Claim.Note));
```
