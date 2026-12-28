using UnityEngine;
using Object = UnityEngine.Object;

// One rat of the game in one shot of the trailer, along the points of plan.mjs.
public class TrailerRat
{
    // Not one exactly behind the other.
    const float Beside = 0.16f;

    readonly Rat rat = new Rat(1000);
    readonly RatBody body;
    readonly Transform room;
    readonly float from;

    public TrailerRat(TrailerPlan.Rats plan, int number, Transform room)
    {
        this.room = room;
        from = plan.from + number * plan.apart;
        Vector3 aside = Vector3.right * (Beside * (number % 3 - 1));
        rat.Begin();
        rat.Add(plan.points[0] + aside);
        for (int i = 1; i < plan.points.Count; i++) rat.AddStraight(plan.points[i - 1] + aside, plan.points[i] + aside);
        rat.Appear();
        rat.Run(plan.isScared);
        body = TrailerBody.Copy("Rat").GetComponent<RatBody>();
        body.Take(rat, 0, 1.3f + 0.1f * (number % 4), room);
    }

    public void Show(float t, float delta)
    {
        if (t >= from) rat.Move(delta);
        body.gameObject.SetActive(rat.IsOut && t >= from);
        if (body.gameObject.activeSelf) body.Show(rat, delta, room, null);
    }

    public void Remove() => Object.Destroy(body.gameObject);
}
