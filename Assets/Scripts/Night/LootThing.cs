using UnityEngine;

// What is seen of one loose thing on this computer. Its model stands on its origin and looks along z.
public class LootThing : MonoBehaviour, IUsable
{
    const float LeastSolid = 0.1f;

    public int Id { get; private set; }
    // Seen from itself.
    public Bounds Bounds { get; private set; }

    Renderer[] parts;
    BoxCollider solid;
    string take;
    EggLook egg;
    bool isDrawn = true;

    public string Prompt => Bags.Now.PromptFor(this, take);
    public void Grow(int extra) => egg.Show(extra);
    public void Use(Player player) => Bags.Now.Take(this);

    public static LootThing Make(GameObject model, int id, Good what)
    {
        GameObject made = Instantiate(model, Vector3.zero, Quaternion.identity);
        var thing = made.AddComponent<LootThing>();
        (thing.Id, thing.take, thing.parts) = (id, "Take the " + Goods.Of(what).Name.ToLowerInvariant() + (Goods.Of(what).Size == Size.Large ? " in both arms" : ""), made.GetComponentsInChildren<Renderer>());
        Bounds all = thing.parts[0].bounds;
        foreach (Renderer part in thing.parts) all.Encapsulate(part.bounds);
        thing.Bounds = all;
        foreach (Collider old in made.GetComponentsInChildren<Collider>()) Destroy(old);
        thing.solid = made.AddComponent<BoxCollider>();
        thing.egg = made.GetComponent<EggLook>();
        // Small things get a little more to hit.
        (thing.solid.center, thing.solid.size) = (all.center, Vector3.Max(all.size, Vector3.one * LeastSolid));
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

    // It came into another room: that room may have switched it on or off by itself.
    public void Forget()
    {
        isDrawn = true;
        foreach (Renderer part in parts) part.forceRenderingOff = false;
    }
}
