using UnityEngine;

// How the soul holds itself, as poses of Gerald at a moment. Nothing in here remembers anything. In the space of the window that he was made for, see SoulPlace.InWindow.
public static class SoulActs
{
    static readonly Vector3 Shoulder = SoulPlace.GeraldHips + new Vector3(0f, 0.44f, 0f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static float Ease(float from, float to, float t) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, t));

    static GeraldHand At(int place, Vector3 at, GeraldTouch with, Vector3 fingers, Vector3 palm, float open, Vector3 elbow, float haste = 0.7f) =>
        new GeraldHand { Place = place, At = at, With = with, Fingers = fingers.normalized, Palm = palm, Open = open, Elbow = elbow, Haste = haste };

    // Around a bar of the cage; it goes along when the bars are drawn apart.
    static GeraldHand OnBar(float side, float degrees, float high, float open)
    {
        Vector3 at = SoulPlace.InWindow(SoulPlace.On(side * degrees, high));
        return At(1300 + Mathf.RoundToInt(high * 20f), at, GeraldTouch.Fist, V(-side * 0.15f, 0.4f, 0.9f), V(-side, 0.05f, 0f), open, V(side, -0.7f, -0.3f));
    }

    static GeraldPose Floats(float t) => new GeraldPose
    {
        Lean = 3f + 2f * Mathf.Sin(t * 0.41f), Roll = 2.5f * Mathf.Sin(t * 0.29f), Turn = 4f * Mathf.Sin(t * 0.23f), Shift = V(0.02f * Mathf.Sin(t * 0.47f), 0.025f * Mathf.Sin(t * 0.8f), 0.01f * Mathf.Sin(t * 0.37f)),
        Slump = 0.12f, Follows = 0.9f, Breath = 0.5f, Lamp = 1f, Haste = 0.62f, Tilt = 7f * Mathf.Sin(t * 0.31f),
    };

    // In the cage. Eye is of whoever is nearest. Hunger is how much of its patience is gone, off how wrong what it says now is, pull how hard they pull, and apart how far the front bars are drawn aside, in degrees.
    public static GeraldPose Caged(float t, Vector3 eye, float hunger, float off, float pull, float apart)
    {
        GeraldPose p = Floats(t);
        p.Looks = eye;
        float barAt = SoulPlace.BarAt(0) + apart;
        // Every now and then a hand comes out between the bars, palm up.
        float turn = Mathf.Repeat(t, 13f), begs = Ease(3f, 3.4f, turn) * (1f - Ease(7.6f, 8f, turn)) * (hunger < 0.5f ? 1f : 0f);
        p.Left = OnBar(-1f, barAt + 30f, 0.86f, 0.18f + 0.2f * Mathf.Max(0f, Mathf.Sin(t * 0.6f)));
        if (begs > 0.5f)
        {
            Vector3 way = Vector3.ClampMagnitude(eye - Shoulder, 0.52f);
            float calls = 0.5f + 0.5f * Mathf.Sin(t * 2.6f);
            p.Right = At(1360, Shoulder + V(0.1f, -0.16f + 0.02f * calls, 0f) + V(way.x * 0.55f, 0f, Mathf.Max(0.36f, way.z * 0.95f)), GeraldTouch.Palm, V(0.05f, 0.1f + 0.35f * calls, 0.9f), V(0f, 1f, -0.25f), 1f - 0.45f * calls, V(0.8f, -0.8f, -0.2f), 0.55f);
        }
        else p.Right = OnBar(1f, barAt, 1.02f, 0.2f);
        (p.Brows, p.Lids) = (0.7f, 0.08f);

        // It comes closer to the bars, does not blink any more, and its fingers cannot keep still.
        float drums = Mathf.Max(0f, Mathf.Sin(t * 9f)) * Mathf.Max(0f, Mathf.Sin(t * 0.9f));
        p.Shift += V(0f, 0f, 0.07f * hunger);
        p.Left.Open += 0.4f * hunger * drums;
        (p.IsStaring, p.Brows, p.Lids) = (hunger > 0.2f, Mathf.Lerp(p.Brows, -0.8f, hunger), Mathf.Lerp(p.Lids, -0.2f, hunger));
        // Short bursts in which it shakes the cage.
        float shakes = Ease(0.75f, 1f, hunger) * Ease(0.55f, 0.8f, Mathf.Sin(t * 0.77f));
        p.Shift += V(0.012f * Mathf.Sin(t * 31f), 0f, 0.025f * Mathf.Sin(t * 27f)) * shakes;
        p.Nod = 5f * shakes * Mathf.Sin(t * 25f);

        // The head goes on turning after a neck would have stopped.
        p.Tilt = Mathf.Lerp(p.Tilt, 27f, off);
        (p.IsStaring, p.Lids) = (p.IsStaring || off > 0.5f, Mathf.Lerp(p.Lids, -0.28f, off));

        if (pull <= 0.5f) return p;
        // Both hands flat outwards, the head back, and it breathes for the first time.
        float strains = 0.5f + 0.5f * Mathf.Sin(t * 5.1f);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            GeraldHand hand = OnBar(side, barAt, 0.93f, 0.05f);
            hand.Place = 1390;
            if (i == 0) p.Left = hand;
            else p.Right = hand;
        }
        (p.Lean, p.Slump, p.Breath, p.IsStaring, p.Lids, p.Brows) = (-3f - 3f * strains, 0f, 2.2f, true, -0.3f, 0.2f);
        (p.Tilt, p.Nod, p.Haste) = (3f * Mathf.Sin(t * 1.3f), -9f - 4f * strains, 1.2f);
        return p;
    }

    // Out of the cage: it unfolds, and then looks at all of them, one after the other, for a little too long.
    public static GeraldPose Freed(float t, float since, Vector3 eye)
    {
        GeraldPose p = Floats(t);
        float wide = Ease(0.25f, 1.5f, since), calm = Ease(2.6f, 3.6f, since);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            Vector3 at = Shoulder + V(side * Mathf.Lerp(0.3f, 0.66f, wide), Mathf.Lerp(-0.1f, 0.2f - 0.45f * calm, wide), Mathf.Lerp(0.3f, 0.06f + 0.12f * calm, wide));
            GeraldHand hand = At(1400, at, GeraldTouch.Palm, V(side * 0.9f, 0.45f - 0.8f * calm, 0.25f), V(0f, 0.2f, 1f), 1f, V(side * 0.4f, -0.8f, -0.4f), 0.8f);
            if (i == 0) p.Left = hand;
            else p.Right = hand;
        }
        float back = Ease(0.3f, 1.2f, since) * (1f - Ease(2f, 2.7f, since));
        (p.Lean, p.Slump, p.Nod, p.Looks, p.IsStaring) = (-13f * back + 3f, -0.2f, -24f * back, eye, true);
        (p.Lids, p.Brows, p.Breath, p.Tilt, p.Haste) = (Mathf.Lerp(0.75f * back, -0.25f, calm), 0.4f - 0.9f * calm, 1.6f, 18f * calm, 1f);
        return p;
    }

    // On its way. Back is how far it has turned round to whoever follows, and dives from 0 to 1: with both arms ahead into his body. The way it flies is up out of its hips.
    public static GeraldPose Flies(float t, Vector3 eye, float back, float dives)
    {
        GeraldPose p = Floats(t);
        p.Roll *= 2f;
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f, beats = Mathf.Sin(t * 1.9f + i * 1.1f);
            // Along its sides, a little away from them.
            Vector3 at = Shoulder + V(side * (0.3f + 0.05f * beats), -0.42f + 0.05f * beats, -0.12f), fingers = V(side * 0.35f, -0.9f, -0.2f), palm = V(-side * 0.2f, 0f, 1f);
            int place = 1410;
            if (back > 0.5f && i == 1)
            {
                float calls = 0.5f + 0.5f * Mathf.Sin(t * 4.2f);
                (place, at, fingers, palm) = (1411, Shoulder + V(0.2f, 0.02f, 0.44f), V(-0.1f, 0.5f + 0.4f * calls, 0.6f), V(0f, 0.7f, -0.5f));
            }
            if (dives > 0.02f) (place, at, fingers, palm) = (1412, Shoulder + V(side * 0.12f, 0.53f, 0.12f), V(-side * 0.1f, 1f, 0.12f), V(0f, -0.1f, 1f));
            GeraldHand hand = At(place, at, GeraldTouch.Palm, fingers, palm, place == 1411 ? 0.6f : 0.9f, V(side * 0.8f, -0.3f, -0.5f), 0.9f);
            if (i == 0) p.Left = hand;
            else p.Right = hand;
        }
        (p.Lean, p.Slump, p.Follows) = (-6f, 0f, 1f);
        p.Looks = back > 0.5f ? eye : Shoulder + V(0f, 3f, 2.2f);
        (p.IsStaring, p.Lids, p.Brows, p.Tilt, p.Haste) = (true, back > 0.5f ? -0.2f : 0.1f, 0.3f - 1.1f * back, 22f * back, 1f);
        return p;
    }
}
