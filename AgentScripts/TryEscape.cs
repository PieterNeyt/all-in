using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

// Plays the way out alone, from the dark hall of frames until the van leaves for Home. The computer plays the other body.
// bash AgentScripts/trial.sh Escape TryEscape TryEscape.Run "" 240
public static class TryEscape
{
    const float Longest = 215f, Reach = 2.2f;

    static readonly StringBuilder log = new StringBuilder();
    static readonly Dictionary<string, int> errors = new Dictionary<string, int>();
    static EscapeGame game;
    static Escape story;
    static EscapeShow show;
    static ComputerBody computer;
    static Player me, other;
    static int mine, shots, said;
    static float begun;
    static Vector3? look, walk;
    static bool isRunning;

    static EscapeState Now => game.State;
    static float Clock => Time.realtimeSinceStartup - begun;

    static void Tell(string words) => log.AppendLine($"{Clock,6:0.0} s  {words}");

    static void Hear(string words, string stack, LogType type)
    {
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Assert) return;
        string from = stack.Split('\n').FirstOrDefault(l => l.Contains("Assets/")) ?? "";
        string key = words.Split('\n')[0] + "  " + from.Trim();
        errors.TryGetValue(key, out int count);
        errors[key] = count + 1;
        if (count == 0) Tell("ERROR " + key);
    }

    // One frame: the body of the player walks or stands, and looks where it should.
    static async Task Step()
    {
        await Task.Yield();
        if (game == null || me == null || Passage.IsShut) return;
        if (story.State.Spoken != said)
        {
            said = story.State.Spoken;
            Lines.Entry line = Lines.All[story.State.Line];
            if (said > 0) Tell($"\"{line.Say(story.State.Variant).Text}\" ({line.Who})");
        }
        if (Now.Passing == mine || Time.deltaTime <= 0f) return;
        Vector3 off = walk is Vector3 to ? Flat(to - me.transform.position) : Vector3.zero;
        Vector3 way = walk != null ? off : look is Vector3 at ? at - me.Eye.position : Vector3.zero;
        Vector2 turn = Vector2.zero;
        if (Flat(way).sqrMagnitude > 0.0001f)
        {
            float up = walk != null ? 0f : Mathf.Atan2(way.y, Flat(way).magnitude) * Mathf.Rad2Deg;
            turn = new Vector2(Mathf.DeltaAngle(me.transform.eulerAngles.y, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg), up - me.State.Up) * (1f - Mathf.Exp(-12f * Time.deltaTime));
        }
        if (Now.Seats[mine] >= 0)
        {
            game.SeatOf(mine, Now.Seats[mine]).Look(turn);
            return;
        }
        me.Look(turn);
        Vector3 steer = me.transform.InverseTransformDirection(off.normalized);
        me.Move(walk != null ? new Vector2(steer.x, steer.z) : Vector2.zero, isRunning, false, Time.deltaTime);
    }

    static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);

    static async Task Wait(float seconds)
    {
        for (float t = Clock + seconds; Clock < t && Clock < Longest;) await Step();
    }

    static async Task<bool> Until(string what, Func<bool> isSo, float most)
    {
        float from = Clock;
        while (!isSo())
        {
            if (Clock - from > most || Clock > Longest)
            {
                Tell($"HUNG on: {what}. After {Clock - from:0.0} s{(Clock > Longest ? ", no time left" : "")}.\n{State()}");
                return false;
            }
            await Step();
        }
        Tell($"{what} (after {Clock - from:0.0} s)");
        return true;
    }

    static string State()
    {
        string scene = SceneManager.GetActiveScene().name;
        if (game == null) return $"          scene {scene}, dark {Passage.IsShut}";
        // Short lines: trial.sh cuts them at 300.
        return $"          scene {scene}, dark {Passage.IsShut}, time scale {Time.timeScale}, step {Now.Step}, holder {Now.Holder}, photo {Now.Photo}, bolts {string.Join(" ", Now.Bolts)}, passing {Now.Passing}, out {string.Join(" ", Now.IsOut)}\n"
            + $"          grips {string.Join(" ", Now.Grips)}, wheel {Now.Wheel:0.00}, gate {Now.Gate:0.00}, waves {string.Join(" ", Now.Waves)}, host waves {Now.HostWave}, host shown {Now.IsHostShown}, seats {string.Join(" ", Now.Seats)}\n"
            + $"          me {me.Who} at {Place(me.transform.position)}, control {me.HasControl}\n"
            + $"          {other.Who} at {Place(other.transform.position)}, does {game.Rules.For(1 - mine)}, is the computer {ComputerBody.IsHere}, partner on {NetStage.Now.Partner.enabled}\n"
            + $"          story step {story.State.Step}, host here {story.State.IsHostHere} at {Place(story.State.HostAt)}, spoken {story.State.Spoken}, quiet {story.IsQuiet}";
    }

    static Transform Wing => game.Inside.parent;
    static Transform Castle => game.Landing.parent;
    static Vector3 InWing(float x, float z) => Wing.TransformPoint(x, 0f, z);
    static Vector3 InYard(float x, float z) => Castle.TransformPoint(x, 0f, z);

    // Seen from the wing, and from the castle: the numbers of EscapeSetup.
    static string Place(Vector3 at) => $"wing {Wing.InverseTransformPoint(at).ToString("0.0")} castle {Castle.InverseTransformPoint(at).ToString("0.0")}";

    static bool IsWalking => game != null && me != null && !Passage.IsShut && Now.Passing != mine && Now.Seats[mine] < 0;

    // As the player sees it, with the words on the screen when they can walk.
    static async Task Shot(string what)
    {
        string words = "";
        bool had = false, isWalking = IsWalking;
        if (isWalking)
        {
            (had, me.HasControl) = (me.HasControl, true);
            await Step();
            await Step();
            words = me.Hint.text;
        }
        ScreenCapture.CaptureScreenshot($"Temp/Shots/escape_{shots:00}.png");
        Tell($"picture escape_{shots++:00}: {what}{(words == "" ? "" : $", it says '{words}'")}");
        await Step();
        await Step();
        if (isWalking && IsWalking) me.HasControl = had;
    }

    static async Task Go(bool isFast, params Vector3[] points)
    {
        isRunning = isFast;
        foreach (Vector3 to in points)
        {
            walk = to;
            float until = Clock + Flat(to - me.transform.position).magnitude / 2f + 4f;
            while (Flat(to - me.transform.position).magnitude > 0.25f && Clock < until && Clock < Longest) await Step();
            Vector3 left = Flat(to - me.transform.position);
            if (left.magnitude <= 0.25f) continue;
            bool isHit = Physics.SphereCast(me.transform.position + Vector3.up * 0.8f, 0.25f, left.normalized, out RaycastHit hit, left.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            Tell($"BLOCKED on the way to {Place(to)}, at {Place(me.transform.position)}, by {(isHit ? hit.collider.name : "something unseen")}. Put there by hand.");
            me.Place(to, me.transform.eulerAngles.y, 0f);
        }
        walk = null;
    }

    static EscapeSpot Spot(EscapeWish what, int which) => Object.FindObjectsByType<EscapeSpot>(FindObjectsInactive.Include)
        .Where(s => s.What == what && s.Which == which).OrderBy(s => (s.transform.position - me.transform.position).sqrMagnitude).First();

    // The same ray as Player.Touch: what cannot be reached here cannot be reached by a player.
    static async Task<bool> CanTouch(string what, EscapeSpot spot)
    {
        look = spot.GetComponent<Collider>().bounds.center;
        string why = "";
        for (float t = Clock + 4f; Clock < t;)
        {
            await Step();
            if (!Physics.Raycast(me.Eye.position, me.Eye.forward, out RaycastHit hit, Reach, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) why = "nothing within reach";
            else if (!ReferenceEquals(hit.collider.GetComponentInParent<IUsable>(), spot)) why = "the ray hits " + hit.collider.name;
            else if (hit.collider.bounds.min.y - me.transform.position.y > me.Physique.High) why = "too high";
            else if (spot.Prompt == "") why = "it has no words";
            else
            {
                Tell($"reaches {what}: '{spot.Prompt}'");
                return true;
            }
        }
        Tell($"CANNOT TOUCH {what}: {why}. Asked by the rules instead.\n{State()}");
        return false;
    }

    // Goes on with the next step when one hangs, so that the rest is tried too.
    static async Task Skip(EscapeStep to)
    {
        Tell($"jumps to {to}");
        typeof(Escape).GetMethod("Jump", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(story, new object[] { to });
        await Wait(1f);
    }

    public static async Task<string> Run()
    {
        log.Clear();
        errors.Clear();
        (game, look, walk, shots, said, begun) = (null, null, null, 0, 0, Time.realtimeSinceStartup);
        System.IO.Directory.CreateDirectory("Temp/Shots");
        Application.logMessageReceived += Hear;
        try
        {
            await Play();
        }
        catch (Exception problem)
        {
            Tell($"THE SCRIPT BROKE: {problem}");
        }
        finally
        {
            Application.logMessageReceived -= Hear;
        }
        foreach (KeyValuePair<string, int> error in errors) log.AppendLine($"{error.Value} x {error.Key}");
        log.AppendLine($"{errors.Count} kinds of errors, {Clock:0} s, in {SceneManager.GetActiveScene().name}");
        return log.ToString();
    }

    static async Task Play()
    {
        if (!await Until("the scene is there", () => Object.FindAnyObjectByType<EscapeGame>() != null && NetStage.Now != null, 15f)) return;
        (game, story, show, computer) = (Object.FindAnyObjectByType<EscapeGame>(), Object.FindAnyObjectByType<Escape>(), Object.FindAnyObjectByType<EscapeShow>(), Object.FindAnyObjectByType<ComputerBody>());
        (me, other) = (NetStage.Now.Me, NetStage.Now.Other);
        mine = Array.IndexOf(NetStage.Now.Bodies, me);
        if (!await Until("the eyes are open and the player can walk", () => me.HasControl && !Passage.IsShut, 25f)) return;
        Tell($"plays {me.Who}, the other is {other.Who}, played by the computer: {ComputerBody.IsHere}");
        // This script walks, not the mouse.
        me.HasControl = false;

        await Frames();
        if (Now.Step == EscapeStep.Frames) await Bolts();
        if (Now.Step == EscapeStep.Frames) await Skip(EscapeStep.LastDoor);
        await PastHim();
        if (Now.Step == EscapeStep.LastDoor) await Skip(EscapeStep.Yard);
        await Gate();
        await Wave();
        await Leave();
    }

    static async Task Frames()
    {
        EscapeSpot camera = Spot(EscapeWish.TakeCamera, -1);
        look = camera.transform.position;
        int flashes = Now.Flashes;
        await Until("the camera on the floor flashes by itself", () => Now.Flashes > flashes, 14f);
        await Shot("the hall of frames in the flash");
        await Go(false, InWing(10.75f, 9.95f));
        if (await CanTouch("the camera", camera))
        {
            await Shot("the camera on the floor");
            camera.Use(me);
        }
        else game.Wish(EscapeWish.TakeCamera);
        await Until("has the camera", () => Now.Holder == mine, 2f);
        for (int photo = 1; photo < EscapeRules.Photos; photo++)
        {
            int wanted = photo;
            // The keys 1 and 2 only do this.
            game.Wish(EscapeWish.Browse, 1);
            if (!await Until($"photo {photo}", () => Now.Photo == wanted, 2f)) break;
            await Wait(0.7f);
            if (photo == 3 || photo == EscapeRules.Photos - 1) await Shot(photo == 3 ? "the photo of the wheel" : "the last photo");
        }
        if (!Now.HasSeenLast) Tell("THE LAST PHOTO does not count as seen");
        await Go(false, InWing(9.6f, 9.95f));
        look = game.Camera.Pip.position;
        await Wait(1f);
        // It has to load between two flashes.
        await Until("Pip in the painting is on a photo", () =>
        {
            if (!Now.HasShotPip) game.Camera.Press(me.Eye);
            return Now.HasShotPip;
        }, 7f);
        await Shot("Pip in the flash");
        await Wait(0.8f);
        await Shot("his photo");
    }

    static async Task Bolts()
    {
        int own = game.Rules.CanSlide(mine, EscapeRules.HighBolt) ? EscapeRules.HighBolt : EscapeRules.LowBolt, his = 1 - own;
        await Go(false, computer.Bolts[own].position);
        Tell($"the bolt of the other says '{game.PromptFor(Spot(EscapeWish.Slide, his))}'");
        EscapeSpot bolt = Spot(EscapeWish.Slide, own);
        if (await CanTouch("the bolt", bolt))
        {
            await Shot("the bolt");
            bolt.Use(me);
        }
        else game.Wish(EscapeWish.Slide, own);
        await Until("the own bolt is open", () => Now.Bolts[own], 2f);
        look = show.Bolts[his].position;
        if (!await Until("the computer slides the other bolt", () => Now.Step == EscapeStep.LastDoor, 25f)) return;
        await Wait(1.2f);
        await Shot("the door opens");
    }

    static async Task PastHim()
    {
        await Go(false, InWing(2.7f, 10.5f), InWing(0.1f, 10.5f), InWing(-0.35f, 3f), game.Inside.position);
        look = story.BroPlace.position + Vector3.up * 1.2f;
        if (other.Who == Speaker.Nerd) await Until("the nerd speaks to him", () => story.State.Spoken > 0, 20f);
        else await Wait(2f);
        await Shot("he who holds the door");
        EscapeSpot past = Spot(EscapeWish.Pass, 0);
        bool isReached = await CanTouch("the way past him", past);
        // With the keys of the player, to see whether they come back.
        me.HasControl = true;
        if (isReached) past.Use(me);
        else game.Wish(EscapeWish.Pass);
        await Until("squeezes past", () => Now.Passing == mine, 1f);
        await Wait(1.6f);
        if (me.HasControl) Tell("STILL HAS CONTROL while squeezing past");
        await Shot("beside him");
        if (!await Until("is outside", () => Now.IsOut[mine] && Now.Passing < 0, 6f)) return;
        await Wait(0.3f);
        if (!me.HasControl) Tell("NO CONTROL after squeezing past");
        me.HasControl = false;
        if (me.Physique.IsStrong) Tell("the sandwich is only for the nerd, not tried");
        else
        {
            await Go(false, InWing(-0.55f, -1.5f));
            EscapeSpot sandwich = Spot(EscapeWish.Sandwich, 0);
            if (await CanTouch("the hand", sandwich)) sandwich.Use(me);
            else game.Wish(EscapeWish.Sandwich);
            await Until("he has the sandwich", () => Now.HasSandwich, 1f);
        }
        // Out of the way of the other one.
        await Go(false, InWing(-1.6f, -2.6f), InWing(-2.4f, -3.4f));
        look = story.BroPlace.position + Vector3.up * 1.1f;
        await Wait(0.6f);
        await Shot("he from outside");
        await Until("the computer squeezes past too", () => Now.Step == EscapeStep.Yard, 30f);
    }

    static async Task Gate()
    {
        int his = 1 - mine;
        look = InYard(0f, -44f) + Vector3.up * 2f;
        await Wait(0.8f);
        await Shot("the yard");
        await Go(true, InYard(9f, -27f), InYard(1.5f, -28f), InYard(-4.3f, -38.6f), computer.Wheel.position);
        // Holding needs a key that is down, so this only looks whether it can be reached.
        await CanTouch("the wheel", Spot(EscapeWish.Hold, (int)EscapeGrip.WheelRight));
        Quaternion shut = show.Gates[0].localRotation;
        game.Wish(EscapeWish.Hold, (int)EscapeGrip.WheelRight);
        await Until("holds the wheel", () => Now.Grips[mine] == EscapeGrip.WheelRight, 1f);
        await Wait(1.5f);
        await Shot("the wheel turns");
        await Until("the wheel is all the way round", () => Now.Wheel >= 1f, 8f);
        look = InYard(0f, -44f) + Vector3.up * 1.5f;
        if (!await Until("the computer pushes the gate", () => Now.Grips[his] == EscapeGrip.Gate || Now.IsGateOpen, 25f))
        {
            Tell("pushes for the computer");
            game.WishFor(his, EscapeWish.Hold, (int)EscapeGrip.Gate);
        }
        await Until("the gate moves", () => Now.Gate > 0.35f, 8f);
        await Shot("the gate opens");
        if (!await Until("the gate is open", () => Now.IsGateOpen, 15f))
        {
            Tell("opens the gate by hand");
            game.Set(s => (s.Wheel, s.Gate, s.Grips[0], s.Grips[1]) = (1f, 1f, EscapeGrip.None, EscapeGrip.None));
        }
        await Wait(1.2f);
        float turned = Quaternion.Angle(shut, show.Gates[0].localRotation);
        if (turned < 40f || show.GateShut[0].enabled) Tell($"THE GATE IS NOT SEEN OPEN: turned {turned:0} degrees, still solid {show.GateShut[0].enabled}");
        await Shot("the open gate");
    }

    static async Task Wave()
    {
        // With the back to the castle, otherwise he only comes in a blink.
        await Until("the host stands on the stairs", () => Now.IsHostShown, 45f);
        await Go(true, InYard(-0.5f, -24f));
        look = game.HostHead.position;
        if (!await Until("the host waves", () => Now.HostWave == 1, 30f)) return;
        look = game.HostHead.position;
        await Wait(1f);
        float aside = Vector3.Angle(me.Eye.forward, game.HostHead.position - me.Eye.position);
        bool isHidden = Physics.Linecast(me.Eye.position, game.HostHead.position, out RaycastHit wall, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        if (aside > 9f || isHidden || show.Hands.IsUnseen || show.Hands.Wave != 1) Tell($"HE IS NOT SEEN WAVING: {aside:0} degrees aside, behind {(isHidden ? wall.collider.name : "nothing")}, unseen {show.Hands.IsUnseen}, wave {show.Hands.Wave}");
        await Shot("the host waves");
        game.Wish(EscapeWish.Wave);
        await Until("he looks at his hand", () => Now.HostWave == 2, 4f);
        await Wait(0.5f);
        await Shot("he looks at his hand");
        await Until("he waves with the other hand", () => Now.HostWave == 3, 5f);
        await Wait(0.5f);
        await Shot("he waves with the other hand");
    }

    static async Task Leave()
    {
        int his = 1 - mine;
        Vector3 beside = game.VanSeats[mine].transform.position;
        // Around the van on the side of the own door.
        bool isEast = Castle.InverseTransformPoint(beside).x > 4.4f;
        await Go(true, isEast ? InYard(7f, -28.5f) : InYard(1.8f, -28.5f), beside);
        EscapeSpot door = Spot(EscapeWish.Sit, mine);
        if (await CanTouch("the door of the van", door))
        {
            await Shot("the door of the van");
            door.Use(me);
        }
        else game.Wish(EscapeWish.Sit, mine);
        if (!await Until("sits in the van", () => Now.Seats[mine] == mine, 2f)) return;
        look = game.VanSeats[his].Eye.position;
        await Wait(1f);
        await Shot("in the van, alone");
        if (!await Until("the computer gets in", () => Now.Seats[his] >= 0, 20f))
        {
            Tell("sits for the computer");
            game.WishFor(his, EscapeWish.Sit, his);
        }
        await Until("both sit, away", () => Now.Step == EscapeStep.Away, 2f);
        await Shot("both in the van");
        if (!await Until("the scene Home", () => SceneManager.GetActiveScene().name == "Home", 25f)) return;
        await Until("the eyes open in Home", () => !Passage.IsShut, 15f);
        await Wait(5f);
        await Shot("Home begins");
    }
}
