using System;
using System.Linq;
using UnityEngine;

[Serializable]
public class SearchState : ChoreState
{
    // Which sound is in which book, and which three are on the list.
    public int[] Slots = new int[0], Wanted = new int[0];
    // A bit for every one of the list that is found.
    public int Found;
    public int Reader = -1;
    // How many times a wrong one was pulled, and which.
    public int Coughs, Coughed;
}

public enum SearchWish : byte { Read, Leave, Pick }

[Serializable]
public struct SearchAsk
{
    public SearchWish What;
    public int Slot;
}

// Library, together: above lies the list, and it only stays open while somebody holds it. Below stand six books that look the same, and each says something else to whoever lays an ear to it.
// The wrong one coughs in that ear. Whoever is alone reads the whole list at once.
public class SearchChore : ChoreWork<SearchState, SearchAsk>
{
    public const int Books = 6, Listed = 3;
    // What stands on the list, and what is heard: "Book weeps".
    public static readonly string[] Says = { "weeps", "snores", "laughs", "ticks", "gnaws", "beats" };
    // Pulls: of the mouse, in degrees. PullOut: in metres.
    const float CoughHeard = 10f, Opens = 0.45f, StepsEvery = 2.2f, Trembles = 1f, Pulls = 55f, PullOut = 0.16f, Stands = 0.5f, Listens = 0.35f, Between = 0.115f;
    const int LastStep = 4;

    // Books and Slots have the same numbers; a line for every sound.
    public Transform[] Covers, Lines, Slots, Ledges;
    public GameObject[] Candles;
    public Transform List, Cover, Page;
    public Light Lamp, ListLamp;
    public ChoreLight Dim;

    float open, untilStep, trembles, pulled, heardFor, mayPullAt;
    int coughs, steps, ear = -1;
    bool isShown;

    // ---- Where it is decided

    protected override void Deal(float progress)
    {
        System.Random dice = Dice();
        State.Slots = Enumerable.Range(0, Books).OrderBy(_ => dice.Next()).ToArray();
        State.Wanted = Enumerable.Range(0, Books).OrderBy(_ => dice.Next()).Take(Listed).ToArray();
        State.Found = (1 << Mathf.RoundToInt(progress * Listed)) - 1;
    }

    // Its number on the list when it was found, or -1.
    int FoundAs(int slot)
    {
        int which = State.Slots.Length == 0 ? -1 : Array.IndexOf(State.Wanted, State.Slots[slot]);
        return which >= 0 && (State.Found & 1 << which) != 0 ? which : -1;
    }

    protected override void Decide()
    {
        if (State.Reader < 0 || IsOpen && CanWork(State.Reader, InRoom(List), Reach)) return;
        State.Reader = -1;
        Changed();
    }

    protected override void Judge(SearchAsk ask, int body)
    {
        if (ask.What == SearchWish.Leave && State.Reader == body) State.Reader = -1;
        else if (!IsOpen) return;
        else if (ask.What == SearchWish.Read && State.Reader < 0 && CanWork(body, InRoom(List), Reach) && Mathf.Abs(Crew.Now.At(body).At.y - InRoom(List).y) < 1f) State.Reader = body;
        else if (ask.What == SearchWish.Pick && CanWork(body, InRoom(Slots[ask.Slot]), Reach) && FoundAs(ask.Slot) < 0) Pick(ask.Slot);
        else return;
        Changed();
    }

    void Pick(int slot)
    {
        int which = Array.IndexOf(State.Wanted, State.Slots[slot]);
        if (which >= 0)
        {
            State.Found |= 1 << which;
            Chores.Now.Work(Chore.Task, Chores.Long / Listed);
            return;
        }
        (State.Coughs, State.Coughed) = (State.Coughs + 1, slot);
        Blunder(InRoom(Slots[slot]), CoughHeard);
    }

    // ---- Whoever plays here. The books first, then the list.

    public override string PromptOf(int handle)
    {
        if (!IsOpen) return "";
        if (handle < Books) return FoundAs(handle) >= 0 ? "" : ear == handle ? "Pull it out, if this is the one" : "Lay your ear to it";
        return State.Reader < 0 || State.Reader == Me ? "Keep the list open and read it aloud" : Prompts.No($"{NameOf(State.Reader)} reads it");
    }

    public override HandMove MoveOf(int handle) => !IsHeldAt(handle) ? HandMove.None : handle == Books ? HandMove.Hold : ear == handle ? HandMove.Down : HandMove.Listen;

    public override bool IsHeldAt(int handle) => IsOpen && (handle < Books ? FoundAs(handle) < 0 : State.Reader < 0 || State.Reader == Me);

    public override void Use(int handle)
    {
        if (handle == Books)
        {
            if (State.Reader < 0) Ask(new SearchAsk { What = SearchWish.Read });
        }
        else if (ear != handle) (ear, pulled, heardFor) = (handle, 0f, 0f);
    }

    public override void LetGo(int handle)
    {
        ear = -1;
        if (handle == Books) Ask(new SearchAsk { What = SearchWish.Leave });
    }

    protected override void Handle(float delta)
    {
        if (ear >= 0) Listen(delta);
        if (State.Reader == Me) Read(delta);
        else (untilStep, steps) = (StepsEvery, 0);
    }

    // The head goes to the book, and only there it can be heard.
    void Listen(float delta)
    {
        if (FoundAs(ear) >= 0)
        {
            ear = -1;
            return;
        }
        Transform slot = Slots[ear];
        Lead(slot.position + slot.forward * Stands + Vector3.up * (Crew.Now.Mine.transform.position.y - slot.position.y), slot.position + Vector3.up * 0.2f + slot.right * 0.12f, delta);
        heardFor += delta;
        if (heardFor > Listens) Mixer.Here.Keep("Book " + Says[State.Slots[ear]], slot, Mathf.Clamp01((heardFor - Listens) * 2f), 1f);
        pulled = Mathf.Clamp01(pulled - Hands().y / Pulls);
        if (pulled < 1f || Time.time < mayPullAt) return;
        (pulled, mayPullAt) = (0f, Time.time + 1f);
        Ask(new SearchAsk { What = SearchWish.Pick, Slot = ear });
    }

    // Somebody comes up behind whoever reads. Nobody is there.
    void Read(float delta)
    {
        untilStep -= delta;
        if (untilStep > 0f || steps > LastStep) return;
        float near = steps / (float)LastStep;
        untilStep = StepsEvery * Mathf.Lerp(0.75f, 0.4f, near);
        bool isLast = steps++ == LastStep;
        Transform me = Crew.Now.Mine.transform;
        Sound(isLast ? "Breath behind" : "Creak", me.position - me.forward * Mathf.Lerp(4f, 0.8f, near) + Vector3.up * (isLast ? 1.6f : 0f), 0.35f + 0.4f * near);
    }

    // ---- What everybody sees

    protected override void Show(float delta)
    {
        if (!IsOpen) ear = -1;
        bool isRead = State.Reader >= 0 && IsOpen;
        open = Mathf.MoveTowards(open, isRead ? 1f : 0f, delta / Opens);
        if (isRead)
            for (int hand = 0; hand < 2; hand++)
            {
                float side = hand == 0 ? -1f : 1f;
                ChoreHands.Now.Put(State.Reader, hand, List, new Vector3(side * -0.27f, 1.06f, 0.08f), ChoreHands.Flat(hand, new Vector3(side * 0.2f, 0.55f, -1f), new Vector3(0f, -1f, -0.5f)), false);
            }
        Cover.localRotation = Quaternion.Euler(0f, 0f, -176f * Mathf.SmoothStep(0f, 1f, open));
        ListLamp.intensity = IsOpen ? 0.5f + 1.1f * open : 0.15f;
        Write();
        if (isShown && State.Coughs > coughs)
        {
            Sound("Book coughs", Slots[State.Coughed].position + Vector3.up * 0.2f);
            trembles = Trembles;
        }
        coughs = State.Coughs;
        trembles -= delta;
        for (int i = 0; i < Books; i++) Stand(i, delta);
        if (ear >= 0) Dim.Show(0.6f, new Color(0.8f, 0.9f, 1f));
        else if (isRead && State.Reader == Me) Dim.Show(0.3f, new Color(0.8f, 0.9f, 1f));
        int found = 0;
        for (int i = 0; i < Listed; i++)
        {
            bool isLit = State.IsOn && (State.Found & 1 << i) != 0;
            if (Candles[i].activeSelf != isLit) Candles[i].SetActive(isLit);
            if (isLit) found++;
        }
        Lamp.intensity = Mathf.MoveTowards(Lamp.intensity, 0.7f + 0.6f * found + 0.1f * Mathf.PerlinNoise(Time.time * 3f, 2f), 2f * delta);
        isShown = KnowsAll;
    }

    // The first one that is missing; for whoever is alone all of them.
    void Write()
    {
        int row = 0, most = Chores.Now.NeedsTwo(Chore.Task) ? 1 : Listed;
        foreach (Transform line in Lines) line.gameObject.SetActive(false);
        if (!IsOpen || open < 0.35f) return;
        for (int i = 0; i < Listed && row < most; i++)
        {
            if ((State.Found & 1 << i) != 0) continue;
            Transform line = Lines[State.Wanted[i]];
            line.SetPositionAndRotation(Page.TransformPoint(0f, 0f, (row++ - 1f) * Between), Page.rotation);
            line.gameObject.SetActive(true);
        }
    }

    void Stand(int i, float delta)
    {
        int found = State.IsOn ? FoundAs(i) : -1;
        Transform place = found >= 0 ? Ledges[found] : Slots[i];
        float shakes = trembles > 0f && i == State.Coughed ? 0.01f * Mathf.Sin(Time.time * 70f) * trembles : 0f, near = found >= 0 && isShown && IsHeard ? ChoreKit.Near(6f, delta) : 1f;
        Vector3 at = place.position + place.right * shakes + place.forward * (i == ear ? PullOut * pulled : 0f);
        Covers[i].SetPositionAndRotation(Vector3.Lerp(Covers[i].position, at, near), Quaternion.Slerp(Covers[i].rotation, place.rotation, near));
        if (i == ear) ChoreHands.Now.Put(Me, 1, Covers[i], new Vector3(0f, 0.2f, 0.01f), ChoreHands.Flat(1, Vector3.up, Vector3.back), pulled > 0.1f);
    }

    protected override void Finished()
    {
        Sound("Lid shuts", List.position, 0.8f);
        Sound("Stair whispers", Slots[Books / 2].position, 0.7f);
    }
}
