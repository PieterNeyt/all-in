using UnityEngine;
using UnityEngine.Rendering;

// What somebody who trips sees, on the camera of the trailer.
public class TrailerDream
{
    readonly TripPass pass = new TripPass();
    readonly Camera eye;
    TripLook look;
    float seconds;

    public TrailerDream(Camera eye)
    {
        this.eye = eye;
        RenderPipelineManager.beginCameraRendering += Before;
    }

    public void Show(TripLook from, TripLook to, float share, float t)
    {
        float At(float a, float b) => Mathf.Lerp(a, b, share);
        look = new TripLook { Breath = At(from.Breath, to.Breath), Melt = At(from.Melt, to.Melt), Color = At(from.Color, to.Color), Trails = At(from.Trails, to.Trails), Split = At(from.Split, to.Split), Swirl = At(from.Swirl, to.Swirl) };
        seconds = 10f + t;
    }

    void Before(ScriptableRenderContext _, Camera camera)
    {
        if (camera == eye) pass.Prepare(camera, look, seconds, 1f / TrailerPlan.Rate);
    }

    public void Remove()
    {
        RenderPipelineManager.beginCameraRendering -= Before;
        TripPass.Sober();
        pass.Dispose();
    }
}
