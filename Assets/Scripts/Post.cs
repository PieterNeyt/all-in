using System;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

// A part of the game that is the same on both computers. Whoever decides keeps the truth and sends all of it when something changed;
// the other one shows it and asks. Whoever plays alone talks to nobody. Needs no prefab: it is a line of its own next to those of the session.
public abstract class Post<TState, TAsk> : MonoBehaviour where TState : class, new() where TAsk : struct
{
    const float Often = 0.05f, AskAgain = 1f;

    [Serializable]
    class Envelope
    {
        public TAsk Ask;
    }

    // Plain data, only changed on the computer that decides.
    [NonSerialized] public TState State = new TState();

    NetworkManager line;
    bool isChanged, hasHeard;
    float untilSend, hintLeft;
    string hint;

    protected abstract string Line { get; }
    // Only where it is decided. The body is the one of whoever asks: 0 or 1.
    protected abstract void Judge(TAsk ask, int body);
    // Only on the other computer. Before is null for everything at once, when somebody comes in later.
    protected virtual void Heard(TState before) { }
    // What the other computer may know.
    protected virtual TState ForGuest => State;

    protected static NetStage Stage => NetStage.Now;
    protected static bool Decides => Session.Decides;
    // State is the truth here, and not what it was before the host was heard.
    protected bool KnowsAll => Decides || hasHeard;
    // Nobody sits behind the other body.
    protected static bool IsAlone => Stage.Partner.enabled;
    protected static int Me => Array.IndexOf(Stage.Bodies, Stage.Me);

    protected void Changed() => isChanged = true;

    protected void Ask(TAsk ask)
    {
        if (Decides) Judge(ask, Me);
        else Send(NetworkManager.ServerClientId, JsonUtility.ToJson(new Envelope { Ask = ask }));
    }

    // A few words for whoever plays here, as long as there is nothing to touch.
    protected void Tell(string words, float seconds) => (hint, hintLeft) = (words, seconds);

    protected void ShowHint()
    {
        if (hintLeft > 0f && Stage.Me.HasControl) Stage.Me.Tell(hint);
    }

    protected virtual void Update()
    {
        NetworkManager now = Session.IsTogether ? Session.Now.Manager : null;
        if (now != line) Connect(now);
        hintLeft -= Time.deltaTime;
        ShowHint();
        if (line == null) return;
        untilSend -= Time.unscaledDeltaTime;
        if (untilSend > 0f) return;
        if (Decides && isChanged)
        {
            (isChanged, untilSend) = (false, Often);
            SendAll();
        }
        else if (!Decides && !hasHeard)
        {
            // The castle of the host can still be on its way.
            untilSend = AskAgain;
            Send(NetworkManager.ServerClientId, "");
        }
    }

    protected virtual void OnDestroy() => Connect(null);

    void Connect(NetworkManager next)
    {
        if (line != null && line.CustomMessagingManager != null) line.CustomMessagingManager.UnregisterNamedMessageHandler(Line);
        (line, hasHeard) = (next, false);
        // JsonUtility leaves it out without a word, and then every question of a guest is an empty one.
        if (!typeof(TAsk).IsSerializable) Debug.LogError($"{typeof(TAsk)} needs [Serializable]");
        if (line != null) line.CustomMessagingManager.RegisterNamedMessageHandler(Line, Hear);
    }

    void SendAll()
    {
        string words = JsonUtility.ToJson(ForGuest);
        foreach (ulong guest in line.ConnectedClientsIds)
            if (guest != NetworkManager.ServerClientId) Send(guest, words);
    }

    void Send(ulong whom, string words)
    {
        using var writer = new FastBufferWriter(FastBufferWriter.GetWriteSize(words), Allocator.Temp);
        writer.WriteValueSafe(words);
        line.CustomMessagingManager.SendNamedMessage(Line, whom, writer, NetworkDelivery.ReliableFragmentedSequenced);
    }

    void Hear(ulong from, FastBufferReader reader)
    {
        reader.ReadValueSafe(out string words);
        if (Decides)
        {
            if (words == "") SendAll();
            else Judge(JsonUtility.FromJson<Envelope>(words).Ask, 1 - Me);
            return;
        }
        TState before = hasHeard ? State : null;
        (State, hasHeard) = (JsonUtility.FromJson<TState>(words), true);
        Heard(before);
    }
}
