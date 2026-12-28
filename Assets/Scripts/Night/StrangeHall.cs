using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// A corridor that turns, falls away or swallows, see ScrewHall, CliffHall and GulletHall. Everybody sees his own: nothing of it is told to the others.
// Only the picture bends, never the floor. The bend belongs to the camera that is going to draw.
[DefaultExecutionOrder(70)]
public abstract class StrangeHall : MonoBehaviour
{
    // So far around the eye nothing falls away because its straight place is out of sight.
    const float Around = 45f;

    public Room Room;

    Camera widened;
    AntialiasingMode smooth;

    protected bool IsShown => Room.IsShown;
    protected static Transform View => Crew.Now.View.transform;

    protected virtual void OnEnable() => RenderPipelineManager.beginCameraRendering += Bend;

    protected virtual void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= Bend;
        Narrow();
        Straighten();
    }

    // Where whoever plays here sees and hears what is at this place: a friend further on walks over the ceiling, or has sunk behind the edge.
    public static Vector3 Seen(Vector3 place)
    {
        if (!ScrewHall.Stands && !CliffHall.Stands) return place;
        Vector3 eye = View.position;
        return CliffHall.Bent(ScrewHall.Turned(place, eye), eye);
    }

    void Bend(ScriptableRenderContext context, Camera camera)
    {
        if (camera.cameraType != CameraType.Game) return;
        if (IsShown) Show(camera.transform.position);
        else Straighten();
        bool isWide = IsShown && Has(camera.transform.position);
        if (isWide) Widen(camera);
        else if (widened == camera) Narrow();
    }

    public void Widen(Camera camera)
    {
        if (widened != camera)
        {
            Narrow();
            var data = camera.GetUniversalAdditionalCameraData();
            // What bends has no motion of its own for this one: it would smear.
            (widened, smooth, data.antialiasing) = (camera, data.antialiasing, AntialiasingMode.SubpixelMorphologicalAntiAliasing);
        }
        camera.cullingMatrix = Matrix4x4.Ortho(-Around, Around, -Around, Around, -Around, Around) * camera.worldToCameraMatrix;
    }

    public void Narrow()
    {
        if (widened == null) return;
        widened.ResetCullingMatrix();
        widened.GetUniversalAdditionalCameraData().antialiasing = smooth;
        widened = null;
    }

    // Seen from this place in the world.
    public abstract void Show(Vector3 eye);
    protected abstract void Straighten();
    // Whether somebody with his eye there is in the part that bends.
    protected abstract bool Has(Vector3 eye);
}
