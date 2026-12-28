using UnityEngine;
using static RoomPuzzleSetup;

// Editor: the porter behind the reception desk of the great hall. Called by NightSetup after the basket of ChoresSetup.
public static class PorterSetup
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static void Add(House house)
    {
        Transform hall = house.Rooms[NightRing.Hall].transform, desk = Of(hall, "Reception desk");
        Transform own = Place(hall, "Night porter", hall.InverseTransformPoint(desk.position), Quaternion.Inverse(hall.rotation) * desk.rotation);
        var porter = own.gameObject.AddComponent<NightPorter>();
        porter.Desk = desk.GetComponentInChildren<Renderer>();
        porter.Figure = Put(PorterKeys.Name, own, V(0f, 0f, -0.85f), Quaternion.identity);
        porter.Portal = Put("Minion portal", own, V(0f, 0.03f, -0.85f), Quaternion.Euler(-90f, 0f, 0f));
        porter.Glow = Place(own, "Portal light", V(0f, 0.5f, -0.85f), Quaternion.identity).gameObject.AddComponent<Light>();
        (porter.Glow.type, porter.Glow.range, porter.Glow.color, porter.Glow.shadows) = (LightType.Point, 6f, new Color(1f, 0.22f, 0.08f), LightShadows.None);
        ChoresBSetup.Touch(own, "Touch the porter", V(0.05f, 1.45f, 0.1f), V(1.1f, 0.75f, 0.7f), porter, 0);
        porter.Touch = own.Find("Touch the porter").GetComponent<Collider>();
        AddPile(hall, own);
    }

    // His own trolley where the small one of the hall stands, right of his desk, and behind him room for what does not fit on it.
    static void AddPile(Transform hall, Transform desk)
    {
        Of(hall, "Luggage trolley").gameObject.SetActive(false);
        Transform own = Place(desk, "Luggage of the guests", Vector3.zero, Quaternion.identity), trolley = Put(LuggageModels.Trolley, own, V(2.75f, 0f, 0f), Quaternion.identity);
        var solid = trolley.gameObject.AddComponent<BoxCollider>();
        (solid.center, solid.size) = (V(0f, 1.05f, 0f), V(1.68f, 2.1f, 0.76f));
        var pile = own.gameObject.AddComponent<LuggagePile>();
        LuggageKind[] all = LuggageKinds.All;
        pile.Kinds = System.Array.ConvertAll(all, k => RoomProps.Load(k.Model));
        pile.Cases = new GameObject[LuggageKinds.Most];
        for (int i = 0; i < pile.Cases.Length; i++)
        {
            LuggageKind kind = all[i % all.Length];
            bool isFirst = i < all.Length;
            pile.Cases[i] = Put(kind.Model, own, isFirst ? trolley.localPosition + kind.Place : kind.Second, Quaternion.Euler(0f, isFirst ? kind.Turn : 0f, 0f)).gameObject;
            if (isFirst) continue;
            var box = pile.Cases[i].AddComponent<BoxCollider>();
            (box.center, box.size) = (V(0f, kind.Size.y / 2f, 0f), kind.Size);
        }
    }
}
