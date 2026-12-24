using System;
using UnityEngine;
using Object = UnityEngine.Object;

// Him in one shot of the trailer. DemonLook asks for the night and everybody in it, so its parts are moved by hand here, in the same order.
public class TrailerDemon : TrailerBody
{
    // From here the horns are through and the hat is gone, as in DemonLook.
    const float Breaks = 0.66f, EyesTurn = 24f, Swings = 7f;

    readonly DemonPart[] parts;
    readonly DemonJoint[] joints;
    readonly Transform neck;
    readonly Transform[] eyes;
    readonly DemonGait gait;
    readonly HunterMood mood;

    public TrailerDemon(TrailerPlan.Role role, Transform room) : base(role, room)
    {
        mood = (HunterMood)Enum.Parse(typeof(HunterMood), role.mood);
        Root = Copy("The Demon").transform;
        DemonLook look = Root.GetComponent<DemonLook>();
        (Walker, parts, joints, neck, eyes) = (look.Walker, look.Parts, look.Joints, look.Neck, look.Eyes);
        look.Hat.gameObject.SetActive(role.danger < Breaks);
        look.Lamp.enabled = false;
        Shine = look.Sheen;
        // As in DemonLook: his clothes get darker and he gets larger.
        Shine.intensity = Mathf.Lerp(3f, 5f, role.danger);
        // Before its first frame, so it never asks for anything.
        Object.DestroyImmediate(look);
        gait = new DemonGait(Walker, 11);
    }

    // As the host his arms are shorter than with the claws that have an ankle.
    public float Short => Role.danger < Breaks ? 0.12f : 0f;

    // Where he has the ankle of whoever he drags.
    public void Hold(Vector3 ankle) => gait.Held = ankle;

    public override void Act(float t, float delta, Vector3? looks, (float open, float round)? speaks)
    {
        float wild = Mathf.InverseLerp(0.45f, 1f, Role.danger), open = wild * ((mood == HunterMood.Hunts ? 0.5f : 0.2f) + 0.09f * Mathf.Sin(gait.Breath * 2f * Mathf.PI));
        foreach (DemonPart part in parts) part.Show(Role.danger, open);
        foreach (DemonJoint joint in joints) joint.Show(Role.danger);
        neck.localRotation = Quaternion.Euler(Mathf.Lerp(4f, 44f, Role.danger), 0f, 0f);
        Vector3 to = looks ?? Head + Root.forward * 5f;
        gait.Show(delta, Role.danger, Speed, to, mood);
        // Seen from outside his long hands swing through his legs. Dragging, his second has the ankle.
        if (mood != HunterMood.Hunts) for (int i = 0; i < (mood == HunterMood.Drags ? 1 : 2); i++) Walker.Arms[i].Upper.rotation = Quaternion.AngleAxis((i == 0 ? -Swings : Swings) * Role.danger, Root.forward) * Walker.Arms[i].Upper.rotation;
        foreach (Transform eye in eyes) eye.localRotation = Quaternion.RotateTowards(Quaternion.identity, Quaternion.LookRotation(Quaternion.Inverse(Walker.Head.rotation) * (to - eye.position)), EyesTurn);
    }
}
