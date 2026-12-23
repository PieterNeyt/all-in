using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Editor: the camera of the album, for the open hall. HallScene does the same when it makes the hall again.
public static class AlbumSetup
{
    [MenuItem("Hotel/Parts/Photo album")]
    public static void Add()
    {
        foreach (Album old in Object.FindObjectsByType<Album>()) Object.DestroyImmediate(old.gameObject);
        var album = new GameObject("Album").AddComponent<Album>();
        album.Castle = Object.FindAnyObjectByType<Fixed>();
        Camera eye = Object.FindAnyObjectByType<Partner>().View;

        album.Lens = new GameObject("Lens").AddComponent<Camera>();
        album.Lens.transform.SetParent(album.transform, false);
        // Looks the same as what is played, only without what is slow.
        album.Lens.CopyFrom(eye);
        (album.Lens.enabled, album.Lens.depth, album.Lens.allowMSAA) = (false, -10f, false);
        UniversalAdditionalCameraData own = eye.GetUniversalAdditionalCameraData(), data = album.Lens.GetUniversalAdditionalCameraData();
        (data.renderPostProcessing, data.renderShadows, data.antialiasing) = (own.renderPostProcessing, false, AntialiasingMode.None);
        (data.volumeLayerMask, data.volumeTrigger) = (own.volumeLayerMask, own.volumeTrigger);

        album.Flash = new GameObject("Flash").AddComponent<Light>();
        album.Flash.transform.SetParent(album.transform, false);
        (album.Flash.type, album.Flash.color, album.Flash.range, album.Flash.intensity, album.Flash.shadows, album.Flash.enabled) = (LightType.Point, new Color(0.93f, 0.95f, 1f), 9f, 9f, LightShadows.None, false);
        EditorSceneManager.MarkSceneDirty(album.gameObject.scene);
    }
}
