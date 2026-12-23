using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Object = UnityEngine.Object;

// Fills the guest book from what the two really do and see. Only on the computer that decides; it knows both pairs of eyes.
public class BookWatch
{
    const float Often = 0.2f, LongEnough = 1.4f, Close = 3.6f;

    class Thing
    {
        public int Which;
        public Transform At;
        public Vector3 Middle; // seen from itself
        public float Big;
        public readonly float[] Looked = new float[2];
    }

    readonly BookRules rules;
    readonly Room[] rooms;
    readonly List<Thing> things = new List<Thing>();
    readonly bool[,] saw = new bool[2, Enum.GetValues(typeof(BookSeen)).Length];
    readonly Vector3?[] hostWas = new Vector3?[2];
    readonly Unease unease;
    readonly Quaternion[] chairs;
    readonly Story story;
    float wait;

    // Since the last look the plan has changed.
    public bool HasDrawn { get; private set; }

    public BookWatch(BookRules rules, Room[] rooms)
    {
        (this.rules, this.rooms) = (rules, rooms);
        (unease, story) = (Object.FindAnyObjectByType<Unease>(), Object.FindAnyObjectByType<Story>());
        chairs = unease == null ? new Quaternion[0] : Array.ConvertAll(unease.Turners, t => t.rotation);
        foreach (Transform item in rooms.SelectMany(r => r.GetComponentsInChildren<Transform>(true)))
        {
            int which = Array.FindIndex(BookThings.All, t => t.model == item.name);
            Renderer[] parts = which < 0 ? null : item.GetComponentsInChildren<Renderer>(true);
            if (parts == null || parts.Length == 0) continue;
            Bounds all = parts[0].bounds;
            foreach (Renderer part in parts) all.Encapsulate(part.bounds);
            things.Add(new Thing { Which = which, At = item, Middle = item.InverseTransformPoint(all.center), Big = all.extents.magnitude });
        }
    }

    // Gives whether there is something new in the book.
    public bool Look(float delta)
    {
        HasDrawn = false;
        wait -= delta;
        if (wait > 0f) return false;
        wait = Often;
        bool isNew = false;
        for (int i = 0; i < rooms.Length; i++) HasDrawn |= rules.Check(i, rooms[i].transform.position, rooms[i].transform.eulerAngles.y);
        Player[] players = NetStage.Now.Bodies;
        for (int p = 0; p < 2; p++)
        {
            int room = Rooms.At(rooms, players[p].transform.position);
            if (room >= 0)
            {
                HasDrawn |= rules.Visit(room, rooms[room].transform.position, rooms[room].transform.eulerAngles.y);
                saw[p, (int)BookSeen.Moved] |= rules.Now.Rooms.Exists(r => r.Room == room && r.IsOld);
            }
            isNew |= Find(players[p], p);
            Wonder(players[p].Eye, p);
        }
        for (int i = 0; i < BookThings.Seen.Length; i++)
            if (saw[0, i] && saw[1, i]) isNew |= rules.Write(BookPage.Strange, i % 2 == 0 ? BookPen.Nerd : BookPen.Driver, BookThings.Seen[i]);
        return isNew || HasDrawn;
    }

    bool Find(Player player, int p)
    {
        Transform eye = player.Eye;
        foreach (Thing thing in things)
        {
            Vector3 way = thing.At.TransformPoint(thing.Middle) - eye.position;
            float far = way.magnitude;
            bool isSeen = far < Close + thing.Big && Vector3.Angle(eye.forward, way) < Mathf.Max(8f, Mathf.Atan2(thing.Big * 0.4f, far) * Mathf.Rad2Deg)
                && (!Physics.Raycast(eye.position, way, out RaycastHit hit, far, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || hit.distance > far - thing.Big - 0.3f);
            thing.Looked[p] = isSeen ? thing.Looked[p] + Often : 0f;
            if (thing.Looked[p] < LongEnough) continue;
            // One of a kind is enough.
            int which = thing.Which;
            things.RemoveAll(t => t.Which == which);
            bool isNerd = player.Who == Speaker.Nerd;
            return rules.Write(BookPage.Found, isNerd ? BookPen.Nerd : BookPen.Driver, isNerd ? BookThings.All[which].nerd : BookThings.All[which].driver);
        }
        return false;
    }

    void Wonder(Transform eye, int p)
    {
        void See(BookSeen what) => saw[p, (int)what] = true;
        bool IsLooked(Vector3 place, float most, float within) => (place - eye.position).magnitude < most && Vector3.Angle(eye.forward, place + Vector3.up - eye.position) < within && Sight.Sees(eye, place);
        if (unease != null)
        {
            if (unease.Figure.activeSelf && IsLooked(unease.Figure.transform.position, 30f, 25f)) See(BookSeen.Figure);
            for (int i = 0; i < chairs.Length; i++)
                if (Quaternion.Angle(chairs[i], unease.Turners[i].rotation) > 20f && IsLooked(unease.Turners[i].position, 9f, 25f)) See(BookSeen.Chair);
        }
        if (story == null || !story.State.IsHostHere || story.State.IsHostWalking)
        {
            hostWas[p] = null;
            return;
        }
        Vector3 host = story.State.HostAt;
        if (!IsLooked(host, 14f, 30f)) return;
        if ((host - eye.position).magnitude < 5f) See(BookSeen.Host);
        if (hostWas[p] is Vector3 was && (was - host).magnitude > 1f) See(BookSeen.Closer);
        hostWas[p] = host;
    }
}
