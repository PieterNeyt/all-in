using System;
using UnityEngine;

[Serializable]
public class HallState : ChoreState
{
    // It was sawn through and nobody has put a new one there yet.
    public bool IsOff;
}

// What holds the front door shut a little more. It hangs there until it is sawn through, and again on the evening that it is asked again. The door itself stays shut.
public abstract class HallChore<TState, TAsk> : ChoreWork<TState, TAsk>, IKept where TState : HallState, new() where TAsk : struct
{
    // Everything that is before the door: gone as soon as the door is.
    public GameObject All;

    protected readonly ChoreAhead Ahead = new ChoreAhead();
    bool isOff;

    public string KeptName => "chore " + Chore.Task;
    public string Keep() => isOff ? "off" : "on";
    public void GiveBack(string words) => isOff = words == "off";

    protected bool IsOff => State.IsOff || IsDone;

    protected override void Deal(float progress) => isOff = progress >= 1f;

    protected override void Decide() { }

    protected override void Show(float delta)
    {
        if (Decides)
        {
            isOff |= IsDone;
            if (State.IsOff != isOff)
            {
                State.IsOff = isOff;
                Changed();
            }
        }
        Ahead.Step(State.IsOn ? Chores.Now.Progress(Chore.Task) : 0f, IsOpen, delta);
        if (All.activeSelf == GreatDoor.IsBlown) All.SetActive(!GreatDoor.IsBlown);
    }
}
