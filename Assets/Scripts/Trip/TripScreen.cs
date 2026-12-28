using UnityEngine;
using UnityEngine.Rendering;

// Shows Tripping.Look on the camera of whoever trips, and on no other.
public class TripScreen : MonoBehaviour
{
    // Calm: how much of the bending is left.
    const float CalmBend = 0.25f;

    TripPass pass;
    bool isSet;

    void OnEnable()
    {
        pass = new TripPass();
        RenderPipelineManager.beginCameraRendering += Before;
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= Before;
        pass.Dispose();
        isSet = false;
    }

    void Before(ScriptableRenderContext _, Camera camera)
    {
        Tripping trip = Tripping.Now;
        if (trip != null && trip.IsOn && camera == trip.View)
        {
            TripLook look = trip.Look;
            if (trip.IsCalm) (look.Breath, look.Melt, look.Swirl) = (look.Breath * CalmBend, look.Melt * CalmBend, 0f);
            pass.Prepare(camera, look, trip.Seconds, Time.deltaTime);
            isSet = true;
        }
        else if (isSet)
        {
            TripPass.Sober();
            isSet = false;
        }
    }
}
