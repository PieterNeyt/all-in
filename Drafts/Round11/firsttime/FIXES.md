# firsttime: what a new player has to be told
Against Drafts/Round11/Merged. Only words and hints; the reasons are in WALK.md with the same numbers. Nothing in Bags, Night, Hunter or GeraldShop.

## 1. The key: a locked door says that it is in the room
### Assets/Scripts/Night/House.cs

OLD
```
            door.Door.Answer = Behind(door.Room, door.Port, out _) == NightRing.Stone ? "Nothing but stone behind it." : "Locked.";
```
NEW
```
            int behind = Behind(door.Room, door.Port, out _);
            door.Door.Answer = behind == NightRing.Stone ? "Nothing but stone behind it." : door.Room == NightRing.Bedroom && isLocked ? "Locked. The key must be somewhere in this room." : "Locked.";
            door.Door.Opens = Night.Now.State.Phase == NightPhase.Home && (door.Room == NightRing.Bedroom || behind == NightRing.Bedroom) ? $"Open, and begin night {Night.Now.State.Number + 1}" : "Open";
```

## 2. Opening the door at home begins the next night, and says so
### Assets/Scripts/Door.cs

OLD
```
Prompts.No(Waits) : "Open";
```
NEW
```
Prompts.No(Waits) : Opens;
```

OLD
```
    // Why it does not open yet, although it is not locked.
```
NEW
```
    // What opening it does.
    [NonSerialized] public string Opens = "Open";
    // Why it does not open yet, although it is not locked.
```

## 1. Everybody reads that the key was found, until the door opens
### Assets/Scripts/Night/NightKey.cs

OLD
```
        wasFound = isFound;
```
NEW
```
        wasFound = isFound;
        if (isFound && Crew.Now.IsIn) Crew.Now.Mine.Tell("The key is found. It fits the door.");
```

## 3. What a night is, when it is over, and that the door has to be shut
### Assets/Scripts/Night/NightWords.cs

OLD
```
// The only words of the night on the screen: what somebody says, the money while the door is shut, and which night begins.
```
NEW
```
// The only words of the night on the screen: what somebody says, the money while the door is shut, which night begins and how it ends.
```

OLD
```
NumberTime = 3.5f, Fading
```
NEW
```
NumberTime = 7f, Fading
```

OLD
```
    Text words, money, number;
```
NEW
```
    Text words, money, number, below;
```

OLD
```
        number.font = Fonts.Title;
```
NEW
```
        number.font = Fonts.Title;
        below = Paper.Write(page, "", 22, new Vector2(0f, 88f), new Vector2(Widest, 60f), TextAnchor.MiddleCenter, Bone);
```

OLD
```
        if (phase != NightPhase.Out) return;
        number.text = $"Night {Night.Now.State.Number}";
        sinceNumber = 0f;
```
NEW
```
        if (phase == NightPhase.Out) (number.text, below.text) = ($"Night {Night.Now.State.Number}", $"{Night.Length / 60f:0} minutes until midnight. The great clock strikes every one.\nBe back in your room by then, with the door shut.");
        else if (phase == NightPhase.Home) (number.text, below.text) = ("The night is over", "Gerald buys what you brought.\nThe next night begins when you open the door.");
        else return;
        sinceNumber = 0f;
```

OLD
```
    void Update()
    {
        bool isRead
```
NEW
```
    // Whoever is home does not know why the night goes on: the door is open, or somebody is not there.
    void Advise(NightState state)
    {
        Crew crew = Crew.Now;
        if (!crew.IsIn || state.Phase != NightPhase.Out && state.Phase != NightPhase.Demon || crew.At(crew.Me).Room != Night.Now.Bedroom || Night.Now.IsTied(crew.Me)) return;
        int away = -1;
        foreach (int body in crew.Playing) if (!Night.Now.IsTied(body) && crew.At(body).Room != Night.Now.Bedroom) away = body;
        bool isOpen = House.Now.IsDoorOpen(Night.Now.Bedroom, Night.Now.DoorOut);
        if (isOpen && away < 0 && state.WentOut) crew.Mine.Tell("Shut the door, and the night is over.");
        else if (!isOpen && away >= 0) crew.Mine.Tell($"{Plan.Names[away]} is still out there. The night goes on.");
    }

    void Update()
    {
        bool isRead
```

OLD
```
        money.enabled = state.Phase == NightPhase.Home;
```
NEW
```
        Advise(state);
        money.enabled = Shop.Now.IsTrading && House.Now.Here == Night.Now.Bedroom;
```

OLD
```
        sinceNumber += Time.deltaTime;
        number.enabled = sinceNumber < NumberTime;
        number.color = 
```
NEW
```
        if (!Passage.IsShut) sinceNumber += Time.deltaTime;
        number.enabled = below.enabled = sinceNumber < NumberTime;
        number.color = below.color = 
```

## 4. Tied to the bed: what now, for whoever lies there and for the others
### Assets/Scripts/Night/NightTied.cs

OLD
```
                if (i == Crew.Now.Me) Bring(isNow ? Heads[i] : Beside[i], isNow ? Rests : 0f);
```
NEW
```
                if (i == Crew.Now.Me) Bring(isNow ? Heads[i] : Beside[i], isNow ? Rests : 0f);
                else if (isNow) NetNotice.Show($"{Plan.Names[i]} lies tied to the bed in your room. Somebody has to untie them.");
```

OLD
```
        if (isTied[Crew.Now.Me]) Hold(Crew.Now.Mine, Heads[Crew.Now.Me]);
```
NEW
```
        if (isTied[Crew.Now.Me])
        {
            Hold(Crew.Now.Mine, Heads[Crew.Now.Me]);
            Crew.Now.Mine.Tell("Tied to the bed. Only a friend can untie you.");
        }
```

## 5. The basket says why nothing happens
### Assets/Scripts/Night/Shop.cs

OLD
```
            if (!Goods.IsLoot(Bags.Now.Held(Crew.Now.Me)) || State.IsUp) return "";
            return IsTrading ? "Lay it in the basket" : Prompts.No("Shut the door first");
```
NEW
```
            if (State.IsUp) return "";
            if (!IsTrading) return Prompts.No("Shut the door first");
            if (Goods.IsLoot(Bags.Now.Held(Crew.Now.Me))) return "Lay it in the basket";
            for (int slot = 0; slot < BagRules.Slots; slot++) if (Goods.IsLoot(Bags.Now.InSlot(slot))) return Prompts.No("Take it in your hand first");
            return Prompts.No("He buys what you find out there");
```

## 6. What a tool is for, before it is paid. Of the dynamite he says nothing, as the plan wants
### Assets/Scripts/Night/Ware.cs

OLD
```
    public string Prompt => Shop.Now.PromptFor(Good);
```
NEW
```
    public string Prompt => Shop.Now.PromptFor(Good) + (Shop.Now.IsTrading ? Use(Good) : "");

    static string Use(Good good) => good switch
    {
        Good.Torch => ". Light. He sees it too.",
        Good.Goggles => ". For the dark. They do not last the night.",
        Good.Horn => ". He lets go of anything and runs. Good for two blows.",
        Good.Broom => ". It knocks him down once, and breaks.",
        Good.Spell => ". To read aloud at the sealed door.",
        Good.Welder => ". For the door that is welded shut.",
        Good.Crowbar => ". For the door with the planks.",
        _ => "",
    };
```

## 7. What a locked room needs
### Assets/Scripts/Night/Locks.cs

OLD
```
"Read it aloud", "Sealed")
```
NEW
```
"Read it aloud", "Sealed. It wants to hear the right words")
```

OLD
```
"Burn it open", "Welded shut")
```
NEW
```
"Burn it open", "Welded shut. It takes a welder")
```

OLD
```
"Break the planks", "Boarded up")
```
NEW
```
"Break the planks", "Boarded up. It takes a crowbar")
```

## 7. The right tool, but not in the hand
### Assets/Scripts/Night/RoomLock.cs

OLD
```
    public void Use(Player player) => Locks
```
NEW
```
    // Also for the door behind it.
    static string Why(Locks.Kind kind) => Bags.Now.Held(Crew.Now.Me) != kind.Tool && Bags.Now.Has(Crew.Now.Me, kind.Tool) ? $"Take the {Goods.Of(kind.Tool).Name.ToLowerInvariant()} in your hand" : kind.Is;

    public void Use(Player player) => Locks
```

OLD
```
Prompts.No(kind.Is);
```
NEW
```
Prompts.No(Why(kind));
```

OLD
```
            // The door behind it says the same, and gives way to whoever has the tool.
            House.Now.DoorOf(Room, Port).Waits = now < 0 ? "" : Locks.All[now].Is;

```
NEW
```

```

OLD
```
        int by = IsBusy ? Work.Body : -1;
```
NEW
```
        // The door behind it says the same, and gives way to whoever has the tool.
        House.Now.DoorOf(Room, Port).Waits = now < 0 ? "" : Why(Locks.All[now]);
        int by = IsBusy ? Work.Body : -1;
```

## 8. A hiding place that is not yours says whose it is
### Assets/Scripts/Night/HidePlace.cs

OLD
```
"Too low for you."
```
NEW
```
"Too low for you. The big one fits."
```

OLD
```
"Too narrow for you."
```
NEW
```
"Too narrow for you. The nerd fits."
```

## 9. A large thing says that it takes both arms
### Assets/Scripts/Night/LootThing.cs

OLD
```
Goods.Of(what).Name.ToLowerInvariant(), made
```
NEW
```
Goods.Of(what).Name.ToLowerInvariant() + (Goods.Of(what).Size == Size.Large ? " in both arms" : ""), made
```

## 10. A rug and a portrait do not open: they have something under or behind them
### Assets/Scripts/Night/Stash.cs

OLD
```
Lid == null ? "" : IsOpen ? "Close" : "Open";
```
NEW
```
Lid == null ? "" : Kind == StashKind.Below ? IsOpen ? "Put back" : "Look under" : Kind == StashKind.Behind ? IsOpen ? "Put back" : "Look behind" : IsOpen ? "Close" : "Open";
```

## 11. Whoever comes in later waits for the end of the night, not for a door
### Assets/Scripts/Night/Crew.cs

OLD
```
You join them when the door is shut again.
```
NEW
```
You join them when their night is over.
```

## 12. Talking comes early, and that he hears less of whoever crouches
### Assets/Scripts/Hud.cs

OLD
```
        To("Run", Do.Run, () => Me.Speed.magnitude > 1f),
```
NEW
```
        To("hold: Talk to your friends", Do.Talk, () => Talk.Now != null && Talk.Now.IsListening && Talk.Chosen == Talk.How.Push),
        To("Run", Do.Run, () => Me.Speed.magnitude > 1f),
```

OLD
```
        To("hold: Talk to your friend", Do.Talk, () => Talk.Now != null && Talk.Now.IsListening && Talk.Chosen == Talk.How.Push),

```
NEW
```
        To("Crouch. He hears you less", Do.Crouch, () => Night.Now != null && Night.Now.State.Phase == NightPhase.Out && Me.Speed.magnitude > 1f),

```

## 13. Keys that do nothing in the nights are not in the settings: chain, suitcase, guest book, note, other body, focus, point
### Assets/Scripts/Keys.cs

OLD
```
new Deed("Next page",
```
NEW
```
new Deed("Next slot",
```

OLD
```
new Deed("Page before",
```
NEW
```
new Deed("Slot before",
```

OLD
```
    public static string NameOf(Do what) => deeds[(int)what].Name;
```
NEW
```
    public static string NameOf(Do what) => deeds[(int)what].Name;

    // The others belong to the evening before the nights.
    public static bool IsUsed(Do what) => !(what is Do.Focus or Do.Tug or Do.Point or Do.Case or Do.Book or Do.Note or Do.Body);
```

OLD
```
        foreach (Deed deed in deeds)
            if (deed != deeds[(int)what] && Array.IndexOf(deed.Paths, path) >= 0) return deed.Name;
```
NEW
```
        for (Do other = 0; (int)other < Count; other++)
            if (other != what && IsUsed(other) && Array.IndexOf(deeds[(int)other].Paths, path) >= 0) return NameOf(other);
```

## 13. The same, on the page
### Assets/Scripts/KeysTab.cs

OLD
```
        // Down to the note.
        float rowHigh = Mathf.Min(Highest, (top - 14f - Under - 24f) / (last - first + 1));
```
NEW
```
        var rows = new List<Do>();
        for (Do what = first; what <= last; what++) if (Keys.IsUsed(what)) rows.Add(what);
        // Down to the note.
        float rowHigh = Mathf.Min(Highest, (top - 14f - Under - 24f) / rows.Count);
```

OLD
```
        for (Do what = first; what <= last; what++)
        {
            float high = top - 14f - (what - first) * rowHigh;
```
NEW
```
        foreach (Do what in rows)
        {
            float high = top - 14f - rows.IndexOf(what) * rowHigh;
```

## 14. How to play
### Assets/Scripts/HowPages.cs

OLD
```
"Use what has a word under the dot."
```
NEW
```
"Use what has a word under the dot. Or what is in your hand."
```

OLD
```
"Put down what is in your hand."
```
NEW
```
"Put down what you carry. Big things fill both arms: no running, no cupboards."
```

OLD
```
"Listen to the great clock. Be back in your room before midnight."
```
NEW
```
"A night is five minutes. Be in your room before midnight, with the door shut."
```

OLD
```
"He sees you. Hide where he did not see you go."
```
NEW
```
"He growls when he sees you. Hide where he did not see you go."
```

## 15. Alone he does pause
### Assets/Scripts/Pause.cs

OLD
```
Paper.Write(card, "He does not pause.", 17
```
NEW
```
Paper.Write(card, Session.IsTogether ? "He does not pause." : "For now, even he stands still.", 17
```

## 16. The lobby: no code that cannot be had, and why a choice does nothing
### Assets/Scripts/Net/Lobby.cs

OLD
```
"BRING A FRIEND"
```
NEW
```
"BRING YOUR FRIENDS"
```

OLD
```
        Say("Or knock at the gate of your friend, with a code or an address:", 20,
```
NEW
```
        Say(Session.HasCloud ? "Or knock at the gate of your friend, with a code or an address:" : "Or knock at the gate of your friend, with the address they see:", 20,
```

OLD
```
        Say("Choose who you are. Taking a friend's place swaps you.", 17,
```
NEW
```
        Say(mine.IsReady ? "You are ready, so you stay who you are." : "Choose who you are. Taking a friend's place swaps you, until they are ready.", 17,
```
