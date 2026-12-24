using System;
using UnityEngine;

[Serializable]
public class PansState
{
    // How many times somebody walked into one; which one was the last, and which way he went.
    public int Bumps, Bumped;
    public Vector2 Way;
}

[Serializable]
public struct PansAsk
{
    public int Which;
    public Vector2 Way;
}

// The pans above the long table of the kitchen. Whoever is taller than a pan and walks into it sets off the row, and is heard. Whoever is small enough, or crouches, passes below.
// They do not spare the host either: then everybody hears where he is.
[DefaultExecutionOrder(44)]
public class Pans : Post<PansState, PansAsk>
{
    public const int PerRow = 6;
    const float Heard = 9f, Creeps = 0.5f, Every = 0.6f, HostWide = 0.3f, Loud = 0.9f;

    public int Number;
    public Room Room;
    // Each turns around the hook it hangs on. Low: how high its bottom hangs; Half: how wide it is to the side.
    public Transform[] All;
    public float[] Low, Half;

    PanSwing swing;
    Vector3[] places;
    Quaternion[] rests;
    Vector3 hostWas;
    float untilMine, untilHost;
    int shown = -1;

    protected override string Line => "pans";

    void Awake()
    {
        swing = new PanSwing(All.Length, PerRow);
        (places, rests) = (Array.ConvertAll(All, p => p.localPosition), Array.ConvertAll(All, p => p.localRotation));
        swing.Struck += (which, hard) =>
        {
            if (House.Now.IsPlaced(Number)) Mixer.Here.Play("Pan clangs", All[which].position + Vector3.down * 0.6f, Loud * hard);
        };
    }

    protected override void Judge(PansAsk ask, int body) => Hit(ask.Which, ask.Way);

    void Hit(int which, Vector2 way)
    {
        (State.Bumped, State.Way) = (which, way);
        State.Bumps++;
        Changed();
    }

    protected override void Update()
    {
        base.Update();
        if (House.Now.Here == Number) BumpMe();
        if (Decides) BumpHim();
        Show();
    }

    void BumpMe()
    {
        untilMine -= Time.deltaTime;
        Player me = Crew.Now.Mine;
        Vector3 speed = Room.transform.InverseTransformDirection(me.Speed);
        int which = Touched(Room.transform.InverseTransformPoint(me.transform.position), speed, me.Physique.Radius, Mathf.Lerp(me.Physique.Tall, me.Physique.Low, me.Crouched));
        if (which < 0 || untilMine > 0f) return;
        untilMine = Every;
        Hunter.Now.Noise(new RoomSpot(Number, new Vector3(places[which].x, 0f, places[which].z)), Heard);
        Ask(new PansAsk { Which = which, Way = new Vector2(speed.x, speed.z) });
    }

    // He does not listen to himself.
    void BumpHim()
    {
        untilHost -= Time.deltaTime;
        HunterState him = Hunter.Now.State;
        if (him.Mood == HunterMood.Away || him.At.Room != Number)
        {
            hostWas = Vector3.positiveInfinity;
            return;
        }
        Vector3 speed = float.IsInfinity(hostWas.x) ? Vector3.zero : (him.At.At - hostWas) / Mathf.Max(Time.deltaTime, 0.001f);
        hostWas = him.At.At;
        int which = Touched(him.At.At, speed, HostWide, float.PositiveInfinity);
        if (which < 0 || untilHost > 0f) return;
        untilHost = Every;
        Hit(which, new Vector2(speed.x, speed.z));
    }

    // The nearest pan that he walks into. One that already swings wide has made room.
    int Touched(Vector3 feet, Vector3 speed, float wide, float tall)
    {
        var way = new Vector2(speed.x, speed.z);
        if (way.magnitude < Creeps) return -1;
        int found = -1;
        float nearest = float.PositiveInfinity;
        for (int i = 0; i < All.Length; i++)
        {
            if (feet.y + tall <= Low[i]) continue;
            var to = new Vector2(Mathf.Max(0f, Mathf.Abs(places[i].x - feet.x) - Half[i]), places[i].z - feet.z);
            float far = to.magnitude;
            if (far >= wide || far >= nearest || Vector2.Dot(way, new Vector2(places[i].x - feet.x, places[i].z - feet.z)) <= 0f) continue;
            (found, nearest) = (i, far);
        }
        return found;
    }

    void Show()
    {
        // Whoever comes in later does not hear what fell before.
        if (shown < 0 && KnowsAll) shown = State.Bumps;
        if (shown >= 0 && State.Bumps != shown)
        {
            shown = State.Bumps;
            swing.Hit(State.Bumped, State.Way);
        }
        if (swing.IsStill) return;
        swing.Step(Mathf.Min(Time.deltaTime, 0.05f));
        for (int i = 0; i < All.Length; i++)
        {
            Vector2 lean = swing.Leans[i];
            // The bottom goes the way it is pushed, so the top turns around what lies across it.
            All[i].localRotation = Quaternion.AngleAxis(lean.magnitude * Mathf.Rad2Deg, new Vector3(-lean.y, 0f, lean.x)) * rests[i];
        }
    }
}
