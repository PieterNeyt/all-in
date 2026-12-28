using System;
using UnityEngine;
using UnityEngine.Rendering;
using static RitualSceneBeats;
using Object = UnityEngine.Object;

// Him in the circle, joint by joint out of place and back, with the bones, threads and drops in between, and a second one of him that is only a shadow.
public class RitualSceneBody
{
    const int Threads = 3, Rows = 8, Around = 5, Rain = 60;
    // Of the one the measures of Breaks were made for.
    const float TallLeg = 0.9f;
    static readonly Color Bloody = new Color(0.16f, 0.004f, 0.006f), Dark = new Color(0.004f, 0.003f, 0.005f);

    // A joint with its place in the model, and the bones that show when it is out.
    class Joint
    {
        public Break Break;
        public Transform On;
        public Vector3 Rest;
        public float Thick;
        public GameObject[] Bones;
    }

    readonly TripDouble body, shade;
    readonly Transform stage;
    readonly Face face;
    readonly Joint[] joints;
    readonly Transform[] spine = Array.Empty<Transform>();
    readonly Stance stance = new Stance(), shadeStance = new Stance();
    readonly RopeMesh threads;
    readonly bool isGory;
    readonly float size;
    readonly Vector3 rest;
    readonly Matrix4x4[] rain = new Matrix4x4[Rain];

    public Vector3 Chest => Vector3.Lerp(body.Body.position, body.Head.position, 0.72f);
    // Where his eyes would be if his head stood right: for whoever looks out of them.
    public Vector3 Sees => body.Body.TransformPoint(rest) + body.Body.up * 0.2f + body.Body.forward * 0.08f;
    public Vector3 Eyes => body.Head.TransformPoint(0f, 0.17f, 0.08f);

    public RitualSceneBody(int who, Transform stage, GameObject bones)
    {
        (this.stage, isGory) = (stage, Settings.Gore.IsOn);
        (body, shade) = (Make(who), Make(who));
        foreach (MeshRenderer part in body.Root.GetComponentsInChildren<MeshRenderer>(true)) part.shadowCastingMode = ShadowCastingMode.Off;
        foreach (MeshRenderer part in shade.Root.GetComponentsInChildren<MeshRenderer>(true))
        {
            if (part.shadowCastingMode == ShadowCastingMode.Off) part.enabled = false;
            else part.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
        }
        face = body.Root.AddComponent<Face>();
        face.Find();
        Walker walker = body.Walker;
        size = (walker.Legs[0].Lower.localPosition.magnitude + walker.Legs[0].End.localPosition.magnitude) / TallLeg;
        rest = body.Head.localPosition;
        joints = Array.ConvertAll(Breaks, one => Of(one, bones.transform));
        if (isGory) spine = MakeSpine(bones.transform);
        threads = MakeThreads();
    }

    TripDouble Make(int who)
    {
        var one = new TripDouble((Speaker)who);
        one.Root.transform.SetParent(stage, false);
        return one;
    }

    Joint Of(Break one, Transform bones)
    {
        Transform on = Array.Find(body.Root.GetComponentsInChildren<Transform>(), t => t.name == one.Joint);
        bool isHead = on == body.Head;
        float thick = isHead ? 0.055f : Mathf.Clamp(on.GetComponent<MeshFilter>().sharedMesh.bounds.extents.x * 0.7f, 0.026f, 0.065f);
        var joint = new Joint { Break = one, On = on, Rest = on.localPosition, Thick = thick, Bones = Array.Empty<GameObject>() };
        if (!isGory) return joint;
        // The end that came out of its socket, the socket it came out of, and raw flesh around both.
        Quaternion away = Quaternion.FromToRotation(Vector3.down, one.Off);
        joint.Bones = new[]
        {
            Bone(bones, "Knob", on, Vector3.zero, isHead ? Quaternion.Euler(180f, 0f, 0f) : Quaternion.identity, thick), Bone(bones, "Stump", on, Vector3.zero, isHead ? Quaternion.Euler(180f, 0f, 0f) : Quaternion.identity, thick),
            Bone(bones, "Socket", on.parent, on.localPosition, away, thick), Bone(bones, "Stump", on.parent, on.localPosition, away * Quaternion.Euler(180f, 0f, 0f), thick),
        };
        return joint;
    }

    // Made for a limb of 5 cm to the outside.
    static GameObject Bone(Transform bones, string name, Transform on, Vector3 at, Quaternion turn, float thick)
    {
        GameObject bone = Object.Instantiate(bones.Find(name).gameObject, on);
        bone.transform.SetLocalPositionAndRotation(at, turn);
        bone.transform.localScale = Vector3.one * (thick / 0.05f / on.lossyScale.x);
        bone.SetActive(false);
        return bone;
    }

    Transform[] MakeSpine(Transform bones)
    {
        var all = new Transform[RitualSceneBeats.Bones];
        for (int i = 0; i < all.Length; i++) all[i] = Bone(bones, "Vertebra", body.Body, Vector3.zero, Quaternion.identity, 0.05f * Mathf.Lerp(1f, size, 0.6f)).transform;
        return all;
    }

    RopeMesh MakeThreads()
    {
        var cords = new (int, int, Color)[joints.Length * Threads];
        // One of three is only darkness, and without gore all of them are.
        for (int i = 0; i < cords.Length; i++) cords[i] = (Rows, Around, isGory && i % Threads > 0 ? Bloody : Dark);
        var made = new RopeMesh(cords, new Bounds(Vector3.up, Vector3.one * 5f));
        var on = new GameObject("Threads").transform;
        on.SetParent(stage, false);
        on.gameObject.AddComponent<MeshFilter>().sharedMesh = made.Mesh;
        MeshRenderer look = on.gameObject.AddComponent<MeshRenderer>();
        (look.sharedMaterial, look.shadowCastingMode) = (TripSkins.Now.Clay, ShadowCastingMode.Off);
        return made;
    }

    public void Show(float t)
    {
        foreach (Joint joint in joints) joint.On.localPosition = joint.Rest;
        RitualScenePoses.Real(stance, body.Walker, stage, t);
        stance.Put(body.Walker);
        RitualScenePoses.Shade(shadeStance, shade.Walker, stage, t);
        shadeStance.Put(shade.Walker);
        foreach (Joint joint in joints) Bend(joint, t);
        ShowSpine(t);
        Pull(t);
        Look(t);
    }

    void Bend(Joint joint, float t)
    {
        float much = joint.Break.At(t);
        joint.On.localPosition = joint.Rest + joint.Break.Off * (size * much);
        // What hangs out of place never hangs still.
        float alive = 3f * much * Mathf.Sin(t * 2.3f + joint.Break.Out * 5f);
        joint.On.localRotation *= Quaternion.Euler(joint.Break.Twist * much + new Vector3(alive + joint.Break.Shiver(t), 0f, alive * 0.6f));
        foreach (GameObject bone in joint.Bones) bone.SetActive(much > 0.03f);
    }

    void ShowSpine(float t)
    {
        float back = Girth.Back(body.Walker), neck = body.Head.localPosition.y;
        for (int i = 0; i < spine.Length; i++)
        {
            float much = SpineAt(i, t), side = i % 2 == 0 ? 1f : -1f;
            spine[i].gameObject.SetActive(much > 0.03f);
            spine[i].SetLocalPositionAndRotation(new Vector3(0.022f * side * much, neck * (0.14f + 0.135f * i), 0.05f - back - 0.11f * size * much), Quaternion.Euler(-14f * much, 9f * side * much, 13f * side * much));
        }
    }

    // From the socket to what came out of it: thinner the further, and they hang through.
    void Pull(float t)
    {
        for (int i = 0; i < threads.Cords.Length; i++)
        {
            RopeMesh.Cord cord = threads.Cords[i];
            Joint joint = joints[i / Threads];
            float angle = (i % Threads + FilmTrack.Own(i, 3f) * 0.6f) / Threads * 2f * Mathf.PI, wide = joint.Thick * 0.75f;
            Vector3 ring = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (wide / joint.On.lossyScale.x);
            Vector3 from = stage.InverseTransformPoint(joint.On.parent.TransformPoint(joint.Rest + ring * joint.On.localScale.x)), to = stage.InverseTransformPoint(joint.On.TransformPoint(ring));
            float gap = joint.Break.At(t) > 0.03f ? Vector3.Distance(from, to) : 0f, thick = 0.0065f * Mathf.Clamp01(gap / 0.03f) / (1f + 4f * gap);
            for (int r = 0; r < Rows; r++)
            {
                float u = r / (Rows - 1f), middle = 4f * u * (1f - u);
                float wave = Mathf.Sin(t * 1.6f + i * 1.3f) * 0.05f;
                cord.Path[r] = Vector3.Lerp(from, to, u) + new Vector3(wave, -0.22f, wave * 0.6f) * (gap * middle);
                // Something slides down along each of them.
                cord.Wide[r] = thick * (1.5f - middle + 0.9f * Mathf.Exp(-Mathf.Pow((u - Mathf.Repeat(t * 0.3f + FilmTrack.Own(i, 5f), 1f)) * 6f, 2f)));
            }
        }
        threads.Show();
    }

    static readonly float[] Mouth = { 0f, 0.1f, Lifts, 0.14f, Up, 0.6f, Held, 0.45f, Heals, 0.8f, Neck, 0.7f, Slams, 0.16f, Gasps, 0.16f, Gasped, 1f, Sits, 0.55f, Stands, 0.1f };
    // Of the lids: in the air they come half open, with nobody behind them.
    static readonly float[] Lids = { 5.4f, 1f, 6.4f, 0.42f, Neck, 0.42f, Slams, 1f, RitualSceneBeats.Eyes, 1f, RitualSceneBeats.Eyes + 0.1f, 0f, Crouches, 0f, Crouches + 0.12f, 1f, Crouches + 0.26f, 0.05f };

    void Look(float t)
    {
        bool isDead = t < RitualSceneBeats.Eyes;
        face.Show(FilmTrack.At(Mouth, t), t > Gasps && t < Sits ? 0.35f : 0f, isDead ? 0.2f : 1f - 0.7f * FilmTrack.Rise(t, Sits, 1f), isDead ? new Vector2(6f, 34f) : new Vector2(8f * Mathf.Sin(t * 9f), 0f), FilmTrack.At(Lids, t));
    }

    // Drops leave every joint, hang in the air around him, and go back in with the bone.
    public void Rains(Camera view, float t)
    {
        if (!isGory || t < Breaks[0].Out || t >= Slams) return;
        for (int i = 0; i < Rain; i++)
        {
            Joint joint = joints[i % joints.Length];
            float born = joint.Break.Out + 0.25f * FilmTrack.Own(i, 2f), since = t - born, back = Mathf.Clamp01((t - joint.Break.Back + 0.1f) / 0.12f), thick = Mathf.Lerp(0.35f, 1.3f, Mathf.Pow(FilmTrack.Own(i, 4f), 2f));
            Vector3 way = new Vector3(FilmTrack.Own(i, 7f) - 0.5f, FilmTrack.Own(i, 8f) - 0.35f, FilmTrack.Own(i, 9f) - 0.5f).normalized;
            Vector3 out_ = way * (Mathf.Lerp(0.12f, 0.6f, FilmTrack.Own(i, 11f)) * (1f - Mathf.Exp(-2.5f * since))) + Vector3.up * (0.02f * Mathf.Sin(t * 1.4f + i));
            Vector3 home = joint.On.parent.TransformPoint(joint.Rest);
            rain[i] = since <= 0f || back >= 1f ? Matrix4x4.zero : Matrix4x4.TRS(home + out_ * (1f - back * back), Quaternion.FromToRotation(Vector3.up, back > 0f ? way : Vector3.up), new Vector3(1f, 1f + 2f * back, 1f) * thick);
        }
        Graphics.RenderMeshInstanced(new RenderParams(TripGore.Now.Blood) { rendererShaderUserValue = NightRing.Ritual + 1, camera = view, shadowCastingMode = ShadowCastingMode.Off, worldBounds = new Bounds(stage.position + Vector3.up, Vector3.one * 5f) }, TripGore.Now.Drop, 0, rain);
    }

    public void ShowHead(bool isShown) => body.ShowHead(isShown);

    public void Gone()
    {
        Object.Destroy(threads.Mesh);
        body.Gone();
        shade.Gone();
    }
}
