using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

// The chase: behind everybody the woods fold shut like paper, crease after crease, and every crease burns. Nothing is really moved, see WoodsFold.hlsl; for every pair of eyes it is right behind them.
public class WoodsFold : WoodsPart
{
    // From where to where it comes, when, and never closer to the eye than this.
    const float From = 140f, To = 62f, Ends = 40f, Behind = 3f, BehindHim = 5f;
    // How much of the angle is left when it has to be calm.
    const float LeastTurn = 0.4f;
    const int Most = 140;
    const float Lives = 1.7f, Wide = 26f, Rises = 2.6f, Size = 0.05f;

    // One spark, and the burning edge of a crease as wide as the woods.
    public Mesh Ember, Seam;
    public Material Clay;
    public Light Fire;

    readonly WoodsPaper paper = new WoodsPaper();
    readonly HashSet<Renderer> moved = new HashSet<Renderer>();
    readonly Matrix4x4[] embers = new Matrix4x4[Most];
    readonly (Vector3 at, Vector3 way, float age)[] sparks = new (Vector3, Vector3, float)[Most];
    Renderer[] all;
    float bright;

    void Awake() => bright = Fire.intensity;

    public override void Show(WoodsMoment now)
    {
        if (now.Stage != WoodsStage.Chase)
        {
            if (all != null) Leave();
            return;
        }
        if (all == null) Begin();
        float front = Front(now);
        paper.Send(front, Mathf.Lerp(LeastTurn, 1f, now.Calm), transform.position);
        foreach (Renderer part in all) if (part != null) Follow(part);
        Burn(now);
    }

    public override void Leave()
    {
        WoodsPaper.Open();
        Fire.enabled = false;
        foreach (Renderer part in moved) if (part != null) Unfold(part);
        moved.Clear();
        all = null;
    }

    // Close behind him as long as he is among the trees; when he is through the gate the rest of the woods goes. Never over somebody who still runs there.
    static float Front(WoodsMoment now)
    {
        float man = WoodsChase.At(Mathf.Max(0f, WoodsChase.ManAt(now.Since)), out _).z, last = now.Since < WoodsChase.Comes ? Mathf.Lerp(From, man + BehindHim, now.Since / WoodsChase.Comes) : man + BehindHim;
        float front = Mathf.Lerp(last, To, Mathf.InverseLerp(Ends - 16f, Ends, now.Since));
        if (now.Eye.x > WoodsMap.RimX) front = Mathf.Max(front, now.Eye.z + Behind);
        return front;
    }

    // Everything that stands in the woods, but not what is hell already, and the friends who run in them: whoever is too late is folded in with the trees.
    void Begin()
    {
        IEnumerable<Renderer> friends = Crew.Now.Playing.Where(b => b != Crew.Now.Me && Woods.Now.PlaceOf(b) >= 0).SelectMany(b => Crew.Now.Bodies[b].GetComponentsInChildren<Renderer>(true));
        all = transform.parent.GetComponentsInChildren<Renderer>(true).Where(r => r.GetComponentInParent<WoodsWhole>(true) == null).Concat(friends).Where(r => !r.forceRenderingOff).ToArray();
        for (int i = 0; i < Most; i++) sparks[i].age = Lives * (1f + (float)i / Most);
        Fire.enabled = true;
    }

    void Follow(Renderer part)
    {
        if (moved.Contains(part)) part.ResetBounds();
        Bounds box = part.bounds;
        box.center -= transform.position;
        if (box.max.z <= paper.Crease)
        {
            if (moved.Remove(part)) Unfold(part);
            return;
        }
        moved.Add(part);
        part.forceRenderingOff = box.min.z >= paper.End;
        Bounds folded = paper.Of(box);
        folded.center += transform.position;
        part.bounds = folded;
    }

    static void Unfold(Renderer part)
    {
        part.ResetBounds();
        part.forceRenderingOff = false;
    }

    // Sparks spring from the crease that turns now. The shader folds them along with everything else.
    void Burn(WoodsMoment now)
    {
        float heat = Mathf.Sin(paper.First * Mathf.PI), crease = paper.Crease;
        Fire.transform.localPosition = new Vector3(now.Eye.x * 0.8f, 1.4f, crease + 0.5f);
        Fire.intensity = bright * (0.12f + heat) * (0.8f + 0.2f * now.Calm * Mathf.Sin(now.Since * 23f) * Mathf.Sin(now.Since * 9.1f));
        for (int i = 0; i < Most; i++)
        {
            (Vector3 at, Vector3 way, float age) = sparks[i];
            age += now.Delta;
            if (age > Lives && heat > 0.25f)
            {
                at = new Vector3(now.Eye.x + Random.Range(-Wide, Wide) / 2f, 0.1f, crease + 0.05f);
                way = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(0.4f, 1f) * Rises, Random.Range(-0.3f, 0.8f));
                age = Random.Range(0f, 0.3f);
            }
            at += (way + new Vector3(Mathf.Sin(now.Since * 5f + i), 0f, Mathf.Cos(now.Since * 4f + 2f * i)) * 0.7f) * now.Delta;
            way *= 1f - 0.5f * now.Delta;
            sparks[i] = (at, way, age);
            float left = Mathf.Clamp01(1f - age / Lives);
            embers[i] = Matrix4x4.TRS(transform.position + at, Quaternion.Euler(age * 300f + i * 40f, i * 77f, 0f), Vector3.one * (Size * left * (0.5f + (i % 5) * 0.25f)));
        }
        var look = new RenderParams(Clay) { worldBounds = new Bounds(transform.position + new Vector3(now.Eye.x, 6f, crease), new Vector3(2f * Wide, 24f, 4f * WoodsPaper.Strip)), shadowCastingMode = ShadowCastingMode.Off };
        Graphics.RenderMeshInstanced(look, Ember, 0, embers);
        // Behind it the older creases still smoulder, lower and lower.
        look.worldBounds = new Bounds(transform.position + new Vector3(0f, 6f, crease), new Vector3(2f * WoodsMap.Half, 30f, 6f * WoodsPaper.Strip));
        for (int k = 0; k < 3; k++)
            Graphics.RenderMesh(look, Seam, 0, Matrix4x4.TRS(transform.position + Vector3.forward * (crease + k * WoodsPaper.Strip + 0.02f), Quaternion.identity, new Vector3(1f, Mathf.Max(0.001f, k == 0 ? heat : 0.35f - 0.1f * (k + paper.First)), 1f)));
    }
}
