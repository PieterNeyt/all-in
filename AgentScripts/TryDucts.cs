using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

// The secret ducts. Table: Temp/Shots/ducts.txt
//   bash AgentScripts/trial.sh Night TryDucts TryDucts.Flip "[true]" 400    through every way to walk (true) or to crawl (false), and what changes in the picture when the room behind you does
//   bash AgentScripts/trial.sh Night TryDucts TryDucts.Two "[true]" 200     a second player who comes towards me
//   bash AgentScripts/trial.sh Night TryDucts TryDucts.Covers '["Painting"]' 400      every entrance of a kind, shut and open
//   bash AgentScripts/trial.sh Night TryDucts TryDucts.Walk '["Cupboard"]' 200        through one of that kind in moments, as he sees it
//   bash AgentScripts/trial.sh Night TryDucts TryDucts.Bodies '["Cupboard"]' 200      the others through the hole behind one of that kind, and what of them is in the wood or the stone
//   bash AgentScripts/trial.sh Night TryDucts TryDucts.Gone "[]" 200        the hunter sees him hide, and he goes out through the back
//   bash AgentScripts/trial.sh Night TryDucts TryDucts.Stays "[]" 200       somebody who does not want to leave
public static class TryDucts
{
    const string Log = "Temp/Shots/ducts.txt";
    const BindingFlags Hidden = BindingFlags.Instance | BindingFlags.NonPublic;

    static Player Mine => Crew.Now.Mine;
    static Ducts D => Ducts.Now;
    static void Tell(string line) => File.AppendAllText(Log, line + "\n");
    static Vector3 Place => D.Body.InverseTransformPoint(Mine.transform.position);
    static DuctShape Shape => D.Shape;
    static DuctEnd End(int i) => D.Ends[D.State.Ways[i]];

    static async Task<string> Trial(string name, float seconds, System.Func<NightHands, Task> what)
    {
        Directory.CreateDirectory("Temp/Shots");
        File.WriteAllText(Log, "");
        var hands = new NightHands($"Temp/Shots/ducts_{name}_", seconds, Tell);
        try
        {
            await hands.Until("the player to get up", () => NightHands.IsPlaying && Mine.HasControl, 60f);
            await hands.Wait(1f);
            Hunter.Now.Daze(9999f);
            await what(hands);
            Tell($"DUCTS DONE, {hands.Wrongs} wrong");
        }
        catch (System.Exception e) { Tell($"STOPPED {e.GetType().Name}: {e.Message} {e.StackTrace?.Split('\n')[0]}"); }
        finally { hands.LetGo(); }
        return "\n" + File.ReadAllText(Log);
    }

    // Other rooms than tonight's.
    static void Deal(params int[] ways) => D.State = new DuctState { Seed = NightHands.State.Seed, Ways = ways };

    // Every entrance of this kind with the next one of another room.
    static int[] Cupboards()
    {
        int one = System.Array.FindIndex(D.Ends, e => e.Kind == DuctKind.Cupboard);
        return new[] { one, System.Array.FindIndex(D.Ends, e => e.Kind == DuctKind.Cupboard && e.Room != D.Ends[one].Room) };
    }

    static List<int[]> Pairs(bool isTall)
    {
        var left = Enumerable.Range(0, D.Ends.Length).Where(i => (DuctShape.Of(D.Ends[i].Kind) == DuctShape.Tall) == isTall).ToList();
        var pairs = new List<int[]>();
        foreach (int one in left.ToArray())
        {
            if (!left.Contains(one)) continue;
            int two = left.FindIndex(i => D.Ends[i].Room != D.Ends[one].Room);
            if (two < 0) break;
            pairs.Add(new[] { one, left[two] });
            left.RemoveAt(two);
            left.Remove(one);
        }
        return pairs;
    }

    static int[] From(string kind)
    {
        int one = System.Array.FindIndex(D.Ends, e => e.Kind.ToString() == kind);
        int two = System.Array.FindIndex(D.Ends, e => e.Room != D.Ends[one].Room && e.Kind.ToString() == kind);
        return new[] { one, two >= 0 ? two : System.Array.FindIndex(D.Ends, e => e.Room != D.Ends[one].Room && DuctShape.Of(e.Kind) == DuctShape.Of(D.Ends[one].Kind)) };
    }

    static async Task GoTo(NightHands hands, DuctEnd end)
    {
        House.Now.Bring(new RoomSpot(end.Room, end.Front.At, end.Front.Turn + 180f));
        await hands.Wait(0.4f);
    }

    static async Task In(NightHands hands, DuctEnd end)
    {
        await GoTo(hands, end);
        if (end.Kind == DuctKind.Cupboard) await Push(hands, end);
        else end.Use(Mine);
        hands.Must(Mine.Crawls != null, $"he cannot get in, it says \"{end.Prompt}\"");
        await hands.Wait(1.7f);
    }

    static async Task Push(NightHands hands, DuctEnd end)
    {
        Hunter.Now.Hide(end.Cupboard);
        await hands.Until("hidden", () => Hunter.Now.IsHidden(Crew.Now.Me), 2f);
        await hands.Wait(0.5f);
        await hands.Down(Do.Back);
        try { await hands.Until("the back to give", () => Mine.Crawls != null, 3f); }
        finally { await hands.Up(); }
    }

    // Looks along the way through and crawls; what is seen in every frame.
    static async Task CrawlTo(NightHands hands, System.Func<bool> isThere, int to, System.Action frame = null)
    {
        Mine.HasControl = false;
        float until = NightHands.Clock + 15f;
        while (!isThere() && Mine.Crawls != null)
        {
            Vector3 at = to == 1 ? Place : DuctShape.FromOther(Place);
            Vector3 goal = at.x < DuctShape.Wide - 0.15f ? at.z < DuctShape.Leg - 0.1f ? new Vector3(0f, 0f, DuctShape.Leg) : new Vector3(DuctShape.Wide, 0f, DuctShape.Leg) : new Vector3(DuctShape.Wide, 0f, 9f);
            Vector3 way = goal - at;
            if (to == 0) way = -way;
            way = D.Body.TransformDirection(way);
            float turn = Mathf.DeltaAngle(Mine.transform.eulerAngles.y, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
            Mine.Look(new Vector2(turn * Mathf.Min(1f, 6f * Time.deltaTime), 0f));
            Mine.Move(Vector2.up, false, false, Time.deltaTime);
            await hands.Frame();
            frame?.Invoke();
            if (NightHands.Clock > until) throw new NightHands.Trouble($"stuck in the duct at {Place:0.00}");
        }
        Mine.HasControl = true;
    }

    static Texture2D Seen()
    {
        Camera eye = Crew.Now.View;
        var into = RenderTexture.GetTemporary(960, 540, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        RenderTexture before = eye.targetTexture;
        (D.Shape == DuctShape.Tall ? D.Tall : D.Low).Candle.intensity = 0.5f;
        eye.targetTexture = into;
        eye.Render();
        eye.targetTexture = before;
        RenderTexture.active = into;
        var picture = new Texture2D(960, 540, TextureFormat.RGB24, false);
        picture.ReadPixels(new Rect(0, 0, 960, 540), 0, 0);
        picture.Apply();
        RenderTexture.active = null;
        RenderTexture.ReleaseTemporary(into);
        return picture;
    }

    static string Compare(Texture2D a, Texture2D b)
    {
        Color32[] one = a.GetPixels32(), two = b.GetPixels32();
        int most = 0, over = 0;
        long sum = 0;
        for (int i = 0; i < one.Length; i++)
        {
            int off = Mathf.Max(Mathf.Abs(one[i].r - two[i].r), Mathf.Max(Mathf.Abs(one[i].g - two[i].g), Mathf.Abs(one[i].b - two[i].b)));
            most = Mathf.Max(most, off);
            sum += off;
            if (off > 4) over++;
        }
        return $"most {most}/255, average {sum / (float)one.Length:0.000}, {over * 100f / one.Length:0.00}% of the pixels more than 4";
    }

    static async Task Stand(NightHands hands, float x, float turn, float up)
    {
        Mine.transform.position = D.Body.TransformPoint(new Vector3(x, 0f, DuctShape.Leg));
        Mine.Look(new Vector2(Mathf.DeltaAngle(Mine.transform.eulerAngles.y, D.Body.eulerAngles.y + turn), up - Mine.State.Up));
        for (int i = 0; i < 6; i++) await hands.Frame();
    }

    public static Task<string> Flip(bool isTall) => Trial("flip", 380f, async hands =>
    {
        Tell($"tonight: {string.Join(", ", D.State.Ways.Select(w => House.Now.Rooms[D.Ends[w].Room].Name + " " + D.Ends[w].Kind))}");
        const int first = 0;
        foreach (int[] pair in Pairs(isTall))
        {
            Deal(pair);
            await hands.Step($"{NightHands.Name(End(first).Room)} to {NightHands.Name(End(first + 1).Room)}", async () =>
            {
                await In(hands, End(first));
                if (Mine.Crawls == null) return "not in";
                hands.Shoot($"{pair[0]} in the mouth");
                await CrawlTo(hands, () => Place.x > 0.9f, 1);
                Mine.HasControl = false;
                float middle = DuctShape.Wide / 2f;
                string said = "";
                foreach ((string name, float turn, float up) in new[] { ("on", 90f, -5f), ("back", -90f, -5f), ("floor", 40f, -60f) })
                {
                    await Stand(hands, middle - 0.3f, turn, up);
                    int here = House.Now.Here;
                    await Stand(hands, middle + 0.11f, turn, up);
                    hands.Must(House.Now.Here == here, "the room changed too early");
                    Vector3 eye = Crew.Now.View.transform.position;
                    Texture2D a = Seen(), again = Seen();
                    await Stand(hands, middle + 0.13f, turn, up);
                    hands.Must(House.Now.Here != here, "the room did not change");
                    await Stand(hands, middle + 0.11f, turn, up);
                    Texture2D b = Seen();
                    said += $"\n    looking {name}: {Compare(a, b)} (same room twice: {Compare(a, again)}), eye moved {(Crew.Now.View.transform.position - eye).magnitude * 1000f:0.000} mm";
                    File.WriteAllBytes($"Temp/Shots/ducts_flip_{pair[0]}_{name}_a.png", a.EncodeToPNG());
                    File.WriteAllBytes($"Temp/Shots/ducts_flip_{pair[0]}_{name}_b.png", b.EncodeToPNG());
                    await Stand(hands, middle - 0.3f, turn, up);
                    hands.Must(House.Now.Here == here, "the room did not change back");
                }
                // And in one go, as somebody plays it: how far the eyes and the view go in the frame of the change, beside those of all other frames.
                Transform view = Crew.Now.View.transform;
                (Vector3 at, Quaternion turn, int room) last = (view.position, view.rotation, House.Now.Here);
                float most = 0f, change = 0f, turned = 0f, changeTurned = 0f;
                await CrawlTo(hands, () => DuctShape.EndAt(Place) == 1 && Shape.Deep(Place) < Shape.First + 0.4f, 1, () =>
                {
                    float step = (view.position - last.at).magnitude / Time.deltaTime, angle = Quaternion.Angle(view.rotation, last.turn) / Time.deltaTime;
                    if (House.Now.Here != last.room) (change, changeTurned) = (step, angle);
                    else (most, turned) = (Mathf.Max(most, step), Mathf.Max(turned, angle));
                    last = (view.position, view.rotation, House.Now.Here);
                });
                said += $"\n    in the frame of the change {change:0.00} m/s and {changeTurned:0} degrees/s, in the others at most {most:0.00} m/s and {turned:0} degrees/s";
                hands.Shoot($"{pair[0]} at the other mouth");
                await hands.Frame();
                await CrawlTo(hands, () => false, 1);
                await hands.Wait(0.3f);
                if (End(1).Kind == DuctKind.Cupboard)
                {
                    hands.Must(Hunter.Now.IsIn(Crew.Now.Me, End(1).Cupboard), "he is not in the cupboard at the other end");
                    hands.Shoot($"{pair[0]} in the cupboard");
                    await hands.Frame();
                    Hunter.Now.ComeOut();
                    await hands.Wait(0.5f);
                }
                hands.Must(House.Now.Here == End(first + 1).Room && !D.HasMe, $"he came out in {NightHands.Name(House.Now.Here)} at {NightHands.At.At:0.00}");
                hands.Must((NightHands.At.At - End(first + 1).Front.At).magnitude < (isTall ? 0.8f : 0.4f), $"he stands at {NightHands.At.At:0.00} and not before the entrance {End(first + 1).Front.At:0.00}");
                hands.Shoot($"{pair[0]} out");
                await hands.Frame();
                return said;
            });
            Mine.Crawls = null;
            Mine.HasControl = true;
        }
    });

    // ---- Every entrance

    static async Task Look(NightHands hands, DuctEnd end, Vector3 from, Vector3 to)
    {
        Transform mouth = end.transform;
        Mine.transform.position = mouth.TransformPoint(from);
        NightHands.LookAt(mouth.TransformPoint(to));
        for (int i = 0; i < 4; i++) await hands.Frame();
        NightHands.LookAt(mouth.TransformPoint(to));
        await hands.Frame();
    }

    public static Task<string> Covers(string kind) => Trial("covers", 390f, async hands =>
    {
        for (int i = 0; i < D.Ends.Length; i++)
        {
            DuctEnd end = D.Ends[i];
            if (end.Kind.ToString() != kind) continue;
            int other = System.Array.FindIndex(D.Ends, e => e.Room != end.Room && DuctShape.Of(e.Kind) == DuctShape.Of(end.Kind));
            Deal(i, other);
            await hands.Step($"{NightHands.Name(end.Room)} {end.Kind}", async () =>
            {
                if (end.Kind == DuctKind.Cupboard) return await Cupboard(hands, end, i);
                await GoTo(hands, end);
                Mine.HasControl = false;
                bool isHatch = end.Kind == DuctKind.Hatch;
                Vector3 middle = isHatch ? Vector3.zero : new Vector3(0f, DuctShape.Of(end.Kind) == DuctShape.Tall ? 1.05f : 0.55f, 0f);
                await Look(hands, end, new Vector3(0.7f, 0f, -2.2f), middle);
                hands.Shoot($"{i} far");
                await hands.Frame();
                await Look(hands, end, new Vector3(-0.25f, 0f, -1.35f), middle - Vector3.up * 0.2f);
                hands.Shoot($"{i} near");
                await hands.Frame();
                Mine.HasControl = true;
                await GoTo(hands, end);
                Mine.HasControl = false;
                // Held open to be looked at.
                float until = NightHands.Clock + 0.7f;
                Ducts ducts = D;
                ducts.enabled = false;
                while (NightHands.Clock < until) { end.IsWanted = true; await hands.Frame(); }
                await Look(hands, end, new Vector3(0.2f, 0f, isHatch ? -1.2f : -1.7f), isHatch ? new Vector3(0f, -0.6f, 0f) : new Vector3(0f, middle.y, 0f));
                hands.Shoot($"{i} open");
                await hands.Frame();
                ducts.enabled = true;
                Mine.HasControl = true;
                return $"open {end.Open:0.0}, says \"{end.Prompt}\"";
            });
            Mine.HasControl = true;
        }
    });

    static async Task<string> Cupboard(NightHands hands, DuctEnd end, int i)
    {
        await GoTo(hands, end);
        Mine.HasControl = false;
        await Look(hands, end, new Vector3(0.9f, 0f, -2.4f), new Vector3(0f, 1.1f, 0f));
        hands.Shoot($"{i} far");
        await hands.Frame();
        Mine.HasControl = true;
        await Push(hands, end);
        await hands.Wait(0.5f);
        hands.Shoot($"{i} the back gives");
        await hands.Wait(1.4f);
        // Back to the mouth he came from, with nothing open.
        Mine.HasControl = false;
        Mine.transform.position = D.Body.TransformPoint(new Vector3(0f, 0f, 1.85f));
        Mine.Look(new Vector2(Mathf.DeltaAngle(Mine.transform.eulerAngles.y, D.Body.eulerAngles.y + 180f), -4f - Mine.State.Up));
        await hands.Wait(1.2f);
        hands.Shoot($"{i} from the passage");
        await hands.Frame();
        Mine.Crawls = null;
        Mine.HasControl = true;
        return $"in {NightHands.Name(end.Room)}";
    }

    public static Task<string> Walk(string kind) => Trial("walk", 180f, async hands =>
    {
        Deal(From(kind));
        await hands.Step($"{NightHands.Name(End(0).Room)} to {NightHands.Name(End(1).Room)}", async () =>
        {
            await GoTo(hands, End(0));
            if (End(0).Kind == DuctKind.Cupboard) await Push(hands, End(0));
            else End(0).Use(Mine);
            string said = "";
            for (int i = 0; i < 9; i++)
            {
                said += $"\n    {Sticks(Mine, End(0))}";
                hands.Shoot($"in {i}");
                await hands.Wait(0.25f);
            }
            await CrawlTo(hands, () => Place.x > 0.8f, 1);
            hands.Shoot("halfway");
            await hands.Frame();
            await CrawlTo(hands, () => !Mine.HasControl && Shape.Deep(Place) < Shape.First + 0.03f && DuctShape.EndAt(Place) == 1, 1);
            hands.Shoot("before the other back");
            await hands.Frame();
            await CrawlTo(hands, () => D.Ends[D.State.Ways[1]].IsWanted, 1);
            for (int i = 0; i < 9; i++)
            {
                hands.Shoot($"out {i}");
                await hands.Wait(0.25f);
            }
            hands.Must(House.Now.Here == End(1).Room && Mine.Crawls == null, "he is not out in the other room");
            return $"out before a {End(1).Kind} at {NightHands.At.At:0.00}, its front {End(1).Front.At:0.00}{said}";
        });
    });

    // ---- What of a body is in the wood or the stone

    static string Sticks(Player him, DuctEnd end)
    {
        bool isTall = DuctShape.Of(end.Kind) == DuctShape.Tall;
        Transform mouth = isTall ? end.transform : D.Body;
        var baked = new Mesh();
        int all = 0, beside = 0, over = 0;
        float worst = 0f;
        void Count(Vector3[] vertices, Matrix4x4 to)
        {
            foreach (Vector3 vertex in vertices)
            {
                Vector3 at = to.MultiplyPoint3x4(vertex);
                all++;
                if (!isTall)
                {
                    if (at.z < 0.05f || at.z > DuctShape.Leg - 0.5f) continue;
                    if (Mathf.Abs(at.x) > 0.48f) (beside, worst) = (beside + 1, Mathf.Max(worst, Mathf.Abs(at.x) - 0.48f));
                    if (at.y > 0.95f && !(end.Kind == DuctKind.Hatch && at.z < 0.95f)) over++;
                    continue;
                }
                float half = at.z < 0f && at.z > -0.76f ? 0.47f : at.z >= 0f && at.z < 0.2f ? 0.42f : at.z >= 0.2f && at.z < 1.2f ? 0.7f : 9f, high = at.z < 0.2f ? 2.04f : 2.2f;
                if (at.z < -0.76f) continue;
                if (Mathf.Abs(at.x) > half) (beside, worst) = (beside + 1, Mathf.Max(worst, Mathf.Abs(at.x) - half));
                if (at.y > high) over++;
            }
        }
        foreach (Renderer part in him.GetComponentsInChildren<Renderer>())
        {
            if (!part.enabled) continue;
            if (part is SkinnedMeshRenderer skin)
            {
                skin.BakeMesh(baked, true);
                Count(baked.vertices, mouth.worldToLocalMatrix * skin.transform.localToWorldMatrix);
            }
            else if (part.TryGetComponent(out MeshFilter filter) && filter.sharedMesh != null && filter.sharedMesh.isReadable) Count(filter.sharedMesh.vertices, mouth.worldToLocalMatrix * part.transform.localToWorldMatrix);
        }
        Object.Destroy(baked);
        return $"{beside} beside (worst {worst * 100f:0.0} cm) and {over} over of {all}";
    }

    public static Task<string> Bodies(string kind) => Trial("bodies", 180f, async hands =>
    {
        Deal(From(kind));
        await In(hands, End(0));
        Mine.HasControl = false;
        for (int body = 0; body < Crew.Most; body++)
        {
            // The widest of those who are not me; with a cupboard all of them.
            if (body == Crew.Now.Me || kind != "Cupboard" && body != (int)Speaker.Bro) continue;
            int who = body;
            Join(who);
            await hands.Step(((Speaker)who).ToString(), async () =>
            {
                string said = "";
                Player him = Crew.Now.Bodies[who];
                bool isTall = DuctShape.Of(End(0).Kind) == DuctShape.Tall;
                // The same glide as his own.
                for (float t = 0f, next = 0f; t < 1.001f; t += Time.deltaTime / 1.1f)
                {
                    float s = Mathf.SmoothStep(0f, 1f, t), z = isTall ? Mathf.Lerp(Mathf.Lerp(-0.17f, 0.2f, s), Mathf.Lerp(0.2f, Shape.First + 0.1f, s), s) : Mathf.Lerp(0.3f, 1.1f, s);
                    Mine.transform.position = D.Body.TransformPoint(isTall ? new Vector3(0.36f, 0f, 2.24f) : new Vector3(0f, 0f, 2.1f));
                    Mine.Look(new Vector2(Mathf.DeltaAngle(Mine.transform.eulerAngles.y, D.Body.eulerAngles.y + 190f), -6f - Mine.State.Up));
                    Put(who, End(0), 0, new Vector3(0f, 0f, t == 0f && isTall ? -0.17f : z), 0f, 1f, isTall ? 0f : 1f);
                    if (t == 0f) await hands.Wait(1f);
                    await hands.Frame();
                    if (t < next) continue;
                    next += 0.2f;
                    said += $"\n    at {End(0).transform.InverseTransformPoint(him.transform.position).z:0.00}: {Sticks(him, End(0))}, open {End(0).Open:0.0}";
                    hands.Shoot($"{(Speaker)who} {t:0.0}");
                }
                Put(who, End(0), 0, new Vector3(9f, 0f, 9f), 0f, 0f, 0f);
                return said;
            });
        }
        Mine.HasControl = true;
    });

    // ---- Somebody else, and the hunter

    static readonly Dictionary<int, Moved> others = new Dictionary<int, Moved>();

    static void Join(int body)
    {
        var playing = (List<int>)typeof(Crew).GetField("playing", Hidden).GetValue(Crew.Now);
        if (!playing.Contains(body)) playing.Add(body);
    }

    static void Put(int body, DuctEnd end, int index, Vector3 place, float turn, float speed, float crouched = 1f)
    {
        Pose duct = DuctShape.In(end.Mouth, end.Kind, index % 2);
        var state = new BodyState { Place = duct.position + duct.rotation * place, Turn = duct.rotation.eulerAngles.y + turn, Crouched = crouched, Speed = duct.rotation * Quaternion.Euler(0f, turn, 0f) * Vector3.forward * speed };
        Crew.Now.Hear(999, body, new Moved { At = Time.unscaledTime, Scene = Crew.Now.gameObject.scene.buildIndex, Room = end.Room, Body = state, Him = new RoomSpot(-1, Vector3.zero) });
    }

    public static Task<string> Two(bool isTall) => Trial("two", 180f, async hands =>
    {
        const int body = 2;
        Join(body);
        Deal(Pairs(isTall)[0]);
        await hands.Step("he comes towards me and we pass", async () =>
        {
            await In(hands, End(0));
            await CrawlTo(hands, () => Place.x > 0.1f, 1);
            Mine.HasControl = false;
            float nearest = 9f, x = 2.8f, side = 0f, next = 2.8f;
            string seen = "";
            while (x > 0.2f)
            {
                x -= Time.deltaTime * 0.9f;
                // He makes room as his own computer would.
                Vector3 to = Place - new Vector3(x, 0f, DuctShape.Leg + side);
                side = Mathf.Clamp(side + (isTall && to.magnitude < 1.6f ? Vector3.Cross(Vector3.up, to.normalized).z * 1.2f * Time.deltaTime : 0f), -0.36f, 0.36f);
                bool isPast = x > DuctShape.Wide / 2f - 0.12f;
                Put(body, End(isPast ? 1 : 0), isPast ? 1 : 0, new Vector3(x, 0f, DuctShape.Leg + side), -90f, 0.9f, isTall ? 0f : 1f);
                Mine.Look(new Vector2(Mathf.DeltaAngle(Mine.transform.eulerAngles.y, D.Body.eulerAngles.y + 90f) * 0.2f, -4f - Mine.State.Up));
                Mine.Move(Vector2.up * 0.35f, false, false, Time.deltaTime);
                await hands.Frame();
                Player him = Crew.Now.Bodies[body];
                Vector3 at = D.Body.InverseTransformPoint(him.transform.position);
                nearest = Mathf.Min(nearest, (at - Place).magnitude);
                hands.Must(him.gameObject.activeSelf, $"he is not seen at {x:0.0}");
                if (x > next) continue;
                next -= 0.35f;
                seen += $" ({at.x:0.0} {at.z - DuctShape.Leg:0.00} / me {Place.x:0.0} {Place.z - DuctShape.Leg:0.00})";
                hands.Shoot($"he comes at {x:0.0}");
            }
            return $"nearest {nearest:0.00} m;{seen}";
        });
        Mine.HasControl = true;
    });

    // ---- The hunter

    static object Rules => typeof(Hunter).GetField("rules", Hidden).GetValue(Hunter.Now);

    static void PutHim(RoomSpot at)
    {
        typeof(HunterRules).GetMethod("Wander", Hidden).Invoke(Rules, null);
        Hunter.Now.State.At = at;
        foreach ((string name, object value) in new (string, object)[] { ("turnsTo", at.Turn), ("across", -1f), ("pause", 5f), ("untilGlance", 9f), ("calm", 0f) }) typeof(HunterRules).GetField(name, Hidden).SetValue(Rules, value);
        Hunter.Now.Daze(0f);
    }

    public static Task<string> Gone() => Trial("gone", 180f, async hands =>
    {
        Deal(Cupboards());
        await hands.Step("he saw me hide, and I go out through the back", async () =>
        {
            DuctEnd end = End(0);
            await GoTo(hands, end);
            await Push(hands, end);
            await CrawlTo(hands, () => Place.x > 0.4f, 1);
            Mine.HasControl = false;
            PutHim(NightHands.FreeAt(end.Room, end.Front.At + Quaternion.Euler(0f, end.Front.Turn, 0f) * Vector3.forward * 1.5f));
            Hunter.Now.Noise(end.Front, 6f);
            string said = "", last = "";
            float begun = NightHands.Clock, closest = 9f;
            while (NightHands.Clock - begun < 25f)
            {
                await hands.Frame();
                HunterState him = Hunter.Now.State;
                hands.Must(!Hunter.Now.HoldsMe, "he has me");
                if (him.At.Room == end.Room) closest = Mathf.Min(closest, (him.At.At - end.Mouth.position).magnitude);
                string mood = $"{him.Mood} after {him.Prey} in {NightHands.Name(him.At.Room)}";
                hands.Must(him.Prey != Crew.Now.Me, "he hunts me in the passage");
                if (mood == last) continue;
                last = mood;
                said += $"\n    {NightHands.Clock - begun:0.0}: {mood}";
            }
            return $"nearest to the back {closest:0.0} m{said}";
        });
    });

    public static Task<string> Stays() => Trial("stays", 180f, async hands =>
    {
        Deal(Cupboards());
        await hands.Step("he stays too long", async () =>
        {
            await In(hands, End(0));
            await CrawlTo(hands, () => Place.x > 1f, 1);
            var stays = (float[])typeof(Ducts).GetField("stays", Hidden).GetValue(D);
            stays[Crew.Now.Me] = Ducts.Longest - 1f;
            hands.Shoot("the candle burns");
            await hands.Wait(1.3f);
            hands.Shoot("it is out");
            hands.Must(!D.Tall.Flame.activeSelf, "the candle still burns");
            float begun = NightHands.Clock;
            await hands.Until("out of it", () => Mine.Crawls == null, 12f);
            return $"out after {NightHands.Clock - begun:0.0} s in {NightHands.Name(House.Now.Here)}, in the cupboard: {Hunter.Now.IsIn(Crew.Now.Me, End(0).Cupboard)}";
        });
    });
}
