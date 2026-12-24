# firstnight: six places where four new players get stuck
After all of parts3.txt. Only words, their order and when they come; no new lines for Gerald, so no new sounds.

## 1. Hiding and freeing: nobody hears of them the first night
GeraldWords drew one of 38 lines, after 22 to 48 s in which no friend talks. Now his first three are hints, 14 s apart, the ones that matter in front.
### Assets/Scripts/Night/GeraldWords.cs

OLD
```
    const int StoriesANight = 2;
```
NEW
```
    const int StoriesANight = 2, FirstHints = 3;
```

OLD
```
    int toldTonight;
```
NEW
```
    int toldTonight, hinted;
```

OLD
```
        // With a story to tell he does not wait as long.
        if (hasStory) untilIdle = Math.Min(untilIdle, StoryAfter);
        if (canTalk && canChat) untilIdle -= delta;
```
NEW
```
        // The first things he says are of use, and friends who chat do not hold them up.
        bool mustHelp = hinted < FirstHints;
        // With a story to tell he does not wait as long.
        if (hasStory || mustHelp) untilIdle = Math.Min(untilIdle, StoryAfter);
        if (canTalk && (canChat || mustHelp)) untilIdle -= delta;
```

OLD
```
        return Say(hasStory ? "story" :
```
NEW
```
        return Say(mustHelp ? "hint" : hasStory ? "story" :
```

OLD
```
        int line = occasion == "story" ? linesOf("story")[Told] : Pick(occasion);
```
NEW
```
        if (occasion == "hint") hinted++;
        int line = occasion == "story" ? linesOf("story")[Told] : Pick(occasion);
```

OLD
```
        int half = (all.Count + 1) / 2;
```
NEW
```
        // Hints in the order of the file: what one needs first stands in front.
        if (occasion == "hint") foreach (int line in all) if (!Said.Contains(line)) return line;
        int half = (all.Count + 1) / 2;
```

### Assets/Resources/Parts/gerald.json

OLD
```
    {"id":"gerald.hint.3","speaker":"Gerald","scene":"night","trigger":"gerald.hint","text":"He is slow when the night is young. Go far early.","variants":[]},
    {"id":"gerald.hint.4","speaker":"Gerald","scene":"night","trigger":"gerald.hint","text":"Never hide where he can see you go in.","variants":[]},
```
NEW
```
    {"id":"gerald.hint.3","speaker":"Gerald","scene":"night","trigger":"gerald.hint","text":"He is slow when the night is young. Go far early.","variants":[]},
```

OLD
```
    {"id":"gerald.hint.9","speaker":"Gerald","scene":"night","trigger":"gerald.hint","text":"The rooms move at night. The opened ones stay open.","variants":[]},
    {"id":"gerald.hint.10","speaker":"Gerald","scene":"night","trigger":"gerald.hint","text":"Go back for your friends. A knot takes two hands.","variants":[]},
```
NEW
```
    {"id":"gerald.hint.9","speaker":"Gerald","scene":"night","trigger":"gerald.hint","text":"The rooms move at night. The opened ones stay open.","variants":[]},
```

OLD
```
    {"id":"gerald.hint.1","speaker":"Gerald","scene":"night","trigger":"gerald.hint","text":"Quiet feet live longer. Low and slow.","variants":[]},
```
NEW
```
    {"id":"gerald.hint.4","speaker":"Gerald","scene":"night","trigger":"gerald.hint","text":"Never hide where he can see you go in.","variants":[]},
    {"id":"gerald.hint.10","speaker":"Gerald","scene":"night","trigger":"gerald.hint","text":"Go back for your friends. A knot takes two hands.","variants":[]},
    {"id":"gerald.hint.1","speaker":"Gerald","scene":"night","trigger":"gerald.hint","text":"Quiet feet live longer. Low and slow.","variants":[]},
```

## 2. Sneaking: the hint for it came last
One lesson every 36 s, each twice, and crouching stood behind running, laying down and taking in the hand: that is minute five. It only counts outside, so in the bedroom running still comes first.
### Assets/Scripts/Hud.cs

OLD
```
        To("Tug the chain", Do.Tug, () => Me.Chain != null),
        To("Crouch. He hears you less", Do.Crouch, () => Night.Now != null && Night.Now.State.Phase == NightPhase.Out && Me.Speed.magnitude > 1f),
```
NEW
```
        To("Tug the chain", Do.Tug, () => Me.Chain != null),
```

OLD
```
        To("Run", Do.Run, () => Me.Speed.magnitude > 1f),
```
NEW
```
        To("Crouch. He hears you less", Do.Crouch, () => Night.Now != null && Night.Now.State.Phase == NightPhase.Out && Me.Speed.magnitude > 1f),
        To("Run", Do.Run, () => Me.Speed.magnitude > 1f),
```

## 3. A friend is dragged off: "a horn or a broom", and the first night nobody has one
They look for a horn in the castle. Now it says whose they are.
### Assets/Scripts/Night/Hunter.cs

OLD
```
! A horn or a broom makes him let go.");
```
NEW
```
! Only a horn or a broom from Gerald makes him let go.");
```

## 4. Selling: with loot in the hand you go to Gerald, and he only said "Gerald"
The basket hangs in the dark beside the window (look_shop_start_2,6_m.png). Now he says where it goes, and a click on him lays it in too.
### Assets/Scripts/Night/GeraldFace.cs

OLD
```
    public string Prompt => Prompts.No("Gerald");
    public void Use(Player player) => Shop.Now.Poke();
```
NEW
```
    public string Prompt => Prompts.No(!HasLoot ? "Gerald" : Shop.Now.IsTrading ? "Gerald. Lay it in the basket" : "Gerald. Shut the door first");
    static bool HasLoot => Goods.IsLoot(Bags.Now.Held(Crew.Now.Me));

    public void Use(Player player)
    {
        if (HasLoot) Shop.Now.Sell();
        else Shop.Now.Poke();
    }
```

## 5. The front door: with the dynamite in another slot it still said "It does not move"
100 coins, and it looks as if it does not work. The other locks say this already (RoomLock.Why). What the door is for stays unsaid.
### Assets/Scripts/Night/GreatDoor.cs

OLD
```
"Light the fuse" : Prompts.No("It does not move");
```
NEW
```
"Light the fuse" : Prompts.No(Bags.Now.Has(Crew.Now.Me, Good.Dynamite) ? "Take the dynamite in your hand" : "It does not move. Not by hand");
```

## 6. After midnight: the film of his change, and then not a word
Whoever is out thinks the night is lost and stops running. After the film, once a night, as the number of the night.
### Assets/Scripts/Night/NightWords.cs

OLD
```
        else if (phase == NightPhase.Out) (number.text, below.text) =
```
NEW
```
        else if (phase == NightPhase.Demon) (number.text, below.text) = ("Midnight", "Your room is still safe, while the door is shut.");
        else if (phase == NightPhase.Out) (number.text, below.text) =
```

OLD
```
        if (!Passage.IsShut) sinceNumber += Time.deltaTime;
```
NEW
```
        // Not during the film of his change.
        if (!Passage.IsShut && !state.IsDue && !Night.Now.IsTurning) sinceNumber += Time.deltaTime;
```
