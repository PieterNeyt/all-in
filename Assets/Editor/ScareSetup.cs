using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// Editor: lays out in the hall scene what the scares need. After StorySetup.AddStory, NetSetup.AddStage and MixerSetup.Add.
// Every place is tried out here, because later nobody sees that a scare never comes.
public static class ScareSetup
{
    const int IgnoreRaycast = 2;
    const float Upstairs = 5.4f, Eye = 1.65f;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static Scares Add(StorySetup.Way way, NetStage net, Npc[] friends, Unease unease)
    {
        Transform root = new GameObject("Scares").transform;
        Transform At(string name, Transform parent, Vector3 place, float turn = 0f)
        {
            Transform point = new GameObject(name).transform;
            point.SetParent(parent, false);
            point.SetLocalPositionAndRotation(place, Quaternion.Euler(0f, turn, 0f));
            return point;
        }

        var scares = root.gameObject.AddComponent<Scares>();
        var show = root.gameObject.AddComponent<ScareShow>();
        (scares.Net, scares.Story, scares.Show, scares.Figure, scares.Hall, scares.Arched) = (net, net.Story, show, unease.Figure, way.Hall, way.Arched);
        (show.Net, show.Stage, show.Host, show.Hall) = (net, Object.FindAnyObjectByType<Stage>(), Object.FindAnyObjectByType<HostActor>(), way.Hall.transform);

        // Both ends of a long view, so that each can be seen from the other.
        (Transform, Transform)[] views =
        {
            (At("Front door", root, V(0f, 0f, 1.4f)), At("Foot of the stairs", root, V(0f, 0f, 11.4f))),
            (At("Near end", way.Entrance.transform, V(0f, 0f, -4.4f)), At("Far end", way.Entrance.transform, V(0f, 0f, 4.4f))),
            (At("Near end", way.Arched.transform, V(0f, 0f, -8.4f)), At("Far end", way.Arched.transform, V(0f, 0f, 8.4f))),
        };
        Physics.SyncTransforms();
        foreach ((Transform a, Transform b) in views)
        {
            StorySetup.Check(a);
            StorySetup.Check(b);
            See(a.position + Vector3.up * Eye, b.position + Vector3.up * Eye, $"{a.name} and {b.name}");
        }
        scares.HostSpots = views.SelectMany(v => new[] { v.Item1, v.Item2 }).ToArray();

        show.Towels = Put("BathHouse towels", show.Host.Gait.Walker.Body, V(0f, 0.27f, 0.33f)).gameObject;
        show.Somebody = Somebody(root);

        show.Chandelier = Named(way.Hall, "Chandelier");
        Put("Scare mount", show.Chandelier, Vector3.zero);
        show.Bell = Named(way.Hall, "Desk bell");
        foreach (float side in new[] { -1f, 1f })
            for (float z = 1.6f; z < 18.5f; z += 2.4f) Floor(V(side * 11.7f, Upstairs, z), "the run on the gallery");

        show.Portraits = Enumerable.Range(1, 4).Select(i => Portrait(way.Hall, i)).ToArray();

        Transform crack = Named(way.Arched, "Corridor crack door");
        show.CrackHinge = Named(crack, "Hinge");
        show.CrackChain = Named(crack, "Chain").gameObject;
        show.CrackFace = Put("Scare face", crack, V(0.27f, 1.52f, -0.17f));
        Vector3 before = show.CrackFace.position + show.CrackFace.forward * ScareShow.BeforeFace;
        foreach (float z in new[] { 0.5f, 2.6f, 4.7f }) See(way.Arched.transform.TransformPoint(V(-0.6f, Eye, z)), before, "the corridor and the crack door");

        show.BedEdge = At("Edge of the bed", way.Bedroom.transform, V(0f, 0f, 1.45f), 180f);
        show.Hand = Put("Scare hand", show.BedEdge, Vector3.zero);
        Physics.SyncTransforms();
        foreach (float x in new[] { -1f, 0f, 1f }) Free(show.BedEdge.TransformPoint(x, 0.14f, 0.35f), V(0.06f, 0.08f, 0.33f), show.BedEdge.rotation, "the hand under the bed");

        show.Wardrobe = At("Inside the wardrobe", way.Bedroom.transform, V(4.15f, 1.4f, -4.3f));
        See(way.Bedroom.transform.TransformPoint(V(3.2f, Eye, -1.4f)), show.Wardrobe.position + show.Wardrobe.forward * 0.8f, "the room and the wardrobe");
        Collider[] doors = way.Bedroom.GetComponentsInChildren<Collider>().Where(c => c.name == "Wardrobe" || c.name == "Wardrobe door").ToArray();
        if (doors.Length != 2) throw new InvalidOperationException($"The wardrobe has {doors.Length} colliders instead of 2.");
        foreach (Collider door in doors) door.gameObject.AddComponent<KnockDoor>().Scares = scares;

        show.Tags = new[] { Named(way.Entrance, "Tag 1"), Named(way.Entrance, "Tag 2") };
        foreach (Transform tag in show.Tags) See(tag.position + tag.forward * 1.5f, tag.position + tag.forward * 0.3f, "the coat hooks");

        Npc tourist = friends.First(f => f.Person == Speaker.Tourist);
        if (tourist.View.Flash == null) NpcSetup.AddFlash(tourist, AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Sounds/Camera flash.wav"));
        show.Tourist = tourist.View;

        foreach (GameObject hidden in new[] { show.Towels, show.Somebody.gameObject, show.CrackFace.gameObject, show.Hand.gameObject }) hidden.SetActive(false);
        return scares;
    }

    // Tall, thin, and nobody you know. Without a collider, as the host.
    static Gait Somebody(Transform parent)
    {
        var root = new GameObject("Somebody") { layer = IgnoreRaycast };
        root.transform.SetParent(parent, false);
        return FriendSetup.AddGait(root, Load("The Visitor"), Speaker.Host, 9);
    }

    static ScareShow.Portrait Portrait(Room hall, int number)
    {
        Transform hangs = Named(hall, $"Portrait {number}"), turned = Put($"Portrait {number} turned", hangs.parent, Vector3.zero);
        turned.SetPositionAndRotation(hangs.position, hangs.rotation);
        Vector3 place = hangs.position + hangs.forward * 0.9f;
        Transform foot = new GameObject("In front").transform;
        foot.SetParent(turned, false);
        foot.position = Floor(V(place.x, 0f, place.z), $"portrait {number}");
        var portrait = new ScareShow.Portrait { Straight = hangs.GetComponentsInChildren<Renderer>(), Turned = turned.GetComponentsInChildren<Renderer>(), Foot = foot };
        foreach (Renderer part in portrait.Turned) part.enabled = false;
        return portrait;
    }

    static GameObject Load(string model)
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{Model.Folder}/{model}.prefab");
        if (prefab == null) throw new FileNotFoundException($"There is no model {model}. The ones of the scares come from ScareModels.Make.");
        var made = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        foreach (Collider old in made.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(old);
        return made;
    }

    static Transform Put(string model, Transform parent, Vector3 place)
    {
        Transform made = Load(model).transform;
        made.SetParent(parent, false);
        made.SetLocalPositionAndRotation(place, Quaternion.identity);
        return made;
    }

    static Transform Named(Component inside, string name) => inside.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name && t.GetComponentInChildren<Renderer>(true) != null)
        ?? throw new InvalidOperationException($"There is no {name} in {inside.name}.");

    static void See(Vector3 from, Vector3 to, string what)
    {
        if (Physics.Linecast(from, to, out RaycastHit hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && !(hit.collider is CharacterController)) throw new InvalidOperationException($"{hit.collider.name} stands between {what}, at {hit.point}.");
    }

    static void Free(Vector3 middle, Vector3 half, Quaternion turn, string what)
    {
        Collider found = Physics.OverlapBox(middle, half, turn, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore).FirstOrDefault(c => !(c is CharacterController));
        if (found != null) throw new InvalidOperationException($"{found.name} is in the way of {what}, at {middle}.");
    }

    static Vector3 Floor(Vector3 place, string what) => Sight.Floor(place) ?? throw new InvalidOperationException($"There is no floor for {what} at {place}.");
}
