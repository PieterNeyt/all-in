using System;

using UnityEngine;


// The plan of the castle in a corner of the screen, on each computer from the state both have. It comes by itself when the evening begins
// and when the rooms move for the first time; after that only on its key. Everybody can walk on while it is there.
// After the hands and the eyes of this frame.
[DefaultExecutionOrder(30)]
public class Guide : MonoBehaviour
{
    const float FirstLook = 5f, FirstRead = 7f, Moved = 4f;

    GuidePaper paper;

    NetStage stage;
    Moving castle;
    int hour;
    float untilPaper, open;
    bool isBegun, hasMoved;

    CastleState Now => castle.State;


    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Make() => DontDestroyOnLoad(new GameObject("Guide").AddComponent<Guide>().gameObject);

    void Awake() => paper = new GuidePaper(transform);

    void LateUpdate()
    {
        if (stage != NetStage.Now)
        {
            stage = NetStage.Now;
            (castle, isBegun, open) = (stage == null ? null : FindAnyObjectByType<Moving>(), false, 0f);
        }
        // A guest hears a moment later that the evening has begun.
        if (stage == null || castle == null || !Now.IsBegun || Now.IsOver || !stage.Me.HasControl)
        {
            paper.Hide();
            return;
        }
        if (!isBegun) (isBegun, hasMoved, hour, untilPaper) = (true, Now.Hour > Ring.Evening, Now.Hour, FirstLook);
        HoldBack();

        bool wasOpen = open > 0f;
        open -= Time.deltaTime;
        if (untilPaper > 0f && (untilPaper -= Time.deltaTime) <= 0f) open = FirstRead;
        if (Now.Hour != hour)
        {
            if (!hasMoved) open = Mathf.Max(open, Moved);
            (hour, hasMoved) = (Now.Hour, true);
        }

        if (PrivateNotes.IsTapped) (open, untilPaper) = (wasOpen ? 0f : float.PositiveInfinity, 0f);
        Transform eye = stage.Me.Eye;
        if (open > 0f && !wasOpen) Mixer.Here.Play("Rug lifted", eye.position - eye.forward * 0.4f, 0.45f).pitch = 1.9f;
        paper.Show(Now, open > 0f, Time.deltaTime);
    }

    // As long as the two are on different sides of the door that is open, every other one waits.
    void HoldBack()
    {
        bool areApart = AreApart();
        foreach (Moving.RoomDoor door in castle.Doors)
        {
            bool isOpenOne = door.Room == Now.Room && door.Port == Now.Port || door.Room == Now.Behind && door.Port == Now.BehindPort;
            door.Door.Waits = areApart && !isOpenOne ? "Not without the other one" : "";
        }

    }


    bool AreApart()
    {
        if (Now.Port < 0) return false;
        Transform port = castle.PortOf(Now.Room, Now.Port);
        bool isBeyond(Player body) => port.InverseTransformPoint(body.transform.position).z > 0f;
        return isBeyond(stage.Me) != isBeyond(stage.Other);
    }
}
