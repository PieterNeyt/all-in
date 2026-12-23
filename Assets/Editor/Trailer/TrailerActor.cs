using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

// One person in one shot of the trailer: the model of the game, moved by its own legs along marks on the floor.
public class TrailerActor
{
    const float HostTilt = 11f, BeforeLens = 0.4f, InFront = 0.16f;

    public readonly TrailerPlan.Role Role;
    public readonly Speaker Who;
    public readonly Transform Root;
    public readonly Gait Gait;
    readonly Walker walker;
    readonly Face face;
    readonly Transform room, seat, candle;
    float gone, turn;
    Vector3 before;
    bool isPlaced;

    public Vector3 Head => walker.Head.position;
    bool IsHost => Who == Speaker.Host;

    static string ModelOf(Speaker who) => who switch
    {
        Speaker.Nerd => "1 The IT nerd",
        Speaker.Driver => "2 The big one",
        Speaker.Tourist => "3 The tiny tourist",
        Speaker.Bro => "4 The gym bro",
        Speaker.Host => "The Host",
        _ => throw new System.ArgumentException($"{who} has no part in the trailer."),
    };

    static GameObject Copy(string model)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/{model}.prefab");
        if (prefab == null) throw new System.IO.FileNotFoundException($"Model {model} is missing.");
        return Object.Instantiate(prefab);
    }

    public TrailerActor(TrailerPlan.Role role, Transform room)
    {
        (Role, this.room) = (role, room);
        Who = (Speaker)System.Enum.Parse(typeof(Speaker), role.who);
        Root = new GameObject("Trailer " + role.who).transform;
        GameObject model = Copy(ModelOf(Who));
        Gait = FriendSetup.AddGait(Root.gameObject, model, Who, (int)Who * 13 + 5);
        // Moved by hand, so that a picture never depends on what comes first in a frame.
        Gait.enabled = false;
        walker = Gait.Walker;
        face = Gait.Face = model.AddComponent<Face>();
        face.Find();
        if (role.seat != "") seat = room.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == role.seat) ?? throw new System.ArgumentException($"{room.name} has no {role.seat}.");
        if (role.act != "HostStand") return;
        candle = Copy("Puzzle candle").transform;
        foreach (Collider solid in candle.GetComponentsInChildren<Collider>()) Object.Destroy(solid);
    }

    public void Remove()
    {
        Object.Destroy(Root.gameObject);
        if (candle != null) Object.Destroy(candle.gameObject);
    }

    // Whose eyes we look through has no head.
    public void HideHead()
    {
        foreach (Renderer part in walker.Head.GetComponentsInChildren<Renderer>(true)) part.forceRenderingOff = true;
    }

    // Just in front of the neck, as in the game.
    public Vector3 EyeNow()
    {
        Physique body = Physique.Of(Who);
        return Root.position + Root.forward * InFront + Vector3.up * (body.Eye - Role.crouch * (body.Tall - body.Low));
    }

    // Before the first mark somebody already comes from somewhere.
    Vector3 PlaceAt(float t)
    {
        List<TrailerPlan.Mark> marks = Role.marks;
        int next = marks.FindIndex(m => m.t > t), i = next < 0 ? marks.Count - 1 : Mathf.Min(Mathf.Max(next, 1), marks.Count - 1);
        TrailerPlan.Mark a = marks[Mathf.Max(0, i - 1)], b = marks[i];
        Vector3 from = new Vector3(a.x, a.y, a.z), to = new Vector3(b.x, b.y, b.z), step = to - from;
        if (b.turn != TrailerPlan.Ahead) turn = b.turn;
        else if (new Vector2(step.x, step.z).sqrMagnitude > 1e-6f) turn = Mathf.Atan2(step.x, step.z) * Mathf.Rad2Deg;
        return Vector3.LerpUnclamped(from, to, b.t > a.t ? Mathf.Min(1f, (t - a.t) / (b.t - a.t)) : 0f);
    }

    public void Move(float t)
    {
        Vector3 place = room.TransformPoint(PlaceAt(t));
        gone += isPlaced ? Vector3.Distance(place, before) : 0f;
        (before, isPlaced) = (place, true);
        Root.SetPositionAndRotation(place, room.rotation * Quaternion.Euler(0f, turn, 0f));
        bool isHere = Role.act != "HostStand" || t >= Role.actFrom;
        Root.gameObject.SetActive(isHere);
        if (candle != null) candle.gameObject.SetActive(isHere);
    }

    // Everything above the feet. Looks is where they look, or null.
    public void Act(float t, float delta, Vector3? looks, Transform eye, (float open, float round)? speaks)
    {
        if (!Root.gameObject.activeSelf) return;
        Quaternion heading = Root.rotation;
        Vector3 to = looks ?? Head + heading * Vector3.forward * 5f;
        switch (Role.act)
        {
            case "HostRun":
                bool isThere = Role.actFrom > 0f && t >= Role.actFrom;
                CatchPose.Run(walker, Root.position, heading, gone, to);
                if (isThere) IntoTheLens(t - Role.actFrom, eye);
                CatchPose.Look(face, isThere ? Mathf.Lerp(0.3f, 1f, (t - Role.actFrom) / 0.12f) : 0.3f);
                return;
            case "HostStand":
                candle.SetPositionAndRotation(CatchPose.Stand(walker, Root.position, heading, to), heading);
                CatchPose.Look(face, 0.15f);
                return;
            case "Sit":
                Sit(to);
                break;
            default:
                Gait.RunsBack = Role.act == "HostBack";
                Gait.Arms = t < Role.actFrom ? Gait.Posture.Hang : PostureOf(Role.act);
                (Gait.Crouch, Gait.HasLook, Gait.LookAt) = (Role.crouch, looks != null, to);
                Gait.Show(delta);
                if (IsHost) AsHost(to);
                break;
        }
        if (speaks == null) return;
        face.Mouth.Show(speaks.Value.open, speaks.Value.round);
        face.Skin.Show(speaks.Value.open, IsHost ? 0.4f : 0.2f);
    }

    static Gait.Posture PostureOf(string act) => act switch
    {
        "Flex" => Gait.Posture.Flex,
        "Hips" => Gait.Posture.Hips,
        "Photo" => Gait.Posture.Hold,
        "" or "Offer" or "HostBack" => Gait.Posture.Hang,
        _ => throw new System.ArgumentException($"Nobody knows how to do {act}."),
    };

    // A living body sways and blinks; his does not. As in HostActor.
    void AsHost(Vector3 to)
    {
        walker.Head.rotation = Quaternion.LookRotation(to - Head) * Quaternion.Euler(0f, 0f, HostTilt);
        for (int i = 0; i < 2; i++)
        {
            face.Lids[i].localRotation = face.LidRest[i];
            if (Gait.RunsBack) continue;
            float side = i == 0 ? -1f : 1f;
            Vector3 hand = Role.act == "Offer" ? new Vector3(side * 0.13f, 0.2f, 0.44f) : new Vector3(side * 0.034f, 0.25f, 0.25f);
            walker.Hand(i, walker.Body.TransformPoint(hand), 0.5f);
        }
    }

    // His face to just before the lens, and a hand on both sides of it.
    void IntoTheLens(float since, Transform eye)
    {
        float near = Mathf.SmoothStep(0f, 1f, since / 0.13f);
        Vector3 end = eye.position + eye.forward * (BeforeLens - 0.2f * since) - eye.up * 0.02f, from = walker.Head.TransformPoint(CatchPose.Face);
        var hands = new Vector3[2];
        for (int i = 0; i < 2; i++) hands[i] = Vector3.Lerp(walker.Arms[i].End.position, eye.position + eye.forward * 0.2f + eye.right * (i == 0 ? 0.34f : -0.34f), near);
        CatchPose.Bend(walker, Vector3.Lerp(from, end, near), eye.position, Root.position.y, 9f + 14f * Mathf.Sin(since * 17f) * near, hands, gone, 1f - near);
    }

    void Sit(Vector3 to)
    {
        bool isThrone = Role.seat.Contains("host");
        Vector3 place = room.InverseTransformPoint(seat.position);
        float ahead = room.eulerAngles.y + (isThrone ? 180f : place.x > 0f ? 270f : 90f);
        Vector3 way = Quaternion.Euler(0f, -ahead, 0f) * (to - Head);
        var look = new Vector2(Mathf.Clamp(Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg, -70f, 70f), Mathf.Clamp(Mathf.Atan2(way.y, new Vector2(way.x, way.z).magnitude) * Mathf.Rad2Deg, -30f, 30f));
        DinnerBodies.PoseSit(walker, isThrone ? SeatKind.Throne : SeatKind.Dining, room.TransformPoint(new Vector3(place.x, 0f, place.z)), ahead, look, -1f);
        // Once in a while they blink. He does not.
        float blink = IsHost ? 0f : Mathf.Clamp01(1f - Mathf.Abs(Mathf.Repeat(Time.time + (int)Who * 0.7f, 2.9f) - 0.1f) / 0.08f);
        face.Show(0.04f, 0f, 0.1f, Vector2.zero, blink);
    }
}
