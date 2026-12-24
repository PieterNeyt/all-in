using System;
using UnityEngine;

// How the pans of one row swing when somebody walks into them, without the scene. The one that is hit takes the others along, one after the other, each a little weaker.
public class PanSwing
{
    const float Apart = 0.14f, Loses = 0.72f, Least = 0.25f, Push = 5f, Pull = 13f, Drag = 0.9f, Furthest = 1.1f;

    // In radians, along x and z of the room.
    public readonly Vector2[] Leans;
    readonly Vector2[] speeds;
    readonly float[] until, strength;
    readonly Vector2[] ways;
    readonly int perRow;

    // Of every pan that is struck, how hard.
    public event Action<int, float> Struck = (_, _) => { };

    public PanSwing(int count, int perRow)
    {
        (Leans, speeds, until, strength, ways, this.perRow) = (new Vector2[count], new Vector2[count], new float[count], new float[count], new Vector2[count], perRow);
        Array.Fill(until, float.PositiveInfinity);
    }

    public bool IsStill
    {
        get
        {
            for (int i = 0; i < Leans.Length; i++) if (!float.IsInfinity(until[i]) || Leans[i].sqrMagnitude + speeds[i].sqrMagnitude > 1e-5f) return false;
            return true;
        }
    }

    public void Hit(int which, Vector2 way)
    {
        int row = which / perRow;
        for (int i = row * perRow; i < (row + 1) * perRow; i++)
        {
            int far = Mathf.Abs(i - which);
            float hard = Mathf.Pow(Loses, far);
            if (hard < Least) continue;
            // The neighbours are knocked along the row, not the way he walks.
            Vector2 own = far == 0 ? way.normalized : (way.normalized * 0.4f + new Vector2(Mathf.Sign(i - which), 0f)).normalized;
            (until[i], strength[i], ways[i]) = (far * Apart, hard, own);
        }
    }

    public void Step(float delta)
    {
        for (int i = 0; i < Leans.Length; i++)
        {
            until[i] -= delta;
            if (until[i] <= 0f)
            {
                until[i] = float.PositiveInfinity;
                speeds[i] += ways[i] * (Push * strength[i]);
                Struck(i, strength[i]);
            }
            speeds[i] = (speeds[i] - Leans[i] * (Pull * delta)) * Mathf.Exp(-Drag * delta);
            Leans[i] = Vector2.ClampMagnitude(Leans[i] + speeds[i] * delta, Furthest);
        }
    }
}
