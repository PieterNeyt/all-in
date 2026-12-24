using System;
using System.Collections.Generic;
using UnityEngine;

// Playing alone: the body of the computer helps with whatever you did last yourself: it lifts lids, wipes boards and tips chairs too,
// pushes along and holds the cord. It never begins by itself and never seats a guest.
public class DinnerMate
{
    // The aisle along the table, the gap between two chairs, and where one gets around the end of the table.
    const float Aisle = 2.7f, Gap = 1.75f, Around = -9.3f, AtWall = -7.3f, AtBoard = 0.9f;
    const float Near = 0.5f, Rests = 1.1f, Starts = 2.5f, GivesUp = 14f, Follows = 25f, FromYou = 1.6f, Every = 0.4f;

    readonly DinnerTable table;
    int body = -1, which;
    DinnerWish? doing;
    Vector3 goal;
    float untilNext, busy;

    static NetStage Stage => NetStage.Now;
    DinnerState State => table.State;

    public DinnerMate(DinnerTable table) => this.table = table;

    public void Step(float delta)
    {
        int other = 1 - Array.IndexOf(Stage.Bodies, Stage.Me);
        // You became this one, or the evening goes on: it follows again.
        if (other != body || State.Step != DinnerStep.Puzzle && State.Step != DinnerStep.Fifth) Stop(Starts);
        body = other;
        untilNext -= delta;
        if (doing == null)
        {
            if (untilNext > 0f || Time.time - table.LastAt > Follows) return;
            untilNext = Every;
            Choose();
            return;
        }
        busy += delta;
        if (busy > GivesUp || !IsUseful())
        {
            Stop(Rests);
            return;
        }
        if (Flat(Stage.Bodies[body].transform.position - goal).magnitude > Near || untilNext > 0f) return;
        untilNext = Every;
        table.DoAs(body, new DinnerAsk { Wish = doing.Value, Which = which });
        // The cord and the sideboard take as long as they take.
        if (doing != DinnerWish.Push && doing != DinnerWish.Pull) Stop(Rests);
        else busy = 0f;
    }

    void Stop(float rest)
    {
        if (doing != null && body >= 0) table.DoAs(body, new DinnerAsk { Wish = DinnerWish.LetGo });
        (doing, untilNext, busy, Stage.Partner.Errand) = (null, rest, 0f, null);
    }

    bool IsUseful() => doing switch
    {
        DinnerWish.Lift => !State.Lids[which],
        DinnerWish.Wipe => (State.Wiped & 1 << which) == 0,
        DinnerWish.Tip => !State.IsSigned(which),
        DinnerWish.Push => State.Board < 1f && !State.HasKey,
        DinnerWish.Pull => !State.HasKey && !IsYoursAtCord,
        _ => false,
    };

    bool IsYoursAtCord => Flat(Stage.Me.transform.position - new Vector3(AtWall, 0f, AtBoard)).magnitude < 2f;

    void Choose()
    {
        (doing, busy) = (null, 0f);
        float least = float.PositiveInfinity;
        List<Vector3> way = null;
        void Try(DinnerWish wish, int thing, Vector3 place)
        {
            // Not what you are at yourself.
            if (Flat(Stage.Me.transform.position - place).magnitude < FromYou) return;
            List<Vector3> route = RouteTo(place);
            float length = 0f;
            Vector3 last = Stage.Bodies[body].transform.position;
            foreach (Vector3 point in route) (length, last) = (length + Flat(point - last).magnitude, point);
            if (length < least) (least, way, doing, which, goal) = (length, route, wish, thing, place);
        }
        if (State.Step == DinnerStep.Fifth)
        {
            if (table.Last == DinnerWish.Push && State.Board < 1f) Try(DinnerWish.Push, 0, new Vector3(AtWall, 0f, AtBoard));
            // Only when you felt yourself that it falls shut.
            if (State.Pulls > 0 && !State.IsPulled) Try(DinnerWish.Pull, 0, new Vector3(AtWall, 0f, AtBoard));
        }
        else if (table.Last == DinnerWish.Tip)
        {
            for (int i = 0; i < DinnerRules.Chairs; i++)
                if (!DinnerRules.IsFriends(i) && !State.IsSigned(i)) Try(DinnerWish.Tip, i, new Vector3(DinnerRules.Side(i) * Aisle, 0f, table.Chairs[i].position.z));
        }
        else if (table.Last == DinnerWish.Lift || table.Last == DinnerWish.Wipe)
        {
            bool isLid = table.Last == DinnerWish.Lift;
            for (int i = 0; i < (isLid ? State.Lids.Length : DinnerRules.Plates); i++)
            {
                if (isLid ? State.Lids[i] : (State.Wiped & 1 << i) != 0) continue;
                Vector3 thing = (isLid ? table.Lids[i] : table.Boards[i]).position;
                foreach (float side in new[] { -Gap, Gap }) if (thing.x * side >= -0.5f) Try(isLid ? DinnerWish.Lift : DinnerWish.Wipe, i, new Vector3(side, 0f, GapAt(thing.z)));
            }
        }
        if (doing == null) return;
        Stage.Partner.Errand = way;
    }

    // Halfway between two chairs.
    float GapAt(float z)
    {
        float first = (table.Chairs[0].position.z + table.Chairs[2].position.z) / 2f, step = table.Chairs[2].position.z - table.Chairs[0].position.z;
        return first + Mathf.Clamp(Mathf.Round((z - first) / step), 0f, DinnerRules.Chairs / 2 - 2) * step;
    }

    // The aisle, around the end of the table when it is on the other side, the aisle again.
    List<Vector3> RouteTo(Vector3 place)
    {
        Vector3 me = Stage.Bodies[body].transform.position;
        float side = me.x < 0f ? -Aisle : Aisle, goes = place.x < 0f ? -Aisle : Aisle;
        var way = new List<Vector3>();
        if (Mathf.Abs(me.x) > Aisle + 1f) way.Add(new Vector3(side, 0f, AtBoard));
        else if (me.z > Around) way.Add(new Vector3(side, 0f, me.z));
        if (side != goes)
        {
            way.Add(new Vector3(side, 0f, Around));
            way.Add(new Vector3(goes, 0f, Around));
        }
        way.Add(new Vector3(goes, 0f, place.z));
        way.Add(place);
        return way;
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
}
