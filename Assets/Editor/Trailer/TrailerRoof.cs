using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// The roof of the room comes off and somebody takes hold of the wall, with the dollhouse, the dust and the hand of TripFinale. Nobody sees whose fingers they are.
public class TrailerRoof
{
    // Seconds from the first finger to the grip, and how fast that is; metres of the dollhouse.
    const float Slides = 0.55f, Grips = 0.13f, Over = 0.9f, Above = 1.1f, Away = 7f;
    // A light layer of its own: the lamps of the room leave the hand dark.
    const uint Own = 8;

    static readonly Quaternion flat = Quaternion.LookRotation(Vector3.down, Vector3.back);

    readonly TripFinale finale;
    readonly Tripping trip;
    readonly TripFinale.Place place;
    readonly FinaleDust dust;
    readonly Light rim, back, face, up, over;
    readonly Vector3 edge;
    readonly float grabs, felt;

    // Stands: where the camera is, in the room. Feels and grabs: when the first finger comes and when all of them do. Film: the second of the finale at which they do.
    public TrailerRoof(Room room, Camera eye, Vector3 stands, float feels, float grabs, float film)
    {
        (felt, this.grabs) = (feels, grabs);
        finale = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(TripFinaleSetup.Path)).GetComponent<TripFinale>();
        finale.enabled = false;
        int number = Array.FindIndex(finale.Places, p => p.Name == room.Name);
        if (number < 0) throw new ArgumentException($"{room.Name} is not in the dollhouse.");
        place = finale.Places[number];
        House.Mark(room, number);
        var planes = new Vector4[(NightRing.Most + 1) * Sightlines.PerRoom];
        Sightlines.All(planes, 0, planes.Length);
        Shader.SetGlobalVectorArray("_DoorwaySides", planes);
        Shader.SetGlobalFloatArray("_DoorwayLights", Enumerable.Repeat(65535f, NightRing.Most + 1).ToArray());
        var dreams = new GameObject("Trailer trip");
        dreams.SetActive(false);
        trip = dreams.AddComponent<Tripping>();
        trip.View = eye;
        finale.Set(trip, Object.FindAnyObjectByType<Air>(), room, new RoomSpot(number, new Vector3(stands.x, 0f, stands.z), 0f), Vector3.up * stands.y);
        dust = (FinaleDust)typeof(TripFinale).GetField("dust", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(finale);

        // The other rooms would tell what it is.
        foreach (TripFinale.Place other in finale.Places) if (other.Room != null && other.Room != place.Room) other.Room.gameObject.SetActive(false);
        for (Transform top = finale.NurseryLid; top != finale.World; top = top.parent) if (top.parent == finale.World) top.gameObject.SetActive(false);
        // Only the ceiling of the room itself.
        foreach (Renderer part in finale.Lid.GetComponentsInChildren<Renderer>(true)) if (!part.GetComponentsInParent<Transform>(true).Any(p => p.name == "Above the saw")) part.enabled = false;
        edge = new Vector3(place.Walls.center.x, place.Saw, place.Walls.min.z);
        finale.Left.transform.localScale *= 1.3f;
        var dark = new MaterialPropertyBlock();
        dark.SetFloat("_Dimmed", 0.74f);
        foreach (Renderer part in finale.Left.GetComponentsInChildren<Renderer>(true))
        {
            part.renderingLayerMask = Own;
            part.SetPropertyBlock(dark);
        }
        rim = Lamp("Rim", new Color(1f, 0.66f, 0.34f), 16f, 1 | Own, LightShadows.Soft);
        back = Lamp("Back", new Color(1f, 0.62f, 0.3f), 14f, Own, LightShadows.None);
        face = Lamp("Face", new Color(1f, 0.78f, 0.6f), 14f, Own, LightShadows.None);
        up = Lamp("Up", new Color(1f, 0.8f, 0.58f), 22f, 1, LightShadows.None);
        // Lays the shadow of the fingers on the wall.
        over = Lamp("Over", new Color(1f, 0.8f, 0.55f), 9f, 1, LightShadows.Soft);
        void Fall(FinaleDust.Kind kind, float at, float lasts, int count, float size, Vector3 way, float wild) =>
            dust.Bursts.Add(new FinaleDust.Burst { Kind = kind, At = at, Lasts = lasts, Count = count, Size = size, From = edge + new Vector3(0f, -0.1f, 0.5f), Spread = new Vector3(2.6f, 0.15f, 0.3f), Way = way, Wild = wild, Floor = 0f });
        Fall(FinaleDust.Kind.Chunk, film, 0.12f, 60, 0.55f, new Vector3(0f, 1f, 3.4f), 1.6f);
        Fall(FinaleDust.Kind.Chunk, film + 0.15f, 0.9f, 60, 0.3f, new Vector3(0f, 0.2f, 1.6f), 1f);
        Fall(FinaleDust.Kind.Cloud, film, 0.2f, 6, 0.9f, new Vector3(0f, -0.6f, 1.2f), 0.7f);
    }

    Light Lamp(string name, Color color, float range, uint layers, LightShadows shadows)
    {
        var lamp = new GameObject("Trailer " + name).AddComponent<Light>();
        lamp.transform.SetParent(finale.World, false);
        (lamp.type, lamp.color, lamp.range, lamp.shadows) = (LightType.Point, color, range, shadows);
        lamp.GetUniversalAdditionalLightData().renderingLayers = layers;
        return lamp;
    }

    // Before the camera has its place.
    public void Move(float film, float delta) => finale.Move(trip, film, delta, Vector2.zero);

    // Tilt: how many degrees the ceiling is open, on hinges at the far wall.
    public void Show(float t, float film, float tilt, Camera eye)
    {
        if (!finale.World.gameObject.activeSelf) return;
        var hinge = new Vector3(0f, place.Saw, place.Walls.max.z);
        finale.Lid.localRotation = Quaternion.Euler(tilt, 0f, 0f);
        finale.Lid.localPosition = hinge - finale.Lid.localRotation * hinge;
        foreach (Renderer part in finale.Host.GetComponentsInChildren<Renderer>()) part.enabled = false;
        finale.Right.gameObject.SetActive(false);
        Hold(t);

        float gap = Mathf.Sin(tilt * Mathf.Deg2Rad) * place.Walls.size.z, open = Mathf.Clamp01(gap / 1.2f);
        finale.Gap.intensity = 45f * open;
        finale.Edge.intensity = finale.Candle.intensity = finale.Low.intensity = 0f;
        (rim.intensity, back.intensity, face.intensity, up.intensity) = (110f * open, 75f * open, 1.6f, (12f + 1.1f * tilt) * Mathf.Clamp01(gap / 0.4f));
        rim.transform.localPosition = edge + new Vector3(4.6f, 3.2f, -0.6f);
        back.transform.localPosition = edge + new Vector3(-4.6f, 2.6f, -0.4f);
        face.transform.localPosition = edge + new Vector3(-2.5f, 1.5f, 6f);
        over.intensity = 16f * open;
        over.transform.localPosition = edge + new Vector3(-1.2f, 1.7f, 2.9f);
        up.transform.localPosition = new Vector3(place.Walls.center.x + 1.5f, 2.5f, place.Walls.center.z + 0.5f);

        // Light falls in until the hand comes; after that only behind it and along the sides.
        float falls = 1f - Mathf.SmoothStep(0f, 1f, (t - felt + 0.4f) / 0.4f);
        for (int i = 0; i < dust.Beams.Count; i++)
        {
            FinaleDust.Beam beam = dust.Beams[i];
            beam.Strength *= falls;
            dust.Beams[i] = beam;
        }
        dust.Beams.Add(new FinaleDust.Beam { From = edge + new Vector3(0f, 14f, -16f), Side = Vector3.right * 22f, Down = Vector3.down * 18f, Strength = 1.5f * open });
        // Outside it is only bright.
        eye.backgroundColor = Color.Lerp(eye.backgroundColor, new Color(0.95f, 0.8f, 0.56f), open);
        dust.Show(film, finale.World.localToWorldMatrix, eye, 1f, 0f);
    }

    void Hold(float t)
    {
        GiantHand hand = finale.Left;
        float slides = Mathf.SmoothStep(0f, 1f, (t - felt) / Slides), grips = Mathf.Clamp01((t - grabs) / Grips), holds = Mathf.SmoothStep(0f, 1f, (t - grabs - Grips) / 0.9f);
        grips *= grips;
        hand.gameObject.SetActive(slides > 0f);
        hand.transform.localRotation = flat;
        (hand.Curl, hand.Pinch, hand.Restless) = (Mathf.Lerp(0.6f, 0.85f, grips) + 0.12f * holds, 0f, 0f);
        hand.Pose(t);
        // Its last joint but one is just past the wall.
        GiantHand.Knuckle middle = Array.Find(hand.Knuckles, k => k.Finger == 2 && k.Link == 0), last = Array.Find(hand.Knuckles, k => k.Finger == 1 && k.Link == 2);
        Vector3 at = finale.World.InverseTransformPoint(last.First.position), across = finale.World.InverseTransformPoint(middle.First.position);
        Vector3 to = new Vector3(edge.x, edge.y + Above - 0.12f * grips, edge.z + Over - Away * (1f - slides) + 0.25f * holds);
        hand.transform.localPosition += new Vector3(to.x - across.x, to.y - at.y, to.z - at.z);
        // The first finger feels, the others wait above it; then all come down.
        float taps = 20f * Mathf.Max(0f, Mathf.Sin((t - felt - 0.3f) * 13f)) * Mathf.Clamp01((t - felt - 0.3f) * 5f), waits = 1f - grips;
        foreach (GiantHand.Knuckle knuckle in hand.Knuckles)
        {
            if (knuckle.Finger == 0 || knuckle.Link != 0) continue;
            float lift = knuckle.Finger == 1 ? taps : 24f + 4f * knuckle.Finger + 3f * Mathf.Sin(t * 5f + knuckle.Finger);
            knuckle.First.localRotation *= Quaternion.Euler(lift * waits, 0f, 0f);
        }
        // The sleeve stays behind the hand.
        hand.Point(finale.World.TransformDirection(new Vector3(0f, -0.25f, -1f)));
    }

    public void Remove()
    {
        finale.Leave();
        Object.Destroy(trip.gameObject);
        Object.Destroy(finale.gameObject);
    }
}
