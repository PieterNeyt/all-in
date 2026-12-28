using UnityEngine;

// One thing that happens in a trip, only on the screen of whoever ate. Everything follows from the time, so it is right at every frame rate.
// Whatever an act changes is as it was after End, also when it is stopped halfway.
public abstract class TripAct : MonoBehaviour
{
    // What it needs and nobody sees yet, made in the quiet seconds before anything happens.
    public virtual void Prepare() { }
    public abstract void Begin(Tripping trip);
    // At: seconds since it began. It may raise trip.Look, which is empty again every frame.
    public abstract void Show(Tripping trip, float at, float length);
    public abstract void End(Tripping trip);
}
