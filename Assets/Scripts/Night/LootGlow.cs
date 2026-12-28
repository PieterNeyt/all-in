using UnityEngine;
using UnityEngine.Rendering;

// Hold the focus key in the night: all goes a little darker, and loot in this room glows with a clear edge around it, only what can be seen, with its price at the piece you look at.
// What is rare is brighter. Only on this computer.
// After Bags has put everything in its place, before the glow of a trip.
[DefaultExecutionOrder(44)]
public class LootGlow : MonoBehaviour
{
    const float Comes = 0.25f, Goes = 0.35f, LookEvery = 0.1f;
    // In degrees past the edge of a thing, and how much the one that has the tag is ahead.
    const float Aims = 3f, Stays = 1.5f;
    const int Queue = 3901;
    // The nights are dark already.
    const float Darkens = 0.55f, Power = 2.4f, PowerRare = 3.2f, Edge = 1.8f, EdgeRare = 2.6f, EdgeWide = 4f, EdgeWideRare = 5.5f;
    static readonly int StrengthOf = Shader.PropertyToID("_FocusStrength"), PowerOf = Shader.PropertyToID("_Power"), GrowOf = Shader.PropertyToID("_Grow"), TestOf = Shader.PropertyToID("_Test");
    static readonly Color Warm = new Color(1f, 0.55f, 0.18f), Bright = new Color(1f, 0.72f, 0.3f);

    Material glow, glowRare, edge, edgeRare;
    PriceTag price;
    BagThing aimed;
    float untilLook;

    // From 0 to 1, for whatever else comes with it.
    public static float Strength { get; private set; }

    // The key is down, and whoever plays here can look around.
    public static bool IsHeld => Crew.Now.Mine.HasControl && !Keys.IsChoosing && Keys.Held(Do.Focus);

    static Transform Eye => Crew.Now.View.transform;

    void Start()
    {
        (glow, glowRare) = (Glow(Warm, Power, 0f, CompareFunction.LessEqual, Queue), Glow(Warm, PowerRare, 0f, CompareFunction.LessEqual, Queue));
        // After all that glows itself, so that it is only around it.
        (edge, edgeRare) = (Glow(Bright, Edge, EdgeWide, CompareFunction.LessEqual, Queue + 1), Glow(Bright, EdgeRare, EdgeWideRare, CompareFunction.LessEqual, Queue + 1));
        price = PriceTag.Make(transform);
    }

    void OnDestroy()
    {
        foreach (Material one in new[] { glow, glowRare, edge, edgeRare }) Destroy(one);
        Strength = 0f;
    }

    public static Material Glow(Color colour, float power, float grow, CompareFunction test, int queue)
    {
        var made = new Material(Crew.Now.Glow) { renderQueue = queue, color = colour };
        made.SetFloat(PowerOf, power);
        made.SetFloat(GrowOf, grow);
        made.SetFloat(TestOf, (float)test);
        return made;
    }

    void LateUpdate()
    {
        bool isHeld = IsHeld;
        Strength = Mathf.MoveTowards(Strength, isHeld ? 1f : 0f, Time.unscaledDeltaTime / (isHeld ? Comes : Goes));
        if (Strength == 0f)
        {
            (aimed, untilLook) = (null, 0f);
            price.Hide();
            return;
        }
        Shader.SetGlobalFloat(StrengthOf, Strength);
        Focus.Darken(Crew.Now.View, Strength * Darkens);
        foreach (BagThing thing in Bags.Now.State.Things)
        {
            if (!IsHere(thing)) continue;
            LootThing seen = Bags.Now.ThingOf(thing.Id);
            bool isRare = Goods.IsRare(thing.What);
            seen.Glow(isRare ? glowRare : glow, Crew.Now.View);
            seen.Glow(isRare ? edgeRare : edge, Crew.Now.View);
        }
        if ((untilLook -= Time.unscaledDeltaTime) <= 0f)
        {
            untilLook = LookEvery;
            aimed = Aim();
        }
        if (aimed == null || !IsHere(aimed)) price.Hide();
        else price.Show(BagRules.WorthOf(aimed), Bags.Now.ThingOf(aimed.Id).Box, Crew.Now.View, Strength);
    }

    static bool IsHere(BagThing thing) => !thing.IsCarried && thing.At.Room == House.Now.Here && Goods.IsLoot(thing.What) && Bags.Now.ThingOf(thing.Id) != null;

    // The nearest to the middle of the view. Only what would win is looked at with a ray.
    BagThing Aim()
    {
        Vector3 eye = Eye.position, ahead = Eye.forward;
        BagThing best = null;
        float least = Aims;
        foreach (BagThing thing in Bags.Now.State.Things)
        {
            if (!IsHere(thing)) continue;
            LootThing seen = Bags.Now.ThingOf(thing.Id);
            Bounds box = seen.Box;
            Vector3 way = box.center - eye;
            float off = Vector3.Angle(ahead, way) - Mathf.Atan2(box.extents.magnitude * 0.7f, way.magnitude) * Mathf.Rad2Deg;
            if (aimed != null && thing.Id == aimed.Id) off -= Stays;
            if (off >= least || !CanSee(eye, seen, box)) continue;
            (best, least) = (thing, off);
        }
        return best;
    }

    // Its middle or its top. What it lies in or against is not in the way, a door or a lid that is shut is.
    static bool CanSee(Vector3 eye, LootThing thing, Bounds box) => thing.Prompt != "" && (IsFree(eye, box.center, box) || IsFree(eye, box.center + Vector3.up * (box.extents.y * 0.9f), box));

    static bool IsFree(Vector3 eye, Vector3 place, Bounds box)
    {
        Vector3 way = place - eye;
        return !Bags.Hits(eye, way.normalized, way.magnitude, out RaycastHit hit) || (box.ClosestPoint(hit.point) - hit.point).sqrMagnitude < TouchRules.Lies * TouchRules.Lies;
    }
}
