using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// A friend of the trip bursts: shreds, limbs and eyes fly off, blood on the floor, in the air and on your eyes. Everything follows from the time since.
public class ZipBurst
{
    const int Drops = 150, Sheets = 9, Splats = 11;
    const float Falls = 9.8f, Slows = 2.2f, Lens = 0.1f;
    static readonly int Grown = Shader.PropertyToID("_Grown"), Lift = Shader.PropertyToID("_Lift"), Amount = Shader.PropertyToID("_Amount");

    struct Piece
    {
        public Transform Part;
        public Vector3 From, Speed, Axis;
        public Quaternion Turn;
        public float Spin;
    }

    struct Fly
    {
        public Vector3 From, Speed;
        public float Size, Lands;
    }

    readonly List<Piece> pieces = new List<Piece>();
    readonly Fly[] drops = new Fly[Drops];
    readonly Matrix4x4[] flying = new Matrix4x4[Drops], landed = new Matrix4x4[Drops];
    readonly MaterialPropertyBlock air = new MaterialPropertyBlock(), pool = new MaterialPropertyBlock(), sheet = new MaterialPropertyBlock(), splat = new MaterialPropertyBlock(), runs = new MaterialPropertyBlock();
    readonly Vector3 heart, toYou;
    readonly float floor;

    // Always the same number between 0 and 1 for the same one.
    static float Own(int i, float seed) => Mathf.Repeat(Mathf.Sin(i * 12.9f + seed * 78.2f) * 437.5f, 1f);
    static Vector3 Way(int i, float seed) => new Vector3(Own(i, seed) - 0.5f, Own(i, seed + 1f) - 0.5f, Own(i, seed + 2f) - 0.5f).normalized;

    // The skin of this friend with blood on it, on one joint for each shred.
    public static Transform[] Dress(TripDouble who, bool isWhole)
    {
        TripGore.Body body = TripGore.Now.Bodies[(int)who.Who];
        Transform root = who.Root.transform;
        float neck = TripSkins.Now.Suits[(int)who.Who].Bones[1].y;
        var bones = new Transform[body.Middles.Length];
        for (int i = 0; i < bones.Length; i++)
        {
            bones[i] = new GameObject("Shred").transform;
            bones[i].SetParent(body.Middles[i].y > neck ? who.Head : who.Body, false);
            bones[i].SetPositionAndRotation(root.TransformPoint(body.Middles[i]), root.rotation);
        }
        if (!isWhole) Skin(root, body.Cloth, TripSkins.Now.Clay, bones, ShadowCastingMode.On);
        SkinnedMeshRenderer wet = Skin(root, body.Wet, TripGore.Now.Blood, bones, ShadowCastingMode.Off);
        // Less than the skin is thick, or the lining shines through.
        var block = new MaterialPropertyBlock();
        block.SetFloat(Lift, 0.001f);
        wet.SetPropertyBlock(block);
        return bones;
    }

    static SkinnedMeshRenderer Skin(Transform root, Mesh mesh, Material material, Transform[] bones, ShadowCastingMode shadow)
    {
        var skin = new GameObject("Torn").AddComponent<SkinnedMeshRenderer>();
        skin.transform.SetParent(root, false);
        (skin.sharedMesh, skin.sharedMaterial, skin.bones, skin.rootBone, skin.localBounds, skin.shadowCastingMode) = (mesh, material, bones, root, new Bounds(Vector3.up, Vector3.one * 8f), shadow);
        return skin;
    }

    // Bones are his shreds, made while he stood as in the model.
    public ZipBurst(TripDouble who, Transform[] bones, Vector3 toYou)
    {
        this.toYou = toYou;
        (heart, floor) = (Vector3.Lerp(who.Body.position, who.Head.position, 0.6f), who.Root.transform.position.y);
        foreach (Transform bone in bones) Loose(bone, 1f);
        foreach (Walker.Limb limb in who.Walker.Arms) Loose(limb.Upper, 0.9f);
        foreach (Walker.Limb limb in who.Walker.Legs) Loose(limb.Upper, 0.55f);
        // Eyes, hair, and whatever he has on.
        foreach (Transform joint in new[] { who.Head, who.Body })
            foreach (Transform part in joint)
                if (part != who.Head && !pieces.Exists(p => p.Part == part) && part.GetComponentInChildren<MeshRenderer>() is MeshRenderer seen && seen.enabled) Loose(part, 0.8f);
        for (int i = 0; i < Drops; i++)
        {
            Vector3 speed = (Way(i, 3f) + toYou * 0.55f + Vector3.up * 0.45f) * Mathf.Lerp(1.2f, 5.5f, Own(i, 7f)), from = heart + Way(i, 9f) * 0.16f;
            drops[i] = new Fly { From = from, Speed = speed, Size = Mathf.Lerp(0.5f, 2.6f, Mathf.Pow(Own(i, 13f), 3f)), Lands = (speed.y + Mathf.Sqrt(speed.y * speed.y + 2f * Falls * Mathf.Max(0.05f, from.y - floor))) / Falls };
        }
        splat.SetFloat(Lift, 0f);
        runs.SetFloat(Lift, 0f);
    }

    void Loose(Transform part, float fast)
    {
        int i = pieces.Count;
        Vector3 away = (part.position - heart).normalized;
        pieces.Add(new Piece { Part = part, From = part.position, Turn = part.rotation, Speed = (away + Way(i, 1f) * 0.5f + toYou * 0.35f + Vector3.up * 0.4f) * (fast * Mathf.Lerp(3.5f, 8f, Own(i, 5f))), Axis = Way(i, 6f), Spin = Mathf.Lerp(200f, 900f, Own(i, 8f)) });
    }

    public void Show(Camera view, float since)
    {
        float slid = (1f - Mathf.Exp(-Slows * since)) / Slows;
        foreach (Piece piece in pieces)
        {
            Vector3 at = piece.From + piece.Speed * slid + Vector3.down * (Falls / 2f * since * since);
            at.y = Mathf.Max(at.y, floor + 0.03f);
            piece.Part.SetPositionAndRotation(at, Quaternion.AngleAxis(piece.Spin * slid, piece.Axis) * piece.Turn);
        }
        Rain(view, since);
        Spray(view, since);
        Eyes(view, since);
    }

    RenderParams Look(Camera view, MaterialPropertyBlock block) => new RenderParams(TripGore.Now.Blood) { camera = view, matProps = block, shadowCastingMode = ShadowCastingMode.Off, worldBounds = new Bounds(heart, Vector3.one * 12f) };

    // Each drop is a drop until it lies.
    void Rain(Camera view, float since)
    {
        for (int i = 0; i < Drops; i++)
        {
            Fly drop = drops[i];
            float t = Mathf.Min(since, drop.Lands);
            Vector3 at = drop.From + drop.Speed * t + Vector3.down * (Falls / 2f * t * t), speed = drop.Speed + Vector3.down * (Falls * t);
            bool isDown = since >= drop.Lands;
            flying[i] = isDown ? Matrix4x4.zero : Matrix4x4.TRS(at, Quaternion.FromToRotation(Vector3.down, speed), new Vector3(1f, 1f + 0.35f * speed.magnitude, 1f) * drop.Size);
            float wide = drop.Size * 0.24f * (1f - Mathf.Exp(-30f * (since - drop.Lands)));
            landed[i] = !isDown ? Matrix4x4.zero : Matrix4x4.TRS(new Vector3(at.x, floor + 0.004f, at.z), Quaternion.Euler(0f, 360f * Own(i, 2f), 0f), new Vector3(wide, 1f, wide));
        }
        RenderParams look = Look(view, air);
        Graphics.RenderMeshInstanced(look, TripGore.Now.Drop, 0, flying);
        Graphics.RenderMeshInstanced(look, TripGore.Now.Splat, 0, landed);
        pool.SetFloat(Grown, 1f - Mathf.Exp(-2.5f * since));
        Graphics.RenderMesh(Look(view, pool), TripGore.Now.Pool, 0, Matrix4x4.TRS(new Vector3(heart.x, floor + 0.006f, heart.z), Quaternion.identity, new Vector3(1.3f, 1f, 1.3f)));
    }

    // Sheets of it in the air, that tear while they come at you.
    void Spray(Camera view, float since)
    {
        const float lasts = 0.42f;
        if (since > lasts) return;
        float t = since / lasts;
        for (int i = 0; i < Sheets; i++)
        {
            Vector3 way = (Way(i, 20f) * 0.8f + toYou).normalized, at = heart + way * (Mathf.Lerp(0.6f, 1.5f, Own(i, 21f)) * Mathf.Sqrt(t)) + Vector3.down * (t * t * 0.25f);
            sheet.SetFloat(Amount, 1f - t * t);
            Graphics.RenderMesh(Look(view, sheet), TripGore.Now.Splat, 0, Matrix4x4.TRS(at, Quaternion.LookRotation(Way(i, 25f), view.transform.position - at), new Vector3(1f, 1f, 1.5f) * Mathf.Lerp(0.25f, 1.5f, Mathf.Sqrt(t))));
        }
    }

    // On your eyes: splats that slide, and what runs down from above. The middle stays free for who comes out.
    void Eyes(Camera view, float since)
    {
        const float hits = 0.07f;
        if (since < hits) return;
        Transform eye = view.transform;
        float gone = since - hits, high = Lens * Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad), wide = high * view.aspect;
        Quaternion flat = Quaternion.LookRotation(eye.up, -eye.forward);
        for (int i = 0; i < Splats; i++)
        {
            float late = gone - 0.022f * i, side = i % 2 == 0 ? 1f : -1f, size = high * Mathf.Lerp(0.5f, 2f, Mathf.Pow(Own(i, 31f), 2f));
            if (late <= 0f) continue;
            Vector3 at = eye.position + eye.forward * (Lens + i * 0.0002f) + eye.right * (side * wide * Mathf.Lerp(0.45f, 1f, Own(i, 32f))) + eye.up * (high * Mathf.Lerp(-0.85f, 0.95f, Own(i, 33f)) - high * 0.12f * size / high * (1f - Mathf.Exp(-1.2f * late)));
            float lands = 1f - Mathf.Exp(-45f * late);
            Graphics.RenderMesh(Look(view, splat), TripGore.Now.Splat, 0, Matrix4x4.TRS(at, flat * Quaternion.Euler(0f, 360f * Own(i, 34f), 0f), new Vector3(size, 1f, size) * lands));
        }
        runs.SetFloat(Grown, 0.42f * (1f - Mathf.Exp(-1.1f * gone)));
        Graphics.RenderMesh(Look(view, runs), TripGore.Now.Runs, 0, Matrix4x4.TRS(eye.position + eye.forward * (Lens - 0.004f) + eye.up * (high * 1.04f), Quaternion.LookRotation(-eye.forward, eye.up), Vector3.one * (wide * 1.7f)));
    }
}
