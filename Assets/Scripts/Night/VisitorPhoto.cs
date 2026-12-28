using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

// The picture of the photographer: every computer makes its own, with one more in it than there were. It hangs beside the door for the rest of the game.
[DefaultExecutionOrder(30)]
public class VisitorPhoto : MonoBehaviour
{
    const int Wide = 384, High = 288;
    const float Bright = 26f, Burns = 0.55f, Ahead = 0.3f;
    // Where the hand of the stranger lies, in his own space.
    public static readonly Vector3 HandAt = new Vector3(-0.3f, 1.42f, 0.34f);

    // By the scene builder.
    public Camera Eye;
    public Light Flash;
    public Transform Stranger, Frame;
    public Renderer Picture;

    Texture2D print;
    RenderTexture film;
    Renderer[] stranger;
    OwnBody own;
    bool isTaken, isExposed;

    static string FileOf(uint gameSeed) => Path.Combine(Application.persistentDataPath, $"picture {gameSeed}.jpg");

    void Awake()
    {
        stranger = Stranger.GetComponentsInChildren<Renderer>(true);
        foreach (Renderer part in stranger) part.enabled = false;
        (Eye.enabled, Flash.enabled) = (false, false);
        Frame.gameObject.SetActive(false);
    }

    void Start()
    {
        House.Mark(Stranger, Night.Now.Bedroom);
        House.Mark(Frame, Night.Now.Bedroom);
        House.MarkLamp(Flash, Night.Now.Bedroom);
    }

    void OnEnable()
    {
        RenderPipelineManager.beginCameraRendering += Before;
        RenderPipelineManager.endCameraRendering += After;
    }

    void OnDisable()
    {
        RenderPipelineManager.beginCameraRendering -= Before;
        RenderPipelineManager.endCameraRendering -= After;
    }

    void OnDestroy()
    {
        if (film != null) film.Release();
        Destroy(film);
        Destroy(print);
    }

    void Before(ScriptableRenderContext _, Camera camera) => Reveal(camera, true);
    void After(ScriptableRenderContext _, Camera camera) => Reveal(camera, false);

    // Only this camera sees the stranger, and your own head.
    void Reveal(Camera camera, bool isOn)
    {
        if (camera != Eye || own == null) return;
        foreach (Renderer part in stranger) part.enabled = isOn;
        own.Pose(isOn);
    }

    public void Take(Vector3 lens, List<Vector3> heads, Vector3 middle, Player beside)
    {
        if (film == null) film = new RenderTexture(Wide, High, 24) { name = "Film" };
        own = Crew.Now.Mine.GetComponentInChildren<OwnBody>(true);
        Vector3 way = (middle - lens).normalized;
        Eye.transform.SetPositionAndRotation(lens + way * Ahead, Quaternion.LookRotation(way));
        float widest = 16f;
        foreach (Vector3 head in heads) widest = Mathf.Max(widest, Vector3.Angle(way, head - Eye.transform.position));
        (Eye.targetTexture, Eye.fieldOfView, Eye.enabled) = (film, Mathf.Clamp(widest * 1.7f + 14f, 44f, 82f), true);
        Stranger.gameObject.SetActive(beside != null);
        if (beside != null)
        {
            // Behind him as the lens sees it, with the hand on his shoulder.
            Vector3 feet = beside.transform.position, to = lens - feet;
            Quaternion turn = Quaternion.LookRotation(new Vector3(to.x, 0f, to.z));
            float low = Mathf.Clamp(beside.Eye.position.y - feet.y - 1.66f, -0.7f, 0.1f);
            Stranger.SetPositionAndRotation(feet + turn * new Vector3(0.16f - HandAt.x, low, -0.05f - HandAt.z), turn);
        }
        (isTaken, isExposed) = (true, false);
    }

    public void Glow(Vector3 powder, float since)
    {
        Flash.enabled = since >= 0f && since < Burns;
        if (!Flash.enabled) return;
        Flash.transform.position = powder + Vector3.up * 0.1f;
        Flash.intensity = Bright * Mathf.Pow(1f - since / Burns, 2f) * (Settings.FewFlashes.IsOn ? 0.3f : 1f);
    }

    public void Rest() => Flash.enabled = false;

    // The camera draws at the end of the frame in which the picture was taken, so it is read one frame later.
    void LateUpdate()
    {
        if (!isTaken) return;
        if (!isExposed)
        {
            isExposed = true;
            return;
        }
        (isTaken, Eye.enabled) = (false, false);
        Stranger.gameObject.SetActive(false);
        Develop();
    }

    void Develop()
    {
        Destroy(print);
        print = new Texture2D(Wide, High, TextureFormat.RGB24, false) { name = "Picture" };
        RenderTexture was = RenderTexture.active;
        RenderTexture.active = film;
        print.ReadPixels(new Rect(0f, 0f, Wide, High), 0, 0);
        RenderTexture.active = was;
        Color32[] points = print.GetPixels32();
        // As light as an old picture is, however dark the room was.
        var often = new int[256];
        foreach (Color32 point in points) often[Grey(point)]++;
        int white = 255;
        for (int above = often[255]; white > 20 && above < points.Length / 60; above += often[white]) white--;
        var random = new System.Random(7);
        for (int i = 0; i < points.Length; i++)
        {
            float x = i % Wide / (Wide / 2f) - 1f, y = i / Wide / (High / 2f) - 1f, edge = 1f - 0.42f * Mathf.Pow((x * x + y * y) / 2f, 1.5f);
            points[i] = Brown(Mathf.Min(1f, Grey(points[i]) * 0.92f / white) * edge + 0.05f * ((float)random.NextDouble() - 0.5f));
        }
        Print(points);
        // One of an earlier evening makes room for it.
        Picture.material.mainTexture = print;
    }

    void Print(Color32[] points)
    {
        print.SetPixels32(points);
        print.Apply(false);
    }

    static int Grey(Color32 point) => (point.r * 77 + point.g * 151 + point.b * 28) >> 8;

    static Color32 Brown(float light)
    {
        light = Mathf.Clamp01(0.06f + 0.9f * light);
        return new Color(light, light * (0.8f + 0.1f * light), light * (0.55f + 0.2f * light));
    }

    public void Hang(uint gameSeed)
    {
        string file = FileOf(gameSeed);
        if (print != null) File.WriteAllBytes(file, print.EncodeToJPG(85));
        else if (File.Exists(file))
        {
            print = new Texture2D(2, 2, TextureFormat.RGB24, false) { name = "Picture" };
            print.LoadImage(File.ReadAllBytes(file));
        }
        else Burn();
        Frame.gameObject.SetActive(true);
        Picture.material.mainTexture = print;
    }

    // For whoever was not in the room: too much light, and nothing left of anybody.
    void Burn()
    {
        print = new Texture2D(Wide, High, TextureFormat.RGB24, false) { name = "Picture" };
        var points = new Color32[Wide * High];
        for (int i = 0; i < points.Length; i++) points[i] = Brown(0.8f * Mathf.PerlinNoise(i % Wide * 0.013f, i / Wide * 0.017f) * Mathf.PerlinNoise(i % Wide * 0.05f + 9f, i / Wide * 0.04f));
        Print(points);
    }
}
