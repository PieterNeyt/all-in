using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

// The first look at him and skipping together, in the scene Night. trial.sh Night TryFirstLook TryFirstLook.Run "[\"watch\"]" 120
// watch: a picture every half second. walk: walks on as soon as he turned away. skip: with two friends who are not there, of whom one leaves.
public static class TryFirstLook
{
    static async Task Wait(float seconds) { for (float until = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < until; await Task.Yield()) { } }

    static async Task Until(Func<bool> isSo, float most, string what)
    {
        for (float until = Time.realtimeSinceStartup + most; !isSo(); await Task.Yield())
            if (Time.realtimeSinceStartup > until) throw new Exception("Waited too long for " + what + ", phase " + Night.Now.State.Phase);
    }

    static async Task Tap(Key key, float seconds)
    {
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(key));
        await Wait(seconds);
        InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
        await Wait(0.1f);
    }


    public static async Task<string> Run(string how)
    {
        string said = how;
        await Until(() => NightHands.IsPlaying, 60f, "the game");
        for (int i = 0; i < 14; i++) { ScreenCapture.CaptureScreenshot($"Temp/Shots/wake_{i:00}.png"); await Wait(0.4f); }
        await Until(() => Crew.Now.Mine.HasControl, 40f, "getting up");
        Night.Now.State.HasKey = true;
        House.Now.Open(NightRing.Bedroom, Night.Now.DoorOut, true);
        await Until(() => Night.Now.State.Phase == NightPhase.Stare, 10f, "him");
        float begun = Time.time;
        var friends = (List<int>)typeof(Crew).GetField("playing", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(Crew.Now);
        void Judge(int body) => typeof(SkipVote).GetMethod("Judge", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(SkipVote.Now, new object[] { new SkipAsk { Scene = SkipVote.FirstLook }, body });
        if (how == "skip")
        {
            friends.AddRange(new[] { 1, 2 });
            await Wait(1.5f);
            ScreenCapture.CaptureScreenshot("Temp/Shots/skip_0.png");
            await Tap(Key.Space, 0.1f);
            await Wait(0.5f);
            ScreenCapture.CaptureScreenshot("Temp/Shots/skip_1.png");
            said += $", mine {SkipVote.Now.State.Pressed} skipped {SkipVote.Now.IsSkipped}";
            Judge(1);
            await Wait(0.4f);
            ScreenCapture.CaptureScreenshot("Temp/Shots/skip_2.png");
            said += $", with 1: {SkipVote.Now.State.Pressed} skipped {SkipVote.Now.IsSkipped}";
            friends.Remove(2);
            await Wait(0.3f);
            said += $", 2 left: phase {Night.Now.State.Phase} after {Time.time - begun:0.0}";
            friends.Remove(1);
        }
        else if (how == "alone")
        {
            await Wait(1f);
            await Tap(Key.Space, 0.1f);
            said += $", phase {Night.Now.State.Phase} after {Time.time - begun:0.0}";
        }
        else
        {
            for (int i = 0; Night.Now.State.Phase == NightPhase.Stare; i++)
            {
                if (how == "walk" && Time.time - begun > StareRules.Leaves + 1f) { InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState(Key.D)); }
                ScreenCapture.CaptureScreenshot($"Temp/Shots/look_{how}_{i:00}.png");
                await Wait(Time.time - begun < 1.2f ? 0.1f : 0.4f);
                if (how == "walk") said += $" {Time.time - begun:0.0}:{Crew.Now.Mine.HasControl}/{Crew.Now.View.fieldOfView:0}";
            }
            InputSystem.QueueStateEvent(Keyboard.current, new KeyboardState());
            said += $", lasted {Time.time - begun:0.0}";
        }
        await Wait(0.5f);
        ScreenCapture.CaptureScreenshot($"Temp/Shots/look_{how}_after.png");
        await Wait(0.5f);
        return $"{said}; now {Night.Now.State.Phase}, in {NightHands.Name(NightHands.Here)}, control {Crew.Now.Mine.HasControl}, him {House.Now.Him.gameObject.activeSelf}, view {Crew.Now.View.fieldOfView:0}, local {Crew.Now.View.transform.localPosition}";
    }
}
