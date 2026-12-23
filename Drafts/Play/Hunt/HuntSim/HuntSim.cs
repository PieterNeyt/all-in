using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// Plays the hunt many times without Unity, with the walls of HallScene.Collide and players that forget to look.
// Says how hard the numbers are for these players, not how hard they are for people.
public static class HuntSim
{
    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    readonly struct Block
    {
        readonly Vector3 center, half, x, y, z;
        readonly bool isWall;
        public Block(Vector3 center, Vector3 size, float turn = 0f, float lean = 0f)
        {
            // By hand, because a Quaternion.Euler only exists inside Unity.
            float a = turn * Mathf.Deg2Rad, b = lean * Mathf.Deg2Rad;
            (this.center, half) = (center, size / 2f);
            x = new Vector3(Mathf.Cos(a), 0f, -Mathf.Sin(a));
            Vector3 ahead = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            z = ahead * Mathf.Cos(b) + Vector3.up * Mathf.Sin(b);
            y = Vector3.up * Mathf.Cos(b) - ahead * Mathf.Sin(b);
            isWall = true;
        }

        public bool Hits(Vector3 from, Vector3 way, float length, float wider, out float at)
        {
            at = 0f;
            Vector3 to = from - center;
            float near = 0f, far = length;
            for (int i = 0; i < 3; i++)
            {
                Vector3 axis = i == 0 ? x : i == 1 ? y : z;
                float start = Vector3.Dot(to, axis), speed = Vector3.Dot(way, axis), size = half[i] + wider;
                if (Mathf.Abs(speed) < 1e-6f)
                {
                    if (Mathf.Abs(start) > size) return false;
                    continue;
                }
                float a = (-size - start) / speed, b = (size - start) / speed;
                if (a > b) (a, b) = (b, a);
                (near, far) = (Mathf.Max(near, a), Mathf.Min(far, b));
                if (near > far) return false;
            }
            at = near;
            return isWall;
        }
    }

    class Hall : IHuntWorld
    {
        const float Up = 5.4f;
        readonly List<Block> blocks = new List<Block>();
        public readonly HuntBody[] Bodies = new HuntBody[2];

        void Box(float x, float y, float z, float wide, float high, float deep, float turn = 0f, float lean = 0f) => blocks.Add(new Block(V(x, y, z), V(wide, high, deep), turn, lean));

        void Fence(Vector3 a, Vector3 b, float high, float thick)
        {
            Vector3 way = b - a;
            way.y = 0f;
            Vector3 middle = (a + b) / 2f;
            Box(middle.x, middle.y + high / 2f, middle.z, thick, high, way.magnitude + thick * 0.5f, Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
        }

        static float HalfWidth(float z) => 2.6f + 1.6f * Mathf.Pow(1f - Mathf.Clamp01((z - 12.5f) / 9.5f), 2f);

        public Hall()
        {
            Box(0f, -0.25f, 13.5f, 28f, 0.5f, 29f);
            Vector3[] corners = { V(-13f, 0f, 0f), V(-13f, 0f, 19f), V(-8f, 0f, 27f), V(8f, 0f, 27f), V(13f, 0f, 19f), V(13f, 0f, 0f) };
            for (int i = 0; i < 6; i++) Fence(corners[i], corners[(i + 1) % 6], 14f, 0.1f);
            float lean = Mathf.Atan2(Up, 9.5f) * Mathf.Rad2Deg;
            Box(0f, Up / 2f - 0.05f, 17.25f, 8.4f, 0.1f, Mathf.Sqrt(9.5f * 9.5f + Up * Up), 0f, lean);
            for (int i = 1; i < 12; i++)
            {
                float z = Mathf.Lerp(12.5f, 22f, (i + 0.5f) / 12f), high = Up * i / 12f - 0.1f;
                Box(0f, high / 2f, z, HalfWidth(z) * 2f, high, 9.5f / 12f);
            }
            foreach (float side in new[] { -1f, 1f })
            {
                for (int i = 0; i < 12; i++)
                {
                    float z = Mathf.Lerp(12.5f, 22f, i / 12f), next = Mathf.Lerp(12.5f, 22f, (i + 1) / 12f);
                    Fence(V(side * HalfWidth(z), Up * i / 12f, z), V(side * HalfWidth(next), Up * i / 12f, next), 1.4f, 0.16f);
                }
                Box(side * 11.7f, Up - 0.2f, 10f, 2.6f, 0.4f, 18f);
                Fence(V(side * 11.6f, Up - 0.4f, 18.3f), V(side * 7f, Up - 0.4f, 25.6f), 0.4f, 2.6f);
                Fence(V(side * 10.4f, Up, 1f), V(side * 10.4f, Up, 18.3f), 1.1f, 0.12f);
                Fence(V(side * 10.4f, Up, 18.3f), V(side * 8.1f, Up, 22f), 1.1f, 0.12f);
                Fence(V(side * 8.1f, Up, 22f), V(side * 2.6f, Up, 22f), 1.1f, 0.12f);
                foreach (float z in new[] { 4f, 11.5f, 18.5f }) Box(side * 10.4f, 7f, z, 0.7f, 14f, 0.7f);
                foreach (float x in new[] { 3.1f, 7.6f }) Box(side * x, 2.5f, 22f, 0.7f, 5f, 0.7f);
                Box(side * 12.65f, 0.83f, 3.6f, 0.58f, 1.66f, 1.4f);
                Box(side * 2.9f, 0.4f, 1f, 0.7f, 0.8f, 0.7f);
                Box(side * 5.9f, 0.4f, 12.3f, 0.7f, 0.8f, 0.7f);
            }
            Box(0f, Up - 0.2f, 24.5f, 16f, 0.4f, 5f);
            foreach ((float x, float z, float turn) in new[] { (-8.6f, 3.1f, 62f), (-8.9f, 5.9f, 118f), (7.6f, 2.7f, -20f) }) Box(x, 0.62f, z, 0.94f, 1.25f, 0.8f, turn);
            Box(-9.2f, 0.34f, 4.5f, 0.62f, 0.68f, 0.62f);
            Box(9.4f, 0.34f, 3.3f, 0.62f, 0.68f, 0.62f);
            Box(9.3f, 0.54f, 5.6f, 0.88f, 1.08f, 2.26f);
            Box(-9.2f, 0.56f, 15f, 0.9f, 1.12f, 3.1f);
            Box(12.7f, 1.23f, 14.6f, 0.4f, 2.46f, 0.64f);
            Box(0f, 1.1f, 26.68f, 4.44f, 2.2f, 0.5f);
            Box(-3.45f, 0.65f, 26.35f, 1.9f, 1.3f, 1.1f);
            Box(-3.6f, 0.12f, 24f, 1.8f, 0.24f, 1.4f);
            Box(0f, 0.2f, 22.5f, 2.8f, 0.42f, 0.8f);
            Box(9.4f, Up + 0.66f, 21f, 1.2f, 1.33f, 1.2f, 40f);
        }

        bool IsFree(Vector3 from, Vector3 to, float wider = 0f)
        {
            Vector3 way = to - from;
            float length = way.magnitude;
            foreach (Block block in blocks) if (block.Hits(from, way / length, length, wider, out _)) return false;
            return true;
        }

        public void Floors(float x, float z, List<float> heights)
        {
            foreach (Block block in blocks)
                if (block.Hits(V(x, 13f, z), Vector3.down, 14f, 0f, out float at) && !heights.Exists(h => Mathf.Abs(h - 13f + at) < 0.1f)) heights.Add(13f - at);
        }

        public bool HasRoom(Vector3 place) => IsFree(place + Vector3.up * 0.75f, place + Vector3.up * 1.6f, 0.3f);
        public bool IsClear(Vector3 from, Vector3 to) => IsFree(from + Vector3.up * 1f, to + Vector3.up * 1f);

        // The same as Sight, with three points instead of five.
        public bool Sees(int player, Vector3 place)
        {
            HuntBody body = Bodies[player];
            foreach (float high in new[] { 1.8f, 1.05f, 0.2f })
            {
                Vector3 to = place + Vector3.up * high;
                if (Vector3.Angle(body.Look, to - body.Eye) < 70f && IsFree(body.Eye, to)) return true;
            }
            return false;
        }
    }

    // What a pair is like. Shares go from 0 to 1.
    class Pair
    {
        public string Name;
        // How often the other one really watches, how well they call their blinks, how often they do what is not allowed, how long they search a place, and how often they understand a clue at once.
        public float Watches, Calls, Slips, Searches, Understands;
        // How quickly they turn around for his breath, in times a second.
        public float Hears;
        public bool HasBuddy;
    }

    class Round
    {
        const float Delta = 0.05f;
        readonly Hall hall;
        readonly HuntGround way;
        readonly HuntRules rules;
        readonly HuntBuddy buddy = new HuntBuddy();
        readonly Pair pair;
        readonly System.Random chance;
        readonly HuntWish[] wishes = new HuntWish[2];
        readonly Vector3[] at = new Vector3[2];
        readonly float[] turn = new float[2], blinkAt = new float[2];
        readonly HashSet<HuntSpot> empty = new HashSet<HuntSpot>();
        HuntSpot? spot;
        float searching, watching, knows = -99f, time, untilSlip = 20f, slipping, running, scan, startled;
        bool isWatching;
        int hour = -1;

        public Round(Hall hall, HuntGround shared, HuntGround way, Pair pair, int seed)
        {
            (this.hall, this.way, this.pair, chance) = (hall, way, pair, new System.Random(seed));
            rules = new HuntRules(hall, shared, 1);
            rules.Begin((uint)seed * 7919u + 3u);
            for (int i = 0; i < 2; i++) (at[i], blinkAt[i]) = (HuntRules.Starts[i], 0.5f);
        }

        float R(float a, float b) => a + (b - a) * (float)chance.NextDouble();
        bool Luck(float share) => chance.NextDouble() < share;
        static float To(Vector3 a, Vector3 b) => Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg;

        public HuntState Play()
        {
            Show(false, false, 0f, 0f);
            while (rules.Now.Phase != HuntPhase.Over)
            {
                time += Delta;
                Think();
                rules.Step(hall.Bodies, wishes, Delta);
            }
            return rules.Now;
        }

        // The keys that are left, each at every place that has the same clue.
        IEnumerable<HuntSpot> Left()
        {
            for (int k = 0; k < rules.Keys.Length; k++)
            {
                if ((rules.Now.Found & 1 << k) != 0) continue;
                string clue = rules.Keys[k].Clue;
                foreach (HuntSpot place in HuntRules.Spots) if (place.Clue == clue && !empty.Contains(place)) yield return place;
            }
        }

        void Think()
        {
            HuntState now = rules.Now;
            int seeker = now.Hung >= 0 ? 1 - now.Hung : spot is HuntSpot s && s.Kind == HuntKind.High ? 0 : 1, other = 1 - seeker;
            for (int i = 0; i < 2; i++) if (rules.HasOpenEyes(i) && hall.Sees(i, now.HostAt)) knows = time;
            float toHost = Vector3.Distance(at[seeker], now.HostAt);
            startled -= Delta;
            if (toHost < 2.5f && Luck(pair.Hears * Delta)) startled = 1.5f;
            bool isScared = time - knows < 4f && toHost < 5f;

            // Where to go.
            Vector3 goal;
            if (now.Hung >= 0) goal = HuntRules.Hook + V(0f, 0f, 1f);
            else if (HuntRules.CountOf(now.Found) == HuntRules.KeyCount) goal = V(0f, 0f, 1.5f);
            else
            {
                if (spot is HuntSpot old && !Left().Any(l => l.Place == old.Place)) spot = null;
                if (spot == null)
                {
                    HuntSpot best = default;
                    float least = float.PositiveInfinity;
                    foreach (HuntSpot place in Left())
                    {
                        way.Measure(way.At(V(place.Place.x, place.Kind == HuntKind.Held && place.Place.y > 5f ? 5.4f : 0f, place.Place.z)));
                        float far = way.Far(way.At(at[seeker])) * R(0.7f, 1.3f) + (Luck(pair.Understands) ? 0f : R(0f, 20f));
                        if (far < least) (least, best) = (far, place);
                    }
                    (spot, searching) = (best, pair.Searches * R(0.5f, 1.6f));
                }
                goal = spot.Value.Place;
                goal.y = goal.y > 5f ? 5.4f : 0f;
            }

            way.Measure(way.At(goal));
            bool isThere = way.Far(way.At(at[seeker])) < 0.1f && Vector3.Distance(at[seeker], way[way.At(at[seeker])]) < 0.1f || new Vector2(at[seeker].x - goal.x, at[seeker].z - goal.z).magnitude < 1.1f && Mathf.Abs(at[seeker].y - goal.y) < 1f;
            running -= Delta;
            if (now.Left < 60f && Luck(0.004f) && !(now.Rule == HouseRule.Running && Luck(0.8f))) running = 2f;
            float speed = (running > 0f ? 4.1f : 2.1f) * (isScared ? 0.9f : 1f);
            if (now.Phase == HuntPhase.Caught) speed = 0f;
            Vector3 before = at[seeker];
            if (!isThere) at[seeker] = way.Toward(at[seeker], goal, speed * Delta);
            if (now.Hung >= 0) at[now.Hung] = HuntRules.Hook + Vector3.up * 0.5f;
            else if (!isThere) at[other] = Vector3.Distance(at[other], at[seeker]) > 1.3f ? Vector3.MoveTowards(at[other], before, speed * 1.2f * Delta) : at[other];

            // The other one comes to stand next to it.
            if (isThere && now.Hung < 0 && Vector3.Distance(at[other], at[seeker]) > 0.5f) at[other] = Vector3.MoveTowards(at[other], at[seeker], 1.5f * Delta);

            // What to do there.
            float ahead = isThere ? To(at[seeker], goal) : To(before, at[seeker]);
            bool isUsing = false, isLow = false, isJumping = false;
            float up = 0f;
            Slip(now, ref isLow, ref isJumping, seeker);
            if (isThere && now.Phase == HuntPhase.Playing)
            {
                if (now.Hung >= 0) (ahead, isUsing) = (To(at[seeker], HuntRules.Hook), true);
                else if (HuntRules.CountOf(now.Found) == HuntRules.KeyCount) (ahead, isUsing) = (To(at[seeker], HuntRules.Door), true);
                else
                {
                    searching -= Delta;
                    HuntSpot place = spot.Value;
                    isLow |= place.Kind == HuntKind.Low;
                    isUsing = searching < 0f;
                    if (searching < -1.5f && !rules.Keys.Any(k => k.Place == place.Place))
                    {
                        empty.Add(place);
                        spot = null;
                    }
                }
            }
            Show(isLow, isJumping, ahead, up);
            // Close to it, a person turns to the thing itself.
            if (isThere && spot is HuntSpot target && now.Hung < 0 && HuntRules.CountOf(now.Found) < HuntRules.KeyCount) Face(seeker, target.Place, isLow);
            else if (isThere) Face(seeker, now.Hung >= 0 ? HuntRules.Hook + Vector3.up * 1.7f : HuntRules.Door, false);
            else Face(seeker, at[seeker] + V(Mathf.Sin(ahead * Mathf.Deg2Rad), 1.5f, Mathf.Cos(ahead * Mathf.Deg2Rad)) * 1f, false);

            Watch(now, seeker, other, isScared, isUsing);
            wishes[seeker].Use = isUsing;
            if (startled > 0f)
            {
                Face(isUsing ? other : seeker, now.HostAt + Vector3.up * 1.6f, false);
                wishes[other].Use &= !isUsing;
            }
            Blink(now, seeker, other);
            if (now.Hung >= 0) LookOut(now, seeker, toHost);
            Carry(now, seeker, isScared, toHost);
        }

        void Watch(HuntState now, int seeker, int other, bool isScared, bool isUsing)
        {
            if (pair.HasBuddy)
            {
                byte blinks = wishes[other].Blinks;
                wishes[other] = buddy.Step(rules, hall, other, wishes[other], Delta);
                if (now.Hung == other) wishes[other].Use = false;
                if (buddy.LookAt is Vector3 there) Face(other, there, false);
                else Face(other, at[seeker] + Vector3.up * 1.5f + V(0f, 0f, 0.1f), false);
                // The person looks back when he was close.
                if (isScared && !isUsing && Luck(pair.Watches)) Face(seeker, now.HostAt + Vector3.up * 1.6f, false);
            }
            else
            {
                watching -= Delta;
                if (watching < 0f) (watching, isWatching) = (R(1.5f, 4f), Luck(isScared ? pair.Watches + 0.25f : pair.Watches));
                bool isHolding = isUsing && spot is HuntSpot s && s.Kind == HuntKind.Held && now.Hung < 0 && HuntRules.CountOf(now.Found) < HuntRules.KeyCount;
                wishes[other].Use = isHolding;
                scan += Delta;
                if (isHolding) Face(other, spot.Value.Place, false);
                else if (isWatching && !(now.IsEating && !Luck(pair.Slips * 0.1f)))
                {
                    // Whoever lost him looks around.
                    float look = scan * 110f;
                    Face(other, time - knows < 5f ? now.HostAt + Vector3.up * 1.6f : at[other] + V(Mathf.Sin(look * Mathf.Deg2Rad), 1.5f, Mathf.Cos(look * Mathf.Deg2Rad)), false);
                }
                else Face(other, at[seeker] + V(0f, 1.5f, 0.1f), false);
            }
        }

        void Blink(HuntState now, int seeker, int other)
        {
            for (int i = 0; i < 2; i++)
            {
                if (pair.HasBuddy && i == other) continue;
                HuntPlayer me = i == 0 ? now.Nerd : now.Big, friend = i == 0 ? now.Big : now.Nerd;
                if (me.Dry < blinkAt[i] || me.Shut > 0f) continue;
                // Whoever calls waits for the other one.
                if (Luck(pair.Calls) && friend.Shut > 0f) continue;
                wishes[i].Blinks++;
                blinkAt[i] = Luck(pair.Calls) ? R(0.45f, 0.8f) : R(0.8f, 1.6f);
            }
        }

        void Slip(HuntState now, ref bool isLow, ref bool isJumping, int seeker)
        {
            if (now.Hour != hour) (hour, untilSlip, slipping) = (now.Hour, Luck(pair.Slips) ? R(4f, 50f) : 99f, 0f);
            untilSlip -= Delta;
            if (untilSlip < 0f) (untilSlip, slipping) = (R(15f, 60f) / Mathf.Max(0.05f, pair.Slips), 3f);
            slipping -= Delta;
            if (now.Rule == HouseRule.Ringing && !now.HasRung && Vector3.Distance(at[seeker], HuntRules.DeskBell) < 9f && Luck(0.02f)) Ring();
            if (slipping <= 0f) return;
            switch (now.Rule)
            {
                case HouseRule.Crouching: isLow = true; break;
                case HouseRule.Running: running = 0.2f; break;
                case HouseRule.Pulling when slipping > 2.9f: rules.Tug(seeker); break;
                default: isJumping = slipping > 2.5f; break;
            }
        }

        // Too small a thing to walk for here: it counts as done.
        void Ring() => rules.Now.HasRung = true;

        void Carry(HuntState now, int seeker, bool isScared, float toHost)
        {
            if (time < 12f || now.Phase != HuntPhase.Playing) return;
            // After the first search they carry the candle and the camera.
            if (now.Candle.Holder < 0 && !now.IsLit && now.Burns == HuntRules.CandleTime && time < 60f && Vector3.Distance(at[seeker], now.Candle.Place) < 5f) Give(seeker, HuntItem.Candle);
            if (now.Camera.Holder < 0 && Vector3.Distance(at[seeker], now.Camera.Place) < 5f && HuntRules.Of(ref now, 1 - seeker).Item == HuntItem.None) Give(1 - seeker, HuntItem.Camera);
            for (int i = 0; i < 2; i++)
            {
                HuntItem item = HuntRules.Of(ref now, i).Item;
                bool knowsNow = time - knows < 1f;
                if (item == HuntItem.Candle && now.Burns > 0f && now.Rule != HouseRule.Candle && now.IsLit != (time - knows < 6f && toHost < 5f) && Luck(0.1f)) wishes[i].Items++;
                if (item == HuntItem.Camera && now.Shots > 0 && knowsNow && toHost < 3f && now.Frozen <= 0f && Luck(0.03f)) wishes[i].Items++;
            }
        }

        // Whoever hangs points him out now and then, and rattles when he is close to the other one.
        void LookOut(HuntState now, int seeker, float toHost)
        {
            if (Luck(pair.Hears * 0.3f * Delta)) knows = time;
            if (pair.HasBuddy || toHost > 5f || now.RattleIn > 0f || !Luck(pair.Hears * 0.5f * Delta)) return;
            wishes[1 - seeker].Portrait = (byte)chance.Next(4);
            wishes[1 - seeker].Rattles++;
        }

        void Give(int i, HuntItem item)
        {
            ref HuntPlayer me = ref HuntRules.Of(ref rules.Now, i);
            if (me.Item != HuntItem.None) return;
            me.Item = item;
            HuntRules.Thing(ref rules.Now, item).Holder = (sbyte)i;
        }

        void Show(bool isLow, bool isJumping, float ahead, float up)
        {
            for (int i = 0; i < 2; i++) hall.Bodies[i] = new HuntBody { Place = at[i], Eye = at[i] + Vector3.up * (i == 0 ? 1.76f : isLow ? 0.6f : 1.4f), Look = hall.Bodies[i].Look, IsLow = isLow && i == 1, InAir = isJumping };
        }

        void Face(int i, Vector3 to, bool isLow)
        {
            Vector3 way = to - hall.Bodies[i].Eye;
            if (way.sqrMagnitude < 0.0001f) way = Vector3.forward;
            hall.Bodies[i].Look = way.normalized;
        }
    }

    // Two rounds after each other are never alike.
    static void CheckRounds(Hall hall, HuntGround ground)
    {
        var rules = new HuntRules(hall, ground, 5);
        var wishes = new HuntWish[2];
        var changes = new int[5];
        wishes[0].Starts++;
        rules.Step(hall.Bodies, wishes, 0.05f);
        for (int i = 0; i < 1000; i++)
        {
            HuntSpot[] keys = rules.Keys;
            HuntChange change = HuntRules.ChangeOf(rules.Now.Seed);
            changes[(int)change]++;
            rules.Now.Phase = HuntPhase.Over;
            wishes[0].Starts++;
            rules.Step(hall.Bodies, wishes, 0.05f);
            if (HuntRules.ChangeOf(rules.Now.Seed) == change || rules.Keys.Count(k => keys.Any(old => old.Place == k.Place)) > 2) throw new Exception("Twice the same round.");
        }
        Console.WriteLine($"1000 rounds in a row, never the same twice, changes {string.Join(" ", changes)}");
    }

    public static void Main(string[] args)
    {
        int count = args.Length > 0 ? int.Parse(args[0]) : 400;
        foreach (string setting in args.Skip(1).Where(a => a.Contains("=")))
        {
            string[] parts = setting.Split('=');
            typeof(HuntRules).GetField(parts[0]).SetValue(null, float.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture));
        }
        var hall = new Hall();
        var shared = new HuntGround(hall, HuntRules.Starts[0]);
        var way = new HuntGround(hall, HuntRules.Starts[0]);
        Console.WriteLine($"{shared.Count} cells, landing {(shared[shared.At(HuntRules.HostStart)].y > 5f ? "reached" : "NOT REACHED")}, cloakroom {shared[shared.At(HuntRules.Hook)]}");
        foreach (HuntSpot spot in HuntRules.Spots)
        {
            Vector3 stand = shared[shared.At(new Vector3(spot.Place.x, spot.Place.y > 5f ? 5.4f : 0f, spot.Place.z))];
            float far = new Vector2(stand.x - spot.Place.x, stand.z - spot.Place.z).magnitude;
            if (far > 1.5f) Console.WriteLine($"Nowhere to stand for {spot.Place}: {far:0.0} m");
        }
        CheckRounds(hall, shared);
        var chosen = new Dictionary<Vector3, int>();
        for (uint seed = 1; seed <= 2000; seed++) foreach (HuntSpot spot in HuntRules.Choose(seed)) chosen[spot.Place] = chosen.TryGetValue(spot.Place, out int n) ? n + 1 : 1;
        Console.WriteLine($"{chosen.Count} of {HuntRules.Spots.Length} places used in 2000 rounds, from {chosen.Values.Min()} to {chosen.Values.Max()} times");

        Pair[] pairs =
        {
            new Pair { Name = "new pair", Watches = 0.5f, Calls = 0.4f, Slips = 0.5f, Searches = 16f, Understands = 0.4f, Hears = 1.2f },
            new Pair { Name = "third evening", Watches = 0.75f, Calls = 0.75f, Slips = 0.2f, Searches = 10f, Understands = 0.8f, Hears = 2f },
            new Pair { Name = "never looks", Watches = 0f, Calls = 0f, Slips = 0.5f, Searches = 14f, Understands = 0.5f, Hears = 0.3f },
            new Pair { Name = "alone, new", Watches = 0.03f, Calls = 0.5f, Slips = 0.5f, Searches = 13f, Understands = 0.6f, Hears = 1.2f, HasBuddy = true },
        };
        foreach (Pair pair in pairs)
        {
            var ends = new List<HuntState>();
            for (int i = 1; i <= count; i++) ends.Add(new Round(hall, shared, way, pair, i).Play());
            if (args.Contains("places"))
                foreach (HuntSpot spot in HuntRules.Spots)
                {
                    int asked = 0, found = 0;
                    foreach (HuntState end in ends)
                    {
                        int k = Array.FindIndex(HuntRules.Choose(end.Seed), s => s.Place == spot.Place);
                        if (k < 0) continue;
                        asked++;
                        if ((end.Found & 1 << k) != 0) found++;
                    }
                    Vector3 stand = shared[shared.At(new Vector3(spot.Place.x, spot.Place.y > 5f ? 5.4f : 0f, spot.Place.z))];
                    Console.WriteLine($"  {spot.Kind,-5} {spot.Place,-24} found {found} of {asked}, stands at {stand}");
                }
            float Share(HuntEnd end) => ends.Count(e => e.End == end) * 100f / count;
            var won = ends.Where(e => e.End == HuntEnd.Free).ToList();
            Console.WriteLine($"{pair.Name,-14} free {Share(HuntEnd.Free),3:0}%  midnight {Share(HuntEnd.Midnight),3:0}%  twice {Share(HuntEnd.Twice),3:0}%  forgotten {Share(HuntEnd.Forgotten),3:0}%"
                + $"  keys {ends.Average(e => HuntRules.CountOf(e.Found)):0.0}  caught {ends.Average(e => (float)e.Catches):0.0}  broken {ends.Average(e => (float)(e.Nerd.Broken + e.Big.Broken)):0.0}  left when lost {ends.Where(e => e.End != HuntEnd.Free).Select(e => e.Left).DefaultIfEmpty().Average():0} s"
                + $", when free {won.Select(e => e.Left).DefaultIfEmpty().Average():0} s  stars {ends.Average(e => (float)e.Stars):0.0}");
        }
    }
}
