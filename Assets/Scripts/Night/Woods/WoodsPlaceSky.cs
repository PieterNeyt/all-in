using UnityEngine;

// The light of the woods: the moon is an eye. It is shut in the silence, and when it opens you see for the first time where you are.
public class WoodsPlaceSky : WoodsPart
{
    // Towards the moon, and half of how large it is, in degrees.
    public static readonly Vector3 MoonWay = new Vector3(0.05f, 0.42f, 1f).normalized;
    const float MoonHalf = 11.5f;
    // Seconds that it takes to open, and how far it stands open before that.
    const float Opens = 2.6f, Slit = 0.045f;
    // Metres with shadows. And of the mist: how thick, and how high it lies.
    const float Shadowed = 28f, Thick = 0.04f, MistHigh = 14f;
    // While the eye is as good as shut nobody sees a shadow. In this mist a corner may be so much further off than in the castle.
    const float NoShadow = 0.06f, Rough = 2f;
    // How far the eye looks aside in its own half size, how fast it jumps, and how much it stays behind when you walk.
    const float Aside = 0.4f, Jumps = 4.5f, Behind = 0.16f;

    static readonly int MoonId = Shader.PropertyToID("_WoodsMoon"), EyeId = Shader.PropertyToID("_WoodsMoonEye"), LightId = Shader.PropertyToID("_WoodsMoonLight");
    // As light, not as on a screen.
    static readonly Color Moonlight = new Color(1f, 0.175f, 0.083f), Above = new Color(0.05f, 0.02f, 0.02f), Around = new Color(0.03f, 0.011f, 0.011f), Below = new Color(0.012f, 0.004f, 0.004f), Mist = new Color(0.05f, 0.008f, 0.006f), Glow = new Color(0.75f, 0.1f, 0.045f);

    public Light Moon, Follower;
    public Material Sky;

    FinaleAir before;
    Material skyBefore;
    Vector2 gaze, wanted;
    float roughBefore, untilLook, blink, pupil, sore, lastX;

    public override void Show(WoodsMoment now)
    {
        Camera view = Crew.Now.View;
        Air air = House.Now.Air;
        if (before == null)
        {
            (before, skyBefore) = (new FinaleAir(view, air), RenderSettings.skybox);
            before.Enter(Moon);
            Moon.enabled = Follower.enabled = true;
            (roughBefore, QualitySettings.meshLodThreshold) = (QualitySettings.meshLodThreshold, Rough);
            (RenderSettings.skybox, view.clearFlags) = (Sky, CameraClearFlags.Skybox);
            (gaze, wanted, pupil, sore, lastX) = (Vector2.zero, Vector2.zero, 0.2f, 0f, now.Eye.x);
        }

        float open = Open(now), light = Mathf.Lerp(0.03f, 1f, open) * (now.Stage == WoodsStage.Chase ? 1.35f : 1f);
        Look(now);
        Shader.SetGlobalVector(MoonId, new Vector4(MoonWay.x, MoonWay.y, MoonWay.z, Mathf.Tan(MoonHalf * Mathf.Deg2Rad)));
        Shader.SetGlobalVector(EyeId, new Vector4(gaze.x, gaze.y, open, pupil));
        Shader.SetGlobalVector(LightId, new Vector4(Glow.r * light, Glow.g * light, Glow.b * light, sore));
        (Moon.color, Moon.intensity) = (Moonlight.gamma, 2.7f * light);
        Moon.shadows = open < NoShadow ? LightShadows.None : LightShadows.Soft;
        Follower.transform.localPosition = now.Eye + Vector3.up * 0.7f;
        Follower.intensity = Mathf.Lerp(0.12f, 1f, open);
        before.Set(1f, 0f, Shadowed, (Above * light).gamma, (Around * light).gamma, (Below * light).gamma, (Mist * light).gamma, Thick, 0f, MistHigh);
        // The mist takes its glow from the moon and not from itself.
        air.Glow = (Glow * light).gamma;
        air.Set();
    }

    public override void Leave()
    {
        if (before == null) return;
        before.Leave();
        Moon.enabled = Follower.enabled = false;
        RenderSettings.skybox = skyBefore;
        QualitySettings.meshLodThreshold = roughBefore;
        before = null;
    }

    float Open(WoodsMoment now)
    {
        if (now.Stage == WoodsStage.Throat) return 0f;
        if (now.Stage == WoodsStage.Silence) return Mathf.Lerp(Slit, 1f, Mathf.SmoothStep(0f, 1f, (now.Since - WoodsTimes.FirstBreath) / Opens));
        // Now and then it blinks, and for that long it is dark. Not in the hush: then it stares.
        if (now.Stage == WoodsStage.Hush) { blink = 0f; return 1f; }
        blink = Mathf.Repeat(blink + now.Delta, 19f);
        return 1f - now.Calm * Lid(blink - 18.6f);
    }

    // A quick fall and rise around 0.
    static float Lid(float t) => Mathf.Exp(-t * t * 90f);

    void Look(WoodsMoment now)
    {
        bool isChase = now.Stage == WoodsStage.Chase, isStill = now.Stage == WoodsStage.Hush;
        pupil = Mathf.MoveTowards(pupil, isStill ? 0.08f : isChase ? 0.36f : 0.2f, now.Delta * (isStill ? 0.9f : 0.12f));
        sore = Mathf.MoveTowards(sore, isChase ? 1f : 0.25f, now.Delta * 0.4f);
        // Mostly at you, sometimes at one of the others.
        if ((untilLook -= now.Delta) < 0f)
        {
            untilLook = isStill || isChase ? 0.3f : Random.Range(0.9f, 3.4f);
            wanted = Random.insideUnitCircle * 0.05f;
            int other = Crew.Now.Playing[Random.Range(0, Crew.Now.Playing.Count)];
            if (!isStill && !isChase && other != Crew.Now.Me && Woods.Now.PlaceOf(other) >= 0)
            {
                Vector3 to = WoodsPlaceGuests.At(other) - now.Eye;
                wanted = new Vector2(Mathf.Clamp(to.x * 0.12f, -Aside, Aside), Mathf.Clamp(-Mathf.Abs(to.z) * 0.03f, -Aside, 0f));
            }
        }
        // It comes after you, a little late.
        gaze.x = Mathf.Clamp(gaze.x - (now.Eye.x - lastX) * Behind, -Aside, Aside);
        lastX = now.Eye.x;
        gaze = Vector2.MoveTowards(gaze, wanted, now.Delta * Mathf.Min(Jumps, 0.25f + 9f * Vector2.Distance(gaze, wanted)));
    }
}
