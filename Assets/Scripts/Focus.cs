using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// A game that can say what to do now. Empty when there is nothing to say.
public interface IHinted
{
    string HintNow { get; }
}

// Hold a key: the world goes darker, and everything in this room that can be used glows, also behind furniture. Only on this computer.
// After whatever moves bodies and things, so that the glow is where they are.
[DefaultExecutionOrder(40)]
public class Focus : MonoBehaviour
{
    const float LookEvery = 1f, Comes = 0.25f, Goes = 0.35f, NearRoom = 1.5f, DoorNear = 1f, Behind = 0.4f, OffThing = 0.05f;
    const int VeilQueue = 3900;
    static readonly int Power = Shader.PropertyToID("_Power"), Test = Shader.PropertyToID("_Test"), Strength = Shader.PropertyToID("_FocusStrength"), Dark = Shader.PropertyToID("_FocusDark");
    static float Glows = 1f, Darkens = 0.55f;

    struct Part
    {
        public MeshRenderer Look;
        public Mesh Mesh;
        public int First, Count;
    }

    class Thing
    {
        public Collider Solid;
        public Part[] Parts;
    }

    readonly List<Thing> lit = new List<Thing>();
    readonly Dictionary<Collider, Part[]> known = new Dictionary<Collider, Part[]>();
    Material seen, hidden, veil;
    Mesh ring, screen;
    KeyLine hint;
    Room room;
    string words = "";
    bool isHeld, isFresh;
    float strength, held, untilLook;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Make() => DontDestroyOnLoad(new GameObject("Focus").AddComponent<Focus>().gameObject);

    void Awake()
    {
        var glow = Resources.Load<Shader>("Focus/FocusGlow");
        // What is seen first: nothing glows through something that glows itself.
        (seen, hidden, veil) = (Glow(glow, CompareFunction.LessEqual, 1f, VeilQueue + 1), Glow(glow, CompareFunction.Greater, Behind, VeilQueue + 2), new Material(Resources.Load<Shader>("Focus/FocusVeil")) { renderQueue = VeilQueue });
        ring = Ring();
        screen = new Mesh { name = "Screen", vertices = new[] { new Vector3(-1f, -1f), new Vector3(-1f, 3f), new Vector3(3f, -1f) }, triangles = new[] { 0, 1, 2 } };
        Canvas canvas = Paper.Screen("Focus hint", 5);
        canvas.transform.SetParent(transform, false);
        hint = new KeyLine("Hint", canvas.transform, new Vector2(0f, 190f), 22);
        Tune.Slider("Focus/Glow", () => Glows, v => Glows = v, 0f, 4f);
        Tune.Slider("Focus/Darker", () => Darkens, v => Darkens = v, 0f, 1f);
    }

    public static Material Glow(Shader shader, CompareFunction test, float power, int queue)
    {
        var material = new Material(shader) { renderQueue = queue };
        material.SetFloat(Test, (float)test);
        material.SetFloat(Power, power);
        return material;
    }

    // One metre from the middle to the tube.
    static Mesh Ring()
    {
        const int Around = 32, Sides = 8;
        const float Thick = 0.13f;
        var places = new Vector3[Around * Sides];
        var normals = new Vector3[places.Length];
        var triangles = new List<int>();
        for (int i = 0; i < Around; i++)
            for (int k = 0; k < Sides; k++)
            {
                float a = i * 2f * Mathf.PI / Around, b = k * 2f * Mathf.PI / Sides;
                var way = new Vector3(Mathf.Cos(a), Mathf.Sin(a));
                int at = i * Sides + k, next = (i + 1) % Around * Sides + k, side = i * Sides + (k + 1) % Sides, both = (i + 1) % Around * Sides + (k + 1) % Sides;
                normals[at] = way * Mathf.Cos(b) + Vector3.forward * Mathf.Sin(b);
                places[at] = way + normals[at] * Thick;
                triangles.AddRange(new[] { at, next, both, at, both, side });
            }
        return new Mesh { name = "Focus ring", vertices = places, normals = normals, triangles = triangles.ToArray() };
    }

    void LateUpdate()
    {
        NetStage stage = NetStage.Now;
        bool wasHeld = isHeld;
        isHeld = stage != null && stage.Me.HasControl && !Keys.IsChoosing && Keys.Held(Do.Focus);
        // Also when the time stands still.
        float delta = Time.unscaledDeltaTime;
        strength = stage == null ? 0f : Mathf.MoveTowards(strength, isHeld ? 1f : 0f, delta / (isHeld ? Comes : Goes));
        held = isHeld ? held + delta : 0f;
        untilLook -= delta;
        isFresh |= isHeld && !wasHeld;
        if (isHeld && untilLook <= 0f)
        {
            untilLook = LookEvery;
            Look(stage);
        }
        hint.Show(held < FocusRules.HintAfter || words == "" || !Reading.May(Claim.Asked) ? "" : words);
        if (strength > 0f) Draw(stage);
    }

    // ---- Finding ----

    void Look(NetStage stage)
    {
        lit.Clear();
        Room[] rooms = Array.FindAll(FindObjectsByType<Room>(), r => r.IsShown);
        Bounds[] sizes = Array.ConvertAll(rooms, r => r.Bounds);
        int RoomOf(Vector3 place) => FocusRules.RoomOf(sizes, Array.ConvertAll(rooms, r => r.transform.InverseTransformPoint(place)), NearRoom);

        Vector3 eye = stage.Me.Eye.position;
        int here = RoomOf(eye);
        Room now = here < 0 ? null : rooms[here];
        if (now != room || isFresh) known.Clear();
        (room, isFresh) = (now, false);
        // Only made when something new has no picture of its own.
        Part[] around = null;
        Bounds[] boxes = null;
        foreach (Collider solid in Physics.OverlapSphere(eye, FocusRules.Far, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            // The same one that Player.Touch finds.
            IUsable usable = solid.GetComponentInParent<IUsable>();
            if (usable == null || solid.transform.IsChildOf(stage.Me.transform) || usable.Prompt == "") continue;
            Vector3 middle = solid.bounds.center;
            // A door is in the wall between two rooms.
            bool isDoor = usable is Door || usable is ShutDoor;
            if (isDoor && now != null ? FocusRules.Outside(now.Bounds, now.transform.InverseTransformPoint(middle)) > DoorNear : RoomOf(middle) != here) continue;
            if (!known.TryGetValue(solid, out Part[] parts))
            {
                parts = Own(stage, solid);
                if (parts.Length == 0)
                {
                    around ??= PartsIn(now == null ? FindObjectsByType<MeshRenderer>() : now.GetComponentsInChildren<MeshRenderer>());
                    boxes ??= Array.ConvertAll(around, p => p.Look.bounds);
                    parts = Array.ConvertAll(FocusRules.PartsOf(solid.bounds, boxes), i => around[i]);
                }
                known[solid] = parts;
            }
            lit.Add(new Thing { Solid = solid, Parts = parts });
        }
        // After the castle a whole part is one game, and its story speaks for it.
        IHinted game = (now == null ? null : now.GetComponentInChildren<IHinted>()) ?? stage.Story as IHinted;
        words = game == null ? "" : game.HintNow;
        // A room that is done has nothing to say any more, but the evening goes on.
        if (words == "" && stage.Story is IHinted story) words = story.HintNow;
    }

    // The body of a player walks next to its solid.
    static Part[] Own(NetStage stage, Collider solid)
    {
        var player = solid.GetComponentInParent<Player>();
        Component own = player == null ? solid : (Component)Array.Find(stage.Chain.Bodies, b => b.Player == player).Gait;
        return PartsIn(own.GetComponentsInChildren<MeshRenderer>());
    }

    static Part[] PartsIn(MeshRenderer[] looks)
    {
        var parts = new List<Part>();
        foreach (MeshRenderer look in looks)
        {
            Material material = look.sharedMaterial;
            // Flames, water and blood are no things.
            if (material == null || material.renderQueue > (int)RenderQueue.GeometryLast || !look.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) continue;
            // Unity puts still things together in one large mesh.
            int first = look.isPartOfStaticBatch ? look.subMeshStartIndex : 0;
            parts.Add(new Part { Look = look, Mesh = filter.sharedMesh, First = first, Count = Mathf.Min(look.sharedMaterials.Length, filter.sharedMesh.subMeshCount - first) });
        }
        return parts.ToArray();
    }

    // ---- Showing ----

    void Draw(NetStage stage)
    {
        Camera view = stage.View;
        Shader.SetGlobalFloat(Strength, strength * Glows);
        Shader.SetGlobalFloat(Dark, strength * Darkens);
        Vector3 eye = view.transform.position;
        Graphics.RenderMesh(Way(veil, view, new Bounds(eye, Vector3.one)), screen, 0, Matrix4x4.Translate(eye));
        foreach (Thing thing in lit)
        {
            // Picked up or gone since the last look.
            if (thing.Solid == null || !thing.Solid.enabled || !thing.Solid.gameObject.activeInHierarchy) continue;
            foreach (Part part in thing.Parts) Draw(part, view);
            if (thing.Parts.Length == 0) DrawRing(thing.Solid.bounds, view, eye);
        }
    }

    void Draw(Part part, Camera view)
    {
        MeshRenderer look = part.Look;
        if (look == null || !look.enabled || look.forceRenderingOff || look.shadowCastingMode == ShadowCastingMode.ShadowsOnly || !look.gameObject.activeInHierarchy) return;
        for (int i = 0; i < part.Count; i++) Draw(part.Mesh, part.First + i, look.localToWorldMatrix, look.bounds, view);
    }

    void DrawRing(Bounds solid, Camera view, Vector3 eye)
    {
        Vector3 near = solid.ClosestPoint(eye), way = eye - near;
        // Whoever stands in it needs no ring.
        if (way.sqrMagnitude < 0.01f) return;
        way.Normalize();
        float size = Mathf.Clamp(Mathf.Min(solid.extents.x + solid.extents.z, solid.extents.y * 2f) * 0.5f, 0.06f, 0.3f);
        Vector3 at = near + way * OffThing;
        Draw(ring, 0, Matrix4x4.TRS(at, Quaternion.LookRotation(way), Vector3.one * size), new Bounds(at, Vector3.one * size * 3f), view);
    }

    void Draw(Mesh mesh, int part, Matrix4x4 place, Bounds bounds, Camera view)
    {
        Graphics.RenderMesh(Way(seen, view, bounds), mesh, part, place);
        Graphics.RenderMesh(Way(hidden, view, bounds), mesh, part, place);
    }

    public static RenderParams Way(Material material, Camera view, Bounds bounds) => new RenderParams(material) { camera = view, worldBounds = bounds, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = false, lightProbeUsage = LightProbeUsage.Off };
}
