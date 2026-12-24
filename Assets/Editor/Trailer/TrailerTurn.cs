using UnityEditor;
using UnityEngine;

// How he breaks, in one shot of the trailer: a piece of the film of DemonTurn, with its own camera and light. Belongs to the part "turn"; without it plan.mjs takes other shots.
public class TrailerTurn : TrailerBody
{
    readonly DemonTurn film;

    [InitializeOnLoadMethod]
    static void Begin() => TrailerStage.Turns = (role, room) => new TrailerTurn(role, room);

    TrailerTurn(TrailerPlan.Role role, Transform room) : base(role, room)
    {
        Root = Copy("The Demon").transform;
        var look = Root.GetComponent<DemonLook>();
        // Before its first frame, so it never asks for the night.
        look.enabled = false;
        Walker = look.Walker;
        film = new DemonTurn(look);
    }

    public override (Vector3 at, Quaternion turn, float view)? Seen => (film.Eye, film.Turn, film.View);

    // The film brings its own light.
    public override void Follow(Vector3 viewer) { }

    public override void Act(float t, float delta, Vector3? looks, (float open, float round)? speaks) => film.Show(Role.reel.from + Mathf.Max(0f, t) * Role.reel.speed);
}
