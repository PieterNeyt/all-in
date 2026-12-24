# warm: everything drawn once behind the cover, a level lower for a slow computer, and less work in every frame (goes after all other parts)

## 1. The warm-up (new file: Assets/Scripts/Night/Warmup.cs)

Assets/Scripts/Passage.cs
Before the word goes out that this computer stands here, so that everybody comes out of the cover together.
OLD
```
        (held, loading) = (null, "");
        if (isTogether)
```
NEW
```
        (held, loading) = (null, "");
        for (IEnumerator warm = Warmup.Run(MostWarming); warm.MoveNext();) yield return Still();
        if (isTogether)
```
OLD
```
MostUncalm = 1f, Settling = 0.12f;
```
NEW
```
MostUncalm = 1f, Settling = 0.12f, MostWarming = 4f;
```

Assets/Scripts/Night/House.cs
OLD
```
        if (camera.cameraType == CameraType.Game)
```
NEW
```
        if (camera.cameraType == CameraType.Game && camera != Warmup.Eye)
```

Assets/Scripts/ChairCrowd.cs
The chairs are drawn by hand and not by a renderer, so the warm-up has to ask for them.
OLD
```
    void LateUpdate()
    {
        if (!Room.IsShown || Camera.main == null) return;
```
NEW
```
    void LateUpdate() => Draw();

    public void Draw()
    {
        if (!Room.IsShown || Camera.main == null) return;
```

## 2. AutoQuality may go a level down, and new players begin on Medium

Assets/Scripts/Settings.cs
OLD
```
    readonly int high;
    int value;
```
NEW
```
    readonly int high;
    protected int value;
```
OLD
```
// Which microphone. Kept by its name,
```
NEW
```
// The level of the picture. What the player chose himself is never changed; until then AutoQuality may go down, and that is kept for this graphics card.
public class QualitySetting : Setting
{
    const int Medium = 1;

    static string Found => "Quality found for " + SystemInfo.graphicsDeviceName;

    public QualitySetting() : base("Quality", 0, QualitySettings.names.Length - 1, 1, PlayerPrefs.GetInt(Found, Medium), v => QualitySettings.names[v]) { }

    // Only what the player chooses is written under the key of the setting.
    public bool MayLower => !PlayerPrefs.HasKey(key) && value > Low;

    public void Lower()
    {
        PlayerPrefs.SetInt(Found, --value);
        Settings.SetLevel(value);
    }
}

// Which microphone. Kept by its name,
```
OLD
```
        Quality = new Setting("Quality", 0, QualitySettings.names.Length - 1, 1, QualitySettings.names.Length - 1, v => QualitySettings.names[v]),
        FullScreen
```
NEW
```
        FullScreen
```
OLD
```
    // In the order of the page.
```
NEW
```
    public static readonly QualitySetting Quality = new QualitySetting();

    // In the order of the page.
```
OLD
```
        // On every level AutoQuality chooses how large the picture is drawn.
```
NEW

Assets/Scripts/PictureSize.cs
OLD
```
    const int HeavyLooks = 2, SlowLooks = 4, GrowLooks = 8, FastLooks = 16, MostLooks = 120;
```
NEW
```
    const int HeavyLooks = 2, SlowLooks = 4, GrowLooks = 8, FastLooks = 16, MostLooks = 120, StuckLooks = 20;
```
OLD
```
    int step, lowest, fast = 1, calm = 1, heavy, late, easy, quick, growLooks
```
NEW
```
    int step, lowest, fast = 1, calm = 1, heavy, late, easy, quick, stuck, growLooks
```
OLD
```
    float Budget => Of(Turns);
```
NEW
```
    // For five seconds in a row too slow for 60, with the smallest picture and the calm pace: there is nothing left to do here.
    public bool IsStuck => stuck >= StuckLooks;
    float Budget => Of(Turns);
```
OLD
```
        (time, heavy, late, easy, quick) = (-seconds, 0, 0, 0, 0);
```
NEW
```
        (time, heavy, late, easy, quick, stuck) = (-seconds, 0, 0, 0, 0, 0);
```
OLD
```
        float room = Budget;
        heavy =
```
NEW
```
        float room = Budget;
        stuck = step == lowest && Turns == calm && cost > Math.Max(room * OutOfReach, 1000.0 / Least) ? stuck + 1 : 0;
        heavy =
```

Assets/Scripts/AutoQuality.cs
OLD
```
// Draws the picture as large as this computer can within one turn of the screen, on every quality level. The upscaler
```
NEW
```
// Draws the picture as large as this computer can within one turn of the screen, on every quality level. When the smallest is still too slow it goes a level down, and never up again. The upscaler
```
OLD
```
        if (!size.Add(gpu, Time.unscaledDeltaTime * 1000f)) return;
        Show();
```
NEW
```
        bool isOther = size.Add(gpu, Time.unscaledDeltaTime * 1000f);
        if (size.IsStuck && Settings.Quality.MayLower && !IsTense)
        {
            Settings.Quality.Lower();
            size.Forget();
            Fit();
            Debug.LogFormat(LogType.Log, LogOption.NoStacktrace, this, "Auto quality: gpu {0:0.0} ms, frame {1:0.0} ms, too slow, now {2}", gpu, Time.unscaledDeltaTime * 1000f, Settings.Quality.Words);
            return;
        }
        if (!isOther) return;
        Show();
```
OLD
```
    // Also when the window went to another screen, or the laptop to another refresh rate.
```
NEW
```
    // Another level holds one frame for long: not while he is there, or while the music is afraid.
    static bool IsTense
    {
        get
        {
            if (Mixer.Here != null && Mathf.Max(Mixer.Here.Fear, Mixer.Here.Danger) > 0.3f) return true;
            if (House.Now == null) return false;
            return Night.Now.State.Phase == NightPhase.Stare || House.Now.Him.IsScaring || Hunter.Now.State.Mood is not (HunterMood.Away or HunterMood.Wanders);
        }
    }

    // Also when the window went to another screen, or the laptop to another refresh rate.
```

## 3. Nothing is drawn of somebody in a room that is not seen
Behind a shut door the shader cut all of him away already (Sightlines.Nothing), but every corner of him was still worked out, and he still threw shadows.

Assets/Scripts/Night/House.cs
OLD
```
            int number = body == Crew.Now.Me ? 0 : Crew.Now.At(body).Room + 1;
            if (marked[body] == number) continue;
            marked[body] = number;
            Number(Crew.Now.Bodies[body], (uint)number);
        }
```
NEW
```
            int number = Marking(body == Crew.Now.Me ? 0 : Crew.Now.At(body).Room + 1);
            if (marked[body] == number) continue;
            marked[body] = number;
            MarkBody(Crew.Now.Bodies[body], number);
        }
```
OLD
```
        if (hunter == hunterMarked) return;
        hunterMarked = hunter;
        Number(Him, (uint)hunter);
    }
```
NEW
```
        hunter = Marking(hunter);
        if (hunter == hunterMarked) return;
        hunterMarked = hunter;
        MarkBody(Him, hunter);
        Him.Sheen.enabled = hunter >= 0;
    }

    // Below 0 when that room is not seen.
    int Marking(int number) => number == 0 || Rooms[number - 1] != null && Rooms[number - 1].IsShown ? number : -number;

    static void MarkBody(Component body, int marking)
    {
        Number(body, (uint)Mathf.Abs(marking));
        foreach (Renderer part in body.GetComponentsInChildren<Renderer>(true)) part.forceRenderingOff = marking < 0;
    }
```

## 4. Loot that lies still is left alone
All things of the night, about fifty, were put in their place in every frame, in every room. And what lay in a shut drawer was drawn as soon as its room was seen, because the room switches on everything in it.

Assets/Scripts/Night/Stash.cs
OLD
```
    // Nothing of what lies in it can be seen.
```
NEW
```
    // From 0 to 1.
    public float Opened => open;
    // Nothing of what lies in it can be seen.
```

Assets/Scripts/Night/Bags.cs
OLD
```
        public bool HasLanded;
        public Vector3 From;
        public float Fallen, Falls, PlaysUntil;
```
NEW
```
        public bool HasLanded, IsRoomSeen;
        public Vector3 From;
        public float Fallen, Falls, PlaysUntil, Opened;
        // Where it lies when that can shut.
        public Stash In;
```
OLD
```
        LootThing thing = was.Thing;
        Room room = House.Now.Rooms[now.At.Room];
        Stash stash = StashOf(now);
        if (was.Body != now.Body || was.At.Room != now.At.Room || was.At.At != now.At.At)
        {
```
NEW
```
        LootThing thing = was.Thing;
        Room room = House.Now.Rooms[now.At.Room];
        bool isMoved = was.Body != now.Body || was.At.Room != now.At.Room || was.At.At != now.At.At, isSwitched = was.IsRoomSeen != room.IsShown;
        if (isMoved) was.In = StashOf(now);
        Stash stash = was.In;
        float opened = stash == null ? 0f : stash.Opened;
        if (!isMoved && !isSwitched && was.HasLanded && was.Opened == opened) return;
        (was.IsRoomSeen, was.Opened) = (room.IsShown, opened);
        // The room has switched on or off everything in it.
        if (isSwitched) thing.Forget();
        if (isMoved)
        {
```

## 5. Candles in unseen rooms stand still

Assets/Scripts/Flicker.cs
OLD
```
    float full;

    void Awake() => full = Lamp.intensity;

    void Update()
    {
```
NEW
```
    float full;
    Room room;

    void Awake() => (full, room) = (Lamp.intensity, GetComponentInParent<Room>());

    void Update()
    {
        if (room != null && !room.IsShown) return;
```

## 6. No garbage from words and sounds that did not change

Assets/Scripts/Night/NightWords.cs
OLD
```
    float since, sinceNumber = NumberTime, untilFirst = 1.5f;
```
NEW
```
    float since, sinceNumber = NumberTime, untilFirst = 1.5f;
    int toldNow, moneyNow = -1;
```
OLD
```
        words.text = Told(line.Text.Length);
```
NEW
```
        words.text = Told(toldNow = line.Text.Length);
```
OLD
```
            words.text = Told(Mathf.Clamp(Mathf.CeilToInt(since / line.Length * line.Text.Length), 0, line.Text.Length));
```
NEW
```
            int letters = Mathf.Clamp(Mathf.CeilToInt(since / line.Length * line.Text.Length), 0, line.Text.Length);
            if (letters != toldNow) words.text = Told(toldNow = letters);
```
OLD
```
        string coins = state.Money == 1 ? "1 coin" : $"{state.Money} coins";
        if (money.text != coins) money.text = coins;
```
NEW
```
        if (moneyNow != state.Money)
        {
            moneyNow = state.Money;
            money.text = moneyNow == 1 ? "1 coin" : $"{moneyNow} coins";
        }
```

Assets/Scripts/Mixer.cs
OLD
```
        Kept kept = keeps.Find(k => k.Name == name && k.Sound.On == on);
        if (kept == null)
```
NEW
```
        Kept kept = null;
        // A loop and no Find: every frame, and this leaves no garbage.
        foreach (Kept one in keeps) if (one.Name == name && one.Sound.On == on) kept = one;
        if (kept == null)
```
