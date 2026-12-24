// As it is with FIXES.md: the same calls as in Bags, Hunter and TiedPoses.
using UnityEngine;

static partial class Look
{
    static class Way
    {
        static Quaternion View(Friend f) => f.Who.Eye.rotation;
        public const bool IsFixed = true;
        public static void Before(Friend f) { }
        public static bool IsInHand(Friend f) => f.Held != Good.None && !f.IsWorn && !f.IsHidden;
        public static void Carry(Friend f, Quaternion view, Quaternion swing) 
        {
            if (f.IsMine) Grips.Hold(f.Walker, f.Thing.transform, f.Held, f.Who.Eye.position, view, swing);
            else Grips.Carry(f.Walker, f.Thing.transform, f.Held, f.Who.Physique.Radius, f.Who.State.Up, Quaternion.Euler(0f, f.Who.State.Turn, 0f), swing);
        }
        public static void After(Friend f)
        {
            if (f.Talk > 0f) f.Walker.Head.localRotation *= Quaternion.Euler(-11f * f.Talk, 0f, 4.4f * f.Talk * Mathf.Sin(Time.time * 4f));
            if (f.IsWorn) Seen.Wear(f.Walker, f.Face, f.Thing.transform);
            if (f.Works) Seen.Work(f.Walker, f.Who.Eye.position, View(f), Time.time);
        }
        public static void Cupboard(Friend f, Vector3 spot) => Seen.PutIn(f.Walker, spot, Vector3.forward);
        public static void Low(Friend f, Vector3 spot)
        {
            f.Walker.transform.SetPositionAndRotation(spot - Vector3.right * (f.Who.EyeHeight / 2f - Seen.Curled / 2f) + Vector3.right * f.Who.EyeHeight + Vector3.up * 0.15f, Quaternion.LookRotation(Vector3.right) * Quaternion.Euler(-90f, 0f, 0f));
            Seen.Face(f.Walker, f.Face, View(f));
            Seen.Curl(f.Walker, Vector3.right);
        }
        public static void Tied(Friend f, Transform head)
        {
#if FIX1
            TiedBody.Lie(f.Walker, head, f.Who.EyeHeight);
#else
            Quaternion lies = head.rotation * Quaternion.Euler(3f - 90f, 0f, 0f);
            f.Walker.transform.SetPositionAndRotation(head.position + Vector3.up * 0.18f - lies * Vector3.up * f.Who.EyeHeight, lies);
#endif
            Seen.Wriggle(f.Walker, Mathf.Clamp01(f.Who.State.Wish.magnitude), Time.time);
            Seen.Face(f.Walker, f.Face, View(f));
        }
        public static void Dragged(Friend f) => Seen.Face(f.Walker, f.Face, View(f));
    }
}
