# Sound of the night, the cellar and the way out
Apply only after NightSound.cs is in Assets and made: the Mixer throws on a name it does not know.

## Assets/Editor/Sounds/ThingSound.cs

OLD
```
    static float[] Pushed(float length, float tone, float full)
```
NEW
```
    public static float[] Pushed(float length, float tone, float full)
```


## Assets/Editor/MixerSetup.cs

OLD
```
using System.Linq;
using UnityEditor;
using UnityEngine;
```
NEW
```
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
```

OLD
```
        mixer.Clips = AssetDatabase.FindAssets(
```
NEW
```
        mixer.Clips = Clips();
        return mixer;
    }

    // Only the sounds again in every scene that has a mixer, after new ones were made.
    public static string Refresh()
    {
        if (EditorApplication.isPlaying) throw new System.InvalidOperationException("Not while the game runs.");
        if (EditorSceneManager.GetActiveScene().isDirty) throw new System.InvalidOperationException("Save the open scene first.");
        AudioClip[] clips = Clips();
        string report = clips.Length + " sounds";
        foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
        {
            var open = EditorSceneManager.OpenScene(scene.path);
            var mixer = Object.FindAnyObjectByType<Mixer>();
            if (mixer == null) continue;
            mixer.Clips = clips;
            EditorUtility.SetDirty(mixer);
            EditorSceneManager.SaveScene(open);
            report += ", " + open.name;
        }
        return report;
    }

    static AudioClip[] Clips() => AssetDatabase.FindAssets(
```

OLD
```
!clip.name.StartsWith("Opening")).ToArray();
        return mixer;
    }
```
NEW
```
!clip.name.StartsWith("Opening")).ToArray();
```


## Assets/Scripts/Mixer.cs

OLD
```
("orture", "Room torture", Floor.Stone, 1.5f, 0.6f, 0.35f)
    };
```
NEW
```
("orture", "Room torture", Floor.Stone, 1.5f, 0.6f, 0.35f),
        ("itchen", "Room kitchen", Floor.Tiles, 1.1f, 0.3f, 0.25f), ("Yard", "Air yard", Floor.Stone, 1.3f, 0.6f, 0.08f), ("Van", "Air van", Floor.Wood, 0.25f, 1f, 0.05f)
    };
```

OLD
```
    const int Rays = 4, Located = 12;
```
NEW
```
    const int Rays = 4, Located = 12;
    const float KeepPace = 2.5f;
```

OLD
```
    public AudioClip[] Clips;

```
NEW
```
    // Something that goes on for as long as somebody asks for it.
    class Kept
    {
        public string Name;
        public Sound Sound;
        public float Wanted;
        public int Frame;
    }

    public AudioClip[] Clips;

```

OLD
```
    readonly List<Sound> sounds = new List<Sound>();
```
NEW
```
    readonly List<Sound> sounds = new List<Sound>();
    readonly List<Kept> keeps = new List<Kept>();
```

OLD
```
    int here = -1, turn;
```
NEW
```
    int here = -1, turn, set = -1;
```

OLD
```
    // A sound in the castle that somebody else plays and moves.
```
NEW
```
    // The same, but asked for in every frame: it comes and goes without a click, and may change all the time.
    public void Keep(string name, Transform on, float loudness, float pitch = 1f)
    {
        Kept kept = keeps.Find(k => k.Name == name && k.Sound.On == on);
        if (kept == null)
        {
            AudioSource source = Loop(name, on, 0f);
            keeps.Add(kept = new Kept { Name = name, Sound = sounds.Find(s => s.Source == source) });
        }
        (kept.Wanted, kept.Frame, kept.Sound.Source.pitch) = (loudness, Time.frameCount, pitch);
    }

    // Where there are no rooms the story says where you are, by a word of Rooms. Then there is no castle around you to hear either. Null gives the rooms back.
    public void Place(string word)
    {
        set = word == null ? -1 : Array.FindIndex(Rooms, r => r.word == word);
        if (word != null && set < 0) throw new ArgumentException($"There is no place {word}.");
    }

    // A sound in the castle that somebody else plays and moves.
```

OLD
```
    public void Sting(string name)
    {
        sting.clip = Pick(name);
        sting.Play();
        stingUntil = Time.time + sting.clip.length;
    }
```
NEW
```
    public void Sting(string name)
    {
        (sting.clip, sting.loop) = (Pick(name), false);
        sting.Play();
        stingUntil = Time.time + sting.clip.length;
    }

    // Over the names at the end: also heard when everything else has been told to be silent.
    public void Credits(string name)
    {
        Sting(name);
        (sting.loop, stingUntil) = (true, float.PositiveInfinity);
    }
```

OLD
```
        Room room = RoomAt(feet);
        int kind = room == null ? -1 : KindOf(room);
        if (kind >= 0)
```
NEW
```
        int kind = KindAt(feet);
        if (kind >= 0)
```

OLD
```
        MixEcho();
        Muffle(delta);
```
NEW
```
        MixEcho();
        KeepUp(delta);
        Muffle(delta);
```

OLD
```
    void MixAir(float delta)
    {
        int kind = here < 0 ? -1 : KindOf(rooms[here]);
```
NEW
```
    // Whatever was not asked for in this frame dies away.
    void KeepUp(float delta)
    {
        for (int i = keeps.Count - 1; i >= 0; i--)
        {
            Kept kept = keeps[i];
            bool isGone = kept.Sound.On == null;
            float wanted = kept.Frame == Time.frameCount ? kept.Wanted : 0f;
            kept.Sound.Loudness = Mathf.MoveTowards(kept.Sound.Loudness, wanted, delta * KeepPace);
            if (!isGone && (kept.Frame == Time.frameCount || kept.Sound.Loudness > 0f)) continue;
            kept.Sound.Source.Stop();
            keeps.RemoveAt(i);
        }
    }

    void MixAir(float delta)
    {
        int kind = KindHere;
```

OLD
```
EchoOf(here < 0 ? null : rooms[here]);
```
NEW
```
EchoOf(KindHere, here < 0 ? null : rooms[here]);
```

OLD
```
    static (float seconds, float damp, float wet) EchoOf(Room room)
    {
        int kind = room == null ? -1 : KindOf(room);
        if (kind < 0) return (HallSeconds, HallDamp, HallWet);
        // Bent or narrow, the longest side is what you hear.
        float seconds = Rooms[kind].seconds > 0f ?
```
NEW
```
    static (float seconds, float damp, float wet) EchoOf(int kind, Room room)
    {
        if (kind < 0) return (HallSeconds, HallDamp, HallWet);
        // Bent or narrow, the longest side is what you hear.
        float seconds = Rooms[kind].seconds > 0f || room == null ?
```

OLD
```
EchoOf(RoomAt(place)).wet *
```
NEW
```
EchoOf(KindAt(place), RoomAt(place)).wet *
```

OLD
```
        // Not under a voice, not in a silence,
```
NEW
```
        // Not outside, not under a voice, not in a silence,
```

OLD
```
        if (untilFar > 0f || still < 1f
```
NEW
```
        if (set >= 0 || untilFar > 0f || still < 1f
```

OLD
```
    static int KindOf(Room room) =>
```
NEW
```
    int KindHere => set >= 0 ? set : here < 0 ? -1 : KindOf(rooms[here]);

    int KindAt(Vector3 place)
    {
        if (set >= 0) return set;
        Room room = RoomAt(place);
        return room == null ? -1 : KindOf(room);
    }

    static int KindOf(Room room) =>
```


## Assets/Scripts/Below.cs

OLD
```
        // While he stands at the maiden there is nothing to hear but you.
        State.IsHushed = now.Step == BelowStep.Maiden && rules.IsHostHere || now.Work == BelowWork.Stare && now.Step == BelowStep.Kitchen;
```
NEW
```
        // While he stands at the maiden there is nothing to hear but you, and while he comes nothing but him. When he has seen you, nothing at all.
        State.IsHushed = now.Step == BelowStep.Maiden && rules.IsHostHere || now.IsComing || now.Alarm == 4;
```


## Assets/Scripts/BelowShow.cs

OLD
```
    static readonly Vector3 InHand = new Vector3(0.24f, -0.27f, 0.5f);
```
NEW
```
    // The blade passes this long after its sound begins. The host takes steps of this length.
    const float BladePasses = 0.7f, Stride = 0.68f, Jump = 1.5f;
    static readonly Vector3 InHand = new Vector3(0.24f, -0.27f, 0.5f);
```

OLD
```
    float railLong, untilChop, untilDrop, wheel, pressed, bladeSide, chop;
```
NEW
```
    float railLong, untilChop, untilDrop, wheel, pressed, bladeSide, chop, untilChalk, walked;
    Vector3 hostWas;
```

OLD
```
            if (bound.By == BelowHold.None && was.By != BelowHold.None) mixer.Play("Barrel knock", at);
```
NEW
```
            if (bound.By != was.By && bound.By != BelowHold.None) mixer.Sting("Music caught");
            if (bound.By == BelowHold.None && was.By != BelowHold.None) mixer.Play("Let loose", at + Vector3.down);
```

OLD
```
        if (now.IsComing && !shown.IsComing) mixer.Play("Far steps", BelowMap.Places[BelowMap.DeskSide]);
        if (now.ColdBy >= 0 && shown.ColdBy < 0) mixer.Play("Creak", ColdDoor.position + Vector3.up * 1.2f);
        if (now.Cold == 0f && shown.Cold > 0f) mixer.Play("Door shuts", ColdDoor.position + Vector3.up * 1.2f);
```
NEW
```
        if (now.IsComing && !shown.IsComing) mixer.Play("Steps come down", BelowMap.Places[BelowMap.DeskSide] + Vector3.up);
        if (now.ColdBy >= 0 && shown.ColdBy < 0) mixer.Play("Cold door opens", ColdDoor.position + Vector3.up * 1.2f);
        if (now.Cold == 0f && shown.Cold > 0f) mixer.Play("Cold door shuts", ColdDoor.position + Vector3.up * 1.2f);
```

OLD
```
mixer.Play(now.IsPulledA ? "Door handle" : "Chain clink", ArmA.position);
```
NEW
```
mixer.Play(now.IsPulledA ? "Lever pulled" : "Lever falls back", ArmA.position);
```

OLD
```
mixer.Play(now.IsPulledB ? "Door handle" : "Chain clink", ArmB.position);
        if (now.Press > 0f && shown.Press == 0f) mixer.Play("Clock gears", Press.position, 0.6f);
        if (now.Press == 1f && shown.Press < 1f) mixer.Play("Press comes down", Press.position);
        if (now.Lid == 1f && shown.Lid < 1f) mixer.Play("Iron maiden shuts", Lid.position + Vector3.up);
```
NEW
```
mixer.Play(now.IsPulledB ? "Lever pulled" : "Lever falls back", ArmB.position);
        if (now.IsPlateDown && !shown.IsPlateDown) mixer.Play("Slab sinks", Plate.position);
        // The lower it is, the harder it has to work.
        if (now.Press != shown.Press && now.Press > 0f && now.Press < 1f) mixer.Keep("Press turns", Press, 0.9f, now.Press > shown.Press ? 0.9f + 0.35f * now.Press : 1.35f);
        if (now.Press == 1f && shown.Press < 1f) mixer.Play("Press lands", Press.position);
        if (now.Lid > 0f && shown.Lid == 0f) mixer.Play("Lid shuts", Lid.position + Vector3.up);
        if (now.Lid < 1f && shown.Lid == 1f) mixer.Play("Lid opens", Lid.position + Vector3.up);
```

OLD
```
        float side = Mathf.Sign(BelowLook.BladeAngle(now.Clock));
```
NEW
```
        // Early enough to be heard when it passes, and not after.
        float side = Mathf.Sign(BelowLook.BladeAngle(now.Clock + BladePasses));
```

OLD
```
        Hum(now, mixer);
        if (!now.IsShutIn) Cook(now, mixer);
    }
```
NEW
```
        Hum(now, mixer);
        Walk(mixer);
        if (!now.IsShutIn) Cook(now, mixer);
    }

    // Whoever hides has to hear where he goes.
    void Walk(Mixer mixer)
    {
        Vector3 at = Actor.Gait.transform.position;
        float moved = Vector3.Distance(at, hostWas);
        hostWas = at;
        // Put somewhere else in the dark.
        if (!Story.State.IsHostHere || moved > Jump) return;
        walked += moved;
        if (walked < Stride) return;
        walked = 0f;
        mixer.Play("Host step", at);
    }
```

OLD
```
        untilDrop -= Time.deltaTime;
```
NEW
```
        untilChalk -= Time.deltaTime;
        if (now.Work == BelowWork.Write && untilChalk <= 0f)
        {
            untilChalk = Random.Range(1.5f, 2.6f);
            mixer.Play("Chalk writes", Actor.Gait.Walker.Head.position + Actor.Gait.transform.forward * 0.5f);
        }
        untilDrop -= Time.deltaTime;
```

OLD
```
        (shown.IsComing, shown.ColdBy,
```
NEW
```
        shown.IsPlateDown = now.IsPlateDown;
        (shown.IsComing, shown.ColdBy,
```


## Assets/Scripts/CellarShow.cs

OLD
```
            mixer.Play("Rack wheel", Lever.position);
```
NEW
```
            mixer.Play("Lever pulled", Lever.position);
```

OLD
```
mixer.Play("Cloth slides", BookLeft.position, 0.5f);
        if (now.Written > heardWritten) mixer.Play("Cloth slides", BookLeft.position, 0.25f);
```
NEW
```
mixer.Play(now.IsBookShut ? "Book shuts" : "Paper rustles", BookLeft.position);
        if (now.Written > heardWritten) mixer.Play("Pen scratches", BookLeft.position);
```


## Assets/Scripts/CellarTunnels.cs

OLD
```
        // Behind you, and there is nothing.
```
NEW
```
        // Behind you, and there is nothing. For a while there is not even music.
        Mixer.Here.Hold(3f);
```


## Assets/Scripts/Ending/EscapeShow.cs

OLD
```
    int struck;
    bool wasRight, wasLeft;
```
NEW
```
    float untilRattle;
    int struck, passing = -1;
    readonly bool[] isSat = new bool[2];
    EscapeStep heard;
```

OLD
```
        else (sun, struck) = (0f, 0);
```
NEW
```
        else (sun, struck) = (0f, 0);
        Hear(now, isAtTable);
```

OLD
```
    static void Put(GameObject[] things, bool isOn)
```
NEW
```
    // Where you are, who gets up or sits down, and the music: none before the sun is there.
    void Hear(EscapeState now, bool isAtTable)
    {
        Mixer mixer = Mixer.Here;
        bool isOutside = now.Step > EscapeStep.Frames && !IsInWing(View.transform.position - Doorway.position);
        mixer.Place(isAtTable ? "Dining" : isOutside ? "Yard" : "gallery");
        if (now.Passing != passing && now.Passing >= 0) mixer.Play("Rug lifted", BroAtDoor.transform.position + Vector3.up, 0.7f);
        if (now.HasSandwich && !hadSandwich) mixer.Play("Paper rustles", BroAtDoor.transform.position + Vector3.up * 0.8f);
        (passing, hadSandwich) = (now.Passing, now.HasSandwich);
        for (int i = 0; i < 2; i++)
        {
            bool isSitting = now.Seats[i] >= 0;
            if (isSitting != isSat[i]) mixer.Play(now.Step == EscapeStep.Yard || now.Step == EscapeStep.Away ? "Van door" : "Creak", NetStage.Now.Bodies[i].Eye.position, 0.8f);
            isSat[i] = isSitting;
        }
        if (now.Step == EscapeStep.Away && heard == EscapeStep.Yard) mixer.Play("Van starts", Game.VanSeats[0].transform.position);
        heard = now.Step;
        if (now.Step == EscapeStep.Morning && sun < SunAfter) mixer.Hold(0.5f);
        mixer.Piece(now.Step == EscapeStep.Morning ? "Music safe" : null);
    }

    // The outer walls of the corridor and the hall of frames, see EndingModels.
    static bool IsInWing(Vector3 at) => at.z > 0f && at.z < 13.5f && at.x > -2.1f && at.x < (at.z < 8.4f ? 2.1f : 17.6f);

    static void Put(GameObject[] things, bool isOn)
```

OLD
```
    readonly Vector3[] boltRest = new Vector3[2];
```
NEW
```
    readonly Vector3[] boltRest = new Vector3[2];
    bool hadSandwich;
```

OLD
```
Mixer.Here.Play("Door lock", Bolts[i].position, 0.8f);
```
NEW
```
Mixer.Here.Play("Bolt slides", Bolts[i].position);
```

OLD
```
        if (isRight && !wasRight) Mixer.Here.Play("Rack wheel", Wheel.position, 0.8f);
        if (isLeft && !wasLeft) Mixer.Here.Play("Chain clink", Wheel.position, 0.9f);
        (wasRight, wasLeft) = (isRight, isLeft);
```
NEW
```
        if (isRight && now.Wheel < 1f) Mixer.Here.Keep("Gate wheel", Wheel, 0.9f, 0.9f + 0.25f * now.Wheel);
        // Nobody holds it.
        if (!isRight && now.Wheel > 0f && !now.IsGateOpen) Mixer.Here.Keep("Gate chain", Wheel, 0.8f, 0.85f + 0.3f * now.Wheel);
        untilRattle -= delta;
        if (isLeft && untilRattle <= 0f)
        {
            untilRattle = 0.8f;
            Mixer.Here.Play("Cage rattles", Wheel.position, 0.5f);
        }
```

OLD
```
        if (now.Gate > 0f && gate == 0f) Mixer.Here.Play("Creak", Gates[0].position, 1f);
```
NEW
```
        // As long as it moves: loud while somebody pushes, softer when it falls back.
        if (Mathf.Abs(now.Gate - gate) > 0.003f) Mixer.Here.Keep("Gate groans", Gates[0], now.Gate > gate ? 1f : 0.45f, now.Gate > gate ? 0.9f + 0.2f * gate : 0.8f);
        // Whoever comes in later finds it open.
        if (now.IsGateOpen && !wasOpen && gate > 0.5f)
        {
            Mixer.Here.Play("Gate bangs open", Gates[0].position);
            Mixer.Here.Sting("Music won");
        }
        wasOpen = now.IsGateOpen;
```

OLD
```
    int struck, passing = -1;
```
NEW
```
    int struck, passing = -1;
    bool wasOpen;
```

OLD
```
        // The outer walls of the corridor and the hall of frames, see EndingModels.
        bool isInWing = at.z > 0f && at.z < 13.5f && at.x > -2.1f && at.x < (at.z < 8.4f ? 2.1f : 17.6f);
        float ahead = Mathf.InverseLerp(2.5f, -2f, at.z), beside = isInWing ?
```
NEW
```
        float ahead = Mathf.InverseLerp(2.5f, -2f, at.z), beside = IsInWing(at) ?
```

OLD
```
            AudioSource.PlayClipAtPoint(Clock, ClockAt.position, 0.7f);
```
NEW
```
            Mixer.Here.Play("Clock strike", ClockAt.position);
```


## Assets/Scripts/Ending/HomeShow.cs

OLD
```
    Quaternion papersRest;
```
NEW
```
    Quaternion papersRest;
    float untilRustle;
```

OLD
```
        papersRest = Papers.localRotation;
```
NEW
```
        papersRest = Papers.localRotation;
        Mixer.Here.Place("Van");
```

OLD
```
        if (now != spot && now == HomeSpot.BackSeat) Mixer.Here.Play("Cloth slides", Papers.position, 0.35f);
        spot = now;
        bool isBack = now == HomeSpot.BackSeat;
```
NEW
```
        spot = now;
        bool isBack = now == HomeSpot.BackSeat;
        Hear(isBack);
```

OLD
```
    // It always finds him, and he is never any smaller.
```
NEW
```
    // The engine, and only when nobody waves any more a tune that is right for once. Then paper.
    void Hear(bool isBack)
    {
        Mixer mixer = Mixer.Here;
        float speed = Game.State.IsDriving ? HomeGame.SpeedAt(Game.Distance) : 0f;
        mixer.Keep("Van engine", Game.Van.transform, isBack ? 0.45f : 0.7f, Mathf.Lerp(0.72f, 1.25f, speed / 11f));
        mixer.Keep("Van rolls", Game.Van.transform, Mathf.InverseLerp(0f, 11f, speed) * (isBack ? 0.4f : 0.75f), Mathf.Lerp(0.8f, 1.1f, speed / 11f));
        mixer.Piece(spot == HomeSpot.Gone || isBack ? "Music safe" : null);
        if (!isBack) return;
        untilRustle -= Time.deltaTime;
        // Not with a full mouth.
        if (untilRustle > 0f || Mixer.IsTalking()) return;
        mixer.Play(rustles % 3 == 2 ? "Somebody chews" : "Paper rustles", Papers.position);
        untilRustle = rustles++ == 0 ? 2.2f : UnityEngine.Random.Range(1.8f, 4f);
    }

    // It always finds him, and he is never any smaller.
```

OLD
```
    RenderTexture picture;
```
NEW
```
    int rustles;
    RenderTexture picture;
```


## Assets/Scripts/Ending/HomeScreen.cs

OLD
```
        AudioListener.volume = 0f;
        yield return new WaitForSeconds(Silence);
```
NEW
```
        AudioListener.volume = 0f;
        // No engine and no paper under the names.
        FindAnyObjectByType<HomeShow>().enabled = false;
        yield return new WaitForSeconds(Silence);
```

OLD
```
        Credits.enabled = true;
        float half
```
NEW
```
        Credits.enabled = true;
        AudioListener.volume = Settings.Loudness;
        // The waltz that he hums over his soup.
        Mixer.Here.Credits("Music host");
        float half
```

OLD
```
        yield return new WaitForSeconds(Rest);
```
NEW
```
        for (float t = 0f; t < 1f; t += Time.deltaTime / Rest)
        {
            AudioListener.volume = Settings.Loudness * (1f - t);
            yield return null;
        }
```
