using System;
using UnityEngine;

// The two bodies that are played: your size is your hitbox, your eyes and what you can do. All numbers are only here.
public class Physique
{
    // From the floor. Low is how much room you need above the floor when you crouch, High is the highest thing you can touch.
    public float Eye, Tall, Low, High;
    // Waist: from the middle of the body to where the chain is tied.
    public readonly float Radius, Waist;
    // In kilos: who drags whom along at the chain.
    public readonly float Mass;
    // Pushes heavy things out of the way.
    public readonly bool IsStrong;

    Physique(float eye, float tall, float low, float high, float radius, float waist, float mass, bool isStrong)
    {
        (Eye, Tall, Low, High, Radius, Waist, Mass, IsStrong) = (eye, tall, low, high, radius, waist, mass, isStrong);
    }

    public static readonly Physique
        Thin = new Physique(1.76f, 1.95f, 1.15f, 2.6f, 0.22f, 0.15f, 60f, false),
        Big = new Physique(1.4f, 1.6f, 0.8f, 2.05f, 0.34f, 0.31f, 95f, true);

    public static void AddTo(string name, Physique body)
    {
        Tune.Slider($"Player/{name}/Eye height", () => body.Eye, v => body.Eye = v, 0.8f, 2.2f);
        Tune.Slider($"Player/{name}/Tall", () => body.Tall, v => body.Tall = v, 1f, 2.4f);
        Tune.Slider($"Player/{name}/Tall when crouched", () => body.Low, v => body.Low = v, 0.5f, 1.6f);
        Tune.Slider($"Player/{name}/Reaches up to", () => body.High, v => body.High = v, 1f, 4f);
    }

    public static Physique Of(Speaker who) => who switch
    {
        Speaker.Nerd => Thin,
        Speaker.Driver => Big,
        _ => throw new ArgumentException("Nobody plays " + who),
    };
}

// Everything another computer has to know to show a body. Turn and up are in degrees, crouched from 0 to 1.
[Serializable]
public struct BodyState
{
    public Vector3 Place;
    // What it does, and what it wants to do: metres per second in the world.
    public Vector3 Speed, Wish;
    public float Turn, Up, Crouched;
    public bool InAir;

    public static BodyState Between(BodyState a, BodyState b, float t) => new BodyState
    {
        Place = Vector3.Lerp(a.Place, b.Place, t),
        Speed = Vector3.Lerp(a.Speed, b.Speed, t),
        Wish = b.Wish,
        Turn = Mathf.LerpAngle(a.Turn, b.Turn, t),
        Up = Mathf.Lerp(a.Up, b.Up, t),
        Crouched = Mathf.Lerp(a.Crouched, b.Crouched, t),
        InAir = t < 0.5f ? a.InAir : b.InAir,
    };
}
