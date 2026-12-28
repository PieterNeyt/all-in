using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using Object = UnityEngine.Object;

// The largest angle of every wrist in Night, for all bodies, grips and poses. In Play Mode, on copies high above the castle: nobody notices. Pictures Temp/Shots/wrist_*.png
public static class SeeWrists
{
    static readonly Vector3 Place = new Vector3(0f, 300f, 0f);
    static readonly float[] Ups = { -75f, -50f, -25f, 0f, 25f, 50f, 75f }, Yaws = { -25f, 0f, 25f };

    class Worst
    {
        public float Angle, Bend, Aside, Twist;
        public string Where;
    }

    static readonly SortedDictionary<string, Worst> worst = new SortedDictionary<string, Worst>();

    public static string Run()
    {
        if (!Application.isPlaying || Bags.Now == null) return "Open Night and press Play first";
        Directory.CreateDirectory("Temp/Shots");
        worst.Clear();
        var made = new List<GameObject>();
        try
        {
            Walker[] bodies = Crew.Now.Bodies.Select(b => b.GetComponentInChildren<Walker>(true)).Select(w => Copy(w, made)).ToArray();
            for (int i = 0; i < bodies.Length; i++) Try(bodies[i], Physique.Of(Crew.Now.Bodies[i].Who), made);
            Two(bodies, made);
        }
        finally
        {
            foreach (GameObject one in made) Object.DestroyImmediate(one);
        }
        string table = string.Join("\n", worst.OrderByDescending(w => w.Value.Angle).Select(w => $"{w.Key,-26} {w.Value.Angle,4:0}  bend {w.Value.Bend,4:0}  aside {w.Value.Aside,4:0}  twist {w.Value.Twist,3:0}  {w.Value.Where}"));
        File.WriteAllText("Temp/wrists.txt", table);
        int over = worst.Count(w => Mathf.Abs(w.Value.Bend) > 61f || Mathf.Abs(w.Value.Aside) > 29f);
        return (over == 0 ? "WRISTS OK\n" : $"WRISTS NOT OK: {over}\n") + table;
    }

    static Walker Copy(Walker of, List<GameObject> made)
    {
        Walker copy = Object.Instantiate(of.gameObject, Place, Quaternion.identity).GetComponent<Walker>();
        copy.gameObject.SetActive(true);
        made.Add(copy.gameObject);
        return copy;
    }

    static LootThing Thing(Good what, List<GameObject> made)
    {
        LootThing thing = LootThing.Make(Bags.Now.Models[(int)what], -1, what);
        made.Add(thing.gameObject);
        return thing;
    }

    // As Gait lets him stand, without the breathing.
    static void Stand(Walker body, Vector3 eyes, float yaw, float crouch, float load)
    {
        Quaternion heading = Quaternion.Euler(0f, yaw, 0f);
        float leg = TiedBody.LegOf(body);
        Vector3 place = eyes - Vector3.forward * Mathf.Lerp(0.16f, 0.3f, crouch) - heading * Vector3.forward * (0.2f * leg * crouch), right = heading * Vector3.right;
        body.Stand(place, heading, place + right * body.Apart(0), place + right * body.Apart(1), Quaternion.Euler(4f + 10f * crouch + 3f * load, 0f, 0f), -leg * (0.012f + 0.62f * crouch + 0.025f * load));
        body.Head.rotation = heading;
        for (int i = 0; i < 2; i++)
        {
            body.Hand(i, body.Hanging(i));
            body.Open(i);
        }
    }

    static void Try(Walker body, Physique physique, List<GameObject> made)
    {
        for (int good = 1; good < Goods.Count; good++)
        {
            Good what = (Good)good;
            if (Bags.Now.Models[good] == null || what is Good.Suitcase or Good.Coffin) continue;
            LootThing thing = Thing(what, made);
            foreach (float crouch in new[] { 0f, 1f })
                foreach (float yaw in Yaws) Hold(body, physique, thing, what, crouch, yaw);
            thing.gameObject.SetActive(false);
        }
        foreach (float crouch in new[] { 0f, 1f })
            foreach (float yaw in Yaws)
                foreach (float up in Ups)
                    for (float time = 0f; time < 1f; time += 0.13f)
                    {
                        Stand(body, Place, yaw, crouch, 1f);
                        Seen.Work(body, Eye(physique, crouch), Quaternion.Euler(-up, 0f, 0f), time);
                        Note("works at a rope or lock", body, $"up {up} yaw {yaw} crouch {crouch}");
                    }
        Weary(body);
        Hang(body);
        Down(body, physique);
        body.gameObject.SetActive(false);
    }

    static Vector3 Eye(Physique physique, float crouch) => Place + Vector3.up * (physique.Eye - (physique.Tall - physique.Low) * crouch);

    static void Hold(Walker body, Physique physique, LootThing thing, Good what, float crouch, float yaw)
    {
        Vector3 eye = Eye(physique, crouch);
        string how = $"yaw {yaw} crouch {crouch}";
        bool isStill = crouch == 0f && yaw == 0f;
        if (thing.Body != null)
        {
            thing.Body.Lie(false);
            Stand(body, Place, yaw, crouch, 0f);
            thing.Body.HangOwn(body, Quaternion.identity, eye);
            Note("own dead friend", body, $"{what} {how}", 1);
            thing.Body.Hang(body, Quaternion.identity);
            Note("seen dead friend", body, $"{what} {how}", 1);
            if (isStill && what == Good.NerdBody) Take(body, "dead friend", 1);
            thing.transform.localScale = Vector3.one;
            return;
        }
        if (!Grips.IsInHand(what))
        {
            foreach (float rocks in new[] { -1f, 0f, 1f })
            {
                Stand(body, Place, yaw, crouch, 1f);
                Grips.Before(body, thing.transform, what, thing.Bounds, Place, eye.y - Place.y, physique.Radius, Quaternion.identity, rocks, 0f);
                Grips.Clasp(body, thing.transform, what);
                Note("own " + what, body, how);
                Grips.Before(body, thing.transform, what, thing.Bounds, Place, eye.y - Place.y - 0.15f, physique.Radius, Quaternion.identity, rocks, Mathf.Lerp(0.16f, 0.3f, crouch));
                Grips.Clasp(body, thing.transform, what);
                Note("seen " + what, body, how);
            }
            if (yaw != 0f) return;
            Stand(body, Place, 0f, crouch, 1f);
            Grips.Before(body, thing.transform, what, thing.Bounds, Place, eye.y - Place.y, physique.Radius, Quaternion.identity, 0f, 0f);
            Grips.Clasp(body, thing.transform, what);
            for (int i = 0; i < 2; i++) Take(body, $"{what}_{crouch}", i);
            foreach (float up in new[] { 0f, -35f, -65f }) Shoot(eye, Quaternion.Euler(-up, 0f, 0f), $"{body.Who}_{what}_{crouch}_eyes_{up}");
            return;
        }
        Stance.Shut(body, 1, Grips.IsClosed(what));
        for (int swing = 0; swing < (what == Good.Broom ? 6 : 1); swing++)
        {
            Quaternion swings = what == Good.Broom ? Quaternion.Euler(BroomRules.Pitch(swing / 5f), BroomRules.Aside(swing / 5f), 0f) : Quaternion.identity;
            foreach (float up in Ups)
            {
                Stand(body, Place, yaw, crouch, 0f);
                Stance.Shut(body, 1, Grips.IsClosed(what));
                Grips.Hold(body, thing.transform, what, eye, Quaternion.Euler(-up, 0f, 0f), swings);
                Note("own " + what, body, $"up {up} {how}", 1);
                Grips.Carry(body, thing.transform, what, physique.Radius, up, Quaternion.identity, swings);
                Note("seen " + what, body, $"up {up} {how}", 1);
                if (isStill && swing == 0 && (up == 0f || up == 50f) && (what is Good.Torch or Good.Teapot or Good.EyeJar or Good.Broom)) Take(body, $"{what}_{up}", 1);
            }
        }
        Stance.Shut(body, 1, false);
    }

    static void Weary(Walker body)
    {
        foreach (WearyPose.Kind kind in new[] { WearyPose.Kind.Leans, WearyPose.Kind.Rubs, WearyPose.Kind.Sits })
            for (float since = 0f; since < 8f; since += 0.4f)
                foreach (float much in new[] { 0.3f, 0.7f, 1f })
                {
                    Stand(body, Place, 0f, 0f, 0f);
                    WearyPose.Show(body, kind, much, since, 0, new Pose(Place + Vector3.up * 0.55f, Quaternion.identity));
                    Note("breathless " + kind, body, $"much {much} since {since:0.0}");
                    if (since == 0f && much == 1f) Take(body, $"{kind}", 1);
                }
    }

    static void Hang(Walker body)
    {
        var now = new Stance();
        for (float squirm = 0f; squirm <= 1f; squirm += 0.25f)
            for (float time = 0f; time < 8f; time += 0.7f)
            {
                TiedBody.Hang(now, body, new TiedBody.Effort { Squirm = squirm, Time = time, Ankle = Place + Vector3.up * 2.3f, Floor = Place.y, Faces = Quaternion.identity, Sways = Quaternion.identity });
                now.Put(body);
                now.Ease(body);
                Note("hangs from the hook", body, $"squirm {squirm} time {time:0.0}");
                if (time == 0f && (squirm == 0f || squirm == 0.5f)) Take(body, $"hangs_{squirm}", 1);
            }
    }

    // From the hook to his feet.
    static void Down(Walker body, Physique physique)
    {
        Stance now = new Stance(), hung = new Stance(), stands = new Stance();
        TiedBody.Hang(hung, body, new TiedBody.Effort { Ankle = Place + Vector3.up * 2.3f, Floor = Place.y, Faces = Quaternion.identity, Sways = Quaternion.identity });
        Stand(body, Place, 0f, 0f, 0f);
        stands.Read(body);
        for (float since = 0f; since < Freeing.Lasts; since += 0.05f)
        {
            Freeing.Rise(now, hung, stands, body, Place, Quaternion.identity, since);
            now.Put(body);
            now.Ease(body);
            Note("comes down from the hook", body, $"since {since:0.00}");
        }
        Stand(body, Place, 0f, 0f, 0f);
        DragPose.Lie(body, physique.Eye, Place, Place + Vector3.forward * 2.5f, Place + new Vector3(0.2f, 0.5f, 2f), 0f);
        Note("is dragged", body, "");
    }

    static void Two(Walker[] bodies, List<GameObject> made)
    {
        LootThing coffin = Thing(Good.Coffin, made);
        foreach (Walker one in bodies)
            foreach (Walker other in bodies.Where(b => b != one))
            {
                one.gameObject.SetActive(true);
                other.gameObject.SetActive(true);
                Vector3 there = Place + Vector3.forward * 2.1f;
                Stand(one, Place, 0f, 0f, 1f);
                Stand(other, there + Vector3.forward * 0.32f, 180f, 0f, 1f);
                Grips.Between(one, Place, Physique.Of(one.Who).Eye, other, there, Physique.Of(other.Who).Eye, coffin.transform, coffin.Bounds);
                Note("Coffin by two", one, $"with {other.Who}");
                Note("Coffin by two", other, $"with {one.Who}");
                one.gameObject.SetActive(false);
                other.gameObject.SetActive(false);
            }
    }

    // ---- Measuring

    static void Note(string what, Walker body, string where)
    {
        for (int i = 0; i < 2; i++) Note(what, body, where, i);
    }

    static void Note(string what, Walker body, string where, int i)
    {
        Walker.Limb arm = body.Arms[i];
        Vector2 bend = Wrist.Bend(arm.End.rotation, (arm.End.position - arm.Lower.position).normalized);
        // What is left between the bones besides the bend is twist: the rest hand has 14 degrees of it.
        Quaternion straight = Quaternion.FromToRotation(arm.End.rotation * Vector3.down, arm.Lower.rotation * Vector3.down) * arm.End.rotation;
        float twist = Quaternion.Angle(straight, arm.Lower.rotation);
        if (!worst.TryGetValue(what, out Worst was)) worst.Add(what, was = new Worst());
        was.Twist = Mathf.Max(was.Twist, twist);
        if (bend.magnitude <= was.Angle) return;
        (was.Angle, was.Bend, was.Aside, was.Where) = (bend.magnitude, bend.x, bend.y, $"{body.Who} {(i == 0 ? "left" : "right")} {where}");
    }

    static void Take(Walker body, string name, int i)
    {
        Vector3 wrist = body.Arms[i].End.position, from = wrist + body.transform.rotation * new Vector3(i == 0 ? -0.45f : 0.45f, 0.25f, 0.6f);
        Shoot(from, Quaternion.LookRotation(wrist - from), $"{body.Who}_{name.Replace(' ', '_')}_{(i == 0 ? "left" : "right")}");
    }

    static void Shoot(Vector3 from, Quaternion turn, string name)
    {
        var camera = new GameObject("Shot").AddComponent<Camera>();
        (camera.fieldOfView, camera.nearClipPlane, camera.farClipPlane, camera.clearFlags, camera.backgroundColor) = (55f, 0.02f, 20f, CameraClearFlags.SolidColor, new Color(0.35f, 0.37f, 0.4f));
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
        camera.transform.SetPositionAndRotation(from, turn);
        var lamp = new GameObject("Lamp").AddComponent<Light>();
        lamp.transform.position = from + Vector3.up * 0.3f;
        (lamp.type, lamp.range, lamp.intensity) = (LightType.Point, 8f, 3f);
        var target = new RenderTexture(800, 600, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        camera.targetTexture = target;
        camera.Render();
        camera.Render();
        RenderTexture.active = target;
        var image = new Texture2D(800, 600, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 800, 600), 0, 0);
        File.WriteAllBytes($"Temp/Shots/wrist_{name}.png", image.EncodeToPNG());
        RenderTexture.active = null;
        Object.DestroyImmediate(camera.gameObject);
        Object.DestroyImmediate(lamp.gameObject);
        Object.DestroyImmediate(image);
        Object.DestroyImmediate(target);
    }

    // ---- Moving: what is in both arms of the player himself, for five seconds of real frames. Call Move while he walks and looks around, then read Temp/wrists-move.txt

    public static string Move()
    {
        if (!Application.isPlaying || Bags.Now == null) return "Open Night and press Play first";
        new GameObject("Wrist speed").AddComponent<WristSpeed>();
        return "Measures for 5 seconds";
    }
}

[DefaultExecutionOrder(34)]
public class WristSpeed : MonoBehaviour
{
    readonly Quaternion[] hands = new Quaternion[2], arms = new Quaternion[2];
    readonly float[] hand = new float[2], arm = new float[2], bend = new float[2];
    float since;
    int frames;

    void LateUpdate()
    {
        Walker body = Crew.Now.Mine.GetComponentInChildren<Walker>();
        Quaternion back = Quaternion.Inverse(body.transform.rotation);
        for (int i = 0; i < 2; i++)
        {
            Walker.Limb limb = body.Arms[i];
            Quaternion now = back * limb.End.rotation, lower = back * limb.Lower.rotation;
            if (frames > 0)
            {
                hand[i] = Mathf.Max(hand[i], Quaternion.Angle(hands[i], now) / Time.deltaTime);
                arm[i] = Mathf.Max(arm[i], Quaternion.Angle(arms[i], lower) / Time.deltaTime);
            }
            bend[i] = Mathf.Max(bend[i], Wrist.Bend(limb.End.rotation, (limb.End.position - limb.Lower.position).normalized).magnitude);
            (hands[i], arms[i]) = (now, lower);
        }
        frames++;
        since += Time.deltaTime;
        if (since < 5f) return;
        File.WriteAllText("Temp/wrists-move.txt", string.Join("\n", new[] { 0, 1 }.Select(i => $"{(i == 0 ? "left " : "right")} hand {hand[i]:0} degrees a second, lower arm {arm[i]:0}, bend {bend[i]:0}, {frames} frames")));
        Destroy(gameObject);
    }
}
