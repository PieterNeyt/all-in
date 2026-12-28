using System;
using UnityEngine;

// Burning and breaking a lock open, as everybody sees it. After Bags, which has put the tool in the hand.
[DefaultExecutionOrder(28)]
public class LockActs : MonoBehaviour
{
    public Sparks Sparks;
    public Transform Flame;

    public static LockActs Now { get; private set; }

    readonly Walker[] walkers = new Walker[Crew.Most];
    WeldAct weld;
    PryAct pry;
    ToothAct tooth;
    Mesh splinter;

    void Awake() => (Now, weld, pry, tooth) = (this, new WeldAct(Sparks, Flame), new PryAct(Splinters()), new ToothAct());

    void Start()
    {
        foreach (OwnBody own in FindObjectsByType<OwnBody>(FindObjectsInactive.Include)) walkers[Array.IndexOf(Crew.Now.Bodies, own.Player)] = own.Gait.Walker;
    }

    void OnDestroy()
    {
        weld.Forget();
        Destroy(splinter);
        if (Now == this) Now = null;
    }

    public Walker WalkerOf(int body) => walkers[body];

    // Which is as in Locks.All.
    public LockAct Of(int which) => which == 1 ? weld : which == 2 ? pry : tooth;

    public void Break(RoomLock hung, int which)
    {
        Of(which).Break(hung);
        if (which == 2) pry.Splinter(hung.transform, 24);
    }

    // Out of the wood of that door.
    public void Splinter(Transform door, int count) => pry.Splinter(door, count);

    void LateUpdate()
    {
        float delta = Time.deltaTime;
        if (delta <= 0f) return;
        weld.Show(delta);
        pry.Show(delta);
        tooth.Show(delta);
    }

    // Bits of the plank: Sparks that do not glow.
    Sparks Splinters()
    {
        Color wood = new Color(0.16f, 0.1f, 0.055f);
        splinter = new Mesh
        {
            name = "Splinter", vertices = new[] { new Vector3(-0.004f, 0f, -0.03f), new Vector3(0.005f, 0f, -0.024f), new Vector3(0f, 0.005f, -0.027f), new Vector3(0.001f, 0.001f, 0.034f) },
            normals = new[] { new Vector3(-0.7f, -0.7f, 0f), new Vector3(0.7f, -0.7f, 0f), Vector3.up, Vector3.up }, colors = new[] { wood, wood, wood * 1.5f, wood }, triangles = new[] { 0, 2, 1, 0, 1, 3, 1, 2, 3, 2, 0, 3 },
        };
        splinter.SetUVs(0, new Vector4[4]);
        splinter.SetUVs(2, new Vector4[4]);
        // Off until it knows what it throws.
        var root = new GameObject("Splinters");
        root.SetActive(false);
        root.transform.SetParent(transform, false);
        Transform one = new GameObject("Splinter").transform;
        one.SetParent(root.transform, false);
        one.gameObject.AddComponent<MeshFilter>().sharedMesh = splinter;
        one.gameObject.AddComponent<MeshRenderer>().sharedMaterial = Sparks.One.GetComponentInChildren<MeshRenderer>(true).sharedMaterial;
        var made = root.AddComponent<Sparks>();
        (made.One, made.Ground, made.Count, made.Speed, made.Lasts) = (one, transform, 30, 2.6f, 1.3f);
        root.SetActive(true);
        return made;
    }
}
