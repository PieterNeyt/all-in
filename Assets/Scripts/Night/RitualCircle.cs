using UnityEngine;

// The circle itself: what one does to it, and how it answers. Its candles lean to the dead, and blood creeps to whoever lies in the middle.
public class RitualCircle : MonoBehaviour, IUsable
{
    static readonly int Grown = Shader.PropertyToID("_Grown"), Amount = Shader.PropertyToID("_Amount"), Dry = Shader.PropertyToID("_Dry");

    // Degrees that a candle bends to a body that comes near, to one that lies there, and while he comes back. How near, in metres.
    const float ToNear = 14f, ToLaid = 26f, Most = 38f, Near = 4f;
    // How far the blood is when a body lies there, how fast that goes, and how long it takes to be gone.
    const float Waits = 0.45f, Seeps = 0.25f, Dries = 25f;

    // The middle of its upper side.
    public Transform Top;
    // The foot of every candle, the joint halfway and its flame; and in which ring it stands, 0 is the outermost.
    public Transform[] Candles, Bends, Flames;
    public int[] Rings;
    public Renderer Blood, Stain;
    // Where the stair is heard.
    public Transform Stair;

    Room room;
    MaterialPropertyBlock block;
    float lean, grown, amount;
    // Seen from the circle, because the rooms move around whoever plays.
    Vector3 pull;

    public string Prompt => Ritual.Now.CirclePrompt;
    public void Use(Player player) => Ritual.Now.UseCircle();

    void Awake()
    {
        (room, block) = (GetComponentInParent<Room>(), new MaterialPropertyBlock());
        block.SetFloat(Dry, 1f);
        Stain.SetPropertyBlock(block);
        block.Clear();
    }

    void Update()
    {
        if (!room.IsShown) return;
        RitualState now = Ritual.Now.State;
        bool isLaid = Ritual.Now.Laid() != null;
        Lean(now.Plays, isLaid);
        for (int i = 0; i < Flames.Length; i++) Burn(i, now);
        Bleed(now.Plays ? 1f : isLaid ? Waits : 0f);
        // The scene begins with silence.
        if (now.Plays) return;
        Mixer.Here.Keep("Ritual whispers", Top, 0.1f + 0.5f * lean / Most, 0.9f + 0.2f * grown);
        Mixer.Here.Keep("Stair whispers", Stair, 0.8f);
    }

    void Lean(bool plays, bool isLaid)
    {
        Vector3 to = Vector3.zero;
        float wanted = plays ? Most : isLaid ? ToLaid : 0f, nearest = Near;
        if (wanted == 0f)
            foreach (int body in Crew.Now.Playing)
            {
                if (!Goods.IsBody(Bags.Now.Held(body)) || Crew.Now.At(body).Room != NightRing.Ritual) continue;
                Vector3 there = Top.InverseTransformPoint(Crew.Now.Bodies[body].transform.position);
                if (there.magnitude < nearest) (nearest, to, wanted) = (there.magnitude, there, ToNear);
            }
        lean = Mathf.Lerp(lean, wanted, 1f - Mathf.Exp(-1.6f * Time.deltaTime));
        pull = Vector3.Lerp(pull, to, 1f - Mathf.Exp(-2f * Time.deltaTime));
    }

    void Burn(int i, RitualState now)
    {
        float burns = now.Plays ? RitualScene.Candle(Rings[i], now.Since) : 1f;
        Vector3 way = Vector3.ProjectOnPlane(pull - Top.InverseTransformPoint(Candles[i].position), Vector3.up).normalized, hinge = Vector3.Cross(Vector3.up, way);
        // Never all as far.
        float bends = lean * (0.75f + 0.25f * Mathf.Sin(i * 2.3f));
        Candles[i].localRotation = Quaternion.AngleAxis(bends * 0.35f, hinge);
        Bends[i].localRotation = Quaternion.AngleAxis(bends * 0.65f, hinge);
        float lick = Mathf.PerlinNoise(Time.time * 5f, i * 5f), wide = Mathf.Min(1f, burns * 2f) * (1.05f - lick * 0.15f);
        Flames[i].localScale = new Vector3(wide, burns * (0.8f + lick * 0.45f), wide);
        // Any other flame would stand up straight.
        Flames[i].rotation = Top.rotation * Quaternion.AngleAxis(bends * 1.4f + (lick - 0.5f) * 12f, hinge);
    }

    void Bleed(float wanted)
    {
        if (wanted > 0f)
        {
            amount = 1f;
            grown = Mathf.MoveTowards(grown, wanted, Time.deltaTime * Seeps);
        }
        else
        {
            amount = Mathf.MoveTowards(amount, 0f, Time.deltaTime / Dries);
            if (amount == 0f) grown = 0f;
        }
        Blood.enabled = grown > 0f;
        block.SetFloat(Grown, grown);
        block.SetFloat(Amount, amount);
        Blood.SetPropertyBlock(block);
    }
}
