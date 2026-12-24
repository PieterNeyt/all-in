# repair2: after all of parts3.txt

## 1. The trial with two also plays the film of his change, that it never came to

Assets/Scripts/Night/NightTour.cs
OLD
```
        await Free("the guest unties the host", false);
```
NEW
```
        await Free("the guest unties the host", false);
        await Both("time is up, both see him change", Turns);
        await Same("after he changed");
```
OLD
```
    static async Task<string> BothCaught()
```
NEW
```
    // NightHands.Frame waits until the film is over, so not here.
    static async Task<string> Turns()
    {
        if (IsHost)
        {
            House.Now.Bring(NightHands.Inside(NightRing.Hall));
            Now.Left = 1f;
        }
        for (float t = Time.realtimeSinceStartup + 15f; !Night.Now.IsTurning; await Task.Yield())
            if (Time.realtimeSinceStartup > t) throw new NightHands.Trouble("time is up and the film does not come");
        float begun = Time.realtimeSinceStartup, worst = 0f;
        float[] moments = { 0.8f, 2f, 3.2f, 4.4f, 5.6f, 6.6f, 7.4f };
        int next = 0;
        await Task.Yield();
        while (Night.Now.IsTurning && Time.realtimeSinceStartup < begun + 15f)
        {
            worst = Mathf.Max(worst, Time.unscaledDeltaTime);
            if (next < moments.Length && Time.realtimeSinceStartup - begun > moments[next])
            {
                hands.Must(Hunter.Now.IsFilmed && Hunter.Now.Look.gameObject.activeInHierarchy, $"no film after {moments[next]:0.0} s");
                hands.Shoot($"film {moments[next++] * 10f:0}");
            }
            await Task.Yield();
        }
        float took = Time.realtimeSinceStartup - begun;
        await hands.Wait(0.5f);
        hands.Must(next == moments.Length, $"the film was over after {took:0.0} s");
        hands.Must(Now.Phase == NightPhase.Demon && Now.HasTurned && Night.Now.Looks == 1f, $"{Now.Phase}, looks {Night.Now.Looks:0.0} after the film");
        hands.Must(!Hunter.Now.IsFilmed && NightHands.Mine.HasControl, "he cannot walk after the film");
        hands.Must(Crew.Now.View.transform.localPosition.magnitude < 0.1f, "the view did not come back");
        hands.Shoot("after the film");
        await hands.Wait(0.2f);
        return $"{took:0.0} s, worst frame {worst * 1000f:0} ms";
    }

    static async Task<string> BothCaught()
```

## 2. The words about the ropes stood over his face while he leans over you

Assets/Scripts/Night/Knots.cs
OLD
```
        Mine.Tell(Words(isNear, isHeard, him.At.Room));
```
NEW
```
        if (!NightEyes.HasHim) Mine.Tell(Words(isNear, isHeard, him.At.Room));
```
