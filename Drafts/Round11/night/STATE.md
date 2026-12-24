# night: state
## Done
- Rules and state: `NightRules`, `Night`; saving: `NightSave`, `IKept`. Simulated with 1 to 4 players.
- First minute: `KeySpot`, `NightKey`, `NightStare`, `StareRules`. Clock: `NightClock`, `DialRules`. Bed: `NightTied`, `TiedPoses`, `TiedRope`. Words: `NightWords`, `night.json`. Menu in `FIXES.md`.
- Models `BedroomNight.cs`, scene `Assets/Editor/NightBegin.cs` with `Add(House, Crew)`.
- How to play for the new game: `Assets/Scripts/HowPages.cs`. Checks: `Check/Sim`, `Check/Save`, `Check/Models`, `Check/Pages`.
## Extra members others may use
- `Night.IsShutIn`, `State.WentOut`, `NightWords.Now.Read(entry, variant)` for a subtitle, `Player.IsTied`.
- `Turned(Home)` is the moment to put rooms and loot anew: the new Order and Seed are there.
## Next
- Try it in Unity, see NOT proven in NEEDS.md.
