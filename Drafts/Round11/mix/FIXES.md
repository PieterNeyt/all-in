# mix: volumes, distances and small timing. Against Merged of 24-12.

## Assets/Scripts/Mixer.cs
Music and air lie lower, so that steps come out above them and it is silent when nothing happens.
OLD
```
    static float MusicLoud = 0.6f, AirLoud = 1f, FarShortest
```
NEW
```
    static float MusicLoud = 0.35f, AirLoud = 0.7f, FarShortest
```
A scare says how loud it is.
OLD
```
    float danger, music = 1f, still = 1f, stillUntil, dying = 1f, stingUntil,
```
NEW
```
    float danger, music = 1f, still = 1f, stillUntil, dying = 1f, frightLoud, stingUntil,
```
OLD
```
        (sting.clip, sting.loop) = (Pick(name), false);
```
NEW
```
        (sting.clip, sting.loop, sting.volume) = (Pick(name), false, 1f);
```
OLD
```
    public void Frighten(string name, float silence = 1.4f, Vector3? place = null)
    {
```
NEW
```
    public void Frighten(string name, float silence = 1.4f, Vector3? place = null, float loudness = 1f)
    {
        frightLoud = loudness;
```
OLD
```
        if (isFrightPlaced) Play(frightClip, frightPlace);
        else
        {
            sting.clip = Pick(frightClip);
```
NEW
```
        if (isFrightPlaced) Play(frightClip, frightPlace, frightLoud);
        else
        {
            (sting.clip, sting.volume) = (Pick(frightClip), frightLoud);
```
OLD
```
        source.pitch = Random.Range(0.92f, 1.08f);
```
NEW
```
        (source.pitch, source.minDistance) = (Random.Range(0.92f, 1.08f), 3f);
```
Quiet stretches, set by Tension. It calms down within 5 seconds, and before a scare it is silent at once.
OLD
```
    [NonSerialized] public float Danger;

```
NEW
```
    [NonSerialized] public float Danger;
    // No music and no air: what is really there stays.
    [NonSerialized] public bool IsQuiet;

```
OLD
```
stillUntil, dying = 1f, frightLoud,
```
NEW
```
stillUntil, dying = 1f, frightLoud, rest = 1f,
```
OLD
```
        (stillUntil, dying) = (Time.time + silence, 4f);
```
NEW
```
        (stillUntil, dying) = (Time.time + silence, 20f);
```
OLD
```
(Danger > danger ? 0.5f : 0.1f));
```
NEW
```
(Danger > danger ? 0.5f : 0.2f));
        rest = Mathf.MoveTowards(rest, IsQuiet ? 0f : 1f, delta / (IsQuiet ? 4f : 1.5f));
```
OLD
```
        float room = still * talk *
```
NEW
```
        float room = still * rest * talk *
```
OLD
```
        float loud = still * Mathf.Lerp(talk, 1f, 0.5f) * AirLoud;
        air.volume = Mathf.MoveTowards(air.volume, loud, delta / (still < 1f ? 0.25f : 1.5f));
```
NEW
```
        float loud = still * rest * Mathf.Lerp(talk, 1f, 0.5f) * AirLoud;
        air.volume = Mathf.MoveTowards(air.volume, loud, delta / (still < 1f ? 0.05f : 1.5f));
```

## Assets/Scripts/Night/DemonLook.cs
OLD
```
    const float Breaks = 0.66f, BreathFar = 6f, Changes = 0.6f, HatFalls = 1.1f;
```
NEW
```
    const float Breaks = 0.66f, BreathFar = 6f, Changes = 0.6f, HatFalls = 1.1f;
    // Up to how many metres he is as loud as right beside you, and his scream in your own ears: 10 dB over a friend, with room for that friend.
    const float Carries = 5f, ScreamLoud = 0.6f;
```
OLD
```
        Mixer.Here.Frighten(isFewer ? "Demon growls" : "Demon screams", DemonScare.Silence);
```
NEW
```
        Mixer.Here.Frighten(isFewer ? "Demon growls" : "Demon screams", DemonScare.Silence, null, isFewer ? 1f : ScreamLoud);
```
OLD
```
            if (isSeen) Mixer.Here.Play("Demon horns", Neck.position, 1f);
```
NEW
```
            if (isSeen) Mixer.Here.Play("Demon horns", Neck.position, 1f).minDistance = Carries;
```
OLD
```
            Mixer.Here.Play("Demon growls", Walker.Head.position, Mathf.Lerp(0.55f, 1f, danger)).pitch = Mathf.Lerp(1.15f, 0.9f, danger);
```
NEW
```
            AudioSource growl = Mixer.Here.Play("Demon growls", Walker.Head.position, Mathf.Lerp(0.7f, 1f, danger));
            (growl.pitch, growl.minDistance) = (Mathf.Lerp(1.15f, 0.9f, danger), Carries);
```
OLD
```
near * Mathf.Lerp(0.35f, 1f, danger), Mathf.Lerp(1.12f
```
NEW
```
near * Mathf.Lerp(0.35f, 0.7f, danger), Mathf.Lerp(1.12f
```
OLD
```
        if (danger < 0.75f) Mixer.Here.Play("Host step", at, Mathf.Lerp(0.8f, 0.3f, danger));
        if (danger > 0.2f) Mixer.Here.Play("Demon step", at, Mathf.Lerp(0f, 1f, (danger - 0.1f) / 0.9f)).pitch = Mathf.Lerp(1.2f, 0.85f, danger) * UnityEngine.Random.Range(0.93f, 1.07f);
```
NEW
```
        if (danger < 0.75f) Mixer.Here.Play("Host step", at, Mathf.Lerp(1f, 0.4f, danger)).minDistance = Carries;
        if (danger <= 0.2f) return;
        AudioSource step = Mixer.Here.Play("Demon step", at, Mathf.Lerp(0.3f, 0.7f, (danger - 0.2f) / 0.8f));
        (step.pitch, step.minDistance) = (Mathf.Lerp(1.2f, 0.85f, danger) * UnityEngine.Random.Range(0.93f, 1.07f), Carries);
```

## Assets/Scripts/Night/Hunter.cs
OLD
```
    const float ScreamHalves = 80f, ScreamDoor = 8f, ScreamNear = 15f, ScreamCalm = 0.4f;
```
NEW
```
    const float ScreamHalves = 200f, ScreamDoor = 4f, ScreamNear = 15f, ScreamCalm = 0.4f;
    // With nothing in between it would clip; a shut leaf takes off more than this by itself.
    const float ScreamOpen = 0.5f;
```
OLD
```
            Mixer.Here.Play("Demon screams", from, Mathf.Min(Settings.JumpScares.IsOn ? 1f : ScreamCalm, ScreamHalves / (ScreamHalves + length + shut * ScreamDoor))).minDistance = ScreamNear;
```
NEW
```
            Mixer.Here.Play("Demon screams", from, Mathf.Min(Settings.JumpScares.IsOn ? 1f : ScreamCalm, Mathf.Lerp(ScreamOpen, 1f, Mixer.Here.Way(Crew.Now.View.transform.position, from).Behind) * ScreamHalves / (ScreamHalves + length + shut * ScreamDoor))).minDistance = ScreamNear;
```

## Assets/Scripts/Night/NightClock.cs
OLD
```
Elsewhere = 0.3f, High
```
NEW
```
Elsewhere = 0.9f, High
```

## Assets/Scripts/Night/Bags.cs
OLD
```
Mixer.Here.Play("Strains", who.Eye.position, 0.3f);
```
NEW
```
Mixer.Here.Play("Strains", who.Eye.position, 0.6f);
```
OLD
```
Mixer.Here.Play("Key picked up", thing.transform.position, 0.3f);
```
NEW
```
Mixer.Here.Play("Key picked up", thing.transform.position, 0.5f);
```
OLD
```
thing.transform.position, now.HasFallen ? 0.7f : 0.2f);
```
NEW
```
thing.transform.position, now.HasFallen ? 1f : 0.5f).minDistance = now.HasFallen ? 4f : 2f;
```

## Assets/Scripts/Night/Tools.cs
OLD
```
Mixer.Here.Play("Horn blows", mouth, 1f);
```
NEW
```
Mixer.Here.Play("Horn blows", mouth, 0.55f).minDistance = 5f;
```

## Assets/Scripts/Night/GreatDoor.cs
OLD
```
isHere ? 1f : 0.35f);
```
NEW
```
isHere ? 1f : 0.35f).minDistance = 8f;
```

## Assets/Editor/CastleSetup.cs
OLD
```
        door.Voice = Sound(door.gameObject, 2f);
```
NEW
```
        door.Voice = Sound(door.gameObject, 4f);
```

## Assets/Scripts/Night/Bags.cs
OLD
```
Good.Dentures: return "Plate";
```
NEW
```
Good.Dentures: return "Porcelain breaks";
```

## Assets/Editor/HunterSetup.cs
OLD
```
        hunter.Look = house.Him;
```
NEW
```
        hunter.Look = house.Him;
        hunter.gameObject.AddComponent<Tension>();
```

## Assets/Editor/Sounds/LootSound.cs
OLD
```
        batch.Four("Strains", 0.22f
```
NEW
```
        batch.Four("Porcelain breaks", 0.5f, () => InRoom(Porcelain(), 2f, 1.8f, 0.25f));
        batch.Four("Strains", 0.22f
```
OLD
```
    // In through the teeth, held, and out again.
```
NEW
```
    // The crack, then shards that each have a tone of their own and come to rest one after the other.
    static float[] Porcelain()
    {
        float[] sound = Empty(1.5f);
        Burst(sound, 0f, 3200f, 0.7f, 55f, 1.6f);
        Burst(sound, 0f, 900f, 1.1f, 90f, 0.9f);
        Burst(sound, 0.012f, 5200f, 1f, 40f, 0.9f);
        for (int k = 0; k < 16; k++)
        {
            float at = k < 6 ? R(0f, 0.03f) : 0.05f + 0.75f * Mathf.Pow(R(0f, 1f), 1.6f), tone = R(1900f, 5600f), size = R(0.25f, 0.6f) * Mathf.Exp(-at * 3f);
            Ring(sound, at, tone, R(28f, 60f), size);
            Ring(sound, at, tone * 1.71f, R(50f, 90f), size * 0.5f);
            Burst(sound, at, tone, 2f, 220f, size);
        }
        return sound;
    }

    // In through the teeth, held, and out again.
```

## Assets/Editor/Sounds/DemonSound.cs
The bass has no side: the nails and the scrape tell where he is.
OLD
```
        Drag(sound, 0.03f, 0.22f, 170f, 0.5f, t => 1f - t, 0.5f);
```
NEW
```
        Drag(sound, 0.03f, 0.22f, 170f, 0.5f, t => 1f - t, 0.5f);
        Hiss(sound, 0f, 0.2f, t => (2900f - 900f * t, 1.2f, 2.2f * (1f - t)));
```
OLD
```
R(1900f, 2700f), 2.5f, 160f, 0.35f);
```
NEW
```
R(1900f, 2700f), 2.5f, 90f, 1.8f);
```

## Assets/Editor/Sounds/NightSound.cs
OLD
```
        batch.Four("Host step", 0.24f
```
NEW
```
        batch.Four("Host step", 0.4f
```
