using System.Collections.Generic;
using UnityEngine;

// Where the body of the other computer probably is right now. What arrives is old, and a chain that pulls at an old place swings
// up by itself. So the same pull is worked out here for the other as well, and put right softly by what arrives.
public class Ghost
{
    const float Remembers = 1.2f, Trust = 0.5f, TooFar = 1.5f;
    static readonly RaycastHit[] hits = new RaycastHit[8];

    readonly Physique physique;
    readonly List<(float at, Vector3 place, Vector3 speed)> been = new List<(float, Vector3, Vector3)>();
    BodyState last;

    public Vector3 Place { get; private set; }
    public Vector3 Speed { get; private set; }

    public Ghost(Player player)
    {
        physique = player.Physique;
        (Place, last) = (player.transform.position, player.State);
    }

    // At: the moment on this clock at which the other stood there.
    public void Hear(float at, BodyState state)
    {
        last = state;
        int i = been.FindLastIndex(b => b.at <= at);
        Vector3 off = state.Place - (i < 0 ? Place : been[i].place), faster = state.Speed - (i < 0 ? Speed : been[i].speed);
        float share = Trust;
        if (i < 0 || off.magnitude > TooFar)
        {
            // Put somewhere else, or nothing was worked out for a while.
            been.Clear();
            (Place, Speed) = (state.Place, state.Speed);
            return;
        }
        (Place, Speed) = (Place + off * share, Speed + faster * share);
        for (; i < been.Count; i++) been[i] = (been[i].at, been[i].place + off * share, been[i].speed + faster * share);
    }

    // The pull is what the chain adds to its speed in this moment.
    public void Step(float now, float delta, Vector3 pull)
    {
        been.Add((now, Place, Speed));
        while (been[0].at < now - Remembers) been.RemoveAt(0);
        Speed = Vector3.MoveTowards(Speed, last.Wish, Player.Grip(last.Wish, last.Crouched > 0.5f, last.InAir) * delta) + pull;
        Vector3 way = Speed * delta;
        if (IsFree(way)) Place += way;
        else Speed = Vector3.zero;
        // Stairs are not worked out, only heard.
        Place = new Vector3(Place.x, Mathf.MoveTowards(Place.y, last.Place.y, 6f * delta), Place.z);
    }

    bool IsFree(Vector3 way)
    {
        if (way.sqrMagnitude < 1e-8f) return true;
        int count = Physics.SphereCastNonAlloc(Place + Vector3.up * 0.8f, physique.Radius * 0.9f, way.normalized, hits, way.magnitude + 0.03f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        for (int i = 0; i < count; i++) if (!(hits[i].collider is CharacterController)) return false;
        return true;
    }
}
