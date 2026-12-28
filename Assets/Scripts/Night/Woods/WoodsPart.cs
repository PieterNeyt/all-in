using UnityEngine;

// The order of the evening. The host decides, everybody is in the same stage. Rings: the path that lies. Rim: the edge of the world. Tree: the man who grew into it. Hush: the heart is out. Chase: he comes after them, see WoodsChase. Spit: the film in which he spits them out, see WoodsSpit.
public enum WoodsStage { Throat, Silence, Rings, Holes, Rim, Tree, Hush, Chase, Spit, Over }

// What every part of the woods knows in a frame. Since: seconds in this stage, the same for everybody. Pulled: how far the roots are out of the man, 0 to 1. Depth: 0 at the mouth, 1 at the trunk, for who looks. Eye and Ahead: who looks, in the space of the woods. Calm: 0 to 1, how much is left of what shakes and bends.
public readonly struct WoodsMoment
{
    public readonly WoodsStage Stage;
    public readonly float Since, Pulled, Depth, Delta, Calm;
    public readonly Vector3 Eye, Ahead;
    public WoodsMoment(WoodsStage stage, float since, float pulled, float depth, float delta, float calm, Vector3 eye, Vector3 ahead) => (Stage, Since, Pulled, Depth, Delta, Calm, Eye, Ahead) = (stage, since, pulled, depth, delta, calm, eye, ahead);
    public bool IsFrom(WoodsStage stage) => Stage >= stage;
    // From in the holes on one sees what lies past the edge.
    public bool SeesHell => IsFrom(WoodsStage.Rim) || Stage == WoodsStage.Holes && Eye.z > WoodsMap.HolesFrom;
}

// The woods call Show once a frame while who sits at this computer is inside, and Leave when that is over.
public abstract class WoodsPart : MonoBehaviour
{
    public abstract void Show(WoodsMoment now);
    public abstract void Leave();
}
