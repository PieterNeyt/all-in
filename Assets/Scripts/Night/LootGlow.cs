using UnityEngine;
using UnityEngine.Rendering;

// Hold the focus key in the night: loot in this room glows softly, only what can be seen, with a price tag at the piece you look at. Only on this computer.
// After Bags has put everything in its place, before the glow of a trip.
[DefaultExecutionOrder(44)]
public class LootGlow : MonoBehaviour
{
    const float Comes = 0.25f, Goes = 0.35f, Power = 1f, LookEvery = 0.1f;
    // In degrees past the edge of a thing, and how much the one that has the tag is ahead.
    const float Aims = 3f, Stays = 1.5f;
    const int Queue = 3901;
    static readonly int Strength = Shader.PropertyToID("_FocusStrength");

    Material glow;
    PriceTag price;
    BagThing aimed;
    float strength, untilLook;

    static Transform Eye => Crew.Now.View.transform;

    void Start()
    {
        glow = Focus.Glow(Resources.Load<Shader>("Focus/FocusGlow"), CompareFunction.LessEqual, Power, Queue);
        price = PriceTag.Make(transform);
    }

    void OnDestroy() => Destroy(glow);

    void LateUpdate()
    {
        bool isHeld = Crew.Now.Mine.HasControl && !Keys.IsChoosing && Keys.Held(Do.Focus);
        strength = Mathf.MoveTowards(strength, isHeld ? 1f : 0f, Time.unscaledDeltaTime / (isHeld ? Comes : Goes));
        if (strength == 0f)
        {
            (aimed, untilLook) = (null, 0f);
            price.Hide();
            return;
        }
        Shader.SetGlobalFloat(Strength, strength);
        foreach (BagThing thing in Bags.Now.State.Things)
            if (IsHere(thing)) Bags.Now.ThingOf(thing.Id).Glow(glow, Crew.Now.View);
        if ((untilLook -= Time.unscaledDeltaTime) <= 0f)
        {
            untilLook = LookEvery;
            aimed = Aim();
        }
        if (aimed == null || !IsHere(aimed)) price.Hide();
        else price.Show(BagRules.WorthOf(aimed), Bags.Now.ThingOf(aimed.Id).Box, Crew.Now.View, strength);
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
