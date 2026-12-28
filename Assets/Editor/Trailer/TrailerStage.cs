using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

// One shot of the trailer in Play Mode, built in the empty stage of TrailerSet and taken down again. Asked for its moments one after the other.
public class TrailerStage
{
    // Nobody begins to walk in the first picture.
    public const float Before = 0.7f;
    const float RainFalls = 5.5f;

    readonly TrailerPlan plan;
    readonly TrailerPlan.Shot shot;
    readonly Room room;
    readonly List<TrailerBody> cast = new List<TrailerBody>();
    readonly List<(TrailerPlan.Leaf plan, Transform[] parts, Quaternion[] rest)> doors = new List<(TrailerPlan.Leaf, Transform[], Quaternion[])>();
    readonly List<(TrailerPlan.Slide plan, Transform part, Vector3 at, Quaternion turn)> slides = new List<(TrailerPlan.Slide, Transform, Vector3, Quaternion)>();
    readonly List<(TrailerPlan.Prop plan, GameObject thing)> props = new List<(TrailerPlan.Prop, GameObject)>();
    readonly List<(GameObject thing, bool wasOn)> switched = new List<(GameObject, bool)>();
    readonly List<(Transform room, Vector3 at, Quaternion turn)> moved = new List<(Transform, Vector3, Quaternion)>();
    readonly List<(Light light, float full)> lamps = new List<(Light, float)>();
    readonly List<(RoomLight light, float full)> bounced = new List<(RoomLight, float)>();
    readonly List<(TrailerPlan.Glow plan, Light light)> glows = new List<(TrailerPlan.Glow, Light)>();
    // Only for this shot.
    readonly List<GameObject> extras = new List<GameObject>();
    readonly List<TrailerSparks> sparks = new List<TrailerSparks>();
    readonly List<TrailerRat> rats = new List<TrailerRat>();
    readonly GeraldMoves gerald;
    bool isSold, isMiming;
    readonly TrailerTied tied;
    // What camera and lights are placed in: the room, or with somebody on a hook that hook.
    readonly Transform frame;
    readonly TrailerRoof roof;
    readonly TrailerDream dream;
    readonly Transform rain;
    readonly Vector3 rainRest;

    public Camera Eye { get; }

    // Who breaks into the demon, by TrailerTurn: that file can be left out as long as DemonTurn is not there.
    public static Func<TrailerPlan.Role, Transform, TrailerBody> Turns;

    public TrailerStage(TrailerPlan plan, TrailerPlan.Shot shot)
    {
        (this.plan, this.shot) = (plan, shot);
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
            foreach (Transform part in one.GetComponentsInChildren<Transform>(true))
                if (part.name == "Room lock" || part.name == "Lock spark" || shot.hides.Contains(part.name)) Switch(part.gameObject, false);
                else if (shot.shows.Contains(part.name)) Switch(part.gameObject, true);
        }
        foreach (Air air in Object.FindObjectsByType<Air>(FindObjectsInactive.Exclude))
        {
            air.Floor = room.transform.position.y;
            air.Set();
        }
        // The mirror of the great hall is the only one, and it only fits there.
        foreach (ReflectionProbe mirror in Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Include)) mirror.enabled = room.name == "Hall";

        foreach (string door in shot.welds)
        {
            Transform hung = Named(Named(room.transform, "Door " + door), "Room lock");
            Switch(hung.gameObject, true);
            Switch(Named(hung, "Lock seal").gameObject, false);
            Switch(Named(hung, "Lock weld").gameObject, true);
        }
        foreach (TrailerPlan.Spray spray in shot.sparks) sparks.Add(new TrailerSparks(spray, room.transform));

        foreach (TrailerPlan.Leaf door in shot.doors)
        {
            Transform frame = Named(Find(door.room).transform, "Door " + door.name);
            Transform[] parts = frame.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Leaf", StringComparison.Ordinal)).ToArray();
            if (parts.Length == 0) throw new ArgumentException($"{shot.name}: door {door.name} of {door.room} has no leaf.");
            doors.Add((door, parts, Array.ConvertAll(parts, p => p.localRotation)));
        }
        foreach (TrailerPlan.Prop prop in shot.props)
        {
            GameObject thing = TrailerBody.Copy(prop.model);
            thing.name = prop.model;
            Transform on = prop.hangsOn == "" ? room.transform : Named(room.transform, prop.hangsOn);
            thing.transform.SetParent(on, false);
            thing.transform.SetLocalPositionAndRotation(prop.at, Quaternion.Euler(prop.turn));
            thing.transform.localScale = Vector3.one * prop.big;
            props.Add((prop, thing));
        }
        foreach (TrailerPlan.Rats some in shot.rats) for (int i = 0; i < some.count; i++) rats.Add(new TrailerRat(some, i, room.transform));
        foreach (TrailerPlan.Slide slide in shot.moves)
        {
            Transform part = room.GetComponentsInChildren<Transform>(true).Where(t => t.name == slide.name).OrderBy(t => (room.transform.InverseTransformPoint(t.position) - slide.near).sqrMagnitude).FirstOrDefault() ?? throw new ArgumentException($"{shot.name}: {room.name} has no {slide.name}.");
            slides.Add((slide, part, part.localPosition, part.localRotation));
        }
        if (room.name == "Bedroom")
        {
            gerald = room.GetComponentInChildren<GeraldMoves>(true);
            gerald.IsNear = gerald.IsAttending = true;
            // His brows ask his voice, and TrailerSet takes that away.
            var speaks = new GameObject("Trailer voice", typeof(AudioSource));
            speaks.SetActive(false);
            Voice voice = speaks.AddComponent<Voice>();
            (voice.Who, voice.Source, voice.Face) = (Speaker.Gerald, speaks.GetComponent<AudioSource>(), gerald.Face);
            speaks.SetActive(true);
            extras.Add(speaks);

            rain = Named(gerald.transform.parent, "Rain");
            rainRest = rain.localPosition;
        }
        foreach (TrailerPlan.Ground flat in shot.grounds)
        {
            var ground = new GameObject("Trailer ground");
            ground.transform.SetPositionAndRotation(room.transform.TransformPoint((flat.low + flat.high) / 2f), room.transform.rotation);
            ground.AddComponent<BoxCollider>().size = flat.high - flat.low;
            extras.Add(ground);
        }
        Physics.SyncTransforms();
        foreach (TrailerPlan.Role role in shot.cast)
            cast.Add(role.reel.speed > 0f ? Turns(role, room.transform) : role.who == "Demon" ? new TrailerDemon(role, room.transform) : (TrailerBody)new TrailerActor(role, room.transform, role.reaches == "" ? null : Named(room.transform, role.reaches), shot.faces));
        foreach (TrailerBody one in cast) if (one.Role.isHeadless) ((TrailerActor)one).HideHead();
        if (shot.camera.eyes != "") ((TrailerActor)Of(shot.camera.eyes)).HideHead();
        TrailerPlan.Role helps = shot.cast.Find(r => r.frees != "");
        if (helps != null) tied = new TrailerTied(room.transform, (TrailerActor)Of(helps.frees), (TrailerActor)Of(helps.who));
        frame = tied == null ? room.transform : tied.Below;
        if (shot.roof.Count > 0) roof = new TrailerRoof(room, Eye, shot.camera.from, shot.feels, shot.grabs, TrailerPlan.LevelAt(shot.roof, shot.grabs, m => m.level));
        if (shot.dream.isOn) dream = new TrailerDream(Eye);
        foreach (TrailerPlan.Glow glow in shot.lights)
        {
            var light = new GameObject("Trailer light").AddComponent<Light>();
            (light.type, light.range, light.color, light.shadows) = (LightType.Point, glow.range, new Color(glow.color.x, glow.color.y, glow.color.z), LightShadows.Soft);
            glows.Add((glow, light));
        }
    }

    Transform Named(Transform inside, string name) => inside.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name) ?? throw new ArgumentException($"{shot.name}: {inside.name} has no {name}.");

    TrailerBody Of(string who) => cast.Find(a => a.Role.who == who) ?? throw new ArgumentException($"{shot.name}: {who} is not in it.");

    void Switch(GameObject thing, bool isOn)
    {
        switched.Add((thing, thing.activeSelf));
        thing.SetActive(isOn);
    }

    // Port against port, as Moving does.
    static void Place(Room next, Transform own, Transform to)
    {
        Quaternion turn = to.rotation * Quaternion.Euler(0f, 180f, 0f) * Quaternion.Inverse(Quaternion.Inverse(next.transform.rotation) * own.rotation);
        Vector3 inside = next.transform.InverseTransformPoint(own.position);
        next.transform.SetPositionAndRotation(to.position - turn * inside, turn);
    }

    public void Remove()
    {
        tied?.Remove();
        roof?.Remove();
        dream?.Remove();
        foreach (TrailerBody actor in cast) actor.Remove();
        foreach ((_, Light light) in glows) Object.Destroy(light.gameObject);
        foreach ((_, GameObject thing) in props) Object.Destroy(thing);
        foreach (GameObject extra in extras) Object.Destroy(extra);
        foreach (TrailerSparks spray in sparks) spray.Remove();
        foreach (TrailerRat rat in rats) rat.Remove();
        foreach ((_, Transform part, Vector3 at, Quaternion turn) in slides) part.SetLocalPositionAndRotation(at, turn);
        foreach ((_, Transform[] parts, Quaternion[] rest) in doors) for (int i = 0; i < parts.Length; i++) parts[i].localRotation = rest[i];
        foreach ((GameObject thing, bool wasOn) in switched) thing.SetActive(wasOn);
        foreach ((Light light, float full) in lamps) light.intensity = full;
        foreach ((RoomLight light, float full) in bounced) light.Power = full;
        foreach ((Transform next, Vector3 at, Quaternion turn) in moved) next.SetPositionAndRotation(at, turn);
        if (gerald != null) rain.localPosition = rainRest;

    }

    // T is from the start of the shot. The first call is at -Before.
    public void Show(float t, float delta)
    {
        float share = Mathf.Clamp01(t / (shot.end - shot.start)), level = TrailerPlan.LevelAt(shot.lamps, t, m => m.level);
        foreach ((Light light, float full) in lamps) light.intensity = full * level;
        foreach ((RoomLight light, float full) in bounced) light.Power = full * level;
        foreach ((TrailerPlan.Leaf door, Transform[] parts, Quaternion[] rest) in doors)
        {
            // Opens softly, falls shut.
            float shut = Mathf.Clamp01((t - door.shuts) / door.takes), open = Mathf.SmoothStep(0f, 1f, (t - door.opens) / door.takes) * (1f - shut * shut) * door.wide;
            for (int i = 0; i < parts.Length; i++) parts[i].localRotation = rest[i] * Quaternion.Euler(0f, -Mathf.Sign(parts[i].localPosition.x) * open, 0f);
        }
        foreach ((TrailerPlan.Slide slide, Transform part, Vector3 at, Quaternion turn) in slides)
        {
            (TrailerPlan.Step a, TrailerPlan.Step b, float way) = TrailerPlan.Between(slide.marks, t, m => m.t);
            way = Mathf.SmoothStep(0f, 1f, way);
            part.SetLocalPositionAndRotation(at + turn * Vector3.Lerp(a.shift, b.shift, way), turn * Quaternion.Euler(Vector3.Lerp(a.turned, b.turned, way)));
        }
        foreach ((TrailerPlan.Prop prop, GameObject thing) in props) thing.SetActive(t < prop.off && (t >= prop.on || prop.on == 0f));

        foreach (TrailerSparks spray in sparks) spray.Show(t, share);
        foreach (TrailerRat rat in rats) rat.Show(t, delta);

        foreach (TrailerBody actor in cast) actor.Move(t, delta);
        tied?.Place();
        foreach (TrailerBody one in cast) if (one.Role.pose == "Dragged") ((TrailerActor)one).DragBy((TrailerDemon)Of("Demon"));
        Look(t, share);
        // He is first, because others look at him and he drags them.
        foreach (TrailerBody actor in cast.OrderBy(a => a is TrailerDemon ? 0 : 1)) actor.Act(t, delta, LookOf(actor, t), MouthOf(actor.Role.who, shot.start + t));
        tied?.Show(t, delta, TrailerPlan.LevelAt(shot.worn, t, m => m.level), LookOf(Of(shot.cast.Find(r => r.frees != "").frees), t) ?? Eye.transform.position);
        foreach (TrailerBody actor in cast)
        {
            actor.Follow(Eye.transform.position);
            if (actor.Seen is not (Vector3 at, Quaternion turn, float view)) continue;
            Eye.transform.SetPositionAndRotation(at, turn);
            Eye.fieldOfView = view;
        }
        if (gerald != null) ShowGerald(t);
        foreach ((TrailerPlan.Glow glow, Light light) in glows)
        {
            Transform from = glow.hangsOn == "" ? frame : Of(glow.hangsOn).Root;
            light.transform.position = glow.hangsOn == "" ? from.TransformPoint(glow.at) : from.position + room.transform.rotation * glow.at;
            light.intensity = t < glow.off && (t >= glow.on || glow.on == 0f) ? glow.power * (0.9f + 0.2f * Mathf.PerlinNoise(t * 7f + 3f, glow.range)) : 0f;
        }
        dream?.Show(shot.dream.from, shot.dream.to, share, t);
        if (roof == null) return;
        // It moves the camera too.
        float film = TrailerPlan.LevelAt(shot.roof, t, m => m.level);
        roof.Move(film, delta);
        Look(t, share);
        roof.Show(t, film, TrailerPlan.LevelAt(shot.tilt, t, m => m.level), Eye);
    }

    void ShowGerald(float t)
    {
        if (shot.mime != "" && !isMiming && t >= -0.1f)
        {
            isMiming = true;
            gerald.Speaks(new Lines.Entry { act = shot.mime }, shot.end - shot.start);
        }
        if (shot.sells != "" && !isSold && t >= shot.sellsAt)
        {
            isSold = true;
            gerald.Sold(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/Models/{shot.sells}.prefab"), 300);
        }
        gerald.Step(Time.deltaTime, Time.time, Eye.transform.position);
        rain.localPosition = rainRest + Vector3.down * Mathf.Repeat(Time.time * RainFalls, GeraldShop.RainHigh);
        (float open, float round)? speaks = MouthOf("Gerald", shot.start + t);
        if (speaks != null) gerald.Face.Mouth.Show(speaks.Value.open, speaks.Value.round);
    }


    void Look(float t, float share)
    {
        TrailerPlan.View view = shot.camera;
        if (!view.isEven) share = Mathf.SmoothStep(0f, 1f, share);
        Vector3 from = frame.TransformPoint(Vector3.Lerp(view.from, view.fromEnd, share)), to = frame.TransformPoint(Vector3.Lerp(view.to, view.toEnd, share));
        if (view.eyes != "") from = ((TrailerActor)Of(view.eyes)).EyeNow() + Vector3.up * 0.022f * Mathf.Sin(t * 15f);
        float Drift(float seed) => view.shake * (Mathf.PerlinNoise(t * 2.1f + 7f, seed) - 0.5f + (Mathf.PerlinNoise(t * 9f + 3f, seed) - 0.5f) * 0.5f);
        Eye.transform.SetPositionAndRotation(from + new Vector3(Drift(1f), Drift(4f), Drift(8f)) * 0.12f, Quaternion.LookRotation(to - from) * Quaternion.Euler(Drift(2f) * 5f, Drift(5f) * 5f, view.roll + Drift(9f) * 4f));
        Eye.fieldOfView = Mathf.Lerp(view.fov, view.fovEnd, share);
    }

    Vector3? LookOf(TrailerBody actor, float t)
    {
        Vector3 At(float right, float up, float ahead) => actor.Head + actor.Root.rotation * new Vector3(right, up, ahead);
        TrailerPlan.Gaze now = actor.Role.looks.FindLast(l => l.t <= t) ?? actor.Role.looks[0];
        return now.to switch
        {
            "" => (Vector3?)null,
            "camera" => Eye.transform.position,
            "up" => At(0.6f, 2.2f, 3f),
            // The front door of the hall.
            "door" => room.transform.TransformPoint(0f, 1.2f, 0.4f),
            // One way and then the other.
            "far" => At(t - now.t < 0.35f ? -4f : 4f, 0f, 1f),
            "chair" => props.Find(p => p.plan.model == "Golden chair").thing.transform.position + Vector3.up * 0.6f,
            string who => Of(who).Head,
        };
    }

    (float open, float round)? MouthOf(string who, float at)
    {
        foreach (TrailerPlan.Word word in plan.lines)
        {
            Line line = TrailerPlan.LineOf(word);
            bool isHere = word.start >= shot.start && word.start < shot.end;
            if (isHere && word.who == who && at >= word.start && at < word.start + line.Length + 0.2f) return Plan.MouthOf(Manner.Syllables(line), at - word.start);
        }
        return null;
    }

    // Where every head and every body is in this picture, for check.mjs: left, top, right and bottom from 0 to 1.
    public string Boxes(int frame)
    {
        string Box(Vector4 b) => FormattableString.Invariant($"[{b.x:0.###},{1f - b.w:0.###},{b.z:0.###},{1f - b.y:0.###}]");
        IEnumerable<string> all = cast.Where(a => a.Role.who != shot.camera.eyes).Select(a => $"{{\"who\":\"{a.Role.who}\",\"head\":{Box(TrailerBody.BoxOf(a.Walker.Head, Eye))},\"body\":{Box(TrailerBody.BoxOf(a.Root, Eye))}}}");
        if (gerald != null) all = all.Append($"{{\"who\":\"Gerald\",\"head\":{Box(TrailerBody.BoxOf(gerald.Head, Eye))},\"body\":{Box(TrailerBody.BoxOf(gerald.transform, Eye))}}}");
        return $"{{\"frame\":{frame},\"boxes\":[{string.Join(",", all)}]}}";
    }
}
