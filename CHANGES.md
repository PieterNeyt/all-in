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

## 25-12-2026, avond: versie 0.9.5
- Kasten: je oog zit nu achter de spleet en niet in het hout; bredere spleet. Alle 21 kasten bekeken.
- Sneller stappen (2,7 / rennen 4,7 / hurken 1,3 m/s).
- Voetstappen van opgenomen schoenen (CC0, zie `Recorded/LICENCES.md`); de oude hadden een vaste toon. Hurken: de demon hoort je stappen niet, ook niet op een luide vloer.
- De sleutel ligt op 12 plekken en nooit twee keer na elkaar op dezelfde.
- Losraken uit de touwen: links en rechts om de beurt, alleen ongeveer 10 s.
- Middernacht: de film één keer per spel, daarna alleen de schreeuw.
- Trips: per speler onthouden wat hij al zag, ook in een volgend spel.
- Instellingen in de lobby zonder weg te gaan. Toeter, bril en zaklamp houden hun lading per stuk bij.
- **Vaardigheden** (`SkillRules.cs`, `Skills.cs`), knop Q: Driver laat één keer per nacht 15 s de auto toeteren, de demon gaat kijken (niet als hij binnen 3 m achter iemand zit). Tourist: 3 flitsfoto's per nacht, 8 m, in beeld en zonder muur ertussen, 3 s verblind. Bro: zware dingen vertragen 15% in plaats van 35%, en één stuk past in zijn tas (dan 15% trager en niet rennen; niet de kist voor twee). Nerd: vierde vak (toets 4), zware dingen draagt hij in de armen zoals iedereen. Niets in het spel vereist er een. Icoon rechtsonder met het aantal dat over is, één zin in de lobby.
- Openingsfilm van 201 MB naar 57 MB (h264, crf 23). De grote staat in `Drafts/Round16/film/Opening full.mp4`.
- Hersteld: een blad boven de instellingen bleef staan als de host startte; de balk van de touwen kon bij een gast te vol staan.
- Shop: dynamiet 100, koevoet 80. Gerald verkoopt de dynamiet pas als hij zijn vier lichaamsdelen terug heeft. De eetzaal is nu de rijkste kamer: 16 stukken, tot 4 dure, minstens 5 open en bloot.
- **Levende loot** (`LifeRules.cs`): klein trilt in de hand, middelgroot fluistert, groot kreunt (de demon hoort dat tot 9 m). Duur en niet groot (vanaf 15) schudt en springt één keer uit je handen; dat blijft bewaard en de demon hoort het niet. Bij loot staat "life force", zelfde getal. De ogen en monden zijn er op vraag van Pieter weer uit (`Drafts/Round16/out`): levendiger betekende realistischer. Alle loot, de delen van Gerald en zijn gereedschap hebben nieuwe, realistische modellen (`Drafts/Round16/NOTES-props.md`).
- **Naamkleuren** (`NameColour.cs`, `NameRainbow.cs`): acht in de lobby, van wit tot regenboog. Te zien boven het hoofd in de lobby en in de nacht. Niet bewezen tussen twee computers.
- **Demon herwerkt** (`HunterRules.cs`): onthoudt per kamer en per kast waar hij keek, volgt waar je heen liep, zoekt kast na kast, snijdt soms de weg naar huis af of doet alsof hij weggaat, en wisselt tussen spelers. Elk uur sneller (3,4 tot 4,6 m/s, demon 6,6). Raakt hij je kwijt binnen 12 m van de slaapkamer, dan blijft hij 30 s weg. Als demon kent hij enkel je kamer, behalve bij de slaapkamerdeur en na de lont. 240 gesimuleerde nachten zonder vastlopen. Voorzichtige spelers worden voor middernacht nog vaker gepakt dan vroeger. Notities: `Drafts/Round16/NOTES-demon.md`.
- **Minion, portaal en kruisen** (`Minions.cs`, `MinionModels.cs`): de demon sleept niemand meer. Hij pakt je, na 2 s jaagt hij verder, en uit een portaal komt een minion die je aan één enkel door het kasteel naar een van de vier kruisen in de slaapkamer trekt. Je spullen vallen waar je gepakt bent, en een dichte slaapkamerdeur gaat achter hem weer dicht. Een toeter binnen 8 m, een bezem of een foto van de minion maakt je los, met 4 s voorsprong. Bewegingen in `MinionPoses.cs` en `DragPose.cs`, uiterlijk met open wonden en bloedspoor in `MinionModels.cs`. De foto van de Tourist maakt ook zijn slachtoffer los.
- **Clock room en Shrinking corridor** (`ClockRoom.cs`, `NightPendulum.cs`, `Corridors.cs`): twee kamers erbij, elk 3 deuren, 5 schuilplekken en 30 plekken voor buit. De nacht telt nu 36 deuren, 300 plekken en 52 schuilplekken. 480 kastelen gelegd zonder vastlopen. Niet geprobeerd: met twee spelers in die kamers, en hoe ze klinken.
- **Verhaal van Gerald** (`Shop.cs`, `GeraldGrowth.cs`): bij de eerste ontmoeting zegt hij eerst zijn drie zinnen. Vier dingen van hem liggen in bibliotheek, badhuis en eetzaal (twee), elk in beide armen te dragen en één voor één te geven aan het raam met de deur dicht. Ze zijn geen munten waard en raken nooit kwijt: wat bij het begin van een nacht niet thuis is, ligt weer op zijn plek. Hij verandert zichtbaar bij elk deel. Zonder alle vier geen dynamiet, zonder teller of uitleg; wie al dynamiet heeft, kan ze gebruiken. Teksten over de stad, het bed en vastbinden vervangen. Het einde is niet gebouwd. Notities: `Drafts/Round16/NOTES-gerald.md`.
- Nieuwe proef `AgentScripts/night-two.sh` (`NightTwo.cs`, alleen in de testbuild): twee echte exe's, hoogstens 7 minuten, alleen wat het samen spelen breekt: vaardigheden, minion, levende loot, middernacht, weggaan en terugkomen. Gespeeld op 25-12: beide exe's zagen twee nachten lang hetzelfde.
- **Echte opnames voor nog meer geluid (code klaar, wavs nog maken in Unity).** `Car horn` (twee keer kort, dof door de deur), `Camera flash` (echte sluiter en filmtransport, eigen zachte jank), nieuw `Bag rustles` 1-4 (`BagSound.cs`), en de vijf ergste op toon gemeten: `Door shuts`, `Loot thuds`, `Loot clangs`, `Key picked up`, `Horn blows`. Alles CC0, bronnen in `Recorded/LICENCES.md`. Alleen gemeten, niet beluisterd. `Bag rustles` wordt nog door niets afgespeeld.
- Proeven op het eind: `break.sh` 18 van 18, `night-two.sh` met twee exe's goed (35 tot 60 fps met twee tegelijk op één computer). `TryNewRooms`: Clock room helemaal goed; Shrinking corridor tot plek 19, waar de testspeler een open kastdeur niet dichtdeed. De rest van die gang is in de andere Unity wel nagelopen. Niet geprobeerd: twee huizen, drie of vier spelers.

## 25-12-2026: voetstappen opnieuw
- `StepSound.cs`: echte laarzen (CC0, `Recorded/LICENCES.md`), 8 variaties voor hout, steen, tapijt en tegels, aparte geluiden voor lopen (`Step`), rennen (`Run`) en sluipen (`Creep`). Zwaar lichaam klinkt lager (`Physique.Pitch`). Hoe ver de demon stappen hoort is niet veranderd.
- Nog te doen in Unity: `StepSound.Make("all")`, daarna `MixerSetup.Refresh()`. Luisterbestand: `Drafts/Round16/steps.mp3`.

## 25-12-2026, avond: update 2 (versie 0.9.6), begonnen
- De besluiten staan onderaan `Plan/BESLIST.md`.
- Er wordt gewerkt in een losse kopie van de code, `Drafts/Round17/tree`, omdat het team speelt. Nog niets hiervan zit in het spel, en er is nog niets gecompileerd of getest.
- Klaar in die kopie: de gedeelde regels voor levens, haken, 01:00, dood en half geld (`Night.cs`, `NightRules.cs`, `HookRules.cs`).
- Linux geschrapt op vraag van het team: de openingsfilm blijft MP4 en `AgentScripts/film.sh` is weer zoals daarvoor. De WebM-versie staat nog in `Drafts/Round16/film`.
- Geschreven in de kopie, nog niet gecompileerd: toekijken als je dood bent, drie kaarsen als levens, de melding en de klok van 00:00 tot 01:00 (`NOTES-death.md`), en de cutscène van 13 s in de rituele cirkel (`NOTES-scene.md`). De voetstappen zijn stiller en met veel minder dreun; de geluiden zelf zijn nog niet opnieuw gemaakt.
- Nieuw plan van het team verwerkt: `Plan/AllIn_plan_Revive_en_Catch_Rework.md`, met de keuzes in `Plan/BESLIST.md`. De kamer met de sleutel boven vervalt en wordt de heksenkamer in de kelder.
- Geschreven in de kopie, nog niet gecompileerd: de rit van de minion naar de haak, over één lijn op de zichtbare vloer (`NOTES-ride.md`), en de finale kills, vijf gewone en twee voor 01:00 (`NOTES-blow.md`).
- Plan Portaaldeuren ontvangen en vastgelegd. De test (grote hal, twee kamers, deuren) wordt apart geschreven en zit niet in 0.9.6. De metingen van het huidige spel (FPS en haperingen) moeten nog gebeuren.
- Geschreven in de kopie, nog niet gecompileerd: 3 of 4 haken per kamer (`NOTES-hooks.md`), ondersteboven hangen dat enkel een vriend kan oplossen (`NOTES-poses.md`), de stem van wie hangt drie keer zo ver, doden die met elkaar praten, de instelling "Fewer flashes", en de demon die 12 m van haken blijft en nooit naar de heksenkamer gaat (`NOTES-hunter.md`).
- Geschreven in de kopie, nog niet gecompileerd: shrooms in groen, blauw en rood met elk drie vaste trips, de regenboog-gigashroom met alle negen, en het grote einde enkel tot je het één keer gezien hebt (`NOTES-shrooms.md`). Het ritueel, tweede versie, 14 s (`NOTES-scene.md`).
- Geschreven in de kopie, nog niet gecompileerd: lichamen, brouwen en ritueelregels (`NOTES-ritual.md`). Op papier doorlopen op fouten die het spel breken met 1 tot 4 spelers (`NOTES-play.md`): zeven opgelost, daarna nog drie.
- Geschreven in de kopie, nog niet gecompileerd: heksenkamer (zeshoek), trap en lage deur (`NOTES-room.md`), platform en lijnen (`NOTES-circle.md`), ketel (`NOTES-kettle.md`), geluiden (`NOTES-sounds.md`), tests (`NOTES-trials.md`).
- Het ziellont-pakket is altijd te koop voor 15 munten. Enkel als er iemand dood is, neemt Gerald ook minder. Anders kan je met twee nooit dezelfde nacht reviven.
- Portaaldeuren geschreven als patch op 0.9.6, niet gecompileerd: `Drafts/Round18/web.patch`, uitleg in `Drafts/Round17/NOTES-web.md`. Verdeling nagerekend in node: 1000 van 1000 nachten lukken, 2 van 30 deuren meestal dicht. Eerst meten, dan pas toepassen. De kleine testscène staat apart in `Drafts/Round18/test`.
- Gecompileerd: de hele kopie staat in het echte project (187 bestanden), vijf fouten met dezelfde oorzaak opgelost (`Loose` is ook een klasse). `Hotel-models4` is de tweede Unity voor de portaaldeuren; wat daar uniek was, staat in `Hotel-kopieen-bewaard/Hotel-models4-voor-portalen`.
- Als losse patches klaar, wachten op een ja van het team: bonus na 23:00 en minder rommel (`Drafts/Round19/loot`), nachtblad (`Drafts/Round19/sheet`).
- 0.9.6 draait: alle modellen, kamers en scènes gemaakt; `break.sh death` 17 van 17, `break.sh first` 16 van 18 (naam van de nepvriend is een fout van de test zelf; een bestek op de vloer nog na te kijken), `night-two.sh` met twee echte exe's: alles gelijk; losmaken door de host lukte wel, maar de test telde echte seconden en gaf te vroeg op (het spel stond 2 tot 3 s stil, oorzaak nog te zoeken).
- Opgelost: `CircleSetup` nam de plaats "Platform" in plaats van het ding. De hapering bij elke deur (17 tot 34 ms fysica na het verschuiven van de kamers) blijft voorlopig: fysica op script lost ze op, maar dan blijf je steken in de lage deur, want `Door.LetPass` ziet de speler niet meer.
- Let op: na meer kamers in `Doorway.hlsl` moet Unity opnieuw starten. Anders blijft de laatste kamer zwart in de editor; in de exe niet.
- Fakkels: twee `Wall torch` in de heksenkamer en drie smalle `Stair torch` langs de trap (`RitualStair.Torches`), elk met een eigen lamp. De smalle steekt maar 17 cm uit, zodat je er op de trap van 1,5 m niet met je camera door loopt.
- De vier vakjes van de nerd staan naast elkaar .
- Polsen: nieuwe `Wrist.cs`. Een ding draait eerst in de hand, dan gaat de elleboog opzij, en pas dan geeft de pols mee (60 graden, opzij 28).
- Laatste slag: contacten op de huid en niet op het gewricht, afstand naar de dikte van het slachtoffer, polsen tot 60 graden, het lichaam valt vrij van zijn voeten (`Drafts/Round19/blows`).
- Schrik: 14 varianten in vier fasen (Host, Cracks, Half, Demon), hoe minder demon hoe stiller, nooit twee keer dezelfde na elkaar binnen een fase (`ScareAct.cs`).
- Hapering bij elke deur opgelost: Physics > Broadphase Type staat op Automatic Box Pruning (Sweep and Prune is traag als honderden colliders tegelijk verspringen). In de kopie gemeten: langste frame van 30-44 naar 14-27 ms.
- Laatste slag, tweede ronde: elke slag zegt hoeveel vloer hij nodig heeft en `FindStage` zoekt die echt vrij, anders een andere slag. Hoofd draait in `Stance.Mix` op de nek mee (het lichaam aan de haak kreeg 164 graden).
- Nieuw logo: vier gasten, vijf schaduwen (`Drafts/Round19/logo/v2`).
- Handen bij grote dingen (hart, brein, been, buste, skelet, klok, stoel) liggen er nu onder, met de palmen omhoog (`Grips.cs`, `Wrist.cs` hoogstens 300 graden per seconde).
- Achtervolgingsmuziek: vijf nummers uit code (`ChaseSound.cs`, `ChaseMusic.cs`), wilder naarmate de nacht vordert, nooit twee keer na elkaar hetzelfde, meteen stil als hij je pakt.
- Lassen en koevoet zijn echte bewegingen (`LockAct.cs`, `WeldAct.cs`, `PryAct.cs`, `LockFall.cs`), tweede versie: armen voor het lichaam, knieën en voeten doen mee.
- Kruisen tussen de haken en jezelf losmaken met links en rechts (`HookSetup.cs`, `CrossBody.cs`, `Knots.cs`). De nacht eindigt niet meer als iedereen hangt.
- 26-12, 11.35 uur: speelversie 0.9.6 opnieuw gebouwd van de huidige stand (`Build/All In`, zip in `Build/0.9.6`), start op. Het team test zelf; `break.sh` en `night-two.sh` niet gedraaid. Portaaldeuren zitten er niet in. Niets online gezet.
- 26-12, 11.40 uur: 0.9.6 online gezet (GitHub, nieuwste versie).
- 26-12, 12.10 uur: versie 0.9.7 met de portaaldeuren, gebouwd in de kopie `Hotel-models4`. In het hoofdproject zit dit nog NIET: `Drafts/Round18/web-0.9.7.patch` (vervangt `web.patch`), daarna `Interior.Shell` en `night.sh hall`.
- Zwarte deuropeningen verder weg opgelost (`House.ChooseDoors`, `LooksShut`): een kamer die achter twee deuren hoort, staat aan de deur die in beeld is; de andere, en open deuren drie kamers ver, lijken dicht. `TryWebWalk` telt zwart nu als fout: 3 nachten, 0 fouten. Langste beeld bij een deur 11 tot 22 ms in de editor. Nog niet met twee spelers geprobeerd; `break.sh` niet gedraaid.

## 26-12-2026: 0.9.8 samengevoegd
- 27 delen, elk door een eigen agent in een eigen kopie (`UnityProjects/HotelAgents`), samengevoegd met git in `HotelAgents/hub.git`, tak `all`. Het volledige project staat in `HotelAgents/all`. Notities per deel in `HotelAgents/notes`.
- Voordeur: kamers naast de deur stonden op de grond van de porch (109 van 200 kastelen). Die worden nu weggehaald. Twee kopieën van het spel, 10 kastelen: iedereen geraakt buiten.
- Stem door een geheime gang loopt nu langs dezelfde weg als die van wie aan een haak hangt (`NightTied.Call`).
- De plaats van de bom heet `BombWhere`, `BombPlace` is de plek waar men de delen brengt. Op de laatste dag geen geheime gangen en geen poetsvrouw die jaagt.
- Weg: `Hunter.CallWithin`, `Night.Rush`, dynamiet in de winkel.
