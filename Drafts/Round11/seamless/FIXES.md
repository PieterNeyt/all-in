# seamless: no black screens and nothing to wait for
New files are in Assets: `Lids.cs`, `Keyhole.cs`, `KeyholeCover.cs`, `Night/NightEyes.cs`, `Night/Evenings.cs`. These blocks tie them in.

## 1. In and out of the night through a keyhole

Assets/Scripts/Passage.cs
OLD
```
        // Through the front door of the menu, and through that of the film.
```
NEW
```
        // In and out of the castle through the keyhole of what was seen last. A calm picture only melts.
        if (from == Session.Menu || from == NightSave.Scene) return Settings.CalmCamera.IsOn ? new PictureCover(false) : new KeyholeCover(to == Session.Menu ? KeyholeCover.Moon : KeyholeCover.Candle);
        // Through the front door of the film.
```
OLD
```
        if (from == Session.Menu || to == "Hall") return new PictureCover(true);
```
NEW
```
        if (to == "Hall") return new PictureCover(true);
```
OLD
```
        if (cover is EyesCover)
```
NEW
```
        if (cover is EyesCover or KeyholeCover)
```

## 2. The menu: a short fade, and you walk on to the door while the night still loads

Assets/Scripts/Menu.cs
OLD
```
        StartCoroutine(Fade(0f, 2.2f));
```
NEW
```
        StartCoroutine(Fade(0f, 0.7f));
```
OLD
```
        // A guest is taken along from here, but the host can still go away.
        while (!Session.Decides) yield return null;
        Session.Go(isTogether && !Session.IsTogether ? Session.Menu : scene);
    }
```
NEW
```
        if (!isCalm) StartCoroutine(WalkOn());
        // A guest is taken along from here, but the host can still go away.
        while (!Session.Decides) yield return null;
        Session.Go(isTogether && !Session.IsTogether ? Session.Menu : scene);
    }

    // Slower and slower, until Passage has the picture: however long the night takes to load, nothing stands still.
    IEnumerator WalkOn()
    {
        const float far = 5f, slows = 7f;
        Vector3 from = Eye.transform.position, ahead = Vector3.ProjectOnPlane(Door - from, Vector3.up).normalized;
        for (float t = 0f; ; t += Time.deltaTime)
        {
            Vector3 place = from + ahead * (far * (1f - Mathf.Exp(-t / slows))) + Vector3.up * (0.03f * Mathf.Sin(t * 2.6f));
            Eye.transform.SetPositionAndRotation(place, Quaternion.LookRotation(Door - place));
            yield return null;
        }
    }
```

## 3. You wake up in bed

Assets/Scripts/Night/Crew.cs
OLD
```
        Now = this;
        isAlone = !Session.IsTogether;
```
NEW
```
        Now = this;
        gameObject.AddComponent<NightEyes>();
        isAlone = !Session.IsTogether;
```
OLD
```
        GoToStart();
        Mine.HasControl = true;
```
NEW
```
        GoToStart();
        NightEyes.Now.WakeUp();
```

## 4. The stare begins with a blink

Assets/Scripts/Night/NightStare.cs
OLD
```
using UnityEngine;
using UnityEngine.UI;
```
NEW
```
using UnityEngine;
```
OLD
```
    Image black;
    float since;
```
NEW
```
    float since;
```
OLD
```
    void Start()
    {
        Night.Now.Turned += Turn;
        black = Paper.Block("Black", Paper.Screen("Stare", 40).transform, Vector2.zero, new Vector2(4000f, 2000f), Color.clear);
    }
```
NEW
```
    void Start() => Night.Now.Turned += Turn;
```
OLD
```
            black.color = Color.clear;
```
NEW
OLD
```
        black.color = new Color(0f, 0f, 0f, StareRules.Black(since));
        if (since < StareRules.Shut) return;
```
NEW
```
        // Quite shut while everybody is put in the hall.
        NightEyes.Now.Hold(since < StareRules.Shut ? StareRules.Black(since) : since < StareRules.Shut + 0.1f ? 1f : 0f);
        if (since < StareRules.Shut) return;
```

## 5. Caught: the eyes shut, and the ceiling goes by

Assets/Scripts/Night/DemonScare.cs
OLD
```
    public bool IsOver => Time >= Length;
```
NEW
```
    // Of the eyelids of whoever he has: 1 as long as it was black before.
    public float Shut => Go(Black - 0.16f, Black - 0.01f);
    public bool IsOver => Time >= Length;
```

Assets/Scripts/Night/DemonLook.cs
OLD
```
        if (scare.IsBlack) (view.cullingMask, view.clearFlags, view.backgroundColor) = (0, CameraClearFlags.SolidColor, Color.black);
        // Whoever hears it may put you elsewhere while it is still black.
```
NEW
```
        NightEyes.Now.Hold(scare.Shut);
        // Whoever hears it may put you elsewhere while the eyes are still shut.
```
OLD
```
        (Lamp.range, Lamp.intensity) = (DragRange, DragLight * lit);
        Lamp.transform.position = Vector3.Lerp(Crew.Now.View.transform.position, gait.Held, 0.55f) + Vector3.up * 1.1f;
```
NEW
```
        // As if lamps went by above: bright from the feet to the face, faint on its way back. It never jumps and is never quite out.
        Vector3 eye = Crew.Now.View.transform.position, went = Vector3.ProjectOnPlane(eye - eyeBefore, Vector3.up), toFeet = Vector3.ProjectOnPlane(gait.Held - eye, Vector3.up).normalized;
        eyeBefore = eye;
        // The room itself can be put elsewhere.
        if (went.sqrMagnitude < 1f) passed += went.magnitude;
        float turn = passed * 2f * Mathf.PI / LampsApart;
        (Lamp.range, Lamp.intensity) = (DragRange, DragLight * lit * (0.75f + 0.5f * Mathf.Sin(turn)));
        Lamp.transform.position = Vector3.Lerp(eye, gait.Held, 0.55f) + Vector3.up * 1.1f + toFeet * (0.9f * Mathf.Cos(turn));
```
OLD
```
    Quaternion hatTurn;
    HunterMood mood, moodBefore;
```
NEW
```
    Quaternion hatTurn;
    // Dragged: metres from lamp to lamp, and how many he went.
    const float LampsApart = 3.2f;
    Vector3 eyeBefore;
    float passed;
    HunterMood mood, moodBefore;
```

## 6. He leans over you

Assets/Scripts/Night/Hunter.cs
OLD
```
 or NightPhase.Stare) return;
```
NEW
```
 or NightPhase.Stare || NightEyes.HasHim) return;
```

Assets/Scripts/Night/House.cs
OLD
```
        int hunter = Hunter.Now.HoldsMe ? 0 :
```
NEW
```
        int hunter = Hunter.Now.HoldsMe || NightEyes.HasHim ? 0 :
```

Assets/Scripts/Night/NightTied.cs
OLD
```
        House.Now.Bring(new RoomSpot(Night.Now.Bedroom,
```
NEW
```
        NightEyes.Now.Blink();
        House.Now.Bring(new RoomSpot(Night.Now.Bedroom,
```

## 7. The end: the open door in place of black
A block of its own; without it the end stays as `finale` made it.

Assets/Scripts/Night/EndPage.cs
OLD
```
        page.black.raycastTarget = true;
```
NEW
```
        page.black.raycastTarget = true;
        NightEyes.Now.WatchTheDoor();
```
OLD
```
        black.color = new Color(0f, 0f, 0f, Mathf.Clamp01(since / Fades));
```
NEW
```
        black.color = new Color(0f, 0f, 0f, Dim * Mathf.Clamp01(since / Fades));
```
OLD
```
    const float Fades = 2.2f, Waits = 1.2f, Row = 38f;
```
NEW
```
    // Dim: how much darker the picture behind the sheet gets.
    const float Fades = 2.2f, Waits = 1.2f, Row = 38f, Dim = 0.35f;
```
OLD
```
// It gets dark, and then a sheet says who got out and what it cost. The last picture of the game.
```
NEW
```
// The front door stands open and he looks out, and then a sheet says who got out and what it cost. The last picture of the game.
```
