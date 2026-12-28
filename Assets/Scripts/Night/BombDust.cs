using UnityEngine;
using UnityEngine.Rendering;

// The dust that jumps off the bomb when something lands on it: out to all sides, thin, and gone.
public class BombDust
{
    const int Count = 14;
    const float Lasts = 1.3f, Thick = 0.75f;
    static readonly int Strength = Shader.PropertyToID("_Strength");

    readonly Transform[] puffs = new Transform[Count];
    readonly MeshRenderer[] looks = new MeshRenderer[Count];
    readonly float[] ages = new float[Count];
    readonly Vector3[] ways = new Vector3[Count];
    readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
    readonly Transform on;
    readonly Material haze;
    readonly Mesh square;

    public BombDust(Transform on)
    {
        this.on = on;
        haze = new Material(Shader.Find("All In/Haze")) { name = "Bomb dust" };
        haze.SetColor("_Color", new Color(0.2f, 0.165f, 0.12f));
        haze.SetFloat("_Thick", 0.5f);
        square = new Mesh
        {
            name = "Bomb dust", vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) },
            uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, triangles = new[] { 0, 2, 1, 0, 3, 2 },
        };
        for (int i = 0; i < Count; i++)
        {
            puffs[i] = new GameObject("Bomb dust").transform;
            puffs[i].SetParent(on, false);
            puffs[i].gameObject.AddComponent<MeshFilter>().sharedMesh = square;
            looks[i] = puffs[i].gameObject.AddComponent<MeshRenderer>();
            (looks[i].sharedMaterial, looks[i].shadowCastingMode) = (haze, ShadowCastingMode.Off);
            ages[i] = Lasts;
            puffs[i].gameObject.SetActive(false);
        }
    }

    public void Forget()
    {
        Object.Destroy(haze);
        Object.Destroy(square);
    }

    // Around the edge of the door it all stands on.
    public void Burst(int some, int seed)
    {
        for (int i = 0; i < some; i++)
        {
            float a = (i + Random.value * 0.6f) * 2f * Mathf.PI / some + seed;
            Vector3 way = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            ages[i] = 0f;
            puffs[i].localPosition = new Vector3(way.x * 0.6f, Random.Range(0.2f, 0.45f), way.z * 0.36f);
            ways[i] = way * Random.Range(0.35f, 0.75f) + Vector3.up * Random.Range(0.05f, 0.3f);
            puffs[i].gameObject.SetActive(true);
        }
    }

    public void Show(float delta)
    {
        for (int i = 0; i < Count; i++)
        {
            if (ages[i] >= Lasts) continue;
            ages[i] += delta;
            float t = ages[i] / Lasts;
            if (t >= 1f)
            {
                puffs[i].gameObject.SetActive(false);
                continue;
            }
            // Fast at first, then it hangs.
            puffs[i].localPosition += ways[i] * (delta * 2.4f * (1f - t) * (1f - t));
            puffs[i].rotation = Crew.Now.View.transform.rotation;
            puffs[i].localScale = Vector3.one * Mathf.Lerp(0.14f, 0.6f, Mathf.Sqrt(t));
            block.SetFloat(Strength, Thick * Mathf.Min(1f, t * 12f) * (1f - t) * (1f - t));
            looks[i].SetPropertyBlock(block);
        }
    }
}
