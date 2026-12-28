using System.Collections.Generic;
using UnityEngine;

// Yourself in the mirror door: a copy of your own body in a dark place of its own, a little later than you are. Only drawn while you stand before the glass and look at it, a few times in a second.
public class MirrorSelf : MonoBehaviour
{
    // The picture in metres and points, how far away it stops, and how often it is drawn.
    const float Wide = 0.95f, High = 1.9f, Furthest = 5.5f, Often = 1f / 15f;
    const int Points = 192;
    // How many pictures it is behind.
    const int Late = 6;
    public static readonly Vector3 Place = new Vector3(300f, -420f, 0f);

    public MirrorDoor Door;
    public Camera Eye;
    public Light[] Lamps;

    Transform head;
    readonly List<(Transform mine, Transform his)> pairs = new List<(Transform, Transform)>();
    // In a ring: where every part was.
    (Vector3 at, Quaternion turn)[][] before;
    GameObject copy;
    Renderer glass;
    RenderTexture picture;
    float untilNext;
    int made;

    void Awake()
    {
        glass = Door.Self.GetComponent<Renderer>();
        picture = new RenderTexture(Points, Points * 2, 16) { name = "Yourself" };
        glass.material.mainTexture = picture;
        (Eye.targetTexture, Eye.enabled, Eye.orthographic, Eye.orthographicSize, Eye.aspect) = (picture, false, true, High / 2f, Wide / High);
        Switch(false);
    }

    void OnDestroy()
    {
        picture.Release();
        Destroy(picture);
    }

    void Switch(bool isOn)
    {
        glass.enabled = isOn;
        foreach (Light lamp in Lamps) lamp.enabled = isOn;
        if (copy != null) copy.SetActive(isOn);
        if (!isOn) (Eye.enabled, made) = (false, 0);
    }

    public void Show(bool isHere, float opening)
    {
        Transform view = Crew.Now.View.transform;
        Vector3 eye = Door.transform.InverseTransformPoint(view.position);
        bool isSeen = isHere && opening < MirrorDoor.Tears && eye.z > 0.3f && eye.magnitude < Furthest && Vector3.Dot(view.forward, Door.transform.forward) < -0.3f;
        if (isSeen && copy == null) Make();
        if (isSeen != glass.enabled) Switch(isSeen);
        if (!isSeen) return;
        // Half as large on the glass as you are, straight before you: that is where a mirror shows you.
        float middle = (High / 2f + eye.y) / 2f;
        Door.Self.position = Door.transform.TransformPoint(Mathf.Clamp(eye.x, -0.5f, 0.5f), middle, Door.transform.InverseTransformPoint(Door.Self.position).z);
        Door.Self.localScale = new Vector3(Wide / 2f, High / 2f, 1f);
        untilNext -= Time.deltaTime;
        Eye.enabled = untilNext <= 0f;
        if (!Eye.enabled) return;
        untilNext = Often;
        Follow();
    }

    void Make()
    {
        Walker real = Crew.Now.Mine.GetComponentInChildren<OwnBody>(true).Gait.Walker;
        copy = Instantiate(TripSkins.Now.Friends[Crew.Now.Me], transform);
        copy.name = "Yourself in the mirror";
        House.Mark(copy.transform, -1);
        Pair(copy.transform, real.transform);
        head = pairs.Find(p => p.his == real.Head).mine;
        before = new (Vector3, Quaternion)[Late][];
        for (int i = 0; i < Late; i++) before[i] = new (Vector3, Quaternion)[pairs.Count];
    }

    void Pair(Transform mine, Transform his)
    {
        pairs.Add((mine, his));
        foreach (Transform part in mine)
        {
            Transform other = his.Find(part.name);
            if (other != null) Pair(part, other);
        }
    }

    void Follow()
    {
        (Vector3 at, Quaternion turn)[] now = before[made % Late];
        // Where the body stands goes with the door: its own middle is at Place.
        now[0] = (Vector3.zero, Quaternion.Inverse(Door.transform.rotation) * pairs[0].his.rotation);
        for (int i = 1; i < now.Length; i++) now[i] = (pairs[i].his.localPosition, pairs[i].his.localRotation);
        made++;
        (Vector3 at, Quaternion turn)[] shown = before[made < Late ? 0 : made % Late];
        copy.transform.SetPositionAndRotation(Place, shown[0].turn);
        for (int i = 1; i < shown.Length; i++) pairs[i].mine.SetLocalPositionAndRotation(shown[i].at, shown[i].turn);
        head.localScale = Vector3.one * Visitors.HeadOf(Crew.Now.Me);
        // From the glass, towards who stands before it.
        Eye.transform.SetPositionAndRotation(Place + new Vector3(0f, High / 2f, -2f), Quaternion.identity);
    }
}
