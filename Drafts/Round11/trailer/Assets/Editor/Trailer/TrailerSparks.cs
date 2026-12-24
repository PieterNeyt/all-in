using System;
using UnityEngine;
using Object = UnityEngine.Object;

// Splinters of the welder and the fuse. In the game Sparks throws them by chance; here everything follows from the time, so a shot is the same every time it is recorded.
public class TrailerSparks
{
    const float Falls = 9.81f, Spreads = 0.9f;

    readonly TrailerPlan.Spray plan;
    readonly Transform room;
    readonly Transform[] all;

    public TrailerSparks(TrailerPlan.Spray plan, Transform room)
    {
        (this.plan, this.room) = (plan, room);
        all = new Transform[plan.count];
        for (int i = 0; i < all.Length; i++) all[i] = TrailerBody.Copy("Lock spark").transform;
    }

    // From 0 to 1, always the same for the same two numbers.
    public static float Chance(int a, int b)
    {
        double x = Math.Sin(a * 12.9898 + b * 78.233 + 1.0) * 43758.5453;
        return (float)(x - Math.Floor(x));
    }

    public void Show(float t, float share)
    {
        for (int i = 0; i < all.Length; i++)
        {
            float lasts = plan.lasts * (0.4f + 0.6f * Chance(i, 1)), gone = t - plan.on + lasts * Chance(i, 2);
            int turn = Mathf.FloorToInt(gone / lasts);
            float age = gone - turn * lasts;
            bool isOn = t >= plan.on && t < plan.off && age < lasts;
            all[i].gameObject.SetActive(isOn);
            if (!isOn) continue;
            Vector3 aside = new Vector3(Chance(i, turn * 3 + 3) * 2f - 1f, Chance(i, turn * 3 + 4) * 2f - 1f, Chance(i, turn * 3 + 5) * 2f - 1f);
            Vector3 speed = (plan.way.normalized + aside * Spreads) * plan.speed * (0.4f + 0.6f * Chance(i, turn + 50));
            Vector3 at = Vector3.Lerp(plan.at, plan.atEnd, share) + speed * age + Vector3.down * (Falls / 2f * age * age), now = speed + Vector3.down * Falls * age;
            // They lie still on the floor.
            at.y = Mathf.Max(at.y, 0.01f);
            all[i].SetPositionAndRotation(room.TransformPoint(at), room.rotation * Quaternion.LookRotation(now));
        }
    }

    public void Remove()
    {
        foreach (Transform one in all) Object.Destroy(one.gameObject);
    }
}
