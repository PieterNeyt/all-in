using System;
using UnityEngine;

[Serializable]
public class SmallState
{
    // One bit for every small door that is open.
    public int Open;
    // How often every discovery happened.
    public int[] Times = new int[0];
}

[Serializable]
public struct SmallAsk
{
    // The doors first, then the discoveries.
    public int Handle;
    public bool IsOpen;
}

// The tiny rooms behind the small doors, and what there is to discover in the castle, the same for both. A small door opens at once and has no
// part in the rules of the castle. The handles are numbered: the doors first, then the discoveries.
[DefaultExecutionOrder(-25)]
public class SmallRooms : Post<SmallState, SmallAsk>, IHandled
{
    // Nobody further away than this from a small door asks anything of it.
    const float Near = 7f, Spare = 0.06f, ShutsBeyond = 2.4f, ShutsAfter = 3f, SeenWithin = 7f, SeesAt = 28f, LooksAway = 65f, KeepsFree = 1.2f;

    public SmallDoor[] Doors;
    public Discovery[] Discoveries;
    public Transform Viewer;

    readonly Remark remark = new Remark();
    Player[] bodies;
    CharacterController[] solid;
    bool hasCaughtUp;

    protected override string Line => "small";

    void Awake()
    {
        State.Times = new int[Discoveries.Length];
        foreach (SmallDoor door in Doors)
        {
            door.Rest = door.Leaf.localRotation;
            foreach (GameObject part in door.Contents) part.SetActive(false);
        }
        foreach (Discovery thing in Discoveries)
        {
            if (thing.What != null) (thing.RestPlace, thing.RestTurn, thing.RestSize) = (thing.What.localPosition, thing.What.localRotation, thing.What.localScale);
            foreach (GameObject part in thing.On) part.SetActive(false);
        }
    }

    void Start()
    {
        bodies = Stage.Bodies;
        solid = Array.ConvertAll(bodies, b => b.GetComponent<CharacterController>());
        for (int i = 0; i < Doors.Length; i++)
        {
            SmallDoor door = Doors[i];
            Tune.Button($"Small rooms/{door.Name}", () => DevTools.GoTo(door.Way.TransformPoint(0f, 0f, -1.6f), door.Way.eulerAngles.y), this);
        }
        for (int i = 0; i < Discoveries.Length; i++)
        {
            int which = i;
            Tune.Button($"Discoveries/{Discoveries[i].Name}", () => { if (Decides) Happen(which); }, this);
        }
    }

    // ---- Touched

    public string PromptOf(int handle)
    {
        if (handle >= Doors.Length)
        {
            Discovery thing = Discoveries[handle - Doors.Length];
            return remark.Or(handle, thing.IsOther(State.Times[handle - Doors.Length]) ? thing.Back : thing.Prompt);
        }
        if (!IsOpen(handle)) return Doors[handle].Prompt;
        return IsAnybodyInTheWay(Doors[handle]) ? Prompts.No("Somebody stands in the doorway") : IsBetween(Doors[handle]) ? Prompts.No("Not without the other one") : "Shut it";
    }

    public bool IsHeldAt(int handle) => false;

    public void LetGo(int handle) { }

    public void Use(int handle)
    {
        if (handle >= Doors.Length && Discoveries[handle - Doors.Length].Says != "") remark.Say(handle, Discoveries[handle - Doors.Length].Says);
        Ask(new SmallAsk { Handle = handle, IsOpen = handle < Doors.Length && !IsOpen(handle) });
    }

    protected override void Judge(SmallAsk ask, int body)
    {
        if (ask.Handle >= Doors.Length)
        {
            Discovery thing = Discoveries[ask.Handle - Doors.Length];
            if (thing.CanGoBack || thing.Back != "" || State.Times[ask.Handle - Doors.Length] == 0) Happen(ask.Handle - Doors.Length);
        }
        else if (ask.IsOpen) Swing(ask.Handle, true);
        else if (CanShut(Doors[ask.Handle])) Swing(ask.Handle, false);
    }

    void Swing(int door, bool isOpen)
    {
        State.Open = isOpen ? State.Open | 1 << door : State.Open & ~(1 << door);
        Changed();
    }

    void Happen(int which)
    {
        State.Times[which]++;
        Changed();
    }

    // ---- Who is where

    bool IsOpen(int door) => (State.Open >> door & 1) != 0;

    bool IsInside(SmallDoor door, int body) => door.IsInside(door.Of(bodies[body].transform.position));
    bool IsInTheWay(SmallDoor door, int body) => door.IsInTheWay(door.Of(bodies[body].transform.position), bodies[body].Physique.Radius + Spare);
    bool IsAnybodyInTheWay(SmallDoor door) => IsInTheWay(door, 0) || IsInTheWay(door, 1);
    // One in, one out. They are chained together, so then it stays open.
    bool IsBetween(SmallDoor door) => IsInside(door, 0) != IsInside(door, 1);
    bool CanShut(SmallDoor door) => !IsAnybodyInTheWay(door) && !IsBetween(door);

    float Far(Vector3 place) => Mathf.Min((bodies[0].transform.position - place).sqrMagnitude, (bodies[1].transform.position - place).sqrMagnitude);

    bool Looks(int body, Vector3 place, float degrees) => Vector3.Angle(bodies[body].Eye.forward, place - bodies[body].Eye.position) < degrees;

    // ---- Every frame, but only for what somebody is near to

    protected override void Update()
    {
        base.Update();
        if (!KnowsAll) return;
        float delta = Time.deltaTime;
        for (int i = 0; i < Doors.Length; i++)
        {
            SmallDoor door = Doors[i];
            if (!IsOpen(i) && door.Opened <= 0f && Far(door.Way.position) > Near * Near) continue;
            if (Decides) Watch(i, door, delta);
            Show(i, door, delta);
        }
        for (int i = 0; i < Discoveries.Length; i++)
        {
            if (Decides && Discoveries[i].When == Happens.Unseen && State.Times[i] == 0) Watch(i, Discoveries[i]);
            Show(Discoveries[i], State.Times[i], delta);
        }
        hasCaughtUp = true;
    }

    void Watch(int which, SmallDoor door, float delta)
    {
        bool isOpen = IsOpen(which);
        // Somebody stepped in while it was falling shut, or the other computer was a moment behind.
        if (!isOpen && (IsBetween(door) || door.Opened > 0f && IsAnybodyInTheWay(door))) Swing(which, true);
        if (!isOpen) return;
        bool isLeft = !IsInside(door, 0) && !IsInside(door, 1) && Far(door.Way.position) > ShutsBeyond * ShutsBeyond;
        door.Alone = isLeft ? door.Alone + delta : 0f;
        if (door.Alone > ShutsAfter) Swing(which, false);
    }

    void Show(int which, SmallDoor door, float delta)
    {
        bool isOpen = IsOpen(which);
        float before = door.Opened;
        door.Opened = Mathf.MoveTowards(before, isOpen ? 1f : 0f, delta / door.Time);
        if (door.Opened != before)
        {
            if (before == 0f)
            {
                foreach (GameObject part in door.Contents) part.SetActive(true);
                Mixer.Here.Play("Creak", door.Way.position, 0.7f).pitch = 1.25f;
            }
            door.Leaf.localRotation = door.Rest * Quaternion.Euler(0f, door.Turn * Mathf.SmoothStep(0f, 1f, door.Opened), 0f);
            if (door.Opened == 0f) Mixer.Here.Play("Door shuts", door.Way.position, 0.5f).pitch = 1.3f;
        }
        // The leaf never pushes: it lets everybody through until it is shut and nobody stands in it.
        for (int i = 0; i < bodies.Length; i++) Physics.IgnoreCollision(door.Solid, solid[i], door.Opened > 0f || IsInTheWay(door, i));
        bool isInside = door.IsInside(door.Of(Viewer.position));
        if (door.Opened == 0f && door.Contents.Length > 0 && door.Contents[0].activeSelf != isInside) foreach (GameObject part in door.Contents) part.SetActive(isInside);
        if (door.Hum != "" && !IsInside(door, 0) && !IsInside(door, 1)) Mixer.Here.Keep(door.Hum, door.Way, Mathf.Lerp(0.12f, 0.55f, door.Opened));
    }

    void Watch(int which, Discovery thing)
    {
        if (thing.Behind >= 0)
        {
            SmallDoor door = Doors[thing.Behind];
            bool isAnybodyIn = IsInside(door, 0) || IsInside(door, 1);
            thing.IsSeen |= isAnybodyIn;
            if (thing.IsSeen && !isAnybodyIn && !IsOpen(thing.Behind) && door.Opened == 0f) Happen(which);
            return;
        }
        Vector3 place = thing.Room.transform.TransformPoint(thing.At);
        if (!thing.IsSeen)
        {
            for (int i = 0; i < bodies.Length; i++) thing.IsSeen |= (bodies[i].transform.position - place).sqrMagnitude < SeenWithin * SeenWithin && Looks(i, place, SeesAt);
            return;
        }
        // Nothing is put down where somebody stands.
        bool isTaken = thing.What != null && (thing.Place - thing.RestPlace).sqrMagnitude > 0.1f && Far(thing.What.parent.TransformPoint(thing.Place)) < KeepsFree * KeepsFree;
        if (!isTaken && !Looks(0, place, LooksAway) && !Looks(1, place, LooksAway)) Happen(which);
    }

    void Show(Discovery thing, int times, float delta)
    {
        bool isOther = thing.IsOther(times);
        if (times != thing.Shown)
        {
            thing.Shown = times;
            foreach (GameObject part in thing.On) part.SetActive(isOther);
            foreach (GameObject part in thing.Off) part.SetActive(!isOther);
            Vector3 place = thing.Room.transform.TransformPoint(thing.At);
            // Whoever comes in later hears nothing of what was.
            if (hasCaughtUp && thing.Sound != "") Mixer.Here.Play(thing.Sound, place, thing.Loud);
            if (hasCaughtUp && thing.Answer != "") thing.UntilAnswer = thing.AnswerAfter;
        }
        if (thing.UntilAnswer > 0f && (thing.UntilAnswer -= delta) <= 0f) Mixer.Here.Play(thing.Answer, thing.Room.transform.TransformPoint(thing.AnswerAt), 1f).pitch = 0.8f;
        float wanted = isOther ? 1f : 0f;
        if (thing.What == null || thing.Moved == wanted) return;
        thing.Moved = Mathf.MoveTowards(thing.Moved, wanted, delta / thing.Time);
        float share = Mathf.SmoothStep(0f, 1f, thing.Moved);
        thing.What.localPosition = Vector3.Lerp(thing.RestPlace, thing.Place, share);
        thing.What.localRotation = Quaternion.Slerp(thing.RestTurn, thing.Turn, share);
        thing.What.localScale = Vector3.Lerp(thing.RestSize, thing.Size, share);
    }
}
