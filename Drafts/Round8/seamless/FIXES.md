# seamless: Menu, film, Hall, Castle, Dinner

Assets/Scripts/Net/NetWorld.cs
OLD
```
    NetworkList<Fact> facts;
```
NEW
```
    NetworkList<Fact> facts;
    readonly NetworkVariable<Trip> trip = new NetworkVariable<Trip>();
```
OLD
```
public struct StoryCopy : INetworkSerializeByMemcpy
```
NEW
```
// Names of scenes: which one everybody loads while they play, which one everybody goes to, and in which one the eyes may open. See Passage.
public struct Trip : INetworkSerializeByMemcpy
{
    public FixedString32Bytes Coming, Going, Opened;
}

public struct StoryCopy : INetworkSerializeByMemcpy
```
OLD
```
    public int Scene => scene.Value;
```
NEW
```
    public int Scene => scene.Value;
    // Kept as words, because Passage asks every frame.
    public string Coming { get; private set; } = "";
    public string Going { get; private set; } = "";
    public string Opened { get; private set; } = "";
```
OLD
```
        Now = this;
        if (IsServer)
```
NEW
```
        Now = this;
        DontDestroyOnLoad(gameObject);
        trip.OnValueChanged += Travel;
        Travel(default, trip.Value);
        if (IsServer)
```
OLD
```
        Now = null;
        if (IsServer)
```
NEW
```
        Now = null;
        trip.OnValueChanged -= Travel;
        if (IsServer)
```
OLD
```
    // The host says how something is, not what happened to it.
```
NEW
```
    void Travel(Trip _, Trip now) => (Coming, Going, Opened) = (now.Coming.ToString(), now.Going.ToString(), now.Opened.ToString());

    public void Prepare(string next)
    {
        Trip now = trip.Value;
        now.Coming = next;
        trip.Value = now;
    }

    public void GoTo(string next)
    {
        Trip now = trip.Value;
        now.Coming = now.Going = next;
        trip.Value = now;
    }

    public void Open(string next)
    {
        Trip now = trip.Value;
        now.Opened = next;
        trip.Value = now;
    }

    // The host says how something is, not what happened to it.
```

Assets/Scripts/Net/NetPlayer.cs
OLD
```
using Unity.Netcode;
```
NEW
```
using Unity.Collections;
using Unity.Netcode;
```
OLD
```
    readonly NetworkVariable<Moved> stoodAt =
```
NEW
```
    // The scene this computer has loaded and not entered, and the one it entered last. See Passage.
    readonly NetworkVariable<FixedString32Bytes> has = new NetworkVariable<FixedString32Bytes>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    readonly NetworkVariable<FixedString32Bytes> stands = new NetworkVariable<FixedString32Bytes>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    readonly NetworkVariable<Moved> stoodAt =
```
OLD
```
    public Speaker Who => who.Value;
```
NEW
```
    public Speaker Who => who.Value;
    public string Has => has.Value.ToString();
    public string Stands => stands.Value.ToString();
    string toldHas = "";

    // Called every frame.
    public void TellHas(string scene)
    {
        if (scene == toldHas) return;
        has.Value = toldHas = scene;
    }

    public void TellStands(string scene) => stands.Value = scene;

    public static bool IsHostIn(string scene) => Everybody.Exists(p => p.IsOwnedByServer && p.Stands == scene);

```
OLD
```
        Everybody.Add(this);
```
NEW
```
        Everybody.Add(this);
        DontDestroyOnLoad(gameObject);
```

Assets/Scripts/Net/Session.cs
OLD
```
        if (!IsTogether) Passage.Go(scene);
        else if (Decides)
        {
            SceneEventProgressStatus status = Now.Manager.SceneManager.LoadScene(scene, LoadSceneMode.Single);
            if (status != SceneEventProgressStatus.Started) throw new InvalidOperationException($"Cannot go to {scene}: {status}");
        }
    }
```
NEW
```
        if (Decides) Passage.Go(scene);
    }

    // Some time before Go, when it is sure: both computers load the scene while everybody plays.
    public static void Prepare(string scene)
    {
        if (Decides) Passage.Prepare(scene);
    }

    // The same as Go, behind a movement of your own. Call it on both computers, from what both know.
    public static void Take(string scene, Cover cover)
    {
        Passage.Behind(cover);
        Go(scene);
    }
```
OLD
```
Passage.Watch(Manager);
```
NEW
```
Passage.Watch();
```
OLD
```
!= Menu || Passage.IsShut)
```
NEW
```
!= Menu || Passage.IsUnderWay)
```
OLD
```
        if (!Manager.NetworkConfig.Prefabs.Contains(World))
```
NEW
```
        // That one lets the guest load only when the host is there. Passage does it on both at once.
        Manager.NetworkConfig.EnableSceneManagement = false;
        if (!Manager.NetworkConfig.Prefabs.Contains(World))
```

Assets/Scripts/Chapters.cs
OLD
```
    static void Enter(Scene scene, LoadSceneMode _)
    {
```
NEW
```
    static void Enter(Scene scene, LoadSceneMode _)
    {
        if (Passage.IsPassingBy) return;
```

Assets/Scripts/Mixer.cs
OLD
```
        foreach (AudioSource layer in layers) layer.PlayScheduled(start);
```
NEW
```
        Ringing.Give(this, layers, 0.3f);
        foreach (AudioSource layer in layers) layer.PlayScheduled(start);
```
OLD
```
    // Where the air of the room is, in seconds.
```
NEW
```
    // For Ringing: what is not at a place, and how far the music has gone.
    public AudioSource[] Everywhere => layers.Concat(new[] { piece, sting, air, oldAir, breath }).ToArray();
    public float Fear { get => danger; set => danger = value; }

    // Where the air of the room is, in seconds.
```
OLD
```
(Time.time < stingUntil ? 0.15f : 1f) * MusicLoud;
```
NEW
```
(Time.time < stingUntil ? 0.15f : 1f) * MusicLoud * Ringing.Share;
```

Assets/Scripts/Partner.cs
OLD
```
    public void Change()
```
NEW
```
    // At once, without gliding. Before the first Update of a scene.
    public void Be(int body)
    {
        (Bodies[Me].HasControl, Me) = (false, body);
        View.transform.SetParent(Bodies[Me].Eye, false);
        View.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        Forget();
    }

    public void Change()
```

Assets/Scripts/Teller.cs
OLD
```
    public const float BlinkShut = 0.12f, BlinkBlack = 1.1f, BlinkOpens = 0.5f;
    protected const float SurelyBlack = 0.6f;
```
NEW
```
    public const float BlinkShut = 0.12f, BlinkBlack = 0.45f, BlinkOpens = 0.35f;
    protected const float SurelyBlack = 0.25f;
    // Shut and open together. The parts after dinner still count on the long one.
    public virtual float BlinkLasts => 1.6f;
```

Assets/Scripts/Scares/ScareShow.cs
OLD
```
    public const float Black = 0.6f;
```
NEW
```
    public const float Black = 0.25f;
```

Assets/Scripts/Stage.cs
OLD
```
        for (float t = 0f; t < All; t += Time.deltaTime)
```
NEW
```
        for (float t = 0f; t < all; t += Time.deltaTime)
```
OLD
```
(All - t) / Teller.BlinkOpens
```
NEW
```
(all - t) / Teller.BlinkOpens
```
OLD
```
        const float All = Teller.BlinkBlack + Teller.BlinkOpens;
```
NEW
```
        float all = Story.BlinkLasts;
```
OLD
```
    StoryState shown = new StoryState
```
NEW
```
    // Everybody came in with a place of their own: the first beginning does not move them.
    [NonSerialized] public bool Stays;

    StoryState shown = new StoryState
```
OLD
```
        if (now.Jumps != shown.Jumps) Put(Story.StartsAt);
```
NEW
```
        if (now.Jumps != shown.Jumps && !Stays) Put(Story.StartsAt);
        if (now.Jumps != shown.Jumps) Stays = false;
```

Assets/Scripts/Story.cs
OLD
```
    public override float Dread => State.IsDoorFlung ? 1f : Dreads[(int)State.Chapter];
```
NEW
```
    public override float BlinkLasts => BlinkBlack + BlinkOpens;
    public override float Dread => State.IsDoorFlung ? 1f : Dreads[(int)State.Chapter];
```
OLD
```
        yield return new WaitForSeconds(Last);
```
NEW
```
        // They go on where they stand, so both have to be inside.
        List<Player> outside = Players.FindAll(p => !IsIn(Bedroom, p.transform.position));
        if (outside.Count > 0)
        {
            Bring(outside, Bound.position, Bound.eulerAngles.y);
            yield return new WaitForSeconds(BlinkBlack + BlinkOpens);
            State.Fetched = 0;
        }
        yield return new WaitForSeconds(Last);
```
OLD
```
        yield return Gather(Bedroom, Bound);
```
NEW
```
        yield return Gather(Bedroom, Bound);
        Session.Prepare("Castle");
```

Assets/Scripts/Evening.cs
OLD
```
    public override float Dread => Castle.State.IsOver ? 0.85f : Mathf.Lerp(0.2f, 0.7f, (Castle.State.Struck - Ring.Evening) / 6f);
```
NEW
```
    public override float BlinkLasts => BlinkBlack + BlinkOpens;
    public override float Dread => Castle.State.IsOver ? 0.85f : Mathf.Lerp(0.2f, 0.7f, (Castle.State.Struck - Ring.Evening) / 6f);
```
OLD
```
            if (told == Ring.Midnight) break;
```
NEW
```
            // The strokes and the silence last long enough.
            if (told == Ring.Midnight) Session.Prepare("Dinner");
            if (told == Ring.Midnight) break;
```
OLD
```
        State.Blinks++;
        yield return new WaitForSeconds(SurelyBlack);
        Session.Go("Dinner");
```
NEW
```
        Session.Go("Dinner");
```

Assets/Scripts/Arrive.cs
OLD
```
// The first moments in the hall: the doors slam in the dark, then the eyes get used to it.
```
NEW
```
// The first moments in the hall: the doors slam behind them.
```
OLD
```
    const float Darkness = 0.3f, Fade = 0.9f;
    static readonly Vector3 Place = new Vector3(0f, 0f, 1.1f);
```
NEW
```
    static readonly Vector3 Place = new Vector3(0f, 0f, 1.1f);
```
OLD
```
        Black.enabled = true;
        Black.color = Color.black;
        Cursor.lockState = CursorLockMode.Locked;
```
NEW
```
        Cursor.lockState = CursorLockMode.Locked;
```
OLD
```
        // The first frame after loading is slow and would eat a part of the darkness.
        yield return null;
        Door.Play();
        yield return new WaitForSeconds(Darkness);
        for (float t = 0f; t < 1f; t += Time.deltaTime / Fade)
        {
            Black.color = new Color(0f, 0f, 0f, 1f - Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        Black.enabled = false;
```
NEW
```
        Door.Play();
```

Assets/Scripts/WakeUp.cs
OLD
```
// The bedroom comes out of the dark, on every computer. The one that decides starts the evening.
```
NEW
```
// The evening begins where everybody stands, on every computer. The one that decides starts it.
```
OLD
```
    const float Darkness = 0.3f, Fade = 0.9f;

    public Player Player;
```
NEW
```
    public Player Player;
```
OLD
```
        Black.enabled = true;
        Black.color = Color.black;
        Cursor.lockState = CursorLockMode.Locked;
```
NEW
```
        Cursor.lockState = CursorLockMode.Locked;
```
OLD
```
        Player.HasControl = false;
```
NEW
```
        Player.HasControl = false;
        Threshold.Enter();
```
OLD
```
        yield return new WaitForSeconds(Darkness);
        Player.HasControl = true;
        if (Session.Decides) Story.Begin();
        for (float t = 0f; t < 1f; t += Time.deltaTime / Fade)
        {
            Black.color = new Color(0f, 0f, 0f, 1f - Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        Black.enabled = false;
```
NEW
```
        NetStage.Now.Me.HasControl = true;
        if (Session.Decides) Story.Begin();
```

Assets/Scripts/Dinner.cs
OLD
```
    public override float Dread => Dreads[State.Step];
```
NEW
```
    public override float BlinkLasts => BlinkBlack + BlinkOpens;
    public override float Dread => Dreads[State.Step];
```

Assets/Scripts/DinnerScreen.cs
OLD
```
Darkness = 0.3f, Fade = 0.9f, Dragging
```
NEW
```
Dragging
```
OLD
```
        (Black.enabled, Black.color) = (true, Color.black);
        (Cursor.lockState, Cursor.visible) = (CursorLockMode.Locked, false);
```
NEW
```
        (Cursor.lockState, Cursor.visible) = (CursorLockMode.Locked, false);
```
OLD
```
        yield return Passage.Through;
        yield return new WaitForSeconds(Darkness);
```
NEW
```
        FindAnyObjectByType<Stage>().Stays = Threshold.Enter();
        yield return Passage.Through;
```
OLD
```
        for (float t = 0f; t < 1f; t += Time.deltaTime / Fade)
        {
            Black.color = new Color(0f, 0f, 0f, 1f - Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        Black.enabled = false;
        Keys.text = "";
```
NEW
```
        Keys.text = "";
```
OLD
```
Mathf.Clamp01(t - 2f));
```
NEW
```
Mathf.Clamp01(t - 0.8f));
```
OLD
```
        Session.Home();
```
NEW
```
        // The words stay until the gate is there.
        Passage.Behind(new PictureCover(true));
        Session.Home();
```

Assets/Scripts/Intro.cs
OLD
```
using UnityEngine.SceneManagement;
using UnityEngine.UI;
```
NEW
```
using UnityEngine.UI;
```
OLD
```
    const float HoldTime = 1f, FadeTime = 0.6f, HintTime = 5f;
```
NEW
```
    // The film ends with doors that fall shut; the hall has that sound itself.
    const float HoldTime = 1f, FadeTime = 0.25f, HintTime = 5f, LastPicture = Plan.DoorsShut - 0.35f;
```
OLD
```
        // Slowly, so that loading does not make the film stutter.
        if (!Session.IsTogether) Application.backgroundLoadingPriority = ThreadPriority.Low;
        // With two, the network loads the hall on both computers at once, after the film.
        AsyncOperation hall = Session.IsTogether ? null : SceneManager.LoadSceneAsync("Hall");
        if (hall != null) hall.allowSceneActivation = false;
        while (!isOver) yield return null;

        Application.backgroundLoadingPriority = ThreadPriority.Normal;
```
NEW
```
        Session.Prepare("Hall");
        while (!isOver && Film.time < LastPicture) yield return null;
        isOver = true;
```
OLD
```
        Color last = Screen.color;
        for (float t = 0f; t < 1f; t += Time.deltaTime / FadeTime)
```
NEW
```
        for (float t = 0f; t < 1f; t += Time.deltaTime / FadeTime)
```
OLD
```
            Screen.color = Color.Lerp(last, Color.black, t);
            Film.SetDirectAudioVolume(0, (1f - t) * Settings.Loudness);
```
NEW
```
            Film.SetDirectAudioVolume(0, (1f - t) * Settings.Loudness);
```
OLD
```
        Screen.color = Color.black;
        Film.Stop();
        if (hall != null) hall.allowSceneActivation = true;
        else if (Session.Decides)
```
NEW
```
        // The last picture stays until the hall is there.
        Film.Pause();
        if (Session.Decides)
```

Assets/Scripts/Menu.cs
OLD
```
        StartCoroutine(Fade(0f, 2.2f));
```
NEW
```
        // Whoever comes out of the castle has the lids of Passage already.
        if (Passage.IsShut) black = 0f;
        StartCoroutine(Fade(0f, 2.2f));
```
OLD
```
        isBusy = true;
        Cursor.visible = false;
```
NEW
```
        isBusy = true;
        // While the gate opens.
        Session.Prepare(scene);
        Cursor.visible = false;
```
OLD
```
        StartCoroutine(Fade(1f, 1.3f, time - 1.3f));
```
NEW
```
        StartCoroutine(Quieten(time));
```
OLD
```
        // The last frame of black is really black.
        black = 1f;
        Black.color = Color.black;
        yield return null;
        // The host went away while the gate opened.
```
NEW
```
        // The host went away while the gate opened.
```
OLD
```
    IEnumerator Quit()
```
NEW
```
    IEnumerator Quieten(float time)
    {
        for (float from = Air.volume, t = 0f; t < 1f; t += Time.deltaTime / time)
        {
            Air.volume = from * (1f - t * t);
            yield return null;
        }
        Air.volume = 0f;
    }

    IEnumerator Quit()
```

Assets/Scripts/ExeTour.cs
OLD
```
        float asked = Time.realtimeSinceStartup;
```
NEW
```
        float asked = Time.realtimeSinceStartup;
        StartCoroutine(ShootChange(scene));
```
OLD
```
    static void Fail(string why)
```
NEW
```
    // What is before the eyes between two scenes.
    IEnumerator ShootChange(string scene)
    {
        while (!Passage.IsShut && SceneManager.GetActiveScene().name != scene) yield return null;
        if (!Passage.IsShut) yield break;
        yield return null;
        yield return null;
        Shoot("change_" + scene);
    }

    static void Fail(string why)
```
OLD
```
there after {dark:0.0} s"
```
NEW
```
there after {dark:0.0} s, longest frame of the change {Passage.Last.longest * 1000f:0} ms, picture held {Passage.Last.covered:0.00} s"
```
