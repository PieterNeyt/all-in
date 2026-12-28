using UnityEngine;

// One moment of a vampire. Everything in places of the crypt, but the chest, which turns on the hips.
public class VampirePose
{
    public Vector3 Hips, Eyes;
    public Quaternion Turn = Quaternion.identity, Chest = Quaternion.identity, Head = Quaternion.identity;
    // Degrees that his mouth is open, and how much his arms and legs tremble.
    public float Jaw;
    // Where his teeth are, and how much that counts: the body follows the mouth.
    public Vector3 Mouth;
    public float Bites;
    // Knees and elbows are ways, not places.
    public readonly Vector3[] Ankles = new Vector3[2], Knees = new Vector3[2], Wrists = new Vector3[2], Elbows = new Vector3[2];
    public readonly Quaternion[] Feet = { Quaternion.identity, Quaternion.identity }, Hands = { Quaternion.identity, Quaternion.identity };
    // From 0, stretched, to 1, a fist.
    public readonly float[] Curl = new float[2];

    // From one to the other, into this one.
    public void Between(VampirePose a, VampirePose b, float t)
    {
        (Hips, Eyes, Mouth) = (Vector3.Lerp(a.Hips, b.Hips, t), Vector3.Lerp(a.Eyes, b.Eyes, t), Vector3.Lerp(a.Mouth, b.Mouth, t));
        (Turn, Chest, Head) = (Quaternion.Slerp(a.Turn, b.Turn, t), Quaternion.Slerp(a.Chest, b.Chest, t), Quaternion.Slerp(a.Head, b.Head, t));
        (Jaw, Bites) = (Mathf.Lerp(a.Jaw, b.Jaw, t), Mathf.Lerp(a.Bites, b.Bites, t));
        for (int k = 0; k < 2; k++)
        {
            (Ankles[k], Knees[k], Wrists[k], Elbows[k]) = (Vector3.Lerp(a.Ankles[k], b.Ankles[k], t), Vector3.Slerp(a.Knees[k], b.Knees[k], t), Vector3.Lerp(a.Wrists[k], b.Wrists[k], t), Vector3.Slerp(a.Elbows[k], b.Elbows[k], t));
            (Feet[k], Hands[k], Curl[k]) = (Quaternion.Slerp(a.Feet[k], b.Feet[k], t), Quaternion.Slerp(a.Hands[k], b.Hands[k], t), Mathf.Lerp(a.Curl[k], b.Curl[k], t));
        }
    }
}

// All parts of one vampire in the scene, measured from VampireModel. The root stands on the origin of the crypt.
public class VampireRig
{
    const float Straight = 0.992f, NeckGives = 82f;
    // Between the lips, from the joint of the head.
    static readonly Vector3 Lips = new Vector3(0f, 0.075f, 0.1f);

    public readonly Transform Root, Hips, Chest, Head, Jaw, Tail;
    public readonly Transform[] Eyes, UpperLegs, LowerLegs, Feet, UpperArms, LowerArms, Hands, Fingers, Tips, Thumbs;
    readonly float leg, arm;

    public VampireRig(Transform root)
    {
        (Root, Hips) = (root, root.Find("Hips"));
        Chest = Hips.Find("Chest");
        Head = Chest.Find("Head");
        (Jaw, Tail) = (Head.Find("Jaw"), Head.Find("Tail"));
        Transform[] Both(Transform[] parents, string name) => new[] { parents[0].Find(name + " L"), parents[1].Find(name + " R") };
        Transform[] hips = { Hips, Hips }, chest = { Chest, Chest }, head = { Head, Head };
        Eyes = Both(head, "Eye");
        LowerLegs = Both(UpperLegs = Both(hips, "Upper leg"), "Lower leg");
        Feet = Both(LowerLegs, "Foot");
        LowerArms = Both(UpperArms = Both(chest, "Upper arm"), "Lower arm");
        Hands = Both(LowerArms, "Hand");
        Tips = Both(Fingers = Both(Hands, "Fingers"), "Fingertips");
        Thumbs = Both(Hands, "Thumb");
        (leg, arm) = (LowerLegs[0].localPosition.magnitude, LowerArms[0].localPosition.magnitude);
    }

    public void Put(VampirePose now)
    {
        Hips.SetLocalPositionAndRotation(now.Hips, now.Turn);
        Chest.localRotation = now.Chest;
        Quaternion room = Root.rotation;
        Head.rotation = Quaternion.RotateTowards(Chest.rotation, room * now.Head, NeckGives);
        Jaw.localRotation = Quaternion.Euler(now.Jaw, 0f, 0f);
        if (now.Bites > 0f) Hips.position += (Root.TransformPoint(now.Mouth) - Head.TransformPoint(Lips)) * now.Bites;
        // The feet have the last word.
        for (int i = 0; i < 4; i++)
            for (int k = 0; k < 2; k++)
            {
                Vector3 way = Root.TransformPoint(now.Ankles[k]) - UpperLegs[k].position;
                float far = way.magnitude, most = 2f * leg * Straight;
                if (far > most) Hips.position += way * (1f - most / far);
            }
        for (int k = 0; k < 2; k++)
        {
            Eyes[k].localRotation = Quaternion.RotateTowards(Quaternion.identity, Quaternion.Inverse(Head.rotation) * Quaternion.LookRotation(Root.TransformPoint(now.Eyes) - Eyes[k].position), 30f);
            Reach(UpperLegs[k], LowerLegs[k], Root.TransformPoint(now.Ankles[k]), room * now.Knees[k], leg, 1f);
            Feet[k].rotation = room * now.Feet[k];
            Reach(UpperArms[k], LowerArms[k], Root.TransformPoint(now.Wrists[k]), room * now.Elbows[k], arm, -1f);
            Hands[k].rotation = room * now.Hands[k];
            float side = k == 0 ? -1f : 1f;
            Fingers[k].localRotation = Quaternion.Euler(0f, 0f, -side * Mathf.Lerp(4f, 82f, now.Curl[k]));
            Tips[k].localRotation = Quaternion.Euler(0f, 0f, -side * Mathf.Lerp(10f, 96f, now.Curl[k]));
            Thumbs[k].localRotation = Quaternion.Slerp(Quaternion.Euler(-42f, 0f, -side * 14f), Quaternion.Euler(-10f, 0f, -side * 62f), now.Curl[k]);
        }
    }

    // Two bones of the same length. Bends towards the pole; the front of the joint goes that way (1) or away from it (-1).
    static void Reach(Transform upper, Transform lower, Vector3 to, Vector3 pole, float bone, float front)
    {
        Vector3 from = upper.position, way = to - from;
        float far = Mathf.Clamp(way.magnitude, 0.05f * bone, 2f * bone * 0.9995f), half = far / 2f;
        way.Normalize();
        Vector3 side = Vector3.ProjectOnPlane(pole, way).normalized, middle = from + way * half + side * Mathf.Sqrt(bone * bone - half * half), end = from + way * far;
        upper.rotation = Along(middle - from, side * front);
        lower.rotation = Along(end - middle, side * front);
    }

    static Quaternion Along(Vector3 bone, Vector3 front) => Quaternion.LookRotation(Vector3.ProjectOnPlane(front, bone), -bone);
}

// The lower half of his night shirt: rings of cloth around both legs that follow them, and hang back a little when he goes fast.
public class VampireShirt
{
    // As VampireModel makes it: first the outside, row after row, then the same once more for the inside.
    public const int Rows = 8, Columns = 29;
    const float Long = 0.7f, Lags = 0.055f, Settles = 7f;

    readonly Mesh mesh;
    readonly VampireRig rig;
    readonly Vector3[] points = new Vector3[Rows * Columns * 2], normals = new Vector3[Rows * Columns * 2];
    Vector3 last, lag;

    public VampireShirt(VampireRig rig, MeshFilter filter)
    {
        (this.rig, mesh) = (rig, filter.mesh);
        mesh.MarkDynamic();
    }

    public void Forget() => Object.Destroy(mesh);

    public void Show(float delta)
    {
        Transform root = rig.Root;
        Vector3 hips = root.InverseTransformPoint(rig.Hips.position), speed = delta > 0f ? (hips - last) / delta : Vector3.zero;
        last = hips;
        lag = Vector3.Lerp(lag, Vector3.ClampMagnitude(speed, 4f) * -Lags, delta * Settles);
        Quaternion turn = Quaternion.Inverse(root.rotation) * rig.Hips.rotation;
        Vector3 right = turn * Vector3.right, up = turn * Vector3.up, ahead = turn * Vector3.forward;
        for (int r = 0; r < Rows; r++)
        {
            float f = r / (Rows - 1f);
            Vector3 left = On(0, f * Long), other = On(1, f * Long), across = other - left;
            float wide = Mathf.Lerp(0.098f, 0.155f, f);
            for (int c = 0; c < Columns; c++)
            {
                float angle = c * 2f * Mathf.PI / (Columns - 1f);
                Vector3 way = right * Mathf.Cos(angle) + ahead * Mathf.Sin(angle);
                float side = Mathf.SmoothStep(0f, 1f, 0.5f + 4f * Vector3.Dot(way, across)), fold = 0.012f * f * Mathf.Sin(angle * 9f) + 0.007f * f * Mathf.Sin(angle * 14f + 2f);
                Vector3 low = Vector3.Lerp(left, other, side) + way * (wide + fold) + lag * (f * f);
                // The hem is worn away, further on one side.
                low += up * (f * f * (0.05f * Mathf.Abs(Mathf.Sin(angle * 6.5f)) + 0.05f * Mathf.Sin(angle + 0.6f)));
                Vector3 waist = hips + up * 0.09f + right * (Mathf.Cos(angle) * 0.112f) + ahead * (Mathf.Sin(angle) * 0.095f);
                points[r * Columns + c] = Vector3.Lerp(waist, low, Mathf.SmoothStep(0f, 1f, f * 2.6f));
            }
        }
        int half = Rows * Columns;
        for (int r = 0; r < Rows; r++)
            for (int c = 0; c < Columns; c++)
            {
                int i = r * Columns + c, before = r * Columns + (c == 0 ? Columns - 2 : c - 1), after = r * Columns + (c == Columns - 1 ? 1 : c + 1);
                Vector3 down = points[Mathf.Min(r + 1, Rows - 1) * Columns + c] - points[Mathf.Max(r - 1, 0) * Columns + c], outward = Vector3.Cross(points[after] - points[before], down).normalized;
                (normals[i], normals[i + half]) = (outward, -outward);
                points[i + half] = points[i] - outward * 0.006f;
            }
        mesh.SetVertices(points);
        mesh.SetNormals(normals);
        mesh.RecalculateBounds();
    }

    // So many metres down a leg, in the room.
    Vector3 On(int k, float far)
    {
        Vector3 hip = rig.UpperLegs[k].position, knee = rig.LowerLegs[k].position, ankle = rig.Feet[k].position;
        float thigh = (knee - hip).magnitude;
        return rig.Root.InverseTransformPoint(far < thigh ? Vector3.Lerp(hip, knee, far / thigh) : Vector3.Lerp(knee, ankle, (far - thigh) / (ankle - knee).magnitude));
    }
}
