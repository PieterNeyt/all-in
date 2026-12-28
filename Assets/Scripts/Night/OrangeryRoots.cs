using UnityEngine;

// One of the roots of the orangery comes over the stones to whoever plays here, stops before his shoes and goes back. Every computer by itself, so nothing is sent, and it touches nobody.
public class OrangeryRoots : MonoBehaviour
{
    const int Points = 14, Around = 5;
    // Seconds before the first one and between two, metres a second there and back, how long it lies still, and how far from his feet.
    const float First = 7f, Least = 38f, Most = 70f, Creeps = 0.6f, Returns = 1.3f, Waits = 2.6f, Before = 0.5f;
    const float Longest = 3.9f, Shortest = 1f, Thick = 0.042f, Bends = 0.16f, Lies = 0.022f;
    static readonly Color Bark = new Color(0.055f, 0.042f, 0.03f);

    public Room Room;
    // In the middle of the bed on the floor, and how far its edge is.
    public Transform Tree;
    public float Edge;
    public MeshFilter Root;

    RopeMesh rope;
    float untilNext = First, reach, grown, waited, seed;
    bool isOut;
    Quaternion way;

    void Awake()
    {
        rope = new RopeMesh(new[] { (Points, Around, Bark) }, new Bounds(Vector3.zero, Vector3.one * 12f));
        Root.sharedMesh = rope.Mesh;
        Root.gameObject.SetActive(false);
    }

    void OnDestroy() => Destroy(rope.Mesh);

    void Update()
    {
        Player me = Crew.Now.Mine;
        bool isHere = Room.IsShown && Crew.Now.At(Crew.Now.Me).Room == NightRooms.NumberOf(Room.Name);
        if (!isHere)
        {
            (isOut, grown, untilNext) = (false, 0f, Mathf.Max(untilNext, First));
            if (Root.gameObject.activeSelf) Root.gameObject.SetActive(false);
            return;
        }
        if (grown == 0f && !isOut)
        {
            untilNext -= Time.deltaTime;
            // Not while he works at something.
            if (untilNext < 0f && me.EyeAt == null) Begin(me.transform.position);
            return;
        }
        float before = grown;
        if (isOut && grown < reach) grown = Mathf.MoveTowards(grown, reach, Creeps * Time.deltaTime * (0.35f + Mathf.PerlinNoise(Time.time * 1.7f, seed)));
        else if (isOut) isOut = (waited += Time.deltaTime) < Waits;
        else grown = Mathf.MoveTowards(grown, 0f, Returns * Time.deltaTime);
        Root.gameObject.SetActive(grown > 0f);
        Lay();
        if (grown != before) Mixer.Here.Keep("Roots creep", Root.transform, isOut ? 0.8f : 1f, isOut ? 1f : 1.25f);
    }

    void Begin(Vector3 feet)
    {
        untilNext = Random.Range(Least, Most);
        Vector3 to = Tree.InverseTransformPoint(feet);
        to.y = 0f;
        reach = Mathf.Min(Longest, to.magnitude - Edge - Before);
        if (reach < Shortest) return;
        (isOut, waited, seed, way) = (true, 0f, Random.Range(0f, 50f), Quaternion.LookRotation(to));
    }

    // Over the edge of the bed, down, and then along the floor.
    void Lay()
    {
        RopeMesh.Cord cord = rope.Cords[0];
        const float down = 0.42f;
        float length = down + grown;
        for (int i = 0; i < Points; i++)
        {
            float t = i / (Points - 1f), on = length * t, far = on - down;
            float aside = Bends * Mathf.Sin(far * 3.1f + seed) * Mathf.Clamp01(far) + 0.03f * Mathf.Sin(Time.time * 6f + seed) * t * t;
            Vector3 at = far < 0f ? new Vector3(0f, Lies - far, Edge + 0.06f) : new Vector3(aside, Lies + 0.02f * Mathf.Abs(Mathf.Sin(far * 5f)), Edge + 0.1f + far);
            cord.Path[i] = way * at;
            cord.Wide[i] = Thick * Mathf.Pow(1f - t, 0.6f) * Mathf.Clamp01(0.3f + grown);
        }
        rope.Show();
    }
}
