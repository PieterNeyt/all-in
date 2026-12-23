using UnityEngine;
using UnityEngine.Rendering;

// Whoever walks through blood leaves prints for a few metres, fainter every step. Every computer works them out from the feet it sees.
[DefaultExecutionOrder(20)]
public class BloodSteps : MonoBehaviour
{
    const int Most = 200;
    const float Sole = 0.085f, Still = 0.12f, Moving = 0.5f, FadePerStep = 0.11f, DrySeconds = 240f;

    struct Print
    {
        public Room Room;
        // In the room, for rooms move.
        public Matrix4x4 Place;
        public float Amount, Born;
    }

    class Foot
    {
        public Transform End;
        public Vector3 Last;
        public bool IsDown = true;
        public float Wet;
    }

    // Everybody who can step in it.
    public Gait[] Gaits;
    // Of the prefab "Blood sole".
    public Mesh SoleMesh;
    public Material Blood;

    readonly Print[] prints = new Print[Most];
    readonly Matrix4x4[] places = new Matrix4x4[Most];
    readonly float[] amounts = new float[Most], dries = new float[Most], ones = new float[Most], lifts = new float[Most];
    Foot[] feet;
    MaterialPropertyBlock block;
    int next, count;

    void Start()
    {
        feet = new Foot[Gaits.Length * 2];
        for (int i = 0; i < feet.Length; i++) feet[i] = new Foot { End = Gaits[i / 2].Walker.Legs[i % 2].End, Last = Gaits[i / 2].Walker.Legs[i % 2].End.position };
        block = new MaterialPropertyBlock();
        for (int i = 0; i < Most; i++) (ones[i], lifts[i]) = (1f, 0.012f);
    }

    // After Gait has put the feet down.
    void LateUpdate()
    {
        float delta = Time.deltaTime;
        if (delta <= 0f) return;
        for (int i = 0; i < feet.Length; i++)
        {
            Foot foot = feet[i];
            Vector3 at = foot.End.position;
            float speed = (at - foot.Last).magnitude / delta;
            foot.Last = at;
            if (foot.IsDown) foot.IsDown = speed < Moving;
            else if (speed < Still)
            {
                foot.IsDown = true;
                Land(foot, i % 2 == 0);
            }
        }
        if (count > 0) Draw();
    }

    void Land(Foot foot, bool isLeft)
    {
        Vector3 place = foot.End.position - Vector3.up * Sole;
        if (Bleeding.IsWet(place))
        {
            foot.Wet = 1f;
            return;
        }
        if (foot.Wet <= 0f || !Physics.Raycast(place + Vector3.up * 0.3f, Vector3.down, out RaycastHit hit, 0.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.collider is CharacterController) return;
        var room = hit.collider.GetComponentInParent<Room>();
        Vector3 ahead = Vector3.ProjectOnPlane(foot.End.forward, hit.normal);
        Matrix4x4 world = Matrix4x4.TRS(hit.point, Quaternion.LookRotation(ahead, hit.normal), new Vector3(isLeft ? -1f : 1f, 1f, 1f));
        prints[next] = new Print { Room = room, Place = room != null ? room.transform.worldToLocalMatrix * world : world, Amount = foot.Wet, Born = Time.time };
        next = (next + 1) % Most;
        count = Mathf.Min(count + 1, Most);
        foot.Wet -= FadePerStep;
    }

    void Draw()
    {
        int shown = 0;
        var area = new Bounds();
        for (int i = 0; i < count; i++)
        {
            Print print = prints[i];
            if (print.Room != null && !print.Room.IsShown) continue;
            Matrix4x4 place = print.Room != null ? print.Room.transform.localToWorldMatrix * print.Place : print.Place;
            var at = (Vector3)place.GetColumn(3);
            if (shown == 0) area = new Bounds(at, Vector3.one);
            else area.Encapsulate(at);
            (places[shown], amounts[shown], dries[shown]) = (place, print.Amount, Mathf.Clamp01((Time.time - print.Born) / DrySeconds));
            shown++;
        }
        if (shown == 0) return;
        area.Expand(1f);
        block.SetFloatArray("_Amount", amounts);
        block.SetFloatArray("_Dry", dries);
        block.SetFloatArray("_Grown", ones);
        block.SetFloatArray("_Bloody", ones);
        block.SetFloatArray("_Lift", lifts);
        Graphics.RenderMeshInstanced(new RenderParams(Blood) { matProps = block, worldBounds = area, shadowCastingMode = ShadowCastingMode.Off, layer = gameObject.layer }, SoleMesh, 0, places, shown);
    }
}
