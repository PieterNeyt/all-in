using UnityEditor;
using UnityEngine;

// The scene views with the triangles drawn over everything, or without.
public static class Polygons
{
    public static string Show(bool isOn)
    {
        foreach (SceneView view in SceneView.sceneViews)
        {
            view.cameraMode = SceneView.GetBuiltinCameraMode(isOn ? DrawCameraMode.TexturedWire : DrawCameraMode.Textured);
            view.Repaint();
        }
        return $"{SceneView.sceneViews.Count} views, {((SceneView)SceneView.sceneViews[0]).cameraMode.drawMode}";
    }
}
