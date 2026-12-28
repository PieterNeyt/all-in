using System;
using System.Linq;
using UnityEngine;

// The stashes and hiding places of a plan, as children of Spots, each with the lid or leaf that belongs to it.
public static class RoomPlaces
{
    // A lid further away belongs to something else.
    const float Furthest = 1.6f, Thinnest = 0.03f;

    public static void Add(Transform root, RoomPlan plan)
    {
        Transform spots = root.Find("Spots");
        foreach (RoomPlan.Loot loot in plan.Loots)
        {
            var stash = Place(spots, $"Stash {loot.Number:00}", loot.At, loot.Turn).gameObject.AddComponent<Stash>();
            (stash.Number, stash.Kind, stash.Most, stash.Heard, stash.IsDrawer) = (loot.Number, loot.Kind, loot.Most, loot.Heard, loot.IsDrawer);
            if (loot.Lid == null) continue;
            (stash.Lid, stash.OpenTurn, stash.OpenShift) = (Nearest(root, loot.Lid, loot.At), loot.OpenTurn, loot.OpenShift);
            BoxCollider solid = Hold(stash.Lid, stash);
            // Only the front of a drawer, or nobody reaches what lies in it.
            if (loot.IsDrawer) (solid.center, solid.size) = (solid.center + Vector3.forward * (solid.size.z / 2f - 0.02f), new Vector3(solid.size.x, solid.size.y, 0.04f));
        }
        for (int i = 0; i < plan.Hides.Length; i++)
        {
            RoomPlan.Hide hide = plan.Hides[i];
            Transform at = Place(spots, $"Hide {i + 1}", hide.At, hide.Turn);
            var place = at.gameObject.AddComponent<HidePlace>();
            place.Kind = hide.Kind;
            if (hide.Leaf == null)
            {
                // Nothing moves here: the place itself is what one clicks.
                Vector3 size = hide.Kind == HideKind.Low ? new Vector3(1.1f, 0.3f, 0.5f) : new Vector3(0.4f, 1.8f, 0.3f);
                Transform touch = Place(at, "Touch", Vector3.up * (size.y / 2f + 0.05f), 0f);
                touch.gameObject.AddComponent<BoxCollider>().size = size;
                continue;
            }
            place.Leaf = Nearest(root, hide.Leaf, hide.At + Vector3.up);
            Hold(place.Leaf, place);
            // So far behind the leaf that the camera cuts nothing out of it, whichever way the neck turns.
            place.Eye = Place(at, "Eye", new Vector3(0f, Hideouts.SlitMiddle, at.InverseTransformPoint(place.Leaf.position).z - Hideouts.EyeBehind), 0f);
        }
        foreach (RoomPlan.Loud loud in plan.Louds)
        {
            var floor = Place(spots, "Loud floor", loud.At, 0f).gameObject.AddComponent<LoudFloor>();
            (floor.Size, floor.Reach) = (loud.Size, loud.Reach);
        }
    }

    static Transform Place(Transform parent, string name, Vector3 at, float turn)
    {
        Transform item = new GameObject(name).transform;
        item.SetParent(parent, false);
        item.SetLocalPositionAndRotation(at, Quaternion.Euler(0f, turn, 0f));
        return item;
    }

    static Transform Nearest(Transform root, string name, Vector3 at)
    {
        Vector3 place = root.TransformPoint(at);
        Transform found = root.GetComponentsInChildren<Transform>(true).Where(t => t.name == name).OrderBy(t => (t.position - place).sqrMagnitude).FirstOrDefault();
        return found != null && (found.position - place).magnitude < Furthest ? found : throw new ArgumentException($"{root.name} has no {name} at {at}.");
    }

    // A solid as large as what is seen of it.
    static BoxCollider Hold(Transform lid, MonoBehaviour place)
    {
        Vector3 low = Vector3.positiveInfinity, high = Vector3.negativeInfinity;
        foreach (MeshFilter part in lid.GetComponentsInChildren<MeshFilter>(true))
            for (int i = 0; i < 8; i++)
            {
                Bounds own = part.sharedMesh.bounds;
                Vector3 corner = lid.InverseTransformPoint(part.transform.TransformPoint(own.center + Vector3.Scale(own.extents, new Vector3(i % 2 * 2 - 1, i / 2 % 2 * 2 - 1, i / 4 * 2 - 1))));
                (low, high) = (Vector3.Min(low, corner), Vector3.Max(high, corner));
            }
        var box = lid.gameObject.AddComponent<BoxCollider>();
        (box.center, box.size) = ((low + high) / 2f, Vector3.Max(high - low, Vector3.one * Thinnest));
        lid.gameObject.AddComponent<Grip>().Of = place;
        return box;
    }
}
