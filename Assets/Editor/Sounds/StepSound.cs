using UnityEditor;
using UnityEngine;
using static SoundKit;

// Steps of the players and the friends, out of recorded shoes (Recorded, all CC0, see Recorded/LICENCES.md). Heel and toe are in the recording. Nothing in it is a tone, or a step has a note.
public static class StepSound
{
    // As loud on every floor. A sole is heard better than a dull boot, so those are set lower.
    const float Loud = 0.06f;

    [MenuItem("Hotel/Night/Step sounds")]
    static void Again() => Debug.Log(Make("all"));

    public static string Make(params string[] again)
    {
        var batch = new Batch(again);
        void Floor(string name, float size, float length, float echo, float wet, System.Action<float[], int> lay, int count = 8) => batch.Even(name, count, Loud * size, i =>
        {
            float[] sound = Empty(length);
            lay(sound, i);
            return InRoom(sound, length, echo, wet);
        });

        Floor("Step wood", 1.35f, 0.4f, 0.4f, 0.03f, (s, i) => { Lay(s, 0f, "Boot wood", i, 1f, 5000f, 1f); Lay(s, 0f, "Boot stone", i, 0.9f, 2200f, 0.7f, 0.12f); Rustle(s, i); });
        Floor("Step stone", 0.9f, 0.4f, 0.5f, 0.04f, (s, i) => { Lay(s, 0f, "Boot stone", i, 0.94f, 5200f, 1f); Lay(s, 0f, "Boot wood", i, 0.9f, 240f, 0.15f); Rustle(s, i); });
        Floor("Step carpet", 1.1f, 0.36f, 0.3f, 0.01f, (s, i) => { Lay(s, 0f, "Boot soft", i, 0.95f, 900f, 1f); Lay(s, 0.015f, "Scuff", i, 0.7f, 1500f, 0.16f); Rustle(s, i); });
        Floor("Step tiles", 0.68f, 0.45f, 0.9f, 0.1f, (s, i) => { Lay(s, 0f, "Boot stone", i, 1.04f, 9000f, 1f); Lay(s, 0f, "Boot wood", i, 1f, 200f, 0.08f); Rustle(s, i); });
        Floor("Step water", 0.56f, 0.7f, 0.9f, 0.12f, (s, i) => Wet(s, i, "Splash 7", 0.8f, 0.45f, 0.8f), 4);
        Floor("Step blood", 0.52f, 0.5f, 0.5f, 0.05f, (s, i) => Wet(s, i, "Shoe mud", 0.7f, 0.45f, 0.9f), 4);

        // Whoever runs pushes off with a scrape. Hardly anything low under it, or he stamps.
        Floor("Run wood", 0.9f, 0.36f, 0.4f, 0.03f, (s, i) => { Lay(s, 0f, "Boot running", i, 0.9f, 4000f, 1f); Lay(s, 0f, "Boot wood", i, 0.8f, 700f, 0.18f, 0.2f); });
        Floor("Run stone", 1.11f, 0.36f, 0.5f, 0.04f, (s, i) => { Lay(s, 0f, "Boot stone", i, 0.84f, 4500f, 1f, 0.14f); Lay(s, 0f, "Boot wood", i, 0.8f, 420f, 0.17f, 0.2f); Lay(s, 0.1f, "Scuff", i, 0.9f, 4000f, 0.2f); });
        Floor("Run carpet", 1.5f, 0.34f, 0.3f, 0.01f, (s, i) => { Lay(s, 0f, "Boot soft", i, 0.82f, 800f, 0.8f, 0.2f); Lay(s, 0f, "Boot wood", i, 0.8f, 380f, 0.18f, 0.18f); Lay(s, 0.09f, "Scuff", i, 0.65f, 1400f, 0.2f); });
        Floor("Run tiles", 0.94f, 0.42f, 0.9f, 0.1f, (s, i) => { Lay(s, 0f, "Boot stone", i, 0.92f, 7500f, 1f, 0.14f); Lay(s, 0f, "Boot wood", i, 0.8f, 350f, 0.14f, 0.2f); Lay(s, 0.1f, "Scuff", i, 1f, 6000f, 0.22f); });
        Floor("Run water", 0.5f, 0.7f, 0.9f, 0.12f, (s, i) => Wet(s, i, "Splash 7", 0.68f, 0.5f, 1f), 4);
        Floor("Run blood", 0.5f, 0.5f, 0.5f, 0.05f, (s, i) => Wet(s, i, "Shoe mud", 0.6f, 0.45f, 1f), 4);

        // Low down the foot is put down flat: it wipes over the floor and hardly lands.
        Floor("Creep wood", 1f, 0.36f, 0.4f, 0.03f, (s, i) => { Lay(s, 0f, "Scuff", i, 0.75f, 2000f, 0.7f); Lay(s, 0.06f, "Boot soft", i, 1f, 1200f, 0.6f, 0.18f); });
        Floor("Creep stone", 0.75f, 0.36f, 0.5f, 0.04f, (s, i) => { Lay(s, 0f, "Scuff", i, 0.85f, 3800f, 0.8f); Lay(s, 0.06f, "Boot soft", i, 1.1f, 1500f, 0.4f, 0.16f); });
        Floor("Creep carpet", 1.14f, 0.36f, 0.3f, 0.01f, (s, i) => { Lay(s, 0f, "Scuff", i, 0.6f, 1100f, 0.8f); Lay(s, 0.06f, "Boot soft", i, 0.9f, 600f, 0.6f, 0.18f); });
        Floor("Creep tiles", 0.71f, 0.42f, 0.9f, 0.1f, (s, i) => { Lay(s, 0f, "Scuff", i, 0.9f, 5000f, 0.8f); Lay(s, 0.06f, "Boot soft", i, 1.15f, 1800f, 0.4f, 0.16f); });
        Floor("Creep water", 0.56f, 0.7f, 0.9f, 0.12f, (s, i) => Lay(s, 0f, "Splash 7", 0, 0.6f + 0.06f * i, 1600f, 1f, 0.5f), 4);
        Floor("Creep blood", 0.51f, 0.5f, 0.5f, 0.05f, (s, i) => Lay(s, 0f, "Shoe mud", 0, 0.55f + 0.05f * i, 1500f, 1f, 0.45f), 4);

        // Hell, see WoodsPlaceSetup.Grounds. A crust that breaks and crumbles after, meat that holds the sole, burned bone and rock that ring hollow.
        foreach ((string tread, string shoe, float size, float speed) in new[] { ("Step", "Boot soft", 1f, 1f), ("Run", "Boot running", 1.15f, 0.88f), ("Creep", "Scuff", 0.6f, 0.75f) })
        {
            Floor(tread + " ash", 1.05f * size, 0.5f, 0.3f, 0.01f, (s, i) => { Lay(s, 0f, shoe, i, 0.85f * speed, 1300f, 0.9f); Crumbs(s, i, "Paper crushed", 0.6f * speed, 1.5f); });
            Floor(tread + " flesh", 0.8f * size, 0.6f, 0.4f, 0.03f, (s, i) =>
            {
                Lay(s, 0f, shoe, i, 0.75f * speed, 700f, 0.7f);
                Lay(s, 0.01f, new[] { "Slime 2", "Slime 3", "Slime 9" }[i % 3], 0, speed * R(0.75f, 1.05f), 3500f, 0.9f, 0.3f);
                // It lets go of the sole.
                Lay(s, R(0.17f, 0.24f), i % 2 == 0 ? "Mud 2" : "Shoe mud", 0, speed * R(1.1f, 1.4f), 2600f, 1.1f, 0.22f);
            });
            Floor(tread + " bone", 0.95f * size, 0.5f, 0.6f, 0.06f, (s, i) => { Lay(s, 0f, shoe == "Scuff" ? shoe : "Boot stone", i, 1.15f * speed, 5000f, 0.8f); Lay(s, 0f, "Boot wood", i, 0.7f * speed, 500f, 0.35f); Crumbs(s, i, "Wet break 7", 1.5f * speed, 0.6f); });
        }
        return batch.Report;
    }

    // Number 0 is a recording that stands alone. Slower is a heavier shoe. Dull: what the floor leaves of the high tones.
    public static void Lay(float[] sound, float at, string shoe, int number, float speed, float dull, float size, float length = 0.34f)
    {
        float[] piece = Empty(length);
        float pace = speed * R(0.97f, 1.03f);
        TurnSound.Lay(piece, 0f, TurnSound.Read(number == 0 ? shoe : $"{shoe} {number}"), 0f, length, _ => pace, t => size * (1f - t * t));
        var above = new Filter();
        int first = (int)(at * Rate);
        for (int i = 0; i < piece.Length && first + i < sound.Length; i++)
        {
            above.Pass(piece[i], dull, 0.7f);
            sound[first + i] += above.Low;
        }
    }

    // Two or three pieces that break off, other ones at every step.
    static void Crumbs(float[] sound, int step, string from, float speed, float size)
    {
        for (int k = 0; k < 2 + step % 2; k++) TurnSound.Snap(sound, 0.02f + 0.07f * k + R(0f, 0.04f), from, (step + 3 * k) % 9, 0.1f, speed * R(0.85f, 1.25f), size * (1f - 0.25f * k));
    }

    // Every fourth step the clothes are heard too.
    static void Rustle(float[] sound, int step)
    {
        if (step % 4 == 0) Lay(sound, 0.03f, "Cloth", step / 4, 1f, 5000f, 0.12f);
    }

    static void Wet(float[] sound, int step, string floor, float speed, float length, float size)
    {
        Lay(sound, 0f, "Boot stone", step, 0.85f, 1400f, 0.6f);
        Lay(sound, 0.01f, floor, 0, speed + 0.05f * step, 7000f, size, length);
    }
}
