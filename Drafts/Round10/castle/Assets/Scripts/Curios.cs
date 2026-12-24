using System;
using UnityEngine;

[Serializable]
public class CuriosState
{
    // How often each was touched.
    public int[] Used = new int[0];
}

[Serializable]
public struct CuriosAsk
{
    public int Which;
}

// Things in the rooms of the castle that answer when they are touched, the same for both. They ask nothing and lead to nothing.
public class Curios : Post<CuriosState, CuriosAsk>, IHandled
{
    [Serializable]
    public class Curio
    {
        // Says: the answer in words, only for whoever touched it.
        public string Prompt, Says = "", Sound = "";
        public Transform At;
        public float Pitch = 1f, AnswerPitch = 1f;
        // How often the sound comes back by itself.
        public int Answers;
        // Turns around when it is touched, or appears and stays.
        public Transform Spins;
        public GameObject Shows;

        [NonSerialized] public int Heard, Left;
        [NonSerialized] public float Until, Spin;
    }

    const float AnswersAfter = 1.1f, AnswersEvery = 0.42f, SpinsAt = 420f, SpinSlows = 60f;

    public Curio[] All;

    readonly Remark remark = new Remark();

    protected override string Line => "curios";

    void Awake()
    {
        State.Used = new int[All.Length];
        foreach (Curio curio in All) if (curio.Shows != null) curio.Shows.SetActive(false);
    }

    public string PromptOf(int handle) => All[handle].Shows != null && All[handle].Shows.activeSelf ? "" : remark.Or(handle, All[handle].Prompt);

    public bool IsHeldAt(int handle) => false;

    public void LetGo(int handle) { }

    public void Use(int handle)
    {
        if (All[handle].Says != "") remark.Say(handle, All[handle].Says);
        Ask(new CuriosAsk { Which = handle });
    }

    protected override void Judge(CuriosAsk ask, int body)
    {
        State.Used[ask.Which]++;
        Changed();
    }

    // Whoever comes in later hears nothing of what was.
    protected override void Heard(CuriosState before)
    {
        if (before != null) return;
        for (int i = 0; i < All.Length; i++) All[i].Heard = State.Used[i];
    }

    protected override void Update()
    {
        base.Update();
        float delta = Time.deltaTime;
        for (int i = 0; i < All.Length; i++) Show(All[i], State.Used[i], delta);
    }

    static void Show(Curio curio, int used, float delta)
    {
        if (curio.Shows != null && curio.Shows.activeSelf != used > 0) curio.Shows.SetActive(used > 0);
        if (used > curio.Heard)
        {
            (curio.Heard, curio.Left, curio.Until, curio.Spin) = (used, curio.Answers, AnswersAfter, SpinsAt);
            Play(curio, curio.Pitch);
        }
        if (curio.Left > 0 && (curio.Until -= delta) <= 0f)
        {
            (curio.Left, curio.Until) = (curio.Left - 1, AnswersEvery);
            Play(curio, curio.AnswerPitch);
        }
        if (curio.Spins == null || curio.Spin <= 0f) return;
        curio.Spin = Mathf.MoveTowards(curio.Spin, 0f, delta * SpinSlows);
        curio.Spins.Rotate(0f, curio.Spin * delta, 0f, Space.Self);
    }

    static void Play(Curio curio, float pitch)
    {
        if (curio.Sound != "") Mixer.Here.Play(curio.Sound, curio.At.position, 0.8f).pitch = pitch;
    }
}
