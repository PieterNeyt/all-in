using UnityEngine;

// Sees jumps, nods, head shakes and looks behind in how a body moves.
public class NoteCounter
{
    const float NodSwing = 12f, ShakeSwing = 18f, Slow = 1.2f, Round = 90f, Eases = 100f;

    // Counts how often something turns back far enough, within a short time.
    class Swing
    {
        float place, furthest, way, since;
        int turns, told;

        // How many new ones there are. There and back again is one.
        public int Go(float by, float most, float delta)
        {
            place += by;
            since += delta;
            if (way != 0f && since > Slow) (way, place, since, turns) = (0f, 0f, 0f, turns + turns % 2);
            if (way == 0f)
            {
                // Slowly looking somewhere else is not the beginning of anything.
                place = Mathf.MoveTowards(place, 0f, most * delta);
                if (Mathf.Abs(place) >= most) (way, furthest, since) = (Mathf.Sign(place), place, 0f);
            }
            else if ((place - furthest) * way > 0f) furthest = place;
            else if ((furthest - place) * way >= most) (way, furthest, since, turns) = (-way, place, 0f, turns + 1);
            int all = (turns + 1) / 2, more = all - told;
            told = all;
            return more;
        }
    }

    readonly Swing nod = new Swing(), shake = new Swing();
    float turned, lastTurn, lastUp;
    bool wasInAir, isBegun;

    public void Go(ref NoteBody body, float turn, bool inAir, float delta)
    {
        if (!isBegun) (lastTurn, lastUp, wasInAir, isBegun) = (turn, body.Up, inAir, true);
        float by = Mathf.DeltaAngle(lastTurn, turn), up = body.Up - lastUp;
        (lastTurn, lastUp) = (turn, body.Up);
        body.Nods = nod.Go(up, NodSwing, delta);
        body.Shakes = shake.Go(by, ShakeSwing, delta);
        body.Jumps = inAir && !wasInAir ? 1 : 0;
        wasInAir = inAir;
        // Whoever slowly walks around a corner does not look behind.
        turned = Mathf.MoveTowards(turned + by, 0f, Eases * delta);
        if (Mathf.Abs(turned) < Round) return;
        (turned, body.Backs) = (0f, 1);
    }
}
