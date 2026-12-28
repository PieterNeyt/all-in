using System;
using UnityEngine;

// A hidden entrance in a room. It is there every night, and on most nights there is only stone behind it.
// The transform lies on the floor before the wall with z into it, or in the middle of a hatch with z the way the duct goes. Behind a cupboard only its back opens, for whoever hides in it.
public class DuctEnd : MonoBehaviour, IUsable
{
    const float Swings = 0.45f, BackSwings = 0.9f, Leans = 0.05f;

    public int Room;
    public DuctKind Kind;
    // The cover, and how it turns when it opens.
    public Transform Leaf;
    public Vector3 Opens;
    // Behind the cover: stone on a night without a duct, black where the duct itself is not drawn. And what gives it away.
    public GameObject Stone, Black, Sign;
    // The light along its edge, only for a painting and a hearth.
    public GameObject Slit;
    public string Sound;
    public HidePlace Cupboard;

    [NonSerialized] public bool IsLive, IsWanted;
    Quaternion shut;
    Vector3 hinge;
    bool wasWanted;
    // How hard somebody leans against the back, from 0 to 1.
    float leans, leaned;

    // In its room.
    public Pose Mouth { get; private set; }
    public float Open { get; private set; }

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    // Where somebody stands who came out, with his back to it.
    public RoomSpot Front => new RoomSpot(Room, Mouth.position + Mouth.rotation * V(0f, 0f, Kind == DuctKind.Hatch ? -1.05f : Kind == DuctKind.Cupboard ? -1.6f : DuctShape.Of(Kind) == DuctShape.Tall ? -1.35f : -0.85f), Mouth.rotation.eulerAngles.y + 180f);

    public string Prompt => Kind == DuctKind.Cupboard ? IsLive && Hunter.Now.IsIn(Crew.Now.Me, Cupboard) ? "Push the loose back" : "" : !IsLive || Crew.Now.Mine.Crawls != null ? "" : Bags.Now.IsLaden(Crew.Now.Me) ? Prompts.No("Not with your arms full.") : DuctShape.Of(Kind) == DuctShape.Tall ? "Pull it open" : "Crawl in";

    public void Use(Player player)
    {
        if (Kind != DuctKind.Cupboard && Prompt != "" && !Bags.Now.IsLaden(Crew.Now.Me)) Ducts.Now.Enter(this);
    }

    void Awake()
    {
        Transform room = GetComponentInParent<Room>().transform;
        Mouth = new Pose(room.InverseTransformPoint(transform.position), Quaternion.Inverse(room.rotation) * transform.rotation);
        shut = Leaf.localRotation;
        hinge = room.InverseTransformPoint(Leaf.position);
    }

    // Whether it would shut against him.
    public bool IsInSwing(RoomSpot spot) => Open > 0f && spot.Room == Room && Kind is not (DuctKind.Cupboard or DuctKind.Hatch) && Vector3.ProjectOnPlane(spot.At - hinge, Vector3.up).magnitude < Leaf.GetComponent<BoxCollider>().size.x + 0.4f;

    public void Lean(float much) => leans = much;

    void Update()
    {
        if (IsWanted != wasWanted) Mixer.Here.Play(Sound, transform.position, IsWanted ? 0.5f : 0.35f);
        wasWanted = IsWanted;
        float next = Mathf.MoveTowards(Open, IsWanted ? 1f : 0f, Time.deltaTime / (DuctShape.Of(Kind) == DuctShape.Tall ? BackSwings : Swings));
        if (next == Open && leans == leaned) return;
        (Open, leaned) = (next, leans);
        if (Slit != null) Slit.SetActive(Open == 0f);
        Leaf.localRotation = shut * Quaternion.Euler(Opens * Mathf.Max(Leans * leans, Mathf.SmoothStep(0f, 1f, Open)));
        leans = 0f;
    }
}
