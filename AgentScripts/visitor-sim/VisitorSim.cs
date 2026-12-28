using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

// See visitor-sim.sh.
public static class VisitorSim
{
    const float Frame = 1f / 60f;
    const int Size = 460;

    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

    static readonly RoomPlan.Lamp[] lamps = { new RoomPlan.Lamp("Key", "#fff0dc", V(1.4f, 2.8f, 2.8f), 12f, 26f), new RoomPlan.Lamp("Rim", "#c0d0ff", V(-2.4f, 2.4f, 0.2f), 12f, 16f) };

    public static void Main(string[] args)
    {
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        foreach (GameObject one in VisitorModels.All()) Console.WriteLine($"{one.name}: {one.All().Where(g => g.Mesh != null).Sum(g => g.Mesh.triangles.Length / 3)} triangles; {string.Join(", ", one.All().Where(g => g.Mesh != null).Select(g => $"{g.name} {g.Mesh.triangles.Length / 3}"))}");
        var all = Enumerable.Range(1, 400).Select(seed => (uint)seed * 7717u).ToArray();
        int came = 0, twice = 0, evenings = 0;
        var kinds = new int[4];
        foreach (uint seed in all)
        {
            var state = new VisitorState();
            for (int night = 1; night < 12; night++)
            {
                VisitorKind now = VisitorRules.WhoComes(seed, night, state.Last, new VisitorBook(), true);
                if (night >= VisitorRules.From) evenings++;
                if (now == VisitorKind.None) continue;
                came++;
                kinds[(int)now]++;
                if (now == state.Last) twice++;
                state.Last = now;
            }
        }
        Console.WriteLine($"{came} of {evenings} evenings, {string.Join("/", kinds.Skip(1))}, {twice} times the same twice");
        for (int players = 1; players <= 4; players++) Games(players);
        Teller(args[0]);
        Photographer(args[0]);
        Things(args[0]);
    }

    static T Copy<T>(T of) => System.Text.Json.JsonSerializer.Deserialize<T>(System.Text.Json.JsonSerializer.Serialize(of, fields), fields);
    static readonly System.Text.Json.JsonSerializerOptions fields = new System.Text.Json.JsonSerializerOptions { IncludeFields = true };

    // Whole games of a hundred evenings. The game is left and loaded again halfway through visits, and then everybody may have another body. Nobody gets a card twice, or draws twice in one evening.
    static void Games(int players)
    {
        const int games = 1000, nights = 100;
        var random = new System.Random(players);
        int visits = 0, wrong = 0, loads = 0, same = 0, complete = 0, passed = 0, few = 0, chips = 0;
        for (int game = 0; game < games; game++)
        {
            var kept = new VisitorKept();
            string[] people = Enumerable.Range(0, players).Select(i => "person " + i).ToArray();
            Dictionary<string, HashSet<int>> had = people.ToDictionary(p => p, _ => new HashSet<int>());
            VisitorKind last = VisitorKind.None;
            for (int night = 1; night <= nights; night++)
            {
                (VisitorState state, VisitorBook book) = (kept.State, kept.Book);
                VisitorKind first = VisitorKind.None;
                var drew = new Dictionary<string, int>();
                // Now and then somebody does not play along this evening.
                string away = random.Next(2) == 0 ? "person " + random.Next(players) : "";
                bool isLeft;
                do
                {
                    isLeft = false;
                    bool may = people.Any(p => p != away && VisitorRules.MayDraw(book, p, night));
                    if (may != people.Any(p => p != away && had[p].Count < VisitorRules.Count && !drew.ContainsKey(p))) wrong++;
                    VisitorKind kind = VisitorRules.WhoComes((uint)(game * 7717 + 3), night, state.Last, book, may);
                    if (drew.Count == 0) first = kind;
                    if (kind == VisitorKind.Teller && !may || drew.Count > 0 && kind != (may ? VisitorKind.Teller : VisitorKind.None)) wrong++;
                    VisitorRules.Begin(state, book, night, kind);
                    if (kind == VisitorKind.None) break;
                    state.Step = VisitorStep.Stands;
                    if (kind == VisitorKind.Teller)
                    {
                        visits += drew.Count == 0 ? 1 : 0;
                        for (int body = 0; body < players; body++)
                        {
                            string who = people[body];
                            if (who == away) continue;
                            if (!VisitorRules.MayDraw(book, who, night))
                            {
                                passed += drew.ContainsKey(who) ? 0 : 1;
                                continue;
                            }
                            if (random.Next(8) == 0)
                            {
                                isLeft = true;
                                break;
                            }
                            VisitorRules.Draw(state, book, (uint)game, body, who);
                            int[] lie = state.Cards.Where(c => c >= 0).ToArray();
                            int left = VisitorRules.Count - had[who].Count;
                            if (left < 3) few++;
                            if (lie.Length != Math.Min(3, left) || lie.Distinct().Count() != lie.Length || lie.Any(had[who].Contains)) wrong++;
                            int which;
                            do which = random.Next(3); while (state.Cards[which] < 0);
                            VisitorRules.Give(state, book, who, which);
                            if (!had[who].Add(state.Cards[which]) || !drew.TryAdd(who, state.Cards[which]) || state.Held[body] != state.Cards[which]) wrong++;
                        }
                    }
                    if (!isLeft) (state.Last, state.Step) = (state.Kind, VisitorStep.None);
                    // Kept and loaded, and everybody sits somewhere else.
                    VisitorRules.Undo(state);
                    if (isLeft && state.Evening != night - 1) wrong++;
                    kept = Copy(kept);
                    (state, book) = (kept.State, kept.Book);
                    people = people.OrderBy(_ => random.Next()).ToArray();
                    loads += isLeft ? 1 : 0;
                } while (isLeft);
                if (first != VisitorKind.None && first == last) wrong++;
                if (first != VisitorKind.None) last = first;
                for (int body = 0; body < players; body++)
                {
                    VisitorRules.Know(state, book, body, people[body]);
                    if (state.Held[body] != (drew.TryGetValue(people[body], out int card) ? card : -1) || VisitorState.Has(state.Chips, body) != had[people[body]].Contains((int)VisitorCard.Chip)) wrong++;
                }
                same += drew.Count - drew.Values.Distinct().Count();
            }
            complete += people.Count(p => had[p].Count == VisitorRules.Count);
            chips += kept.Book.Pages.Count(p => p.HasChip);
        }
        Console.WriteLine($"{players} players: {wrong} wrong; {visits / (float)games:0.0} visits a game, {loads} times left halfway, {same} times the same card for two in one visit, {few} deals of one or two cards, {passed} times passed over, {complete} of {games * players} had them all, {chips / (float)games:0.0} chips a game");
    }

    static Color[,] sheet;
    static int shown;

    static void Begin(int across, int rows) => (sheet, shown) = (new Color[across * Size, rows * Size], 0);

    static void Shot(List<(GameObject, Vector3, Quaternion)> things, Vector3 eye, Vector3 to, float view)
    {
        Color[,] picture = Look.Draw(Look.SoupOf(things), lamps, eye, to, view, 0f, Size, Size);
        int across = sheet.GetLength(0) / Size;
        for (int x = 0; x < Size; x++) for (int y = 0; y < Size; y++) sheet[shown % across * Size + x, shown / across * Size + y] = picture[x, y];
        shown++;
    }

    static VisitorMoment At(VisitorStep step, float since, float time, Vector3 looks, int pick = -1, float sincePick = 99f, int card = -1, int other = -1, int third = -1)
    {
        float t = step == VisitorStep.Enters ? since / VisitorRules.Comes : step == VisitorStep.Leaves ? since / VisitorRules.Goes : 0f, far = Mathf.SmoothStep(0f, 1f, step == VisitorStep.Enters ? 1f - t : t);
        return new VisitorMoment { Step = step, Since = since, Time = time, LooksAt = looks, Gone = far * VisitorMoment.Way, At = V(0f, 0f, -far * VisitorMoment.Way), Walks = Mathf.Sin(t * Mathf.PI), Pick = pick, SincePick = sincePick, Cards = Enumerable.Range(0, 3).Select(i => i == pick ? card : i == (pick == 0 ? 1 : 0) ? other : third).ToArray() };
    }

    // The second soup has only what is on.
    static List<(GameObject, Vector3, Quaternion)> Seen(GameObject figure, VisitorMoment now, string[] hidden)
    {
        foreach (GameObject part in figure.All()) if (Array.IndexOf(hidden, part.name) >= 0) part.transform.localPosition = V(0f, -50f, 0f);
        return new List<(GameObject, Vector3, Quaternion)> { (figure, Vector3.zero, Quaternion.identity) };
    }

    static void Teller(string folder)
    {
        GameObject figure = Model.Saved[VisitorModels.Teller];
        var room = new GameObject("Room").transform;
        figure.transform.SetParent(room, false);
        var body = new TellerBody(figure.transform);
        Vector3 player = V(1.1f, 1.6f, 1.9f), eye = V(0.9f, 1.62f, 1.9f);
        string[] Hidden(VisitorMoment now) => Enumerable.Range(0, VisitorRules.Count).Where(i => now.Pick < 0 || !now.Cards.Contains(i) || now.Cards[now.Pick] != i && now.SincePick < 1.75f || now.SincePick < 1.1f).Select(i => "Face " + i).Concat(Enumerable.Range(0, 3).Where(i => now.Pick >= 0 && now.Cards[i] < 0).Select(i => "Card " + i)).ToArray();
        void Take(VisitorMoment now, Vector3 from, Vector3 to, float view)
        {
            for (int i = 0; i < 30; i++) body.Pose(now, Frame);
            Shot(Seen(figure, now, Hidden(now)), from, to, view);
        }
        Begin(4, 2);
        Take(At(VisitorStep.Enters, 1.7f, 10f, player), eye + V(0f, 0f, -0.8f), V(0f, 1.2f, -1.2f), 50f);
        Take(At(VisitorStep.Stands, 1.2f, 11f, player), eye, V(0f, 1.15f, 0f), 62f);
        Take(At(VisitorStep.Stands, 5f, 15.2f, player), eye, V(0f, 1.15f, 0f), 62f);
        Take(At(VisitorStep.Stands, 5f, 15.9f, player), V(-1.6f, 1.5f, 1.5f), V(0f, 1.1f, 0f), 62f);
        Take(At(VisitorStep.Stands, 8f, 19f, player, 2, 0.6f, 5, 1, 2), eye, V(0f, 1.25f, 0.2f), 50f);
        Take(At(VisitorStep.Stands, 10f, 21f, player, 0, 3f, 2, 7, 5), V(0.5f, 1.62f, 1.5f), V(0f, 1.15f, 0.4f), 45f);
        Take(At(VisitorStep.Stands, 10f, 21.4f, player, 2, 3f, 6, 3), eye, V(0f, 1.15f, 0.3f), 50f);
        Take(At(VisitorStep.Stands, 10f, 22f, player), V(1.8f, 1.4f, -1.4f), V(0f, 1.1f, 0f), 60f);
        Look.Write($"{folder}/teller.png", sheet);
        Begin(4, 2);
        for (int card = 0; card < VisitorRules.Count; card++) Take(At(VisitorStep.Stands, 10f, 21f, player, 1, 3f, card), V(0.3f, 1.55f, 1.25f), V(0.05f, 1.3f, 0.5f), 32f);
        Look.Write($"{folder}/teller-cards.png", sheet);
        Reach(figure, (now, delta) => body.Pose(now, delta), 8, player);
    }

    static void Photographer(string folder)
    {
        GameObject figure = Model.Saved[VisitorModels.Photographer];
        var room = new GameObject("Room").transform;
        figure.transform.SetParent(room, false);
        var body = new PhotographerBody(figure.transform);
        Vector3 player = V(1.1f, 1.6f, 2.2f), eye = V(0.9f, 1.62f, 2f);
        void Take(VisitorMoment now, Vector3 from, Vector3 to, float view)
        {
            for (int i = 0; i < 60; i++) body.Pose(now, Frame);
            Shot(Seen(figure, now, new string[0]), from, to, view);
        }
        Begin(4, 2);
        Take(At(VisitorStep.Enters, 1.4f, 10f, player), eye + V(0f, 0f, -0.8f), V(0f, 1.1f, -1.5f), 50f);
        Take(At(VisitorStep.Enters, 2f, 10f, player), eye + V(0f, 0f, -0.8f), V(0f, 1f, -0.8f), 55f);
        Take(At(VisitorStep.Stands, 5f, 15f, player), eye, V(0f, 1.05f, 0f), 60f);
        Take(At(VisitorStep.Stands, 6f, 15.9f, V(-1.5f, 1.6f, 2f)), V(-2f, 1.5f, 1.2f), V(0f, 1.05f, 0f), 58f);
        Take(At(VisitorStep.Stands, 11.6f, 21f, V(0f, 1.6f, 2.4f)), V(0.1f, 1.62f, 1.7f), V(0f, 1.5f, 0f), 45f);
        Take(At(VisitorStep.Stands, 9f, 19f, player), V(-2f, 1.5f, -1.4f), V(0f, 1f, 0f), 58f);
        Take(At(VisitorStep.Stands, 9f, 19f, V(0f, 1.6f, 3f)), V(-0.75f, 1.45f, 0.9f), V(-0.25f, 1.25f, 0.1f), 45f);
        Take(At(VisitorStep.Leaves, 1f, 22f, player), eye, V(0f, 1.05f, -0.4f), 55f);
        Look.Write($"{folder}/photographer.png", sheet);
        Reach(figure, (now, delta) => body.Pose(now, delta), 2, player);
    }

    static void Things(string folder)
    {
        Begin(4, 1);
        void Take(string name, Vector3 from, Vector3 to, float view) => Shot(new List<(GameObject, Vector3, Quaternion)> { (Model.Saved[name], Vector3.zero, Quaternion.identity) }, from, to, view);
        Take(VisitorModels.Stranger, V(0.2f, 1.6f, 2.6f), V(0f, 1.1f, 0f), 50f);
        Take(VisitorModels.Stranger, V(-0.8f, 1.75f, 1.3f), V(-0.1f, 1.65f, 0f), 42f);
        Take(VisitorModels.Frame, V(0.2f, 0f, 1.2f), V(0f, 0.05f, 0f), 50f);
        Take(VisitorModels.Shoes, V(0.45f, 0.75f, 0.75f), V(0f, 0f, 0f), 45f);
        Look.Write($"{folder}/things.png", sheet);
    }

    // The fastest hand, and what goes through the floor.
    static void Reach(GameObject figure, Action<VisitorMoment, float> pose, int hands, Vector3 player)
    {
        Transform[] all = figure.All().Where(g => g.name.StartsWith("Hand ")).Select(g => g.transform).ToArray();
        Vector3[] before = null;
        float fast = 0f, at = 0f, low = 1f;
        for (float t = 0f; t < 24f; t += Frame)
        {
            bool isIn = t >= VisitorRules.Comes, isOut = t >= 20f;
            float pick = t - 12f;
            VisitorMoment now = At(isOut ? VisitorStep.Leaves : isIn ? VisitorStep.Stands : VisitorStep.Enters, isOut ? Mathf.Min(t - 20f, VisitorRules.Goes) : isIn ? t - VisitorRules.Comes : t, 100f + t, player, hands == 8 && pick > 0f && pick < VisitorRules.Shows ? 1 : -1, pick, 3, 1, 5);
            pose(now, Frame);
            Vector3[] places = all.Select(h => h.position).ToArray();
            if (before != null) for (int i = 0; i < all.Length; i++) if ((places[i] - before[i]).magnitude / Frame > fast) (fast, at) = ((places[i] - before[i]).magnitude / Frame, t);
            before = places;
            foreach (Transform foot in figure.All().Where(g => g.name.StartsWith("Foot ")).Select(g => g.transform)) low = Mathf.Min(low, foot.position.y);
        }
        Console.WriteLine($"{figure.name}: fastest hand {fast:0.0} m/s at {at:0.0}, lowest foot {low * 100f:0.0} cm");
    }
}
