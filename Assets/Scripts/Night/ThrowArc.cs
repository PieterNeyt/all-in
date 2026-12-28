using UnityEngine;
using UnityEngine.Rendering;

// The dotted way of what is about to be thrown, and a ring where it comes to lie. Only on this computer.
public class ThrowArc
{
    const float Apart = 0.26f, Runs = 0.7f, Dot = 0.03f, DotFar = 0.004f, FromHand = 0.35f, Leaves = 0.3f, Wide = 0.17f, Rim = 0.025f, Above = 0.015f;
    const int Queue = 3903, Corners = 28, MostDots = 80;
    static readonly int Strength = Shader.PropertyToID("_FocusStrength");
    static readonly Color Warm = new Color(1f, 0.78f, 0.45f);

    readonly Material look;
    readonly Mesh ball, ring;
    readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

    public ThrowArc()
    {
        look = LootGlow.Glow(Warm, 0.9f, 0.5f, CompareFunction.LessEqual, Queue);
        // The shader asks how far the focus is, and there is none now.
        block.SetFloat(Strength, 1f);
        GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ball = sphere.GetComponent<MeshFilter>().sharedMesh;
        Object.Destroy(sphere);
        ring = Ring();
    }

    public void Gone()
    {
        Object.Destroy(look);
        Object.Destroy(ring);
    }

    static Mesh Ring()
    {
        var places = new Vector3[Corners * 2];
        var normals = new Vector3[Corners * 2];
        var sides = new int[Corners * 6];
        for (int i = 0; i < Corners; i++)
        {
            float turn = i * 2f * Mathf.PI / Corners;
            var way = new Vector3(Mathf.Sin(turn), 0f, Mathf.Cos(turn));
            (places[i * 2], places[i * 2 + 1]) = (way * (Wide - Rim), way * Wide);
            (normals[i * 2], normals[i * 2 + 1]) = (Vector3.up, Vector3.up);
            int a = i * 2, b = (i + 1) % Corners * 2;
            (sides[i * 6], sides[i * 6 + 1], sides[i * 6 + 2], sides[i * 6 + 3], sides[i * 6 + 4], sides[i * 6 + 5]) = (a, a + 1, b + 1, a, b + 1, b);
        }
        return new Mesh { name = "Landing mark", vertices = places, normals = normals, triangles = sides };
    }

    // Hand: where the thing is now. The way itself begins in the middle of the body.
    public void Draw(Camera view, Flight flight, RoomSpot lands, Vector3 hand)
    {
        Vector3 eye = view.transform.position, aside = hand - House.Now.World(ThrowRules.At(flight, 0f)), was = hand;
        float until = FromHand + Time.unscaledTime * Runs % Apart;
        int dots = 0;
        for (float t = 0f; t < flight.Lasts && dots < MostDots; t += 0.015f)
        {
            RoomSpot at = ThrowRules.At(flight, t);
            if (!House.Now.IsPlaced(at.Room)) return;
            float leaves = Mathf.Clamp01(1f - t / Leaves);
            Vector3 place = House.Now.World(at) + aside * (leaves * leaves);
            until -= (place - was).magnitude;
            was = place;
            if (until > 0f) continue;
            until += Apart;
            dots++;
            Draw(view, ball, Matrix4x4.TRS(place, Quaternion.identity, Vector3.one * (Dot + DotFar * (place - eye).magnitude)), place);
        }
        if (!House.Now.IsPlaced(lands.Room)) return;
        Vector3 end = House.Now.World(lands) + Vector3.up * Above;
        Draw(view, ring, Matrix4x4.TRS(end, Quaternion.identity, Vector3.one * (1f + 0.06f * Mathf.Sin(Time.unscaledTime * 6f))), end);
    }

    void Draw(Camera view, Mesh mesh, Matrix4x4 place, Vector3 middle)
    {
        RenderParams way = Focus.Way(look, view, new Bounds(middle, Vector3.one));
        way.matProps = block;
        Graphics.RenderMesh(way, mesh, 0, place);
    }
}
