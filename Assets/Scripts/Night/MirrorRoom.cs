using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// The bedroom as in a mirror, at the end of the last day. When that day begins everything that can be seen of the real one is copied, as it stands then: opened drawers, what lies on the floor, and the bomb.
// The copies hang below Glass, that is scaled by -1: Unity turns the faces round itself, and the stones keep their pattern. Only what one bumps into is mirrored by hand, because a box cannot have a scale below 0.
public class MirrorRoom : MonoBehaviour
{
    public const string BombName = "Bomb place";
    public static MirrorRoom Now { get; private set; }

    // By the scene builder.
    public Room Room, Bedroom;
    public Transform Glass, Bomb, Cage;

    readonly List<GameObject> copies = new List<GameObject>();

    public RoomSpot CageAt => SpotOf(Cage);
    public RoomSpot BombAt => SpotOf(Bomb);
    RoomSpot SpotOf(Transform place) => new RoomSpot(NightRing.Mirror, transform.InverseTransformPoint(place.position), Mathf.DeltaAngle(transform.eulerAngles.y, place.eulerAngles.y));

    void Awake() => Now = this;
    void Start() => LastDay.Now.Begun += Begun;

    void OnDestroy()
    {
        if (LastDay.Now != null) LastDay.Now.Begun -= Begun;
        if (Now == this) Now = null;
    }

    void Begun(EndStage stage)
    {
        // Whoever comes in later has not seen the beginning of the day.
        if (stage == EndStage.Road || stage > EndStage.Road && copies.Count == 0) Reflect();
        Bomb.gameObject.SetActive(stage < EndStage.Chase);
    }

    void Reflect()
    {
        foreach (GameObject copy in copies) Destroy(copy);
        copies.Clear();
        Transform bomb = Bedroom.GetComponentsInChildren<Transform>(true).First(t => t.name == BombName);
        foreach (MeshRenderer part in Bedroom.GetComponentsInChildren<MeshRenderer>()) if (part.enabled && IsReflected(part.transform)) Copy(part, bomb);
        foreach (LootThing thing in FindObjectsByType<LootThing>())
            if (House.Now.RoomAt(thing.transform.position) == NightRing.Bedroom && Bags.Now.State.Things.Exists(t => t.Id == thing.Id && !t.IsCarried)) foreach (MeshRenderer part in thing.GetComponentsInChildren<MeshRenderer>()) Copy(part, bomb);
        foreach (BoxCollider box in Bedroom.GetComponentsInChildren<BoxCollider>()) if (box.enabled && !box.isTrigger && IsReflected(box.transform) && !IsOfPlan(box.transform)) Solid(box, bomb);
        House.Mark(this, NightRing.Mirror);
    }

    // Not Gerald himself, and not the doorways: this room has its own.
    bool IsReflected(Transform part) => part.GetComponentInParent<Door>() == null && !part.IsChildOf(Bedroom.transform.Find("Ports")) && !part.IsChildOf(Shop.Now.Gerald.transform);

    // Those stood here already.
    bool IsOfPlan(Transform box) => box.parent == Bedroom.transform.Find("Solid");

    void Copy(MeshRenderer part, Transform bomb)
    {
        var copy = new GameObject(part.name) { layer = part.gameObject.layer };
        copies.Add(copy);
        copy.transform.SetParent(Glass, false);
        copy.transform.SetLocalPositionAndRotation(Bedroom.transform.InverseTransformPoint(part.transform.position), Quaternion.Inverse(Bedroom.transform.rotation) * part.transform.rotation);
        copy.transform.localScale = part.transform.lossyScale;
        if (part.transform.IsChildOf(bomb)) copy.transform.SetParent(Bomb, true);
        copy.AddComponent<MeshFilter>().sharedMesh = part.GetComponent<MeshFilter>().sharedMesh;
        var drawn = copy.AddComponent<MeshRenderer>();
        (drawn.sharedMaterials, drawn.shadowCastingMode, drawn.receiveShadows, drawn.renderingLayerMask, drawn.forceRenderingOff) = (part.sharedMaterials, part.shadowCastingMode, part.receiveShadows, part.renderingLayerMask, !Room.IsShown);
        if (!part.HasPropertyBlock()) return;
        var block = new MaterialPropertyBlock();
        part.GetPropertyBlock(block);
        drawn.SetPropertyBlock(block);
    }

    void Solid(BoxCollider box, Transform bomb)
    {
        BoxCollider made = Mirrored(box, Bedroom.transform, transform);
        copies.Add(made.gameObject);
        if (box.transform.IsChildOf(bomb)) made.transform.SetParent(Bomb, true);
    }

    // Also for the scene builder.
    public static BoxCollider Mirrored(BoxCollider box, Transform from, Transform to)
    {
        var made = new GameObject(box.name).AddComponent<BoxCollider>();
        made.gameObject.layer = box.gameObject.layer;
        made.transform.SetParent(to, false);
        made.transform.SetLocalPositionAndRotation(Mirrored(from.InverseTransformPoint(box.transform.TransformPoint(box.center))), Mirrored(Quaternion.Inverse(from.rotation) * box.transform.rotation));
        Vector3 scale = box.transform.lossyScale;
        made.size = Vector3.Scale(box.size, new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
        return made;
    }

    public static Vector3 Mirrored(Vector3 place) => new Vector3(-place.x, place.y, place.z);
    // A box looks the same from its other side.
    public static Quaternion Mirrored(Quaternion turn) => new Quaternion(turn.x, -turn.y, -turn.z, turn.w);
}
