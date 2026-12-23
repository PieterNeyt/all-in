using UnityEngine;
using UnityEngine.UI;

// Point at something and the other one sees it light up, or at the edge of the picture on which side it is. In every scene with two bodies.
public class Pointing : MonoBehaviour
{
    const float Far = 40f, OffWall = 0.25f, Bright = 3f, Wide = 2.4f;
    static readonly Color Warm = new Color(1f, 0.72f, 0.36f);

    class Mark
    {
        public Light Light;
        public Image Halo;
        public Vector3 Place;
        public float Age = PointRules.Lasts + 1f;
    }

    static Pointing here;

    // What you point at yourself, and what the other one does.
    readonly Mark[] marks = new Mark[2];
    readonly PointRules rules = new PointRules();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Make()
    {
        here = new GameObject("Pointing").AddComponent<Pointing>();
        DontDestroyOnLoad(here.gameObject);
    }

    void Awake()
    {
        Transform canvas = Paper.Screen("Pointed at", 4).transform;
        canvas.SetParent(transform, false);
        Sprite glow = Glow();
        for (int i = 0; i < marks.Length; i++)
        {
            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(transform, false);
            (light.type, light.color, light.range, light.shadows, light.enabled) = (LightType.Point, Warm, Wide, LightShadows.None, false);
            Image halo = Paper.Block("Halo", canvas, Vector2.zero, Vector2.one, Color.clear);
            (halo.sprite, halo.enabled) = (glow, false);
            marks[i] = new Mark { Light = light, Halo = halo };
        }
    }

    // Round and without an edge.
    static Sprite Glow()
    {
        const int Size = 64;
        var picture = new Texture2D(Size, Size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color32[Size * Size];
        for (int i = 0; i < pixels.Length; i++)
        {
            float off = new Vector2(i % Size - Size / 2f + 0.5f, i / Size - Size / 2f + 0.5f).magnitude / (Size / 2f), much = Mathf.Clamp01(1f - off);
            pixels[i] = new Color32(255, 255, 255, (byte)(255f * much * much));
        }
        picture.SetPixels32(pixels);
        picture.Apply(false, true);
        return Sprite.Create(picture, new Rect(0f, 0f, Size, Size), Vector2.one / 2f);
    }

    // The other one points, on another computer.
    public static void Hear(Vector3 place) => here.Show(1, place);

    void Show(int who, Vector3 place)
    {
        (marks[who].Place, marks[who].Age) = (place, 0f);
        marks[who].Light.transform.position = place;
        Mixer.Here.Play("Cutlery", place, 0.4f).pitch = 1.5f;
    }

    void Update()
    {
        rules.Pass(Time.deltaTime);
        NetStage stage = NetStage.Now;
        if (stage != null && stage.Me.HasControl && Keys.Down(Do.Point)) Point(stage);
    }

    void Point(NetStage stage)
    {
        Transform eye = stage.Me.Eye;
        if (!Physics.Raycast(eye.position, eye.forward, out RaycastHit hit, Far, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || !rules.Try()) return;
        Vector3 place = hit.point + hit.normal * OffWall;
        Show(0, place);
        if (NetPlayer.Mine != null) NetPlayer.Mine.PointRpc(place, stage.Scene);
        if (stage.Partner.enabled) stage.Partner.Glance(place);
    }

    void LateUpdate()
    {
        NetStage stage = NetStage.Now;
        foreach (Mark mark in marks)
        {
            mark.Age += Time.deltaTime;
            float strong = stage == null ? 0f : PointRules.Strength(mark.Age);
            mark.Light.enabled = mark.Halo.enabled = strong > 0f;
            if (strong <= 0f) continue;
            mark.Light.intensity = Bright * strong;
            Camera view = stage.View;
            bool isIn = PointRules.Find(view.transform.InverseTransformPoint(mark.Place), view.fieldOfView, view.aspect, out Vector2 at);
            // Your own light is enough when you look somewhere else.
            mark.Halo.enabled = isIn || mark != marks[0];
            mark.Halo.rectTransform.anchoredPosition = at;
            mark.Halo.rectTransform.sizeDelta = Vector2.one * (isIn ? 46f : 130f);
            mark.Halo.color = new Color(Warm.r, Warm.g, Warm.b, strong * (isIn ? 0.4f : 0.8f));
        }
    }
}
