using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// What the goggles show, only on this computer: the castle is cold and blue, and whoever is warm glows, also behind the nearest doors. Where the others walked stays warm for a while.
// After whatever moves the bodies.
[DefaultExecutionOrder(41)]
public class HeatSight : MonoBehaviour
{
    // Seconds that a footprint stays warm, metres between two, and how near the door somebody is seen through it.
    public const float Cools = 25f, BehindDoor = 4f;
    const float Stride = 0.7f, Jump = 2.5f, Aside = 0.1f, Lift = 0.02f, LookEvery = 1f;
    const int MostPrints = 300, Corners = 7, ColdQueue = 3950, Him = Crew.Most;
    static float Power = 0.35f;

    public Shader Cold, Warm;

    struct Print
    {
        public RoomSpot At;
        public float Time;
    }

    readonly List<Print> prints = new List<Print>();
    readonly RoomSpot[] last = new RoomSpot[Crew.Most + 1];
    readonly bool[] isRight = new bool[Crew.Most + 1];
    readonly MeshRenderer[][] parts = new MeshRenderer[Crew.Most + 1][];
    readonly List<Vector3> places = new List<Vector3>();
    readonly List<Color> heats = new List<Color>();
    readonly List<int> triangles = new List<int>();
    Material cold, seen, behind, floor;
    Mesh screen, feet;
    float untilLook;

    void Awake()
    {
        cold = new Material(Cold) { renderQueue = ColdQueue };
        (seen, behind, floor) = (Glow(CompareFunction.LessEqual, 1), Glow(CompareFunction.Always, 2), Glow(CompareFunction.LessEqual, 3));
        floor.SetFloat("_Print", 1f);
        screen = new Mesh { name = "Screen", vertices = new[] { new Vector3(-1f, -1f), new Vector3(-1f, 3f), new Vector3(3f, -1f) }, triangles = new[] { 0, 1, 2 } };
        feet = new Mesh { name = "Warm feet" };
        feet.MarkDynamic();
        Tune.Slider("Gerald/Goggles heat", () => Power, v => Power = v, 0f, 2f);
    }

    Material Glow(CompareFunction test, int after)
    {
        var material = new Material(Warm) { renderQueue = ColdQueue + after };
        material.SetFloat("_Test", (float)test);
        return material;
    }

    void OnDestroy()
    {
        foreach (Object made in new Object[] { cold, seen, behind, floor, screen, feet }) Destroy(made);
    }

    // The one place that says who is warm. Not the own body.
    static bool IsWarm(int who) => who == Him ? Hunter.Now.IsAbout : who != Crew.Now.Me && Crew.Now.IsPlaying(who) && !Night.Now.IsDead(who);
    static RoomSpot At(int who) => who == Him ? Hunter.Now.Where : Crew.Now.At(who);
    static Transform LookOf(int who) => who != Him ? Bags.Now.WalkerOf(who).transform : LordHunt.IsOn ? Lord.Now.transform : Hunter.Now.Look.transform;

    void LateUpdate()
    {
        for (int who = 0; who <= Him; who++) if (IsWarm(who)) Step(who);
        prints.RemoveAll(p => Time.time - p.Time > Cools);
        if (!Tools.Now.IsWearing(Crew.Now.Me)) return;
        Camera view = Crew.Now.View;
        Vector3 eye = view.transform.position;
        foreach (Material warm in new[] { seen, behind, floor }) warm.SetFloat("_Power", Power);
        Graphics.RenderMesh(Focus.Way(cold, view, new Bounds(eye, Vector3.one)), screen, 0, Matrix4x4.Translate(eye));
        if ((untilLook -= Time.deltaTime) <= 0f)
        {
            untilLook = LookEvery;
            for (int who = 0; who <= Him; who++) parts[who] = IsWarm(who) ? LookOf(who).GetComponentsInChildren<MeshRenderer>() : null;
        }
        for (int who = 0; who <= Him; who++) if (parts[who] != null && IsWarm(who)) Draw(who, view);
        DrawPrints(view);
    }

    void Step(int who)
    {
        RoomSpot at = At(who);
        float far = at.Room == last[who].Room ? (at.At - last[who].At).magnitude : float.PositiveInfinity;
        if (far < Stride) return;
        Vector3 way = at.At - last[who].At;
        last[who] = at;
        if (far > Jump) return;
        isRight[who] = !isRight[who];
        Quaternion turn = Quaternion.LookRotation(new Vector3(way.x, 0f, way.z));
        if (prints.Count == MostPrints) prints.RemoveAt(0);
        prints.Add(new Print { At = new RoomSpot(at.Room, at.At + turn * new Vector3(isRight[who] ? Aside : -Aside, Lift, 0f), turn.eulerAngles.y), Time = Time.time });
    }

    static bool IsBehindDoor(RoomSpot who)
    {
        int here = House.Now.Here;
        for (int port = 0; port < House.Ports(here); port++)
            if (House.Now.Behind(here, port, out int own) == who.Room && (House.Now.PortOf(who.Room, own).At - who.At).magnitude < BehindDoor) return true;
        return false;
    }

    void Draw(int who, Camera view)
    {
        RoomSpot at = At(who);
        bool isBehind = at.Room != House.Now.Here && House.Now.IsPlaced(at.Room) && IsBehindDoor(at);
        foreach (MeshRenderer part in parts[who])
        {
            if (part == null || !part.enabled || !part.gameObject.activeInHierarchy || !isBehind && part.forceRenderingOff || part.shadowCastingMode == ShadowCastingMode.ShadowsOnly) continue;
            Mesh mesh = part.GetComponent<MeshFilter>().sharedMesh;
            if (mesh == null || part.sharedMaterial == null || part.sharedMaterial.renderQueue > (int)RenderQueue.GeometryLast) continue;
            RenderParams way = Focus.Way(isBehind ? behind : seen, view, part.bounds);
            for (int i = 0; i < mesh.subMeshCount; i++) Graphics.RenderMesh(way, mesh, i, part.localToWorldMatrix);
        }
    }

    // A sole and a heel, all in one mesh.
    void DrawPrints(Camera view)
    {
        places.Clear();
        heats.Clear();
        triangles.Clear();
        foreach (Print print in prints)
        {
            if (!House.Now.IsPlaced(print.At.Room) || !House.Now.Rooms[print.At.Room].IsShown) continue;
            float heat = 0.95f * (1f - (Time.time - print.Time) / Cools);
            Vector3 at = House.Now.World(print.At);
            Quaternion turn = House.Now.Rooms[print.At.Room].transform.rotation * Quaternion.Euler(0f, print.At.Turn, 0f);
            Oval(at + turn * new Vector3(0f, 0f, 0.06f), turn, 0.05f, 0.09f, heat);
            Oval(at + turn * new Vector3(0f, 0f, -0.09f), turn, 0.036f, 0.045f, heat);
        }
        if (places.Count == 0) return;
        feet.Clear();
        feet.SetVertices(places);
        feet.SetColors(heats);
        feet.SetTriangles(triangles, 0);
        Graphics.RenderMesh(Focus.Way(floor, view, feet.bounds), feet, 0, Matrix4x4.identity);
    }

    void Oval(Vector3 middle, Quaternion turn, float wide, float far, float heat)
    {
        int first = places.Count;
        places.Add(middle);
        heats.Add(new Color(heat, 0f, 0f));
        for (int i = 0; i < Corners; i++)
        {
            float a = i * 2f * Mathf.PI / Corners;
            places.Add(middle + turn * new Vector3(Mathf.Sin(a) * wide, 0f, Mathf.Cos(a) * far));
            heats.Add(new Color(heat * 0.45f, 0f, 0f));
            triangles.AddRange(new[] { first, first + 1 + i, first + 1 + (i + 1) % Corners });
        }
    }
}
