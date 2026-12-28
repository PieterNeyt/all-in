using UnityEngine;
using UnityEngine.Rendering;

// The kettle in the witch room. Ritual says what is in it, everything here follows from that, so every computer shows the same.
public class Kettle : MonoBehaviour, IUsable
{
    const int Puffs = 16;
    // Seconds that a thing flies, and how high it goes over the rim.
    const float Flies = 0.6f, Arc = 0.38f;
    // Degrees a second: of the first who stirs, and of everybody more. How fast the ladle goes back when nobody does.
    const float Alone = 115f, More = 55f, Back = 70f;
    // How soon the colour changes, and how loud a splash is.
    const float Soon = 1.6f;
    static readonly int Strength = Shader.PropertyToID("_Strength"), Colour = Shader.PropertyToID("_Color");

    // By how many things are in it, then stirred and ready.
    static readonly KettleBrew.Look[] Looks =
    {
        new KettleBrew.Look { Deep = new Color(0.005f, 0.006f, 0.004f), Pale = new Color(0.018f, 0.02f, 0.011f), Glow = 0f, Lamp = 0.25f },
        new KettleBrew.Look { Deep = new Color(0.008f, 0.045f, 0.01f), Pale = new Color(0.05f, 0.22f, 0.035f), Glow = 0.6f, Lamp = 0.9f },
        new KettleBrew.Look { Deep = new Color(0.035f, 0.008f, 0.07f), Pale = new Color(0.2f, 0.05f, 0.34f), Glow = 0.8f, Lamp = 1.2f },
        new KettleBrew.Look { Deep = new Color(0.03f, 0.022f, 0.06f), Pale = new Color(0.17f, 0.16f, 0.26f), Glow = 0.9f, Lamp = 1.4f },
        new KettleBrew.Look { Deep = new Color(0.22f, 0.42f, 0.3f), Pale = new Color(0.7f, 0.95f, 0.72f), Glow = 1.5f, Lamp = 4f },
    };
    static readonly Color Embers = new Color(1f, 0.36f, 0.12f);

    public static Kettle Now { get; private set; }

    public Transform Ladle;
    // On the rim, in the order in which they go in.
    public Transform[] Things;
    public Light Lamp;
    public Material Steam;

    readonly Matrix4x4[] puffs = new Matrix4x4[Puffs];
    readonly float[] strengths = new float[Puffs];
    MaterialPropertyBlock block;
    KettleBrew brew;
    Mesh sheet;
    Room room;
    (Vector3 at, Quaternion turn)[] rests;
    // How long ago each was thrown.
    float[] ages;
    KettleBrew.Look look;
    int seen;
    float rest, turned, speed, boil, splashed = 9f;
    Vector3 hit;
    bool wasReady;

    public string Prompt => Ritual.Now.KettlePrompt;
    public bool IsHeld => Ritual.Now.MayStir;
    public void Use(Player player) => Ritual.Now.UseKettle();
    public void LetGo(Player player) => Ritual.Now.Rest();

    void Awake()
    {
        (Now, room, brew, block, look, rest) = (this, GetComponentInParent<Room>(), new KettleBrew(), new MaterialPropertyBlock(), Looks[0], Ladle.localEulerAngles.y);
        (rests, ages) = (System.Array.ConvertAll(Things, t => (t.localPosition, t.localRotation)), new float[Things.Length]);
        sheet = new Mesh { name = "Steam", vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }, triangles = new[] { 0, 2, 1, 1, 2, 3 } };
    }

    void OnDestroy()
    {
        if (Now == this) Now = null;
        brew.Gone();
        Destroy(sheet);
    }

    // Every frame: how many things are in it, how far it is stirred from 0 to 1, and by how many.
    public void Show(int thrown, float stirred, int stirrers, bool isReady)
    {
        // More than one at once: whoever comes in later did not see them go.
        for (int i = 0; i < ages.Length; i++) ages[i] = i >= thrown ? 0f : i >= seen && thrown > seen + 1 ? Flies : ages[i];
        seen = thrown;
        int landed = 0;
        for (int i = 0; i < thrown; i++)
        {
            float before = ages[i];
            ages[i] += Time.deltaTime;
            if (before < Flies && ages[i] >= Flies) Splash(i);
            if (ages[i] >= Flies) landed++;
        }
        for (int i = 0; i < Things.Length; i++) Fly(i, thrown);

        speed = Mathf.Lerp(speed, stirrers == 0 ? 0f : Alone + More * (stirrers - 1), 1f - Mathf.Exp(-3f * Time.deltaTime));
        turned = Mathf.Repeat(turned + speed * Time.deltaTime, 360f);
        // Out of the way of whatever is thrown next.
        if (stirrers == 0) turned = Mathf.MoveTowardsAngle(turned, 0f, Back * Time.deltaTime);
        Ladle.localRotation = Quaternion.Euler(0f, rest + turned, 0f);

        KettleBrew.Look wanted = isReady ? Looks[4] : landed == Things.Length ? KettleBrew.Look.Between(Looks[3], Looks[4], stirred * 0.75f) : Looks[landed];
        look = KettleBrew.Look.Between(look, wanted, 1f - Mathf.Exp(-Soon * Time.deltaTime));
        // Ready, it lies still.
        boil = Mathf.MoveTowards(boil, isReady ? 0.04f : 0.2f + 0.15f * landed + 0.3f * stirred, 0.5f * Time.deltaTime);
        splashed += Time.deltaTime;
        if (isReady && !wasReady && room.IsShown) Mixer.Here.Play("Kettle is done", Ladle.position, 0.9f);
        wasReady = isReady;
        if (!room.IsShown) return;
        Glow();
        Sound(isReady);
        float whirl = Mathf.Clamp01(speed / (Alone + 3f * More));
        brew.Show(look, boil, whirl, turned * Mathf.Deg2Rad, splashed, hit);
        brew.Draw(transform.localToWorldMatrix, TripSkins.Now.Clay);
        Smoke();
    }

    void Splash(int thing)
    {
        (splashed, hit) = (0f, Landing(thing));
        if (room.IsShown) Mixer.Here.Play("Kettle swallows", transform.TransformPoint(hit), 1f).pitch = 0.75f + 0.12f * thing;
    }

    static Vector3 Landing(int thing) => new Vector3(0.09f * (thing - 1), KettleBrew.High, 0.05f);

    // On the rim until it is thrown; before the first one nothing is there yet.
    void Fly(int i, int thrown)
    {
        bool isThere = thrown > 0 && ages[i] < Flies;
        if (Things[i].gameObject.activeSelf != isThere) Things[i].gameObject.SetActive(isThere);
        if (!isThere) return;
        float part = ages[i] / Flies;
        Things[i].localPosition = Vector3.Lerp(rests[i].at, Landing(i), part) + Vector3.up * (Arc * 4f * part * (1f - part));
        Things[i].localRotation = Quaternion.Euler(200f * part, 260f * part, 0f) * rests[i].turn;
    }

    void Glow()
    {
        // A lamp that has to be there for the embers too, so red when there is nothing in it.
        float own = look.Glow / Looks[4].Glow, flare = Settings.FewFlashes.IsOn ? 0f : 0.6f * Mathf.Exp(-3f * splashed) * Mathf.Clamp01(splashed * 8f);
        Color shine = look.Pale / Mathf.Max(look.Pale.r, look.Pale.g, look.Pale.b);
        Lamp.color = Color.Lerp(Embers, shine, Mathf.Clamp01(own * 3f));
        Lamp.intensity = look.Lamp * (0.88f + 0.12f * Mathf.Sin(Time.time * 1.1f) + 0.12f * (Mathf.PerlinNoise(Time.time * 2.4f, 7f) - 0.5f)) + flare;
    }

    void Sound(bool isReady)
    {
        // The scene of the return begins with silence.
        if (Ritual.Now.State.Plays) return;
        Mixer.Here.Keep("Cauldron", transform, isReady ? 0.15f : 0.25f + 0.45f * boil, 0.9f + 0.25f * speed / (Alone + 3f * More));
        if (isReady) Mixer.Here.Keep("Seal hums", Ladle, 0.4f, 1.3f);
        if (speed > 5f) Mixer.Here.Keep("Kettle stirs", Ladle, 0.9f * Mathf.Clamp01(speed / Alone), Mathf.Max(0.55f, speed / 180f));
    }

    // It wells up in the middle, crawls over the rim and falls down along the outside.
    void Smoke()
    {
        Vector3 eye = Crew.Now.View.transform.position;
        float much = 0.12f + 0.2f * boil + 0.16f * look.Glow;
        for (int i = 0; i < Puffs; i++)
        {
            float part = Mathf.Repeat(Time.time * (0.13f + 0.05f * FilmTrack.Own(i, 1f)) + FilmTrack.Own(i, 2f), 1f), angle = i * 2.4f + 0.5f * part;
            float far = Mathf.Lerp(0.1f, 0.5f, FilmTrack.Rise(part, 0f, 0.55f)) + 0.12f * part, high = 0.7f + 0.17f * Mathf.Sin(Mathf.Clamp01(part / 0.6f) * Mathf.PI) - 0.55f * FilmTrack.Rise(part, 0.5f, 0.6f);
            Vector3 at = transform.TransformPoint(new Vector3(Mathf.Sin(angle) * far, high, Mathf.Cos(angle) * far));
            puffs[i] = Matrix4x4.TRS(at, Quaternion.LookRotation(at - eye), Vector3.one * Mathf.Lerp(0.22f, 0.55f, part));
            strengths[i] = much * Mathf.Sin(part * Mathf.PI);
        }
        block.SetFloatArray(Strength, strengths);
        block.SetColor(Colour, Color.Lerp(new Color(0.1f, 0.1f, 0.1f), look.Pale, 0.5f) * 0.6f);
        Graphics.RenderMeshInstanced(new RenderParams(Steam) { rendererShaderUserValue = NightRing.Ritual + 1, matProps = block, shadowCastingMode = ShadowCastingMode.Off, worldBounds = new Bounds(transform.position + Vector3.up * 0.6f, Vector3.one * 2.5f) }, sheet, 0, puffs);
    }
}
