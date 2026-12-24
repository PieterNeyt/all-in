using System;
using UnityEngine;
using UnityEngine.UI;

[Serializable]
public class GreatDoorState
{
    // Seconds until the bang; below 0 when nothing burns.
    public float Left = -1f;
    public bool IsOpen;
}

[Serializable]
public struct GreatDoorAsk
{
    public int Nothing;
}

// Owner: gerald. The front door of the hall, tied up beyond reason. Origin on the floor in the middle of it, z into the hall.
public class GreatDoor : Post<GreatDoorState, GreatDoorAsk>, IUsable
{
    const float Fuse = 5f, Reach = 3.2f, Heard = 200f, Knocks = 9f, Flying = 3.5f, Outside = -1.3f, Fades = 2.2f, Waits = 1.2f;

    // By the scene builder: everything that ties it, the two leaves, what stops whoever walks, the bundle, and the light of the bang.
    public Transform Ties, LeafL, LeafR, Bundle;
    public Collider Solid;
    public Sparks Sparks, FuseSparks;
    public Light Flash;

    Transform[] pieces;
    Vector3[] speeds, spins;
    Image black;
    float flown = Flying, walked;
    bool wasOpen;

    protected override string Line => "front";

    public string Prompt => State.IsOpen || State.Left >= 0f ? "" : Bags.Now.Held(Crew.Now.Me) == Good.Dynamite ? "Light the fuse" : Prompts.No("It does not move");
    public void Use(Player player) => Ask(new GreatDoorAsk());

    void Awake()
    {
        pieces = new Transform[Ties.childCount];
        for (int i = 0; i < pieces.Length; i++) pieces[i] = Ties.GetChild(i);
        (speeds, spins) = (new Vector3[pieces.Length], new Vector3[pieces.Length]);
    }

    protected override void Judge(GreatDoorAsk ask, int body)
    {
        RoomSpot at = Crew.Now.At(body);
        if (State.IsOpen || State.Left >= 0f || at.Room != NightRing.Hall || Bags.Now.Held(body) != Good.Dynamite) return;
        if (Vector3.Distance(at.At, House.Now.Rooms[NightRing.Hall].transform.InverseTransformPoint(transform.position)) > Reach) return;
        Bags.Now.Spend(body);
        State.Left = Fuse;
        Changed();
    }

    protected override void Update()
    {
        base.Update();
        bool isHere = House.Now.IsPlaced(NightRing.Hall);
        if (State.Left >= 0f)
        {
            State.Left = Mathf.Max(0f, State.Left - Time.deltaTime);
            if (isHere)
            {
                Mixer.Here.Keep("Fuse burns", Bundle, 0.8f);
                FuseSparks.Fly(Time.deltaTime);
            }
            if (Decides && State.Left == 0f)
            {
                (State.Left, State.IsOpen) = (-1f, true);
                Hunter.Now.Noise(new RoomSpot(NightRing.Hall, House.Now.Rooms[NightRing.Hall].transform.InverseTransformPoint(transform.position)), Heard);
                Changed();
            }
        }
        if (Bundle.gameObject.activeSelf != State.Left >= 0f) Bundle.gameObject.SetActive(State.Left >= 0f);
        if (State.IsOpen && !wasOpen) Bang(isHere);
        wasOpen = State.IsOpen;
        Fly(Time.deltaTime);
        Leave(Time.deltaTime);
    }

    void Bang(bool isHere)
    {
        Solid.enabled = false;
        flown = 0f;
        for (int i = 0; i < pieces.Length; i++)
        {
            Vector3 way = pieces[i].position - Bundle.position + transform.forward * UnityEngine.Random.Range(0.6f, 2.4f);
            speeds[i] = way.normalized * UnityEngine.Random.Range(3f, 11f) + Vector3.up * UnityEngine.Random.Range(0f, 3f);
            spins[i] = UnityEngine.Random.insideUnitSphere * 540f;
        }
        Mixer.Here.Play("Great bang", isHere ? transform.position + Vector3.up * 1.5f : Crew.Now.Mine.Eye.position, isHere ? 1f : 0.35f);
        if (!isHere) return;
        Sparks.Burst();
        Player me = Crew.Now.Mine;
        Vector3 away = me.transform.position - transform.position;
        away.y = 0f;
        if (away.magnitude > Knocks) return;
        me.Stagger(1f);
        me.Nudge(away.normalized * Mathf.Lerp(5f, 1f, away.magnitude / Knocks));
    }

    void Fly(float delta)
    {
        Flash.enabled = flown < 0.5f;
        if (flown >= Flying) return;
        flown += delta;
        Flash.intensity = 60f * Mathf.Pow(Mathf.Clamp01(1f - flown / 0.5f), 2f);
        for (int i = 0; i < pieces.Length; i++)
        {
            speeds[i] += Vector3.down * 9.81f * delta;
            pieces[i].position += speeds[i] * delta;
            pieces[i].Rotate(spins[i] * delta, Space.World);
            if (pieces[i].position.y < transform.position.y + 0.06f && speeds[i].y < 0f) (speeds[i], spins[i]) = (new Vector3(speeds[i].x * 0.4f, -speeds[i].y * 0.2f, speeds[i].z * 0.4f), spins[i] * 0.3f);
        }
        // Blown out of the lock, away from the hall.
        float wide = 104f * (1f - Mathf.Exp(-flown * 7f));
        (LeafL.localRotation, LeafR.localRotation) = (Quaternion.Euler(0f, wide, 0f), Quaternion.Euler(0f, -wide, 0f));
        if (flown >= Flying) Ties.gameObject.SetActive(false);
    }

    // It gets dark around whoever walks out, and that is all there is.
    void Leave(float delta)
    {
        if (!State.IsOpen) return;
        Player me = Crew.Now.Mine;
        if (walked == 0f && (House.Now.Here != NightRing.Hall || transform.InverseTransformPoint(me.transform.position).z > Outside)) return;
        if (black == null) black = Paper.Block("Black", Paper.Screen("Outside", 90).transform, Vector2.zero, new Vector2(4000f, 2000f), Color.clear);
        me.HasControl = false;
        walked += delta;
        black.color = new Color(0f, 0f, 0f, Mathf.Clamp01(walked / Fades));
        Mixer.Here.Hold(1f);
        if (walked < Fades + Waits) return;
        enabled = false;
        Session.Home();
    }
}
