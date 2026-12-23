import {edit} from './e.mjs';
edit('Assets/Editor/CastleSetup.cs',[[`        RoomProps.Build();
`,`        RoomProps.Build();
        RoomThings.Build();
`]]);
edit('Assets/Editor/RoomPuzzleSetup.cs',[
[`    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
`,`    static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    static Vector2 H(float x, float y) => new Vector2(x, y);
`],
[`    // ---- The rooms

    static void Library(Room room)`,`    // A paper with something written on it. Read from its -z.
    static void Note(Transform parent, string name, Vector3 at, Quaternion turn, Vector2 size, Written.Hand by, string words, float letters)
    {
        Transform paper = Put(RoomProps.Paper, parent, at, turn);
        (paper.name, paper.localScale) = (name, V(size.x, size.y, 1f));
        Write(parent, name + ", words", at + turn * V(0f, 0f, -0.003f), turn, Drawing.Words, by, words, letters, size.x * 0.86f);
    }

    // ---- The rooms

    // Three red books on every wall upstairs but the two at the clock and the stairs, one low, one in the middle and one high.
    static void LibraryAbove(Room room, LibraryGame game)
    {
        const float up = 4.7f, front = 8.07f, foot = 0.16f, step = 0.44f, bay = 1.2f;
        Transform own = game.transform, things = Group(room, "Things");
        game.Red = new Transform[(LibraryRules.LastWall - LibraryRules.FirstWall + 1) * 3];
        for (int i = 0; i < game.Red.Length; i++)
        {
            int wall = LibraryRules.FirstWall + i / 3, shelf = i % 3;
            Quaternion way = Quaternion.Euler(0f, wall * 45f, 0f), inward = way * Quaternion.Euler(0f, 180f, 0f);
            float along = ((shelf + wall + 2) % 3 - 1) * bay, high = foot + (1 + shelf * 2) * step;
            game.Red[i] = Put(RoomThings.RedBook, own, way * V(along, up + high, front), inward);
            // Taller than the book, so that nobody has to bend or aim.
            float bottom = shelf == 0 ? 0.35f : shelf == 1 ? 1.2f : 2.2f, top = shelf == 0 ? 1.12f : shelf == 1 ? 2f : 2.8f;
            BoxCollider touch = Box(own, "Touch red book", way * V(along, up + (bottom + top) / 2f, front + 0.05f), V(0.6f, top - bottom, 0.16f), inward);
            Touch(touch.gameObject, game, LibraryGame.RedFrom + i);
        }
        game.Arrow = Put(RoomThings.Needle, own, V(0f, 2.6f, 0f), Quaternion.identity);
        game.Dots = Enumerable.Range(1, 3).Select(i => Of(game.Arrow, "Light " + i).gameObject).ToArray();
        game.Star = Place(own, "Needle light", V(0f, 3.3f, 0f), Quaternion.identity).gameObject.AddComponent<Light>();
        (game.Star.type, game.Star.color, game.Star.range, game.Star.intensity, game.Star.shadows) = (LightType.Point, new Color(1f, 0.8f, 0.45f), 3.5f, 2f, LightShadows.None);
        game.Low = new[] { "Table light right", "Table light left", "Shelf light left", "Shelf light right", "Shelf light stairs" }.Select(n => Of(Group(room, "Lamps"), n).GetComponent<Light>()).ToArray();

        game.GlobeWorld = Of(Thing(room, "Library globe"), "World");
        Box(own, "Touch the globe", V(3.2f, 1.05f, 1.9f), V(1.02f, 0.9f, 1.02f), game, LibraryGame.Globe);
        game.OldClockAt = Box(own, "Touch the old clock", V(0f, up + 1.2f, 7.93f), V(0.72f, 1.7f, 0.08f), game, LibraryGame.OldClock).transform;
        Vector3 pile = Quaternion.Euler(0f, 315f, 0f) * V(0.6f, up, 7.5f);
        game.PileAt = AllOf(things, "Library pile").OrderBy(p => (p.localPosition - pile).sqrMagnitude).First();
        Box(own, "Touch the pile", pile + V(0f, 0.3f, 0f), V(0.46f, 0.6f, 0.46f), game, LibraryGame.Pile);
        game.Thrown = Put("Library book", own, Vector3.zero, Quaternion.identity);

        // On the posts between the shelves, before the books.
        Quaternion door = Quaternion.Euler(0f, 180f, 0f), second = Quaternion.Euler(0f, 90f, 0f);
        Note(own, "Rules of the library", door * V(-0.6f, up + 1.62f, 8.02f), door, H(0.34f, 0.42f), Written.Hand.Neat, "Rules. 1: One looks down. 2: One gets the book. 3: Nobody asks who else is reading.", 0.0031f);
        Note(own, "Late book", second * V(1.8f, up + 1.5f, 8.02f), second, H(0.3f, 0.32f), Written.Hand.Round, "I brought the book back late. They kept me instead.", 0.003f);
    }

    static void Library(Room room)`],
[`        game.Map.gameObject.SetActive(false);
`,`        game.Map.gameObject.SetActive(false);
        LibraryAbove(room, game);
`],
[`        Box(game.transform, "Touch the lever", lever.localPosition + V(0f, 0.2f, 0f), V(0.36f, 0.36f, 0.36f), game, 0);
`,`        Box(game.transform, "Touch the lever", lever.localPosition + V(0f, 0.2f, 0f), V(0.36f, 0.36f, 0.36f), game, 0);
        // The small clocks that both can reach. The first one is right and stands still for good.
        const float lowest = 1.2f, highest = 2.15f;
        int[] small = Enumerable.Range(1, ClockRoom.SmallClocks.Length - 1).Where(i => ClockRoom.SmallClocks[i].At.y > lowest && ClockRoom.SmallClocks[i].At.y < highest).ToArray();
        game.Small = Array.ConvertAll(small, i => Of(shell, "Small minute hand " + (i + 1)));
        for (int i = 0; i < small.Length; i++)
        {
            ClockRoom.SmallClock clock = ClockRoom.SmallClocks[small[i]];
            Quaternion turn = Quaternion.Euler(0f, clock.Turn, 0f);
            float wide = Mathf.Max(clock.Size * 2.2f, 0.4f);
            Touch(Box(game.transform, "Touch a small clock", clock.At + turn * V(0f, 0f, clock.Size * 0.2f + 0.05f), V(wide, wide, clock.Size * 0.4f + 0.1f), turn).gameObject, game, ClockGame.ClockFrom + i);
        }
        // Before the glass and behind the hands. The wall around the dial hides him until he comes.
        game.Shadow = Put(RoomThings.Shadow, game.transform, V(3.4f, 5.3f, 7.15f), Quaternion.identity);

        // Below the platform, where one waits for the other.
        Quaternion below = Quaternion.Euler(0f, -15f, 0f);
        Touch(Box(game.transform, "Listen here", below * V(0f, 1.4f, 6.93f), V(0.7f, 0.9f, 0.08f), below).gameObject, game, ClockGame.Ear);
        Quaternion further = Quaternion.Euler(0f, -9f, 0f);
        Note(game.transform, "Minute", further * V(0f, 1.45f, 6.85f), further, H(0.34f, 0.34f), Written.Hand.Faded, "I only sat down for a minute. It is still that minute.", 0.0034f);
        Quaternion beside = Quaternion.Euler(0f, 9f, 0f);
        Note(game.transform, "Seven", beside * V(0f, 4.8f, 6.85f), beside, H(0.3f, 0.36f), Written.Hand.Neat, "Breakfast is at seven. Seven is when we say so.", 0.0034f);
`],
[`        Box(yellow, "Look at it", V(0f, 0f, 0.06f), V(0.9f, 1.1f, 0.06f), game, GalleryGame.Yellow);
`,`        Box(yellow, "Look at it", V(0f, 0f, 0.06f), V(0.9f, 1.1f, 0.06f), game, GalleryGame.Yellow);
        // The ones at eye level that both can touch. The yellow one keeps to itself.
        const float tooHigh = 2.3f;
        game.Low = Enumerable.Range(0, sitters.Length).Where(i => sitters[i].localPosition.y < tooHigh && sitters[i].name != yellow.name).ToArray();
        foreach (int i in game.Low) Box(sitters[i], "Touch the portrait", V(0f, -0.1f, 0.07f), V(0.8f, 1f, 0.12f), game, GalleryGame.Sitter + i);
        // On the stain below the loose corner of the carpet.
        game.BelowCarpet = Place(game.transform, "Below the carpet", V(0.88f, 0.012f, -9.98f), Quaternion.Euler(0f, 30f, 0f));
        Put("Puzzle photo", game.BelowCarpet, Vector3.zero, Quaternion.identity);
        Box(game.BelowCarpet, "Touch", V(0f, 0.06f, 0f), V(0.55f, 0.14f, 0.55f), game, GalleryGame.Carpet);
        // The empty chair at both suppers.
        game.Late = AllOf(things, "Portrait gallery supper").Select(s => Put(RoomThings.Guest, s, V(0.48f, 0f, 0.052f), Quaternion.identity).gameObject).ToArray();
        game.Candle = Of(Group(room, "Lamps"), "Candle light").GetComponent<Light>();
        Box(game.transform, "Touch the candles", V(2.3f, 0.45f, 9.9f), V(0.7f, 0.9f, 0.7f), game, GalleryGame.Candles);
        foreach (Transform bench in AllOf(things, "Portrait gallery bench")) Box(bench, "Touch the cushion", V(0f, 0.46f, 0f), V(1.2f, 0.12f, 0.45f), game, GalleryGame.Bench);
        Quaternion wall = Quaternion.Euler(0f, 90f, 0f);
        Note(game.transform, "Do not feed", V(3.42f, 1.3f, -3.2f), wall, H(0.3f, 0.36f), Written.Hand.Neat, "Please do not feed the portraits. They had a guest.", 0.0034f);
`],
]);
