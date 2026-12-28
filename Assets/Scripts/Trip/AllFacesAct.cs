using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Everything in the room gets the face of one friend and speaks along with him. Whichever you look straight at is silent, as if nothing ever happened.
public class AllFacesAct : TripAct
{
    // The act was timed for this many seconds.
    const float Timed = 11f;
    // They come out, find you all at once, begin to talk, scream without a sound and go back in.
    const float Out = 0.3f, Find = 2.3f, Talk = 3.1f, Scream = 8.3f, Back = 9.9f;
    // Degrees from the middle of the picture: from here on somebody is being looked at.
    const float Caught = 7f;
    // In metres from the joint of a neck.
    const float Seam = -0.045f;
    // Light Layers: only the faces, not the room.
    const uint Lamps = 1, Faces = 8;

    readonly Matrix4x4[] talking = new Matrix4x4[FacePlaces.Most], silent = new Matrix4x4[FacePlaces.Most];
    readonly Quaternion[] turns = new Quaternion[FacePlaces.Most];
    readonly float[] hushed = new float[FacePlaces.Most];
    FacePlaces.Place[] places;
    TripFriend friend;
    Mesh shut, moving;
    Vector3[] closed, wide, now;
    Material clay;
    Light lamp;
    float open, last;

    public override void Begin(Tripping trip)
    {
        // Alone there is nobody to hear: then it is one of those who stayed at home.
        friend = trip.Friends.Count > 0 ? trip.Friends[(int)(trip.Seed % (uint)trip.Friends.Count)] : null;
        int who = friend != null ? (int)friend.Who : 1 + (int)(trip.Seed % 3);
        Mesh rest = TripThings.Now.Heads[who];
        clay = TripThings.Now.Clay;
        moving = Instantiate(rest);
        moving.ClearBlendShapes();
        moving.MarkDynamic();
        (closed, wide) = (rest.vertices, new Vector3[rest.vertexCount]);
        // The neck ends flat below its seam: whatever it stands on hides that.
        for (int i = 0; i < closed.Length; i++)
            if (closed[i].y < Seam) closed[i].y = Seam + (closed[i].y - Seam) * 0.12f;
        now = new Vector3[closed.Length];
        shut = Instantiate(moving);
        shut.SetVertices(closed);
        rest.GetBlendShapeFrameVertices(rest.GetBlendShapeIndex("Open"), 0, wide, null, null);

        places = FacePlaces.In(TripRoom.Here, trip.View.transform, trip.Seed);
        for (int i = 0; i < places.Length; i++) (turns[i], hushed[i]) = (places[i].Turn, 0f);
        (open, last) = (0f, 0f);

        lamp = new GameObject("Lamp of the faces").AddComponent<Light>();
        (lamp.type, lamp.color, lamp.range, lamp.shadows, lamp.intensity) = (LightType.Point, new Color(1f, 0.8f, 0.62f), 26f, LightShadows.None, 0f);
        lamp.gameObject.AddComponent<UniversalAdditionalLightData>().renderingLayers = Faces;
        lamp.transform.SetParent(trip.View.transform, false);
        // Low and far behind you, so that the nearest is not much brighter than the last.
        lamp.transform.localPosition = new Vector3(-2.2f, -0.6f, -4.5f);
    }

    static float Soft(float from, float to, float v) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, v));

    // Syllables of nobody, for whoever is alone and under a voice that is quiet.
    static float Murmur(float t) => Mathf.Max(0f, Mathf.Sin(t * 13f) * 0.6f + Mathf.Sin(t * 8.3f + 1f) * 0.5f) * Mathf.Clamp01(0.4f + Mathf.Sin(t * 1.9f));

    public override void Show(Tripping trip, float at, float length)
    {
        float t = at * Timed / length, step = Mathf.Clamp(at - last, 0f, 0.1f);
        last = at;
        Transform view = trip.View.transform;
        float murmur = Murmur(t), voice = friend != null ? Mathf.Max(friend.Voice(), 0.3f * murmur) : 0.8f * murmur;
        float scream = Soft(Scream, Scream + 0.5f, t) * Soft(Back + 0.5f, Back, t), talk = Soft(Talk, Talk + 0.2f, t) * Soft(Scream, Scream - 0.3f, t);
        open = Mathf.Lerp(open, Mathf.Clamp01(voice * 1.2f) * talk + 1.25f * scream, 1f - Mathf.Exp(-28f * step));
        for (int i = 0; i < now.Length; i++) now[i] = closed[i] + wide[i] * open;
        moving.SetVertices(now);

        int loud = 0, still = 0;
        for (int i = 0; i < places.Length; i++)
        {
            FacePlaces.Place place = places[i];
            // The nearest come first, and they push: a little too far, and back.
            float begins = Out + place.Later * 1.5f, u = Mathf.InverseLerp(begins, begins + 0.7f, t);
            float shown = (1f - Mathf.Pow(1f - u, 3f) + 0.35f * Mathf.Sin(u * Mathf.PI) * (1f - u)) * Soft(Back + 0.9f - place.Later * 0.4f, Back + 0.2f - place.Later * 0.2f, t);
            if (shown <= 0.01f) continue;
            Vector3 to = view.position - place.At;
            bool isCaught = scream <= 0f && t > Talk && Vector3.Angle(-to, view.forward) < Caught;
            hushed[i] = Mathf.MoveTowards(hushed[i], isCaught ? 1f : 0f, step * (isCaught ? 8f : 1.2f));

            // All in the same moment, too fast for a neck.
            Quaternion wanted = t < Find ? place.Turn * Quaternion.Euler(0f, 14f * Mathf.Sin(t * 1.3f + i), 0f) : Quaternion.LookRotation(to, view.up * 0.25f + Vector3.up);
            turns[i] = Quaternion.Slerp(turns[i], wanted, 1f - Mathf.Exp((t < Find + 0.6f ? -11f : -5f) * step));
            float nod = open * (1f - hushed[i]), beside = Mathf.Sin(t * 3.1f + i * 1.7f) * 5f * talk * (1f - hushed[i]) + 11f * hushed[i] * (i % 2 * 2f - 1f) + 3f * scream * Mathf.Sin(t * 41f + i * 2f) * (trip.IsCalm ? 0f : 1f);
            Quaternion turn = turns[i] * Quaternion.Euler(-7f * nod, 0f, beside);
            // Whoever walks up to one finds nothing there: never a face against the lens, and the large one earlier.
            float size = place.Size * shown * (place.Size > FacePlaces.Large ? Mathf.InverseLerp(2.2f, 4.2f, to.magnitude) : Mathf.InverseLerp(1.35f, 1.75f, to.magnitude)) * (1f + 0.07f * nod + 0.45f * scream);
            Vector3 foot = place.At + to.normalized * (scream * 0.22f * place.Size) - turn * Vector3.up * (0.1f * size);
            Matrix4x4 matrix = Matrix4x4.TRS(foot, turn, Vector3.one * size);
            if (hushed[i] > 0.5f) silent[still++] = matrix;
            else talking[loud++] = matrix;
        }

        lamp.intensity = 170f * Soft(Out, Find, t) * Soft(Back + 0.9f, Back, t);
        var how = new RenderParams(clay) { camera = trip.View, worldBounds = new Bounds(view.position, Vector3.one * 60f), shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, renderingLayerMask = Lamps | Faces };
        if (loud > 0) Graphics.RenderMeshInstanced(how, moving, 0, talking, loud);
        if (still > 0) Graphics.RenderMeshInstanced(how, shut, 0, silent, still);
    }

    public override void End(Tripping trip)
    {
        TripRoom.Discard(moving);
        TripRoom.Discard(shut);
        TripRoom.Discard(lamp.gameObject);
    }
}
