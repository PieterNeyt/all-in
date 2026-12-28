using UnityEngine;
using UnityEngine.Rendering;

// Thin smoke that goes up from the burner, wider and thinner the higher it is.
public class WeldSmoke
{
    const int Count = 12;
    const float Lasts = 1.7f, Rises = 0.42f, Thick = 1.3f;
    static readonly int Strength = Shader.PropertyToID("_Strength");

    readonly Transform[] puffs = new Transform[Count];
    readonly MeshRenderer[] looks = new MeshRenderer[Count];
    readonly float[] ages = new float[Count];
    readonly Vector3[] ways = new Vector3[Count];
    readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
    readonly Material haze;
    readonly Mesh square;
    float untilNext;

    public WeldSmoke(Transform parent)
    {
        haze = new Material(Shader.Find("All In/Haze")) { name = "Weld smoke" };
        haze.SetColor("_Color", new Color(0.2f, 0.21f, 0.23f));
        haze.SetFloat("_Thick", 0.55f);
        square = new Mesh
        {
            name = "Weld smoke", vertices = new[] { new Vector3(-0.5f, -0.5f), new Vector3(0.5f, -0.5f), new Vector3(0.5f, 0.5f), new Vector3(-0.5f, 0.5f) },
            uv = new[] { Vector2.zero, Vector2.right, Vector2.one, Vector2.up }, triangles = new[] { 0, 2, 1, 0, 3, 2 },
        };
        for (int i = 0; i < Count; i++)
        {
            puffs[i] = new GameObject("Weld smoke").transform;
            puffs[i].SetParent(parent, false);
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

    public void Show(Vector3 from, bool isBurning, float delta)
    {
        untilNext -= delta;
        for (int i = 0; i < Count; i++)
        {
            if (ages[i] >= Lasts)
            {
                if (!isBurning || untilNext > 0f) continue;
                (untilNext, ages[i], puffs[i].position) = (Lasts / Count, 0f, from);
                ways[i] = new Vector3(Random.Range(-0.07f, 0.07f), Rises * Random.Range(0.8f, 1.2f), Random.Range(-0.07f, 0.07f));
                puffs[i].gameObject.SetActive(true);
            }
            ages[i] += delta;
            float t = ages[i] / Lasts;
            if (t >= 1f)
            {
                puffs[i].gameObject.SetActive(false);
                continue;
            }
            puffs[i].position += ways[i] * delta;
            puffs[i].rotation = Crew.Now.View.transform.rotation;
            puffs[i].localScale = Vector3.one * Mathf.Lerp(0.05f, 0.42f, Mathf.Sqrt(t));
            block.SetFloat(Strength, Thick * Mathf.Min(1f, t * 8f) * (1f - t) * (1f - t));
            looks[i].SetPropertyBlock(block);
        }
    }
}
