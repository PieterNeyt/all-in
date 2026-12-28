using System;
using UnityEngine;
using Object = UnityEngine.Object;

// One of the four in one shot of the trailer, moved by its own legs. What is held, dragged or tied stands as in the game.
public class TrailerActor : TrailerBody
{
    // In front of the neck the eyes of the game are.
    const float InFront = 0.16f;
    // Whoever is dragged lies this much higher than in the game, because the carpet is thick. And how long before he has it he bends for something on the floor, how far, and how far his hands go around his knees.
    const float Carpet = 0.13f, Bends = 0.4f, Knees = 0.6f, Lets = 0.4f, Lower = 0.22f, Swings = 4f, Nods = 0.15f, Wide = 0.16f;
    // On the bed: from his back to his middle, how high his heels and wrists are, and how far his hands are outside his shoulders. The ropes of plan.mjs are laid over exactly this.
    const float Back = 0.138f, Heel = 0.048f, Wrist = 0.023f, Apart = 0.05f, Beside = 0.02f;

    readonly Gait gait;
    readonly Face face;
    readonly Physique body;
    readonly Transform reached;
    readonly Vector3 middle;
    readonly Vector3 stands;
    Transform bite;
    readonly Quaternion turned;
    // While he is dragged: the head, who drags him, the ankle that is held and how many metres.
    Vector3 head, him, held;
    float dragged;

    static string ModelOf(Speaker who) => who switch
    {
        Speaker.Nerd => "1 The IT nerd",
        Speaker.Driver => "2 The big one",
        Speaker.Tourist => "3 The tiny tourist",
        Speaker.Bro => "4 The gym bro",
        _ => throw new ArgumentException($"{who} has no part in the trailer."),
    };

    // Faces: how strong the light is that only falls on people.
    public TrailerActor(TrailerPlan.Role role, Transform room, Transform reached, float faces) : base(role, room)
    {
        this.reached = reached;
        var who = (Speaker)Enum.Parse(typeof(Speaker), role.who);
        body = Physique.Of(who);
        Root = new GameObject("Trailer " + role.who).transform;
        GameObject model = Copy(ModelOf(who));
        gait = FriendSetup.AddGait(Root.gameObject, model, who, (int)who * 13 + 5);
        // Moved by hand, so that a picture never depends on what comes first in a frame.
        gait.enabled = false;
        Walker = gait.Walker;
        face = gait.Face = model.AddComponent<Face>();
        face.Find();
        (stands, turned) = (Walker.transform.localPosition, Walker.transform.localRotation);
        Shine = NewShine(Root, faces, model);
        if (role.holds == "") return;
        Thing = Copy(role.holds).transform;
        Thing.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        Renderer[] parts = Thing.GetComponentsInChildren<Renderer>();
        Bounds size = parts[0].bounds;
        foreach (Renderer part in parts)
        {
            size.Encapsulate(part.bounds);
            part.renderingLayerMask |= Layer;
        }
        middle = new Vector3(size.center.x, 0f, size.center.z);
    }

    public override void Remove()
    {
        base.Remove();
        if (Thing != null) Object.Destroy(Thing.gameObject);
    }

    // Whose eyes we look through has no head.
    public void HideHead()
    {
        foreach (Renderer part in Walker.Head.GetComponentsInChildren<Renderer>(true)) part.forceRenderingOff = true;
    }

    public Vector3 EyeNow() => Root.position + Root.forward * InFront + Vector3.up * (body.Eye - Role.crouch * (body.Tall - body.Low));

    // By one ankle, as Minions.Trail. Before he acts, because his hand goes there.
    public void DragBy(TrailerDemon demon)
    {
        him = demon.Root.position;
        head = him - demon.Root.forward * DragPose.Reach(Walker, body.Eye, DragPose.ByDemon);
        held = DragPose.Held(him, head, DragPose.ByDemon);
        dragged = demon.Metres;
        head += Vector3.up * Carpet;
        head += demon.Root.forward * demon.Short;
        held += (demon.Root.forward + Vector3.up) * demon.Short;
        demon.Hold(held);
    }

    public override void Act(float t, float delta, Vector3? looks, (float open, float round)? speaks)
    {
        bool isLying = Role.pose == "Bed" || Role.pose == "Dragged", holds = Thing != null && t >= Role.holdsFrom, isPickedUp = Thing != null && Role.rest.takes > 0f;
        // From 0 to 1: it is up, and his hands are at it.
        float up = isPickedUp ? Mathf.SmoothStep(0f, 1f, (t - Role.holdsFrom) / Role.rest.takes) : 1f, has = isPickedUp ? Mathf.SmoothStep(0f, 1f, (t - Role.holdsFrom + Bends) / Bends) : 1f;
        if (isLying) Lie();
        (Vector3 at, Quaternion turn) = isLying ? (Walker.transform.position, Walker.transform.rotation) : (Root.position, Root.rotation);
        Walker.transform.SetLocalPositionAndRotation(stands, turned);
        // Who lies down is first put on his feet; so where he looks has to be turned back too.
        if (isLying && looks != null) looks = Root.TransformPoint(Quaternion.Inverse(turn) * (looks.Value - at));
        (gait.Crouch, gait.HasLook, gait.LookAt) = (Mathf.Max(Role.crouch, Knees * has * (1f - up)), looks != null, looks ?? Vector3.zero);
        gait.Load = Mathf.MoveTowards(gait.Load, holds ? Role.grasp.load : 0f, delta * 2f);
        gait.Show(delta);
        // Seen from outside his hands swing through his trousers.
        if (!isLying) for (int i = 0; i < 2; i++) Walker.Arms[i].Upper.rotation = Quaternion.AngleAxis(i == 0 ? -Swings : Swings, Root.forward) * Walker.Arms[i].Upper.rotation;
        if (isLying) Lie();
        // Looking up at us his head would go through the carpet.
        if (Role.pose == "Dragged") Walker.Head.localRotation = Quaternion.Slerp(Quaternion.identity, Walker.Head.localRotation, Nods);
        if (Thing != null) Thing.gameObject.SetActive(holds || isPickedUp);
        if (holds || isPickedUp) Hold(up, has);
        else if (reached != null && t >= Role.reachesFrom)
        {
            Walker.Hand(0, reached.TransformPoint(Role.touches[0]), 0.4f);
            Walker.Hand(1, reached.TransformPoint(Role.touches[1] + Vector3.forward * 0.03f * Mathf.Sin(t * 9f)), 0.4f);
        }
        if (Role.eats > 0f) Eat(t);
        if (speaks == null) return;
        face.Mouth.Show(speaks.Value.open, speaks.Value.round);
        face.Skin.Show(speaks.Value.open, 0.2f);
    }

    // A mushroom out of his hand, and then he chews.
    void Eat(float t)
    {
        if (bite == null)
        {
            bite = Copy("Green shroom").transform;
            bite.SetParent(Root, false);
            bite.localScale = Vector3.one * 1.9f;
        }
        float up = Mathf.SmoothStep(0f, 1f, (t - Role.eats + 0.75f) / 0.6f) * (1f - Mathf.SmoothStep(0f, 1f, (t - Role.eats - 0.12f) / 0.5f));
        Vector3 mouth = Walker.Head.TransformPoint(0.07f, -0.2f, 0.3f), low = Root.TransformPoint(0.24f, body.Eye - 0.5f, 0.42f);
        Walker.Hand(1, Vector3.Lerp(low, mouth, up), 1.2f);
        Stance.Shut(Walker, 1, true);
        // It sticks out of his fist.
        bite.SetPositionAndRotation(Walker.Arms[1].End.TransformPoint(0f, -0.07f, 0f) + Vector3.up * 0.03f, Root.rotation);
        bite.gameObject.SetActive(t < Role.eats);
        float open = t < Role.eats ? Mathf.SmoothStep(0f, 0.9f, (t - Role.eats + 0.45f) / 0.3f) : 0.16f + 0.16f * Mathf.Sin((t - Role.eats) * 15f);
        face.Mouth.Show(open, 0.3f);
        face.Skin.Show(open, 0.2f);
    }

    // On the back. The model has its feet on its origin.
    void Lie()
    {
        if (Role.pose == "Dragged")
        {
            DragPose.Lie(Walker, body.Eye, head, him, held, dragged);
            return;
        }
        if (Role.pose != "Bed") throw new ArgumentException($"Nobody knows how to lie like {Role.pose}.");
        Quaternion lies = Root.rotation * Quaternion.Euler(-90f, 0f, 0f);
        Vector3 toFeet = Root.forward;
        Walker.transform.SetPositionAndRotation(Root.position + Vector3.up * Back + toFeet * body.Eye, lies);
        Walker.Body.localRotation = Quaternion.identity;
        for (int i = 0; i < 2; i++)
        {
            Vector3 aside = Walker.transform.right * (i == 0 ? -1f : 1f);
            Walker.Limb leg = Walker.Legs[i], arm = Walker.Arms[i];
            leg.Reach(Down(leg, 0.99f) + aside * Apart + Vector3.up * Heel, Vector3.up, Vector3.up);
            leg.End.rotation = lies * Quaternion.Euler(24f, i == 0 ? -14f : 14f, 0f);
            Vector3 wrist = Down(arm, 0.93f) + Vector3.up * Wrist;
            arm.Reach(wrist + aside * (Mathf.Abs(arm.Upper.localPosition.x) + Beside - Vector3.Dot(wrist - Walker.transform.position, aside)), aside, Vector3.up);
            arm.End.rotation = lies;
        }

        Vector3 Down(Walker.Limb limb, float much)
        {
            Vector3 at = limb.Upper.position + toFeet * (much * (limb.Lower.localPosition.magnitude + limb.End.localPosition.magnitude));
            at.y = Root.position.y;
            return at;
        }
    }

    void Take(int i, Vector3 at, float around, float has)
    {
        Transform hand = Walker.Arms[i].End;
        Walker.Has(i, Vector3.Lerp(hand.position, at, has) + Root.right * ((i == 0 ? -Wide : Wide) * Mathf.Sin(has * Mathf.PI)), Quaternion.Slerp(hand.rotation, Root.rotation * Quaternion.LookRotation(Vector3.up, new Vector3(around, 0f, -1f)), has), false);
    }

    // Not as in the game: there it may touch his own body, because he never sees that from inside. Here the numbers of plan.mjs keep it clear of him.
    void Hold(float up, float has)
    {
        TrailerPlan.Grasp grasp = Role.grasp;
        float rocks = Walker.Rocks;
        Quaternion turn = Root.rotation * Quaternion.Euler(0f, 0f, rocks * 2.5f) * Quaternion.Euler(grasp.turned);
        Vector3 place = Root.TransformPoint(grasp.at + new Vector3(rocks * 0.03f, Mathf.Abs(rocks) * 0.015f, 0f)) - turn * middle;
        Thing.SetPositionAndRotation(Vector3.Lerp(Room.TransformPoint(Role.rest.at), place, up), Quaternion.Slerp(Room.rotation * Quaternion.Euler(Role.rest.turned), turn, up));
        if (has <= 0f) return;
        Vector3 other = Vector3.Scale(grasp.hand, new Vector3(-1f, 1f, 1f));
        // Lying on its side only one side can be reached: there both hands take it, and one lets go when it stands.
        float lets = Mathf.SmoothStep(0f, 1f, (up - Lets) / (1f - Lets));
        Vector3 right = Thing.TransformPoint(grasp.hand), left = Thing.TransformPoint(Vector3.Lerp(grasp.hand + Vector3.down * Lower, other, lets));
        if (Vector3.Dot(right - left, Root.right) < 0f) (right, left) = (left, right);
        float around = Mathf.Tan(grasp.wraps * Mathf.Deg2Rad);
        Take(0, left, -around, has);
        Take(1, right, around, has);
    }
}
