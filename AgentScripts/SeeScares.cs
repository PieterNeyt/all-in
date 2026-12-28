using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Reflection;
using UnityEngine;

// Every way he frightens whoever he has, at every stage, from the eyes of the victim: 4 pictures of each in Temp/Shots/scare_*.png and what was measured in Temp/Shots/scares.txt.
// bash AgentScripts/trial.sh Night SeeScares SeeScares.Run "[280]" 300
public static class SeeScares
{
    const string Log = "Temp/Shots/scares.txt", Backup = "Night kept before the trial";
    const int Rate = 60;
    // Looks of Night at half past eight, half past ten, half past eleven and midnight, by ScareStage.
    static readonly float[] dangers = { 0.125f, 0.315f, 0.62f, 1f };

    static DemonLook Him => Hunter.Now.Look;
    static Camera View => Crew.Now.View;
    static void Tell(string line) => File.AppendAllText(Log, line + "\n");
    static string SaveKey => (string)typeof(NightSave).GetField("Key", BindingFlags.Static | BindingFlags.NonPublic).GetRawConstantValue();

    static float nearest, nearestAt, wrist, fastest, clock;
    static string nearestPart;
    static bool isMeasuring;
    static Vector3 headWas;
    static readonly List<Vector3> points = new List<Vector3>();

    public static async Task<string> Run(float seconds)
    {
        Directory.CreateDirectory("Temp/Shots");
        foreach (string old in Directory.GetFiles("Temp/Shots", "scare_*.png")) File.Delete(old);
        File.WriteAllText(Log, "");
        if (!PlayerPrefs.HasKey(Backup)) PlayerPrefs.SetString(Backup, PlayerPrefs.GetString(SaveKey, ""));
        PlayerPrefs.Save();
        float loud = AudioListener.volume;
        AudioListener.volume = 0f;
        var hands = new NightHands("Temp/Shots/scare_step_", seconds, Tell);
        var unseen = new List<Renderer>();
        Application.onBeforeRender += Measure;
        try
        {
            await hands.Step("begin", async () =>
            {
                await hands.Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 40f);
                Application.runInBackground = true;
                Hunter.Now.enabled = false;
                Night.Now.State.HasKey = true;
                House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
                await hands.Until("the night", () => Night.Now.State.Phase == NightPhase.Out, 20f);
                NightHands.Mine.HasControl = false;
                float free = LookFar();
                foreach (Renderer part in NightHands.Mine.GetComponentsInChildren<Renderer>(true).Concat(Crew.Now.Bodies[NightHands.Me].GetComponentsInChildren<Renderer>(true)).Distinct())
                    if (!part.forceRenderingOff) unseen.Add(part);
                foreach (Renderer part in unseen) part.forceRenderingOff = true;
                hands.Must(Settings.JumpScares.IsOn && !Settings.CalmCamera.IsOn && !Settings.FewFlashes.IsOn, "the settings of this player make the scare tamer");
                return $"{free:0.0} m free ahead, near plane {View.nearClipPlane:0.000}";
            });
            await hands.Step("never twice in a row", () =>
            {
                foreach (float danger in dangers)
                {
                    ScareAct before = null;
                    var seen = new HashSet<ScareAct>();
                    for (int i = 0; i < 12; i++)
                    {
                        ScareAct act = ScareAct.Next(danger);
                        hands.Must(act != before, $"{act.Name} twice");
                        seen.Add(before = act);
                    }
                    hands.Must(seen.Count == ScareAct.Of(ScareAct.StageOf(danger)).Length, $"only {seen.Count} at {danger}");
                }
                return Task.FromResult(string.Join(", ", dangers.Select(d => $"{ScareAct.StageOf(d)} {ScareAct.Of(ScareAct.StageOf(d)).Length}")));
            });
            foreach (float danger in dangers)
                foreach (ScareAct act in ScareAct.Of(ScareAct.StageOf(danger)))
                    await hands.Step($"{act.Stage}, {act.Name}", () => See(hands, danger, act));
        }
        catch (TimeoutException) { Tell("STOPPED: not everything was seen"); }
        catch (Exception e) { Tell("STOPPED " + e); }
        finally
        {
            Application.onBeforeRender -= Measure;
            foreach (Renderer part in unseen) if (part != null) part.forceRenderingOff = false;
            (Time.captureDeltaTime, AudioListener.volume) = (0f, loud);
            hands.LetGo();
            string words = PlayerPrefs.GetString(Backup);
            if (words == "") PlayerPrefs.DeleteKey(SaveKey);
            else PlayerPrefs.SetString(SaveKey, words);
            PlayerPrefs.DeleteKey(Backup);
            PlayerPrefs.Save();
        }
        Tell(hands.Wrongs == 0 ? "NO ERRORS" : $"{hands.Wrongs} WRONG");
        return "\n" + File.ReadAllText(Log);
    }

    // To the side with the most room.
    static float LookFar()
    {
        float best = 0f, turn = 0f;
        for (int i = 0; i < 32; i++)
        {
            float free = Physics.Raycast(View.transform.position, Quaternion.Euler(0f, i * 11.25f, 0f) * Vector3.forward, out RaycastHit hit, 20f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? hit.distance : 20f;
            if (free > best) (best, turn) = (free, i * 11.25f);
        }
        NightHands.Mine.Place(NightHands.Mine.transform.position, turn, 0f);
        return best;
    }

    static async Task<string> See(NightHands hands, float danger, ScareAct act)
    {
        Night.Now.State.Left = Night.Length - 5f;
        Transform me = NightHands.Mine.transform;
        // A little beside the middle of the view, as when somebody runs.
        Vector3 way = Quaternion.Euler(0f, 25f, 0f) * me.forward;
        Him.gameObject.SetActive(false);
        Him.transform.SetPositionAndRotation(me.position + way * 0.95f, Quaternion.LookRotation(-way));
        Him.Forget();
        Him.Become(danger);
        Him.gameObject.SetActive(true);
        Him.Move(Vector3.zero, View.transform.position, HunterMood.Hunts);
        await hands.Frame();
        Time.captureDeltaTime = 1f / Rate;
        bool isOver = false;
        (nearest, nearestPart, wrist, fastest, clock, headWas) = (float.PositiveInfinity, "", 0f, 0f, 0f, Vector3.zero);
        try
        {
            Him.Scare(View, () => isOver = true, act);
            isMeasuring = true;
            var moments = new Queue<float>(new[] { act.Main * 0.5f, act.Main - 0.06f, act.Main + 0.2f, 1.58f }.OrderBy(t => t));
            for (int frame = 1; !isOver && frame < Rate * 3; frame++)
            {
                if (moments.Count > 0 && frame >= moments.Peek() * Rate) ScreenCapture.CaptureScreenshot($"Temp/Shots/scare_{(int)act.Stage}_{act.Name.Replace(' ', '_')}_{Mathf.RoundToInt(moments.Dequeue() * 100f):000}.png");
                await hands.Frame();
            }
        }
        finally
        {
            isMeasuring = false;
            for (int i = 0; i < 3; i++) await hands.Frame();
            Time.captureDeltaTime = 0f;
            Him.gameObject.SetActive(false);
        }
        hands.Must(isOver, "it never ended");
        hands.Must(Mathf.Abs(clock - DemonScare.Length) < 0.05f, $"it took {clock:0.00} s");
        hands.Must(nearest > View.nearClipPlane, $"{nearestPart} goes through the lens at {nearestAt:0.00} s");
        hands.Must(wrist < 61f, "a wrist bends too far");
        return $"nearest {nearest:0.000} m ({nearestPart} at {nearestAt:0.00} s), wrist {wrist:0} degrees, head {fastest:0.0} m/s";
    }

    // After everything has moved, as it will be drawn. Until his picture is black.
    static void Measure()
    {
        if (!isMeasuring || !Him.IsScaring) return;
        clock += Time.deltaTime;
        if (clock > 1.75f) return;
        Transform eye = View.transform;
        float up = Mathf.Tan(View.fieldOfView * Mathf.Deg2Rad / 2f), across = up * View.aspect;
        foreach (MeshFilter filter in Him.GetComponentsInChildren<MeshFilter>())
        {
            if (filter == Him.Splash.Filter || filter.gameObject == Him.Shade.gameObject || !filter.GetComponent<MeshRenderer>().enabled) continue;
            if (!filter.sharedMesh.isReadable) throw new Exception($"{filter.name} cannot be read");
            filter.sharedMesh.GetVertices(points);
            Matrix4x4 to = eye.worldToLocalMatrix * filter.transform.localToWorldMatrix;
            foreach (Vector3 point in points)
            {
                Vector3 at = to.MultiplyPoint3x4(point);
                // In the picture, or just behind the lens.
                if (at.z < -0.15f || at.z >= nearest || Mathf.Abs(at.x) > Mathf.Max(0.1f, at.z * across) || Mathf.Abs(at.y) > Mathf.Max(0.06f, at.z * up)) continue;
                (nearest, nearestPart, nearestAt) = (at.z, filter.name, clock);
            }
        }
        foreach (Walker.Limb arm in Him.Walker.Arms) wrist = Mathf.Max(wrist, Vector3.Angle(arm.Lower.up, arm.End.up));
        if (headWas != Vector3.zero) fastest = Mathf.Max(fastest, (Him.Walker.Head.position - headWas).magnitude / Time.deltaTime);
        headWas = Him.Walker.Head.position;
    }
}
