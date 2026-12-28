using System;
using System.Collections.Generic;
using UnityEngine;

// A friend as the trip draws him: the whole body in one draw, on joints with the names of the friend prefab. Never a collider, never the real one.
// Also what every act with friends needs: who I am, hiding the real ones, and where somebody can stand who is not there.
public class TripCopy : MonoBehaviour
{
    const float Eye = 1.2f, Wide = 0.24f, Demon = 1f;

    public Speaker Who;
    public TripHead Head;
    public Walker Walker;
    public Mesh Plain, Melted;
    // By joint: where it hangs in the prefab. The eyes of the melted head have a place of their own.
    public Transform[] Joints;
    public string[] Paths;
    public Vector3[] EyePlaces, SunkPlaces;

    // The real one, or null for somebody who is not there.
    [NonSerialized] public TripFriend Friend;
    [NonSerialized] public Vector3 HeadPlace;
    Transform[] theirs;

    public SkinnedMeshRenderer Skin => Head.Skin;
    public bool IsMelted => Skin.sharedMesh == Melted;
    public float Voice => Friend == null ? 0f : Friend.Voice();
    public bool IsThere => Friend == null || Friend.Root.gameObject.activeInHierarchy;

    // ---- One friend

    // A copy of the prefab of this friend, that hides him until Drop.
    public static TripCopy Make(TripCopy[] prefabs, Speaker who, TripFriend friend, Transform parent)
    {
        TripCopy made = Instantiate(prefabs[(int)who], parent);
        made.HeadPlace = made.Head.transform.localPosition;
        made.Friend = friend;
        if (friend == null) return made;
        made.theirs = Array.ConvertAll(made.Paths, path => friend.Root.Find(path));
        Hide(friend, true);
        made.Follow();
        return made;
    }

    public void Drop()
    {
        if (Friend != null) Hide(Friend, false);
        Destroy(gameObject);
    }

    // Only his picture. Gait switches renderers on and off, so not with enabled.
    public static void Hide(TripFriend friend, bool isHidden)
    {
        foreach (Renderer part in friend.Root.GetComponentsInChildren<Renderer>(true)) part.forceRenderingOff = isHidden;
    }

    // In the pose of the real one at this moment.
    public void Follow()
    {
        Friend.Root.GetPositionAndRotation(out Vector3 place, out Quaternion turn);
        transform.SetPositionAndRotation(place, turn);
        transform.localScale = Friend.Root.lossyScale;
        for (int i = 0; i < Joints.Length; i++)
        {
            theirs[i].GetLocalPositionAndRotation(out place, out turn);
            Joints[i].SetLocalPositionAndRotation(place, turn);
        }
    }

    // In the pose of another copy of the same friend.
    public void Follow(TripCopy other)
    {
        transform.SetPositionAndRotation(other.transform.position, other.transform.rotation);
        transform.localScale = other.transform.localScale;
        for (int i = 0; i < Joints.Length; i++)
        {
            other.Joints[i].GetLocalPositionAndRotation(out Vector3 place, out Quaternion turn);
            Joints[i].SetLocalPositionAndRotation(place, turn);
        }
        Melt(other.IsMelted ? 1f - other.Skin.GetBlendShapeWeight(1) / 100f : 0f);
    }

    // On both feet with the arms down, for somebody who is not there.
    public void Stand(Vector3 feet, Quaternion heading, float lean = 0f)
    {
        Vector3 right = heading * Vector3.right;
        Walker.Stand(feet, heading, feet + right * Walker.Apart(0), feet + right * Walker.Apart(1), Quaternion.Euler(lean, 0f, 0f));
        for (int i = 0; i < 2; i++)
        {
            Walker.Hand(i, Walker.Hanging(i));
            Walker.Arms[i].End.localRotation = Quaternion.Euler(-6f, i == 0 ? 14f : -14f, 0f);
        }
    }

    // 0 is the friend, above it another head: sunken eyes and a mouth that reaches the chest at 1. Nobody may see it begin.
    public void Melt(float far)
    {
        bool isMelted = far > 0f;
        Mesh wanted = isMelted ? Melted : Plain;
        if (Skin.sharedMesh != wanted) Skin.sharedMesh = wanted;
        Skin.SetBlendShapeWeight(1, isMelted ? 100f * (1f - far) : 0f);
        for (int i = 0; i < 2; i++) Head.Eyes[i].parent.localPosition = isMelted ? Vector3.Lerp(EyePlaces[i], SunkPlaces[i], 0.5f + 0.5f * far) : EyePlaces[i];
    }

    // How far the neck of a melted friend is pulled out, in metres of his body.
    public void Stretch(Vector3 out1) => Head.transform.localPosition = HeadPlace + out1;

    // ---- Everybody

    public static Speaker Me(Tripping trip) => trip.View.GetComponentInParent<Player>().Who;

    // The friends in sight, or when there is nobody the others, although they are not there.
    public static List<TripCopy> Cast(Tripping trip, TripCopy[] prefabs, int most, Transform parent)
    {
        var cast = new List<TripCopy>();
        foreach (TripFriend friend in trip.Friends)
            if (cast.Count < most && friend.Root.gameObject.activeInHierarchy && IsNear(trip.View, friend.Root.position)) cast.Add(Make(prefabs, friend.Who, friend, parent));
        if (cast.Count > 0) return cast;
        Speaker me = Me(trip);
        List<Vector3> places = Places(trip, most);
        for (int i = 0, who = (int)(trip.Seed % 4u); cast.Count < places.Count && i < prefabs.Length; i++, who = (who + 1) % prefabs.Length)
        {
            if ((Speaker)who == me) continue;
            Vector3 feet = places[cast.Count];
            TripCopy body = Make(prefabs, (Speaker)who, null, parent);
            body.Stand(feet, Quaternion.LookRotation(Vector3.ProjectOnPlane(trip.View.transform.position - feet, Vector3.up)));
            cast.Add(body);
        }
        return cast;
    }

    // In the same room: nothing between, not further than somebody can be recognised.
    static bool IsNear(Camera view, Vector3 feet)
    {
        Vector3 eye = view.transform.position, way = feet + Vector3.up * Eye - eye;
        return way.magnitude < 8f && IsClear(eye, way.normalized, way.magnitude);
    }

    // Somebody at these feet is on the screen now, with this many metres around him.
    public static bool IsInView(Camera view, Vector3 feet, float around = 0.5f)
    {
        Vector3 at = view.transform.InverseTransformPoint(feet + Vector3.up * Eye);
        float high = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad), wide = high * view.aspect;
        return at.z > -around && Mathf.Abs(at.x) < Mathf.Max(0f, at.z) * wide + around * Mathf.Sqrt(1f + wide * wide) && Mathf.Abs(at.y) < Mathf.Max(0f, at.z) * high + 1.2f;
    }

    // Free places before the eyes, the best ones first.
    public static List<Vector3> Places(Tripping trip, int most)
    {
        var places = new List<Vector3>();
        foreach (float far in new[] { 3f, 2.4f, 3.8f, 1.8f })
            foreach (float degrees in new[] { -5f, 21f, -25f, 9f, -14f, 33f, -37f })
            {
                if (places.Count == most) return places;
                if (Floor(trip, degrees, far, out Vector3 feet) && !places.Exists(p => (p - feet).sqrMagnitude < 0.8f)) places.Add(feet);
            }
        return places;
    }

    // The floor this many degrees beside where you look, if somebody can stand there and the real demon stays in sight.
    public static bool Floor(Tripping trip, float degrees, float far, out Vector3 feet)
    {
        Transform view = trip.View.transform;
        Vector3 way = Quaternion.Euler(0f, view.eulerAngles.y + degrees, 0f) * Vector3.forward, eye = view.position;
        feet = eye + way * far;
        if (!IsClear(eye, way, far + Wide) || !Physics.Raycast(feet, Vector3.down, out RaycastHit hit, 2.6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
        feet = hit.point;
        return hit.normal.y > 0.8f && IsFree(feet) && !IsAtDemon(trip.View, feet);
    }

    static bool IsFree(Vector3 feet) => !Physics.CheckCapsule(feet + Vector3.up * (Wide + 0.15f), feet + Vector3.up * 1.6f, Wide, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);

    static bool IsClear(Vector3 from, Vector3 way, float far) => !Physics.Raycast(from, way, out RaycastHit hit, far, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.collider is CharacterController;

    // Within a metre of the real demon, or before him.
    public static bool IsAtDemon(Camera view, Vector3 feet)
    {
        if (House.Now == null || !House.Now.Him.gameObject.activeInHierarchy) return false;
        Vector3 eye = view.transform.position, to = Vector3.ProjectOnPlane(House.Now.Him.transform.position - eye, Vector3.up), him = Vector3.ProjectOnPlane(feet - eye, Vector3.up);
        return (to - him).magnitude < Demon || him.magnitude < to.magnitude && Vector3.Cross(to.normalized, him).magnitude < 0.6f && Vector3.Dot(to, him) > 0f;
    }

    // Through your own eyelids: 1 is shut, and what changes then nobody sees. Every frame again.
    public static void Shut(float shut)
    {
        Shutness = shut;
        if (NightEyes.Now != null) NightEyes.Now.Hold(shut);
    }
    public static float Shutness { get; private set; }
}
