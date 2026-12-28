using System;
using System.Linq;
using UnityEditor;
using UnityEngine;

// Editor: the muscle at the end of the throat that opens when he gags, and its light. After WoodsFoldSetup. It is small, so it is made with the scene.
public static class WoodsSpewSetup
{
    const string File = Model.Folder + "/Woods gate.asset";
    const int Rows = 40, Columns = 145;
    static readonly Paint Wet = Paint.Of("#94383a", 0.86f, 0.8f).With(Pattern.Meat, "#2a060c", 1f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static WoodsPart[] Add(Transform woods)
    {
        var spit = new GameObject("Spit").AddComponent<WoodsSpew>();
        spit.transform.SetParent(woods, false);
        spit.Throat = woods.GetComponentInChildren<WoodsThroat>(true);
        var flesh = AssetDatabase.LoadAssetAtPath<Material>($"{Model.Folder}/Woods flesh.mat");
        if (flesh == null) throw new InvalidOperationException("There is no wet flesh yet. First run WoodsThroatModel.All().");
        spit.Muscle = new GameObject("Muscle").AddComponent<SkinnedMeshRenderer>();
        spit.Muscle.transform.SetParent(spit.transform, false);
        spit.Muscle.transform.localPosition = V(0f, WoodsSpew.GateHigh, WoodsSpew.Gate);
        (spit.Muscle.sharedMesh, spit.Muscle.sharedMaterial, spit.Muscle.localBounds) = (Muscle(), flesh, new Bounds(Vector3.zero, V(3f, 2.4f, 1.6f)));
        spit.Muscle.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        spit.Glow = Lamp("Behind the muscle", LightType.Point, V(0f, WoodsSpew.GateHigh + 0.05f, WoodsSpew.Gate + 0.55f), "#ff3a1c", 2.6f, 3.5f);
        spit.Spill = Lamp("Out of his mouth", LightType.Spot, V(0f, 1.3f, 1.4f), "#ff5a2c", 45f, 18f);
        (spit.Spill.spotAngle, spit.Spill.innerSpotAngle) = (95f, 40f);
        spit.Leave();
        return new WoodsPart[] { spit };

        Light Lamp(string name, LightType type, Vector3 at, string color, float power, float range)
        {
            var lamp = new GameObject(name).AddComponent<Light>();
            lamp.transform.SetParent(spit.transform, false);
            lamp.transform.localPosition = at;
            ColorUtility.TryParseHtmlString(color, out Color shade);
            (lamp.type, lamp.color, lamp.intensity, lamp.range, lamp.shadows) = (type, shade, power, range, LightShadows.None);
            return lamp;
        }
    }

    // R from the slit (0) to the wall of the throat (1). Shut it bulges towards you in pleats, open it is a ring that is pushed out.
    static Vector3 At(float r, float angle, float open)
    {
        float c = Mathf.Cos(angle), s = Mathf.Sin(angle), wander = Flesh.Noise(V(c * 2f, s * 2f, 3f), 1f), pleat = 0.5f + 0.5f * Mathf.Cos(angle * 15f + 5f * wander + 1.5f * r), lump = Flesh.Noise(V(c * 3f * (r + 0.3f), s * 3f * (r + 0.3f), 8f), 1.6f) - 0.5f;
        // A crooked slit that never shuts all the way: light comes through.
        Vector2 shut = new Vector2(0.17f * c, 0.022f * s + 0.03f * Mathf.Sin(3f * c)), wide = new Vector2(0.74f * c, 0.6f * s), wall = new Vector2(1.3f * c, 0.95f * s);
        Vector2 inner = Vector2.Lerp(shut, wide, open) * (1f + 0.3f * (1f - open) * (pleat - 0.5f)), at = Vector2.Lerp(inner, wall, Mathf.Pow(r, 0.85f));
        float thick = Mathf.Sin(Mathf.PI * Mathf.Pow(r, 0.55f)), near = 1f - r;
        float deep = -Mathf.Lerp(0.34f, 0.16f, open) * thick * (1f + 0.5f * lump) + (0.1f + 0.3f * open) * near * near - 0.075f * (1f - 0.6f * open) * pleat * near * Mathf.Min(1f, r * 7f) - 0.02f * Flesh.Noise(V(c * r * 9f, s * r * 9f, 2f), 1.4f);
        return V(at.x, at.y, deep);
    }

    static (Vector3 point, Vector3 normal) On(float r, float c, float open)
    {
        const float e = 0.003f;
        // Turned so that it looks into the throat.
        float angle = -c * 2f * Mathf.PI;
        Vector3 along = At(Mathf.Min(1f, r + e), angle, open) - At(Mathf.Max(0f, r - e), angle, open), around = At(r, angle - e, open) - At(r, angle + e, open);
        return (At(r, angle, open), Vector3.Cross(along * 100f, around * 100f).normalized);
    }

    static Mesh Muscle()
    {
        var s = new Sculpt();
        s.Sheet(Wet, (r, c) => On(r, c, 0f), Rows, Columns);
        s.Shade(0, (p, n, c) =>
        {
            float far = new Vector2(p.x, p.y * 1.3f).magnitude, rough = Flesh.Noise(p, 9f), fine = Flesh.Noise(p, 27f), groove = Mathf.Clamp01(-n.z);
            c = Color.Lerp(Flesh.Of("#34080f"), c, 0.15f + 0.85f * groove * groove);
            c = Color.Lerp(c, Flesh.Of("#c98a78"), 0.5f * Flesh.Step(0.5f, 0.15f, far) * groove);
            c = Color.Lerp(c, Flesh.Of("#3a1424"), 0.5f * Flesh.Step(0.58f, 0.78f, Flesh.Noise(p + V(3f, 1f, 7f), 2.7f)));
            return c * (0.55f + 0.4f * rough + 0.4f * fine);
        });
        Mesh mesh = s.ToMesh("Muscle");
        Vector3[] points = mesh.vertices, normals = mesh.normals;
        (Vector3 point, Vector3 normal)[] open = Enumerable.Range(0, points.Length).Select(i => On(i / Columns / (Rows - 1f), i % Columns / (Columns - 1f), 1f)).ToArray();
        mesh.AddBlendShapeFrame("Open", 100f, open.Select((o, i) => o.point - points[i]).ToArray(), open.Select((o, i) => o.normal - normals[i]).ToArray(), null);
        AssetDatabase.DeleteAsset(File);
        AssetDatabase.CreateAsset(mesh, File);
        return mesh;
    }
}
