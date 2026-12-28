using System;

[Serializable]
public class KnotState
{
    // By number of the body: how many strands gave way; the rest behind the point is how far the next one is worn.
    public float[] Worn = new float[4];
    // How far he throws himself aside, from -1 to 1. Only to show it.
    public float[] Pull = new float[4];
    // Who is freeing him, or -1.
    public int[] Helper = { -1, -1, -1, -1 };
}

// How the ropes of whoever hangs come loose: by himself, or much faster by a friend. What came loose stays loose. Only where it is decided.
public class KnotRules
{
    public const int Strands = 6;
    // Strands a second, and how long a friend needs to get his hands on him: three seconds in all.
    public const float Helps = 2.31f, Comes = 0.4f;
    // The most that anybody can wear down alone, in strands a second, and how much of it can come at once after a slow line.
    const float Fastest = 0.7f, AtOnce = 1f;

    readonly KnotState state;
    // What each may still claim, so that nobody who asks more often is loose sooner.
    readonly float[] helped = new float[4], claims = new float[4];

    public KnotRules(KnotState state) => this.state = state;

    public void Begin(int body, int helper) => (state.Helper[body], state.Pull[body], helped[body]) = (helper, 0f, 0f);

    // As long as somebody hangs.
    public void Rest(int body, float delta) => claims[body] = Math.Min(AtOnce, claims[body] + Fastest * delta);

    // As long as a friend is at it. True when he is free.
    public bool Help(int body, float delta) => (helped[body] += delta) > Comes && (state.Worn[body] += Helps * delta) >= Strands;

    // By himself. True when he is free.
    public bool Wear(int body, float much)
    {
        much = Math.Clamp(much, 0f, claims[body]);
        claims[body] -= much;
        return (state.Worn[body] += much) >= Strands;
    }

    public void Forget(int body) => (state.Worn[body], state.Pull[body], state.Helper[body]) = (0f, 0f, -1);
}
