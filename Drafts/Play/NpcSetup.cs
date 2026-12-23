using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

// Editor: makes a friend of the computer out of a model, and the cast that lets them think. Takes the place of FriendSetup.AddCompanion.
public static class NpcSetup
{
    const int IgnoreRaycast = 2;

    public static Npc Add(GameObject friend, Speaker who, int seed)
    {
        foreach (Collider old in friend.GetComponents<Collider>()) Object.DestroyImmediate(old);
        // Nobody's rays are meant for a friend.
        var root = new GameObject(friend.name) { layer = IgnoreRaycast };
        root.transform.SetParent(friend.transform.parent, false);
        root.transform.SetPositionAndRotation(friend.transform.position, friend.transform.rotation);
        Gait gait = FriendSetup.AddGait(root, friend, who, seed);
        gait.Face = friend.AddComponent<Face>();
        gait.Face.Find();

        var npc = root.AddComponent<Npc>();
        var view = root.AddComponent<NpcBody>();
        (npc.Person, npc.View, npc.Seed) = (who, view, seed);
        view.Gait = gait;
        float tall = gait.Walker.Head.position.y - root.transform.position.y + 0.3f;
        var body = root.GetComponent<CharacterController>();
        (body.radius, body.skinWidth, body.stepOffset, body.minMoveDistance) = (0.27f, 0.03f, 0.3f, 0f);
        (body.height, body.center) = (tall, Vector3.up * (tall / 2f + 0.03f));

        // The filter works on all sounds of its object, so the voice has one of its own.
        var mouth = new GameObject("Voice");
        mouth.transform.SetParent(gait.Walker.Head, false);
        var voice = mouth.AddComponent<Voice>();
        (voice.Who, voice.Face, voice.Source) = (who, gait.Face, Sound(mouth, 1.5f));
        voice.Door = mouth.AddComponent<AudioLowPassFilter>();
        (voice.Door.cutoffFrequency, voice.Door.enabled) = (700f, false);
        return npc;
    }

    // After PlaySetup.AddPartner. The friends in the order of their places in the story; host and clock can be empty.
    public static NpcCast AddCast(Npc[] friends, Partner partner, Transform host, Room[] rooms, Door[] doors, AudioSource clock, int seed)
    {
        var cast = new GameObject("Cast").AddComponent<NpcCast>();
        (cast.Friends, cast.Players, cast.Chain) = (friends, new List<Player>(partner.Bodies), partner.Chain);
        (cast.Host, cast.Rooms, cast.Doors, cast.Clock, cast.Seed) = (host, rooms, doors, clock, seed);
        return cast;
    }

    // The camera hangs on the chest of the tourist.
    public static void AddFlash(Npc tourist, AudioClip click)
    {
        var flash = new GameObject("Flash");
        flash.transform.SetParent(tourist.View.Gait.Walker.Body, false);
        flash.transform.localPosition = new Vector3(0f, 0.25f, 0.35f);
        var light = flash.AddComponent<Light>();
        (light.type, light.spotAngle, light.innerSpotAngle, light.range, light.color, light.shadows, light.enabled) = (LightType.Spot, 100f, 70f, 9f, new Color(0.86f, 0.93f, 1f), LightShadows.None, false);
        (tourist.View.Flash, tourist.View.Click) = (light, Sound(flash, 1f));
        tourist.View.Click.clip = click;
    }

    static AudioSource Sound(GameObject on, float near)
    {
        var source = on.AddComponent<AudioSource>();
        (source.playOnAwake, source.spatialBlend, source.dopplerLevel, source.minDistance, source.maxDistance) = (false, 1f, 0f, near, 25f);
        return source;
    }
}
