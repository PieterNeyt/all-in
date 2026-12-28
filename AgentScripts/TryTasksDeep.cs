using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

// Tasks 25 to 30 of TryTasksB: the kitchen, the torture room and the cellar. bash AgentScripts/tasks-deep.sh [rooms,season,meat,...]
public static partial class TryTasksB
{
    static readonly int[] Deeper = { NightRing.Kitchen, NightRing.Torture, NightRing.Cellar };

    // Not every room is there every night.
    static void CastleWith(params int[] rooms)
    {
        for (uint seed = 1; !rooms.All(r => NightRing.IsThere(NightHands.State.Order, r)); seed++)
        {
            if (seed > 200) throw new NightHands.Trouble($"no castle has {string.Join(" and ", rooms.Select(NightHands.Name))}");
            NightHands.State.Order = House.Now.Deal(seed, NightHands.State.Opened);
        }
    }

    static void DealDeeper()
    {
        CastleWith(Deeper);
        ChoreDealer.Tonight(Deeper.SelectMany(r => new[] { global::Chore.Number(r, false), global::Chore.Number(r, true) }).ToArray());
    }

    static async Task Deep(string one)
    {
        DealDeeper();
        await Wait(0.5f);
        switch (one)
        {
            case "rooms": await hands.Step("the rooms from their doors", Doors); break;
            case "season": await hands.Step("season", Season); break;
            case "meat": await hands.Step("meat alone, with the stick", () => Meat(false)); break;
            case "meat2": await hands.Step("meat with a friend at the lid", () => Meat(true)); break;
            case "keys": await hands.Step("keys", MaidenRing); break;
            case "rack": await hands.Step("rack alone", () => Rack(false)); break;
            case "rack2": await hands.Step("rack with a friend", () => Rack(true)); break;
            case "barrel": await hands.Step("barrel", Barrel); break;
            case "bail": await hands.Step("bail alone", () => Bail(false)); break;
            case "bail2": await hands.Step("bail with a friend at the drain", () => Bail(true)); break;
            default: throw new ArgumentException($"There is no {one}.");
        }
    }

    static async Task<string> Doors()
    {
        foreach (int room in Deeper)
            for (int port = 0; port < NightRing.Ports(room); port++)
            {
                House.Now.Bring(NightHands.Before(room, port, 1.4f));
                await Wait(2f);
                hands.Shoot($"{NightHands.Name(room)} from {NightRing.PortName(room, port)}");
                await Wait(0.2f);
            }
        return "look at the pictures";
    }

    static async Task Move(Vector2 perSecond, Func<bool> isSo, string what, float most)
    {
        for (float t = Time.time + most; !isSo(); await Frame())
        {
            if (Time.time > t) throw new NightHands.Trouble($"{what}: not within {most} s");
            mouse = perSecond * Time.deltaTime;
        }
        mouse = Vector2.zero;
    }

    // ---- The kitchen

    static async Task<string> Season()
    {
        var chore = Chore<SeasonSoup>(NightRing.Kitchen);
        await Enter(NightRing.Kitchen, "season");
        float begun = Time.time;
        for (int round = 0; !chore.IsDone; round++)
        {
            await Grab(chore, SeasonSoup.Spoon);
            await Until("to have the spoon", () => MineOf(chore) == SeasonSoup.Spoon, 1f);
            await Move(new Vector2(0f, 60f), () => chore.State.IsTasted, "to taste it", 4f);
            await Wait(0.9f);
            int want = chore.State.Wants[round];
            hands.Shoot($"season lacks {want}");
            await Wait(0.3f);
            await Release();
            if (round == 0)
            {
                await hands.Click(HandleOf(chore, (want + 1) % SeasonSoup.Kinds + 1));
                await Until("the soup to spit it out", () => chore.State.Spits == 1, 1f);
                await Wait(0.8f);
                hands.Shoot("season spits");
                hands.Must(chore.State.Much == 0f && chore.State.IsTasted, "the wrong jar cost more than its noise");
                await Wait(0.5f);
            }
            float much = chore.State.Much;
            await hands.Click(HandleOf(chore, want + 1));
            await Until("the right one to go in", () => chore.State.Much > much, 1f);
            await Wait(0.8f);
            Limit(begun, 90f, chore.Chore.Task);
        }
        float took = Time.time - begun;
        await End(chore.Chore.Task, "season");
        return $"{took:0} s";
    }

    static async Task<string> Meat(bool isTwo)
    {
        var chore = Chore<CatchMeat>(NightRing.Kitchen);
        await Enter(NightRing.Kitchen, "meat");
        float begun = Time.time;
        if (isTwo)
        {
            friend = new RoomSpot(NightRing.Kitchen, StandOf(chore, CatchMeat.Lid));
            also = () =>
            {
                if (!chore.IsOpen) return;
                if (chore.Holder(CatchMeat.Lid) < 0) As(chore, HeldWish.Grab, CatchMeat.Lid);
                else if (chore.State.Open < 1f) As(chore, HeldWish.Move, CatchMeat.Lid, 1f);
            };
            await Until("the friend to have the lid up", () => chore.State.Open >= 1f, 2f);
        }
        else
        {
            await hands.Click(HandleOf(chore, CatchMeat.Lid));
            await Until("the stick to stand", () => chore.State.IsPropped, 1f);
        }
        await Wait(0.6f);
        hands.Shoot("meat lid up");
        for (int i = 0; i < CatchMeat.Pieces; i++)
        {
            for (int tries = 0; chore.State.By[i] != Me; tries++)
            {
                if (tries > 20) throw new NightHands.Trouble($"piece {i} is not to be caught");
                Vector3 at = chore.State.At[i];
                House.Now.Bring(NightHands.FreeAt(NightRing.Kitchen, at + (Vector3.zero - at).normalized * 0.9f));
                await Frame();
                NightHands.LookAt(chore.Meat[i].position + Vector3.up * 0.3f);
                await Frame();
                keys.Add(Do.Use);
                await Frame();
                keys.Clear();
                await Wait(0.15f);
            }
            await Wait(0.5f);
            hands.Shoot($"meat caught {i}");
            await hands.Click(HandleOf(chore, CatchMeat.Pot));
            await Until("it to be in the pot", () => (chore.State.In >> i & 1) != 0, 1f);
            Limit(begun, 120f, chore.Chore.Task);
        }
        float took = Time.time - begun;
        await End(chore.Chore.Task, "meat");
        return $"{took:0} s, the lid fell {chore.State.Falls} times";
    }

    // ---- The torture room

    static async Task<string> MaidenRing()
    {
        var chore = Chore<MaidenKeys>(NightRing.Torture);
        await Enter(NightRing.Torture, "keys");
        float begun = Time.time;
        await Grab(chore, 0);
        await Until("to have the ring", () => MineOf(chore) == 0, 1f);
        for (int i = 0; ; i++)
        {
            if (i >= MaidenKeys.Many) throw new NightHands.Trouble("not one key fits");
            await Move(new Vector2(60f, 0f), () => Of<int>(chore, "key") >= i, $"key {i}", 3f);
            await Wait(0.2f);
            await Move(new Vector2(0f, 60f), () => i == chore.State.Right ? Of<float>(chore, "deep") >= 1f : (chore.State.Tried >> i & 1) != 0, $"key {i} to go in", 5f);
            await Wait(0.3f);
            hands.Shoot($"keys {i} in");
            if (i == chore.State.Right) break;
            await Move(new Vector2(0f, -60f), () => Of<float>(chore, "deep") <= 0f, $"key {i} to come out", 4f);
        }
        hands.Must(chore.State.Knocks == chore.State.Right, $"{chore.State.Knocks} knocks for {chore.State.Right} wrong keys");
        await Move(new Vector2(60f, 0f), () => chore.State.Much >= 1f, "the key to turn", 4f);
        float took = Time.time - begun;
        await Release();
        await Wait(1.5f);
        hands.Shoot("keys she opens");
        await Wait(1.5f);
        await End(chore.Chore.Task, "keys");
        return $"{took:0} s, key {chore.State.Right}";
    }

    static async Task<string> Rack(bool isTwo)
    {
        var chore = Chore<RackStraps>(NightRing.Torture);
        await Enter(NightRing.Torture, "rack");
        float begun = Time.time;
        bool IsLoose(int strap) => (chore.State.Loose >> strap & 1) != 0;
        if (isTwo)
        {
            float held = 0f;
            also = () =>
            {
                int his = Enumerable.Range(0, RackStraps.Rows).Select(row => row * 2 + 1).FirstOrDefault(strap => !IsLoose(strap));
                if (!chore.IsOpen || his == 0) return;
                friend = new RoomSpot(NightRing.Torture, StandOf(chore, his), 180f);
                held = chore.Holder(his) == Friend ? held + Time.deltaTime : 0f;
                if (chore.Holder(his) < 0) As(chore, HeldWish.Grab, his);
                else if (held < 1f) As(chore, HeldWish.Move, his, held);
                else As(chore, HeldWish.Step, his);
            };
        }
        for (int strap = 0; strap < RackStraps.Straps; strap++)
        {
            if (isTwo && strap % 2 == 1)
            {
                await Until("the friend to undo his", () => IsLoose(strap), 6f);
                continue;
            }
            await Grab(chore, strap);
            await Until("to have the strap", () => MineOf(chore) == strap, 1f);
            if (strap == 0 && !isTwo)
            {
                await Move(new Vector2(0f, -40f), () => chore.State.Tight[0] > 0.7f, "the strap to be tight", 4f);
                await Release();
                hands.Must(chore.State.Slaps == 1, "a tight strap that is let go does not slap");
                await Wait(0.5f);
                await Grab(chore, strap);
                await Until("to have the strap again", () => MineOf(chore) == strap, 1f);
            }
            await Move(new Vector2(0f, -60f), () => Of<bool>(chore, "isPinOut"), "the pin to spring out", 4f);
            hands.Shoot($"rack strap {strap} tight");
            await Wait(0.2f);
            await Move(new Vector2(0f, 60f), () => IsLoose(strap), "the strap to be loose", 4f);
            await Release();
            await Wait(0.4f);
            Limit(begun, 120f, chore.Chore.Task);
        }
        float took = Time.time - begun;
        await Release();
        NightHands.LookAt(chore.Head.position);
        await Wait(1f);
        hands.Shoot("rack thank you");
        await End(chore.Chore.Task, "rack");
        return $"{took:0} s, {chore.State.Slaps} slaps";
    }

    // ---- The cellar

    static async Task<string> Barrel()
    {
        var chore = Chore<RollBarrel>(NightRing.Cellar);
        await Enter(NightRing.Cellar, "barrel");
        Vector3 goal = chore.Cradle.localPosition;
        Vector3[] way = { new Vector3(4.5f, 0f, 2.6f), new Vector3(goal.x, 0f, -1f), goal };
        float begun = Time.time;
        await Grab(chore, 0);
        await Until("to have the barrel", () => MineOf(chore) == 0, 1f);
        int next = 0;
        while (!chore.IsDone)
        {
            Vector3 to = way[next] - chore.State.At;
            if (next < way.Length - 1 && to.magnitude < 0.6f)
            {
                hands.Shoot($"barrel at {next}");
                next++;
                continue;
            }
            float off = Mathf.DeltaAngle(Of<float>(chore, "way"), Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg);
            keys.Add(Do.Forward);
            mouse = new Vector2(Mathf.Clamp(off * 6f, -120f, 120f) * Time.deltaTime, 0f);
            Limit(begun, 90f, chore.Chore.Task);
            await Frame();
        }
        float took = Time.time - begun;
        await Release();
        await Wait(2.5f);
        await End(chore.Chore.Task, "barrel");
        return $"{took:0} s, {chore.State.Bumps} bumps";
    }

    static async Task<string> Bail(bool isTwo)
    {
        var chore = Chore<BailCell>(NightRing.Cellar);
        await Enter(NightRing.Cellar, "bail");
        float begun = Time.time;
        if (isTwo)
        {
            // Comes to the cell for the full one, and goes back with it.
            float had = 0f;
            also = () =>
            {
                bool isHis = chore.State.By == Friend;
                had = isHis ? had + Time.deltaTime : 0f;
                friend = new RoomSpot(NightRing.Cellar, isHis && had > 1f ? StandOf(chore, BailCell.Drain) : new Vector3(-2.3f, 0f, -1.9f), isHis ? 0f : 180f);
                if (!chore.IsOpen) return;
                if (chore.State.By == Me && chore.State.IsFull && MineOf(chore) < 0) As(chore, HeldWish.Step, BailCell.Bucket);
                else if (isHis && chore.State.IsFull && had > 1.5f) As(chore, chore.Holder(BailCell.Drain) == Friend ? HeldWish.Step : HeldWish.Grab, BailCell.Drain);
                else if (isHis && !chore.State.IsFull && chore.Holder(BailCell.Drain) == Friend) As(chore, HeldWish.Drop, BailCell.Drain);
            };
        }
        for (int i = 0; i < BailCell.Buckets; i++)
        {
            bool isLast = i == BailCell.Buckets - 1;
            if (chore.State.By != Me) await hands.Click(HandleOf(chore, BailCell.Bucket));
            await Until("to have the bucket", () => chore.State.By == Me, 1f);
            await Grab(chore, BailCell.Pool);
            await Until("to scoop", () => MineOf(chore) == BailCell.Pool, 1f);
            await Move(new Vector2(0f, -60f), () => Of<bool>(chore, "isLow"), "the bucket to go under", 4f);
            if (i == 0) hands.Shoot("bail scoop");
            await Move(new Vector2(0f, 60f), () => chore.State.IsFull, "the bucket to come up", 4f);
            if (isLast && !isTwo)
            {
                await Release();
                await Wait(2.4f);
                NightHands.LookAt(chore.Pail.position);
                await Wait(0.4f);
                hands.Shoot("bail somebody looks up");
            }
            await Release();
            // Only then has the friend let go of it.
            if (isTwo) await Until("the friend to pour it out", () => chore.IsDone || chore.State.Pours == i + 1 && chore.Holder(BailCell.Drain) < 0, 8f);
            else
            {
                await Grab(chore, BailCell.Drain);
                await Until("to pour", () => MineOf(chore) == BailCell.Drain, 1f);
                await Move(new Vector2(0f, -60f), () => !chore.State.IsFull, "the bucket to be empty", 4f);
                await Wait(0.2f);
                if (i == 0) hands.Shoot("bail pour");
                await Release();
            }
            Limit(begun, 150f, chore.Chore.Task);
        }
        float took = Time.time - begun;
        await End(chore.Chore.Task, "bail");
        return $"{took:0} s, {chore.State.Passed} times to other hands";
    }
}
