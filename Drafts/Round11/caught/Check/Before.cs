using UnityEngine;
static partial class Look
{
    static readonly float[] Moments = { 0.1f, 0.3f, 0.5f, 0.8f, 0.9f, 1f, 1.3f, 1.6f };
    static void Eyes(DemonScare scare, Vector3 view) { foreach (Transform eye in demon.Eyes) eye.rotation = Quaternion.LookRotation(view - eye.position); }
}
