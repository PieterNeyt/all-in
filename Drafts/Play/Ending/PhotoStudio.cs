using System;
using System.Collections;
using UnityEngine;

// The photos of Pip are small scenes far below the castle. One is switched on and drawn once, when somebody looks at it.
public class PhotoStudio : MonoBehaviour
{
    const int Wide = 320, High = 240;

    [Serializable]
    public struct Photo
    {
        public int Number;
        public GameObject Set;
        public Transform Eye;
        public float Zoom;
    }

    static readonly Pen Digits = new Pen { Color = new Color(0.95f, 0.62f, 0.2f), Lean = 0f, Shake = 0f, Wide = 0.8f };

    public Photo[] Photos;
    public Camera Camera;
    // In front of the lens, in the corner of the picture.
    public MeshFilter Number;
    public Renderer Screen;

    RenderTexture picture;
    int shown = -1;

    void Awake()
    {
        picture = new RenderTexture(Wide, High, 24) { name = "Photo" };
        (Camera.targetTexture, Camera.enabled) = (picture, false);
        Screen.material.mainTexture = picture;
        Screen.enabled = false;
        foreach (Photo photo in Photos) photo.Set.SetActive(false);
    }

    void OnDestroy() => picture.Release();

    public void Show(int which)
    {
        if (which == shown) return;
        StopAllCoroutines();
        if (shown >= 0) Photos[shown].Set.SetActive(false);
        shown = which;
        StartCoroutine(Take(Photos[which]));
    }

    IEnumerator Take(Photo photo)
    {
        photo.Set.SetActive(true);
        Camera.transform.SetPositionAndRotation(photo.Eye.position, photo.Eye.rotation);
        Camera.fieldOfView = photo.Zoom;
        var ink = new Ink(1);
        ink.Write(Digits, photo.Number.ToString("000"), Vector2.zero, 0.0016f, 0.1f);
        Number.sharedMesh = ink.ToMesh(Number.sharedMesh);
        // The corner moves with the zoom.
        float half = Mathf.Tan(photo.Zoom * 0.5f * Mathf.Deg2Rad) * Number.transform.localPosition.z;
        Number.transform.localPosition = new Vector3(half * 0.72f, half * -0.72f, Number.transform.localPosition.z);
        Number.transform.localScale = Vector3.one * (half / 0.12f);
        Camera.enabled = true;
        Screen.enabled = true;
        yield return null;
        Camera.enabled = false;
        photo.Set.SetActive(false);
    }
}
