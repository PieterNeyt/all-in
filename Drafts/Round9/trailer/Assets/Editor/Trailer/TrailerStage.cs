using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;

// One shot of the trailer in Play Mode, built in the empty stage of TrailerSet and taken down again. Asked for its moments one after the other.
public class TrailerStage
{
    // Nobody begins to run in the first picture, and a chain has to hang first.
    public const float Before = 0.7f;
    static readonly MethodInfo Hang = typeof(Chain).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic) ?? throw new MissingMethodException("Chain has no LateUpdate any more.");

    readonly TrailerPlan plan;
    readonly TrailerPlan.Shot shot;
    readonly Room room;
    readonly Opening film;
    readonly List<TrailerActor> cast = new List<TrailerActor>();
    readonly List<(TrailerPlan.Leaf plan, Transform[] parts, Quaternion[] rest)> doors = new List<(TrailerPlan.Leaf, Transform[], Quaternion[])>();
    readonly List<(Transform room, Vector3 at, Quaternion turn)> moved = new List<(Transform, Vector3, Quaternion)>();
    readonly List<(Light light, float full)> lamps = new List<(Light, float)>();
    readonly List<(RoomLight light, float full)> bounced = new List<(RoomLight, float)>();
    readonly List<(TrailerPlan.Glow plan, Light light)> glows = new List<(TrailerPlan.Glow, Light)>();
    Chain chain;

    public Camera Eye { get; }

    public TrailerStage(TrailerPlan plan, TrailerPlan.Shot shot)
    {
        (this.plan, this.shot) = (plan, shot);
        if (shot.set == "Arrival")
        {
            film = Object.FindAnyObjectByType<Opening>();
            if (film == null) throw new InvalidOperationException("Arrival has no opening film.");
            film.enabled = false;
            film.World.Stop();
            film.Voices.Stop();
            Eye = film.Eye;
            Eye.enabled = false;
            return;
        }

        GameObject eye = GameObject.Find(TrailerSet.Eye);
        if (eye == null) throw new InvalidOperationException("This is not the empty stage: ask TrailerSet.Open first.");
        Eye = eye.GetComponent<Camera>();
        Eye.enabled = false;

        Room[] all = Object.FindObjectsByType<Room>(FindObjectsInactive.Include);
        Room Find(string name) => Array.Find(all, r => r.name == name) ?? throw new ArgumentException($"{shot.name}: {shot.set} has no room {name}.");
        room = Find(shot.room);
        var shown = new List<Room> { room };
        foreach (TrailerPlan.Join join in shot.joins)
        {
            Room next = Find(join.room);
            moved.Add((next.transform, next.transform.position, next.transform.rotation));
            Place(next, next.At(join.port), room.At(join.to));
            shown.Add(next);
        }
        foreach (Room one in all) one.Show(shown.Contains(one));
        foreach (Room one in shown)
        {
            foreach (Light lamp in one.Lamps) lamps.Add((lamp, lamp.intensity));
            foreach (RoomLight light in one.GetComponentsInChildren<RoomLight>()) bounced.Add((light, light.Power));
        }
        foreach (Air air in Object.FindObjectsByType<Air>(FindObjectsInactive.Exclude))
        {
            air.Floor = room.transform.position.y;
            air.Set();
        }
        // The mirror of the great hall is the only one, and it only fits there.
        foreach (ReflectionProbe mirror in Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Include)) mirror.enabled = room.name == "Hall";

        foreach (TrailerPlan.Leaf door in shot.doors)
        {
            Transform[] inside = Find(door.room).GetComponentsInChildren<Transform>(true);
            Transform frame = Array.Find(inside, t => t.name == "Door " + door.name) ?? Array.Find(inside, t => t.name == door.name) ?? throw new ArgumentException($"{shot.name}: {door.room} has no door {door.name}.");
            Transform[] parts = frame.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Leaf", StringComparison.Ordinal)).ToArray();
            if (parts.Length == 0) throw new ArgumentException($"{shot.name}: door {door.name} of {door.room} has no leaf.");
            doors.Add((door, parts, Array.ConvertAll(parts, p => p.localRotation)));
        }
        foreach (TrailerPlan.Role role in shot.cast) cast.Add(new TrailerActor(role, room.transform));
        if (shot.camera.eyes != "") Of(shot.camera.eyes).HideHead();
        foreach (TrailerPlan.Glow glow in shot.lights)
        {
            var light = new GameObject("Trailer light").AddComponent<Light>();
            (light.type, light.range, light.color, light.shadows) = (LightType.Point, glow.range, new Color(glow.color.x, glow.color.y, glow.color.z), LightShadows.Soft);
            glows.Add((glow, light));
        }
    }

    TrailerActor Of(string who) => cast.Find(a => a.Role.who == who) ?? throw new ArgumentException($"{shot.name}: {who} is not in it.");

    // Port against port, as Moving does.
    static void Place(Room next, Transform own, Transform to)
    {
        Quaternion turn = to.rotation * Quaternion.Euler(0f, 180f, 0f) * Quaternion.Inverse(Quaternion.Inverse(next.transform.rotation) * own.rotation);
        Vector3 inside = next.transform.InverseTransformPoint(own.position);
        next.transform.SetPositionAndRotation(to.position - turn * inside, turn);
    }

    // The chain of the game asks for two players. These two never wake up: they only say who they are.
    static Chain Tie(params TrailerActor[] two)
    {
        var holder = new GameObject("Trailer chain");
        holder.SetActive(false);
        var chain = holder.AddComponent<Chain>();
        chain.Bodies = Array.ConvertAll(two, actor =>
        {
            var asleep = new GameObject("Player");
            asleep.SetActive(false);
            asleep.transform.SetParent(actor.Root, false);
            var player = asleep.AddComponent<Player>();
            player.Who = actor.Who;
            var body = actor.Root.gameObject.AddComponent<OwnBody>();
            (body.enabled, body.Player, body.Gait) = (false, player, actor.Gait);
            return body;
        });
        (chain.Material, chain.Sound) = (Model.Clay(), holder.AddComponent<AudioSource>());
        holder.SetActive(true);
        chain.enabled = false;
        chain.Attach();
        return chain;
    }

    public void Remove()
    {
        if (film != null) return;
        if (chain != null) Object.Destroy(chain.gameObject);
        foreach (TrailerActor actor in cast) actor.Remove();
        foreach ((_, Light light) in glows) Object.Destroy(light.gameObject);
        foreach ((_, Transform[] parts, Quaternion[] rest) in doors) for (int i = 0; i < parts.Length; i++) parts[i].localRotation = rest[i];
        foreach ((Light light, float full) in lamps) light.intensity = full;
        foreach ((RoomLight light, float full) in bounced) light.Power = full;
        foreach ((Transform next, Vector3 at, Quaternion turn) in moved) next.SetPositionAndRotation(at, turn);
    }

    // T is from the start of the shot. The first call is at -Before.
    public void Show(float t, float delta)
    {
        if (film != null)
        {
            film.Show(shot.filmAt + Mathf.Max(0f, t));
            return;
        }
        float share = Mathf.Clamp01(t / (shot.end - shot.start)), level = Mathf.Lerp(shot.lamps, shot.lampsEnd, share);
        foreach ((Light light, float full) in lamps) light.intensity = full * level;
        foreach ((RoomLight light, float full) in bounced) light.Power = full * level;
        foreach ((TrailerPlan.Leaf door, Transform[] parts, Quaternion[] rest) in doors)
        {
            // Opens softly, falls shut.
            float shut = Mathf.Clamp01((t - door.shuts) / door.takes), open = Mathf.SmoothStep(0f, 1f, (t - door.opens) / door.takes) * (1f - shut * shut) * door.wide;
            for (int i = 0; i < parts.Length; i++) parts[i].localRotation = rest[i] * Quaternion.Euler(0f, -Mathf.Sign(parts[i].localPosition.x) * open, 0f);
        }

        foreach (TrailerActor actor in cast) actor.Move(t);
        Look(t, share);
        foreach (TrailerActor actor in cast) actor.Act(t, delta, LookOf(actor), Eye.transform, MouthOf(actor, shot.start + t));
        foreach ((TrailerPlan.Glow glow, Light light) in glows)
        {
            Transform from = glow.hangsOn == "" ? room.transform : Of(glow.hangsOn).Root;
            light.transform.position = from.TransformPoint(glow.at);
            light.intensity = t >= glow.on && t < glow.off ? glow.power * (0.9f + 0.2f * Mathf.PerlinNoise(Time.time * 7f, glow.range)) : 0f;
        }
        if (!shot.isTied) return;
        // Only when both have found their feet.
        chain ??= Tie(Of("Driver"), Of("Nerd"));
        Hang.Invoke(chain, null);
    }

    void Look(float t, float share)
    {
        TrailerPlan.View view = shot.camera;
        if (!view.isEven) share = Mathf.SmoothStep(0f, 1f, share);
        Vector3 from = room.transform.TransformPoint(Vector3.Lerp(view.from, view.fromEnd, share)), to = room.transform.TransformPoint(Vector3.Lerp(view.to, view.toEnd, share));
        if (view.eyes != "") from = Of(view.eyes).EyeNow() + Vector3.up * 0.022f * Mathf.Sin(t * 15f);
        float Drift(float seed) => view.shake * (Mathf.PerlinNoise(t * 2.1f + 7f, seed) - 0.5f + (Mathf.PerlinNoise(t * 9f + 3f, seed) - 0.5f) * 0.5f);
        Eye.transform.SetPositionAndRotation(from + new Vector3(Drift(1f), Drift(4f), Drift(8f)) * 0.12f, Quaternion.LookRotation(to - from) * Quaternion.Euler(Drift(2f) * 5f, Drift(5f) * 5f, view.roll + Drift(9f) * 4f));
        Eye.fieldOfView = Mathf.Lerp(view.fov, view.fovEnd, share);
    }

    Vector3? LookOf(TrailerActor actor)
    {
        Vector3 At(float right, float up, float ahead) => actor.Head + actor.Root.rotation * new Vector3(right, up, ahead);
        return actor.Role.look switch
        {
            "" or "ahead" => (Vector3?)null,
            "camera" => Eye.transform.position,
            "up" => At(0f, 2.6f, 4f),
            "left" => At(-2.6f, 0f, 3f),
            "wall" => At(-3f, 0.3f, 1.4f),
            string who => Of(who).Head,
        };
    }

    (float open, float round)? MouthOf(TrailerActor actor, float at)
    {
        foreach (TrailerPlan.Word word in plan.lines)
        {
            Line line = TrailerPlan.LineOf(word);
            bool isHere = word.start >= shot.start && word.start < shot.end;
            if (isHere && word.who == actor.Role.who && at >= word.start && at < word.start + line.Length + 0.2f) return Plan.MouthOf(Manner.Syllables(line), at - word.start);
        }
        return null;
    }
}
