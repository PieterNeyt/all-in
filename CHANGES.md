# Wijzigingen

## 24-12-2026: herstel en start van de nieuwe game loop
- **Hersteld:** 72 modellen misten samen 261 onderdelen door een afgebroken herbouw. `Assets/Models` en `Assets/Rooms` teruggezet naar commit b4eebca, daarna volledig herbouwd.
- `AgentScripts/whole.sh` slaat nu op na elke stap.
- Nieuw: `Plan/MASTERPLAN.md` (leidend), `Plan/BESLIST.md` (wat daarna beslist is, wint), `Plan/gameloop.html`.
- `Drafts/Round11`: afspraken en werk van de agents voor de nieuwe loop. Nog niets daarvan zit in het spel.

## 24-12-2026: teruggebracht tot een demo
- Op vraag van het team eerst een kleine demo voor 2 spelers, zie onderaan Plan/BESLIST.md. De agents rooms-b en triangles zijn gestopt; hun werk staat in Drafts.

## 24-12-2026: toch het volledige plan
- Het team wil de kleine demo niet meer: Plan/MASTERPLAN.md en Plan/BESLIST.md gelden weer helemaal. rooms-b en triangles werken verder.
## 24-12-2026: samenvoegen begonnen
- Drafts/Round11/Base is de code van voor het samenvoegen, Drafts/Round11/merge.sh zet de delen er telkens opnieuw bovenop. Meer agents: badhuis, eetzaal, tests, controle, lichtere nieuwe modellen.
- Alle delen (kasteel, netwerk, nacht, loot, gang en gallery, demon, Gerald, demongedrag) staan in Assets en compileren in Unity. `bash AgentScripts/night.sh` maakt modellen, geluiden, kamers en Assets/Scenes/Night.unity.
- Alle kamers (30 lootplekken en 5 of 6 schuilplaatsen elk), lichtere modellen, controle en tests zitten in het samenvoegen; de lijst staat in Drafts/Round11/parts.txt. `node Drafts/Round11/merge.js $(cat Drafts/Round11/parts.txt)`, met DRY=1 ervoor alleen kijken. whole.sh maakt de oude scènes niet meer (kamers zijn veranderd): gebruik night.sh.
- Vier agents erbij: controle van de kamers en de demon, losse eindjes (kopen, bewaren), balans van geld en gevaar, en het spel bekeken als nieuwe speler.
- Nog drie agents: sneller modellen maken, een hulpmiddel om het licht per kamer te beoordelen, en kleine schrikmomenten en licht dat de weg wijst.
- Trailer: een agent voor onderzoek, verhaal en shots, een voor muziek. Opnemen kan pas als de nachtscène werkt.
- 12.19 uur: eerste Night.unity gemaakt (25 deuren, 180 lootplekken, 32 schuilplaatsen). Daarna de oplossingen van de controles, nieuwe Gerald, teksten en sfeer erin.
- 12.23-12.29 uur: eerste nacht automatisch gespeeld. 15 van de 19 stappen goed. De tests `hunter` en `rooms` bleven bij de eerste deur steken ("Locked."), oorzaak nog niet gevonden. Gemeten: hal goed belicht, alle ringkamers en de demon veel te donker, 30 tot 60 fps. Beelden en tabellen in Drafts/Round11/firstplay. Deel `prompt` toegevoegd aan parts.txt (nog niet samengevoegd).
- 12.31-12.38 uur: tweede ronde. Hunter: alles goed (gepakt na 62 s, scare, slepen, bed). Kamers: 1 fout. Hele avond: 1 fout. Alle drie: 'waited 3 s for the leaves to turn'. 48 tot 65 fps. Drafts/Round11/secondplay.
- 12.39 uur: test aangepast (eerst naar de deur, dan kijken of ze open is). Eetzaaldeur nog fout: test vindt niets om op te klikken, wordt uitgezocht. Klaar maar nog niet erin: `hold` (loot in de hand; vrienden opnieuw maken), `speed` (NightCost meet wat er traag is), `light-rooms` (lichtere kamers).
- 12.49 uur: GitHub-repo publiek gezet op vraag van Pieter (geschiedenis eerst nagekeken op sleutels). Eetzaaldeur was echt stuk (deur zonder deurbladen, prefab niet uitgepakt): deel play2, nog in te zetten.
- 13 uur: delen `bright` (ringkamers 4 tot 9 keer te weinig berekend licht), `join` (toont wifi- en Tailscale-adres, duidelijke redenen) en `mix` (volumes) klaar. README: repo is niet meer privé.
- 13.13 uur: nieuwe jumpscare en slepen (caught), spanning en geluid (mix), test met twee (duo) samengevoegd. Demon step en Host step nog opnieuw te maken: Drafts/Round11/mix2/NEEDS.md.
- 13.16 uur: 20 agents erbij op vraag van Pieter. Voor de tweede build in Drafts/Round11: look-hall, look-library, look-bath, look-gallery, gait, mind, seen, fun, voice, finale, lag, gerald3, frame (en al bezig: hiding, four, fast). Voor later in Drafts/Round12: kitchen, crypt, loot2, events, steam, online, clean. Elk deel pas in parts.txt als de agent klaar gemeld is. `menu` is klaar en wacht op de volgende bouw.
- 13.20 uur: eerste test met twee exe's: 38 van 39 stappen goed. Enige fout: host ziet de gepakte gast even nog in de stoelenkamer. Beelden in Drafts/Round11/duoplay. Build 0.6.0 gestart, met menu en nieuwe stappen.
- 13.22 uur: wens van Pieter: slijm tussen de tanden, bloed, echt eng. Deel gore (agent bezig), tweede build.
- fun klaar voor build 2 (code). REPORT.md: tien verbeteringen, teambeslissingen. Volgorde build 2 in Drafts/Round11/second.txt.
- online klaar (Drafts/Round12/online): spelen met een code via Unity Relay. Eigen voicechat mag niet over Relay (fair usage), dus met code geen stem. LINKEN.md voor Pieter. Wacht op beslissing: Vivox, Discord of later Steam.
- 13.33 uur: hele avond en hunter opnieuw helemaal goed; build 0.6.0 loopt. Klaar voor build 2: lag (demon bevriest niet meer bij pakketverlies), frame (haperingen), fast.
- finale klaar voor build 2: einde met volle demon, eindblad met AGAIN/MAIN MENU. Teamkeuze: na mislukte ontsnapping blijft de deur open en is elke nacht meteen middernacht.
- 13.43 uur: klaar voor build 2: look-bath, seen, hiding (test night-tools.sh), voice, four, gerald3, finale, mind, events (wacht op ja). Build 0.6.0 duurt lang omdat de pc op 100% staat; check.sh heeft nu lage voorrang en een eigen map per keer. Vraag aan Pieter: instelling 'The host hears you' weg?
- loot2 klaar (Drafts/Round12/loot2, IDEAS.md): 4 stukken loot en 2 gereedschappen voor later; wacht op keuze team.
- look-hall klaar voor build 2 (kaarsen, dichtgemetselde nepdeuren, sleepsporen).
- 13.45 uur: 0.6.0 GEBOUWD (282 MB, 9,5 min), start op (exe.sh players), zip 206 MB met HELP.txt in Build/All In.zip. Niet op GitHub: wacht op toestemming. clean klaar (Drafts/Round12/clean): 1.024 ongebruikte bestanden, niets verwijderd.
- look-gallery klaar voor build 2 (dining en gallery enger).
- gait klaar: demon zakte bij elke start door zijn heupen en gleed; één bestand (DemonGait.cs).
- 13.47 uur: Pieter: stoppen na de nieuwe trailer. Build 2 wordt nu NIET gemaakt; volgorde en stand staan in Drafts/Round11/second.txt en parts2.txt.
- 13.48 uur: Pieter: toch verder, build 2 komt er na de trailer. GitHub: NEE, niets committen of pushen.
- 13.50 uur: Pieter stopt rond 17.00 uur: dan moet alles af zijn. Gore en look-library uiterlijk 14.20, keuken en crypte (later) stoppen 14.30. Build 2 bevroren om 16.00; lukt die niet, dan blijft 0.6.0 staan.
- crypt klaar voor later (Drafts/Round12/crypt).
- 13.52 uur: gore klaar (slijm, tandvlees, bloed); ogen worden nog enger gemaakt. look-library klaar. parts2.txt is de volgorde van build 2 en compileert zonder fouten; run/second.sh maakt alles.
- 13.56 uur: NIEUWE TRAILER klaar: Videos/All In trailer.mp4 (52 s, 1080p60, -14 LUFS, controle goed); de oude heet nu 'All In trailer 2026-12-23 23.49.mp4'. Na build 2 opnieuw opnemen met de nieuwe demon. 13.57: run/second.sh gestart.
- clash klaar: gedeelde fouten in Shop.cs; build 2 heet 0.7.0 omdat het netwerk veranderd is.
- kitchen klaar voor later (Drafts/Round12/kitchen, 18 blokken).
- 14.00 uur: Pieter vindt de beweging van het monster slecht: wil bestaande gratis animaties, en een transformatie als cutscene (botten breken, schreeuwen). Agents: mocap, turn (cutscene), crack (geluid). Bestaande animaties en geluiden mogen dus, mits de licentie een publieke repo toelaat.
- 14.02 uur: Pieter: tot 17.00 verbeteren, enger, meer gameplay; trailer heeft te veel clipping. Agents: trailer (clipping), clip (spullen dragen), tied (iets doen als je vastligt), together (events+loot2+crypt in build 3). Na NIGHT DONE nog: Shared.ArmourSword/Halberd/Axe/FireBasket, dan night.sh scene.
- 14.05 uur: agents dread (psychologische angst, onderzoek), seamless (geen laadscherm of zwart beeld), ambience (gratis horrorgeluiden). Optimaliseren: NightCost meten zodra Unity vrij is.
- 14.08 uur: agents friends (beweging van de vrienden uit bestaande opnames) en warm (haperingen, kwaliteit).
- 14.16 uur: build 2 helemaal gemaakt (12 min), rooms/hele avond/hunter goed. Nu: pantsers, clash, night-tools, test-exe, duo, vier.
- tied klaar: loswerken uit bed (~75-85 s), bel om vrienden te zeggen waar hij is, veilige eerste ontmoeting.
- crack en warm klaar. HallCost.cs geschreven (wat kost de hal).
- dread klaar: stilte = hij is dichtbij, acht kleine dingen die maar één speler merkt.
- turn en together klaar (14.33). prices (per speler) wacht op teambeslissing.
- 14.35 uur: 0.6.0 op GitHub als release (Pieter vroeg het). Broncode nog niet gepusht.
- 14.36 uur: FOUT in 0.6.0 en 0.7.0-test: slot (spreuk, lasser) hing achter de deur, onbruikbaar; koevoet en dynamiet moeilijk te kopen. Fix in Drafts/Round11/hiding2.
- 14.41 uur: 0.7.0 start vanzelf (run/when07.sh -> run/build07.sh, log Temp/build07_run.log): met sloten, koevoet/dynamiet en lont hersteld. Trailer gepauzeerd (STATE.md), spel gaat voor.
- seamless klaar: wakker worden in bed, sleutelgat in plaats van zwart, hij buigt over je heen.
- friends klaar: echte opgenomen bewegingen (100STYLE, CC BY 4.0). Zit NIET in 0.6.0 of 0.7.0. Bronvermelding moet mee in de laatste versie.
- mocap klaar: demon loopt op echte opnames (100STYLE) en wolfsgalop (Quaternius, CC0); vanaf gevaar 0,93 op handen en voeten.
- ambience klaar: 44 echte opnames (CC0): deuren, kettingen, ratten, gefluister, strijkers, bedden per kamer.
- clip klaar: dragen gaat bijna niet meer door lijven (2800 naar 202 van 8640 momenten dieper dan 1 cm). Losmaken: handen trekken nog in de lucht.
- 14.52 uur: gereedschapstest van 14 fout naar 1 (muur van de hal liep door achter de voordeur; opening gemaakt in hiding2 blok 5). 0.7.0 wordt gebouwd (run/build07b.sh).
- 14.53 uur: 0.7.0 GEMAAKT: Build/All In/All In.exe en Build/All In.zip (219 MB), kopie Build/0.7.0. Start na 10 s; doorgang voordeur vrij gemeten; ontsnappen zelf nog niet gespeeld. Versie nu 0.8.0; laatste bouw start (run/build08.sh, log Temp/build08_run.log).
- 14.57 uur: trailer hervat (Pieter vraagt nieuwe trailer): clippen weg, transformatie erin; opname zodra laatste versie getest is.
- 14.59 uur: limiet van Pieter: alles klaar om 16.00. untie bijna klaar maar NIET in 0.8.0 (Drafts/Round11/untie/STATE.md). par08.sh: bouw en spelerstests naast elkaar. Temp/short_run laat look en lange avond weg: daarna wissen.
- 15.05 uur: 0.8.0 in Unity: gereedschapstest 53 van 53 goed (ook ontsnappen), achtervolging goed. Bouw en spelerstests lopen (Temp/par08.log).
- 15.07 uur: deadline nu 16.30. Volgorde: 0.8.0 (loopt), trailer opnemen, eindversie 0.8.1 met repair1 (bezem), repair2 (test transformatie), untie, polish, doors (elk met READY), zonder merge.js zolang geluiden 'changed by hand' zijn: fixes.js rechtstreeks op Assets.
- 15.08 uur: 0.8.0 GEMAAKT (Build/All In, zip 233 MB, kopie Build/0.8.0). Versie nu 0.8.1. Pieter: door deuren lopen en mandje van Gerald clippen: doors en basket in de maak.
- 15.14 uur: hal gemeten (Temp/Shots/hall_cost.txt): schilderijen 0,3 ms, webben 0,15, meubels 1,7, elke tweede lamp 4,2 ms. lamps-deel in de maak. Trailer 45 s: proefblad wordt gemaakt. Eindversie krijgt: repair1 repair2 untie polish doors basket lamps (READY).
- 15.20 uur: deuren klaar (dubbele, stevige deuren). Lichtonderzoek: Drafts/Round12/lighting/RESEARCH.md. Trailer wordt opgenomen (Temp/trailer_run.log). Daarna run/final.sh voor 0.8.1.
- basket klaar (mandje hing 16 cm in het kussen). lamps NIET erin: winst 0,2 ms, niet bewezen. HallCost.Whole meet effecten over het hele scherm.
- 15.26 uur: NIEUWE TRAILER (45 s): Videos/All In trailer.mp4; vorige heet '... 2026-12-24 13.54'. Controle meldde schok en flits (bedoeld), titel 0,3 s korter dan gewenst.
- 15.34 uur: DragPose: armen slap achter het hoofd (spel + trailer shot 12). Meting: alle beeldeffecten samen 7-8 ms, maar geen enkel effect apart boven 2,2 (TAA); lamps blijft eruit. final.sh gestart.
- 15.42 uur: deadline 16.45. Toolsproef + jacht OK met doors/basket/untie/polish/repair1+2. Trailer met armen en kast hersteld staat in Videos. Agents: walk, walk2, cost (16.00), trailerkritiek.
- 15.47 uur: 0.8.1 gebouwd (Build/0.8.1). Agents tot 16.05-16.15: walk, walk2, walk3, walkjudge, cost, worm (hij wringt zich door de planken in de eerste nacht). Daarna 0.8.2 en trailershots 06 08 10 11 18 en alle loopshots opnieuw (plan.mjs al aangepast; kast nog zwart maken met ffmpeg -video_track_timescale 60000).
- 15.48 uur: gebruiker: deur duwt je weg. doors2: altijd van je weg, nooit duwen (16.10).
- 15.49 uur: 2-spelersproef 0.8.1: 5-6 fouten (vast in deuropeningen -> doors2; rest -> repair3). Erbij: glue (samenvoeger), clip2, sound2. HallCost.Post meet nu FSR en gloed.
- 15.57 uur: transformatie was in het spel ZWART (mist op -300 m); hersteld (repair3) en in de editor gezien (TryTurn.cs). repair4 = alleen proef. Klaar: walk3 (met walk + HasMoves), sound2, cost. Tussenbuild 0.8.1 opnieuw.
- 15.59 uur: 0.8.1 opnieuw gebouwd met repair3+4 (transformatie zichtbaar). walk2, walk3, sound2, cost READY. 16.12: PARTS='cost sound2 doors2 clip2 walk walk2 walk3 worm glue' run/end2.sh, dan trailer opnieuw (01 03 04 05 06 07 08 10 11 12 18 19 22), build 0.8.2 (ForFriends.cs Version).
- 16.13 uur, **0.8.2** (in Assets, proeven lopen): cost (alleen FSR uit op volle grootte; de gloed op een kwart niet, niet gemeten), sound2 (deurgeluid op tijd), clip2 (gesleepte vriend niet door meubels, buit niet in muren), walk + walk3 (stap van de vrienden, eigen lijf, stap hoorbaar), walk2 (stap van de demon), worm (hij wringt zich tussen de planken, StareLength 8,5 s), doors2 + glue (deuren vouwen in het midden, niemand wordt weggeduwd), light1 (lampje bij de planken). TryStare.cs speelt de eerste blik alleen. Trailer: 01 06 07 08 10 11 12 18 19 22 opnieuw opgenomen, 0,06 s stilte voor de klap op 33 s.
- 16.28 uur: **echte fout gevonden en hersteld (ook in 0.8.1): een geparkeerde kamer kon dwars door de kamer van de speler staan** (onzichtbare muren na bv. stoelenkamer, hal, galerij). House.ParkedAt zet hem dan 500 m opzij; nagespeeld met volgorde 6 5 9 2 3 10: eerst fout, nu NIGHT OK. Passage: wie binnen 1,5 s na het menu weer binnenkomt, bleef in het zwart hangen (het oude sleutelgat ruimde het nieuwe op). walk4 (demon op de trap) en repair5 (deur naar voren vouwt niet) erin.
- 16.35 uur: **0.8.2 klaar**: `Build/All In/All In.exe`, `Build/All In.zip`, kopie `Build/0.8.2/`. Starttest PLAYERS OK; twee spelers in de exe NIGHT EXE OK (236 s, drie nachten). Op GitHub als release v0.8.2 (zelfde sha256), README op main bijgewerkt (commit 2b689c7, alleen README; broncode niet gepusht). Trailer: `Videos/All In trailer.mp4` (16.15 uur). `gh` staat op account pieterneyt-sys; voor een release is PieterNeyt nodig.

## 25-12-2026: Drug room en de trip
- Op vraag van Pieter eerst de drugskamer en de trip; het miniplan wacht. 11 agents in `Drafts/Round13` (look, giant, nursery, finale, room, friends, friends2, world, world2, voice, game), afspraken in `BRIEF.md` en `FINALE.md`. Nog niets ervan zit in het spel.
- Twee extra editors op kopieën naast het project: `Hotel-models` en `Hotel-models2`. Mogen weg als dit klaar is.

- Op vraag van Pieter loopt het miniplan nu mee: 7 agents in `Drafts/Round14` (hunt, hours, map, people, lobby, shop, friendly), eigen editor op de kopie `Hotel-models3`. Punten staan in `Plan/BESLIST.md`. Nog niets zit in het spel.
- 00.37 uur: Pieter slaapt; alles afmaken en testen tegen de ochtend. Volgorde: 1) Round13 samenvoegen, testscene, meten; 2) Round14 erbij; 3) hele nacht en twee spelers proberen. Punt 4 (vriendelijkere spelers) mag erin: ja van Pieter. Niets committen of pushen, geen build.
- 00.45 uur: extra wens van Pieter: Gerald levendiger (agent gerald in Round14).
- 00.55 uur: extra wensen van Pieter (BESLIST 12-15). tied start nu; feel, life, demon en home staan in `Drafts/Round14/QUEUE.md` en starten zodra andere agents klaar zijn.
- 00.55 uur: sneller werken: check.sh slaat over wat niet veranderd is en doet hoogstens 3 compilaties tegelijk; vierde kopie `Hotel-models4` voor tied, gerald, friendly en lobby; agents testen grote stukken in één beurt.
- 01.12 uur: Hotel-models twee keer gecrasht op de videochip (00.17 en 00.50; de tweede in een beeld van de finale). Pc zit op 100%: nog 2 compilaties en 2 tekenende editors tegelijk.
- 02.15 uur: klaar: voice, hours, friendly, map, friends2, game. Agents werken nu tegen een vaste basis (`Drafts/Round14/Base`, staat in .gitignore); `Drafts/Round13/merge.sh $(cat Drafts/Round13/order.txt)` zet de delen altijd vanaf die basis in Assets. Met de hand samengevoegd in `Drafts/Round13/main`: Air.hlsl (look + world2), de geluiden in TripSetup, "Trip heart". Eerste keer in het echte project: alles compileert; modellen worden gemaakt.
- 02.45 uur: **de trip zit in het project en speelt helemaal door** (scene `Trip`: Enter = eten, cijfers = stukken, F = finale): 102 s, 0 fouten. Kleur en buiging groeien mee met `TripMood`. Beelden `Temp/Shots/trip2_a/b/c.png`. Nog fout: tijdens de finale bedekt iets bruins het beeld van 78 tot 84 s, de kleine mensjes zijn niet te zien, de rits stond op de tafel. Kost op deze pc 2 tot 5 ms videochip boven nuchter, gemeten terwijl andere editors werkten.
- 02.45 uur: ook in het project: vriendelijkere spelers, vertakte kaart met drugskamer, klok met uurschreeuw, winkelmenu en Gerald soms weg. Scene Night opnieuw gemaakt: 30 deuren, 240 lootplekken, 42 verstopplekken. Mandje van Gerald weg. Proeven lopen.
- 02.35 uur: Hotel-models voor de derde keer gecrasht op de videochip, opnieuw geopend. Niets kwijt.
- 02.46 uur: alle agents stonden 7 minuten stil omdat mijn meting beide tekenplekken (.draw1 en .draw2) niet teruggaf; vrijgegeven.
- 02.58 uur: hunt klaar (hoort hem gemiddeld 7-8 s voor je hem ziet, was 2; begint het verst weg; nooit uit het niets) en feel en demon gestart. Kamertest op de nieuwe kaart: NIGHT OK. Avondtest goed op een stap na (de test zelf las de kaart oud, hersteld). Paddenstoel in de echte nacht: eten, gepakt worden en nog eens mogen: goed; hele trip: fout in de finale (mesh weg door de bouw van een tweede scene), bij finale gemeld.
- Samenvoegen gaat nu met `AgentScripts/merge-all.sh [trip|night]` (delen en volgorde: `Drafts/Round13/order.txt`, half werk: `Drafts/Round13/ready.sh <deel>`), testen met `AgentScripts/play-all.sh`.
- 03.15 uur: **stand bij het bereiken van de gebruikslimiet.** Samengevoegd en gespeeld (een speler): trip (alle vijf tussenstukken, 0 fouten behalve FoldAct), hele avond, jacht, paddenstoel in de nacht: goed. Net samengevoegd, uitslag nog lezen in `Temp/merge.log` en `Temp/play.log`: nieuwe finale, ballonnen/rits, voorbereiden (Prepare), tied. Script: `AgentScripts/merge-all.sh`, daarna `play-all.sh`.
- Open: (1) FoldAct regel 170 fout + 1,4 miljoen driehoeken + gaten (world2 bezig); (2) gepakt worden op seconde 40 van de trip duurde langer dan 12 s, een keer, oorzaak onbekend; (3) zwarte vlekken in de keel (world bezig); (4) trip wat donker (look bezig); (5) nursery, life, home, feel, demon nog niet in het project; als ze klaar zijn: `Drafts/Round13/ready.sh <deel>` of in `order.txt`; (6) versie van de lijn een keer verhogen; (7) niets met twee computers geprobeerd; (8) videochip in rust meten; (9) kopieen Hotel-models t/m 4 weg na ja van Pieter.
- 04.50 uur: limiet weer vrij. Uitslag van 03.23: hele trip 0 fouten, alles hersteld; paddenstoel in de nacht goed (ook gepakt op seconde 40); avond goed, op een keer vastlopen na (wordt nagekeken). **De keel werd geen vlees meer**: de shaderblokken van `world` waren weggevallen, teruggezet. Nieuw in de samenvoeging: `life` (ratten, motten, spin), de laatste `nursery`, `world` (geen zwarte vlekken meer), `world2` (vouwen zonder fouten en 281.000 driehoeken, kleine mensjes meteen te zien). Versie wordt 0.9.0, want de lijn is veranderd.
- 05.15 uur: **alle delen klaar en samengevoegd** (volgorde in `Drafts/Round13/order.txt`): ook `home` (slaapkamer in 8 stappen, trofeeën in de hal, moe na een nacht), `feel` (vlammen, licht en hangende dingen reageren op hem), `demon` (17 gebaren van host en demon, kijkt door een kier als een vastgebonden speler lawaai maakt), `look` (donkere delen gloeien). Trip van 04.49: 0 fouten, alles hersteld, 13 tot 25 ms per beeld, vlees weer goed, finale met deksel, poppenhuis en plank.
- Vastloper met iets groots in de armen: **fout van de testspeler, niet van het spel.** Met het skelet stopt hij 1,40 m voor een dichte deur; de test wilde tot 1,40 m (1,10 + 0,30) komen. Speling 0,40 m. Nieuwe test: `night-loop.sh large` draagt alles wat groot is van de gang naar de slaapkamer.
- 06.20 uur: **eindstand van de nacht, versie 0.9.0, alles in het project en alle drie de scènes gebouwd.** Gespeeld door een testspeler, alleen: drie hele avonden op rij goed (een keer was Gerald weg: niets verkocht), jacht, gereedschappen, alle kamers, alles wat groot is naar huis dragen, paddenstoel tot het einde en gepakt halverwege (4 van 4), hele trip 0 fouten en alles hersteld.
- Gemeten: avond 75 tot 98 beelden per seconde; trip 10 tot 12 ms per beeld (nuchter 10,3), in dezelfde rust; losse haperingen tot 490 ms in de eerste stille seconden en 445 ms bij de keel, nog niet opgelost.
- Hersteld bij het samenvoegen: `feel` struikelde over de drugskamer en over dingen zonder mesh; `merge-all.sh` meldt nu als een scène niet gemaakt is.
- Niet bewezen: twee echte computers, alle geluiden met het oor, een hele ontsnapping uit de touwen met de hand, gamepad. Stoelenkamer is volgens de meting te donker.
- Overdracht voor een nieuwe sessie geschreven: `Plan/VERDER.md` (prompt bovenaan, open punten, vragen). Vanaf nu rechtstreeks in `Assets` werken en `merge-all.sh` niet meer draaien.

## 25-12-2026, voormiddag: deel A van Plan/VERDER.md
- A2: slaapkamer, booggang, badhuis en stoelenkamer leesbaar gemaakt met lampsterkte en ondergrens per kamer, zonder extra lampen; demon leesbaar tot 6 m; `night-look.sh` minder streng; `RoomLight` struikelt niet meer zonder camera.
- A5: drugskamer doorlopen, poederhopen en badmatje hersteld.
- Namen: het naamveld bij WITH FRIENDS weigert tekens die het lettertype niet kan tonen. De getypte naam staat boven het hoofd in de lobby en in de nacht, en bij de volumeregelaars. Niet bewezen tussen twee echte computers.
- Onverkochte loot blijft liggen waar de spelers hem legden; de verhuizing naar de schoorsteenmantel is weg. `night-loop.sh` controleert dit na een nacht en na CONTINUE. Editors die tegelijk spelen, delen één save.
- De voordeur: zodra de lont brandt schreeuwt hij en komt hij lopen, zodat hij 2,5 s na de knal aan de deur is. Uit het zicht hoogstens 14 m/s, in het zicht 6,6. 2000 gesimuleerde eindes: hij pakt iemand in 26 / 49 / 73% met 1 / 2 / 4 spelers (was 15 / 29 / 52%). Gespeeld vanuit de crypte en de eetzaal. Nieuw: `AgentScripts/ending.sh`.
- A4, touwen: luid trekken is nu een echte keuze. Het slijt drie keer zo snel, maar het bed is tot 60 m te horen (een dichte deur telt als 5 m). Simulatie: stil 67 s en hij komt in 18% van de spellen; luid 52 s (27 tot 82) en hij komt in 71%; wie luid blijft trekken als hij er is, komt in 37% nooit los. Touw blijft uit handen en onderarmen, armen gaan bij het opstaan niet meer door de dijen, en de teksten zijn een korte regel. Nieuw: `AgentScripts/ropes.sh` en `ropes.sh loud`.
- De reus in de trip heeft echte armen: mouwen van schouder tot pols met een elleboog, jas en benen tot de vloer, een hals die meebuigt, en geen tweede kin meer achter het masker.
- A7, ratten: ze gaan om elkaar heen en waarschuwen opnieuw bij een andere deur. Ratten en trillende dingen waarschuwen vroeg op 6 m en om middernacht op 9 m.
- A8: middernacht in één keer gespeeld: film, schreeuw, demon.
- Demon: houdt zijn hoofd uit de meeste kastdeuren (na middernacht 14 van 21 schoon). Is er een losse speler thuis, dan kijkt hij nog in ongeveer 15% van de keren in de slaapkamer (simulatie).
- De meldingen in de nacht en het eindblad noemen de zelf getypte naam (`NetPlayer.NameOf`). Wie weg is voor het einde, staat op het eindblad met de naam van zijn personage. Iedereen moet dezelfde build hebben. Niet bewezen: twee echte computers.
- Trip: drie stukken uit negen, geloot en eerst wat de anderen het minst hadden, dan altijd de reus; voorbij zodra je landt (37 tot 48 s plus 31,5 s finale). 20.000 gesimuleerde trips: elk stuk even vaak, nooit dubbel. Alle tripgeluiden laden op de achtergrond.
- Rits: iets duwt vijf keer van binnen, dan stilte, dan barst de vriend open met bloed op de lens en komt je eigen gezicht schreeuwend op je af. Gore op Less maakt er wijn van. Niet meer zwart op het einde.
- Finale: de kamer waar je echt staat wordt opengezaagd, dak en alles wat hangt gaat mee omhoog, geen zwart meer; hij leunt zo dat je zijn gezicht ziet en legt zijn hand naast je. Gespeeld in hal (onder de gaanderij), slaapkamer, bibliotheek, drugskamer en eetzaal.
- Nieuw spel begint weer met de openingsfilm (SPACE vasthouden slaat over), ook samen; een bewaard spel gaat meteen naar de kamer. Gespeeld van menu tot wakker worden.
- Aanwijzingen staan onderaan het scherm in plaats van in het midden, lichte letters op een donker strookje, met een klein stipje in het midden als er iets te doen is. Praat er iemand, dan staan ze boven de ondertitel.
- Openingsfilm helemaal opnieuw opgenomen: de gezichten van nu, eigen bleek licht op de mensen zodat ze lijken op het spel, en het busje staat op de weg.
- Trailer v4 (58,5 s, `Drafts/Round15/trailer/All In trailer v4.mp4`): begin zonder verandering, Gerald met "One night, I booked. One.", paddenstoel en reuzenhand zonder de rest te verklappen, nieuwe touwen, schrik helemaal op het einde na "Guys?", nieuwe muziek. Code: `Assets/Editor/Trailer`, `AgentScripts/trailer`.
- Demon: deuren vliegen open als hij ze opendoet, aan beide kanten, zodat hij niet meer door een half open deur loopt.
- Demon in beeld: 2,7% van de tijd buiten (gemeten in het spel).
- Portrait gallery: de vier luiken achter de schilderijen waren stuk. De Tourist en de Big one zagen de buit niet en konden er niet bij (rand op 1,50 m, ogen op 1,25 en 1,40 m); één luik ging niet open omdat er "Poke it" op zat. De buit ligt nu vooraan, en een portret dat iets verbergt kun je niet meer porren. Nieuwe proef `night-loop.sh stashes` opent elke plek met een deksel in elke kamer, met de ogen van de kleinste.
- Proeven met echte exe's: ze lopen nu van het bed, weten dat Gerald soms weg is, en melden zich na het weggaan weer met hun eigen nummer. De laatste twee zijn nog niet opnieuw gebouwd en gespeeld.

## 26-12-2026, avond: plan 0.10.0 en eerste twee punten
- Nieuw plan: `Plan/AllIn_plan_0.10.0.md` (alles in 1 release).
- Hangt de bom aan de deur, dan kan Gerald ze niet meer nemen en niemand meer neerslaan. Compileert, nagerekend met `chase-sim.sh`, nog niet gespeeld.
- Open microfoon is de standaard. Wie al zelf koos, houdt zijn keuze.

## 27-12-2026, nacht: de Slokkop (model)
- `Glutton.prefab`: gezicht dat uit de kasteelmuur breekt, met wonden, vleeswortels in de muur, slijm, plas en brokken. `Glutton.cs` maakt muur en wortels, `GluttonFace.cs` het gezicht, `GluttonMouth.cs` beweegt het (ademen, kauwen, slikken, met geluid).
- Neus, lippen, tanden en mondbewegingen komen uit ICT-FaceKit (MIT). De licentie staat in `Assets/Editor/Models/Face` en moet in de credits.
- Ogen zijn dichtgenaaide wonden, tanden staan vast in de kaak, het hoofd ademt mee. `GluttonSlime.cs`: slijm blijft tussen de tanden of loopt over de huid.
- Tanden door de lippen: 0 op 9 momenten van een ronde (`bash AgentScripts/glutton-check.sh`).
- 60 677 driehoeken van dichtbij, 4 851 van ver. De muur is 3 m hoog. Snelheid in het spel niet gemeten, en nog niet in een nacht gezet.
- `bash AgentScripts/glutton.sh` maakt hem opnieuw, met `Temp/Shots/glutton.gif`.
- Eigen geluiden: `GluttonSound.cs`, gebouwd op de adem, slok en het malen van de tandenmond. Adem in/uit, kauwen, slijm, druppels, hartslag, slikken, en `Glutton eats` voor als hij gevoed wordt (nog nergens aangeroepen, want het voeden bestaat nog niet).
- `bash AgentScripts/glutton-sound.sh` maakt ze opnieuw en zet ze onder het beeld in `Temp/Shots/glutton.mp4`. De Mixer kent ze pas als de scène Night opnieuw gemaakt is.

## 27-12-2026, nacht: nieuwe loot, groep 1 van A3 (alleen de modellen)
- `LootGore.cs`: Pen through an eye, Watching book, Skull goblet, Served hand, Iron mask, Ring finger. Elk onder 20 000 driehoeken van dichtbij. Nog niet in `Goods` (prijs, gewicht) en nog niet in de kamers.
- `bash AgentScripts/gore.sh` maakt ze opnieuw en geeft `Temp/Shots/gore.png`.
- Groep 2, `LootCurious.cs`: Stuffed toad, Bone hourglass, Soap with hair, Thumbscrew, Hand mirror, Restless bottle (het beest erin beweegt, `BottleThing.cs`). Ook alleen modellen. Foto: `Temp/Shots/curious.png`.
- De 12 stukken van 170 203 naar 71 462 driehoeken samen (-58%), nu 2 200 tot 8 000 per stuk. `Sculpt.WithoutUnseen` (`SculptUnseen.cs`) bekijkt een model van 120 kanten en haalt weg wat nergens te zien is; ogen hebben ringen op de kleurranden (`EyeRings`); minder zijden aan haren, parels en klinknagels; lagere fijnheid.
- Slokkop van 130 751 naar 45 156 driehoeken van dichtbij (-65%). Gezicht 70 074 -> 17 270 en 35 550 -> 9 333 punten (die bewegen met 10 mondvormen), muur 32 774 -> 11 658 (achterkant weg). Tanden door lippen: 0 op 9 momenten. `Model.Report` telde bewegende huid niet mee, nu wel.
- Plan 0.10.0 bijgewerkt: wat klaar is staat erin, elk nieuw model moet meteen licht zijn, en een lijst "Renders die nu al kunnen".

## 27-12-2026, nacht: de spiegeldeur van de laatste nacht (A1, alleen het model)
- `MirrorDoorModel.cs`, `MirrorDoor.cs`: zwarte keel met tanden, 34 ogen die volgen en knipperen, zwarte spiegel met een gestalte die te laat meebeweegt, 7 handen aan tralies, vlees over de scharnieren dat klopt en scheurt, slijm van de Slokkop. `Show(..., opening)` is het openen (7 s).
- Nog niet: in het kasteel hangen, geluid, zwart gas over de vloer, je eigen personage in de spiegel.
- `bash AgentScripts/mirrordoor.sh` maakt ze opnieuw en geeft `Temp/Shots/mirrordoor.gif`.
- Spiegeldeur van 49 977 naar 22 126 driehoeken (-56%). De gestalte is nu een plaatje van 96 x 160 op 2 driehoeken in plaats van 3 816. `Count.Of` (`AgentScripts/Count.cs`) toont de driehoeken per deel van een model.
- Loot groep 3, `LootDead.cs`: Wine of 1666, Two-headed rat, Grave crown, Finger inkpot, Pearl razor, Headsman's axe. 270 tot 1 400 driehoeken per stuk. Alleen modellen. Foto: `Temp/Shots/dead.png`.
- Groep 1 en 2 nog eens verlaagd: samen van 71 462 naar 31 490 driehoeken.

## 27-12-2026: plan 0.10.0 geknipt in NU en LATER
- `Plan/AllIn_plan_0.10.0.md` herschreven, met 24 minigames als voorstel (B9). Nog niets gebouwd.
- Nagekeken in de code: er zijn 24 taken, en de deurnummers (`NightRing.DoorId`, `ulong` in `House`) laten nog maar 1 extra kamer toe.
- Tweede ronde: riem, aanval van de poetsvrouw, onmogelijke verbindingen, TortureRoom, Cellar, Kitchen, orangerie, narrentheater, 2 trippy gangen en logboek naar NU. Nu 34 minigames als voorstel.

## 27-12-2026: splitsende trapgang en lootgroep 4 (modellen)

- `SplitStairs.cs`: gang die splitst, links een trap omhoog, rechts een trap omlaag, elk om een bocht met een deur aan het einde. Hoogteverschil 3,6 m per kant, trap 3 m breed. 23.032 driehoeken (Bent corridor: 39.275). Tonen: `bash AgentScripts/stairs.sh`. Nog geen botsing, schuilplek of loot, en nog niet in het kasteel (stap 8).
- `LootStately.cs`: urn, scepter, wandelstok, portret dat de ogen sluit (`PortraitLids`), pruik in doos, lantaarn. Nog niet in het spel. Alle 33 nieuwe stukken moeten nog gedetailleerder en enger.

## 27-12-2026: de Kurkentrekker, testgang

- `Screw.hlsl` in de kleishader draait enkel de plaats op het scherm; licht, schaduw en botsing blijven die van de rechte gang. Staat uit zolang `ScrewHall` er niet is.
- `Screw.unity`: gang van 26 m (3.228 driehoeken) met een gast op het plafond (2.742) en een vriend. In Play doorgelopen, 88 tot 188 beelden per seconde in de editor. Met `CalmCamera` helt hij enkel 40 graden: nog niet bekeken.
- Nog niet getest: met 2 spelers, en de overgang naar een echte kamer. Zonder TAA in deze scène, want draaien geeft daar mogelijk vegen.
- De Klif: `Cliff.hlsl`, `CliffHall.cs`, `Cliff.unity`. Gang 3.228 driehoeken, wie er hangt 2.695. In Play tot halverwege gelopen, 115 tot 164 beelden per seconde in de editor: de eerste laat los, de tweede hangt klaar maar is nog niet van dichtbij bekeken. `CalmCamera` nog niet bekeken. Maken: `screw.sh Screw` of `screw.sh Cliff`.
- De Klif heeft een zijgang naar rechts, halverwege; de vloer zakt nu naar alle kanten weg. Zwart springend plafond opgelost, ook in de Kurkentrekker: de dieptepas en de kleurpas rekenden de buiging niet exact gelijk uit, nu `precise` in `Screw.hlsl` en `Cliff.hlsl`. `AgentScripts/Jumps.cs` meet het: ergste sprong van 133 naar 56, een rechte gang geeft 49.

## 27-12-2026: 0.9.9, alles van NU
Uit de verslagen in `HotelAgents/notes/010-*.md`. **[gezien]** = in Unity bekeken of gemeten door wie het maakte, alleen en op 1 computer. Al de rest compileert, maar is **niet getest**. Met 2 echte computers is nog niets getest.

**Kasteel**
- Geen limiet op kamers meer. Elke nacht een andere greep uit de kamers (12, 16, 20, 24, daarna wisselen er 6) en andere verbindingen, ook onmogelijke. Een kamer met een lichaam, een deel van Gerald of een bomonderdeel blijft.
- Nieuwe kamers: Kitchen, Torture room, Cellar, orangerie (een wortel kruipt naar je voeten), narrentheater (het gordijn gaat open en een spiegel zoekt je) en de kamer van de Slokkop.
- Nieuwe gangen: splitsende trap, wasgang, laarzengang, kerkergang, ademende gang, spiegelgang; Bent en Entrance corridor doen mee. Hoogstens 1 vreemde gang per nacht: slokdarm, Kurkentrekker of Klif.
- Overal weer de standaarddeur, rustigere kamers, geen deuren meer vlak naast jullie kamer, en de eetzaal de eerste avond op haar oude plek.
- Geheime gang door een kast met een losse achterwand. De andere vijf soorten: zie "Na 17.15 uur".
- De ramen van de troonzaal tonen dezelfde tekening als het licht op de vloer **[gezien]**. De zijdeuren van de troonzaal blijven dicht tot er iemand binnen is geweest.
- De Cellar heeft een eigen achtergrondgeluid; 2 plaatsen voor loot waar je niet bij kon (Crypt, Drug room) zijn verzet.

**Nachten en taken**
- Nacht 1 duurt 6 minuten, daarna 9.
- Taken zijn van het team, zonder namen, en vragen samen precies zoveel mensen als er spelers zijn. 1 of 2 bomtaken per nacht; de andere geven munten, een voorwerp, een slot dat opengaat, of een demon die achterloopt.
- De bom vraagt 5, 6, 7 of 7 onderdelen voor 1 tot 4 spelers. Een los onderdeel tikt, en ligt vanaf de vierde nacht in de mand in de grote hal.
- 34 minigames: 24 van de oude kamers korter of nieuw, 6 in Kitchen, Torture room en Cellar, 4 in orangerie en narrentheater. Een fout kost nergens voortgang en lokt de demon hoogstens 1 keer per taak.
- De pop naaien: een prik duwt een vriend ongeveer een halve meter opzij.

**Loot en voorwerpen**
- 33 nieuwe stukken met prijs, gewicht, kamer, greep en tekening **[gezien]**. Daarna nog 2, niet getest: Golden orange (orangerie) en Jester's collar (narrentheater).
- 38 tot 46 stukken per nacht in plaats van 110, volgens spelers en nacht; hoogstens 6 per kamer, en in elke kamer 1 zeldzaam stuk dat enkel daar ligt.
- Nieuw bij Gerald: Door wedge, Wind-up mouse, Homesick yarn, Nosebleed tonic, Chalk (vrij tekenen) en Lonely heart. Het touw span je alleen voor een deur, de bril toont warmte, de Bell is weg.
- Shrooms gaan in je zak en eet je pas door 1,5 s in te houden, 1 per nacht en niet met loot op zak. Tijdens een trip jaagt niemand op je en neem je niets. Rainbow is weg. Elke trip heeft eigen muziek.
- De Slokkop: voer hem loot tot hij boert en slaapt. Wat geen loot is, spuwt hij terug **[gezien, alleen de host]**.

**Vijanden**
- De demon weet niet meer in welke kast je zit; je stappen verraden enkel door welke deur je ging **[gemeten in het echte kasteel]**. In nacht 1 en 2 begint hij rustig en ver weg. In een vreemde gang ben je maar 30 s veilig.
- Hij zoekt afwisselend spelers op. Nieuwe stappen per vloer, en je hoort je eigen hart en adem als hij dichtbij is, met een schuif "Steps, heart and breath" **[gezien, niet beluisterd]**.
- Fluiten met H: vrienden horen je tot 3 kamers ver, de demon ook.
- De kar van de poetsvrouw gaat nergens meer door **[gemeten: 0 op 7.500]**. Grotere, spiegelende plassen; ze valt aan en gooit je in haar kar, een vriend kan je redden **[gezien, met een nagebootste vriend]**.

**Laatste dag**
- Spiegeldeur met een spiegel waarin je jezelf net te laat ziet, en nieuwe films: Gerald breekt uit de muur, de demon en de poetsvrouw.
- Hangt de bom aan de deur, dan is het gewonnen: nieuwe slotscene, en daarna wandelen jullie naar buiten **[gezien]**. Wie Gerald doodt, hangt met zijn hoofd aan zijn riem **[gezien]**.
- Iedereen dood: Dinner, een film van 28,2 s, daarna TRY AGAIN of NEW GAME. TRY AGAIN geeft de munten en spullen van voor die dag terug **[gezien, 1 keer als host]**.
- Doden zijn die dag voor iedereen te horen.
- Muziek die opbouwt tot aan de deur; je hartslag volgt de maat.
- De jacht is moeilijker. In de simulatie wint een beginner 26 tot 34%, een gemiddelde ploeg 67 tot 77%, een goede 78 tot 84%. Niemand wordt 2 keer binnen 14 s geraakt.

**Scherm**
- Nieuwe lobby, takenlijst kort in beeld en volledig in focus, taken blauw in focus, loot feller, winkel in 3 bladen, logboek met L, een tekening van het doel op de muur bij de bom.

**Weten**
- **Oude bewaarde spellen vallen weg.**
- A9 (onzichtbare spelers in de crypte) is niet na te maken en dus niet hersteld.
- Fluiten heeft nog geen knop op de gamepad.

### Na 17.15 uur, 27-12-2026 (`next` tot 18.10 uur)
Zelfde afspraak: **[gezien]** is bekeken of gemeten door wie het maakte, de rest is **niet getest**. De volledige bouw van dit geheel is nog niet af, dus niemand speelde het al.

**Kasteel**
- Zeven gangen kregen onderweg een afslag met een derde deur: slokdarm, Kurkentrekker, wasgang, laarzengang, kerkergang, ademende gang en spiegelgang. Zo heeft elke gang naast de ingang minstens 2 uitgangen; een uitgang kan dichtgemetseld zijn. In de simulatie heeft nog 6,2% van de nachten te weinig onmogelijke deuren (was 15,0%).
- Spiegelgang: stenen vloer en doffe, gevlekte spiegels. Bent en Entrance corridor zijn ongeveer 30% donkerder.
- Vreemde gangen: de Klif boog bijna niet en doet dat nu wel. Deuren, namen, prijzen, richten op loot, geluid en glas gaan mee met de bocht.
- Torture room en Kitchen waren veel te licht en zijn nu donker zoals de Cellar **[gezien en gemeten in Night]**.
- De zes soorten geheime gangen (kast, schilderij, boekenkast op de galerij, haard, rooster, luik) zijn klaar in de tak `rooms`, maar zitten **nog niet in `next`**. Van elke soort is 1 weg gelopen in een kasteel van 12 kamers **[gezien]**; in de nieuwe kamers staan ze nog niet. Ze leiden nooit naar een kamer die dicht of er niet is (nageteld, 0 op 3 x 200 nachten).

**Laatste dag**
- **De spiegeldeur kon niemand aanklikken**, dus de laatste dag was niet uit te spelen. Hersteld (`MirrorHandle`), enkel in code.
- De ene film gaat zonder los beeld over in de volgende. Gasten horen de doden. Wie midden in de laatste dag stopt, begint die dag weer helemaal. De dag eindigt ook als iedereen die nog leefde het spel verlaat.
- De jacht is zachter voor beginners (cijfers hierboven).

**Loot en geld**
- Meer spelers geven minder extra loot: 38 stukken voor 1 speler in nacht 1, 46 voor 4 spelers vanaf nacht 6. Volgens de rekening van hele spellen (`coins-sim.sh`, met geschatte spelers) worden 4 spelers nog altijd te rijk vanaf nacht 4 of 5. Voorstel aan het team: elke nacht iets duurs bij Gerald.
- De Slokkop blijft zoals hij is, zonder beloning **[beslist]**.

**Scherm en geluid**
- De vloer in de lobby flikkerde als de deuren opengingen: er lagen er twee op elkaar. Hersteld **[gezien en gemeten]**.
- Lobby met 1, 2 en 4, winkel, logboek, instellingen en eindblad zijn bekeken en opgekuist **[gezien, met een oudere scene Night]**.
- Fluiten riep een geluid op dat niet bestond. `night.sh` maakte 18 geluidsbestanden niet, en van een nieuw kasteel de gele jas, de schoenen en het briefje niet. Hersteld.

**Proeven, allemaal geschreven en nog niet gedraaid**
- `big-test.sh`: alle bestaande proeven na elkaar met 1 tabel. `core 1/2` en `core 2/2`: het belangrijkste, elk hoogstens 25 minuten.
- Host en gast als 2 echte exe's op 1 computer: `two-lastday.sh`, `night-cases.sh`, `night-tasks.sh`, `night-items.sh`.
- `names-check.sh` vergelijkt zonder Unity elke naam van een geluid of model met wat er gemaakt wordt.

### Van 18.30 tot 19.20 uur, 27-12-2026 (`next`)
De geheime gangen zitten nu wel in `next` en staan in 13 kamers. De laatste dag is alleen helemaal uitgespeeld: 3 wegen, iedereen dood, stoppen en verder spelen, 0 fouten **[gespeeld]**.

**Hersteld**
- Introscène in de auto: een witte lichtbol sprong aan en uit op de borst van de nerd. Zijn model heeft 48 punten zonder richting, daar deelde `Clay.shader` door nul en de gloed maakte er een bol van. Nu op 3 plaatsen `SafeNormalize` **[gezien, live met de nerd en de dikke]**. `TryDrive.cs` meet het flikkeren, `BadPoints.cs` zoekt zulke punten in alle modellen (175 modellen hebben er).
- Ontsnapping van Gerald: hij ging door de geschilderde nacht achter hem; die staat nu 2 keer zo ver **[gezien]**.
- De donkerste kamers kregen meer licht (`NightSetup.Bounced`) en de laatste minuut dimt minder (`NightClock.Milder` 0,5 naar 0,38).
- Wie het pauzemenu open had als de vluchtfilm begon, kon daarna niet meer bewegen. Iemand die net binnenkwam gaf een fout in de winkel. Spullen die je liet vallen in een kamer die bij de host niet staat, vielen seconden lang. Het spel verlaten tijdens het ritueel gaf een fout. Vlees of een emmer in je armen duwde je door de muur. In de drugkamer stonden een gordijn en een bank voor de kranen.

## 27-12-2026: 0.9.10, nieuwe kamers en Het Bos
- Nieuwe kamers met taken, loot, schuilplaatsen en geheime doorgangen: orangerie, narrentheater, balzaal, trouwzaal, wapenzaal, omgekeerde kamer.
- **Het Bos** achter de Slokkop, 1 keer per spel. Door de keel kruipen, uitgespuwd in het bos, oog als maan, man in de boom, hart (200 munten), brandend uilbeeld, figuren met kappen die enkel bewegen als je niet kijkt, terug naar de mond, cutscene waarin hij je uitspuwt. De slaapkamer die er geen is, is weg.
- Regels van Pieter: niemand moet mee en niemand kan het blokkeren. De mond telt 10 s vanaf de eerste. Voor wie buiten blijft loopt de nacht door. Middernacht in het bos telt als thuis. Eruit voor middernacht: minstens 60 s. Niet starten na middernacht, op de laatste dag of met een brandende lont. Veilig in de mond: meekijken met wie nog buiten is. Te laat: dood.
- Kaarsen van luchters sprongen: alle vlammen zaten in 1 deel met oorsprong nul. Nu elk op haar eigen lont, en RoomMaker weigert een model waar dat fout is.
- Haspel van het zilver vissen duwde de speler weg: botst niet meer zolang iemand hem vasthoudt.
- NightSetup van 8,5 naar 3,75 minuten.
- Bekend, voor 0.9.11: maan en spiegellamp in het theater zijn hoekig van dichtbij; twee proefparen naast elkaar (SLOT) werkt nog niet; mond en achtervolging tot 630.000 driehoeken.

## 28-12-2026: opgeruimd, voor 0.9.11
- Het verhaal van voor de nachten is eruit: scènes Castle, Dinner, Cellar, Below, Escape, Home en Hunt, de rondleiding in de hal, de oude video van de opening, de ketting tussen twee spelers, gastenboek, privébriefjes, schouders, en alle code en tests die enkel daarbij hoorden. Ruim 35.000 regels minder. Terug te vinden met de git-tag `before-cleanup`; de scènes zelf staan nog in de andere mappen van HotelAgents.
- Alle kamers en modellen blijven. `Hall.unity` blijft, want `NightSetup` bouwt er de nacht op.
- `lines.json` en `Parts` blijven: de dwaler in de trip (`TripWanderer`) zegt er nog zinnen uit.
- Zes toetsen die niets meer deden zijn weg (ketting, wijzen, koffer, gastenboek, briefje, ander lichaam).
- `TryNightLoop` rekende nog met de volle prijs van een fakkel, Gerald vraagt solo de helft.

## 28-12-2026: na het spelen
- **Intro:** gesprek herschreven per groep van 1 tot 4 (alleen: de radio), Geralds recensie altijd erin, alles live. Overslaan: geen rood scherm meer, de film loopt door tot iedereen overslaat. Uitladen hangt af van wie en met hoeveel je bent.
- **Bediening:** links klikken opent geen deuren meer (enkel E); een deur luistert na een klik even niet; hoorn en deur zitten elkaar niet meer in de weg; shrooms zijn te eten.
- **Onder de kaart vallen** is doodgaan (getest: na 3 s dood, spullen liggen boven).
- **Nacht:** 8 minuten (de eerste 6). Ritueel: 3 ingrediënten en 1 keer roeren. Winkel: uitleg enkel bij erover hangen.
- **Finale:** nieuwe film in 8 shots. Gerald lijdt, zijn vingers groeien 1 voor 1, zijn hoofd verandert schokkend, zijn rug groeit, dan breekt hij uit. De ketting hangt nu na de arm (`LordChain`). Het nachtdoek achter het raam stond 65 cm achter hem en sneed door hem: nu 3,6 m.
- **Vrij zicht:** het bordje met de beweging staat links van de tekst en niet meer op het werk; de takenlijst verdwijnt zolang je aan een taak bezig bent; hand weg voor het slot van de ijzeren maagd, de sluier en de marionet.
- **Vakken:** 2 voor hulpmiddelen (toets 1 en 2) en 3 voor loot (3 tot 5, Nerd ook 6). Een hulpmiddel mag ook in een lootvak, loot niet in een hulpmiddelvak. `CarryRules.cs` was dode code en is weg.
- **Martelkamer, keuken, kelder:** stroomstoel voor een vriend, slippers, bel met hand, bonnen met jullie namen, hand in de nis, schommelstoel, plus nieuwe props. Zie `Assets/Scripts/Night/Scares`.

## 28-12-2026, middag: portier, minigames ronde 2, angst
- **Nachtportier** (`NightPorter`, `PorterBody`, `PorterSetup`): komt uit een portaal in de vloer achter de balie links van de slaapkamerdeur, vertelt de taken, wijst en zakt weg. Komt enkel terug als iemand met een bewijs in de buurt is. Elke taak geeft nu een **vinger met een kaartje** (`Good.Proof`) in plaats van de beloning zelf; hij eet hem op en geeft het bombonderdeel, de munten, het hulpmiddel, de open deur of een uur rust. **[gespeeld]**
- **Minigames ronde 2:** ketting (elke lus gaat uit in haar eigen richting), doodskist (eerst 3 nagels zoeken bij kaarsjes op de grond), brouwsel (2 kranen mengen tot de kleur van het staal), borden (de naamkaartjes zeggen wie na wie eet), kaarsen (zoek het luik dat rammelt en duw het dicht), portretten (alle ogen wijzen naar wat nog scheef hangt en daarna naar de vinger). Nieuw samen: **hendels in de kerkergang** (`CellLevers`): een leest de tekens achter het rooster, een trekt.
  Niet gebouwd: de pop die beweegt als niemand kijkt (stoelen, kappen en de Bruid doen dat al) en de patiënt met losse lichaamsdelen (te gelijk aan de muzikanten die hun botten terug krijgen).
- **Eigen vaardigheid** staat altijd onderaan met toets en uitleg, wordt rood als het moment daar is, en staat bij het begin van elke nacht in het geel.
- **Kar van de kuisvrouw:** wie in dezelfde kamer is, ziet nu onderaan dat hij zijn vriend eruit kan trekken (bestond al: E 3 s vasthouden).
- **Angst** (`Plan/ANGST.md`, 32 bronnen): het hart begint elke keer op een andere afstand (7 tot 14 m, 1 keer op 5 pas op 5 m); 1 à 2 keer per nacht valt het stil zonder dat hij er is; na hem of na een schrik 30 tot 35 s rust in plaats van 12 tot 20.
- **Bord en portier:** het bord hangt nu ook in de hal, naast de slaapkamerdeur. Je vraagt de portier met E wat er te doen is, hij wijst, en dan pas staan de taken op beide borden (na 60 s ook zonder hem). Wat hij nog moet geven zit in de save.
- **Vakken:** een hulpmiddel gaat eerst in een hulpmiddelvak, pas als die vol zijn in een lootvak.
- **Intro overslaan** kan nu voor iedereen, ook de eerste keer: anders wachtten de anderen op wie geen toets te zien kreeg.
- **Taken hersteld:** kraantjes (halve flesjes telden niet), klok samen (liep de tweede keer niet terug), portretten die recht moeten kan je niet meer porren.
- **Let op bij de release:** wie toetsen voor "Use" of "Slot 1-4" zelf had ingesteld, moet dat opnieuw doen (die toetsen heten en doen nu iets anders).
- **Portier is nu de sleutelkolos** (`PorterKeys`): leren zak als hoofd, dichtgenaaide mond, honderden sleutels die meezwaaien, eigen geluiden (`PorterSound`). Hij leek te veel op Gerald.
- **Koffers in plaats van vingers** (`LuggageKinds`, `LuggagePile`): elke taak geeft een koffer van een dode gast. Zwaar, twee armen, nooit kwijt, maakt geluid; de stapel groeit naast de balie.
- **Handen reiken nu tot aan het werk:** het lichaam leunt mee (`ChoreHands`), ook bij de zaag.
- **Nachtevents** staan groot onder het nachtnummer en op beide borden.
- **Gokkamer en stenen Bruid** erbij. Een verlies in de gokkamer kan je niet ongedaan maken door af te sluiten.
- **Fluiten:** wie een kamer verder fluit klonk luider dan wie even ver in je eigen kamer staat; nu wordt het overal stiller met de afstand. Meer lucht en minder galm in de toon, zodat je hoort van waar hij komt.
- **Uitleg bij wat je vasthoudt** (`HeldWords`): 8 seconden na het oppakken en zolang je focus vasthoudt; ook wie vastgehouden wordt leest hoe hij vrijkomt, en bij volle vakken staat er welke. "Alles inzetten" in de gokkamer werkt nu.
- **Emotewiel** (`Emotes`, toets B inhouden): middelvinger, "Thank you!", doodvallen, opgesloten in een doos, grote vis, wc. Het gooien en verdoven stopt een emote.
- **Gooien** (`Throwing`, `ThrowRules`, G inhouden): boog met stippen, hoe zwaarder hoe minder ver (0,1 kg 9,4 m; 2 kg 6,5 m; 7 kg 3,4 m; 18 kg 1,7 m). De demon ligt 1,5 tot 3 s neer, daarna 12 s niet opnieuw. Kort tikken legt neer.
- **Bezoekers tussen de nachten** (`Visitors`, uit te zetten met `Visitors.IsOn`): niemand (natte schoenen), de waarzegster (6 kaarten) en de fotograaf (foto blijft hangen). Vanaf nacht 2, ongeveer 2 op 3 avonden, de waarzegster hoogstens 2 keer per spel.
- **Waarzegster, vervolg:** iedereen trekt om de beurt, niemand krijgt twee keer dezelfde kaart, nieuwe kaarten groot hoofd en casinochip (gratis draai aan het rad, de pitboss reageert). Heel klein zijn is nog niet gemaakt: het spel kan spelers nog niet van grootte veranderen.
## 28-12-2026, namiddag: het einde eerlijker en leuker
Gecompileerd en nagerekend met `chase-sim.sh`, **nog niets gespeeld in Unity**.
- **Bom op een bagagekar** (`TrolleyModel`, `BombBody`, `BombRun`): 2,1 m/s alleen tot 2,5 m/s met vier, slingert nog om de 28 tot 45 m en duwt je niet meer om. Aan de deur hou je E ingedrukt om hem vast te maken (alleen begonnen: 2,8 s; in een groep 6, 7, 10 of 11 s voor 1 tot 4 die nog leven); valt hij, dan begin je opnieuw.
- **Omgooien is zeldzaam** (`LordRules`): eerst reikt hij 1 s, je kan wegstappen. Na een worp laat hij je 29 tot 38 s met rust, korter als er al iemand dood is. Doodgaan bij de derde keer, en per dode een keer minder.
- **Gerald doet nu van alles** (`LordTricks`, `LordActs`), nooit 2 keer na elkaar hetzelfde: stoel gooien (stap opzij), plafond naar beneden trekken (kijk omhoog en stop), licht uit en luisteren (sta stil en zwijg), over het plafond kruipen en de deur versperren (roep, schijn met de fakkel, maak lawaai of gooi munten).
- **Wat op hem valt** (`RoadPieces`, `LordPieces`): plafond of luchter valt vanzelf op hem (2,8 s), een kast met een touw trek je zelf om (5,5 s). Vaste plaatsen per spel, nooit op spelers of de bom.
- **5 munten gooien** met lege handen: hij raapt ze op, elke keer sneller.
- **"Spend your coins"**: Gerald zegt het voor de laatste dag, de slaapkamerdeur zegt hoeveel munten je nog hebt. Wie niets heeft en niets kan betalen, krijgt een fakkel.
- **Iedereen dood in de achtervolging:** TRY AGAIN begint naast de bom, met de munten en spullen van dat moment. Ook na afsluiten: de slaapkamerdeur leidt dan naar de achtervolging.
## 28-12-2026, namiddag: het einde nagekeken
Fouten uit een onafhankelijke controle, gecompileerd en nagerekend, **nog niet gespeeld**.
- De stoel is te ontwijken: hij vliegt nu 0,85 s in plaats van 0,45, en gaat naar waar je zou zijn als je gewoon doorloopt.
- Na TRY AGAIN krijgt iedereen altijd zijn besturing terug. Spullen van wie weg is liggen naast de bom, een gespannen touw is er geen twee keer meer, de teksten kloppen, en de kleine Gerald staat niet meer in zijn raam.
- De bom vastmaken telt enkel wie nog leeft. Vlak voor de deur kan je er nu altijd aan (de kar staat 8 cm dichter bij je).
- Na een onderbroken aanval wacht Gerald even voor de volgende. In de grote hal doet hij het licht niet meer uit: wie de bom vastmaakt staat daar toch stil.
- Alleen spelen: de tekst bij de versperde deur zegt niet meer dat je moet roepen. Een fakkel in zijn gezicht werkt daar nu altijd.
- **Clipping opgeruimd:** de pitboss, portretten (4 kleine in plaats van 6), helmen (opstapje), schilderdoek, spiegel, poppenkast en tak hangen lager.
- **Voetstappen in de hel:** as, vlees en bot, elk 8 varianten voor stappen, lopen en sluipen.
- **Het bos is nu de hel** (`WoodsHell*`, `WoodsChase`): lavazee, eilanden, poort met ogen, reus, demonen, en de man die loskomt en jullie achtervolgt. Per persoon 16% kans om achter te blijven. De brandende uil is weg.
- **De Slokkop slaapt na de hel**: hij is voor de rest van het spel klaar en zijn kamer komt niet meer terug, ook niet na opslaan en verdergaan (`HasGluttonHad`). Enkel als jullie er iets achterlieten dat nog nodig is, staat ze er de volgende nacht nog.
- **Zes deuren van de hal gingen niet open** (blad hing niet aan de deur): hersteld in `CastleSetup.PrepareHall`, en de bouw stopt voortaan als een blad niet loskomt.
- **De Bruid kost een leven** als ze je 6 s vasthoudt, en dan brengt een minion je naar een haak. Je laatste leven pakt ze nooit: dan hang je enkel.
- **Een extra leven** van de waarzegster (4 kaarsen) wordt nu getekend; ervoor stopte het scherm met werken.
- **De borden in de gokkamer** zijn donkerder: een lamp maakte de tekst op het linkse onleesbaar.
- **Tekstvakken** voor naam en adres tonen een zwart knipperend streepje en een zwarte rand zodra je erin staat (`FieldMark`).
- **Schedels in de gokkamer:** hij schuift door terwijl het pikdonker is, dus het is 1 op 3, en goed raden geeft 2 keer je inzet. Met de nachtbril, of met een zaklamp in de kamer, zie je hem wel schuiven (bewust erin gelaten, en hij zegt er iets van). Hij speelt niet meer vals. In het donker komt zijn hoofd naar je toe; wie verkeerd wijst, wordt uitgelachen.
- **Nieuw hoofd voor de pitboss:** een oude schedel met opgedroogde huid, lege oogkassen, lange bruine tanden en teruggetrokken lippen.
- **Te veel gewonnen (30 munten):** de pitboss luidt drie keer een bel en de demon komt 20 seconden voor de deur van de gokkamer kijken.
- **Teruggaan naar de gokkamer als ze dicht is:** acht snijdende zinnen in plaats van twee brave.
