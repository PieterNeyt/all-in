# ambience: real recordings below the air, far away, in doors and behind you. After dread, turn and crack.

## 1. A real bed below the air of a place, and a worse one when it is late or he is near

Assets/Scripts/Mixer.cs
OLD
```
    static readonly string[] FarNames = { "Far door", "Far steps", "Far laugh", "Far dragging", "Far pipes", "Muffled scream" };
    // A laugh and a scream are only strange while they are rare.
    static readonly float[] FarOften = { 1f, 1.2f, 0.35f, 0.8f, 1f, 0.25f };
```
NEW
```
    static readonly string[] FarNames = { "Far door", "Far steps", "Far laugh", "Far dragging", "Far pipes", "Muffled scream", "Real door slams", "Far creaks", "Far chains", "Rats", "Real heels", "Stone drips" };
    // A laugh and a scream are only strange while they are rare.
    static readonly float[] FarOften = { 0.5f, 0.6f, 0.35f, 0.8f, 0.6f, 0.25f, 0.8f, 1.1f, 0.5f, 0.6f, 0.5f, 0.5f };
    // A recording below the air, by the word of Rooms; the same name with "dread" behind it takes its place. The bedroom has none: there you are safe.
    static readonly Dictionary<string, string> Beds = new Dictionary<string, string>
    {
        ["Dining"] = "Bed hall", ["gallery"] = "Bed hall", ["Library"] = "Bed library", ["Chair"] = "Bed library", ["Bath"] = "Bed bath", ["orridor"] = "Bed corridor"
    };
    const string HallBed = "Bed hall";
```
OLD
```
AirLoud = 0.7f, FarShortest
```
NEW
```
AirLoud = 0.7f, BedLoud = 0.5f, FarShortest
```
OLD
```
    AudioSource piece, sting, air, oldAir, breath;
```
NEW
```
    AudioSource piece, sting, air, oldAir, breath, bed, dreadBed;
```
OLD
```
layers.Concat(new[] { piece, sting, air, oldAir, breath }).ToArray();
```
NEW
```
layers.Concat(new[] { piece, sting, air, oldAir, breath, bed, dreadBed }).ToArray();
```
OLD
```
        (piece, sting, air, oldAir, breath) = (Flat(null), Flat(null), Flat(null), Flat(null), Flat("Breath scared"));
```
NEW
```
        (piece, sting, air, oldAir, breath) = (Flat(null), Flat(null), Flat(null), Flat(null), Flat("Breath scared"));
        (bed, dreadBed) = (Flat(null), Flat(null));
```
OLD
```
        Tune.Slider("Sound/Under voices",
```
NEW
```
        Tune.Slider("Sound/Real beds", () => BedLoud, v => BedLoud = v, 0f, 1f);
        Tune.Slider("Sound/Under voices",
```
OLD
```
        if (oldAir.volume == 0f && oldAir.isPlaying) oldAir.Stop();
    }
```
NEW
```
        if (oldAir.volume == 0f && oldAir.isPlaying) oldAir.Stop();
        string under = kind < 0 ? HallBed : Beds.TryGetValue(Rooms[kind].word, out string found) ? found : null;
        // In the evening it is only when he is near, at the end of the night always.
        bool isOut = Night.Now != null && Night.Now.State.Phase is (NightPhase.Out or NightPhase.Demon);
        float dread = Mathf.Max(Mathf.InverseLerp(0.1f, 0.6f, danger), isOut ? Night.Now.Danger * 0.8f : 0f);
        float loudest = loud / AirLoud * BedLoud;
        MixBed(bed, under, loudest * Mathf.Sqrt(1f - dread), delta);
        MixBed(dreadBed, under == null ? null : under + " dread", loudest * Mathf.Sqrt(dread), delta);
    }

    // Another place: first silent, then the new one from anywhere in the middle, so that a room never begins the same.
    void MixBed(AudioSource source, string name, float loud, float delta)
    {
        bool isRight = source.clip != null && source.clip.name == name;
        if (!isRight && name != null && source.volume == 0f)
        {
            source.clip = Pick(name);
            source.time = Random.Range(0f, source.clip.length * 0.9f);
            isRight = true;
        }
        source.volume = Mathf.MoveTowards(source.volume, isRight ? loud : 0f, delta / (still < 1f ? 0.05f : 1.5f));
        if (source.volume == 0f) source.Pause();
        else if (!source.isPlaying) source.Play();
    }
```

## 2. What creaks behind you in the great hall is real wood

Assets/Editor/HallScene.cs
OLD
```
        unease.Creaks = Enumerable.Range(1, 3).Select(i => Clip($"Creak {i}")).ToArray();
```
NEW
```
        unease.Creaks = Enumerable.Range(1, 3).Select(i => Clip($"Real/Old floor creaks {i}")).ToArray();
```

## 3. Real hinges, real chains, a real person who breathes

Assets/Editor/CastleSetup.cs
OLD
```
        door.Creaks = Enumerable.Range(1, 3).Select(i => Clip($"Creak {i}")).ToArray();
```
NEW
```
        door.Creaks = Enumerable.Range(1, 3).Select(i => Clip($"Real/Old door creaks {i}")).ToArray();
```

Assets/Scripts/BathGame.cs
OLD
```
            Sound("Chain clink", FlushArm.position, 0.9f);
```
NEW
```
            Sound("Real chains", FlushArm.position, 0.9f);
```

Assets/Scripts/Scares/ScareShow.cs
OLD
```
            case Scare.Breath: Sound("Breath behind", call.Place); break;
```
NEW
```
            case Scare.Breath: Sound("Breathing close", call.Place); break;
```
OLD
```
                Sound("Chain tightens", call.Place, 0.8f);
```
NEW
```
                Sound("Real chains", call.Place, 0.8f);
```

Assets/Scripts/Night/NightScares.cs
OLD
```
        Mixer.Here.Play("Breath behind", view.position - view.forward * 0.5f);
```
NEW
```
        Mixer.Here.Play("Breathing close", view.position - view.forward * 0.5f);
```

## 4. In dread and in the turning: only after `dread`, `turn` and `crack`

Assets/Scripts/Night/Dread.cs
OLD
```
    public void Whisper() => AtEar("Whisper beside", 0.3f);
```
NEW
```
    public void Whisper() => AtEar("Whispers behind", 0.3f);
```

Assets/Scripts/Night/DemonTurn.cs
The violins climb from here and break off when the horns come through, at 5.92.
OLD
```
        (3.8f, "Turn stretch"), (4.42f,
```
NEW
```
        (3.72f, "Turn strings"), (3.8f, "Turn stretch"), (4.42f,
```
