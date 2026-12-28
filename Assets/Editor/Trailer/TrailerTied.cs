using System;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

// Somebody upside down on a hook and a friend who lifts him, by TiedMan and TiedKnot of the game themselves.
public class TrailerTied
{
    readonly TrailerActor hangs, helps;
    readonly TiedMan man, friend;
    readonly TiedRope rope;
    readonly Transform before;
    readonly Hook hook;

    // What the places of the camera and the lights are seen from: the floor below him, z to his friend.
    public Transform Below => hook.transform;

    public TrailerTied(Transform room, TrailerActor hangs, TrailerActor helps)
    {
        (this.hangs, this.helps) = (hangs, helps);
        hook = room.GetComponentsInChildren<Hook>(true).FirstOrDefault(h => !h.IsCross) ?? throw new ArgumentException($"{room.name} has no hook: take another room for this shot.");
        TiedMan Man(TrailerActor who) => new TiedMan(who.Walker, who.Walker.GetComponent<Face>());
        (man, friend) = (Man(hangs), Man(helps));
        man.Tie(hook, null, default);
        rope = Object.FindObjectsByType<TiedRope>(FindObjectsInactive.Include).First(r => r.Body == (int)hangs.Walker.Who);
        before = rope.transform.parent;
        rope.HangOn(hook, hangs.Walker);
        rope.Cords.GetComponent<MeshFilter>().sharedMesh = man.Knot.Mesh.Mesh;
        rope.Cords.enabled = true;
    }

    // Before anybody acts.
    public void Place()
    {
        Vector3 at = hook.transform.TransformPoint(Freeing.Place(helps.Walker, hangs.Walker));
        helps.Root.SetPositionAndRotation(at, Quaternion.LookRotation(-hook.transform.forward));
    }

    // After both stand. Worn counts the strands that gave way.
    public void Show(float t, float delta, float worn, Vector3 looks)
    {
        man.Read();
        friend.Read();
        (man.Worn, man.Hung) = (worn, t);
        man.Hang(delta, man.Towards(looks), friend.IsAt(man));
        friend.Help(delta, man);
        man.ShowRope(delta);
    }

    public void Remove()
    {
        man.Stop();
        rope.Cords.GetComponent<MeshFilter>().sharedMesh = null;
        rope.Cords.enabled = false;
        rope.transform.SetParent(before, false);
    }
}
