# Dread: silence that means something, and small things that only one player sees or hears. After all parts of parts2.txt.

## 1. The air of the castle only falls silent when he is near
Now the air also went away at random while he was nowhere near (Tension), so silence said nothing. The music still pauses by itself.

Assets/Scripts/Mixer.cs
OLD
```
        float loud = still * rest * Mathf.Lerp(talk, 1f, 0.5f) * AirLoud;
```
NEW
```
        float loud = still * Mathf.Lerp(talk, 1f, 0.5f) * AirLoud;
```
OLD
```
    // No music and no air: what is really there stays.
```
NEW
```
    // No music. The air stays: when that is gone too, he is near (DreadRules).
```
OLD
```
    // The one place for steps: of the players and of the friends.
```
NEW
```
    // The end of a Hold, all at once. A fright that is on its way keeps its silence.
    public void Wake()
    {
        if (frightClip == null) (still, stillUntil) = (1f, Time.time);
    }

    // The one place for steps: of the players and of the friends.
```

Assets/Scripts/Night/Tension.cs
OLD
```
    // Seconds with and without music and air, at
```
NEW
```
    // Seconds with and without music, at
```

## 2. The two scares of the night take their turn

Assets/Scripts/Night/NightScares.cs
OLD
```
        if (door != null && Vector3.Distance(view.position, door.position) < Bangs)
        {
            Mixer.Here.Play("Door banging", door.position);
            door = null;
        }
```
NEW
```
        if (door != null && Vector3.Distance(view.position, door.position) < Bangs && Dread.Now.MayStartle)
        {
            Mixer.Here.Play("Door banging", door.position);
            Dread.Now.Startled();
            door = null;
        }
```
OLD
```
        if (hasBreathed || still < Stands) return;
        Mixer.Here.Play("Breath behind", view.position - view.forward * 0.5f);
```
NEW
```
        if (hasBreathed || still < Stands || !Dread.Now.MayStartle) return;
        Mixer.Here.Play("Breath behind", view.position - view.forward * 0.5f);
        Dread.Now.Startled();
```

## 3. In the scene when that is made again

Assets/Editor/HunterSetup.cs
OLD
```
        hunter.gameObject.AddComponent<Tension>();
```
NEW
```
        hunter.gameObject.AddComponent<Tension>();
        hunter.gameObject.AddComponent<Dread>();
```
