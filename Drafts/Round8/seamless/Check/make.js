// Writes FIXES.md from the pairs below, checked against the present Assets.
const fs=require('fs');const root=__dirname+'/../../../../';let out='# seamless: Menu, film, Hall, Castle, Dinner\n',bad=0;
const f=(path,...pairs)=>{path='Assets/Scripts/'+path;const src=fs.readFileSync(root+path,'utf8').replace(/\r/g,'');out+='\n'+path+'\n';
for(let [o,n] of pairs){const c=src.split(o).length-1;if(c!==1){console.log('MISS',c,path,o.slice(0,60));bad++;continue}
 if(n===''){const at=src.indexOf(o)+o.length,next=src.slice(at,src.indexOf('\n',at)+1);o+=next;n=next}
 const e=s=>s.replace(/\n$/,'');out+='OLD\n```\n'+e(o)+'\n```\nNEW\n```\n'+e(n)+'\n```\n'}};
f('Net/NetWorld.cs',
[`    NetworkList<Fact> facts;\n`,`    NetworkList<Fact> facts;\n    readonly NetworkVariable<Trip> trip = new NetworkVariable<Trip>();\n`],
[`public struct StoryCopy : INetworkSerializeByMemcpy\n`,`// Names of scenes: which one everybody loads while they play, which one everybody goes to, and in which one the eyes may open. See Passage.
public struct Trip : INetworkSerializeByMemcpy
{
    public FixedString32Bytes Coming, Going, Opened;
}

public struct StoryCopy : INetworkSerializeByMemcpy\n`],
[`    public int Scene => scene.Value;\n`,`    public int Scene => scene.Value;
    // Kept as words, because Passage asks every frame.
    public string Coming { get; private set; } = "";
    public string Going { get; private set; } = "";
    public string Opened { get; private set; } = "";\n`],
[`        Now = this;\n        if (IsServer)\n`,`        Now = this;
        DontDestroyOnLoad(gameObject);
        trip.OnValueChanged += Travel;
        Travel(default, trip.Value);
        if (IsServer)\n`],
[`        Now = null;\n        if (IsServer)\n`,`        Now = null;\n        trip.OnValueChanged -= Travel;\n        if (IsServer)\n`],
[`    // The host says how something is, not what happened to it.`,`    void Travel(Trip _, Trip now) => (Coming, Going, Opened) = (now.Coming.ToString(), now.Going.ToString(), now.Opened.ToString());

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

    // The host says how something is, not what happened to it.`]);
f('Net/NetPlayer.cs',
[`using Unity.Netcode;\n`,`using Unity.Collections;\nusing Unity.Netcode;\n`],
[`    readonly NetworkVariable<Moved> stoodAt =`,`    // The scene this computer has loaded and not entered, and the one it entered last. See Passage.
    readonly NetworkVariable<FixedString32Bytes> has = new NetworkVariable<FixedString32Bytes>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    readonly NetworkVariable<FixedString32Bytes> stands = new NetworkVariable<FixedString32Bytes>(default, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Owner);
    readonly NetworkVariable<Moved> stoodAt =`],
[`    public Speaker Who => who.Value;\n`,`    public Speaker Who => who.Value;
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

`],
[`        Everybody.Add(this);\n`,`        Everybody.Add(this);\n        DontDestroyOnLoad(gameObject);\n`]);
f('Net/Session.cs',
[`        if (!IsTogether) Passage.Go(scene);
        else if (Decides)
        {
            SceneEventProgressStatus status = Now.Manager.SceneManager.LoadScene(scene, LoadSceneMode.Single);
            if (status != SceneEventProgressStatus.Started) throw new InvalidOperationException($"Cannot go to {scene}: {status}");
        }
    }
`,`        if (Decides) Passage.Go(scene);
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
`],
[`Passage.Watch(Manager);`,`Passage.Watch();`],
[`!= Menu || Passage.IsShut)`,`!= Menu || Passage.IsUnderWay)`],
[`        if (!Manager.NetworkConfig.Prefabs.Contains(World))`,`        // That one lets the guest load only when the host is there. Passage does it on both at once.
        Manager.NetworkConfig.EnableSceneManagement = false;
        if (!Manager.NetworkConfig.Prefabs.Contains(World))`]);
f('Chapters.cs',[`    static void Enter(Scene scene, LoadSceneMode _)\n    {\n`,`    static void Enter(Scene scene, LoadSceneMode _)\n    {\n        if (Passage.IsPassingBy) return;\n`]);
f('Mixer.cs',
[`        foreach (AudioSource layer in layers) layer.PlayScheduled(start);\n`,`        Ringing.Give(this, layers, 0.3f);\n        foreach (AudioSource layer in layers) layer.PlayScheduled(start);\n`],
[`    // Where the air of the room is, in seconds.`,`    // For Ringing: what is not at a place, and how far the music has gone.
    public AudioSource[] Everywhere => layers.Concat(new[] { piece, sting, air, oldAir, breath }).ToArray();
    public float Fear { get => danger; set => danger = value; }

    // Where the air of the room is, in seconds.`],
[`(Time.time < stingUntil ? 0.15f : 1f) * MusicLoud;`,`(Time.time < stingUntil ? 0.15f : 1f) * MusicLoud * Ringing.Share;`]);
f('Partner.cs',[`    public void Change()\n`,`    // At once, without gliding. Before the first Update of a scene.
    public void Be(int body)
    {
        (Bodies[Me].HasControl, Me) = (false, body);
        View.transform.SetParent(Bodies[Me].Eye, false);
        View.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        Forget();
    }

    public void Change()\n`]);
f('Teller.cs',[`    public const float BlinkShut = 0.12f, BlinkBlack = 1.1f, BlinkOpens = 0.5f;
    protected const float SurelyBlack = 0.6f;`,`    public const float BlinkShut = 0.12f, BlinkBlack = 0.45f, BlinkOpens = 0.35f;
    protected const float SurelyBlack = 0.25f;
    // Shut and open together. The parts after dinner still count on the long one.
    public virtual float BlinkLasts => 1.6f;`]);
f('Scares/ScareShow.cs',[`    public const float Black = 0.6f;`,`    public const float Black = 0.25f;`]);
f('Stage.cs',
[`        for (float t = 0f; t < All; t += Time.deltaTime)\n`,`        for (float t = 0f; t < all; t += Time.deltaTime)\n`],
[`(All - t) / Teller.BlinkOpens`,`(all - t) / Teller.BlinkOpens`],
[`        const float All = Teller.BlinkBlack + Teller.BlinkOpens;\n`,`        float all = Story.BlinkLasts;\n`],
[`    StoryState shown = new StoryState`,`    // Everybody came in with a place of their own: the first beginning does not move them.
    [NonSerialized] public bool Stays;

    StoryState shown = new StoryState`],
[`        if (now.Jumps != shown.Jumps) Put(Story.StartsAt);\n`,`        if (now.Jumps != shown.Jumps && !Stays) Put(Story.StartsAt);\n        if (now.Jumps != shown.Jumps) Stays = false;\n`]);
f('Story.cs',
[`    public override float Dread => State.IsDoorFlung ? 1f : Dreads[(int)State.Chapter];\n`,`    public override float BlinkLasts => BlinkBlack + BlinkOpens;\n    public override float Dread => State.IsDoorFlung ? 1f : Dreads[(int)State.Chapter];\n`],
[`        yield return new WaitForSeconds(Last);\n`,`        // They go on where they stand, so both have to be inside.
        List<Player> outside = Players.FindAll(p => !IsIn(Bedroom, p.transform.position));
        if (outside.Count > 0)
        {
            Bring(outside, Bound.position, Bound.eulerAngles.y);
            yield return new WaitForSeconds(BlinkBlack + BlinkOpens);
            State.Fetched = 0;
        }
        yield return new WaitForSeconds(Last);\n`],
[`        yield return Gather(Bedroom, Bound);\n`,`        yield return Gather(Bedroom, Bound);\n        Session.Prepare("Castle");\n`]);
f('Evening.cs',
[`    public override float Dread => Castle.State.IsOver ? 0.85f : Mathf.Lerp(0.2f, 0.7f, (Castle.State.Struck - Ring.Evening) / 6f);\n`,`    public override float BlinkLasts => BlinkBlack + BlinkOpens;\n    public override float Dread => Castle.State.IsOver ? 0.85f : Mathf.Lerp(0.2f, 0.7f, (Castle.State.Struck - Ring.Evening) / 6f);\n`],
[`            if (told == Ring.Midnight) break;\n`,`            // The strokes and the silence last long enough.\n            if (told == Ring.Midnight) Session.Prepare("Dinner");\n            if (told == Ring.Midnight) break;\n`],
[`        State.Blinks++;\n        yield return new WaitForSeconds(SurelyBlack);\n        Session.Go("Dinner");\n`,`        Session.Go("Dinner");\n`]);
f('Arrive.cs',
[`// The first moments in the hall: the doors slam in the dark, then the eyes get used to it.`,`// The first moments in the hall: the doors slam behind them.`],
[`    const float Darkness = 0.3f, Fade = 0.9f;\n`,''],
[`        Black.enabled = true;\n        Black.color = Color.black;\n`,''],
[`        // The first frame after loading is slow and would eat a part of the darkness.
        yield return null;
        Door.Play();
        yield return new WaitForSeconds(Darkness);
        for (float t = 0f; t < 1f; t += Time.deltaTime / Fade)
        {
            Black.color = new Color(0f, 0f, 0f, 1f - Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        Black.enabled = false;
`,`        Door.Play();\n`]);
f('WakeUp.cs',
[`// The bedroom comes out of the dark, on every computer. The one that decides starts the evening.`,`// The evening begins where everybody stands, on every computer. The one that decides starts it.`],
[`    const float Darkness = 0.3f, Fade = 0.9f;\n\n`,''],
[`        Black.enabled = true;\n        Black.color = Color.black;\n`,''],
[`        Player.HasControl = false;\n`,`        Player.HasControl = false;\n        Threshold.Enter();\n`],
[`        yield return new WaitForSeconds(Darkness);
        Player.HasControl = true;
        if (Session.Decides) Story.Begin();
        for (float t = 0f; t < 1f; t += Time.deltaTime / Fade)
        {
            Black.color = new Color(0f, 0f, 0f, 1f - Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        Black.enabled = false;
`,`        NetStage.Now.Me.HasControl = true;\n        if (Session.Decides) Story.Begin();\n`]);
f('Dinner.cs',
[`    public override float Dread => Dreads[State.Step];\n`,`    public override float BlinkLasts => BlinkBlack + BlinkOpens;\n    public override float Dread => Dreads[State.Step];\n`]);
f('DinnerScreen.cs',
[`Darkness = 0.3f, Fade = 0.9f, Dragging`,`Dragging`],
[`        (Black.enabled, Black.color) = (true, Color.black);\n`,''],
[`        yield return Passage.Through;\n        yield return new WaitForSeconds(Darkness);\n`,`        FindAnyObjectByType<Stage>().Stays = Threshold.Enter();\n        yield return Passage.Through;\n`],
[`        for (float t = 0f; t < 1f; t += Time.deltaTime / Fade)
        {
            Black.color = new Color(0f, 0f, 0f, 1f - Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        Black.enabled = false;
`,''],
[`Mathf.Clamp01(t - 2f));`,`Mathf.Clamp01(t - 0.8f));`],
[`        Session.Home();\n`,`        // The words stay until the gate is there.
        Passage.Behind(new PictureCover(true));
        Session.Home();\n`]);
f('Intro.cs',
[`using UnityEngine.SceneManagement;\n`,''],
[`    const float HoldTime = 1f, FadeTime = 0.6f, HintTime = 5f;`,`    // The film ends with doors that fall shut; the hall has that sound itself.
    const float HoldTime = 1f, FadeTime = 0.25f, HintTime = 5f, LastPicture = Plan.DoorsShut - 0.35f;`],
[`        // Slowly, so that loading does not make the film stutter.
        if (!Session.IsTogether) Application.backgroundLoadingPriority = ThreadPriority.Low;
        // With two, the network loads the hall on both computers at once, after the film.
        AsyncOperation hall = Session.IsTogether ? null : SceneManager.LoadSceneAsync("Hall");
        if (hall != null) hall.allowSceneActivation = false;
        while (!isOver) yield return null;

        Application.backgroundLoadingPriority = ThreadPriority.Normal;
`,`        Session.Prepare("Hall");
        while (!isOver && Film.time < LastPicture) yield return null;
        isOver = true;
`],
[`        Color last = Screen.color;\n`,''],
[`            Screen.color = Color.Lerp(last, Color.black, t);\n`,''],
[`        Screen.color = Color.black;
        Film.Stop();
        if (hall != null) hall.allowSceneActivation = true;
        else if (Session.Decides)`,`        // The last picture stays until the hall is there.
        Film.Pause();
        if (Session.Decides)`]);
f('Menu.cs',
[`        StartCoroutine(Fade(0f, 2.2f));\n`,`        // Whoever comes out of the castle has the lids of Passage already.
        if (Passage.IsShut) black = 0f;
        StartCoroutine(Fade(0f, 2.2f));\n`],
[`        isBusy = true;\n        Cursor.visible = false;\n`,`        isBusy = true;\n        // While the gate opens.\n        Session.Prepare(scene);\n        Cursor.visible = false;\n`],
[`        StartCoroutine(Fade(1f, 1.3f, time - 1.3f));\n`,`        StartCoroutine(Quieten(time));\n`],
[`        // The last frame of black is really black.\n        black = 1f;\n        Black.color = Color.black;\n        yield return null;\n`,''],
[`    IEnumerator Quit()\n`,`    IEnumerator Quieten(float time)
    {
        for (float from = Air.volume, t = 0f; t < 1f; t += Time.deltaTime / time)
        {
            Air.volume = from * (1f - t * t);
            yield return null;
        }
        Air.volume = 0f;
    }

    IEnumerator Quit()\n`]);
f('ExeTour.cs',
[`        float asked = Time.realtimeSinceStartup;\n`,`        float asked = Time.realtimeSinceStartup;\n        StartCoroutine(ShootChange(scene));\n`],
[`    static void Fail(string why)\n`,`    // What is before the eyes between two scenes.
    IEnumerator ShootChange(string scene)
    {
        while (!Passage.IsShut && SceneManager.GetActiveScene().name != scene) yield return null;
        if (!Passage.IsShut) yield break;
        yield return null;
        yield return null;
        Shoot("change_" + scene);
    }

    static void Fail(string why)\n`],
[`there after {dark:0.0} s"`,`there after {dark:0.0} s, longest frame of the change {Passage.Last.longest * 1000f:0} ms, picture held {Passage.Last.covered:0.00} s"`]);
if(!bad)fs.writeFileSync(__dirname+'/../FIXES.md',out);console.log(bad,'bad');
