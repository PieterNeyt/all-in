using UnityEngine;

// The body of whoever died: flat on its back on the floor, or limp over a shoulder. Made by DeadFriends.
public class BodyLook : MonoBehaviour
{
    // From the middle between two shoulders to where it hangs, over the shoulder itself, and how far it stays off the floor.
    const float BesideHead = 0.15f, OnShoulder = 0.06f, OffFloor = 0.1f;
    // Seen from the own eyes: low on the right, a little ahead, or it would hang behind the view.
    static readonly Vector3 Own = new Vector3(0.31f, -0.24f, 0.12f);
    static readonly Quaternion Clasp = Quaternion.LookRotation(Vector3.up, Vector3.right);

    public GameObject Lying, Carried;
    // Lying, after Gerald took the head on the last day. Of whom it is.
    public GameObject Headless;
    public int Who;
    // The open wounds. Films of blood turn to wine by themselves.
    public GameObject[] Torn;
    // Of Carried: half as wide, how far it hangs down, and the front of the legs where a hand holds them.
    public float Half, Low;
    public Vector3 Legs;

    // What is hit and stepped over: arms and legs do not count.
    public Bounds Lies => Lying.GetComponent<Renderer>().bounds;

    public void Lie(bool isLying)
    {
        Lying.SetActive(isLying);
        Carried.SetActive(!isLying);
        Behead();
    }

    bool IsHeadless => Settings.Gore.IsOn && Lying.activeSelf && LordHunt.Now != null && LordHunt.Now.State.Heads.Contains(Who);

    void Behead()
    {
        if (Headless.activeSelf == IsHeadless) return;
        Headless.SetActive(IsHeadless);
        Lying.GetComponent<MeshRenderer>().enabled = !Headless.activeSelf;
    }

    void Update()
    {
        Behead();
        foreach (GameObject wound in Torn) if (wound.activeSelf != Settings.Gore.IsOn) wound.SetActive(Settings.Gore.IsOn);
    }

    // Over the right shoulder of somebody else, or as whoever carries it sees it himself.
    public void Hang(Walker walker, Quaternion heading)
    {
        Vector3 shoulder = walker.Arms[1].Upper.position, middle = walker.transform.position;
        float aside = Mathf.Max(Vector3.Dot(shoulder - middle, heading * Vector3.right), BesideHead + Half);
        Vector3 place = middle + heading * Vector3.right * aside + heading * Vector3.forward * Vector3.Dot(shoulder - middle, heading * Vector3.forward);
        place.y = shoulder.y + OnShoulder;
        Hang(walker, heading, place, Mathf.Min(1f, (place.y - middle.y - OffFloor) / Low));
    }

    public void HangOwn(Walker walker, Quaternion heading, Vector3 eye) => Hang(walker, heading, eye + heading * Own, 1f);

    void Hang(Walker walker, Quaternion heading, Vector3 place, float size)
    {
        transform.SetPositionAndRotation(place, heading);
        transform.localScale = Vector3.one * size;
        walker.Has(1, transform.TransformPoint(Legs), heading * Clasp, false);
    }
}
