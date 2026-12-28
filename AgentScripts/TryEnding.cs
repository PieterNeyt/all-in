using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

// The end at the front door, alone, with him in a room of choice when the fuse is lit: where he is every quarter of a second, what is heard, and pictures. AgentScripts/ending.sh runs it.
public static class TryEnding
{
    const string Backup = "Night kept before the trial";
    static Player Mine => NightHands.Mine;
    static HunterState Him => Hunter.Now.State;

    public static async Task<string> Run(int room, float seconds)
    {
        Directory.CreateDirectory("Temp/Shots");
        string log = $"Temp/Shots/ending_{room}.txt";
        File.WriteAllText(log, "");
        void Tell(string line) => File.AppendAllText(log, line + "\n");
        string key = (string)typeof(NightSave).GetField("Key", BindingFlags.Static | BindingFlags.NonPublic).GetRawConstantValue();
        if (!PlayerPrefs.HasKey(Backup)) PlayerPrefs.SetString(Backup, PlayerPrefs.GetString(key, ""));
        PlayerPrefs.Save();
        var hands = new NightHands($"Temp/Shots/ending_{room}_", seconds, Tell);
        try { await End(hands, room, Tell); }
        catch (Exception e) { Tell($"STOPPED: {e.Message}"); }
        finally
        {
            hands.LetGo();
            string words = PlayerPrefs.GetString(Backup);
            if (words == "") PlayerPrefs.DeleteKey(key);
            else PlayerPrefs.SetString(key, words);
            PlayerPrefs.DeleteKey(Backup);
            PlayerPrefs.Save();
        }
        return "\n" + File.ReadAllText(log);
    }

    static async Task End(NightHands hands, int room, Action<string> tell)
    {
        await hands.Until("the player to get up", () => NightHands.IsPlaying && Mine.HasControl, 40f);
        await hands.Wait(0.5f);
        Night.Now.Look(NightHands.State.KeyPlace);
        Night.Now.TakeKey();
        await hands.Until("the key", () => NightHands.State.HasKey, 2f);
        await hands.Wait(0.3f);
        House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
        await hands.Until("the clock to run", () => NightHands.State.Phase == NightPhase.Out, 30f);
        await hands.Until("him", () => Him.Mood != HunterMood.Away, 2f);
        Hunter.Now.Daze(1000f);

        var door = UnityEngine.Object.FindAnyObjectByType<GreatDoor>();
        Vector3 at = House.Now.Rooms[NightRing.Hall].transform.InverseTransformPoint(door.transform.position);
        House.Now.Bring(NightHands.FreeAt(NightRing.Hall, at + Vector3.forward * 2.5f));
        Bags.Now.Give(NightHands.Me, Good.Dynamite);
        await hands.Wait(0.6f);
        int slot = NightHands.Mines.Find(t => t.What == Good.Dynamite).Slot;
        if (Bags.Now.State.Chosen[NightHands.Me] != slot) await hands.Push(Do.Slot1 + slot);
        await hands.Wait(0.8f);
        NightHands.State.Opened |= 1 << room;
        Him.At = NightHands.FreeAt(room, House.Now.Ground(room).Ports[House.Ports(room) - 1] - House.Now.Ground(room).PortsOut[House.Ports(room) - 1] * 1.5f);
        NightHands.State.Left = 170f;
        Hunter.Now.Daze(0f);
        door.Use(Mine);
        await hands.Until("the fuse", () => door.State.Left >= 0f, 1f);

        float t = -5f, told = -10f, open = -1f;
        bool isBack = false;
        var pictures = new Queue<(float at, string name)>(new[] { (-3f, "burns"), (-1f, "there"), (-0.4f, "runs"), (0.1f, "bang"), (0.8f, "after"), (1.7f, "behind"), (2.3f, "close") });
        var heard = new HashSet<int>();
        while (!door.State.IsOver && Him.Mood != HunterMood.Drags && t < 15f)
        {
            await hands.Frame();
            if (door.State.IsOpen && open < 0f) open = Time.time;
            t = door.State.IsOpen ? Time.time - open : -door.State.Left;
            bool isDrawn = Hunter.Now.Look.gameObject.activeSelf;
            Vector3 him = Hunter.Now.Look.transform.position;
            float far = Vector3.Distance(him, Mine.transform.position), z = door.transform.InverseTransformPoint(Mine.transform.position).z;
            // Back from it, with the eyes on where he comes from; then out, and one look over the shoulder for every picture.
            bool isPicture = pictures.Count > 0 && t >= pictures.Peek().at;
            Vector3 looks = isDrawn && Him.At.Room == NightRing.Hall ? him + Vector3.up * 1.6f : door.transform.TransformPoint(0f, 4f, 20f);
            if (t > 0.5f && !isPicture && !isBack)
            {
                NightHands.LookAt(door.transform.TransformPoint(0f, 1.6f, -8f));
                Mine.Move(Vector2.up, true, false, Time.deltaTime);
            }
            else
            {
                NightHands.LookAt(looks);
                if (t < 0f) Mine.Move(z < 6f ? Vector2.up * 0.7f : Vector2.zero, false, false, Time.deltaTime);
                if (isPicture && isBack) hands.Shoot(pictures.Dequeue().name);
                isBack = isPicture && !isBack;
            }
            foreach (AudioSource one in UnityEngine.Object.FindObjectsByType<AudioSource>())
                if (one.isPlaying && one.clip != null && (one.clip.name.StartsWith("Demon screams") || one.name == "Scream of the hour") && heard.Add(one.GetHashCode() ^ one.clip.name.GetHashCode()))
                    tell($"   {t:0.00} heard: {one.clip.name} ({one.name}), volume {one.volume:0.00}, whole up to {one.minDistance:0} m, {Vector3.Distance(one.transform.position, Mine.Eye.position):0} m away");
            if (t - told < 0.25f) continue;
            told = t;
            tell($"{t,5:0.0} s: he {Him.Mood} in {NightHands.Name(Him.At.Room)} at {Him.At.At:0.0}, {(isDrawn ? $"drawn {far:0.0} m away, {Vector3.Distance(him, House.Now.World(Him.At)):0.0} m behind his place" : "not drawn")}; me {z:0.0} m from the door");
        }
        tell(door.State.IsOver ? $"OUT {t:0.0} s after the bang" : Him.Mood == HunterMood.Drags ? $"TAKEN {t:0.0} s after the bang" : "NOTHING within 15 s");
    }
}
