using UnityEngine;

// What is seen of one loose thing on this computer. Its model stands on its origin and looks along z.
public class LootThing : MonoBehaviour, IUsable
{
    const float LeastSolid = 0.1f, Step = 0.22f, Trunk = 0.55f;

    public int Id { get; private set; }
    // BagThing.Extra: which kind of luggage it is.
    public int Kind { get; private set; }
    // Seen from itself.
    public Bounds Bounds { get; private set; }
    // Null for everything that is not the body of somebody.
    public BodyLook Body { get; private set; }

    Renderer[] parts;
    BoxCollider solid;
    string take;
    EggLook egg;
    bool isDrawn = true;

    // In the world, as it lies now.
    public Bounds Box => solid.bounds;

    public string Prompt => Bags.Now.PromptFor(this, take);
    public void Grow(int extra) => egg.Show(extra);
    public void Use(Player player) => Bags.Now.Take(this);

    public static LootThing Make(GameObject model, int id, Good what, int extra = 0)
    {
        GameObject made = Instantiate(model, Vector3.zero, Quaternion.identity);
        if (made.TryGetComponent(out BombPartLook kinds)) kinds.Show(id);
        var thing = made.AddComponent<LootThing>();
        (thing.Id, thing.Kind, thing.take, thing.parts) = (id, extra, "Take the " + Goods.Of(what).Name.ToLowerInvariant() + (Goods.Of(what).Size == Size.Large ? " in both arms" : ""), made.GetComponentsInChildren<Renderer>());
        Bounds all = thing.parts[0].bounds;
        foreach (Renderer part in thing.parts) all.Encapsulate(part.bounds);
        if (made.TryGetComponent(out BodyLook body))
        {
            // Also what is off now: a room that goes dark puts out all of it.
            (thing.Body, thing.parts, all) = (body, made.GetComponentsInChildren<Renderer>(true), body.Lies);
        }
        thing.Bounds = all;
        foreach (Collider old in made.GetComponentsInChildren<Collider>()) Destroy(old);
        thing.solid = made.AddComponent<BoxCollider>();
        thing.egg = made.GetComponent<EggLook>();
        if (Goods.IsPart(what)) made.AddComponent<PartLook>().What = what;
        // Small things get a little more to hit.
        (thing.solid.center, thing.solid.size) = (all.center, Vector3.Max(all.size, Vector3.one * LeastSolid));
        // One steps over a body, and past its arms.
        if (body != null) (thing.solid.center, thing.solid.size) = (new Vector3(all.center.x, Step / 2f, all.center.z), new Vector3(Mathf.Min(all.size.x, Trunk), Step, all.size.z));
        return thing;
    }

    // In a room that is not seen, or in a drawer that is shut, there is nothing to draw.
    public void Show(bool isSolid, bool draws)
    {
        if (solid.enabled != isSolid) solid.enabled = isSolid;
        if (isDrawn == draws) return;
        isDrawn = draws;
        foreach (Renderer part in parts) part.forceRenderingOff = !draws;
    }

    // In the hand, from 0 to 1.
    public void Shake(float size)
    {
        float time = Time.time * 70f;
        transform.position += transform.rotation * new Vector3(Mathf.Sin(time), Mathf.Sin(time * 1.31f + 1f), Mathf.Sin(time * 0.83f + 2f)) * (0.0025f * size);
        transform.rotation *= Quaternion.Euler(0f, 0f, Mathf.Sin(time * 1.13f) * 1.5f * size);
    }

    // Once more over what is drawn of it, for this frame.
    public void Glow(Material glow, Camera view)
    {
        if (!isDrawn) return;
        foreach (Renderer part in parts)
        {
            if (!part.gameObject.activeInHierarchy) continue;
            RenderParams way = Focus.Way(glow, view, part.bounds);
            Mesh mesh = part.GetComponent<MeshFilter>().sharedMesh;
            for (int i = 0; i < mesh.subMeshCount; i++) Graphics.RenderMesh(way, mesh, i, part.localToWorldMatrix);
        }
    }

    // It came into another room: that room may have switched it on or off by itself.
    public void Forget()
    {
        isDrawn = true;
        foreach (Renderer part in parts) part.forceRenderingOff = false;
    }
}
