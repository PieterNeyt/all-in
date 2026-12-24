// The rules of the small doors and of what changes when nobody looks, with two computers of which one is a moment behind.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

static class Rules
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    public static void Check(SmallRooms host, Action<bool, string> say)
    {
        Console.WriteLine("THE RULES");
        Player Body(float radius, float tall)
        {
            var body = new GameObject("Body").AddComponent<Player>();
            body.gameObject.AddComponent<CharacterController>();
            body.Physique = new Body { Radius = radius, Tall = tall };
            body.Eye = new GameObject("Eye").transform;
            body.Eye.SetParent(body.transform, false);
            body.Eye.localPosition = V(0f, tall - 0.2f, 0f);
            return body;
        }
        Player thin = Body(0.22f, 1.95f), wide = Body(0.34f, 1.6f);
        SmallRooms.Set = new NetStage { Bodies = new[] { thin, wide } };
        Post<SmallState, SmallAsk>.Set = SmallRooms.Set;
        void Call(object on, string name) => typeof(SmallRooms).GetMethod(name, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(on, null);
        host.IsHost = true;
        Call(host, "Awake");
        Call(host, "Start");
        void Pass(float seconds) { for (float t = 0f; t < seconds; t += Time.deltaTime) { Time.time += Time.deltaTime; host.Viewer.position = thin.Eye.position; host.Frame(); } }
        void Stand(Player who, SmallDoor door, float x, float z, float turn = 0f) { who.transform.SetPositionAndRotation(door.Way.TransformPoint(x, 0f, z), door.Way.rotation * Quaternion.Euler(0f, turn, 0f)); }
        bool IsOpen(int i) => (host.State.Open >> i & 1) != 0;

        for (int i = 0; i < host.Doors.Length; i++)
        {
            SmallDoor door = host.Doors[i];
            float inX = door.Name == "Library nook" ? 0.6f : 0f, deep = door.Name == "Library nook" ? 1.2f : 1f, front = door.Name == "Library nook" ? -1.2f : -1f;
            var wrong = new List<string>();
            void Must(bool isTrue, string what) { if (!isTrue) wrong.Add(what); }
            Stand(thin, door, inX, front);
            Stand(wide, door, inX, front - 0.7f);
            Pass(0.2f);
            Must(door.Contents.All(c => !c.activeSelf), "contents are off at first");
            host.Use(i);
            Must(IsOpen(i), "opens at once");
            Pass(0.1f);
            Must(door.Contents.All(c => c.activeSelf), "contents are on");
            Must(Physics.Ignored.Contains((door.Solid, thin.GetComponent<CharacterController>())), "the leaf lets through while it moves");
            Pass(2f);
            Stand(thin, door, inX, deep);
            Pass(0.1f);
            Must(host.PromptOf(i)[0] == '!', "one in and one out: a refusal");
            host.Use(i);
            Must(IsOpen(i), "one in and one out: stays open");
            Pass(20f);
            Must(IsOpen(i), "does not shut by itself with somebody in it");
            Stand(wide, door, inX, 0f);
            host.Use(i);
            Must(IsOpen(i), "stays open with somebody in the doorway");
            Stand(wide, door, inX + 0.3f, deep + 0.3f);
            host.Use(i);
            Must(!IsOpen(i), "both in: shuts");
            Pass(2f);
            Must(door.Contents.All(c => c.activeSelf), "contents stay on for who is inside");
            Must(!Physics.Ignored.Contains((door.Solid, wide.GetComponent<CharacterController>())), "shut it is solid");
            host.Use(i);
            Pass(2f);
            Must(IsOpen(i), "opens from the inside");
            // The other computer steps in while it falls shut.
            Stand(thin, door, inX, front);
            Stand(wide, door, inX, front - 0.6f);
            host.Use(i);
            Pass(0.2f);
            Stand(thin, door, inX, 0.05f);
            Pass(0.1f);
            Must(IsOpen(i), "opens again for who steps in");
            Stand(thin, door, inX, deep);
            Pass(1f);
            // Just past the leaf, a moment after it was shut on the screen of the host.
            Stand(thin, door, inX, front);
            host.Use(i);
            Pass(3f);
            Stand(thin, door, inX, deep);
            Pass(0.1f);
            Must(IsOpen(i), "one shut in and one out: opens by itself");
            Stand(thin, door, inX, -4f);
            Stand(wide, door, inX, -4.6f);
            Pass(6f);
            Must(!IsOpen(i) && door.Opened == 0f && door.Contents.All(c => !c.activeSelf), "shuts and goes dark behind them");
            // And when the room goes away while it is open.
            Stand(thin, door, inX, front);
            Pass(0.1f);
            host.Use(i);
            Pass(1f);
            thin.transform.position = wide.transform.position = V(0f, 900f, 0f);
            Pass(8f);
            Must(!IsOpen(i) && door.Opened == 0f, "shuts when the room is gone");
            say(wrong.Count == 0, door.Name + (wrong.Count == 0 ? ": opens, refuses, shuts and goes dark as it should" : ": NOT " + string.Join("; NOT ", wrong)));
        }

        Console.WriteLine("THE DISCOVERIES");
        int hum = Array.FindIndex(host.Doors, d => d.Hum != "");
        Stand(thin, host.Doors[hum], 0f, -1f); Stand(wide, host.Doors[hum], 0f, -1.5f); Pass(0.1f);
        bool hums = Mixer.Here.Humming == Time.time;
        Stand(thin, host.Doors[hum], 0f, 1f); Pass(0.1f);
        say(hums && Mixer.Here.Humming < Time.time, "the watches tick outside and hold their breath inside");
        // Everything that is seen changes only when both look away.
        for (int i = 0; i < host.Discoveries.Length; i++)
        {
            Discovery thing = host.Discoveries[i];
            Vector3 place = thing.Room.transform.TransformPoint(thing.At);
            void Look(Player who, Vector3 from, bool isAt) { who.transform.position = from; Vector3 way = place - who.Eye.position; who.Eye.rotation = Quaternion.LookRotation(isAt ? way : way * -1f); }
            Vector3 one = place + V(1.6f, -1.2f, 1.6f), two = place + V(-1.9f, -1.2f, 1.9f);
            if (thing.When == Happens.ByHand)
            {
                Handle[] at = thing.Room.GetComponentsInChildren<Handle>(true).Where(h => h.Number == host.Doors.Length + i).ToArray();
                string before = host.PromptOf(host.Doors.Length + i);
                host.Use(host.Doors.Length + i);
                Pass(1f);
                bool isAnswered = host.PromptOf(host.Doors.Length + i) != before || thing.Moved > 0f || thing.UntilAnswer > 0f;
                host.Use(host.Doors.Length + i);
                Pass(3f);
                say(at.Length == 1 && before != "" && isAnswered && (!thing.CanGoBack || thing.Moved == 0f), $"{thing.Name}: by hand, \"{before}\"");
                continue;
            }
            if (thing.Behind >= 0)
            {
                SmallDoor door = host.Doors[thing.Behind];
                bool wasBefore = thing.On.Any(o => o.activeSelf) || host.State.Times[i] > 1;
                say(host.State.Times[i] == 1 && thing.On.All(o => o.activeSelf) && thing.Off.All(o => !o.activeSelf), $"{thing.Name}: once, behind the door of {door.Name}, after somebody was inside");
                continue;
            }
            // The walk past the doors above may have done it already.
            thin.transform.position = wide.transform.position = V(0f, 900f, 0f); Pass(0.1f);
            host.State.Times[i] = 0; thing.IsSeen = false; Pass(1f);
            Look(thin, one, false); Look(wide, two, false); Pass(1f);
            bool isEarly = host.State.Times[i] > 0;
            Look(thin, one, true); Pass(1f);
            bool isWhileSeen = host.State.Times[i] > 0;
            Look(thin, one, false); Look(wide, two, true); Pass(1f);
            bool isWhileOther = host.State.Times[i] > 0;
            Look(wide, two, false); Pass(1f);
            say(!isEarly && !isWhileSeen && !isWhileOther && host.State.Times[i] == 1, $"{thing.Name}: only after it was seen and both looked away{(isEarly ? " EARLY" : "")}{(isWhileSeen ? " WHILE SEEN" : "")}{(isWhileOther ? " WHILE THE OTHER LOOKED" : "")}");
        }
        say(!Mixer.Heard.Contains(""), "no sound without a name");
        foreach (string sound in Mixer.Heard.Distinct().OrderBy(s => s)) if (!System.IO.Directory.GetFiles("Assets/Sounds", sound + "*.wav").Any()) say(false, "no sound " + sound);
    }
}
