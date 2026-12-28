using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// What stands where in the hall, and what you bump into. Check/run.sh walks all ways past it, without the editor.
public static partial class HallScene
{
    const float Upstairs = 5.4f, TableTop = 0.662f;

    static readonly Color Candle = new Color(1f, 0.76f, 0.5f), Amber = new Color(1f, 0.66f, 0.34f), Moon = new Color(0.45f, 0.62f, 1f), Ember = new Color(1f, 0.5f, 0.2f);

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static Light Glow(string name, Transform parent, Vector3 place, float range, float intensity, Color color)
    {
        var light = new GameObject(name).AddComponent<Light>();
        light.transform.SetParent(parent, false);
        light.transform.localPosition = place;
        light.color = color;
        light.range = range;
        light.intensity = intensity;
        return light;
    }

    static Transform[] All(Component root, Func<string, bool> isWanted) => root.GetComponentsInChildren<Transform>().Where(t => isWanted(t.name)).ToArray();

    // Everything that stands and hangs in the hall, with its light. The film sees it through the front door; not fine is with the models of the game.
    public static Transform Furnish(Transform parent, bool isFilm, bool isFine = true)
    {
        Transform Put(string name, Vector3 place, float turn)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{name}{(isFilm && isFine ? " film" : "")}.prefab");
            Transform item = ((GameObject)PrefabUtility.InstantiatePrefab(prefab)).transform;
            item.SetParent(parent, false);
            item.localPosition = place;
            item.localRotation = Quaternion.Euler(0f, turn, 0f);
            return item;
        }
        Transform hall = Put("Hall", Vector3.zero, 0f);
        // In the film the doors of the castle itself hang there.
        if (isFilm) foreach (Transform door in All(hall, n => n.StartsWith("Door "))) door.gameObject.SetActive(false);

        var walls = new List<Collider>();
        foreach (string part in new[] { "Walls", "Room doors" })
        {
            Transform wall = All(hall, n => n == part)[0];
            var skin = wall.gameObject.AddComponent<MeshCollider>();
            skin.sharedMesh = wall.GetComponent<MeshFilter>().sharedMesh;
            walls.Add(skin);
        }
        Physics.SyncTransforms();
        // Against whatever sticks out furthest behind it, so that nothing hangs inside the wall.
        Transform Hang(string name, Vector3 place, float turn)
        {
            Transform item = Put(name, place, turn);
            Quaternion straight = item.rotation;
            item.rotation = Quaternion.identity;
            Bounds bounds = item.GetComponentsInChildren<Renderer>().Select(p => p.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
            Vector3 low = bounds.min - item.position, high = bounds.max - item.position;
            item.rotation = straight;
            float nearest = float.PositiveInfinity;
            for (int i = 0; i <= 12; i++)
                for (int k = 0; k <= 12; k++)
                {
                    var ray = new Ray(item.TransformPoint(Mathf.Lerp(low.x, high.x, i / 12f), Mathf.Lerp(low.y, high.y, k / 12f), 1.2f), -item.forward);
                    foreach (Collider wall in walls)
                        if (wall.Raycast(ray, out RaycastHit hit, 3f)) nearest = Mathf.Min(nearest, hit.distance);
                }
            if (float.IsInfinity(nearest)) throw new InvalidOperationException($"No wall behind {name} at {place}.");
            item.position += item.forward * (1.21f - nearest);
            return item;
        }

        // On the right as you come in, and it never moves: the dining hall.
        Put("Dining doors", V(13f, 0f, 8f), 90f).name = DiningDoors.Name;
        Glow("Dining light", parent, V(12f, 3.9f, 8f), 5f, 0.8f, Ember);
        Glow("Dining light", parent, V(12.3f, 0.25f, 8f), 5f, 0.6f, Ember);

        // Left of the door: the desk, with the keys behind it and the cases of the last guests beside it.
        Put("Reception desk", V(-8.4f, 0f, 5.4f), 90f);
        Put("Desk bell", V(-8.2f, 1.05f, 4.6f), 90f);
        Hang("Key board", V(-12.95f, 1.65f, 5.3f), 90f);
        Put("Luggage trolley", V(-8.4f, 0f, 2.7f), 97f);
        Put("Floor lamp", V(-9.6f, 0f, 2.1f), 60f);
        Glow("Lamp light", parent, V(-9.6f, 1.75f, 2.1f), 7.5f, 16f, Candle);
        Put("Cloak stand", V(4.5f, 0f, 0.75f), 0f);

        // Behind it the fire, with the good chairs.
        Hang("Fireplace", V(-12.95f, 0f, 15f), 90f);
        Glow("Fire light", parent, V(-11.7f, 0.9f, 15f), 8f, 22f, Ember);
        Put("Hall rug", V(-9.9f, 0f, 15f), 90f);
        Put("Low table", V(-10f, 0f, 15f), 20f);
        Put("Armchair", V(-9.4f, 0f, 13.4f), -33f);
        Put("Armchair", V(-9.4f, 0f, 16.6f), -147f);
        Put("Side table", V(-8.35f, 0f, 17.1f), 90f);

        // Right of the door: waiting for a room.
        Put("Hall rug", V(7.9f, 0f, 4.2f), 90f);
        Put("Sofa", V(9.3f, 0f, 5.6f), -90f);
        Put("Armchair", V(7.6f, 0f, 2.7f), -20f);
        Put("Side table", V(9.4f, 0f, 3.3f), -90f);
        Put("Floor lamp", V(9.8f, 0f, 2.3f), -60f);
        Glow("Lamp light", parent, V(9.8f, 1.75f, 2.3f), 7.5f, 16f, Candle);
        foreach (float side in new[] { -1f, 1f })
        {
            Put("Cabinet", V(side * 12.65f, 0f, 3.6f), side * -90f);
            // Next to the middle, so that the portrait above stays free.
            Put("Vase", V(side * 12.68f, 1.5f, 3.1f), 0f).name = "Vase on cabinet";
        }
        Put("Grandfather clock", V(12.7f, 0f, 14.6f), -90f);
        Glow("Clock light", parent, V(11.6f, 2.6f, 14.6f), 4f, 5f, Candle);

        Hang("Portrait 1", V(-5.6f, 2.3f, 0.05f), 0f);
        Hang("Portrait 2", V(-12.95f, 2.6f, 3.6f), 90f);
        Hang("Portrait 3", V(12.95f, 2.6f, 3.6f), -90f);
        Hang("Portrait 4", V(12.95f, 2.15f, 17f), -90f);
        foreach (float side in new[] { -1f, 1f })
        {
            foreach (float z in new[] { 6.2f, 9.8f, 12.8f })
            {
                // Beside the doors of the dining hall it stays dark: they have a light of their own.
                if (side > 0f && z < 12f) continue;
                Hang("Wall lamp", V(side * 12.95f, 2.1f, z), side * -90f);
                Glow("Wall light", parent, V(side * 12.4f, 2.2f, z), 5f, 5f, Candle);
            }
            Hang("Wall lamp", V(side * 4f, Upstairs + 2.1f, 26.95f), 180f);
            Glow("Wall light", parent, V(side * 4f, Upstairs + 2.2f, 26.3f), 5.5f, 6f, Candle);
            Glow("Window light", parent, V(side * 2.6f, 9.6f, 25.6f), 9f, 22f, Amber);
        }
        Put("Chandelier", V(0f, 14f, 9f), 0f);
        // Behind the stairs, below the landing: where dinner is at midnight.
        foreach ((string name, Vector3 place, float turn) in Cloakroom.Places) Put(name, place, turn);
        Glow("Cloak light", parent, V(0f, 2.75f, 24.6f), 8f, 24f, new Color(1f, 0.72f, 0.38f));
        Glow("Shelf light", parent, V(5.4f, 2.6f, 25.2f), 4f, 4f, Candle);

        Put("Great clock", V(0f, 9.4f, 27f), 180f);
        Glow("Great clock light", parent, V(0f, 7.2f, 23.6f), 7f, 12f, Candle);

        // The candles of outside come along inside.
        foreach (float side in new[] { -1f, 1f })
        {
            Put("Candle cluster", V(side * 2.9f, 0f, 1f), side * 40f);
            Glow("Candle light", parent, V(side * 2.9f, 0.8f, 1.2f), 4f, 2.4f, Candle);
            Put("Candle cluster", V(side * 5.9f, 0f, 12.3f), side * 100f);
            Glow("Candle light", parent, V(side * 5.9f, 0.8f, 12.3f), 4f, 4f, Candle);
            Glow("Lantern light", parent, Hall.FootPost(side) + V(-side * 0.35f, Hall.LanternHeight, -0.35f), 4f, 3f, Candle);
            Put("Torn banner", V(side * 9.95f, 10.6f, 7.8f), side * -90f);
            Put(isFilm ? "Torn banner" : "Half banner", V(side * 9.95f, 10.6f, 15f), side * -90f);
        }
        // Outside the railing, so that it falls on the steps and on the dark wall below them.
        if (!isFilm)
        {
            Put(StairCandles.Name, Vector3.zero, 0f);
            foreach (float side in new[] { -1f, 1f }) Glow("Stair light", parent, V(side * 3.75f, 3.1f, 16.6f), 6f, 6f, Candle);
        }
        Put("Dust sheet", V(9.4f, Upstairs, 21f), -140f);

        // Upstairs everything stands against the wall: along the railing people walk.
        Put("Side table", V(-2.75f, Upstairs, 26.5f), 180f).name = "Lamp table";
        Put("Table lamp", V(-2.75f, Upstairs + TableTop, 26.5f), 0f);
        Glow("Lamp light", parent, V(-2.75f, Upstairs + 1.15f, 26.2f), 5f, 6f, Candle);
        foreach (float side in new[] { -1f, 1f })
        {
            Put("Tired plant", V(side * 12.53f, Upstairs, side < 0f ? 10f : 12.8f), side * 50f);
            foreach (float z in new[] { 1.75f, 7.75f, 15f }) Glow("Moon window", parent, V(side * 12f, Upstairs + 2.2f, z), 4f, 5f, Moon);
        }
        // In the film nobody comes upstairs.
        if (!isFilm)
        {
            Put("Portrait gallery bench", V(2.95f, Upstairs, 26.62f), 180f);
            int guest = 0;
            foreach (float side in new[] { -1f, 1f })
            {
                Put("Portrait gallery bench", V(side * 12.65f, Upstairs, 7.75f), side * -90f);
                Put(side < 0f ? "Armour halberd" : "Armour axe", V(side * 12.5f, Upstairs, side < 0f ? 17.1f : 4.6f), side * -90f);
                foreach (float z in new[] { 3.4f, 5.8f, 10f, 12.8f }) Hang("Portrait gallery sitter " + (++guest), V(side * 12.95f, Upstairs + 2f, z), side * -90f);
            }
        }

        // Webs only where nobody cleans: high, and in corners.
        void Web(string name, Vector3 place, float turn, float size) => Put(name, place, turn).localScale = Vector3.one * size;
        foreach ((float high, float size) in new[] { (4.95f, 1.7f), (13.9f, 2.6f) })
        {
            Web("Cobweb corner", V(-12.95f, high, 0.05f), 0f, size);
            Web("Cobweb corner", V(12.95f, high, 0.05f), -90f, size);
            Web("Cobweb corner", V(-7.9f, high, 26.95f), 90f, size);
            Web("Cobweb corner", V(7.9f, high, 26.95f), 180f, size);
        }
        Web("Cobweb wide", V(-11.7f, 3.6f, 11.5f), 0f, 1.3f);
        Web("Cobweb wide", V(11.7f, 3.7f, 4f), 0f, 1.3f);
        Web("Cobweb wide", V(-11.7f, 3.7f, 18.5f), 0f, 1.3f);
        Web("Cobweb wide", V(5.6f, 3.7f, 22.1f), 0f, 1.2f);
        foreach (float side in new[] { -1f, 1f })
            for (int i = 0; i < 8; i++) Web("Cobweb strands", V(side * (10.6f + i * 7 % 5 * 0.35f), 4.95f, 1.6f + i * 2.2f), i * 67f, 1f + i % 3 * 0.35f);
        foreach (float x in new[] { -4.4f, 0.6f, 4.9f }) Web("Cobweb strands", V(x, 4.95f, 22.3f), x * 37f, 1.3f);
        Put("Spider", V(12.9f, 4.2f, 0.9f), 0f);

        // The moon stands low in front of the castle and comes in above the door.
        foreach (float side in new[] { -1f, 1f })
        {
            Light moon = Glow("Moon", parent, V(side * 7.7f, 10.2f, 0.7f), 30f, 190f, Moon);
            moon.type = LightType.Spot;
            (moon.spotAngle, moon.innerSpotAngle, moon.shadows) = (62f, 30f, LightShadows.Soft);
            moon.transform.localRotation = Quaternion.LookRotation(V(-side * 5.5f, -9f, 11f));
        }

        Light great = Glow("Chandelier light", parent, V(0f, 8.3f, 9f), 24f, 150f, Candle);
        // LampShadows lets one of these three throw its shadow at a time.
        foreach (Light light in parent.GetComponentsInChildren<Light>())
            if (light == great || light.name == "Great clock light" || light.name == "Cloak light") light.shadows = LightShadows.Soft;
        SizeShadows(parent);
        foreach (Collider wall in walls) Object.DestroyImmediate(wall);
        return hall;
    }

    // Two spots of 1024 and six sides of 512 fit in the atlas of 2048. More, and URP halves them all.
    public static string SizeShadows(Transform parent)
    {
        Light[] lights = parent.GetComponentsInChildren<Light>().Where(l => l.shadows != LightShadows.None).ToArray();
        foreach (Light light in lights)
        {
            var data = new SerializedObject(light.GetUniversalAdditionalLightData());
            data.FindProperty("m_AdditionalLightsShadowResolutionTier").intValue = light.type == LightType.Spot ? UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh : UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium;
            data.ApplyModifiedPropertiesWithoutUndo();
        }
        return string.Join(", ", lights.Select(l => $"{l.name} {l.GetUniversalAdditionalLightData().additionalLightsShadowResolutionTier}"));
    }

    // Only boxes: cheap, and nobody gets stuck on a carved leg.
    static void Collide(Transform root, Transform shell)
    {
        var solid = new GameObject("Blocks").transform;
        solid.SetParent(root, false);
        BoxCollider Block(string name, Vector3 center, Vector3 size, Quaternion? turn = null)
        {
            var box = new GameObject(name).AddComponent<BoxCollider>();
            box.transform.SetParent(solid, false);
            box.transform.SetLocalPositionAndRotation(center, turn ?? Quaternion.identity);
            box.size = size;
            return box;
        }
        // Stands on the line from a to b.
        BoxCollider Fence(string name, Vector3 a, Vector3 b, float high, float thick)
        {
            Vector3 flat = Vector3.ProjectOnPlane(b - a, Vector3.up);
            return Block(name, (a + b) / 2f + Vector3.up * high / 2f, V(thick, high, flat.magnitude + thick * 0.5f), Quaternion.LookRotation(flat));
        }
        // Open below the stairs, where the stair to the witch room goes down.
        const float wayFrom = 16.4f, wayTo = 21.5f, wayHalf = 1.6f;
        Block("Floor", V(0f, -0.25f, (wayFrom - 1f) / 2f), V(28f, 0.5f, wayFrom + 1f));
        Block("Floor", V(0f, -0.25f, (wayTo + 28f) / 2f), V(28f, 0.5f, 28f - wayTo));
        foreach (float side in new[] { -1f, 1f }) Block("Floor", V(side * (wayHalf + 14f) / 2f, -0.25f, (wayFrom + wayTo) / 2f), V(14f - wayHalf, 0.5f, wayTo - wayFrom));
        Vector3[] corners = { V(-13f, 0f, 0f), V(-13f, 0f, 19f), V(-8f, 0f, 27f), V(8f, 0f, 27f), V(13f, 0f, 19f), V(13f, 0f, 0f) };
        for (int i = 0; i < corners.Length; i++) if (i != 2) Fence("Wall", corners[i], corners[(i + 1) % corners.Length], 14f, 0.1f);
        // Behind the landing the way into the castle stays open.
        const float way = 5.5f, half = 0.95f, lintel = Upstairs + 2.9f;
        Fence("Wall", corners[2], V(way - half, 0f, 27f), 14f, 0.1f);
        Fence("Wall", V(way + half, 0f, 27f), corners[3], 14f, 0.1f);
        Block("Above the way", V(way, (lintel + 14f) / 2f, 27f), V(half * 2f, 14f - lintel, 0.1f));
        Block("Below the way", V(way, Upstairs / 2f, 27f), V(half * 2f, Upstairs, 0.1f));
        Block("Sill", V(way, Upstairs - 0.1f, 27.25f), V(half * 2f, 0.2f, 0.6f));
        foreach (float side in new[] { -1f, 1f }) Block("Jamb", V(way + side * (half + 0.05f), Upstairs + 1.9f, 27.25f), V(0.1f, 3.8f, 0.5f));

        // The stairs: a slope to walk on, and solid below it.
        const float foot = 12.5f, top = 22f;
        float length = Mathf.Sqrt((top - foot) * (top - foot) + Upstairs * Upstairs), angle = Mathf.Atan2(Upstairs, top - foot) * Mathf.Rad2Deg;
        Quaternion slope = Quaternion.Euler(-angle, 0f, 0f);
        Block("Slope", V(0f, Upstairs / 2f, (foot + top) / 2f) - slope * Vector3.up * 0.05f, V(8.4f, 0.1f, length), slope);
        for (int i = 1; i < 12; i++)
        {
            float z = Mathf.Lerp(foot, top, (i + 0.5f) / 12f), high = Upstairs * i / 12f - 0.1f;
            float reach = Hall.HalfWidth(z), deep = (top - foot) / 12f;
            if (z < wayFrom) Block("Below the stairs", V(0f, high / 2f, z), V(reach * 2f, high, deep));
            else foreach (float side in new[] { -1f, 1f }) Block("Below the stairs", V(side * (wayHalf + reach) / 2f, high / 2f, z), V(reach - wayHalf, high, deep));
        }
        foreach (float side in new[] { -1f, 1f })
        {
            for (int i = 0; i < 12; i++)
            {
                float z = Mathf.Lerp(foot, top, i / 12f), next = Mathf.Lerp(foot, top, (i + 1) / 12f);
                Fence("Stair railing", V(side * Hall.HalfWidth(z), Upstairs * i / 12f, z), V(side * Hall.HalfWidth(next), Upstairs * i / 12f, next), 1.4f, 0.16f);
            }
            Fence("Stair foot", V(side * Hall.HalfWidth(12.5f), 0f, 12.5f), V(side * 5.12f, 0f, 11.95f), 1.4f, 0.3f);
            Block("Gallery", V(side * 11.7f, Upstairs - 0.2f, 9.5f), V(2.6f, 0.4f, 19f));
            Vector3 a = V(side * 13f, 0f, 19f), b = V(side * 8f, 0f, 27f), inward = Vector3.Cross(b - a, Vector3.up).normalized * side;
            if (Vector3.Dot(inward, V(-side, 0f, 0f)) < 0f) inward = -inward;
            Vector3 along = (b - a).normalized;
            Block("Gallery corner", (a + b) / 2f + inward * 1.3f + Vector3.up * (Upstairs - 0.21f), V(2.6f, 0.4f, (b - a).magnitude + 1f), Quaternion.LookRotation(along));
            for (int i = 0; i < Hall.GalleryRail.Length - 1; i++) Fence("Gallery railing", V(side * Hall.GalleryRail[i].x, Upstairs, Hall.GalleryRail[i].z), V(side * Hall.GalleryRail[i + 1].x, Upstairs, Hall.GalleryRail[i + 1].z), 1.1f, 0.12f);
            foreach (float z in new[] { 4f, 11.5f, 18.5f }) Block("Column", V(side * 10.4f, 7f, z), V(0.7f, 14f, 0.7f));
        }
        // The low door in the back of them.
        foreach (float side in new[] { -1f, 1f }) Block("Low jamb", V(side * (Hall.LowHalf + wayHalf) / 2f, 2.4f, 21.75f), V(wayHalf - Hall.LowHalf, 4.8f, 0.5f));
        Block("Low lintel", V(0f, (Hall.LowHigh + 4.8f) / 2f, 21.75f), V(2f * Hall.LowHalf, 4.8f - Hall.LowHigh, 0.5f));
        Shut(Block(Hall.LowDoor, V(0f, Hall.LowHigh / 2f, 21.87f), V(2f * Hall.LowHalf, Hall.LowHigh, 0.12f)), "Locked from below.");
        foreach (Vector3 pillar in Hall.Pillars) Block("Pillar", pillar + Vector3.up * 2.5f, V(Hall.PillarHalf * 2f, 5f, Hall.PillarHalf * 2f));
        Block("Landing", V(0f, Upstairs - 0.2f, 24.5f), V(16f, 0.4f, 5f));

        foreach (Transform item in root)
            if (new[] { "Armchair", "Sofa", "Side table", "Floor lamp", "Cabinet", "Reception desk", "Grandfather clock", "Coat rack", "Luggage pile", "Umbrella stand", "Shoe row", "Cellar hatch", "Candle cluster", "Dust sheet", "Luggage trolley", "Cloak stand", "Fireplace", "Low table", "Lamp table", "Tired plant", "Portrait gallery bench", "Armour halberd", "Armour axe" }.Contains(item.name)) Solid(item, 0f);

        Shut(Block("Front door", V(0f, 2f, 0.05f), V(4.4f, 4f, 0.3f)), "It does not move.");
        foreach (float side in new[] { -1f, 1f })
        {
            if (side < 0f) Shut(Block("Side door", V(side * 12.95f, 1.45f, 8f), V(0.3f, 2.9f, 1.8f)), "Locked.");
            else Shut(Block("Side door", V(12.95f, DiningPortal.High / 2f, 8f), V(0.3f, DiningPortal.High, 2f * DiningPortal.Half)), "Dinner is at midnight. Not before.");
            Block("Pier", V(12.85f, 1.7f, 8f + side * 1.65f), V(0.5f, 3.4f, 0.6f));
            if (side < 0f) Shut(Block("Upper door", V(side * 5.5f, Upstairs + 1.45f, 26.95f), V(1.8f, 2.9f, 0.3f)), "Locked.");
        }
    }

    static void Solid(Transform item, float extra)
    {
        Quaternion turn = item.rotation;
        item.rotation = Quaternion.identity;
        Renderer[] parts = item.GetComponentsInChildren<Renderer>();
        Bounds bounds = parts[0].bounds;
        foreach (Renderer part in parts) bounds.Encapsulate(part.bounds);
        var box = item.gameObject.AddComponent<BoxCollider>();
        (box.center, box.size) = (bounds.center - item.position, bounds.size + Vector3.one * extra);
        item.rotation = turn;
    }
}
