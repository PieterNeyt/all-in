# Fixes for the ending

All seven files together, with the new files in Assets/. Check: `node AgentScripts/fixes.js "Drafts/Round7/ending/FIXES.md"`

## The drive: mist, the engine dies, he stands in the road, black, a door shuts, the sun comes, and then he eats on the back seat and the mirror finds him.
Assets/Scripts/Ending/HomeShow.cs
OLD
```
using System;
using UnityEngine;
```
NEW
```
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
```

Assets/Scripts/Ending/HomeShow.cs
OLD
```
// What the way home looks like: the mirror, the morning that comes slowly, and what can be heard from the back seat.
```
NEW
```
// What the way home looks like: the mirror, the mist in which the engine dies, who stands in the road, the morning after it, and who eats on the back seat.
// Everything follows from the distance, so both computers show the same.
```

Assets/Scripts/Ending/HomeShow.cs
OLD
```
    const float MostAside = 45f, HostHigh = 4.2f;
```
NEW
```
    const float MostAside = 45f, HostHigh = 4.2f, FaceZoom = 27f, BlackIn = 0.07f;
    // In metres along the road. It is black until Lit and again from Hit: in between he stands in the light, and after it nobody does.
    public const float MistFrom = 380f, Coughs = 438f, Dark = 462f, Lit = 479f, Hit = 496.5f, Over = 510f, Catches = 517f, StandsAt = 500f, TurnsAt = HomeGame.RustleAt + 78f;
    const float Silence = 1.55f, Thicker = 0.014f, BeforeLight = 0.3f, LightBy = 675f, ChewsFrom = HomeGame.RustleAt + 44f;
```

Assets/Scripts/Ending/HomeShow.cs
OLD
```
    public Weather Night, Morning;
```
NEW
```
    public Weather Night, Morning;
    public HostActor Actor;
    // In the middle of the road, with his face to the van.
    public Transform InTheRoad;
    // Between the front seats, for when the mirror shows who sits behind them.
    public Transform InsideEye;
    public Light[] Lamps;
    public Image Black;
```

Assets/Scripts/Ending/HomeShow.cs
OLD
```
    Quaternion papersRest;
```
NEW
```
    Quaternion papersRest, mirrorRest;
    readonly List<(AudioSource source, AudioClip clip, Transform on)> riding = new List<(AudioSource, AudioClip, Transform)>();
    float[] power;
    float before, black, runs = 1f;
```

Assets/Scripts/Ending/HomeShow.cs
OLD
```

    void Start()
    {
        picture = new RenderTexture(Wide, High, 24) { name = "Mirror" };
```
NEW
```

    // The mist comes down and the music knows it. Not once he is gone.
    public static float DreadAt(float distance) => distance > MistFrom && distance < Hit ? 0.55f * Mathf.InverseLerp(MistFrom, Dark, distance) : 0f;

    void Start()
    {
        before = Game.Distance;
        power = Array.ConvertAll(Lamps, l => l.intensity);
        mirrorRest = Mirror.transform.parent.localRotation;
        picture = new RenderTexture(Wide, High, 24) { name = "Mirror" };
```

Assets/Scripts/Ending/HomeShow.cs
OLD
```
        HomeSpot now = HomeGame.SpotAt(Game.Distance);
```
NEW
```
        float at = Game.Distance;
        HomeSpot now = HomeGame.SpotAt(at);
```

Assets/Scripts/Ending/HomeShow.cs
OLD
```
        bool isBack = now == HomeSpot.BackSeat;
```
NEW
```
        bool isBack = now == HomeSpot.BackSeat, isInRoad = at >= Dark && at < Over;
        Actor.Elsewhere = isInRoad ? new HostActor.Standing { At = InTheRoad.position, Turn = InTheRoad.eulerAngles.y } : (HostActor.Standing?)null;
        Meet(at);
```

Assets/Scripts/Ending/HomeShow.cs
OLD
```
        (Hands.IsUnseen, Hands.Wave, Hands.Seat) = (now == HomeSpot.Gone, isBack ? 0 : 1, isBack ? BackSeat : null);
        float t = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(HomeGame.GateFrom, HomeGame.End, Game.Distance));
```
NEW
```
        before = at;
        (Hands.IsUnseen, Hands.Wave, Hands.Seat, Hands.IsEating) = (now == HomeSpot.Gone && !isInRoad, isBack ? 0 : 1, isBack ? BackSeat : null, isBack);
        // Until they met him it stays night. After it the sun comes, as if nothing happened.
        float t = at < Over ? BeforeLight * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(HomeGame.GateFrom, Over, at)) : Mathf.Lerp(BeforeLight, 1f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Over, LightBy, at)));
        float thick = at < Over ? Mathf.InverseLerp(MistFrom, Dark, at) : 1f - Mathf.InverseLerp(Over, Over + 40f, at);
```

Assets/Scripts/Ending/HomeShow.cs
OLD
```
        (Air.Mist, Air.Glow, Air.Density) = (Color.Lerp(Night.Mist, Morning.Mist, t), Color.Lerp(Night.Glow, Morning.Glow, t), Mathf.Lerp(Night.Density, Morning.Density, t));
```
NEW
```
        (Air.Mist, Air.Glow, Air.Density) = (Color.Lerp(Night.Mist, Morning.Mist, t), Color.Lerp(Night.Glow, Morning.Glow, t), Mathf.Lerp(Night.Density, Morning.Density, t) + Thicker * thick);
```

Assets/Scripts/Ending/HomeShow.cs
OLD
```
    // The engine, and only when nobody waves any more a tune that is right for once. Then paper.
```
NEW
```
    // Just now, by driving. Not by a jump.
    bool Passed(float place) => before < place && Game.Distance >= place && Game.Distance - before < 20f;

    // The van gives up in the mist. When its lights come back he stands there, and then he does not.
    void Meet(float at)
    {
        if (Passed(Coughs)) Ride("Van coughs", Mirror.transform);
        if (Passed(Dark)) Mixer.Here.Frighten("Scare jumps", Silence);
        if (Passed(Hit + 3f)) Ride("Van door", Papers);
        if (Passed(Over - 9f)) Ride("Van starts", Mirror.transform);
        bool isBlack = at >= Dark && at < Lit || at >= Hit && at < Over;
        float was = black;
        black = Mathf.MoveTowards(black, isBlack ? 1f : 0f, Time.deltaTime / BlackIn);
        // Before and after this the picture belongs to HomeScreen.
        if (black > 0f || was > 0f) (Black.enabled, Black.color) = (black > 0f, new Color(0f, 0f, 0f, black));
        // Three slow dips, never a flicker.
        float dips = at >= Coughs && at < Dark ? 1f - 0.75f * Mathf.Pow(Mathf.Sin(Mathf.InverseLerp(Coughs, Dark, at) * Mathf.PI * 3f), 2f) : 1f;
        for (int i = 0; i < Lamps.Length; i++) Lamps[i].intensity = power[i] * dips;
        bool isRunning = at < Dark || at >= Catches;
        runs = Mathf.MoveTowards(runs, isRunning ? dips : 0f, Time.deltaTime * (isRunning ? 1.2f : 3f));
        if (at >= Over && at < Over + 30f) Mixer.Here.Hold(0.5f);
        riding.RemoveAll(r => !r.source.isPlaying || r.source.clip != r.clip);
        foreach (var (source, _, on) in riding) source.transform.position = on.position;
    }

    // A sound of the mixer stays where it began, and the van would leave it behind.
    void Ride(string sound, Transform on)
    {
        AudioSource source = Mixer.Here.Play(sound, on.position);
        riding.Add((source, source.clip, on));
    }

    // The engine, and only when nobody waves any more a tune that is right for once, until the mist. Then paper.
```

Assets/Scripts/Ending/HomeShow.cs
OLD
```
        mixer.Keep("Van engine", Game.Van.transform, isBack ? 0.45f : 0.7f, Mathf.Lerp(0.72f, 1.25f, speed / 11f));
        mixer.Keep("Van rolls", Game.Van.transform, Mathf.InverseLerp(0f, 11f, speed) * (isBack ? 0.4f : 0.75f), Mathf.Lerp(0.8f, 1.1f, speed / 11f));
        mixer.Piece(spot == HomeSpot.Gone || isBack ? "Music safe" : null);
```
NEW
```
        mixer.Keep("Van engine", Game.Van.transform, (isBack ? 0.45f : 0.7f) * runs, Mathf.Lerp(0.72f, 1.25f, speed / 11f) * Mathf.Lerp(0.6f, 1f, runs));
        mixer.Keep("Van rolls", Game.Van.transform, Mathf.InverseLerp(0f, 11f, speed) * (isBack ? 0.4f : 0.75f) * runs, Mathf.Lerp(0.8f, 1.1f, speed / 11f));
        mixer.Piece(spot == HomeSpot.Gone && (Game.Distance < MistFrom || Game.Distance >= Over) || isBack ? "Music safe" : null);
```

Assets/Scripts/Ending/HomeShow.cs
OLD
```
        mixer.Play(rustles % 3 == 2 ? "Somebody chews" : "Paper rustles", Papers.position);
```
NEW
```
        Ride(Game.Distance > ChewsFrom ? "Somebody chews" : "Paper rustles", Papers);
```

Assets/Scripts/Ending/HomeShow.cs
OLD
```
        bool isDrawn = spot < HomeSpot.BackSeat && Time.frameCount % MirrorEvery == 0;
```
NEW
```
        float turning = Mathf.InverseLerp(TurnsAt, TurnsAt + 6f, Game.Distance);
        Mirror.transform.parent.localRotation = mirrorRest * Quaternion.Euler(Mathf.Sin(turning * Mathf.PI) * 9f, 0f, Mathf.Sin(turning * Mathf.PI * 2f) * 4f);
        bool isDrawn = Time.frameCount % MirrorEvery == 0;
```

Assets/Scripts/Ending/HomeShow.cs
OLD
```
        Transform van = Game.Van.transform;
```
NEW
```
        Transform van = Game.Van.transform;
        if (Game.Distance >= TurnsAt)
        {
            MirrorEye.transform.SetPositionAndRotation(InsideEye.position, Quaternion.LookRotation(Hands.Gait.Walker.Head.position + van.up * 0.03f - InsideEye.position, van.up));
            MirrorEye.fieldOfView = FaceZoom;
            return;
        }
        // Whoever sits right behind them is not in it yet.
        bool isEmpty = spot >= HomeSpot.Gone;
```

Assets/Scripts/Ending/HomeShow.cs
OLD
```
        float aside = spot == HomeSpot.Gone ? 0f : Mathf.Clamp(Vector3.SignedAngle(-van.forward, new Vector3(to.x, 0f, to.z), Vector3.up), -MostAside, MostAside);
        float up = spot == HomeSpot.Gone ? 0f : Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
```
NEW
```
        float aside = isEmpty ? 0f : Mathf.Clamp(Vector3.SignedAngle(-van.forward, new Vector3(to.x, 0f, to.z), Vector3.up), -MostAside, MostAside);
        float up = isEmpty ? 0f : Mathf.Atan2(to.y, new Vector2(to.x, to.z).magnitude) * Mathf.Rad2Deg;
```

Assets/Scripts/Ending/HomeShow.cs
OLD
```
        float zoom = spot == HomeSpot.Gone ? 26f : Mathf.Clamp(2f * Mathf.Atan(HostHigh / to.magnitude) * Mathf.Rad2Deg, 7f, 32f);
```
NEW
```
        float zoom = isEmpty ? 26f : Mathf.Clamp(2f * Mathf.Atan(HostHigh / to.magnitude) * Mathf.Rad2Deg, 7f, 32f);
```


## The music knows the mist; a button to begin just before it.
Assets/Scripts/Ending/Home.cs
OLD
```
    public override float Dread => 0f;
```
NEW
```
    public override float Dread => HomeShow.DreadAt(Game.Distance);
```

Assets/Scripts/Ending/Home.cs
OLD
```
        foreach ((string name, float at) in new[] { ("Leaving", HomeGame.From), ("Gate", HomeGame.GateFrom), ("Roadside", HomeGame.RoadFrom - 10f), ("Nothing", HomeGame.GoneFrom), ("Back seat", HomeGame.RustleAt - 10f) })
```
NEW
```
        foreach ((string name, float at) in new[] { ("Leaving", HomeGame.From), ("Gate", HomeGame.GateFrom), ("Roadside", HomeGame.RoadFrom - 10f), ("Nothing", HomeGame.GoneFrom), ("In the road", HomeShow.Coughs - 20f), ("Back seat", HomeGame.RustleAt - 10f) })
```


## He eats, politely.
Assets/Scripts/Ending/HostHands.cs
OLD
```
    const float Shin = 0.42f, Knee = 0.44f;
```
NEW
```
    const float Shin = 0.42f, Knee = 0.44f, Bites = 1.6f;
```

Assets/Scripts/Ending/HostHands.cs
OLD
```
    public Gait Gait;
```
NEW
```
    public Gait Gait;
    // In his right hand, only while he eats.
    public Transform Meal;
```

Assets/Scripts/Ending/HostHands.cs
OLD
```
    [NonSerialized] public bool IsUnseen;
```
NEW
```
    [NonSerialized] public bool IsUnseen;
    [NonSerialized] public bool IsEating;
```

Assets/Scripts/Ending/HostHands.cs
OLD
```
        wasUnseen = IsUnseen;
```
NEW
```
        wasUnseen = IsUnseen;
        if (Meal != null && Meal.gameObject.activeSelf != IsEating) Meal.gameObject.SetActive(IsEating);
```

Assets/Scripts/Ending/HostHands.cs
OLD
```
        if (Seat != null) Sit(walker);
```
NEW
```
        if (Seat != null) Sit(walker);
        if (IsEating) Eat(walker);
```

Assets/Scripts/Ending/HostHands.cs
OLD
```

    void Sit(Walker walker)
```
NEW
```

    // A small bite now and then, and a hand below it for the crumbs. He looks at you meanwhile.
    void Eat(Walker walker)
    {
        Transform head = walker.Head, body = walker.Body;
        float bite = Mathf.Pow(Mathf.Clamp01(Mathf.Sin(Time.time * Bites)), 0.6f);
        Vector3 mouth = head.position + head.up * 0.05f + head.forward * 0.21f, low = body.position + body.up * 0.4f + body.forward * 0.31f + body.right * 0.05f;
        Vector3 meal = Vector3.Lerp(low, mouth, bite);
        Meal.SetPositionAndRotation(meal, Quaternion.LookRotation(-body.forward, body.up));
        walker.Hand(1, meal + body.right * 0.06f - body.up * 0.1f, 0.7f);
        walker.Hand(0, meal - body.right * 0.05f - body.up * 0.17f, 0.7f);
    }

    void Sit(Walker walker)
```


## The names and the bill, with his waltz and a word how to skip.
Assets/Scripts/Ending/HomeScreen.cs
OLD
```
// Out of the dark into the van, black in the middle of a question, and then the names.
```
NEW
```
// Out of the dark into the van, black in the middle of a question, and then the names and the bill.
```

Assets/Scripts/Ending/HomeScreen.cs
OLD
```
    const float Darkness = 0.8f, Fade = 2f, AfterQuestion = 0.35f, Silence = 3.5f, Speed = 46f, Rest = 2.5f;
```
NEW
```
    const float Darkness = 0.8f, Fade = 2f, AfterQuestion = 0.35f, Silence = 3.5f, Speed = 46f, Rest = 2.5f, SkipAfter = 4f;
```

Assets/Scripts/Ending/HomeScreen.cs
OLD
```
    public HomeGame Game;
```
NEW
```
    public HomeGame Game;
    public Text Skip;
```

Assets/Scripts/Ending/HomeScreen.cs
OLD
```
        Dim(1f);
        Credits.enabled = false;
```
NEW
```
        Dim(1f);
        Credits.enabled = Skip.enabled = false;
```

Assets/Scripts/Ending/HomeScreen.cs
OLD
```
    {
        Credits.enabled = true;
```
NEW
```
    {
        Credits.text = Bill.Of(Stay.Total);
        Credits.enabled = true;
```

Assets/Scripts/Ending/HomeScreen.cs
OLD
```
        float half = 360f + Credits.preferredHeight / 2f;
```
NEW
```
        float half = 360f + Credits.preferredHeight / 2f, since = 0f;
```

Assets/Scripts/Ending/HomeScreen.cs
OLD
```
        {
            Credits.rectTransform.anchoredPosition = new Vector2(0f, y);
```
NEW
```
        {
            since += Time.deltaTime;
            Skip.enabled = since > SkipAfter;
            Credits.rectTransform.anchoredPosition = new Vector2(0f, y);
```

Assets/Scripts/Ending/HomeScreen.cs
OLD
```
        }
        Credits.enabled = false;
```
NEW
```
        }
        Credits.enabled = Skip.enabled = false;
```

Assets/Scripts/Ending/HomeScreen.cs
OLD
```
        }
    }
```
NEW
```
        }
        // One more bite, somewhere close.
        AudioListener.volume = Settings.Loudness;
        Mixer.Here.Sting("Somebody chews");
        yield return new WaitForSeconds(Rest);
    }
```


## The danger rises with the wheel; after the wave he comes closer whenever nobody looks.
Assets/Scripts/Ending/Escape.cs
OLD
```
    const float BroSilence = 8f, HostSilence = 4f, WheelWaits = 25f, LooksAtHand = 2.4f;
```
NEW
```
    const float BroSilence = 8f, HostSilence = 4f, WheelWaits = 25f, LooksAtHand = 2.4f, WavesAlone = 14f, ComesEvery = 9f;
```

Assets/Scripts/Ending/Escape.cs
OLD
```
    EscapeStep told = (EscapeStep)(-1);
```
NEW
```
    EscapeStep told = (EscapeStep)(-1);
    bool isComing;
```

Assets/Scripts/Ending/Escape.cs
OLD
```
    public override float Dread => Game.State.Step == EscapeStep.Frames ? 0.35f : 0f;
```
NEW
```
    // Quiet beside the bro. In the yard it comes back with every turn of the wheel, and it stays until they drive.
    public override float Dread => Game.State.Step switch
    {
        EscapeStep.Frames => 0.35f,
        EscapeStep.Yard => Game.State.IsGateOpen ? 0.7f : Game.State.IsHostShown ? 0.3f + 0.2f * Game.State.Wheel : 0f,
        EscapeStep.Away => 0.8f,
        _ => 0f,
    };
```

Assets/Scripts/Ending/Escape.cs
OLD
```
        told = now;
```
NEW
```
        (told, isComing) = (now, false);
```

Assets/Scripts/Ending/Escape.cs
OLD
```
        while (Game.State.Waves[0] + Game.State.Waves[1] == waves) yield return null;
```
NEW
```
        for (float t = 0f; Game.State.Waves[0] + Game.State.Waves[1] == waves; t += Time.deltaTime)
        {
            if (t > WavesAlone && !isComing) StartCoroutine(Come());
            yield return null;
        }
```

Assets/Scripts/Ending/Escape.cs
OLD
```
        Game.Set(s => s.HostWave = 3);
```
NEW
```
        Game.Set(s => s.HostWave = 3);
        if (!isComing) StartCoroutine(Come());
    }

    // Down the stairs and to the van, only while nobody looks, and he never stops waving. He does nobody any harm.
    IEnumerator Come()
    {
        isComing = true;
        while (true)
        {
            Creep(true);
            yield return new WaitForSeconds(ComesEvery);
        }
```


## His napkin.
Assets/Editor/Ending/EndingScene.cs
OLD
```

    public readonly Scene Scene;
```
NEW
```

    public static readonly Vector3 NapkinAt = new Vector3(0f, 0.6f, 0.135f);
    public const float NapkinTilt = -6f;

    public readonly Scene Scene;
```

Assets/Editor/Ending/EndingScene.cs
OLD
```
            if (body.GetComponentInChildren<Voice>(true) == null) StorySetup.AddVoice(body.Gait, body.Player.Who);
```
NEW
```
            if (body.GetComponentInChildren<Voice>(true) == null) StorySetup.AddVoice(body.Gait, body.Player.Who);
        // He is dressed for breakfast.
        Transform chest = Limb(Host.transform, "Chest"), napkin = Put("Ending napkin", chest, NapkinAt);
        napkin.localRotation = Quaternion.Euler(NapkinTilt, 0f, 0f);
```


## Wires all of it.
Assets/Editor/Ending/HomeSetup.cs
OLD
```
        (show.Air, show.Sun) = (scene.Air, scene.Sun);
```
NEW
```
        (show.Air, show.Sun, show.Actor, show.Black) = (scene.Air, scene.Sun, scene.Actor, scene.Black);
        hands.Meal = Put("Ending sandwich", null);
        hands.Meal.gameObject.SetActive(false);
```

Assets/Editor/Ending/HomeSetup.cs
OLD
```
        };
        story.Starts = new[] { Point("Start", null, road[(int)(HomeGame.From / 2f)], 180f) };
```
NEW
```
        };
        int stands = (int)(HomeShow.StandsAt / 2f);
        Vector3 back = road[stands - 6] - road[stands];
        // A little aside, so that for whoever sits on the right his face comes between the mirror and the dice.
        show.InTheRoad = Point("In the road", null, road[stands] + Vector3.Cross(Vector3.up, back).normalized * 0.15f, Mathf.Atan2(back.x, back.z) * Mathf.Rad2Deg);
        story.Starts = new[] { Point("Start", null, road[(int)(HomeGame.From / 2f)], 180f) };
```

Assets/Editor/Ending/HomeSetup.cs
OLD
```
        screen.Credits.text = string.Join("\n", "<size=64>ALL IN</size>", "", "", "The IT nerd", "DESMOND", "", "The big one", "OTTO", "", "The gym bro", "BARNABY", "", "The photographer", "PIP", "", "", "Breakfast", "INCLUDED", "", "", "The host", "POSITION OPEN");
```
NEW
```
        screen.Skip = Arrival.Letters("Skip", scene.Screen, 15, H(540f, -335f), H(160f, 24f));
        (screen.Skip.text, screen.Skip.color, screen.Skip.enabled) = ("SPACE  skip", new Color(0.93f, 0.91f, 0.86f, 0.45f), false);
```

Assets/Editor/Ending/HomeSetup.cs
OLD
```
            game.Seats[i] = scene.Seat(i, van, V(side * 0.43f, Van.Seat, 0.66f), 0f, V(side * 1.55f, 0f, 0.66f), side < 0f);
        }
        foreach (float side in Sides)
        {
            Light beam = Lamp("Headlight", van, V(side * 0.6f, 0.9f, 2.5f), new Color(1f, 0.9f, 0.7f), 34f, 38f);
```
NEW
```
            game.Seats[i] = scene.Seat(i, van, V(side * 0.43f, Van.Seat, 0.66f), 0f, V(side * 1.55f, 0f, 0.66f), side < 0f);
        }
        show.Lamps = new Light[3];
        for (int i = 0; i < 2; i++)
        {
            float side = Sides[i];
            Light beam = Lamp("Headlight", van, V(side * 0.6f, 0.9f, 2.5f), new Color(1f, 0.9f, 0.7f), 34f, 38f);
```

Assets/Editor/Ending/HomeSetup.cs
OLD
```
            beam.transform.localRotation = Quaternion.Euler(5f, 0f, 0f);
```
NEW
```
            beam.transform.localRotation = Quaternion.Euler(5f, 0f, 0f);
            show.Lamps[i] = beam;
```

Assets/Editor/Ending/HomeSetup.cs
OLD
```
        Lamp("Inside light", van, V(0f, 1.95f, 1.5f), new Color(1f, 0.82f, 0.62f), 4.5f, 0.7f);
```
NEW
```
        show.Lamps[2] = Lamp("Inside light", van, V(0f, 1.95f, 1.5f), new Color(1f, 0.82f, 0.62f), 4.5f, 0.7f);
```

Assets/Editor/Ending/HomeSetup.cs
OLD
```
        show.BackSeat = Point("Hips of the last guest", van, V(-0.43f, 1.04f, -0.64f), 0f);
```
NEW
```
        show.BackSeat = Point("Hips of the last guest", van, V(-0.43f, 1.04f, -0.64f), 0f);
        show.InsideEye = Group("Eye inside", van, V(-0.1f, 1.72f, 0.42f));
```

