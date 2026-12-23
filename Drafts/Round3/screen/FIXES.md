# Fixes: screen, keys, hands, voice, session

Most serious first. Every old text occurs exactly once in the file named above it.

## 1. Assets/Scripts/Pause.cs
With two the story goes on while somebody has the pause open: Stage.Hold finds nobody with control, so after CONTINUE that player walks away freely during the tying; and when a hold or a fade ends during the pause, the body gets the keyboard back and moves and uses things behind the menu.

### 1a
OLD
```
        if (page == null)
        {
            if (Press.Pause && !Passage.IsShut) Open();
        }
        else if (Press.Back)
```
NEW
```
        if (page == null)
        {
            if (held != null && !IsHeldByStory && !Passage.IsShut)
            {
                held.HasControl = true;
                held = null;
            }
            if (Press.Pause && !Passage.IsShut) Open();
            return;
        }
        // With two the story goes on, and can give the keyboard back behind the paper.
        Hold();
        if (Press.Back)
```

### 1b
OLD
```
        held = FindObjectsByType<Player>().FirstOrDefault(p => p.HasControl);
        if (held != null) held.HasControl = false;
        Stop(true);
        Show();
    }
```
NEW
```
        Hold();
        Stop(true);
        Show();
    }

    static bool IsHeldByStory => NetStage.Now != null && NetStage.Now.Story != null && NetStage.Now.Story.State.IsHeld;

    void Hold()
    {
        Player free = FindObjectsByType<Player>().FirstOrDefault(p => p.HasControl);
        if (free == null) return;
        held = free;
        held.HasControl = false;
    }
```

### 1c
OLD
```
        page = null;
        Stop(false);
        if (held != null) held.HasControl = true;
```
NEW
```
        page = null;
        Stop(false);
```

## 2. Assets/Scripts/Player.cs
Place turns the CharacterController off and on, and Unity then forgets Physics.IgnoreCollision (Shoulders, Npc and FriendsOnly say so too), so after every start, fetch or join the two players are solid for each other and can lock each other up in a corridor; it also turns on the body of whoever sits on the shoulders when the friend leaves, inside the one below.

OLD
```
        body.enabled = false;
        transform.SetPositionAndRotation(place, Quaternion.Euler(0f, turn, 0f));
        body.enabled = true;
```
NEW
```
        bool isSolid = body.enabled;
        body.enabled = false;
        transform.SetPositionAndRotation(place, Quaternion.Euler(0f, turn, 0f));
        body.enabled = isSolid;
        // A body that was off forgets whom it may walk through.
        if (isSolid && NetStage.Now != null)
            foreach (Player other in NetStage.Now.Bodies)
                if (other != this && other.body != null && other.body.enabled) Physics.IgnoreCollision(body, other.body);
```

## 3. Assets/Scripts/Intro.cs
### 3a
When the film is missing or cannot be decoded, isPrepared never becomes true and the screen stays black until somebody happens to hold space.

OLD
```
        Film.loopPointReached += _ => isOver = true;
```
NEW
```
        Film.loopPointReached += _ => isOver = true;
        Film.errorReceived += (_, _) => isOver = true;
        if (Film.clip == null) isOver = true;
```

### 3b
With two nothing loads behind the film, but the priority goes to Low anyway; when the host skips first, the guest is taken to the hall in the middle of the film, loads it slowly and stays on Low for every later scene, while the host waits in the dark.

OLD
```
        Application.backgroundLoadingPriority = ThreadPriority.Low;
```
NEW
```
        if (!Session.IsTogether) Application.backgroundLoadingPriority = ThreadPriority.Low;
```

## 4. Assets/Scripts/Talk.cs
A microphone with noise suppression can give perfect zeros between two sentences, so "Muted, or blocked by Windows?" comes back for 6 seconds after every 3 seconds without speech.

### 4a
OLD
```
    float sinceKey = 1f, untilTry, silent, shown;
```
NEW
```
    float sinceKey = 1f, untilTry, silent, shown;
    bool hasSounded;
```

### 4b
OLD
```
        (intake, gate, read, silent, Problem) = (new Intake(tape.frequency), new Gate(), 0, 0f, "");
```
NEW
```
        (intake, gate, read, silent, hasSounded, Problem) = (new Intake(tape.frequency), new Gate(), 0, 0f, false, "");
```

### 4c
OLD
```
        silent = loudest > 0f ? 0f : silent + delta;
```
NEW
```
        hasSounded |= loudest > 0f;
        // One that worked before is only wrong when it is silent while somebody holds the key.
        silent = loudest > 0f || hasSounded && sinceKey > 0f ? 0f : silent + delta;
```

## 5. Assets/Scripts/Settings.cs
Without any microphone, pressing right on the row Microphone reads devices[-1] and throws.

OLD
```
        set => PlayerPrefs.SetString(key, value <= 0 ? "" : UnityEngine.Microphone.devices[Mathf.Min(value, High) - 1]);
```
NEW
```
        set => PlayerPrefs.SetString(key, value <= 0 || High == 0 ? "" : UnityEngine.Microphone.devices[Mathf.Min(value, High) - 1]);
```

## 6. Assets/Scripts/Talk.cs
What is wrong with the microphone is written at the bottom left from 52 to about 500 wide, right through the subtitles, which begin at 186 on a 16:9 screen.

### 6a
OLD
```
new Vector2(34f, 40f), new Vector2(12f, 12f)
```
NEW
```
new Vector2(34f, 200f), new Vector2(12f, 12f)
```

### 6b
OLD
```
new Vector2(402f, 40f), new Vector2(700f, 30f)
```
NEW
```
new Vector2(402f, 200f), new Vector2(700f, 30f)
```

## 7. Assets/Scripts/Player.cs
Jump is remembered but never forgotten while somebody sits: whoever gets off the shoulders with the jump key, or pressed space on a chair, hops as soon as they stand.

OLD
```
        (speed, went, wish, fall, bob, climb, sinceGround) = (Vector3.zero, Vector3.zero, Vector3.zero, 0f, 0f, 0f, Forgiven + delta);
```
NEW
```
        (speed, went, wish, fall, bob, climb, sinceGround, sinceJumpKey) = (Vector3.zero, Vector3.zero, Vector3.zero, 0f, 0f, 0f, Forgiven + delta, 1f);
```
