using System;
using UnityEngine;

// Two small scares while the clock runs, each once a night and only for whoever it happens to: somebody bangs on the inside of a shut door as you pass,
// and somebody breathes in your neck when you stand still. No picture, so nothing has to be sent.
public class NightScares : MonoBehaviour
{
    const float Bangs = 1.5f, Stands = 6f, Moves = 0.3f, Earliest = 40f;

    // At the doors of the rooms upstairs, at the height of a chest; one of them is chosen every night.
    public Transform[] Doors;

    Transform door;
    Vector3 before;
    float still;
    bool hasBreathed;

    void Start()
    {
        if (Doors.Length == 0) throw new InvalidOperationException("The scares of the night have no doors.");
        Night.Now.Turned += Begin;
        Begin(Night.Now.State.Phase);
    }

    void OnDestroy()
    {
        if (Night.Now != null) Night.Now.Turned -= Begin;
    }

    void Begin(NightPhase phase)
    {
        if (phase == NightPhase.Out) (door, hasBreathed, still) = (Doors[UnityEngine.Random.Range(0, Doors.Length)], false, 0f);
    }

    void Update()
    {
        if (Night.Now.State.Phase != NightPhase.Out || Night.Now.State.Left > Night.Length - Earliest || !Settings.JumpScares.IsOn) return;
        Transform view = Crew.Now.View.transform;
        if (door != null && Vector3.Distance(view.position, door.position) < Bangs && Dread.Now.MayStartle)
        {
            Mixer.Here.Play("Door banging", door.position);
            Dread.Now.Startled();
            door = null;
        }
        still = Vector3.Distance(view.position, before) < Moves * Time.deltaTime ? still + Time.deltaTime : 0f;
        before = view.position;
        if (hasBreathed || still < Stands || !Dread.Now.MayStartle) return;
        Mixer.Here.Play("Breathing close", view.position - view.forward * 0.5f);
        Dread.Now.Startled();
        hasBreathed = true;
    }
}
