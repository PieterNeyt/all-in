using System;
using System.Collections.Generic;
using UnityEngine;

// Somebody dies: he kills him there, or everybody outside at one o'clock.
[Serializable]
public class Blow
{
    // How: see BlowAct.Of.
    public int Body, How;
    public float Since;
    // Where he stands and falls, and the way he looks.
    public RoomSpot At;
    // The hunter himself has him. Otherwise the demon comes up out of the floor.
    public bool IsHis;
    // He is dead by now, and lies there.
    public bool IsOver;
}

[Serializable]
public class BlowState { public List<Blow> Blows = new List<Blow>(); }

[Serializable]
public struct BlowAsk { }

// Which blow, where and since when is up to the host; every computer draws it from the time alone. After DemonLook, before NightEyes.
[DefaultExecutionOrder(46)]
public class LastBlow : Post<BlowState, BlowAsk>
{
    // How long the last picture stays after the word that he is dead: both come over their own line.
    const float Lingers = 0.3f, Same = 0.5f;
    // How far aside somebody may be put for it, and what room he and the demon need.
    const float Aside = 0.5f, HisRoom = 0.3f, FilmRoom = 0.15f, FromDoor = 0.4f, Tile = 0.3f, DoorHalf = 1.1f;
    const int Rings = 6, Ways = 8;
    const int Headings = 16;

    public static LastBlow Now { get; private set; }

    // Lies under whoever dies until the morning.
    public GameObject Pool;

    readonly BlowShow[] shown = new BlowShow[Crew.Most];
    readonly List<GameObject> pools = new List<GameObject>();
    DemonLook mould;
    int last = -1;

    protected override string Line => "last blow";

    void Awake() => Now = this;

    void Start()
    {
        // Never awake itself: every blow has a copy of it.
        mould = Instantiate(Hunter.Now.Look, transform);
        mould.gameObject.SetActive(false);
        for (int how = 0; how <= BlowAct.Hook; how++)
        {
            Mixer.Here.Prepare(Array.ConvertAll(BlowAct.Of(how).Sounds, s => s.name));
            if (how == BlowAct.Hook) continue;
            int one = how;
            Tune.Button($"Night/Blow/{BlowAct.Of(how).GetType().Name}", () => Begin(Crew.Now.Me, one, false, Crew.Now.At(Crew.Now.Me)), this);
        }
    }

    protected override void OnDestroy()
    {
        base.OnDestroy();
        if (Now == this) Now = null;
    }

    Blow Of(int body) => State.Blows.Find(b => b.Body == body);

    // Somebody is being killed.
    public bool IsBusy => State.Blows.Count > 0;
    public bool Has(int body) => Of(body) != null;

    // ---- Where it is decided

    protected override void Judge(BlowAsk ask, int body) { }

    // Gives how many seconds it lasts. When it is over: Night.Now.Die(body, where he lies).
    public float Strike(int body, RoomSpot him)
    {
        HunterState hunter = Hunter.Now.State;
        bool isHis = hunter.Mood == HunterMood.Drags && hunter.Prey == body && !Night.Now.IsTied(body);
        return Begin(body, Night.Now.IsTied(body) ? HowHung(body) : isHis ? Choose() : BlowAct.Dark, isHis, him);
    }

    // From a cross he is taken like anybody who is outside at one o'clock: there is no act on the cross itself.
    static int HowHung(int body) => NightTied.Now.HookOf(body).IsCross ? BlowAct.Dark : BlowAct.Hook;

    // Never the same one twice in a row.
    int Choose()
    {
        int how = last < 0 ? UnityEngine.Random.Range(0, BlowAct.Chosen) : (last + UnityEngine.Random.Range(1, BlowAct.Chosen)) % BlowAct.Chosen;
        last = how;
        return how;
    }

    float Begin(int body, int how, bool isHis, RoomSpot him)
    {
        if (Has(body)) return BlowAct.Of(how).Length;
        if (Minions.Now.Has(body)) Minions.Now.Drop(body);
        Bags.Now.LoseCompass(body);
        Bags.Now.DropAll(body);
        bool hasRoom = false;
        RoomSpot at = how == BlowAct.Hook ? NightTied.Now.SpotOf(body) : FindBlow(ref how, isHis, body, him, out hasRoom);
        BlowAct act = BlowAct.Of(how);
        var blow = new Blow { Body = body, How = how, IsHis = isHis, At = at };
        // So that he hunts on from where he is seen last.
        if (isHis && hasRoom) Hunter.Now.State.At = new RoomSpot(blow.At.Room, blow.At.At + Quaternion.Euler(0f, blow.At.Turn, 0f) * act.Stands, blow.At.Turn + (act.Stands.z < 0f ? 0f : 180f));
        State.Blows.Add(blow);
        Changed();
        return act.Length + Lingers;
    }

    // This one, or else the next that fits where he is. Dark needs the least, and is the last.
    static RoomSpot FindBlow(ref int how, bool isHis, int body, RoomSpot him, out bool hasRoom)
    {
        float belly = Girth.Belly(Crew.Now.Bodies[body].GetComponentInChildren<Walker>(true));
        RoomSpot stands = Night.Now.IsTied(body) ? NightTied.Now.SpotOf(body) : Crew.Now.At(body), at = stands;
        hasRoom = false;
        int first = how, tries = isHis ? BlowAct.Chosen + 1 : 1;
        for (int i = 0; i < tries && !hasRoom; i++)
        {
            how = !isHis ? first : i == BlowAct.Chosen ? BlowAct.Dark : (first + i) % BlowAct.Chosen;
            BlowAct act = BlowAct.Of(how);
            act.Belly = belly;
            at = FindStage(act, stands, him, out hasRoom);
        }
        return at;
    }

    // As near as possible to where he is, with free floor for all that both of them do and room for the camera. Where nothing fits he stays where he is.
    static RoomSpot FindStage(BlowAct act, RoomSpot body, RoomSpot him, out bool hasRoom)
    {
        NpcGround ground = House.Now.Ground(body.Room);
        // He keeps looking the way he looks, and that is at the demon when he has him.
        Vector3 toHim = him.Room == body.Room ? Vector3.ProjectOnPlane(him.At - body.At, Vector3.up) : Vector3.zero;
        float looks = toHim.magnitude > 0.2f ? Quaternion.LookRotation(toHim).eulerAngles.y : body.Turn, best = float.NegativeInfinity;
        RoomSpot found = body;
        hasRoom = false;
        if (House.Now.Rooms[body.Room].Bounds.max.y - body.At.y < act.High) return found;
        for (int spot = 0; spot <= Rings * Ways; spot++)
        {
            // Nothing further away than where it already fits.
            if (hasRoom && spot % Ways == 1) break;
            float far = Aside * ((spot + Ways - 1) / Ways);
            Vector3 place = body.At + Quaternion.Euler(0f, spot * 360f / Ways, 0f) * Vector3.forward * far;
            if (!ground.Stands(place, HisRoom, out Vector3 floor) || Mathf.Abs(floor.y - body.At.y) > 1f || !ground.Sees(body.At, floor)) continue;
            for (int i = 0; i < Headings; i++)
            {
                float turn = looks + i * 360f / Headings;
                Quaternion heading = Quaternion.Euler(0f, turn, 0f);
                if (!IsFree(ground, floor, heading, act)) continue;
                float worth = -far - Mathf.Abs(Mathf.DeltaAngle(looks, turn)) / 180f;
                foreach (Vector3 film in act.Films) if (ground.Stands(floor + heading * film, FilmRoom, out _) || ground.Stands(floor + heading * new Vector3(-film.x, 0f, film.z), FilmRoom, out _)) worth += 0.8f;
                if (worth <= best) continue;
                (best, found, hasRoom) = (worth, new RoomSpot(body.Room, floor, turn), true);
            }
        }
        return found;
    }

    // Everywhere on it one can stand, as high as in the middle and not in a doorway: the ground goes on under a shut door.
    static bool IsFree(NpcGround ground, Vector3 floor, Quaternion heading, BlowAct act)
    {
        (float left, float right, float back, float ahead) = act.Floor;
        int wide = Mathf.CeilToInt((right - left) / Tile), deep = Mathf.CeilToInt((ahead - back) / Tile);
        for (int x = 0; x <= wide; x++)
            for (int z = 0; z <= deep; z++)
            {
                Vector3 at = floor + heading * new Vector3(Mathf.Lerp(left, right, x / (float)wide), 0f, Mathf.Lerp(back, ahead, z / (float)deep));
                if (!ground.Stands(at, FilmRoom, out Vector3 under) || Mathf.Abs(under.y - floor.y) > 0.1f) return false;
                for (int port = 0; port < ground.Ports.Length; port++)
                {
                    Vector3 off = at - ground.Ports[port], way = ground.PortsOut[port];
                    if (Vector3.Dot(off, way) > -FromDoor && Mathf.Abs(Vector3.Dot(off, Vector3.Cross(Vector3.up, way))) < DoorHalf && Mathf.Abs(off.y) < 1f) return false;
                }
            }
        return true;
    }

    void Decide()
    {
        for (int i = State.Blows.Count - 1; i >= 0; i--)
        {
            Blow blow = State.Blows[i];
            float length = BlowAct.Of(blow.How).Length;
            // Whoever left the game, or was let out by the front door, does not die any more.
            if (!Crew.Now.IsPlaying(blow.Body) || !blow.IsOver && GreatDoor.IsEnd || blow.Since >= length + Lingers)
            {
                State.Blows.RemoveAt(i);
                Changed();
            }
            else if (!blow.IsOver && blow.Since >= length)
            {
                blow.IsOver = true;
                Night.Now.Die(blow.Body, blow.At);
                Changed();
            }
        }
    }

    // ---- On every computer

    protected override void Update()
    {
        foreach (Blow blow in State.Blows) blow.Since += Time.deltaTime;
        if (Decides) Decide();
        base.Update();
        if (Night.Now.State.Phase == NightPhase.Home) Clean();
    }

    // A blow that goes on already keeps its own time, or it would jump at every word of the host.
    protected override void Heard(BlowState before)
    {
        if (before == null) return;
        foreach (Blow blow in State.Blows)
        {
            Blow was = before.Blows.Find(b => b.Body == blow.Body && b.How == blow.How);
            if (was != null && Mathf.Abs(was.Since - blow.Since) < Same) blow.Since = was.Since;
        }
    }

    void LateUpdate()
    {
        for (int body = 0; body < Crew.Most; body++)
        {
            Blow blow = Of(body);
            if (blow == null)
            {
                shown[body]?.Stop();
                shown[body] = null;
                continue;
            }
            // Whoever is still in the scare of being dragged sees that to its end first.
            if (body == Crew.Now.Me && Hunter.Now.Look.IsScaring) continue;
            shown[body] ??= new BlowShow(this, blow, mould);
            shown[body].Show(blow);
        }
    }

    // On the floor of the room, because rooms are put elsewhere.
    public MeshRenderer Spill(RoomSpot at)
    {
        GameObject pool = Instantiate(Pool, House.Now.World(at) + Vector3.up * 0.003f, Quaternion.identity, House.Now.Rooms[at.Room].transform);
        pools.Add(pool);
        return pool.GetComponentInChildren<MeshRenderer>();
    }

    void Clean()
    {
        foreach (GameObject pool in pools) Destroy(pool);
        pools.Clear();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Clear() => Now = null;
}
