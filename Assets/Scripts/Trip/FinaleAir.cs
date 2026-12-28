using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// How the world looked before the finale: everything it changes outside its own objects, so that it can be put back at any moment.
public class FinaleAir
{
    // The rooms that are not shown are parked 900 m away.
    const float Far = 540f;

    readonly Camera view;
    readonly float zoom, far, shadows;
    readonly int cascades;
    readonly CameraClearFlags clear;
    readonly Color back, sky, equator, ground;
    readonly AmbientMode mode;
    readonly Light sun;
    readonly Light[] suns;
    readonly Air air;
    readonly (Color mist, Color glow, float density, float floor, float height, Light sun) mist;

    static UniversalRenderPipelineAsset Pipeline => (UniversalRenderPipelineAsset)GraphicsSettings.currentRenderPipeline;

    public FinaleAir(Camera view, Air air)
    {
        (this.view, this.air) = (view, air);
        (zoom, far, clear, back, shadows) = (view.fieldOfView, view.farClipPlane, view.clearFlags, view.backgroundColor, Pipeline.shadowDistance);
        (mode, sky, equator, ground, sun) = (RenderSettings.ambientMode, RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor, RenderSettings.sun);
        cascades = Pipeline.shadowCascadeCount;
        mist = (air.Mist, air.Glow, air.Density, air.Floor, air.Height, air.Sun);
        suns = Object.FindObjectsByType<Light>().Where(l => l.type == LightType.Directional && l.enabled).ToArray();
    }

    public void Enter(Light own)
    {
        foreach (Light other in suns) other.enabled = false;
        (RenderSettings.sun, air.Sun, RenderSettings.ambientMode) = (own, own, AmbientMode.Trilight);
        (view.farClipPlane, view.clearFlags) = (Far, CameraClearFlags.SolidColor);
        // Every cascade draws the whole dollhouse once more.
        Pipeline.shadowCascadeCount = 1;
    }

    // Share: how far it has gone from what it was, 0 to 1. Zoomed: degrees wider than it was. Shadowed: metres.
    public void Set(float share, float zoomed, float shadowed, Color above, Color around, Color below, Color haze, float density, float floor, float height)
    {
        (view.fieldOfView, view.backgroundColor, Pipeline.shadowDistance) = (zoom + zoomed, Color.Lerp(back, haze, share), Mathf.Lerp(shadows, shadowed, share));
        (RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor) = (Color.Lerp(sky, above, share), Color.Lerp(equator, around, share), Color.Lerp(ground, below, share));
        (air.Mist, air.Glow, air.Density, air.Floor, air.Height) = (Color.Lerp(mist.mist, haze, share), Color.Lerp(mist.glow, haze * 1.6f, share), Mathf.Lerp(mist.density, density, share), floor, Mathf.Lerp(mist.height, height, share));
        air.Set();
    }

    public void Leave()
    {
        foreach (Light other in suns) if (other != null) other.enabled = true;
        Pipeline.shadowCascadeCount = cascades;
        (view.fieldOfView, view.farClipPlane, view.clearFlags, view.backgroundColor, Pipeline.shadowDistance) = (zoom, far, clear, back, shadows);
        (RenderSettings.ambientMode, RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor, RenderSettings.sun) = (mode, sky, equator, ground, sun);
        (air.Mist, air.Glow, air.Density, air.Floor, air.Height, air.Sun) = mist;
        air.Set();
    }
}
