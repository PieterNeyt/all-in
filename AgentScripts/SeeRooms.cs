using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

// Pictures of the rooms in the scene Night with the camera of the game: from every door, and from the free floor in the middle to four sides. Temp/Shots/010-<room>-<place>.png.
// It tells too which loot, hiding place or door cannot be walked to. bash AgentScripts/trial.sh Night SeeRooms SeeRooms.Run '["Ballroom,Armoury",true]' 900
public static class SeeRooms
{
    const float Eyes = 1.6f, FromDoor = 1.4f, Arm = TouchRules.Far;

    public static async Task<string> Run(string names, bool isSeen)
    {
        for (float t = Time.realtimeSinceStartup + 60f; !(NightHands.IsPlaying && Crew.Now.Mine.HasControl) && Time.realtimeSinceStartup < t;) await Awaitable.NextFrameAsync();
        Hunter.Now.enabled = false;
        AudioListener.volume = 0f;
        foreach (Locks.Kind kind in Locks.All) Night.Now.Unlock(kind.Room);
        Player mine = Crew.Now.Mine;
        Camera view = Crew.Now.View;
        mine.HasControl = false;
        view.transform.localPosition = Vector3.up * (Eyes - mine.EyeHeight);
        var picture = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
        var copy = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        view.targetTexture = picture;
        var said = new StringBuilder("\n");
        async Task Take(RoomSpot at, string name)
        {
            House.Now.Bring(at);
            await Awaitable.WaitForSecondsAsync(2f);
            await Awaitable.EndOfFrameAsync();
            RenderTexture.active = picture;
            copy.ReadPixels(new Rect(0f, 0f, 1280f, 720f), 0, 0);
            RenderTexture.active = null;
            File.WriteAllBytes($"Temp/Shots/010-{name}.png", copy.EncodeToPNG());
        }
        foreach (string name in names.Split(','))
        {
            Night.Now.State.Left = Night.Length;
            int room = NightRooms.NumberOf(name);
            Room here = House.Now.Rooms[room];
            string file = name.ToLowerInvariant().Replace(' ', '-');
            try
            {
                for (int port = 0; isSeen && port < here.Ports.Length; port++)
                {
                    RoomSpot door = House.Now.PortOf(room, port);
                    await Take(new RoomSpot(room, door.At - Quaternion.Euler(0f, door.Turn, 0f) * Vector3.forward * FromDoor, door.Turn + 180f), $"{file}-door{port}");
                }
                NpcGround ground = House.Now.Ground(room);
                Bounds bounds = here.Bounds;
                // In both halves of its long side, each looks two ways.
                bool isLong = bounds.size.z > bounds.size.x;
                for (int half = 0; isSeen && half < 2; half++)
                {
                    float off = (half * 2 - 1) * 0.2f;
                    var middle = new Vector3(bounds.center.x + (isLong ? 0f : off * bounds.size.x), 0f, bounds.center.z + (isLong ? off * bounds.size.z : 0f));
                    Vector3 stand = Vector3.zero;
                    bool isFound = false;
                    for (float far = 0f; far < 6f && !isFound; far += 0.4f)
                        for (int i = 0; i < 16 && !isFound; i++) isFound = ground.Stands(middle + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * far, 0.35f, out stand);
                    if (!isFound) { said.AppendLine($"  {name}: no floor in half {half}"); continue; }
                    for (int k = 0; k < 2; k++) await Take(new RoomSpot(room, stand, (isLong ? 45f : 135f) + k * 180f - half * 90f), $"{file}-mid{half}{k}");
                }
                Transform root = here.transform;
                House.Now.Bring(House.Now.PortOf(room, 0));
                await Awaitable.WaitForSecondsAsync(0.5f);
                Physics.SyncTransforms();
                Vector3 Inside(int port) => ground.Ports[port] - ground.PortsOut[port] * NpcMap.Inside;
                var way = new List<Vector3>();
                for (int port = 1; port < ground.Ports.Length; port++) if (!ground.Route(Inside(0), Inside(port), way)) said.AppendLine($"  WRONG {name}: no way from door 0 to {port}");
                // A person on the way from door to door: nothing solid may stand in him, and the floor has to be under his feet.
                for (int port = 1; port < ground.Ports.Length; port++)
                {
                    way.Clear();
                    if (!ground.Route(Inside(0), Inside(port), way)) continue;
                    var hits = new HashSet<string>();
                    Vector3 last = Inside(0);
                    foreach (Vector3 next in way)
                    {
                        for (float t = 0f; t < 1f; t += 0.2f / Mathf.Max(0.2f, Vector3.Distance(last, next)))
                        {
                            Vector3 foot = root.TransformPoint(Vector3.Lerp(last, next, t));
                            foreach (Collider solid in Physics.OverlapCapsule(foot + Vector3.up * 0.75f, foot + Vector3.up * 1.5f, 0.22f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                                if (solid.GetComponentInParent<Player>() == null) hits.Add($"{solid.name} at {root.InverseTransformPoint(foot):0.0}");
                            if (!Physics.Raycast(foot + Vector3.up * 0.7f, Vector3.down, out RaycastHit under, 1.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) hits.Add($"no floor at {root.InverseTransformPoint(foot):0.0}");
                        }
                        last = next;
                    }
                    if (hits.Count > 0) said.AppendLine($"  LOOK {name}: on the way to door {port}: {string.Join(", ", hits.Take(6))}");
                }
                // Where somebody can stand, he has to be able to leave: else the demon is stuck there.
                int stands = 0, stuck = 0;
                Vector3 where = Vector3.zero;
                for (float x = bounds.min.x; x < bounds.max.x; x += 0.3f)
                    for (float z = bounds.min.z; z < bounds.max.z; z += 0.3f)
                    {
                        if (!ground.Stands(new Vector3(x, 0f, z), 0.3f, out Vector3 floor)) continue;
                        stands++;
                        if (ground.Route(floor, Inside(0), way)) continue;
                        stuck++;
                        where = floor;
                    }
                if (stuck > 0) said.AppendLine($"  LOOK {name}: no way out from {stuck} of {stands} places, one at {where:0.0}");
                bool Reaches(Vector3 at)
                {
                    for (float far = 0f; far <= Arm; far += 0.25f)
                        for (int i = 0; i < 64; i++)
                            if (ground.Stands(at + Quaternion.Euler(0f, i * 22.5f, 0f) * Vector3.forward * far + Vector3.down * (i / 16 * 0.6f), 0.25f, out Vector3 floor) && at.y - floor.y is < TouchRules.Above and > -TouchRules.Below && ground.Route(Inside(0), floor, way)) return true;
                    return false;
                }
                Stash[] loot = here.GetComponentsInChildren<Stash>(true);
                foreach (Stash stash in loot) if (!Reaches(root.InverseTransformPoint(stash.transform.position))) said.AppendLine($"  WRONG {name}: nobody reaches loot {stash.Number} at {root.InverseTransformPoint(stash.transform.position)}");
                HidePlace[] hides = here.GetComponentsInChildren<HidePlace>(true);
                foreach (HidePlace hide in hides) if (!Reaches(root.InverseTransformPoint(hide.transform.position))) said.AppendLine($"  WRONG {name}: nobody reaches {hide.Kind} at {root.InverseTransformPoint(hide.transform.position)}");
                foreach (DuctEnd end in here.GetComponentsInChildren<DuctEnd>(true))
                    if (!Reaches(root.InverseTransformPoint(end.transform.position))) said.AppendLine($"  WRONG {name}: nobody reaches the secret way at {root.InverseTransformPoint(end.transform.position)}");
                said.AppendLine($"{room} {name}: {loot.Length} loot, {hides.Length} hides, {here.GetComponentsInChildren<Hook>(true).Length} hooks, {here.GetComponentsInChildren<DuctEnd>(true).Length} secret ways, {here.Ports.Length} doors");
            }
            catch (Exception e) { said.AppendLine($"WRONG {room} {name}: {e.Message} {e.StackTrace?.Split('\n')[0]}"); }
        }
        view.targetTexture = null;
        return said.ToString();
    }
}
