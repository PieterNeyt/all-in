using System.Collections.Generic;
using UnityEngine;

// The last cubicle of the bath house can hide somebody. Its door shuts by itself while the host searches, and then he tears it open. See LateCatch.
public class TornDoor : MonoBehaviour
{
    // In metres. The leaf hangs on the left, seen from the room.
    const float Wide = 1.17f, Middle = 1.35f, StopsAt = 0.42f, InsideFrom = 0.3f, InsideTo = 1.5f, Arrives = 0.8f;
    const float Shuts = 1.6f, Tears = 0.12f;

    public Transform Leaf;
    public BoxCollider Solid;

    float rest, angle;
    bool isWanted;

    public bool IsShut => angle == 0f;

    // Where he stands in front of it: close enough for his shoes to show below the door.
    public Vector3 Step => Leaf.parent.TransformPoint(Leaf.localPosition + new Vector3(Wide / 2f, 0f, -StopsAt));

    void Awake() => rest = angle = Leaf.localEulerAngles.y;

    public bool HasInside(Vector3 place)
    {
        Vector3 at = Leaf.parent.InverseTransformPoint(place) - Leaf.localPosition;
        return at.x > 0f && at.x < Wide && at.z > InsideFrom && at.z < InsideTo;
    }

    // The way of somebody who walks in, but only as far as the door.
    public List<Vector3> Before(List<Vector3> path)
    {
        var along = new CatchWay(path);
        var before = new List<Vector3> { path[0] };
        for (float far = 0.25f; far < along.Length && (along.At(far) - Step).magnitude > Arrives; far += 0.25f) before.Add(along.At(far));
        before.Add(Step);
        return before;
    }

    public void Show(bool isShut)
    {
        if (isShut == isWanted) return;
        isWanted = isShut;
        Mixer.Here.Play(isShut ? "Creak" : "Door flies open", Leaf.TransformPoint(Wide / 2f, Middle, 0f));
    }

    void Update()
    {
        float goal = isWanted ? 0f : rest;
        if (angle == goal) return;
        angle = Mathf.MoveTowards(angle, goal, rest / (isWanted ? Shuts : Tears) * Time.deltaTime);
        Leaf.localRotation = Quaternion.Euler(0f, angle, 0f);
        Solid.transform.SetPositionAndRotation(Leaf.TransformPoint(Wide / 2f, Middle, 0f), Leaf.rotation);
        // While it moves it lets everybody through.
        Solid.enabled = angle == goal;
    }
}
