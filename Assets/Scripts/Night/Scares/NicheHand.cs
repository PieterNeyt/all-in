using System;
using UnityEngine;

[Serializable]
public class NicheState { public int Shakes; }

[Serializable]
public struct NicheAsk { public bool Shakes; }

// The hand that sticks out of the bricked niche in the cellar. Shake it and it is gone, and then somebody knocks. It is back when nobody looks.
[DefaultExecutionOrder(27)]
public class NicheHand : Post<NicheState, NicheAsk>, IHandled
{
    // Seconds; how far it goes back in, and how high the hole is, in metres.
    const float Grips = 0.35f, Gone = 0.55f, Knocks = 2.4f, KnocksEvery = 0.45f, Back = 7f, Deep = 0.34f, High = 1.2f;
    const int Times = 3;

    public int Number;
    // A part of the niche: its z is out of the wall.
    public Transform Hand;

    float since;
    int shakes = -1, knocked;
    bool isIn;

    protected override string Line => "niche hand";
    Vector3 Hole => Hand.parent.position + Vector3.up * High;

    public string PromptOf(int handle) => isIn ? "" : "Shake hands";
    public bool IsHeldAt(int handle) => false;
    public void LetGo(int handle) { }
    public void Use(int handle) => Ask(new NicheAsk { Shakes = true });

    protected override void Judge(NicheAsk ask, int body)
    {
        State.Shakes++;
        Changed();
    }

    protected override void Heard(NicheState before)
    {
        if (before == null) shakes = State.Shakes;
    }

    protected override void Update()
    {
        base.Update();
        if (shakes < 0) shakes = State.Shakes;
        bool isHeard = House.Now.IsPlaced(Number);
        if (State.Shakes != shakes)
        {
            (shakes, since, knocked, isIn) = (State.Shakes, 0f, 0, true);
            if (isHeard) Mixer.Here.Play("Blow grips", Hole, 0.7f);
        }
        if (!isIn) return;
        since += Time.deltaTime;
        // Twice up and down, and then it is quick.
        float shake = since < Grips ? 0.012f * Mathf.Sin(since / Grips * 4f * Mathf.PI) : 0f, gone = Mathf.InverseLerp(Grips, Gone, since);
        Hand.localPosition = new Vector3(0f, shake, -Deep * gone * gone);
        if (knocked < Times && since > Knocks + knocked * KnocksEvery)
        {
            knocked++;
            if (isHeard) Mixer.Here.Play("Wood knock", Hole, 0.8f).pitch = 0.6f;
        }
        if (since < Back || isHeard && !ChoreKit.IsUnseen(Hole)) return;
        isIn = false;
        Hand.localPosition = Vector3.zero;
    }
}
