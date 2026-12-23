# Feedback points that were not, or only half, solved in the merged game

Nothing played, nothing compiled. Every OLD occurs exactly once in the current file.

## 1. The computer friends block the guest in doorways and corridors
The function came in with round 3, but nobody calls it.

Assets/Scripts/Net/NetFriend.cs
OLD
```
        if (heard.Count == 0) return;
        float at = Time.time - apart - Late;
```
NEW
```
        if (heard.Count == 0) return;
        PassThrough();
        float at = Time.time - apart - Late;
```

## 2. Names nobody knows: Pip
The bro still says "Pip" in the hall and in the castle, and it stands on a chair and in the album, but the screen only ever says THE TOURIST. The name above the subtitle tells who Pip is, everywhere at once and without new voices.

Assets/Scripts/Plan.cs
OLD
```
"THE TOURIST"
```
NEW
```
"PIP THE TOURIST"
```

## 3. Names nobody knows: Barnaby
The line that said it is gone, the place card on the dinner table still has it. Dinner scene again.

Assets/Editor/DinnerLay.cs
OLD
```
"Barnaby"
```
NEW
```
"Gym bro"
```

## 4. Who is the waiter?
Nobody is called that anywhere; it is the host. VoiceSound.Make() again for the babble of this line.

Assets/Resources/Parts/castle.json
OLD
```
I looked at all my pictures. The waiter is in every one.
```
NEW
```
I looked at all my pictures. The host is in every one.
```

## 5. Too long black at the start of the castle and the dinner
The hall was shortened to 0.3 + 0.9 s, these two still hold a black picture for 3.4 and 3.8 s after Passage has opened its own, while you can walk already.

Assets/Scripts/WakeUp.cs
OLD
```
    const float Darkness = 1f, Fade = 2.4f;
```
NEW
```
    const float Darkness = 0.3f, Fade = 0.9f;
```

Assets/Scripts/DinnerScreen.cs
OLD
```
    const float Darkness = 1.2f, Fade = 2.6f, Dragging
```
NEW
```
    const float Darkness = 0.3f, Fade = 0.9f, Dragging
```
