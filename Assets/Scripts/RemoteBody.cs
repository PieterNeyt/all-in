using System.Collections.Generic;
using UnityEngine;

// Shows a body that is moved on another computer. It arrives about 20 times a second and is shown a little later, so that it glides.
[DefaultExecutionOrder(-20)]
public class RemoteBody : MonoBehaviour
{
    const float Late = 0.12f, Jump = 2f;

    public Player Player;

    readonly List<(float at, BodyState state)> heard = new List<(float, BodyState)>();
    float apart;

    // For the chain, which cannot wait for what arrives.
    public Ghost Ghost { get; private set; }

    void Start() => Ghost = new Ghost(Player);

    // Sent at: the clock of the sender, in seconds. Travelled: how long it was on its way.
    public void Receive(float sentAt, BodyState state, float travelled)
    {
        // Something that overtook another on the way.
        if (heard.Count > 0 && sentAt <= heard[heard.Count - 1].at) return;
        float difference = Time.time - sentAt;
        apart = heard.Count == 0 ? difference : Mathf.Lerp(apart, difference, 0.05f);
        heard.Add((sentAt, state));
        Ghost?.Hear(sentAt + apart - travelled, state);
    }

    void Update() => Show(Time.time, Time.deltaTime);

    public void Show(float now, float delta)
    {
        if (heard.Count == 0 || delta <= 0f) return;
        float at = now - apart - Late;
        while (heard.Count > 1 && heard[1].at <= at) heard.RemoveAt(0);
        BodyState state = heard[0].state;
        if (heard.Count > 1 && (heard[1].state.Place - state.Place).magnitude < Jump) state = BodyState.Between(state, heard[1].state, Mathf.InverseLerp(heard[0].at, heard[1].at, at));
        Player.Show(state, delta);
    }
}
