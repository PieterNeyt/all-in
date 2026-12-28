using System;
using UnityEngine;

// The demon in a blow: a copy of how he looks, because at one o'clock he is everywhere at once. Moved from the time alone; the one of Hunter is not seen meanwhile.
public class BlowDemon
{
    const float HatFalls = 0.66f, FleshFrom = 0.7f;
    // In degrees, how far his hand bends from his lower arm. In metres, how high his wrist stays so that his fingers do not go into the floor; and how thick his lower arm is with a hand on it.
    const float Bends = 60f, HandHigh = 0.36f, Held = 0.075f;

    readonly DemonLook look;
    readonly Walker walker;
    readonly float[] shares;

    public float Danger = 1f, Blood, Delta;
    public Transform Root => look.transform;
    public GameObject Drop => look.Turn.Blob;
    public MeshRenderer Shade => look.Shade;
    public Walker.Limb[] Arms => walker.Arms;
    public Vector3 HeadAt => walker.Head.position;
    public Vector3 Mouth => walker.Head.TransformPoint(0f, 0.06f, 0.14f);
    public Vector3 Wrist(int i) => walker.Arms[i].End.position;
    // The way his lower arm goes.
    public Vector3 Along(int i) => (walker.Arms[i].End.position - walker.Arms[i].Lower.position).normalized;

    // On the side of his lower arm, so far before his wrist: where somebody holds it.
    public Vector3 Sleeve(int i, float before, Vector3 aside) => Wrist(i) - Along(i) * before + Vector3.ProjectOnPlane(aside, Along(i)).normalized * Held;

    public BlowDemon(DemonLook look)
    {
        (this.look, walker) = (look, look.Walker);
        // DemonLook itself would draw him as the hunter that he is not here.
        look.enabled = false;
        look.gameObject.SetActive(true);
        look.Turn.Rim.gameObject.SetActive(true);
        shares = Array.ConvertAll(look.Joints, joint => DemonHalf.Share(joint.Joint.name));
        House.Mark(look, -1);
    }

    public void Show(bool isSeen)
    {
        if (look.gameObject.activeSelf != isSeen) look.gameObject.SetActive(isSeen);
    }

    // First of all, because it puts his joints back.
    public void Shape(float open)
    {
        float right = DemonHalf.Right(Danger), left = DemonHalf.Left(Danger);
        foreach (DemonPart part in look.Parts)
        {
            part.Blood = Blood;
            part.Show(right, left, open);
        }
        for (int i = 0; i < look.Joints.Length; i++) look.Joints[i].Show(right, left, shares[i]);
        look.Flesh.Filter.gameObject.SetActive(open > FleshFrom);
        if (open > FleshFrom) look.Flesh.Show(right, left, open);
        look.Hat.gameObject.SetActive(Danger < HatFalls);
        look.Chest.localRotation = DemonGait.ChestLies;
        look.Neck.localRotation = Quaternion.Euler(Mathf.Lerp(4f, 44f, Danger), 0f, 0f);
        look.Slime.Show(Delta, look.Parts[look.Mouth], Danger);
    }

    // On both feet, one before the other. Sink bends his knees, in metres.
    public void Stand(Vector3 floor, Quaternion heading, float sink, Quaternion bend)
    {
        Vector3 Foot(int i) => floor + heading * new Vector3(walker.Apart(i) * 1.3f, 0f, i == 0 ? 0.16f : -0.12f);
        walker.Stand(floor, heading, Foot(0), Foot(1), bend, -sink);
        for (int i = 0; i < 2; i++)
        {
            float side = i == 0 ? -1f : 1f;
            Gait.Hinge(walker.Legs[i], heading * Vector3.right);
            walker.Legs[i].End.rotation = heading * Quaternion.Euler(0f, side * 9f, 0f);
            Vector3 wrist = walker.Arms[i].Upper.position + heading * new Vector3(side * 0.16f, -0.84f, 0.2f);
            wrist.y = Mathf.Max(wrist.y, floor.y + HandHigh);
            Claw(i, wrist, heading * new Vector3(0f, -1f, 0.25f), heading * Vector3.back);
        }
    }

    // His wrist there, his fingers along this way and curled to that side.
    public void Claw(int i, Vector3 wrist, Vector3 fingers, Vector3 curl)
    {
        Walker.Limb limb = walker.Arms[i];
        Quaternion heading = walker.transform.rotation;
        Vector3 bend = heading * new Vector3(i == 0 ? -0.8f : 0.8f, -0.45f, -0.5f);
        limb.Reach(wrist, bend, heading * Vector3.forward);
        Gait.Hinge(limb, Vector3.Cross(limb.End.position - limb.Upper.position, bend).normalized);
        Quaternion hand = Quaternion.LookRotation(-Vector3.ProjectOnPlane(curl, fingers), -fingers);
        float bent = Vector3.Angle(fingers, Along(i));
        limb.End.rotation = bent <= Bends ? hand : Quaternion.Slerp(Quaternion.FromToRotation(fingers, Along(i)) * hand, hand, Bends / bent);
    }

    public void Look(Vector3 at, float tilt)
    {
        walker.Head.rotation = Quaternion.LookRotation(at - walker.Head.TransformPoint(CatchPose.Face)) * Quaternion.Euler(0f, 0f, tilt);
        foreach (Transform eye in look.Eyes) eye.localRotation = Quaternion.RotateTowards(Quaternion.identity, Quaternion.LookRotation(Quaternion.Inverse(walker.Head.rotation) * (at - eye.position)), 24f);
    }

    // One light on him from the side of whoever looks, a cold edge behind him, and one small lamp that also falls on whoever he has.
    public void Light(Vector3 from, Vector3 lampAt, float lamp)
    {
        Vector3 way = Vector3.ProjectOnPlane(from - Root.position, Vector3.up).normalized, aside = Vector3.Cross(Vector3.up, way), floor = Root.position;
        (look.Sheen.enabled, look.Sheen.intensity, look.Sheen.transform.position) = (true, 5f, floor + way * 1.3f + aside * 0.9f + Vector3.up * 2.4f);
        (look.Turn.Rim.intensity, look.Turn.Rim.range, look.Turn.Rim.transform.position) = (6f, 6f, floor - way * 1.1f - aside * 0.8f + Vector3.up * 2.3f);
        (look.Lamp.enabled, look.Lamp.intensity, look.Lamp.range, look.Lamp.transform.position) = (lamp > 0f, lamp, 3.2f, lampAt);
    }
}
