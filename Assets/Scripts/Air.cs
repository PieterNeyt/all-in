using UnityEngine;

// The mist and glow of a scene, for the clay and the sky together.
[ExecuteAlways]
public class Air : MonoBehaviour
{
    static readonly int ColorId = Shader.PropertyToID("_AirColor"), SunColorId = Shader.PropertyToID("_AirSunColor"), SunId = Shader.PropertyToID("_AirSunDirection"), ShapeId = Shader.PropertyToID("_AirShape");

    public Light Sun;
    [ColorUsage(false, true)] public Color Mist, Glow;
    public float Density, Floor, Height;

    void OnEnable() => Set();
    void OnValidate() { if (isActiveAndEnabled) Set(); }
    void OnDisable() => Shader.SetGlobalVector(ShapeId, Vector4.zero);

    public void Set()
    {
        if (Sun == null) return;
        Shader.SetGlobalColor(ColorId, Mist);
        Shader.SetGlobalColor(SunColorId, Glow);
        Shader.SetGlobalVector(SunId, -Sun.transform.forward);
        Shader.SetGlobalVector(ShapeId, new Vector4(Density, Floor, Height));
    }
}
