using System.Linq;
using UnityEngine;

// The last day as this computer sees and hears it: all lamps out but one cold one at the way on, and a weak one far from it; the bounced light nearly gone; a thick cold mist; and the house that moans.
// After everything that gives lamps their strength.
[DefaultExecutionOrder(48)]
public class LastDayMood : MonoBehaviour
{
    // How strong the lamp at the way on is and the other one, and how far they reach.
    static float Guides = 5f, Weak = 0.9f, Reach = 7f;
    // Of the bounced light, in the rooms and in the mirror, where the moon is the only lamp.
    static float Bounced = 0.16f, InMirror = 0.1f, Moon = 5f;
    // How thick the mist is against every other night, and its colour.
    static float Thick = 2.2f;
    static readonly Color Cold = new Color(0.5f, 0.78f, 0.84f), Mist = new Color(0.012f, 0.02f, 0.024f);
    // In seconds: until the lamps are out when the door opens, and between two sounds of the house.
    const float GoesOut = 1.6f, Soonest = 9f, Latest = 21f;
    const float DroneLoud = 0.5f, FarFrom = 7f, FarTo = 13f, LocksAfter = 0.55f;
    static readonly string[] Heard = { "Far steps", "Far laugh", "Far dragging", "Far chains", "Whispers behind", "Muffled scream", "Far creaks", "Breath beside" };

    struct Lamp
    {
        public Light Light;
        public float Full, Range;
        public Color Color;
        public int Room;
        public bool IsMoon;
    }

    Lamp[] lamps;
    RoomLight[] bounced;
    AudioSource drone;
    Air air;
    (Color mist, Color glow, float thick) clear;
    float dark, heard, untilSound = 5f, untilLock = -1f;
    int last = -1, passed;
    Vector3 lockAt;
    bool isOn;

    void Start()
    {
        lamps = House.Now.Rooms.SelectMany((room, i) => room == null ? new Lamp[0] : room.Lamps.Select(light => new Lamp { Light = light, Full = light.intensity, Range = light.range, Color = light.color, Room = i, IsMoon = i == NightRing.Mirror && light.type == LightType.Spot })).ToArray();
        bounced = House.Now.Rooms.Select(room => room == null ? null : room.GetComponent<RoomLight>()).ToArray();
        air = House.Now.Air;
        clear = (air.Mist, air.Glow, air.Density);
        drone = Mixer.Here.Flat("Last day drone", gameObject);
        Tune.Slider("Last day/Guiding lamp", () => Guides, v => Guides = v, 0f, 20f, this);
        Tune.Slider("Last day/Other lamp", () => Weak, v => Weak = v, 0f, 6f, this);
        Tune.Slider("Last day/Bounced light", () => Bounced, v => Bounced = v, 0f, 1f, this);
        Tune.Slider("Last day/Bounced in the mirror", () => InMirror, v => InMirror = v, 0f, 1f, this);
        Tune.Slider("Last day/Mist", () => Thick, v => Thick = v, 0f, 8f, this);
    }

    void LateUpdate()
    {
        bool isNow = LastDay.Now.IsUnderway;
        if (isNow != isOn) Turn(isNow);
        if (!isOn) return;
        if (GreatDoor.IsEnd)
        {
            // Outside it is morning.
            drone.Stop();
            return;
        }
        dark = Mathf.MoveTowards(dark, 1f, Time.deltaTime / GoesOut);
        Shine();
        air.Density = Mathf.Lerp(clear.thick, clear.thick * Thick, dark);
        (air.Mist, air.Glow) = (Color.Lerp(clear.mist, Mist, dark), Color.Lerp(clear.glow, Mist, dark));
        air.Set();
        // In the mirror only the one tone of LastDayMusic, and after the door nothing.
        bool isStill = LastDay.Now.State.Stage is EndStage.Mirror or EndStage.Flight or EndStage.Out;
        heard = Mathf.MoveTowards(heard, isStill ? 0f : 1f, Time.deltaTime / GoesOut);
        drone.volume = DroneLoud * dark * heard * Mixer.Here.Things;
        if (!isStill) Sound(Time.deltaTime);
        Lock(Time.deltaTime);
    }

    void Turn(bool isNow)
    {
        (isOn, dark, passed) = (isNow, 0f, 0);
        if (isNow)
        {
            drone.Play();
            return;
        }
        drone.Stop();
        foreach (Lamp lamp in lamps) (lamp.Light.intensity, lamp.Light.range, lamp.Light.color) = (lamp.Full, lamp.Range, lamp.Color);
        foreach (RoomLight light in bounced) if (light != null) light.Power = 1f;
        (air.Mist, air.Glow, air.Density) = clear;
        air.Set();
    }

    void Shine()
    {
        float here = (1f - 0.85f * RoadSights.Now.Dip) * (1f - 0.94f * LordActs.Now.Dark);
        for (int room = 0; room < bounced.Length; room++) if (bounced[room] != null) bounced[room].Power = Mathf.Lerp(1f, room == NightRing.Mirror ? InMirror : Bounced * here, dark);
        for (int i = 0; i < lamps.Length; i++)
        {
            Lamp lamp = lamps[i];
            if (!House.Now.Rooms[lamp.Room].IsShown) continue;
            // Slow, and never quite out: no flashes.
            float shiver = 0.72f + 0.28f * Mathf.PerlinNoise(Time.time * 1.7f, i * 7.3f);
            float wanted = lamp.IsMoon ? Moon : lamp.Room == NightRing.Mirror ? 0f : Share(i) * shiver * here;
            lamp.Light.intensity = Mathf.Lerp(lamp.Full, wanted, dark);
            if (wanted == 0f || lamp.IsMoon) continue;
            lamp.Light.color = Color.Lerp(lamp.Color, Cold, dark);
            lamp.Light.range = Mathf.Lerp(lamp.Range, Reach, dark);
        }
    }

    // The lamp nearest to the way on, and the one furthest from it. On the way back the way is the other one.
    float Share(int which)
    {
        int room = lamps[which].Room, place = LastDay.Now.Road.IndexOf(room);
        if (place < 0) return 0f;
        bool isBack = LastDay.Now.IsWayBack;
        if (isBack && place == 0 || !isBack && place == LastDay.Now.Road.Count - 1) return 0f;
        Vector3 way = isBack && room == NightRing.Hall ? GreatDoor.Now.transform.position : House.Now.World(isBack ? BackFrom(place) : House.Now.PortOf(room, LastDay.Now.PortTo(place)));
        int near = -1, far = -1;
        float nearest = float.PositiveInfinity, furthest = 0f;
        for (int i = 0; i < lamps.Length; i++)
        {
            if (lamps[i].Room != room) continue;
            float distance = (lamps[i].Light.transform.position - way).sqrMagnitude;
            if (distance < nearest) (near, nearest) = (i, distance);
            if (distance > furthest) (far, furthest) = (i, distance);
        }
        return which == near ? Guides : which == far ? Weak : 0f;
    }

    static RoomSpot BackFrom(int place)
    {
        int port = LastDay.Now.PortTo(place - 1);
        House.Now.Behind(LastDay.Now.Road[place - 1], port, out int own);
        return House.Now.PortOf(LastDay.Now.Road[place], own);
    }

    // Now and then, somewhere around, and never the same twice in a row.
    void Sound(float delta)
    {
        if ((untilSound -= delta) > 0f || Mixer.IsTalking() || Voice.IsFriendTalking) return;
        untilSound = Random.Range(Soonest, Latest);
        int next = Random.Range(0, Heard.Length - 1);
        last = next >= last && last >= 0 ? next + 1 : next;
        bool isLoud = Heard[last] == "Muffled scream" && !Settings.JumpScares.IsOn;
        Vector3 way = Quaternion.Euler(0f, Random.Range(0f, 360f), 0f) * Vector3.forward;
        Mixer.Here.Play(Heard[last], Crew.Now.View.transform.position + way * (Heard[last] is "Whispers behind" or "Breath beside" ? 0.5f : Random.Range(FarFrom, FarTo)), isLoud ? 0.4f : 1f);
    }

    // The door behind the last one falls shut, and then its lock.
    void Lock(float delta)
    {
        if (untilLock > 0f && (untilLock -= delta) <= 0f) Mixer.Here.Play("Door lock", lockAt);
        int now = LastDay.Now.State.Passed;
        if (now > passed && House.Now.IsPlaced(LastDay.Now.Road[now]))
        {
            House.Now.Behind(LastDay.Now.Road[now - 1], LastDay.Now.PortTo(now - 1), out int own);
            lockAt = House.Now.World(House.Now.PortOf(LastDay.Now.Road[now], own)) + Vector3.up * 1.2f;
            Mixer.Here.Play("Great bang", lockAt, Settings.JumpScares.IsOn ? 0.55f : 0.25f);
            untilLock = LocksAfter;
        }
        passed = now;
    }
}
