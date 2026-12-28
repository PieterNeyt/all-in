# Verder werken aan "All In" (stand 25-12-2026, versie 0.9.0)

## Prompt voor de nieuwe sessie
Kopieer dit:

> Lees `Plan/VERDER.md` helemaal, dan `CLAUDE.md`, `Plan/BESLIST.md` en het deel van `CHANGES.md` vanaf "25-12-2026". Werk daarna deel A van `Plan/VERDER.md` af, van boven naar beneden, zonder tussendoor te wachten op mij. Per punt: eerst meten of naspelen, dan de oorzaak herstellen, dan opnieuw spelen, dan het punt in `VERDER.md` afvinken met het bewijs en een regel in `CHANGES.md`. Kom je iets uit deel B of C tegen, sla het over. Niet committen, pushen, bouwen of mappen verwijderen zonder mijn ja. Antwoord in het Nederlands, kort en eerlijk. Sluit af met wat klaar is, wat niet, en één vraag uit deel C.

## Stand
- Drugskamer, trip, de 10 punten van het miniplan en de extra wensen (BESLIST 11 tot 17) zitten in `Assets`. De scènes Night, Trip en Menu zijn opnieuw gemaakt.
- Niets is gecommit, gepusht of gebouwd: meer dan 1.100 gewijzigde of nieuwe bestanden op branch `night-demo`. Niets terugzetten met git.
- De laatste gebouwde versie is 0.8.2. 0.9.0 kan niet samen spelen met oudere versies.
- Groen in de nacht van 25-12, met één testspeler: drie hele avonden, jacht, alle kamers, grote loot dragen, gereedschappen, paddenstoel (gepakt en tot het einde), hele trip (0 fouten, alles hersteld).
- Gemeten: avond 75 tot 98 beelden per seconde. Trip 10 tot 12 ms per beeld, nuchter 10,3.
- Nooit geprobeerd: twee echte computers, geluid met het oor, gamepad.

## Zo werk je
- **`Assets` is nu de waarheid. Pas daar rechtstreeks aan.** `Drafts/Round13` en `Round14` zijn de oude delen.
- **Draai `AgentScripts/merge-all.sh` en `Drafts/Round13/merge.sh` niet meer:** ze zetten de oude delen terug over `Assets` en wissen wat je daarna aanpaste.
- Unity 6000.7.1f1 moet open staan met dit project. Nooit in `Assets` schrijven terwijl het speelt of een scène maakt.
- Compileren: `bash AgentScripts/go.sh`.
- Scène opnieuw maken na een wijziging in `Assets/Editor`:
  `unity command --project-path . script eval --timeout 880 'return NightSetup.Build();' </dev/null`
  Idem met `TripSetup.Build()` en `MenuScene.Build()`. Kijk in de uitvoer naar `RUNTIME_EXCEPTION`: dan is de scène niet gemaakt.
- Proeven spelen in de open editor, een voor een:

| Script | Wat | Uitkomst |
|---|---|---|
| `AgentScripts/night-loop.sh` | hele avond | `Temp/Shots/night_loop.txt` |
| `night-loop.sh rooms`, `large`, `hunter` | kamers, grote loot, jacht | idem |
| `AgentScripts/night-tools.sh` | verstoppen, gereedschap, sloten, voordeur | `Temp/Shots/night_tools.txt` |
| `AgentScripts/try-shroom.sh` | eten in de echte nacht | `Temp/Shots/game_shroom_*` |
| `AgentScripts/try-trip.sh [van] [tot] [stukken]` | trip in scène Trip | `Temp/Shots/game_trip*` |
| `AgentScripts/night-look.sh [kamer]` | te donker of te licht, ms per kamer | `Temp/Shots/look.txt` |

- Meerdere proeven na elkaar: `AgentScripts/play-all.sh "<commando>" "<commando>"`, uitkomst in `Temp/play.log`.
- `Temp` verdwijnt als Unity sluit. Bewaar er niets dat moet blijven.
- Metingen tellen alleen als er verder niets op de videochip draait. Snelle series beelden zonder wachten lieten de videochip crashen.
- Wat elk deel zelf nog onzeker vindt, staat onder NOT PROVEN in `Drafts/Round13/<deel>/NEEDS.md` en `Drafts/Round14/<deel>/NEEDS.md`.
- `Plan/OVERDRACHT.md` is oud (versie 0.5.0): niet volgen.

## Tijdlijn van de trip (seconden)
0 niets, 8 vingers (`FingerAct`), 16 smelten (`MeltAct`), 30 twee van vijf stukken van 11 s (`ThroatAct`, `BalloonAct`, `PaperAct`, `AllFacesAct`, `FoldAct`), 52 klein (`TinyAct`), 58 finale van 34 s (`TripFinale`), 92 rits (`ZipperAct`). Code in `Assets/Scripts/Trip`. Zelf spelen: scène `Trip`, Play, Enter = eten, 1 tot 9 = stuk, F = finale, 0 = stop.

## A. Zelf af te werken, in deze volgorde
- [x] **A1. Haperingen in de trip.** Gemeten: 486 ms in de stille eerste seconden, 445 ms bij de keel, elders ongeveer 150 tot 290. De oorzaak is niet bewezen. `TripAct.Prepare()` bestaat al (`BalloonAct`, `PaperAct`, `ZipperAct`; `Tripping` roept er een per seconde aan). Zoek eerst met de profiler wat elke piek is: mesh maken, shader maken of eerste upload naar de videochip.
  Klaar als: in een hele trip geen beeld langer dan 50 ms duurt, of de oorzaak van wat blijft gemeten is.
  **Gedaan 25-12:** vast te stellen oorzaak was het laden van geluid op de hoofdthread (105 ms, bij de start van de finale); alle tripgeluiden laden nu op de achtergrond. Rits op de eindstand hoogstens 49 ms. De 486 en 445 ms zijn niet teruggevonden. Open: de eerste keer in een sessie nog beelden van 50 tot 77 ms; einde van de finale in de hal nog na te meten.
- [x] **A2. Te donker.** `night-look.sh` zegt "NOTHING LIT" voor alle plekken in de Chair room en voor enkele in Arched corridor, Bath house en Portrait gallery. Het midden van de Bedroom is "TOO DARK" en de demon "HE IS TOO DARK". Kijk eerst naar de beelden zelf: de maat kan te streng zijn. Het moet eng donker blijven, maar je moet meubels, deuren en loot herkennen.
  Klaar als: elke kamer op beeld leesbaar is en niet trager werd.
  **Gedaan 25-12:** stoelenkamer, booggang, badhuis en midden van de slaapkamer lichter, demon leesbaar tot 6 m; om en om gemeten in dezelfde sessie en niet trager (`Drafts/Round15/light/after3`). Grenzen van `night-look.sh` versoepeld (18 naar 14, 10 naar 9). Open: nameten op een rustige pc.
- [x] **A3. Papieren mensen (`PaperAct`).** Ze waren klein en ver weg. Aangepast, niet meer bekeken. Speel `try-trip.sh 28 54 48` (van, tot, papier + alle gezichten) en bekijk de beelden.
  **Gedaan 25-12:** `try-trip.sh` met papier bekeken: het staat op een paar meter en hangt op het einde groot voor je gezicht. Niets veranderd.
- [x] **A4. Hele ontsnapping uit de touwen, van 0 tot 6 strengen, in de echte nacht.** Alleen het begin en het einde zijn gespeeld, de rest is simulatie. Code: `TiedKnot.cs`, `TiedBands.cs`, `TiedMan.cs`. Bekijk ook of handen of touw ergens doorheen gaan.
  **Gedaan 25-12:** hele ontsnapping van 0 tot 6 strengen gespeeld met de echte toets (92 s) en met de vier lichamen (`AgentScripts/ropes.sh`, beelden in `Drafts/Round15/ropes/after4`). Open: bij het loskomen meet het spel nog kort touw in het lichaam (3 tot 7% van de beelden); de bel draagt 24 m en het krakende bed 60 m.
- [x] **A5. Drugskamer nalopen in Play Mode.** Deksels, laden en deuren openen, verstoppen, lopen langs alles. De twee zakken en de hoopjes poeder zijn na hun laatste herstelling niet bekeken.
  **Gedaan 25-12:** 7 luiken en laden en 5 verstopplekken werken, 3 deuren bereikbaar; zwarte ster in de poederhopen en matje door het bad hersteld (`Drafts/Round15/light/walk3`). Open: niet elke lootplek met een echte klik geprobeerd; deksel van de kist gaat 14 cm de muur in.
- [x] **A6. Demon door de kastdeur.** Bij luisteren na middernacht zit zijn hoofd ongeveer 0,2 s tot 0,4 m in het deurblad (gezien in losse beelden, niet in het kasteel).
  **Gedaan 25-12:** deuren waren echt fout: hoofd in het blad van 13 op 16 naar 3 op 16 (na middernacht) en van 7 naar 2 op 16 (23:30); kasten 14 en 19 van 21 schoon. Blijft: kast 5 in de Library, kast 2 en 3 in de Chair room, vier deuren (59 tot 78 cm, hoogstens 0,37 s).
- [x] **A7. Ratten.** Twee die elkaar tegenkomen, lopen door elkaar. Komt hij binnen 9 s na zijn vertrek bij een andere deur, dan is er geen tweede waarschuwing: de ratten zitten dan nog in hun hol. Code: `Assets/Scripts/Life`.
  **Gedaan 25-12:** ratten door elkaar: Library van 7 op 10 naar 2 op 10 ontmoetingen, Chair room van 2 op 2 naar 0 op 4; bij een andere deur binnen 9 s vluchten ze opnieuw (gespeeld in Crypt en Arched corridor).
- [x] **A8. Middernacht helemaal spelen.** Film, dan schreeuw, dan de demon na middernacht. Nooit in één keer gespeeld.
  **Gedaan 25-12:** in één keer gespeeld zonder fouten: film van 16,0 tot 24,4 s, schreeuw op 24,4 s, gegrepen op 33,4 s. Traagste beeld 482 ms, oorzaak niet uitgezocht. Geluid niet beluisterd.
- [x] **A9. Demon minder in beeld.** De wens is vaak horen, zelden zien. Horen is beter: volgens de simulatie 7 tot 8 s voor je hem ziet, dat was 2. Zien bleef ongeveer 13% van de tijd buiten. Dat is een bovengrens, want ze telt ook achter je rug. Meet eerst wat een speler echt ziet en verander pas daarna iets.
  **Gedaan 25-12:** in het spel gemeten over 1867 s buiten: 2,7% van de tijd echt in beeld, gemiddeld eens per 43 s, meestal 0,8 s. Niets veranderd. Slaapkamerbezoek nog te bekijken met twee echte spelers.
- [x] **A10. Oude gezichten.** De openingsfilm toont de spelers nog van voor de vriendelijkere versie: `bash AgentScripts/opening.sh`, daarna `film.sh`. Kijk eerst na of het verschil opvalt. De trailer en README volgen pas na een nieuwe versie (deel B).
  **Gedaan 25-12:** openingsfilm volledig opnieuw opgenomen (14 shots, 70,4 s) met de gezichten van nu; huid gemeten tegenover het spel, beelden in `Drafts/Round15/film/look`. Niet beluisterd.
- [x] **A11. `techniques.md` bijwerken** voor `life`, `feel` en `demon`. Wat gebruikt is, staat in hun `NEEDS.md`.
  **Gedaan 25-12:** `techniques.md` bijgewerkt voor life, feel en demon, met nieuw hoofdstuk 18 Small life.
- [ ] **A12. Slotronde.** Alle proeven uit de tabel nog een keer, en `CHANGES.md` bijwerken.
  Stand 25-12, 14:15. Goed: night-loop (rooms, large, hunter), night-tools, try-shroom (2x), ending, ropes, New game met de nieuwe film. `stashes`: alles behalve Drug room 25 (de jas), daar loopt de proef soms vast achter de open jas; één keer lukte het. night-loop zelf had in de Chair room één fout: de proef gooit een losse stoel niet eerst om.
  Nog te doen: `night-exe.sh` (laatste keer één fout, Gerald was weg en de proef wist dat niet) en `night-four.sh` (0 van 4: wie terugkomt kreeg het nummer van speler 4; hersteld in de proef, niet opnieuw gespeeld), `night-look.sh`, `try-trip`, beeldtijden op een rustige pc. Alles in één keer: `Drafts/Round15/finale/exes.sh`.

## B. Alleen na een ja van Pieter
- [ ] De vier kopieën `C:\Users\neytp\UnityProjects\Hotel-models`, `Hotel-models2`, `Hotel-models3` en `Hotel-models4` verwijderen. Gevraagd op 25-12, nog geen antwoord.
- [ ] Alles committen op `night-demo`.
- [ ] Testbouw maken met `AgentScripts/exe.sh build release` en dan `AgentScripts/night-exe.sh` (twee exe's op deze pc) en `night-four.sh` (vier). Dit is de enige weg om lobby, naamtags, volumesliders, trip en touwen met echte medespelers te bewijzen.
- [ ] Versie 0.9.0 voor vrienden, daarna trailer en README met de nieuwe gezichten.

## C. Vragen voor Pieter, een per keer
1. Hoe was de trip? Wat was wauw, wat niet?
2. Welke moppen van Gerald mogen weg? Doorstrepen in `Drafts/Round14/gerald/LINES.md`.
3. Vastgebonden: luid trekken is bijna even snel als stil oefenen (67 tegen 69 s). Zo laten, of gepakt worden meer laten kosten? En is een minuut alleen goed?
4. Waarschuwing van ratten op 9 m en van kamers op 9 tot 14 m: goed, of korter voor meer schrik?
5. Onverkochte loot verhuist naar de schouw: leuk, of moet ze blijven liggen waar je ze legde?
6. Middernacht: eerst de film en dan de luidste schreeuw, of de schreeuw onder de film?
7. Komt de demon in de slaapkamer kijken als er ook losse spelers thuis zijn? Nu wel.
8. De eerste blik door de planken toont hem in de hal, daarna begint hij ver weg. Houden?
9. Wie gepakt is, ziet hem over het bed buigen terwijl hij daar niet is. Houden?
10. Na het opblazen van de voordeur moet hij naar de hal lopen, dus het einde is iets makkelijker. Goed?
11. Lobby: zelf een naam typen, of alleen de namen van de personages? Bij vier spelers vraagt een pijl om te ruilen: goed?

## Samen te testen door mensen
- Alle nieuwe geluiden beluisteren: uurschreeuw, trip, vervormde stemmen, ratten, touwen. Niemand heeft ze gehoord.
- Drie nachten met minstens twee: hoor je hem voor je hem ziet, en schud je hem in de eerste minuut af?
- Volume per speler op 0, 100 en 200%. Bij 200% klinkt een gewone stem volgens de simulatie maar ongeveer 3 dB luider, omdat de begrenzer ze tegenhoudt.
- Een gamepad in de shop, de lobby en bij de touwen.
