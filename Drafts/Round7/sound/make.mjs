// Writes FIXES.md and NEEDS blocks from pairs, so that OLD is always exact.
import fs from 'fs';
const out = [];
const f = (file, ...pairs) => { out.push(`\n## ${file}\n`); for (const [o, n] of pairs) out.push('OLD\n```\n' + o + '\n```\nNEW\n```\n' + n + '\n```\n'); };
f('Assets/Editor/Sounds/ThingSound.cs', ['    static float[] Pushed(float length, float tone, float full)', '    public static float[] Pushed(float length, float tone, float full)']);
f('Assets/Editor/MixerSetup.cs',
[`using System.Linq;
using UnityEditor;
using UnityEngine;`, `using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;`],
[`        mixer.Clips = AssetDatabase.FindAssets(`, `        mixer.Clips = Clips();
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

    static AudioClip[] Clips() => AssetDatabase.FindAssets(`],
[`!clip.name.StartsWith("Opening")).ToArray();
        return mixer;
    }`, `!clip.name.StartsWith("Opening")).ToArray();`]);
f('Assets/Scripts/Mixer.cs',
[`("orture", "Room torture", Floor.Stone, 1.5f, 0.6f, 0.35f)
    };`, `("orture", "Room torture", Floor.Stone, 1.5f, 0.6f, 0.35f),
        ("itchen", "Room kitchen", Floor.Tiles, 1.1f, 0.3f, 0.25f), ("Yard", "Air yard", Floor.Stone, 1.3f, 0.6f, 0.08f), ("Van", "Air van", Floor.Wood, 0.25f, 1f, 0.05f)
    };`],
[`    const int Rays = 4, Located = 12;`, `    const int Rays = 4, Located = 12;
    const float KeepPace = 2.5f;`],
[`    public AudioClip[] Clips;
`, `    // Something that goes on for as long as somebody asks for it.
    class Kept
    {
        public string Name;
        public Sound Sound;
        public float Wanted;
        public int Frame;
    }

    public AudioClip[] Clips;
`],
[`    readonly List<Sound> sounds = new List<Sound>();`, `    readonly List<Sound> sounds = new List<Sound>();
    readonly List<Kept> keeps = new List<Kept>();`],
[`    int here = -1, turn;`, `    int here = -1, turn, set = -1;`],
[`    // A sound in the castle that somebody else plays and moves.`, `    // The same, but asked for in every frame: it comes and goes without a click, and may change all the time.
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

    // A sound in the castle that somebody else plays and moves.`],
[`    public void Sting(string name)
    {
        sting.clip = Pick(name);
        sting.Play();
        stingUntil = Time.time + sting.clip.length;
    }`, `    public void Sting(string name)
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
    }`],
[`        Room room = RoomAt(feet);
        int kind = room == null ? -1 : KindOf(room);
        if (kind >= 0)`, `        int kind = KindAt(feet);
        if (kind >= 0)`],
[`        MixEcho();
        Muffle(delta);`, `        MixEcho();
        KeepUp(delta);
        Muffle(delta);`],
[`    void MixAir(float delta)
    {
        int kind = here < 0 ? -1 : KindOf(rooms[here]);`, `    // Whatever was not asked for in this frame dies away.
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
        int kind = KindHere;`],
[`EchoOf(here < 0 ? null : rooms[here]);`, `EchoOf(KindHere, here < 0 ? null : rooms[here]);`],
[`    static (float seconds, float damp, float wet) EchoOf(Room room)
    {
        int kind = room == null ? -1 : KindOf(room);
        if (kind < 0) return (HallSeconds, HallDamp, HallWet);
        // Bent or narrow, the longest side is what you hear.
        float seconds = Rooms[kind].seconds > 0f ?`, `    static (float seconds, float damp, float wet) EchoOf(int kind, Room room)
    {
        if (kind < 0) return (HallSeconds, HallDamp, HallWet);
        // Bent or narrow, the longest side is what you hear.
        float seconds = Rooms[kind].seconds > 0f || room == null ?`],
[`EchoOf(RoomAt(place)).wet *`, `EchoOf(KindAt(place), RoomAt(place)).wet *`],
[`        // Not under a voice, not in a silence,`, `        // Not outside, not under a voice, not in a silence,`],
[`        if (untilFar > 0f || still < 1f`, `        if (set >= 0 || untilFar > 0f || still < 1f`],
[`    static int KindOf(Room room) =>`, `    int KindHere => set >= 0 ? set : here < 0 ? -1 : KindOf(rooms[here]);

    int KindAt(Vector3 place)
    {
        if (set >= 0) return set;
        Room room = RoomAt(place);
        return room == null ? -1 : KindOf(room);
    }

    static int KindOf(Room room) =>`]);
f('Assets/Scripts/Below.cs',
[`        // While he stands at the maiden there is nothing to hear but you.
        State.IsHushed = now.Step == BelowStep.Maiden && rules.IsHostHere || now.Work == BelowWork.Stare && now.Step == BelowStep.Kitchen;`, `        // While he stands at the maiden there is nothing to hear but you, and while he comes nothing but him. When he has seen you, nothing at all.
        State.IsHushed = now.Step == BelowStep.Maiden && rules.IsHostHere || now.IsComing || now.Alarm == 4;`]);
f('Assets/Scripts/BelowShow.cs',
[`    static readonly Vector3 InHand = new Vector3(0.24f, -0.27f, 0.5f);`, `    // The blade passes this long after its sound begins. The host takes steps of this length.
    const float BladePasses = 0.7f, Stride = 0.68f, Jump = 1.5f;
    static readonly Vector3 InHand = new Vector3(0.24f, -0.27f, 0.5f);`],
[`    float railLong, untilChop, untilDrop, wheel, pressed, bladeSide, chop;`, `    float railLong, untilChop, untilDrop, wheel, pressed, bladeSide, chop, untilChalk, walked;
    Vector3 hostWas;`],
[`            if (bound.By == BelowHold.None && was.By != BelowHold.None) mixer.Play("Barrel knock", at);`, `            if (bound.By != was.By && bound.By != BelowHold.None) mixer.Sting("Music caught");
            if (bound.By == BelowHold.None && was.By != BelowHold.None) mixer.Play("Let loose", at + Vector3.down);`],
[`        if (now.IsComing && !shown.IsComing) mixer.Play("Far steps", BelowMap.Places[BelowMap.DeskSide]);
        if (now.ColdBy >= 0 && shown.ColdBy < 0) mixer.Play("Creak", ColdDoor.position + Vector3.up * 1.2f);
        if (now.Cold == 0f && shown.Cold > 0f) mixer.Play("Door shuts", ColdDoor.position + Vector3.up * 1.2f);`, `        if (now.IsComing && !shown.IsComing) mixer.Play("Steps come down", BelowMap.Places[BelowMap.DeskSide] + Vector3.up);
        if (now.ColdBy >= 0 && shown.ColdBy < 0) mixer.Play("Cold door opens", ColdDoor.position + Vector3.up * 1.2f);
        if (now.Cold == 0f && shown.Cold > 0f) mixer.Play("Cold door shuts", ColdDoor.position + Vector3.up * 1.2f);`],
[`mixer.Play(now.IsPulledA ? "Door handle" : "Chain clink", ArmA.position);`, `mixer.Play(now.IsPulledA ? "Lever pulled" : "Lever falls back", ArmA.position);`],
[`mixer.Play(now.IsPulledB ? "Door handle" : "Chain clink", ArmB.position);
        if (now.Press > 0f && shown.Press == 0f) mixer.Play("Clock gears", Press.position, 0.6f);
        if (now.Press == 1f && shown.Press < 1f) mixer.Play("Press comes down", Press.position);
        if (now.Lid == 1f && shown.Lid < 1f) mixer.Play("Iron maiden shuts", Lid.position + Vector3.up);`, `mixer.Play(now.IsPulledB ? "Lever pulled" : "Lever falls back", ArmB.position);
        if (now.IsPlateDown && !shown.IsPlateDown) mixer.Play("Slab sinks", Plate.position);
        // The lower it is, the harder it has to work.
        if (now.Press != shown.Press && now.Press > 0f && now.Press < 1f) mixer.Keep("Press turns", Press, 0.9f, now.Press > shown.Press ? 0.9f + 0.35f * now.Press : 1.35f);
        if (now.Press == 1f && shown.Press < 1f) mixer.Play("Press lands", Press.position);
        if (now.Lid > 0f && shown.Lid == 0f) mixer.Play("Lid shuts", Lid.position + Vector3.up);
        if (now.Lid < 1f && shown.Lid == 1f) mixer.Play("Lid opens", Lid.position + Vector3.up);`],
[`        float side = Mathf.Sign(BelowLook.BladeAngle(now.Clock));`, `        // Early enough to be heard when it passes, and not after.
        float side = Mathf.Sign(BelowLook.BladeAngle(now.Clock + BladePasses));`],
[`        Hum(now, mixer);
        if (!now.IsShutIn) Cook(now, mixer);
    }`, `        Hum(now, mixer);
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
    }`],
[`        untilDrop -= Time.deltaTime;`, `        untilChalk -= Time.deltaTime;
        if (now.Work == BelowWork.Write && untilChalk <= 0f)
        {
            untilChalk = Random.Range(1.5f, 2.6f);
            mixer.Play("Chalk writes", Actor.Gait.Walker.Head.position + Actor.Gait.transform.forward * 0.5f);
        }
        untilDrop -= Time.deltaTime;`],
[`        (shown.IsComing, shown.ColdBy,`, `        shown.IsPlateDown = now.IsPlateDown;
        (shown.IsComing, shown.ColdBy,`]);
f('Assets/Scripts/CellarShow.cs',
[`            mixer.Play("Rack wheel", Lever.position);`, `            mixer.Play("Lever pulled", Lever.position);`],
[`mixer.Play("Cloth slides", BookLeft.position, 0.5f);
        if (now.Written > heardWritten) mixer.Play("Cloth slides", BookLeft.position, 0.25f);`, `mixer.Play(now.IsBookShut ? "Book shuts" : "Paper rustles", BookLeft.position);
        if (now.Written > heardWritten) mixer.Play("Pen scratches", BookLeft.position);`]);
f('Assets/Scripts/CellarTunnels.cs',
[`        // Behind you, and there is nothing.`, `        // Behind you, and there is nothing. For a while there is not even music.
        Mixer.Here.Hold(3f);`]);
f('Assets/Scripts/Ending/EscapeShow.cs',
[`    int struck;
    bool wasRight, wasLeft;`, `    float untilRattle;
    int struck, passing = -1;
    readonly bool[] isSat = new bool[2];
    EscapeStep heard;`],
[`        else (sun, struck) = (0f, 0);`, `        else (sun, struck) = (0f, 0);
        Hear(now, isAtTable);`],
[`    static void Put(GameObject[] things, bool isOn)`, `    // Where you are, who gets up or sits down, and the music: none before the sun is there.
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

    static void Put(GameObject[] things, bool isOn)`],
[`    readonly Vector3[] boltRest = new Vector3[2];`, `    readonly Vector3[] boltRest = new Vector3[2];
    bool hadSandwich;`],
[`Mixer.Here.Play("Door lock", Bolts[i].position, 0.8f);`, `Mixer.Here.Play("Bolt slides", Bolts[i].position);`],
[`        if (isRight && !wasRight) Mixer.Here.Play("Rack wheel", Wheel.position, 0.8f);
        if (isLeft && !wasLeft) Mixer.Here.Play("Chain clink", Wheel.position, 0.9f);
        (wasRight, wasLeft) = (isRight, isLeft);`, `        if (isRight && now.Wheel < 1f) Mixer.Here.Keep("Gate wheel", Wheel, 0.9f, 0.9f + 0.25f * now.Wheel);
        // Nobody holds it.
        if (!isRight && now.Wheel > 0f && !now.IsGateOpen) Mixer.Here.Keep("Gate chain", Wheel, 0.8f, 0.85f + 0.3f * now.Wheel);
        untilRattle -= delta;
        if (isLeft && untilRattle <= 0f)
        {
            untilRattle = 0.8f;
            Mixer.Here.Play("Cage rattles", Wheel.position, 0.5f);
        }`],
[`        if (now.Gate > 0f && gate == 0f) Mixer.Here.Play("Creak", Gates[0].position, 1f);`, `        // As long as it moves: loud while somebody pushes, softer when it falls back.
        if (Mathf.Abs(now.Gate - gate) > 0.003f) Mixer.Here.Keep("Gate groans", Gates[0], now.Gate > gate ? 1f : 0.45f, now.Gate > gate ? 0.9f + 0.2f * gate : 0.8f);
        // Whoever comes in later finds it open.
        if (now.IsGateOpen && !wasOpen && gate > 0.5f)
        {
            Mixer.Here.Play("Gate bangs open", Gates[0].position);
            Mixer.Here.Sting("Music won");
        }
        wasOpen = now.IsGateOpen;`],
[`    int struck, passing = -1;`, `    int struck, passing = -1;
    bool wasOpen;`],
[`        // The outer walls of the corridor and the hall of frames, see EndingModels.
        bool isInWing = at.z > 0f && at.z < 13.5f && at.x > -2.1f && at.x < (at.z < 8.4f ? 2.1f : 17.6f);
        float ahead = Mathf.InverseLerp(2.5f, -2f, at.z), beside = isInWing ?`, `        float ahead = Mathf.InverseLerp(2.5f, -2f, at.z), beside = IsInWing(at) ?`],
[`            AudioSource.PlayClipAtPoint(Clock, ClockAt.position, 0.7f);`, `            Mixer.Here.Play("Clock strike", ClockAt.position);`]);
f('Assets/Scripts/Ending/HomeShow.cs',
[`    Quaternion papersRest;`, `    Quaternion papersRest;
    float untilRustle;`],
[`        papersRest = Papers.localRotation;`, `        papersRest = Papers.localRotation;
        Mixer.Here.Place("Van");`],
[`        if (now != spot && now == HomeSpot.BackSeat) Mixer.Here.Play("Cloth slides", Papers.position, 0.35f);
        spot = now;
        bool isBack = now == HomeSpot.BackSeat;`, `        spot = now;
        bool isBack = now == HomeSpot.BackSeat;
        Hear(isBack);`],
[`    // It always finds him, and he is never any smaller.`, `    // The engine, and only when nobody waves any more a tune that is right for once. Then paper.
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

    // It always finds him, and he is never any smaller.`],
[`    RenderTexture picture;`, `    int rustles;
    RenderTexture picture;`]);
f('Assets/Scripts/Ending/HomeScreen.cs',
[`        AudioListener.volume = 0f;
        yield return new WaitForSeconds(Silence);`, `        AudioListener.volume = 0f;
        // No engine and no paper under the names.
        FindAnyObjectByType<HomeShow>().enabled = false;
        yield return new WaitForSeconds(Silence);`],
[`        Credits.enabled = true;
        float half`, `        Credits.enabled = true;
        AudioListener.volume = Settings.Loudness;
        // The waltz that he hums over his soup.
        Mixer.Here.Credits("Music host");
        float half`],
[`        yield return new WaitForSeconds(Rest);`, `        for (float t = 0f; t < 1f; t += Time.deltaTime / Rest)
        {
            AudioListener.volume = Settings.Loudness * (1f - t);
            yield return null;
        }`]);
const save = (file, title) => { fs.writeFileSync(file, title + out.join('\n')); out.length = 0; };
save(process.argv[2], '# Sound of the night, the cellar and the way out\nApply only after NightSound.cs is in Assets and made: the Mixer throws on a name it does not know.\n');

f('Assets/Editor/Ending/EscapeSetup.cs',
[`new[] { AirOf("Room gallery", wing, 0.5f), AirOf("Corridor draught", wing, 0.35f) });`, `new AudioSource[0]);`],
[`(show.Clock, show.ClockAt) = (Clip("Clock strike"), Point("Clock", root, V(0f, 4f, -15f), 0f));`, `show.ClockAt = Point("Clock", root, V(0f, 4f, -15f), 0f);`]);
f('Assets/Scripts/Ending/EscapeShow.cs', [`    public AudioClip Clock;
    public Transform ClockAt;`, `    public Transform ClockAt;`]);
f('Assets/Editor/Ending/HomeSetup.cs', [`new[] { AirOf("Corridor draught", van, 0.5f) });`, `new AudioSource[0]);`]);
f('Assets/Editor/Ending/EndingScene.cs', [`    // Everywhere, softly.
    public static AudioSource AirOf(string clip, Transform parent, float loudness)
    {
        var source = Group("Air " + clip, parent).gameObject.AddComponent<AudioSource>();
        (source.clip, source.loop, source.volume, source.spatialBlend) = (Clip(clip), true, loudness, 0f);
        return source;
    }

    static Material Made(`, `    static Material Made(`]);
f('Assets/Editor/BelowSetup.cs', [`        "Cutlery", "Door handle", "Clock gears", "Press comes down", "Iron maiden shuts", "Host close",`, `        "Cutlery", "Lever pulled", "Lever falls back", "Slab sinks", "Press turns", "Press lands", "Lid shuts", "Lid opens", "Cold door opens", "Cold door shuts", "Let loose", "Steps come down", "Host step", "Chalk writes", "Music caught", "Room kitchen", "Host close",`]);
f('Assets/Editor/CellarSetup.cs', [`"Room cellar", "Corridor draught",`, `"Lever pulled", "Book shuts", "Paper rustles", "Pen scratches", "Room cellar", "Corridor draught",`]);
f('Assets/Scripts/HuntGame.cs', [`        HuntPlayer me = HuntRules.Of(ref State, Me), was = HuntRules.Of(ref shown, Me);
        if (me.Shut > 0f`, `        if (State.Hung < 0 && shown.Hung >= 0 && State.Phase == HuntPhase.Playing) mixer.Play("Let loose", HuntRules.Hook);
        HuntPlayer me = HuntRules.Of(ref State, Me), was = HuntRules.Of(ref shown, Me);
        if (me.Shut > 0f`]);
save(process.argv[3], '# In the files of others, together with FIXES.md: the setups and the hunt\n');
