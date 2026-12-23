using System;
using UnityEngine;

[Serializable]
public class ShoesState
{
    // One bit for every body that tried the place in the row.
    public int Tried;
    public bool HasShoes;
}

[System.Serializable]
public struct ShoesAsk
{
    public bool IsTrying;
}

// The two free places at the end of the row of shoes. When both have tried theirs and nobody looks, there are shoes on them.
// Not a part of the puzzle: the walk goes on without it.
[DefaultExecutionOrder(-25)]
public class ShrinkingShoes : Post<ShoesState, ShoesAsk>, IHandled
{
    const float Seen = 65f;

    public Room Room;
    // For the thin one and for the big one.
    public GameObject[] Shoes;

    readonly Remark remark = new Remark();
    bool areThere;

    protected override string Line => "shoes " + Room.Name;

    static int PlaceOf(int body) => Stage.Bodies[body].Who == Speaker.Nerd ? 0 : 1;

    public string PromptOf(int handle)
    {
        bool isOwn = handle == PlaceOf(Me);
        return areThere ? Prompts.No(isOwn ? "Your size. Still warm" : "Not your size") : remark.Or(handle, "Try it with your foot");
    }

    public void Use(int handle)
    {
        if (areThere) return;
        bool isOwn = handle == PlaceOf(Me);
        remark.Say(handle, isOwn ? "It fits exactly" : "Not yours. It is for your friend");
        if (isOwn) Ask(new ShoesAsk { IsTrying = true });
    }

    public bool IsHeldAt(int handle) => false;

    public void LetGo(int handle) { }

    protected override void Judge(ShoesAsk ask, int body)
    {
        State.Tried |= IsAlone ? 3 : 1 << body;
        Changed();
    }

    static bool IsLooking(Player who, Vector3 place) => Vector3.Angle(who.Eye.forward, place - who.Eye.position) < Seen;

    protected override void Update()
    {
        base.Update();
        if (!Room.IsShown) return;
        Vector3 place = transform.position;
        if (Decides && State.Tried == 3 && !State.HasShoes && !IsLooking(Stage.Bodies[0], place) && !IsLooking(Stage.Bodies[1], place))
        {
            State.HasShoes = true;
            Changed();
        }
        if (State.HasShoes == areThere) return;
        areThere = State.HasShoes;
        foreach (GameObject pair in Shoes) pair.SetActive(areThere);
        Mixer.Here.Play("Shoe pat", place, 0.9f);
    }
}
