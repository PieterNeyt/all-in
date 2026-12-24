# Overdracht (23/12/2026)

**In `Assets`:** Teller/Story, kettingveer, CheapShadows, lettertypes, TAA/STP, Scares, Talk (stem, Ears, Heard, Echoes), Book, Carry, Notes, Album, Gore (code en modellen, nog niet in een scène), Hunt (scène `Hunt` gemaakt, nooit gespeeld, nog geen menukeuze), alle 14 kamers.
**Getest in het spel:** Hall met Scares, Talk, Book, Carry, Notes, Album: verhaal speelt door zonder fouten. Netwerk met twee spelers enkel getest vóór Scares.

**Volgende stappen, in deze volgorde**
1. `patch -p1 < Drafts/Play/Comfort/Comfort.patch` (droogtest op 23/12 zonder geweigerde stukken), `Comfort/*.cs` + `Castle/Carried.cs` naar Assets/Scripts, `Comfort/Editor/*.cs` naar Assets/Editor, menu Hotel > Passage prefab, `MenuScene.Build()`.
2. Castle (Castle.patch geeft `Resources/Parts` voor regels per deel) en daarna Rooms2 (`RoomPuzzleSetup.Add(rooms[i])` na `Load` in `CastleSetup.Build`).
3. Dinner, Below1 (Cellar), Below2 (Below), Ending (Escape, Home). Elke opening: `yield return Passage.Through;`. Alle scènes in de buildlijst.
4. `VoiceSound.Make` ook `Parts/*.json` en `hunt.json` laten lezen.
5. Per deel: compileren (`bash AgentScripts/go.sh`), doorspelen, daarna NetTest met twee spelers.
Elke map in `Drafts/Play` heeft een `Sim/run.sh` met de regels. Afspraken: `Drafts/Play/PARTS.md`. Na een gewijzigde Hall: Hunt opnieuw maken.
Meten: `AgentScripts/Smooth.cs`, `Walkway.cs`, `Listen3.cs`, `SeeChain.cs`.

**Bijgewerkt:** Comfort is ingebouwd. Castle en Rooms2 staan in Assets en compileren, `CastleSetup.Build` stopt in `RoomRays.Of` (regel 45, mesh ontbreekt) vanuit `Vents`. `Story.Run` gaat zolang naar `Session.Home()`, daarna naar `Session.Go("Castle")`. `EndCard` is weg. Dinner, Below2 en Ending zijn geschreven, Below1 nog niet gemeld.
**Below1 (Cellar) is geschreven, niets gedraaid.** Volgorde: Below.patch (hunk 2 op Partner.cs met de hand: in Update `if (Errand != null) Run(Bodies[Me], Bodies[1 - Me], Time.deltaTime); else Walk(...)`), Cellar.patch, *.cs naar Assets/Scripts, Editor/*.cs naar Assets/Editor (Cellar.cs vervangt Assets/Editor/Models/Cellar.cs), cellar.json naar Resources/Parts, stemmen maken, menu Hotel/Cellar/Rooms en daarna Scene. Naamconflict: `enum Below` in LiftRug.cs tegen `class Below` in Below2, één hernoemen. Dinner.patch overlapt met Below.patch.
Ending: `Ending.patch`, *.cs naar Assets/Scripts/Ending, Editor/*.cs naar Assets/Editor/Ending, escape.json en home.json naar Resources/Parts (de setup zoekt ze in lines.json, nakijken), daarna Hotel > Ending > Models, Escape, Home.
