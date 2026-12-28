using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

// The kettle in the witch room. Ritual says what is in it, everything here follows from that, so every computer shows the same.
public class Kettle : MonoBehaviour, IUsable
{
    const int Puffs = 16, Clouds = 26;
    // Seconds that a thing flies, and how high it goes over the rim. A moment later the kettle answers.
    const float Flies = 0.6f, Arc = 0.38f, Answers = 0.12f;
    // Where it leaves the hand, seen from the feet.
    const float HandHigh = 1.25f, Before = 0.35f;
    // Seconds that the answer is to be seen: the cloud, and the black that lies on the brew after a bang.
    const float CloudLasts = 2.6f, BlackLasts = 2.2f;
    // Degrees a second: of the first who stirs, and of everybody more. How fast the ladle goes back when nobody does.
    const float Alone = 115f, More = 55f, Back = 70f;
    // How soon the colour changes.
    const float Soon = 2.6f;
    static readonly int Strength = Shader.PropertyToID("_Strength"), Colour = Shader.PropertyToID("_Color"), Thick = Shader.PropertyToID("_Thick");

    static readonly KettleBrew.Look
        Cold = new KettleBrew.Look { Deep = new Color(0.005f, 0.006f, 0.004f), Pale = new Color(0.018f, 0.02f, 0.011f), Glow = 0f, Lamp = 0.25f },
        Lit = new KettleBrew.Look { Deep = new Color(0.006f, 0.022f, 0.02f), Pale = new Color(0.03f, 0.11f, 0.095f), Glow = 0.45f, Lamp = 1.1f },
        Burnt = new KettleBrew.Look { Deep = new Color(0.002f, 0.002f, 0.002f), Pale = new Color(0.02f, 0.016f, 0.014f), Glow = 0f, Lamp = 0.2f },
        Done = new KettleBrew.Look { Deep = new Color(0.22f, 0.42f, 0.3f), Pale = new Color(0.42f, 0.85f, 0.5f), Glow = 1f, Lamp = 3.2f };
    static readonly Color Embers = new Color(1f, 0.36f, 0.12f), Ghost = new Color(0.3f, 0.95f, 0.75f), Soot = new Color(0.006f, 0.005f, 0.005f);

    public static Kettle Now { get; private set; }

    public Transform Ladle;
    public Transform[] Flames;
    public GameObject SootMarks;
    public Light Lamp;
    public Material Steam;
    public Ingredient[] Shelf;

    readonly Matrix4x4[] puffs = new Matrix4x4[Puffs], clouds = new Matrix4x4[Clouds];
    readonly float[] strengths = new float[Puffs], cloudStrengths = new float[Clouds];
    MaterialPropertyBlock block, cloudBlock;
    KettleBrew brew;
    Mesh sheet;
    Room room;
    KettleBrew.Look look;
    // The last throw that this computer knows of, and how long ago that was.
    int seen;
    bool isKnown, wasReady;
    float thrown = 99f, burns;
    GameObject flying;
    Vector3 from;
    Quaternion turns;
    float rest, turned, speed, boil, splashed = 9f;
    Vector3 hit;

    public string Prompt => Ritual.Now.KettlePrompt;
    public bool IsHeld => Ritual.Now.MayStir;
    public void Use(Player player) => Ritual.Now.UseKettle();
    public void LetGo(Player player) => Ritual.Now.Rest();
    public Transform ShelfOf(Good good) => Shelf.First(i => i.What == good).transform;

    // What an ingredient makes of the brew.
    static KettleBrew.Look LookOf(Good good) => good switch
    {
        Good.Salt => Of(new Color(0.5f, 0.54f, 0.6f), 0.3f),
        Good.ToadSweat => Of(new Color(0.09f, 0.75f, 0.03f), 0.9f),
        Good.ColdMoon => Of(new Color(0.03f, 0.22f, 0.95f), 1f),
        Good.WidowsBlush => Of(new Color(0.95f, 0.04f, 0.34f), 0.9f),
        Good.Nightshade => Of(new Color(0.26f, 0.05f, 0.62f), 0.9f),
        Good.Thistle => Of(new Color(0.78f, 0.5f, 0.05f), 0.8f),
        Good.Knuckles => Of(new Color(0.6f, 0.42f, 0.24f), 0.5f),
        Good.Tail => Of(new Color(0.66f, 0.05f, 0.02f), 0.8f),
        _ => Lit,
    };

    static KettleBrew.Look Of(Color pale, float glow) => new KettleBrew.Look { Deep = pale * 0.16f, Pale = pale, Glow = glow, Lamp = 2.4f };

    void Awake()
    {
        (Now, room, brew, block, cloudBlock, look, rest) = (this, GetComponentInParent<Room>(), new KettleBrew(), new MaterialPropertyBlock(), new MaterialPropertyBlock(), Cold, Ladle.localEulerAngles.y);
        sheet = new Mesh { name = "Steam", vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(-0.5f, 0.5f), new Vector3(0.5f, 0.5f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }, triangles = new[] { 0, 2, 1, 1, 2, 3 } };
    }

    void OnDestroy()
    {
        if (Now == this) Now = null;
        brew.Gone();
        Destroy(sheet);
    }

    // Every frame.
    public void Show(RitualState now, int stirrers)
    {
        // Whoever comes in later did not see it go, and after a new evening the count begins again.
        if (isKnown && now.Throws == seen + 1) Fling(now);
        (seen, isKnown) = (now.Throws, true);

        const float answers = Flies + Answers;
        float before = thrown;
        thrown += Time.deltaTime;
        if (flying != null) Fly(now);
        bool isIn = thrown >= answers, isBlack = isIn && !now.WasRight && thrown < answers + BlackLasts, isFire = now.Last == Good.SoulWick;
        if (before < Flies && thrown >= Flies && !isFire) Splash();
        if (before < answers && isIn) Answer(now, isFire);

        burns = Mathf.MoveTowards(burns, (now.IsLit || now.HasBrew) && isIn ? 1f : 0f, Time.deltaTime * 1.4f);
        if (SootMarks.activeSelf != (now.IsSooty && isIn)) SootMarks.SetActive(now.IsSooty && isIn);

        speed = Mathf.Lerp(speed, stirrers == 0 ? 0f : Alone + More * (stirrers - 1), 1f - Mathf.Exp(-3f * Time.deltaTime));
        turned = Mathf.Repeat(turned + speed * Time.deltaTime, 360f);
        // Out of the way of whatever is thrown next.
        if (stirrers == 0) turned = Mathf.MoveTowardsAngle(turned, 0f, Back * Time.deltaTime);
        Ladle.localRotation = Quaternion.Euler(0f, rest + turned, 0f);

        // Until it is in, everything stays as it was.
        if (isIn) look = KettleBrew.Look.Between(look, isBlack ? Burnt : Wanted(now), 1f - Mathf.Exp(-(isBlack ? 9f : Soon) * Time.deltaTime));
        bool isReady = now.HasBrew && isIn;
        // Ready, it lies still.
        if (isIn) boil = Mathf.MoveTowards(boil, isReady ? 0.04f : isBlack ? 1f : now.IsLit ? 0.3f + 0.1f * now.Step + 0.2f * now.Stirred : 0.12f, (isBlack ? 3f : 0.5f) * Time.deltaTime);
        splashed += Time.deltaTime;
        if (isReady && !wasReady && room.IsShown) Mixer.Here.Play("Kettle is done", Ladle.position, 0.9f);
        wasReady = isReady;
        if (!room.IsShown) return;
        Glow(isBlack && !Settings.FewFlashes.IsOn ? Mathf.Exp(-7f * (thrown - answers)) : 0f);
        Burn();
        Sound(isReady);
        brew.Show(look, boil, Mathf.Clamp01(speed / (Alone + 3f * More)), turned * Mathf.Deg2Rad, splashed, hit);
        brew.Draw(transform.localToWorldMatrix, TripSkins.Now.Clay);
        Smoke();
        if (isIn && thrown < answers + CloudLasts) Cloud(thrown - answers, now.WasRight);
    }

    // Lit, the colour of what went in last; stirred, on its way to what it will be.
    static KettleBrew.Look Wanted(RitualState now)
    {
        if (now.HasBrew) return Done;
        return now.IsLit ? KettleBrew.Look.Between(LookOf(KettleRules.Tastes(now.Recipe, now.Step)), Done, now.Stirred * 0.35f) : Cold;
    }

    // ---- What was thrown ----

    void Fling(RitualState now)
    {
        if (flying != null) Destroy(flying);
        thrown = 0f;
        Vector3 feet = transform.InverseTransformPoint(Crew.Now.Bodies[now.LastBy].transform.position), toMe = new Vector3(-feet.x, 0f, -feet.z).normalized;
        from = feet + toMe * Before + Vector3.up * HandHigh;
        turns = Quaternion.LookRotation(-toMe);
        flying = Instantiate(Bags.Now.Models[(int)now.Last], transform);
        House.Mark(flying.transform, NightRing.Ritual);
        // The Soul wick goes below the iron, everything else in it, on the side of whoever threw it.
        hit = now.Last == Good.SoulWick ? -toMe * 0.2f + Vector3.up * 0.09f : -toMe * 0.13f + Vector3.up * KettleBrew.High;
    }

    void Fly(RitualState now)
    {
        if (thrown >= Flies)
        {
            Destroy(flying);
            flying = null;
            return;
        }
        float part = thrown / Flies, arc = now.Last == Good.SoulWick ? 0f : Arc;
        flying.transform.SetLocalPositionAndRotation(Vector3.Lerp(from, hit, part) + Vector3.up * (arc * 4f * part * (1f - part)), turns * Quaternion.Euler(-250f * part, 0f, 50f * part));
        if (flying.activeSelf != room.IsShown) flying.SetActive(room.IsShown);
    }

    void Splash()
    {
        splashed = 0f;
        if (room.IsShown) Mixer.Here.Play("Kettle swallows", transform.TransformPoint(hit), 1f);
    }

    void Answer(RitualState now, bool isFire)
    {
        if (!now.WasRight) splashed = 0f;
        if (!room.IsShown) return;
        AudioSource said = Mixer.Here.Play(isFire ? "Kettle lights" : now.WasRight ? "Kettle likes" : "Kettle bang", Ladle.position, 1f);
        // Higher with every step.
        if (now.WasRight && !isFire) said.pitch = 0.8f + 0.09f * (now.HasBrew ? KettleRules.Steps : now.Step);
    }

    // ---- Light and fire ----

    // Bang: from 1 to 0 after something wrong, one flash out of the kettle.
    void Glow(float bang)
    {
        float own = look.Glow / Done.Glow, flare = Settings.FewFlashes.IsOn ? 0f : 0.8f * Mathf.Exp(-3f * splashed) * Mathf.Clamp01(splashed * 8f);
        Color shine = look.Pale / Mathf.Max(look.Pale.r, look.Pale.g, look.Pale.b);
        // A lamp that has to be there for what burns below it too.
        Lamp.color = Color.Lerp(Color.Lerp(Embers, Ghost, burns), shine, Mathf.Clamp01(own * 3f));
        Lamp.color = Color.Lerp(Lamp.color, Embers, bang);
        Lamp.intensity = look.Lamp * (0.88f + 0.12f * Mathf.Sin(Time.time * 1.1f) + 0.12f * (Mathf.PerlinNoise(Time.time * 2.4f, 7f) - 0.5f)) + flare * own + 7f * bang;
    }

    void Burn()
    {
        for (int i = 0; i < Flames.Length; i++)
        {
            if (Flames[i].gameObject.activeSelf != burns > 0f) Flames[i].gameObject.SetActive(burns > 0f);
            float lick = Mathf.PerlinNoise(Time.time * 3.2f, i * 5f), wide = burns * (1.15f - 0.3f * lick);
            Flames[i].localScale = new Vector3(wide, burns * (0.55f + 0.7f * lick), wide);
            Flames[i].localRotation = Quaternion.Euler(Mathf.PerlinNoise(Time.time * 1.7f, i) * 26f - 13f, i * 77f, Mathf.PerlinNoise(Time.time * 1.7f, i * 2f) * 26f - 13f);
        }
    }

    void Sound(bool isReady)
    {
        // The scene of the return begins with silence.
        if (Ritual.Now.State.Plays) return;
        Mixer.Here.Keep("Cauldron", transform, isReady ? 0.15f : 0.25f + 0.45f * boil, 0.9f + 0.25f * speed / (Alone + 3f * More));
        if (isReady) Mixer.Here.Keep("Seal hums", Ladle, 0.4f, 1.3f);
        if (speed > 5f) Mixer.Here.Keep("Kettle stirs", Ladle, 0.9f * Mathf.Clamp01(speed / Alone), Mathf.Max(0.55f, speed / 180f));
    }

    // ---- Steam ----

    RenderParams Way(MaterialPropertyBlock with, float high) => new RenderParams(Steam) { rendererShaderUserValue = NightRing.Ritual + 1, matProps = with, shadowCastingMode = ShadowCastingMode.Off, worldBounds = new Bounds(transform.position + Vector3.up * high / 2f, new Vector3(3f, high, 3f)) };

    Matrix4x4 Puff(Vector3 place, float size)
    {
        Vector3 at = transform.TransformPoint(place);
        return Matrix4x4.TRS(at, Quaternion.LookRotation(at - Crew.Now.View.transform.position), Vector3.one * size);
    }

    // It wells up in the middle, crawls over the rim and falls down along the outside.
    void Smoke()
    {
        float much = 0.12f + 0.2f * boil + 0.16f * look.Glow;
        for (int i = 0; i < Puffs; i++)
        {
            float part = Mathf.Repeat(Time.time * (0.13f + 0.05f * FilmTrack.Own(i, 1f)) + FilmTrack.Own(i, 2f), 1f), angle = i * 2.4f + 0.5f * part;
            float far = Mathf.Lerp(0.1f, 0.5f, FilmTrack.Rise(part, 0f, 0.55f)) + 0.12f * part, high = 0.7f + 0.17f * Mathf.Sin(Mathf.Clamp01(part / 0.6f) * Mathf.PI) - 0.55f * FilmTrack.Rise(part, 0.5f, 0.6f);
            puffs[i] = Puff(new Vector3(Mathf.Sin(angle) * far, high, Mathf.Cos(angle) * far), Mathf.Lerp(0.22f, 0.55f, part));
            strengths[i] = much * Mathf.Sin(part * Mathf.PI);
        }
        block.SetFloatArray(Strength, strengths);
        block.SetColor(Colour, Color.Lerp(new Color(0.1f, 0.1f, 0.1f), look.Pale, 0.5f) * 0.6f);
        Graphics.RenderMeshInstanced(Way(block, 1.8f), sheet, 0, puffs);
    }

    // The answer. Right: a slim column in the new colour. Wrong: a black ball that bursts to all sides and hangs there. Strong, because the haze fades before whoever looks from close by.
    void Cloud(float since, bool isRight)
    {
        for (int i = 0; i < Clouds; i++)
        {
            float own = FilmTrack.Own(i, 21f), late = isRight ? 0.5f * i / Clouds : 0.05f * own, t = Mathf.Max(0f, since - late), part = Mathf.Clamp01(t / (CloudLasts - 0.5f)), angle = i * 2.4f + (isRight ? 2.2f * part : 0f), out_ = 1f - Mathf.Exp(-(isRight ? 1.1f : 5f) * t);
            float far = isRight ? 0.08f + 0.2f * part : (0.25f + 0.65f * own) * out_, high = isRight ? 0.7f + 1.5f * out_ * (0.25f + own) : 0.72f + (0.05f + 0.95f * FilmTrack.Own(i, 22f)) * out_ + 0.15f * part;
            clouds[i] = Puff(new Vector3(Mathf.Sin(angle) * far, high, Mathf.Cos(angle) * far), isRight ? Mathf.Lerp(0.2f, 0.75f, part) : Mathf.Lerp(0.3f, 1.15f, out_));
            cloudStrengths[i] = Mathf.Clamp01(t * 9f) * (1f - part) * (isRight ? 1.3f : 5f);
        }
        cloudBlock.SetFloatArray(Strength, cloudStrengths);
        cloudBlock.SetColor(Colour, isRight ? look.Pale * 0.8f : Soot);
        cloudBlock.SetFloat(Thick, isRight ? 0.3f : 0.95f);
        Graphics.RenderMeshInstanced(Way(cloudBlock, 4f), sheet, 0, clouds);
    }
}
