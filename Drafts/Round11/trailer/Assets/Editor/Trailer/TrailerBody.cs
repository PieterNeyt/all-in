using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// Somebody in one shot of the trailer: the model of the game on the marks of plan.mjs. TrailerActor is one of the four, TrailerDemon is him.
public abstract class TrailerBody
{
    public readonly TrailerPlan.Role Role;
    protected readonly Transform Room;
    // Metres walked, and metres a second in the world.
    protected float Gone;
    protected Vector3 Speed;
    bool isPlaced;
    // Light Layer 1 of the project: only he and the people of the trailer are in it, so this light never falls on a room.
    protected const uint Layer = 2;
    protected Light Shine;

    public float Metres => Gone;
    public Transform Root { get; protected set; }
    public Walker Walker { get; protected set; }
    public Vector3 Head => Walker.Head.position;
    // What is in his arms, or null.
    public Transform Thing { get; protected set; }

    // Who has his own film says from where it is seen.
    public virtual (Vector3 at, Quaternion turn, float view)? Seen => null;

    protected TrailerBody(TrailerPlan.Role role, Transform room) => (Role, Room) = (role, room);

    // Everything above the feet, after everybody has been moved. Looks is where they look, or null.
    public abstract void Act(float t, float delta, Vector3? looks, (float open, float round)? speaks);

    // Beside and above whoever looks, as the Sheen of DemonLook: he is seen in any dark.
    public virtual void Follow(Vector3 viewer)
    {
        Vector3 way = Vector3.ProjectOnPlane(viewer - Head, Vector3.up).normalized, floor = new Vector3(Head.x, Room.position.y, Head.z);
        Shine.transform.position = floor + way * 1.3f + Vector3.Cross(Vector3.up, way) * 0.9f + Vector3.up * 2.4f;
    }

    protected static Light NewShine(Transform parent, float power, params GameObject[] seen)
    {
        var light = new GameObject("Trailer shine").AddComponent<Light>();
        light.transform.SetParent(parent, false);
        (light.type, light.range, light.intensity, light.color, light.shadows) = (LightType.Point, 5f, power, new Color(1f, 0.87f, 0.74f), LightShadows.None);
        light.GetUniversalAdditionalLightData().renderingLayers = Layer;
        foreach (GameObject one in seen) foreach (Renderer part in one.GetComponentsInChildren<Renderer>(true)) part.renderingLayerMask |= Layer;
        return light;
    }

    public virtual void Remove() => Object.Destroy(Root.gameObject);

    public static GameObject Copy(string model)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/{model}.prefab");
        if (prefab == null) throw new FileNotFoundException($"Model {model} is missing.");
        GameObject made = Object.Instantiate(prefab);
        foreach (Collider solid in made.GetComponentsInChildren<Collider>(true)) Object.Destroy(solid);
        return made;
    }

    // In the room itself. The same as placeAt in stage.mjs.
    public static (Vector3 at, float turn) PlaceAt(TrailerPlan.Role role, float t)
    {
        (TrailerPlan.Mark a, TrailerPlan.Mark b, float share) = TrailerPlan.Between(role.marks, t, m => m.t);
        float turned = a == b ? 0f : Mathf.Clamp01((t - a.t) / b.turns);
        return (Vector3.Lerp(new Vector3(a.x, a.y, a.z), new Vector3(b.x, b.y, b.z), share), Mathf.LerpAngle(a.turn, b.turn, turned));
    }

    public void Move(float t, float delta)
    {
        (Vector3 at, float turn) = PlaceAt(Role, t);
        Vector3 place = Room.TransformPoint(at);
        if (isPlaced)
        {
            Gone += Vector3.Distance(place, Root.position);
            Speed = (place - Root.position) / delta;
        }
        isPlaced = true;
        Root.SetPositionAndRotation(place, Room.rotation * Quaternion.Euler(0f, turn, 0f));
    }

    static readonly Dictionary<Mesh, Vector3[]> corners = new Dictionary<Mesh, Vector3[]>();

    // Left, bottom, right and top in the picture, from 0 to 1, of everything that is seen below a part of the body.
    public static Vector4 BoxOf(Transform part, Camera eye)
    {
        var box = new Vector4(float.MaxValue, float.MaxValue, float.MinValue, float.MinValue);
        foreach (MeshFilter filter in part.GetComponentsInChildren<MeshFilter>().Where(f => f.sharedMesh != null && f.TryGetComponent(out Renderer seen) && seen.enabled))
        {
            if (!corners.TryGetValue(filter.sharedMesh, out Vector3[] points)) corners[filter.sharedMesh] = points = filter.sharedMesh.vertices.Where((_, i) => i % 3 == 0).ToArray();
            foreach (Vector3 point in points)
            {
                Vector3 seen = eye.WorldToViewportPoint(filter.transform.TransformPoint(point));
                if (seen.z > 0f) box = new Vector4(Mathf.Min(box.x, seen.x), Mathf.Min(box.y, seen.y), Mathf.Max(box.z, seen.x), Mathf.Max(box.w, seen.y));
            }
        }
        return box;
    }
}
