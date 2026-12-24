# prompt: a prompt is never only a key
Both pictures (night_11, night_12) have Gerald speaking. No Prompt was empty there: `Hud.ShowPrompt` cut every line down to its keys while anybody speaks, and a refusal ("Shut the door first") to nothing.

## 1. What stands below the dot is always told in full
`Assets/Scripts/Hud.cs`

OLD
```
    // Near the thing itself. It glides along, so that it can be read while somebody moves. While somebody speaks only the key is left of it.
```
NEW
```
    // Near the thing itself. It glides along, so that it can be read while somebody moves. It stays while somebody speaks: that is read lower down.
```
OLD
```
        bool isRead = line == "" || Reading.May(me.Line != "" ? Claim.Prompt : Claim.Hint);
        if (!isRead) line = Prompts.OnlyKeys(line);
        prompt.Show(line, isRead ? me.About : "");
```
NEW
```
        // For the lessons in the corner, which do wait.
        if (line != "") Reading.May(me.Line != "" ? Claim.Prompt : Claim.Hint);
        prompt.Show(line, me.About);
```

`Assets/Scripts/Prompts.cs`

OLD
```
    // While there is something more important to read. A line without a key is nothing then.
    public static string OnlyKeys(string line)
    {
        string keys = "";
        foreach (char sign in line) if (IsKey(sign)) keys += sign;
        return keys;
    }

    public static bool IsKey(char sign) => sign == WheelSign ||
```
NEW
```
    public static bool IsKey(char sign) => sign == WheelSign ||
```

## 2. The words of the night: also true for whoever was caught and brought nothing, and "every one" reads as one o'clock
`Assets/Scripts/Night/NightWords.cs`

OLD
```
The great clock strikes every one.
```
NEW
```
The great clock strikes each minute.
```
OLD
```
Gerald buys what you brought.
```
NEW
```
Gerald buys what you bring him.
```

# Every IUsable with an empty Prompt
Looked at all of them in the merged code. `Player.Aim` skips a thing whose Prompt is "", and `Prompts.Line("")` is "", so nothing is shown and nothing can be clicked. They are right as they are:
- Nights: KeySpot (open, or not the first night), NightKey (not found yet), Stash (without a lid), LootThing (carried, or in a shut place), LooseChair and TippedChair (already down), TiedRope (my own), ShopBasket (on its way up).
- The game from before the nights: BelowSeat, Bleeding, Hurt, Curios, Discovery, DinnerThing, EscapeSpot, Friend, Loose.
- Every hint with a key (Come out, Light, Put them on, Blow, Hit, Crouch, Jump) has its word.

# The other pictures, as a new player
- **night_04, night_16:** the words fit, two lines, clear of the dot and the slots. Readable on the wall; thinnest where they cross the lit windows and the door frame. Left as it is.
- **night_04:** the red door of the dining hall is right behind the words and draws the eye, but it is locked. Nothing draws to the stairs, where the open doors are. A lamp there, no text.
- **night_00:** two doors look the same in the room (night_12), one is only stone: it says so when tried. "0 coins" is there before anybody knows what coins are; harmless.
- **night_06, 07, 08:** the middle of the corridor and the gallery is black, and in night_08 the prompt says "Open" over something that cannot be seen at all. For the light, not for a text.
- **night_08, 09:** "Open" and "Close" do not say what. After taking what was inside, the next thing on offer is "Close", which nobody needs.
- **night_05, 13:** in the chair room "Tip over" is offered at every step, and stands over whatever else there is to find.
- **night_10:** nothing on the screen says that G puts the clock down once the lesson was read twice. The slots are missing here, in 09 and in 12, where the trial itself holds the controls; not a fault of the game.
- **night_11:** the price tags on the plank cannot be read from the seat, so the prompt has to say the price. It does.
- **night_14:** all black, so nothing can be said about being caught. To be taken again a second later.
- **night_15:** QUIT is half behind the black bar at the bottom of the menu, WITH A FRIEND still says one friend. Perhaps the camera was still moving; look at it standing still.
