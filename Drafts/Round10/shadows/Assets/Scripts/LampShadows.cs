using UnityEngine;

// Which lamps throw a shadow: those that light the most where you stand. One that shines all around has six sides to draw and a spot only one, so at most one of the first kind and two of the second.
public class LampShadows : MonoBehaviour
{
    const int MostAround = 1, MostSpots = 2;
    // Another lamp has to be this much brighter to take over, so that they do not swap back and forth.
    const float LookEvery = 0.25f, Fade = 2.5f, Stays = 1.4f, Here = 100f, Dark = 0.01f;

    public Room[] Rooms;
    public Transform Viewer;

    class Lamp
    {
        public Room Room;
        public Light Light;
        public bool IsSpot, IsChosen;
        public float Worth;
    }

    Lamp[] lamps;
    float untilLook;

    void Awake()
    {
        var all = new System.Collections.Generic.List<Lamp>();
        foreach (Room room in Rooms)
        {
            if (room == null) continue;
            foreach (Light light in room.Lamps)
            {
                if (light.shadows == LightShadows.None) continue;
                light.shadows = LightShadows.None;
                all.Add(new Lamp { Room = room, Light = light, IsSpot = light.type == LightType.Spot });
            }
        }
        lamps = all.ToArray();
    }

    void Update()
    {
        untilLook -= Time.deltaTime;
        if (untilLook <= 0f)
        {
            untilLook = LookEvery;
            Choose();
        }
        bool isGoing = false;
        foreach (Lamp lamp in lamps)
        {
            if (lamp.IsChosen || lamp.Light.shadows == LightShadows.None) continue;
            lamp.Light.shadowStrength = Mathf.Max(0f, lamp.Light.shadowStrength - Time.deltaTime * Fade);
            if (lamp.Light.shadowStrength <= 0f || !lamp.Room.IsShown) lamp.Light.shadows = LightShadows.None;
            else isGoing = true;
        }
        foreach (Lamp lamp in lamps)
        {
            if (!lamp.IsChosen) continue;
            if (lamp.Light.shadows == LightShadows.None)
            {
                if (isGoing) continue;
                (lamp.Light.shadows, lamp.Light.shadowStrength) = (LightShadows.Soft, 0f);
            }
            lamp.Light.shadowStrength = Mathf.Min(1f, lamp.Light.shadowStrength + Time.deltaTime * Fade);
        }
    }

    void Choose()
    {
        foreach (Lamp lamp in lamps)
        {
            Vector3 eye = Viewer.position;
            bool isLit = lamp.Room.IsShown && lamp.Light.enabled && lamp.Light.intensity > Dark;
            lamp.Worth = !isLit ? 0f : lamp.Light.intensity / (1f + (lamp.Light.transform.position - eye).sqrMagnitude);
            if (lamp.Room.Bounds.Contains(lamp.Room.transform.InverseTransformPoint(eye))) lamp.Worth *= Here;
            if (lamp.IsChosen) lamp.Worth *= Stays;
            lamp.IsChosen = false;
        }
        Pick(false, MostAround);
        Pick(true, MostSpots);
    }

    void Pick(bool isSpot, int most)
    {
        for (int i = 0; i < most; i++)
        {
            Lamp best = null;
            foreach (Lamp lamp in lamps) if (lamp.IsSpot == isSpot && !lamp.IsChosen && lamp.Worth > (best == null ? 0f : best.Worth)) best = lamp;
            if (best != null) best.IsChosen = true;
        }
    }
}
