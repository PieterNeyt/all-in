using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// What the shroom gives: loot glows through the walls. One of them is not there, and gone when you come near. Draws with the glow of Focus.
[DefaultExecutionOrder(45)]
public class TripGlow : MonoBehaviour
{
    const float LookEvery = 1f, Far = 25f, Fades = 2f, Bright = 3f, GoneWithin = 1.8f, FalseFar = 5f;
    const int Most = 40, Queue = 3950;
    static readonly int Strength = Shader.PropertyToID("_FocusStrength");
    static readonly Good[] Tempting = { Good.GoldFrame, Good.EyeJar, Good.MusicBox, Good.Candlestick };

    public Tripping Trip;

    class Thing
    {
        public MeshFilter[] Parts;
        public Renderer[] Looks;
    }

    readonly Dictionary<int, Thing> known = new Dictionary<int, Thing>();
    readonly List<Thing> lit = new List<Thing>();
    Material glow;
    Thing lie;
    GameObject lying;
    float untilLook;
    bool isOn, hasLied;

    void Start() => glow = Focus.Glow(Resources.Load<Shader>("Focus/FocusGlow"), CompareFunction.Always, Bright, Queue);

    void OnDestroy()
    {
        Destroy(glow);
        End();
    }

    void LateUpdate()
    {
        float at = Trip.IsOn ? Trip.Seconds : -1f;
        bool isNow = at >= TripRules.Quiet && at < Trip.Ending;
        if (isNow != isOn)
        {
            isOn = isNow;
            if (!isNow) End();
        }
        if (!isNow) return;
        if ((untilLook -= Time.deltaTime) <= 0f)
        {
            untilLook = LookEvery;
            Look();
            if (!hasLied) Lie();
        }
        Shader.SetGlobalFloat(Strength, Mathf.Clamp01(Mathf.Min(at - TripRules.Quiet, Trip.Ending - at) / Fades));
        foreach (Thing thing in lit) Draw(thing);
        if (lie == null) return;
        if ((lying.transform.position - Trip.View.transform.position).sqrMagnitude > GoneWithin * GoneWithin)
        {
            Draw(lie);
            return;
        }
        Mixer.Here.Play("Far laugh", lying.transform.position, 0.4f);
        Forget();
    }

    void End()
    {
        Forget();
        known.Clear();
        lit.Clear();
        (untilLook, hasLied) = (0f, false);
    }

    void Forget()
    {
        if (lie != null) Destroy(lying);
        lie = null;
    }

    static Thing Of(GameObject model)
    {
        MeshFilter[] parts = model.GetComponentsInChildren<MeshFilter>();
        return new Thing { Parts = parts, Looks = System.Array.ConvertAll(parts, p => p.GetComponent<Renderer>()) };
    }

    // Only in rooms that stand somewhere on this computer: of the others nobody knows where they are.
    void Look()
    {
        lit.Clear();
        Vector3 eye = Trip.View.transform.position;
        foreach (BagThing now in Bags.Now.State.Things)
        {
            if (now.IsCarried || lit.Count == Most || !Goods.IsLoot(now.What) || !House.Now.IsPlaced(now.At.Room)) continue;
            LootThing thing = Bags.Now.ThingOf(now.Id);
            if (thing == null || (thing.transform.position - eye).sqrMagnitude > Far * Far) continue;
            if (!known.TryGetValue(now.Id, out Thing seen)) known.Add(now.Id, seen = Of(thing.gameObject));
            lit.Add(seen);
        }
    }

    // In a place where nothing lies tonight, in the room where he is now. The model is only there to be drawn from.
    void Lie()
    {
        Vector3 eye = Trip.View.transform.position;
        int here = House.Now.Here;
        Stash[] places = System.Array.FindAll(House.Now.Rooms[here].GetComponentsInChildren<Stash>(), s => s.Kind == StashKind.Open && (s.transform.position - eye).sqrMagnitude > FalseFar * FalseFar && !IsUsed(here, s));
        if (places.Length == 0) return;
        hasLied = true;
        Transform place = places[Trip.Seed % (uint)places.Length].transform;
        lying = Instantiate(Bags.Now.Models[(int)Tempting[Trip.Seed / 7 % (uint)Tempting.Length]], place.position, place.rotation, place);
        foreach (Collider solid in lying.GetComponentsInChildren<Collider>()) solid.enabled = false;
        lie = Of(lying);
        foreach (Renderer look in lie.Looks) look.enabled = false;
    }

    static bool IsUsed(int room, Stash place)
    {
        Vector3 at = House.Now.Rooms[room].transform.InverseTransformPoint(place.transform.position);
        foreach (BagThing thing in Bags.Now.State.Things) if (!thing.IsCarried && thing.At.Room == room && (thing.At.At - at).sqrMagnitude < 0.25f) return true;
        return false;
    }

    void Draw(Thing thing)
    {
        for (int i = 0; i < thing.Parts.Length; i++)
        {
            // Taken away since the last look.
            if (thing.Parts[i] == null) return;
            Mesh mesh = thing.Parts[i].sharedMesh;
            RenderParams way = Focus.Way(glow, Trip.View, thing.Looks[i].bounds);
            Matrix4x4 place = thing.Parts[i].transform.localToWorldMatrix;
            for (int k = 0; k < mesh.subMeshCount; k++) Graphics.RenderMesh(way, mesh, k, place);
        }
    }
}
