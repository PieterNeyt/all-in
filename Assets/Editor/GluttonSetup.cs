using UnityEngine;

// Editor: whoever is in the room of the Glutton can feed him. Called by NightSetup.
public static class GluttonSetup
{
    public static void Add(Room room)
    {
        var mouth = room.GetComponentInChildren<GluttonMouth>(true);
        var feed = mouth.gameObject.AddComponent<GluttonFeed>();
        (feed.Mouth, feed.Room, feed.Floor) = (mouth, room, new Vector3(0f, -GluttonRoom.Deep, GluttonRoom.Half - 2.05f));
        // All of his face, from the chin up; in his own measure.
        var solid = mouth.gameObject.AddComponent<BoxCollider>();
        (solid.center, solid.size) = (new Vector3(0f, 1.35f, 0.4f), new Vector3(1.4f, 1.9f, 1f));
        feed.Solids = new Collider[] { solid, CastleSetup.Named(room.transform.Find("Solid"), "Face").GetComponent<BoxCollider>() };
        // His cheeks stay where they are when he opens.
        foreach (float side in new[] { -1f, 1f })
        {
            var cheek = new GameObject("Cheek").AddComponent<BoxCollider>();
            cheek.transform.SetParent(room.transform, false);
            (cheek.center, cheek.size) = (new Vector3(side * 1.1f, 1f, GluttonRoom.Half - 0.65f), new Vector3(0.1f, 4.4f, 1.3f));
        }
    }
}
