using UnityEngine;

// Follows something and swings out as much as it is told to. Never blows up, however long a frame takes.
public struct GeraldSpring
{
    public float Now, Speed;

    public float Step(float wanted, float quick, float calm, float delta)
    {
        float f = 1f + 2f * delta * calm * quick, a = delta * quick * quick, b = delta * a, whole = f + b;
        (Now, Speed) = ((f * Now + delta * Speed + b * wanted) / whole, (Speed + a * (wanted - Now)) / whole);
        return Now;
    }

    public void Rest(float at) => (Now, Speed) = (at, 0f);
}

public struct GeraldSpring3
{
    public Vector3 Now, Speed;

    public Vector3 Step(Vector3 wanted, float quick, float calm, float delta)
    {
        float f = 1f + 2f * delta * calm * quick, a = delta * quick * quick, b = delta * a, whole = f + b;
        (Now, Speed) = ((f * Now + delta * Speed + b * wanted) / whole, (Speed + a * (wanted - Now)) / whole);
        return Now;
    }

    public void Rest(Vector3 at) => (Now, Speed) = (at, Vector3.zero);
}
