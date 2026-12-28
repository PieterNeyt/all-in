using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using UnityEngine;

// Each thing that Gerald does in the last chase, and each thing that falls on him, one after the other on a real road back. Pictures Temp/Shots/acts_*.png
// trial.sh Night TryFinaleActs TryFinaleActs.Run '[false]' 260; with true: few flashes, no jump scares, a calm camera. And TryFinaleActs.Gifts "[]" 120: what he says before, the door, and the torch for free.
public static class TryFinaleActs
{
    const BindingFlags Hidden = BindingFlags.NonPublic | BindingFlags.Instance;
    static string said = "";

    static LordState He => LordHunt.Now.State;
    static void Tell(string line) => said += line + "\n";

    static T Field<T>(object of, string name) => (T)(of.GetType().GetField(name, Hidden) ?? throw new Exception($"{of.GetType()} has no {name} any more: change TryFinaleActs.")).GetValue(of);
    static void SetField(object of, string name, object value) => (of.GetType().GetField(name, Hidden) ?? throw new Exception($"{of.GetType()} has no {name} any more: change TryFinaleActs.")).SetValue(of, value);

    static async Task<string> Play(float seconds, Func<NightHands, Task> act)
    {
        const string kept = "Night kept by name";
        said = "";
        string save = PlayerPrefs.GetString(kept, "");
        var hands = new NightHands("Temp/Shots/acts_", seconds, Tell);
        try
        {
            await hands.Until("the player to get up", () => NightHands.IsPlaying && NightHands.Mine.HasControl, 60f);
            Hunter.Now.enabled = false;
            Night.Now.Look(NightHands.State.KeyPlace);
            Night.Now.TakeKey();
            await hands.Until("the key", () => NightHands.State.HasKey, 2f);
            await act(hands);
            Tell(hands.Wrongs == 0 ? "ACTS OK" : $"ACTS NOT OK: {hands.Wrongs}");
        }
        catch (Exception e) { Tell($"STOPPED: {e}"); }
        finally
        {
            hands.LetGo();
            if (save != "") PlayerPrefs.SetString(kept, save); else PlayerPrefs.DeleteKey(kept);
            PlayerPrefs.Save();
        }
        return "\n" + said;
    }

    static async Task ToAsked(NightHands hands)
    {
        LastDay.Now.SendMessage("BeginToTry");
        await hands.Until("the last day", () => LastDay.Now.Is(EndStage.Asked) && LastDay.Now.Road.Count > 3, 10f);
        await hands.Wait(1.5f);
    }

    static async Task ToRoad(NightHands hands)
    {
        House.Now.Open(NightHands.Home, Night.Now.DoorOut, true);
        await hands.Until("the road", () => LastDay.Now.Is(EndStage.Road), 15f);
    }

    static LordRules Rules => Field<LordRules>(LordHunt.Now, "rules");

    // He hunts from there, and I stand here and look at him.
    static async Task Stand(NightHands hands, RoomSpot his, RoomSpot mine)
    {
        LordHunt.Now.Begin(his, his, BombRun.Front);
        He.Since = 60f;
        SetField(Rules, "untilTrick", 30f);
        // So near he would have me at once.
        SetField(Rules, "untilGrab", 30f);
        // After me and not after the bomb.
        SetField(Rules, "untilSteal", 60f);
        House.Now.Bring(mine);
        NightHands.LookAt(House.Now.World(his) + Vector3.up * 1.6f);
        try { await hands.Until("him to hunt", () => He.Mood == LordMood.Hunts && He.Prey >= 0, 5f); }
        catch (Exception e) { throw new Exception($"{e.Message}: {He.Mood} after {He.Prey}, me loose {Night.Now.IsLoose(NightHands.Me)} in {NightHands.Name(NightHands.At.Room)}, him in {NightHands.Name(LordHunt.Now.At.Room)}, rests {Field<float[]>(Rules, "rests")[NightHands.Me]:0.0}"); }
        SetField(Rules, "untilGrab", 30f);
    }

    static async Task Act(NightHands hands, LordMood wanted, float[] at)
    {
        MethodInfo begins = typeof(LordRules).GetMethod("BeginTrick", Hidden) ?? throw new Exception("LordRules has no BeginTrick any more.");
        int prey = He.Prey;
        SetField(Rules, "untilHush", wanted == LordMood.Hushes ? 0f : 99f);
        SetField(Rules, "untilBlock", wanted == LordMood.Climbs ? 0f : 99f);
        for (int i = 0; i < 60 && He.Mood != wanted; i++)
        {
            // Some of them let go of whom he is after.
            He.Prey = prey;
            SetField(Rules, "last", LordMood.Away);
            begins.Invoke(Rules, null);
        }
        hands.Must(He.Mood == wanted, $"he does not begin with {wanted}, but {He.Mood}");
        float begun = Time.time;
        foreach (float moment in at)
        {
            await hands.Until("the moment", () => Time.time - begun >= moment, 12f);
            if (House.Now.IsPlaced(LordHunt.Now.At.Room)) NightHands.LookAt(House.Now.World(LordHunt.Now.At) + Vector3.up * 1.6f);
            await hands.Frame();
            hands.Shoot($"{wanted} {moment:0.0}");
            await hands.Frame();
        }
    }

    // On the way through a room of the road, so far from its middle.
    static RoomSpot On(int room, float far)
    {
        NpcGround ground = House.Now.Ground(room);
        Vector3 from = ground.Ports[0] - ground.PortsOut[0] * 1.2f, to = ground.Ports[1] - ground.PortsOut[1] * 1.2f;
        return NightHands.FreeAt(room, Vector3.MoveTowards(Vector3.Lerp(from, to, 0.5f), far < 0f ? from : to, Mathf.Abs(far)));
    }

    public static Task<string> Run(bool isMild) => Play(240f, async hands =>
    {
        Setting[] all = { Settings.JumpScares, Settings.CalmCamera, Settings.FewFlashes };
        int[] before = Array.ConvertAll(all, one => one.Value);
        if (isMild) for (int i = 0; i < all.Length; i++) all[i].Value = i == 0 ? 0 : 1;
        try
        {
            Night.Now.Earn(100);
            await ToAsked(hands);
            await ToRoad(hands);
            LastDay.Now.SendMessage("Go", EndStage.Chase);
            await hands.Until("the chase", () => LastDay.Now.Is(EndStage.Chase), 5f);
            await hands.Wait(1f);
            List<RoadPiece> pieces = LordPieces.Now.State.All;
            Tell($"road {string.Join(", ", LastDay.Now.Road.Select(NightHands.Name))}");
            Tell($"pieces {string.Join(", ", pieces.Select(p => $"{p.Kind} in {NightHands.Name(p.At.Room)}"))}");
            hands.Must(pieces.Count > 1, "nothing stands or hangs along the road");
            int room = LastDay.Now.Road.Skip(2).Take(LastDay.Now.Road.Count - 3).OrderByDescending(r => { NpcGround g = House.Now.Ground(r); return g.Ports.Length < 2 ? 0f : (g.Ports[0] - g.Ports[1]).magnitude; }).First();
            Tell($"in {NightHands.Name(room)}");
            foreach ((LordMood mood, float[] at) in new[]
            {
                (LordMood.Hurls, new[] { 0.3f, 1f, 1.6f, 2f, 2.35f }), (LordMood.Brings, new[] { 0.5f, 1.4f, 2f, 2.5f }), (LordMood.Hushes, new[] { 0.6f, 2.5f, 4.5f, 6f }), (LordMood.Climbs, new[] { 0.4f, 1.2f, 2.2f, 3.5f }),
            })
                await hands.Step(mood.ToString(), async () =>
                {
                    await Stand(hands, On(room, -3f), On(room, 2.5f));
                    await Act(hands, mood, at);
                    await hands.Wait(1f);
                    return $"then {He.Mood}, hit {He.Hits[NightHands.Me]}";
                });
            await hands.Step("coins on the floor", async () =>
            {
                await Stand(hands, On(room, -3f), On(room, 2.5f));
                int money = NightHands.State.Money;
                LordHunt.Now.Scatter(On(room, 0f));
                await hands.Wait(1.2f);
                hands.Shoot("coins");
                hands.Must(He.Mood == LordMood.Picks && NightHands.State.Money == money - LordHunt.Handful, $"he is {He.Mood}, {money} coins became {NightHands.State.Money}");
                await hands.Until("him to have enough", () => He.Mood == LordMood.Hunts, 14f);
                return "he picked them up";
            });
            foreach (PieceKind kind in new[] { PieceKind.Cabinet, PieceKind.Ceiling, PieceKind.Chandelier })
            {
                await Stand(hands, On(room, -3f), On(room, 2.5f));
                int which = LordPieces.Now.State.All.FindIndex(p => p.Kind == kind);
                // Not on every road, and that is no mistake.
                if (which < 0)
                {
                    Tell($"no {kind} on this road");
                    continue;
                }
                await hands.Step(kind.ToString(), () => Piece(hands, which));
            }
        }
        finally { for (int i = 0; i < all.Length; i++) all[i].Value = before[i]; }
    });

    // I stand near it and he comes past.
    static async Task<string> Piece(NightHands hands, int which)
    {
        RoadPiece Piece() => LordPieces.Now.State.All[which];
        int room = Piece().At.Room;
        Vector3 down = Piece().Down, foot = Piece().At.At, aside = Quaternion.Euler(0f, Piece().At.Turn, 0f) * Vector3.right;
        RoomSpot his = NightHands.FreeAt(room, down - aside * 1.2f), mine = Piece().HasRope ? NightHands.FreeAt(room, foot + aside * 1.6f) : NightHands.FreeAt(room, down + aside * 4f);
        await Stand(hands, his, mine);
        which = LordPieces.Now.State.All.FindIndex(p => p.At.Room == room && (p.Down - down).magnitude < 0.1f);
        hands.Must(which >= 0, "the same seed lays something else");
        SetField(Rules, "untilTrick", 30f);
        if (Piece().HasRope)
        {
            NightHands.LookAt(House.Now.World(Piece().At) + Vector3.up * 1.2f);
            await hands.Frame();
            hands.Shoot("before the cabinet");
            await hands.Until("him under it", () => (He.At.At - down).magnitude < 1.3f, 6f);
            LordPieces.Now.Pull(which);
        }
        await hands.Until("it to hit him", () => Piece().HasHit, 6f);
        foreach (float wait in new[] { 0.15f, 0.3f, 0.9f, 1f })
        {
            NightHands.LookAt(House.Now.World(LordHunt.Now.At) + Vector3.up);
            await hands.Wait(wait);
            hands.Shoot($"{Piece().Kind} hit");
        }
        hands.Must(!LordHunt.Now.IsDown(NightHands.Me), "it threw me too");
        await hands.Until("him to be up again", () => He.Mood == LordMood.Hunts, 9f);
        await hands.Wait(0.6f);
        hands.Shoot($"{Piece().Kind} after");
        return $"in {NightHands.Name(room)}, held him {He.Lasts:0.0} s";
    }

    public static Task<string> Gifts() => Play(110f, async hands =>
    {
        hands.Must(Lines.ById("gerald.last.2") >= 0, "there is no line about the coins");
        Night.Now.Earn(100);
        await ToAsked(hands);
        Tell($"door with money: {LastDay.Now.HowToLeave}");
        hands.Must(LastDay.Now.HowToLeave.Contains("coins to spend"), "the door does not warn");
        await hands.Until("his words about the coins", () => Lines.All[Shop.Now.State.Says].id == "gerald.last.2", 60f);
        hands.Shoot("spend");
        NightHands.State.Money = 0;
        await ToRoad(hands);
        await hands.Wait(0.5f);
        hands.Shoot("gift");
        hands.Must(Bags.Now.Has(NightHands.Me, Good.Torch), "nothing for free");
    });
}
