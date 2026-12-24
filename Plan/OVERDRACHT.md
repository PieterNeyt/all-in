# Overdracht "All In", 24-12-2026, nacht
Lees in deze volgorde: dit bestand, `CLAUDE.md`, `Plan/HORROR.md` (de nieuwe richting), `Plan/FEEDBACK-24-12.md`, `Drafts/Round10/BRIEF.md`. Daarna pas `techniques.md` en `Plan/SCRIPT.md` als je ze nodig hebt. Oude versie: `Drafts/OVERDRACHT-oud.md`.

## Wat de gebruiker wil (Pieter, antwoord in het Nederlands, kort, geen gedachtestreepjes; Hugo is "die")
1. **HORROR.** Letterlijk: "goeie HORROR escaperoom. doe met monsters en enge geluiden en echte consequenties etc doe mimics pure zware psychologische horror" en "die lampen schoonvegen is het domste idee ... echt visuele psychologische horror". Ook de computervrienden echt laten meespelen. Ontwerp: `Plan/HORROR.md`. Vegen, kaartjes en tekens gaan volledig weg.
2. **Minstens 120 fps** op zijn laptop (Intel Arc 140T, scherm 2048x1280 op 120 Hz; het tweede scherm is maar 60 Hz). "Zoveel miljoen driehoeken is niet normaal", "zwaar culling beter toepassen".
3. Computerspeler die goed speelt (kijk naar andere games en bestaande pakketten).
4. Geheime briefjes goed uitgewerkt (zit in Assets, nog niet in Unity bekeken).
5. PDF met verbeterpunten: klaar (`All In verbeterplan.pdf`), nog bij te werken met foto's en fps van na de verbetering (`Drafts/Round10/document`, `node Drafts/Round10/document/maak.mjs`, foto's in `beelden\na\`).
6. Groot PDF-boek over keuzes, prompts, plot en hoe het uitdraait: `Drafts/Round10/boek`, resultaat `All In het boek.pdf`.
7. Alles met agents doen, duidelijke statusoverzichten geven.
Niets bouwen voorbij de eetzaal tot zij het zeggen. Vóór het eten geen puzzels. Geen gokken, geen afgehakte ledematen, geen AI-stemmen, eigen modellen, speltekst in het Engels. Geen spoilers in gewone berichten waar Hugo bij kan zijn. Test zelf vóór je een build geeft.

## Stand van de code
- Laatste build: `Build\All In.zip`, versie **0.5.0**. Alles hieronder zit daar NIET in.
- Herstelpunt: lokale commit 5651efb (kasteel zonder puzzels, aanraken, eetzaal, deuren, mensen, kleine kamers, host kijkt, beeld). Kasteel- en eetzaaltest liepen daar goed door. Niet gepusht.
- Na die commit in Assets gezet en compileert (0 fouten): **surface, shadows, words, notes**. Zie de volgende commit.
- **Herbouw halverwege gestopt.** Klaar: vrienden, rest, meubels, slaapkamer, inkomgang, booggang, bibliotheek, krimpgang, badhuis. Nog te doen: Clock room (was bezig, opnieuw doen), Portrait gallery, Dining hall, stemmen, en de scènes Hall, Castle, Dinner, Menu. Tot dan klopt wat je in de scènes ziet niet.
- Script daarvoor: `bash AgentScripts/whole.sh` (alles, ongeveer 25 minuten of meer) of `bash AgentScripts/whole.sh scenes` (stemmen, scènes en tests, zonder modellen). Log `Temp/whole.log`.
- Niet twee keer herbouwen: voeg EERST triangles toe als die klaar is, want die verandert elk model.
- shadows vraagt ook Hunt, Cellar en Escape te herbouwen; Below niet (surface verandert het uitzicht daar).

## Twee fouten uit de kasteeltest
- `Flicker.Flames` niet gevuld: de kaarsengroep (Candle cluster) in Portrait gallery.
- `Face.Shape.Source` mesh weg (Face.cs:19, via Gait). Vermoeden, niet bewezen: scène verwijst naar een oud model van een persoon; opnieuw nakijken na de herbouw.
- `AgentScripts/Loose.cs` (`Loose.In ["Castle"]`) toont ontbrekende meshes en vlammen. whole.sh doet dat al.

## Onderdelen in de maak: elk heeft `Drafts/Round10/<naam>/STATE.md`
De agents zijn gestopt omdat de sessie te traag werd. Start voor elk een nieuwe agent met: lees STATE.md, INTERFACE.md, Plan/HORROR.md, BRIEF.md en werk het af.
| Naam | Wat |
|---|---|
| triangles | HALF, nog NIET samenvoegen. Geteld: hal 4,7 naar 1,0 miljoen, kasteel 8,0 naar 2,3, eetzaal 3,8 naar 1,05, maar dat was vóór een herstelling (deurbogen dicht, gezicht host stuk): opnieuw tellen en host, deur, lamp, zetel opnieuw tekenen. Eerst afwerken |
| culling | GESCHREVEN, nog NIET samenvoegen. 12.816 stralen vanuit de vriendenkamer in de hal onverklaard: daar kan iets onterecht verdwijnen. Eetzaal en twee halkamers niet gecontroleerd. Samen met partner 4 compileerfouten in NoteMate.cs en PartnerMind.cs |
| partner | WERKT IN SIMULATIE (ketting strak 8,8 naar 1,3 %, vast 5,8 naar 1,1 s). Nog niet met het hele spel gecompileerd; reageren op knallen en naar de stoel lopen ontbreken |
| stayed | ENKEL ONTWERP en lege stubs, geen model |
| headcount | ONTWERP klaar (DESIGN.md), `Fate.cs` en `FateLine.cs` geschreven maar nooit gecompileerd. De oude kaartjespuzzel zit nog in het spel |
| stalk | ENKEL ONTWERP, seconde per seconde, geen code |
| dread | 70 GELUIDEN gemaakt (wav in `Listen`), nog door niemand beluisterd; Dread.cs, stilte, eigen woorden en beeld ontbreken |
| boek | GEEN PDF. Klaar: 345 prompts, 160 beelden, opzet per deel, 10 gaten in het verhaal met voorstel. Alle teksten en tekeningen moeten nog. Geen lobbybeelden gebruiken (IP-adres), CellarBook.cs nakijken op een echte voornaam |
Samenvoegen: `cp -r Drafts/Round10/<naam>/Assets/. Assets/`, `node AgentScripts/fixes.js Drafts/Round10/<naam>/FIXES.md` (droog, 0 miss), dan met `really`, dan `bash AgentScripts/go.sh`. Volgorde: triangles, culling, stayed, headcount (na Fate), stalk, dread, partner; lees telkens NEEDS.md.

## Metingen (0.5.0, GPU, kwaliteit High, 2560x1280)
Hal ongeveer 35 ms, kasteel 10 tot 20, eetzaal 15 tot 21. Voor 120 fps is 8,3 nodig. In de hal: zonder schaduw min 10, zonder lampen min 13, schaal 0,5 min 17. Processor is niet de rem.
Driehoeken op volle detail: hal 4,1 miljoen, kasteel 7,7, eetzaal 3,1.
Meten: `PERF=1 QUALITY=2 WIDE=2048 HIGH=1280 STAY=2 bash AgentScripts/exe.sh solo Dinner`, log `Temp/Shots/exe_solo.log`. Alleen meten als er verder niets op de GPU draait.
Nog na te kijken: hoeveel de nieuwe schaduwen en FSR echt opleveren.

## Daarna
1. Herbouwen, testen (TryCastle, TryDinner, TryLate), van elke kamer een beeld bekijken (helderheid!), zelf doorspelen.
2. Tour-exe bouwen en meten, verder naar 120 fps.
3. Test met twee exe's, enkel als niemand speelt (`tasklist | grep -i "all in"`, UDP 7777).
4. Versie 0.6.0 in `AgentScripts/ForFriends.cs`, `bash AgentScripts/hotfix.sh`, pushen naar github.com/PieterNeyt/all-in (`GH_TOKEN=$(gh auth token --user PieterNeyt)`), zonder Co-Authored-By.
5. PDF's bijwerken, blauwdrukken, GAME.md (gokken en ledematen eruit, twee spelers), trailershot 27 opnieuw.
Bij 0.5.0 opgemerkt: badge en riem voor de camera boven aan de trap, stoelleuningen voor het beeld aan tafel, hokje bijna zwart, klok in de hal 11:55 tegen horloge 5:15, tafelkleed gloeit oranje, overal dezelfde baksteen.

## Technische valkuilen
- Nooit in Assets schrijven terwijl Unity herbouwt, speelt of bouwt. Agents schrijven enkel in hun Drafts-map.
- `unity command --project-path . script run --file X --entry Y.Z --args '[...]' --timeout N </dev/null`. Play Mode enkel via `editor.playmode start_scenario` / `stop_scenario`.
- `Make.Friends` en `Make.Rest` hebben de scène Lineup open nodig.
- GPU Resident Drawer niet aanzetten: crasht in een build. Geen Python op deze pc, wel node.
- `Temp/` verdwijnt als Unity sluit: niets bewaren in Temp.

## Open vragen voor Pieter
Host als gast die eeuwig op het ontbijt wacht, namen, naam "All In", extra ontbijtreview, mag Gerald door spelers lopen, hoe was de voicechat, trailermuziek, en de 6 vragen in `Drafts/Round10/vergelijk/vergelijk.json`.
