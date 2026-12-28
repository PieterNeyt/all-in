using UnityEngine;
using UnityEngine.Rendering;

// A friend of card. Every flap is a bone that turns around its crease: flat he is a picture, folded he is a spider with the face outside.
public class PaperSpider
{
    public const int Legs = 8;
    // Flaps by number: face, jaw, chest, belly, hips, and then three for each leg: upper, lower, end.
    const int Jaw = 1, Chest = 2, Belly = 3, Hips = 4, First = 5;
    // Nothing folds further, because paper has a thickness.
    const float Shut = 173f;

    public readonly GameObject Root;
    public readonly float Tall;
    readonly TripSkins.Card card;
    readonly Transform[] flaps;
    readonly SkinnedMeshRenderer skin;

    // From 0 to 1 for the jaw, the trunk in three, and every leg.
    public float Gapes;
    public readonly float[] Trunk = new float[3], Leg = new float[Legs];
    // In the world: where the end of each leg stands, and which way is away from what it stands on.
    public readonly Vector3[] Feet = new Vector3[Legs];
    public Vector3 Away;
    public float Size = 1f;

    public PaperSpider(Speaker who, Transform parent)
    {
        card = TripSkins.Now.Cards[(int)who];
        Tall = card.Tall;
        Root = new GameObject("Trip paper");
        Root.transform.SetParent(parent, false);
        flaps = new Transform[card.Flaps.Length];
        for (int i = 0; i < flaps.Length; i++)
        {
            TripSkins.Flap flap = card.Flaps[i];
            flaps[i] = new GameObject(flap.Name).transform;
            flaps[i].SetParent(i == 0 ? Root.transform : flaps[flap.Parent], false);
            flaps[i].localPosition = i == 0 ? Vector3.zero : flap.Hinge - card.Flaps[flap.Parent].Hinge;
        }
        skin = Root.AddComponent<SkinnedMeshRenderer>();
        (skin.sharedMesh, skin.sharedMaterial, skin.bones, skin.rootBone, skin.quality, skin.localBounds, skin.shadowCastingMode) = (card.Mesh, TripSkins.Now.Clay, flaps, flaps[0], SkinQuality.Bone1, new Bounds(Vector3.zero, Vector3.one * 3f), ShadowCastingMode.On);
    }

    // How high the middle of the face is above the ground when he stands.
    public float FaceHigh => card.Flaps[0].Hinge.y;

    // Left or right, and in front or behind: in which direction leg i goes from the body, along the picture.
    public static Vector2 Out(int i)
    {
        float side = i / 2 % 2 == 0 ? -1f : 1f;
        float turn = i < 4 ? (i % 2 == 0 ? 12f : 52f) : (i % 2 == 0 ? -58f : -20f);
        return new Vector2(side * Mathf.Cos(turn * Mathf.Deg2Rad), Mathf.Sin(turn * Mathf.Deg2Rad));
    }

    // The turn that takes a flap from how it lies in the picture to this way, with its print outside.
    static Quaternion Turned(Vector3 flat, Vector3 way, Vector3 outside) => Quaternion.LookRotation(Vector3.ProjectOnPlane(outside, way).normalized, way) * Quaternion.Inverse(Quaternion.LookRotation(Vector3.forward, flat));

    // The middle of the face here; z of the turn is where it looks, y its crown.
    public void Pose(Vector3 face, Quaternion turn)
    {
        Root.transform.SetPositionAndRotation(face, turn);
        Root.transform.localScale = Vector3.one * Size;
        flaps[Jaw].localRotation = Quaternion.Euler(64f * Gapes, 0f, 0f);
        flaps[Chest].localRotation = Quaternion.Euler(Shut * Trunk[0], 0f, 0f);
        flaps[Belly].localRotation = Quaternion.Euler(-Shut * Trunk[1], 0f, 0f);
        flaps[Hips].localRotation = Quaternion.Euler(Shut * Trunk[2], 0f, 0f);
        for (int i = 0; i < Legs; i++) Stretch(i);
    }

    // The three flaps lie in one plane: the knee sticks out, the end comes down.
    void Stretch(int i)
    {
        int n = First + i * 3;
        Vector3 a = card.Flaps[n + 1].Hinge - card.Flaps[n].Hinge, b = card.Flaps[n + 2].Hinge - card.Flaps[n + 1].Hinge, c = card.Tips[i] - card.Flaps[n + 2].Hinge;
        for (int k = 0; k < 3; k++) flaps[n + k].localRotation = Quaternion.identity;
        float fold = Leg[i];
        if (fold <= 0f) return;
        Vector3 from = flaps[n].position, foot = Feet[i], flat = Vector3.ProjectOnPlane(foot - from, Away).normalized;
        float la = a.magnitude * Size, lb = b.magnitude * Size, lc = c.magnitude * Size;
        // The last piece stands steeply on its point.
        Vector3 wrist = foot + (Away * 0.86f - flat * 0.5f) * lc, way = wrist - from;
        float far = Mathf.Clamp(way.magnitude, Mathf.Abs(la - lb) + 0.01f, la + lb - 0.002f), bend = Mathf.Acos(Mathf.Clamp((la * la + far * far - lb * lb) / (2f * la * far), -1f, 1f));
        way.Normalize();
        Vector3 up = Vector3.ProjectOnPlane(Away, way).normalized, knee = from + (way * Mathf.Cos(bend) + up * Mathf.Sin(bend)) * la, end = from + way * far;
        Turn(n, Turned(a, (knee - from).normalized, Away + flat * 0.2f), fold);
        Turn(n + 1, Turned(b, (end - knee).normalized, Away + flat), fold);
        Turn(n + 2, Turned(c, (foot - end).normalized, Away * 0.3f + flat), fold);
    }

    // One crease each: from flat to folded is a single turn around the hinge.
    void Turn(int n, Quaternion wanted, float fold) => flaps[n].rotation = Quaternion.SlerpUnclamped(flaps[n].parent.rotation, wanted, fold);

    public void Show(bool isShown) => skin.enabled = isShown;

}
