using System;
using UnityEngine;

// What is behind a door that leads to stone: a bare wall, or for once something that can be seen through the crack. It stands port to port like a room,
// so its z points at whoever looks. The things in it have no other life than this.
public class NookRoom : MonoBehaviour
{
    const float ChairAt = 1.3f, ChairTime = 0.7f, ChairFar = 0.5f, Shaken = 2.8f, EyeAt = 3.6f, EyeTime = 0.18f, EyeGoes = 9f, Tightens = 6f, Away = 75f, Closer = 0.5f;
    const int MostCloser = 3, FirstAgain = 6;

    [Serializable]
    public struct Thing
    {
        public Nook What;
        public GameObject Root;
    }

    public Thing[] Things;
    // The room itself, and what keeps people out of a crack.
    public GameObject Cell, Blocker, Chain;
    public Transform LeafSide;
    public GameObject Slack, Tight;
    public Transform Chair, Host, Pillow, Peeper, Eye;
    // Where somebody in here speaks.
    public Transform Mouth;
    public Transform Viewer;
    // Closer to the door every time you look away.
    public Transform Sleeper;
    // On the bare wall, another one every time.
    public GameObject[] Notes;

    Nook shown;
    Door door;
    float since;
    Vector3 chairRest, pillowRest, peeperRest, sleeperRest;
    int closer;
    bool wasAway;

    public static bool IsPeep(Nook nook) => nook >= Nook.Table && nook <= Nook.Eye;
    public Nook Shown => shown;

    void Awake() => (chairRest, pillowRest, peeperRest, sleeperRest) = (Chair.localPosition, Pillow.localPosition, Peeper.localPosition, Sleeper.localPosition);

    // Met is how many of these doors were opened, this one included.
    public void Show(Nook nook, Transform port, Door door, int met)
    {
        (shown, this.door, since) = (nook, door, 0f);
        gameObject.SetActive(nook != Nook.None);
        if (nook == Nook.None) return;
        transform.SetPositionAndRotation(port.position, port.rotation * Quaternion.Euler(0f, 180f, 0f));
        foreach (Thing thing in Things) thing.Root.SetActive(thing.What == nook);
        bool isPeep = IsPeep(nook);
        foreach (GameObject part in new[] { Cell, Blocker, Chain }) part.SetActive(isPeep);
        (Chair.localPosition, Pillow.localPosition, Peeper.localPosition) = (chairRest, pillowRest, peeperRest);
        Peeper.gameObject.SetActive(false);
        (Sleeper.localPosition, closer, wasAway) = (sleeperRest, 0, false);
        // The first wall comes second, the others after everything else.
        int note = met < FirstAgain ? 0 : 1 + (met - FirstAgain) % (Notes.Length - 1);
        for (int i = 0; i < Notes.Length; i++) Notes[i].SetActive(i == note);
        if (nook == Nook.Eye) Mixer.Here.Hold(EyeAt + 4f);
    }

    void Update()
    {
        float before = since;
        since += Time.deltaTime;
        if (!IsPeep(shown)) return;
        Quaternion leaf = door.Leaves[0].rotation;
        LeafSide.rotation = leaf;
        bool isTight = Quaternion.Angle(leaf, Chain.transform.rotation) > Tightens;
        if (isTight && !Tight.activeSelf) Mixer.Here.Play("Door chain", LeafSide.position, 0.8f);
        Slack.SetActive(!isTight);
        Tight.SetActive(isTight);
        bool IsNow(float moment) => before < moment && since >= moment;
        switch (shown)
        {
            case Nook.Table:
                if (IsNow(ChairAt)) Mixer.Here.Play("Crate pushed", Chair.position, 0.5f);
                Chair.localPosition = chairRest + Chair.localRotation * Vector3.back * (ChairFar * Mathf.SmoothStep(0f, 1f, (since - ChairAt) / ChairTime));
                break;
            case Nook.Pyjamas:
                bool isAway = Vector3.Angle(Viewer.forward, Sleeper.position + Vector3.up - Viewer.position) > Away;
                if (isAway && !wasAway && closer < MostCloser)
                {
                    closer++;
                    Sleeper.localPosition = sleeperRest + Vector3.forward * (Closer * closer);
                    Mixer.Here.Play("Step carpet", Sleeper.position, 0.5f);
                }
                wasAway = isAway;
                break;
            case Nook.Pillows:
                // He stops, and that is the whole point.
                float shake = since < Shaken ? Mathf.Abs(Mathf.Sin(since * 8f)) : 0f;
                Pillow.localPosition = pillowRest + Vector3.up * (0.07f * shake);
                Host.localRotation = Quaternion.Euler(3f * shake, Host.localEulerAngles.y, 0f);
                break;
            case Nook.Eye:
                Peeper.gameObject.SetActive(since > EyeAt && since < EyeGoes);
                Peeper.localPosition = peeperRest + Vector3.left * (0.45f * (1f - Mathf.SmoothStep(0f, 1f, (since - EyeAt) / EyeTime)));
                Eye.rotation = Quaternion.LookRotation(Viewer.position - Eye.position);
                break;
        }
    }
}
