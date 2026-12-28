using UnityEngine;

// How a trip ends for whoever knows the finale: it is still, one wave of nausea tilts the picture, he is sick behind shut eyes, and then everything stands exactly level. He walks on all the while.
public class LandAct : TripAct
{
    // Seconds: when it comes, is at its worst, and is gone.
    const float Comes = 0.5f, Worst = TripRules.LandingSick, Level = 4.6f, Shut = 0.3f;
    // In degrees, and how fast it rolls.
    const float Rolls = 11f, Nods = 5f, Slow = 2.6f;

    public override void Begin(Tripping trip) { }

    public override void Show(Tripping trip, float at, float length)
    {
        float much = TripCast.Ease(at, Comes, Worst) * (1f - TripCast.Ease(at, Worst, Level)), moving = trip.IsCalm ? 0f : 1f;
        (trip.Look.Swirl, trip.Look.Split, trip.Look.Trails, trip.Look.Breath) = (0.8f * much, 0.6f * much, 0.6f * much, 0.07f * much);
        trip.View.transform.localRotation = Quaternion.Euler(Nods * much * moving * Mathf.Sin(at * Slow * 0.7f), 0f, Rolls * much * moving * Mathf.Sin(at * Slow));
        TripCopy.Shut(1f - Mathf.SmoothStep(0f, 1f, Mathf.Abs(at - Worst) / Shut - 0.2f));
    }

    public override void End(Tripping trip) => trip.View.transform.localRotation = Quaternion.identity;
}
