using System;
// The way to dinner on the plan: Sim.sh
static class Sim
{
    static void Must(bool isRight, string what) { if (!isRight) throw new Exception(what); }
    static void Main()
    {
        for (int hour = 18; hour <= 24; hour++)
        {
            Must(CastleRules.Behind(0, 1, hour, out int port) == 12 && port == 2, "right is not the dining hall at " + hour);
            Must(CastleRules.Behind(12, 2, hour, out port) == 0 && port == 1, "the way back is not right at " + hour);
            string way = "";
            for (int room = 0; room < 12; room++)
            {
                if (room == 10) continue;
                for (int p = 0; p < CastleRules.Ports(room); p++) if (!(room == 0 && p == 1)) Must(CastleRules.Behind(room, p, hour, out _) != 12, $"a second way in room {room} at {hour}");
                int at = room, doors = 0;
                for (; at != 12; doors++) { Must(doors < 12, $"no way from {room} at {hour}"); at = CastleRules.Behind(at, CastleRules.WayToTable(at, hour), hour, out _); }
                way += " " + doors;
            }
            Console.WriteLine($"{hour}: doors to the table from each room{way}");
        }
        foreach (bool isSet in new[] { false, true })
            for (int room = 0; room < 12; room++)
            {
                if (room == 10) continue;
                var s = new CastleState { Room = room, Needed = 3, Solved = isSet ? 14 : 0, Clock = 23.9f, Hour = 23, Struck = 23, IsBegun = true };
                var rules = new CastleRules(s);
                float swung = 0f, across = -4f, t = 0f, struck = -1f;
                int was = -1;
                for (; t < 90f && !(s.Room == 12 && s.Port < 0); t += 0.05f)
                {
                    if (s.Struck < 24) { rules.Ask(0, 1); Must(s.Port != 1 || room != 0, "open before midnight"); }
                    else if (struck < 0f) struck = t;
                    if (s.Struck >= 24 && s.Port < 0 && s.Room != 0) rules.Ask(s.Room, CastleRules.WayToTable(s.Room, s.Hour));
                    if (s.Port >= 0 && s.Port != was) across = -4f;
                    was = s.Port;
                    swung = Math.Clamp(swung + (s.IsOpen ? 0.05f : -0.05f) / 2.4f, 0f, 1f);
                    if (s.Port >= 0 && swung > 0.4f && s.IsOpen) across = Math.Min(4f, across + 2.3f * 0.05f);
                    rules.Tick(0.05f, swung <= 0f, Math.Abs(across) < 2.5f, Math.Abs(across) < 0.6f, across > 0f, across > 0f, room == 0);
                }
                Must(s.Room == 12, $"stuck from room {room}");
                if (!isSet) Console.WriteLine($"from room {room}: at the table {t - struck:0.0} s after the first stroke");
                else if (room == 0) Must(struck < 1.5f, "the clock does not hurry");
            }
        Console.WriteLine("all right");
    }
}
