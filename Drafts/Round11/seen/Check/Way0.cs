// As it was: what Bags, Hunter and TiedPoses did.
using UnityEngine;

static partial class Look
{
    static class Way
    {
        public const bool IsFixed = false;
        public static void Before(Friend f) { }
        public static bool IsInHand(Friend f) => f.Held != Good.None;
        public static void Carry(Friend f, Quaternion view, Quaternion swing) => Grips.Hold(f.Walker, f.Thing.transform, f.Held, f.Who.Eye.position, view, swing);
        public static void After(Friend f) { }
        public static void Cupboard(Friend f, Vector3 spot) { }
        public static void Low(Friend f, Vector3 spot) => f.Walker.transform.SetPositionAndRotation(spot - Vector3.right * (f.Who.EyeHeight / 2f) + Vector3.right * f.Who.EyeHeight + Vector3.up * 0.15f, Quaternion.LookRotation(Vector3.right) * Quaternion.Euler(-90f, 0f, 0f));
        public static void Tied(Friend f, Transform head)
        {
            Quaternion lies = head.rotation * Quaternion.Euler(3f - 90f, 0f, 0f);
            f.Walker.transform.SetPositionAndRotation(head.position + Vector3.up * 0.18f - lies * Vector3.up * f.Who.EyeHeight, lies);
        }
        public static void Dragged(Friend f) { }
    }
}
