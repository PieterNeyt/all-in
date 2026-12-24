# ALL IN: MASTERPLAN testversie 2

# 0. REGELS VOOR DE AI (lees dit eerst)

1. **Doe wat hier staat. Doe niets extra.** Geen eigen kamers, vijanden, items, verhaal, menu's, puzzels of "verbeteringen".
2. Dit is een **testversie** om alleen de game loop te testen.
3. Ontbreekt er iets of spreekt iets elkaar tegen: **stop en vraag het**. Niet gokken.
4. Zie je iets dat beter kan: zeg het, maar bouw het niet zonder ja van het team.
5. **[TEAM]** = door het team beslist. **[VOORSTEL]** = ingevuld om het bouwbaar te maken. Voer het uit zoals geschreven tot het team het wijzigt.
6. Bouw in de volgorde van het hoofdstuk Bouwvolgorde. Na elke stap: stoppen en laten testen.
7. Verwijder bestaande code of assets niet. Zet uit wat niet meedoet.
8. **Coördinaten zijn alleen een IDEE, geen waarheid.** Ze tonen wat er ongeveer moet staan en waar iets kan liggen. Kijk naar de echte scène en kies de plek die daar klopt: op een oppervlak, bereikbaar, niet in een muur. Aantallen en regels gelden wel.
9. Iets met **(NIEUW)** bestaat nog niet en moet je maken, niet groter of anders dan beschreven.

# WIJZIGINGEN BIJHOUDEN (verplicht)
- Houd een bestand `CHANGES.md` bij. Na elke stap: datum, wat je veranderde, welke bestanden, wat nog niet werkt, wat het team moet testen.
- **Negeer voorlopig de oude dingen** (oude verhaal, puzzels, diner, scènes, oude plannen). Niet verwijderen, wel uitzetten. Bouw alleen wat in dit document staat.

# 1. Het spel in het kort
1 tot 4 spelers [TEAM] zitten vast in een kasteel. Ze vertrekken elke nacht uit hun kamer, zoeken loot, brengen die terug, verkopen ze aan Gerald en openen zo nieuwe kamers. Een demon dwaalt rond. Het einddoel is ontsnappen (niet in deze test).

Personages: Nerd (lang, 1,95 m), Driver (klein en breed, 1,6 m), Pip (toerist met camera), Bro (gym). Niemand kan twee keer gekozen worden [TEAM]. Pip en Bro zijn speelbaar en niet langer NPC [TEAM]. Niet gekozen personages verschijnen niet en er is geen computer-meespeler [VOORSTEL].

**Niemand is uitgesloten** [TEAM]: elke speler kan elke deur, knop, tool en loot gebruiken. Het enige verschil is extra schuilplekken.

# 2. Wat in de test zit
Wel: hoofdmenu, start in de kamer, mini-tutorial, Gerald en shop, grote hal, 6 kamers, loot, dragen, unlocken, demon, schuilen, gepakt worden, opslaan.
Niet [TEAM]: intro-rit, onthaal, diner-scène. **Alle oude puzzels staan uit** [VOORSTEL]. Geen ketting [VOORSTEL]. Geen ontsnapping.

# 3. Game loop
**Menu:** het bestaande hoofdmenu en alles erin (starten, samen spelen, instellingen) blijft werken zoals nu [TEAM]. Pas na de klik op start gebeurt het nieuwe: de speler staat **meteen in de spelerskamer**. Geen intro, rit of film.
1. **Spelerskamer (nacht 1):** de deur is op slot. "We moeten hier weg. Ik vertrouw die gast niet."
2. **Sleutel zoeken:** 1 sleutel op een willekeurige van 6 plekken: nachtkastje, bureaulade, kleerkast, onder het tapijt, onder het bed, in de vent. 1 klik opent half, het tapijt klapt om. Geen verdere puzzel [TEAM].
3. **Deur open:** je staat **direct in de grote hal**. Er is geen gang ertussen [TEAM]. Hij staat midden in de hal, goed zichtbaar, en kijkt je eng aan: hoofd schuin, veel te brede glimlach, 3 s doodstil. Dan loopt hij snel weg door een donkere deur. Cutscene van maximaal 5 s, overslaanbaar.
4. **Gerald** zweeft aan het raam van de kamer, achter tralies, met de shop. Zie hoofdstuk Gerald en zijn shop. Tekst: "Zoek spullen. Breng ze mij. Sommige zijn meer waard dan andere."
5. **Nacht:** 5 minuten [VOORSTEL]. Zoeken, dragen, schuilen.
6. **Terug:** loot die in de kamer ligt is veilig. De nacht eindigt als alle levende spelers binnen zijn en de deur dicht is, of als de tijd om is (wie buiten is, wordt gepakt).
7. **Verkopen en kopen** bij Gerald. Geld is van het team samen.
8. Volgende nacht: kamers wisselen van plaats. Geopende kamers **blijven open** [TEAM].

## Plattegrond per nacht
- Vast: de spelerskamer komt rechtstreeks uit op de grote hal. Dat verandert nooit.
- De 6 kamers liggen in een ring (elke kamer heeft Previous, Next, Hall). Elke nacht een nieuwe willekeurige volgorde.
- Minstens 1 open kamer zit achter een haldeur. De eetzaal blijft altijd achter de rode deuren.
- Een slot hoort bij de **kamer**, dus op al haar deuren.
- Niets wisselt terwijl een speler erbij kan kijken. Deuren openen in 0,5 s; niemand wacht op andere spelers [TEAM].

## Unlocks
| Kamer | Slot | Tool/actie | Prijs |
|---|---|---|---|
| Arched corridor, Portrait gallery, Chair room | open | | 0 |
| Library | magisch zegel | koop het papiertje, houd het vast, klik de deur; personage leest voor, tekens gloeien, deur open (geen microfoon) | 30 |
| Bath house | metaal vastgezet | lasser | 70 |
| Dining hall | houten planken | koevoet | 120 |

## De grote voordeur
De voordeur van de grote hal is **extreem zwaar dichtgebonden** [TEAM]: honderden dingen over elkaar. Kettingen, hangsloten, ijzeren banden, kromme spijkers, planken, touw, prikkeldraad, wassen zegels. Ze moet onmogelijk lijken.
- Alleen dynamiet (100) opent ze. Plaatsen: 1 klik; 5 s aftellen; enorme knal (de demon komt).
- **Zeg nergens dat dit het doel is** [TEAM]. Geen quest, geen marker, geen uitleg van Gerald. In de shop heet het alleen "Dynamiet".
- Na de knal: wie buiten loopt krijgt een zwart scherm en gaat terug naar het menu [VOORSTEL].

Een gekochte tool kan door elke speler gebruikt worden. Na openen is de tool niet meer nodig.

## Shop
| Item | Prijs | Werking |
|---|---|---|
| Zaklamp | 5 (goedkoop) [TEAM] | smalle koude straal, 10 m, flikkert soms; in de hand of aan de riem, neemt 1 vak; de demon ziet het licht |
| Dynamiet | 100 [TEAM] | alleen voor de grote voordeur in de hal; zwaar effect niet, neemt 1 vak |
| Nachtbril | 40 | groen beeld, 90 s batterij per nacht, aan/uit met toets |
| Toeter | 25 | 2 keer te gebruiken; demon binnen 8 m schrikt, laat zijn slachtoffer los en vlucht 15 s |
| Bezem | 10 | vrienden slaan (wankelen 1 s, geen schade), maakt lawaai; op de demon: 2 s verdoofd, daarna breekt de bezem [VOORSTEL] |

Gekochte items blijven tot ze op zijn. Wie gepakt wordt, laat ze vallen waar hij gepakt werd.

# 4. De demon
Lang, mager, donkere huid als nat leer, te lange vingers, de glimlach van de gastheer veel te breed. Geen glans, geen lichtgevende ogen [VOORSTEL]. Er is er altijd precies 1.

| Toestand | Gedrag |
|---|---|
| Dwalen | loopt van kamer naar kamer, 1,6 m/s, staat soms stil en ademt |
| Onderzoeken | gaat naar een geluid, 2,2 m/s |
| Jagen | ziet een speler: 4,0 m/s (spelers lopen 2,3 en rennen 4,3) |
| Zoeken | na zicht verloren: controleert 1 tot 3 schuilplekken, 9 s |
| Weggaan | terug naar dwalen |

- Zicht: 12 m, kegel van 100 graden, niet door muren; in het donker 7 m.
- Gehoor: rennen 10 m, vallende loot 8 m, bezem 12 m, proximity-stem 6 m, fluisteren 2 m, bukkend lopen 1 m.
- Verschijnt nooit binnen 10 m van een speler of in de spelerskamer. Eerste 45 s van een nacht jaagt hij niet.
- Sterker per minuut: min 0-2 normaal; min 2-4 schaal 1,1 en snelheid +10%; min 4-5 schaal 1,2, snelheid +15%, kaarsen doven. Hij moet door elke deur passen en mag nooit sneller zijn dan 4,6 m/s.
- Verder dan 25 m doet hij niets hoorbaars. Zijn ademen is binnen 6 m hoorbaar, luider dichterbij.
- Er praten **geen NPC-stemmen** zonder dat de spreker zichtbaar is [TEAM].

## Gepakt worden [VOORSTEL]
Hij grijpt de speler en sleept die in 8 s naar de dichtstbijzijnde donkere deur; de anderen zien dat. Toeter of bezem in die tijd bevrijdt. Lukt dat niet: de speler is weg tot de ochtend, volgt een medespeler als toeschouwer, en verliest alles wat hij droeg (loot valt waar hij gegrepen werd, anderen mogen die rapen). Is iedereen gepakt: nacht voorbij, alleen loot in de spelerskamer telt.

# 5. Schuilen
| Type | Wie | Hoe |
|---|---|---|
| Kast | iedereen | 1 klik erin, 1 klik eruit, kijken door een kier |
| Onder stoel/laag meubel | Driver | bukken en eronder |
| Smalle spleet | Nerd | klik, zijwaarts erin |
| Achter/onder groot voorwerp | iedereen | gewoon gaan staan of bukken; telt als hij je niet ziet |

Pip en Bro: kast en achter/onder groot voorwerp [VOORSTEL].
1 speler per plek. Ziet hij je erin gaan, dan trekt hij je eruit. Anders kan hij voor de plek blijven staan, ademen (3 s) en weggaan; 1 op 5 keer opent hij ze. Spreek je dan, dan vindt hij je.

# 6. Loot en dragen
Waarde: klein 2, middel 5, zeldzaam 15. Zware zeldzame stukken 20.
## Inventory en vasthouden (zoals in Lethal Company) [TEAM]
- **Klein (K) en middel (M):** gaan in je inventory. 3 vakken, onderaan in beeld, het gekozen vak is in je hand. Wisselen met scrollen of 1, 2, 3.
- **Groot (G):** gaat **niet** in de inventory. Je houdt het met beide armen voor je lichaam vast zolang je het draagt. Het hangt zichtbaar voor je, bedekt een deel van je zicht, zwaait mee bij het lopen en botst tegen deurposten.
- Met een groot stuk: niet rennen, niet springen, niet in een kast, geen ander item of zaklamp gebruiken. Ademen en kreunen is hoorbaar (5 m).
- Oppakken: kijk ernaar, 1 klik. Neerleggen: droptoets. Gooien kan niet.
- Anderen zien wat je draagt en hoe je eronder gebogen loopt.
- In de inventory telt elk middel stuk mee voor je snelheid (-5% per stuk) [VOORSTEL].

| Gewicht | Effect (voor elk personage gelijk) |
|---|---|
| Licht (tot 2 kg) | geen |
| Middel (2 tot 8 kg), in de hand | snelheid -15% |
| Zwaar (boven 8 kg) | snelheid -35%, niet rennen, niet in een kast |

Laten vallen maakt lawaai. Maximaal 1 zware per kamer per nacht. Maximaal 1 zeldzame per 4 stukken.

## Catalogus
Maat: K past op elke plek; M op plekken M en G; G alleen op plekken G.
| Code | Naam | Uiterlijk | Afmeting (b×h×d cm) | Maat | kg | Waarde | Kamers |
|---|---|---|---|---|---|---|---|
| L01 | Zilveren bestek | dof zwart aangeslagen, touwtje errond | 22×4×8 | K | 0,4 | 2 | eetzaal |
| L02 | Kunstgebit | vergeeld, roze tandvlees, 1 gouden tand | 8×5×7 | K | 0,1 | 2 | badhuis |
| L03 | Oude telefoonhoorn | zwart bakeliet, doorgesneden snoer | 22×7×7 | K | 0,8 | 2 | gang |
| L04 | Zakhorloge | gedeukt messing, stilstaand op 12 | 6×2×6 | K | 0,2 | 2 | alle |
| L05 | Kamersleutels | ijzeren ring met nummerplaatjes | 14×3×10 | K | 0,5 | 2 | gang, eetzaal |
| L06 | Porseleinen pop | 1 oog, gebarsten wang, grauw kleedje | 18×40×12 | M | 1,5 | 5 | stoelenzaal |
| L07 | Zilveren theepot | zwart aangeslagen, kromme tuit | 28×24×16 | M | 2,5 | 5 | eetzaal |
| L08 | Opgezette kraai | op houten voet, kale plekken | 25×35×20 | M | 2 | 5 | library |
| L09 | Muziekdoos | donker hout, speelt soms vanzelf (hoorbaar voor de demon, 5 m) | 20×12×14 | M | 1,8 | 5 | gallery |
| L10 | Koffer van een gast | bruin leer, naamkaartje doorgekrast | 55×38×18 | M | 7 | 5 | gang |
| L11 | Kandelaar | drie armen, oud kaarsvet | 30×45×12 | M | 4 | 5 | eetzaal, library |
| L12 | Harnashelm | roestig, vizier half open | 28×32×32 | M | 5 | 5 | eetzaal, gang |
| L13 | Badschaal | koper met groene aanslag | 40×14×40 | M | 3 | 5 | badhuis |
| L14 | Pot met een oog | troebel geel vocht, waslak op deksel | 16×26×16 | M | 3 | 15 | library |
| L15 | Gouden lijstje met portret | klein portret, ogen weggekrast | 30×40×5 | M | 3 | 15 | gallery |
| L16 | Skelet | zittend, los vergeeld gebeente met draad | 50×120×40 | G | 11 | 20 | badhuis |
| L17 | Gouden stoel | afgebladderd goud, rood versleten fluweel | 55×110×55 | G | 16 | 20 | stoelenzaal |
| L18 | Staande gouden klok | wijzers draaien achteruit | 40×130×30 | G | 18 | 20 | gallery, library |
| L19 | Buste van de gastheer | zwart steen, glimlach | 35×60×30 | G | 14 | 20 | eetzaal, gallery |

# 7. Spawnregels
- Elke kamer: 30 vaste plekken. Per nacht willekeurig gekozen, aantal per kamer hieronder. Nooit twee stukken op één plek.
- Kies eerst de plekken, dan per plek een item uit die kamer met passende maat.
- Zet minstens 3 stukken open en zichtbaar, de rest verstopt.
- "open" ligt zichtbaar, "in" achter klepje/lade (1 klik), "onder" bukken of tapijt omklappen, "achter" eromheen lopen.
| Kamer | Stukken per nacht |
|---|---|
| Arched corridor | 7 |
| Portrait gallery | 8 |
| Chair room | 8 |
| Bath house | 8 |
| Library | 9 |
| Dining hall | 10 |
Aantal is niet afhankelijk van het aantal spelers [VOORSTEL]; dit is iets om te testen.

# 8. Look, geluid, bediening
**Belangrijkste opmerking van het team: de sfeer is nu veel te vrolijk en te netjes** [TEAM]. Alles moet veel sinisterder, enger en gedetailleerder. Elke kamer, ook hal en spelerskamer, en alle modellen:
- Geen frisse of verzadigde kleuren. Vuil, vaal, bijna zwart, met zeldzaam ziek geel of bloedrood.
- Elk oppervlak heeft sporen: krassen van nagels, lekstrepen, schimmel, roet, afdrukken van handen, spinrag, afgebladderde verf.
- Dingen staan net fout: een scheve stoel, een portret omgedraaid, een nog warm kopje.
- Geen vrolijke muziek. Lage dreun, stilte, onverwachte geluiden ver weg.
- Toets: voelt een speler zich ongemakkelijk als hij stilstaat? Zo niet, dan is de kamer niet klaar.

- Donker, mat, vuil. Minder glans op alle textures en spelermodellen [TEAM]. Meer detail: barsten, vochtplekken, krassen, stof.
- Licht: kleine warme eilanden, veel zwart, koud maanlicht. Zonder nachtbril zie je vormen tot ongeveer 4 m.
- **Geen enkele knop of interactie vereist eerst bukken** [TEAM]. Test elke knop rechtop met elk personage. Alleen "onder"-plekken vragen bukken.
- Proximity voice voor spelers.
- Bekende bugs oplossen [TEAM]: in de Library geraak je niet van de trap; boeken kunnen oneindig uit de kast gehaald worden (een boek is geen loot en komt niet terug).

# Gerald en zijn shop
Hij moet er **altijd mooi en herkenbaar** bij staan [TEAM]: aan het raam van de spelerskamer, buiten, achter dikke tralies. Ideeën [VOORSTEL]:
- Magere gevangene, lange vuile baard, kapot streepjeshemd, één lantaarn die zijn gezicht van onder verlicht.
- Een houten uitklapplank door de tralies als toonbank. **Elk item ligt er echt op** met een kartonnen prijskaartje; kijk en klik om te kopen.
- Achter hem hangen touwen, haken en zakken met spullen. Een roestige weegschaal en een muntenblik met het teamgeld zichtbaar.
- Verkopen: leg loot in een mand die hij aan een touw ophaalt; de waarde verschijnt per stuk en de munten rinkelen.
- Buiten: regen, mist, zwarte nacht. Hij fluistert, kijkt steeds over zijn schouder en zwijgt als hij iets hoort.

# Grote hal en spelerskamer
- **Grote hal** (bestaand, ongeveer 26 bij 27 m, 14 m hoog): middelpunt. Haldeuren naar de kamers, rode deuren naar de eetzaal, de dichtgebonden voordeur, de grote klok op de overloop (toont de tijd van de nacht). Kroonluchter half uit, lange schaduwen, koud maanlicht. Geen loot in de hal [VOORSTEL].
- **Spelerskamer** (bestaand): veilig, opslag voor loot, Gerald aan het raam, deur direct naar de hal. Warm maar versleten: vlekken op het bed, krassen aan de binnenkant van de deur.

# 9. Opslaan
Bewaren bij het binnenkomen van de spelerskamer en na elke nacht: geld, geopende kamers, gekochte items, loot in de kamer, nachtnummer.

# 10. Bouwvolgorde
1. Menu naar spelerskamer, sleutel, deur direct naar de hal, cutscene.
2. Grote hal + Arched corridor + oppakken, dragen, afzetten.
3. Gerald, shop, verkopen, zaklamp, opslaan.
4. Demon, schuilen, gepakt worden.
5. Portrait gallery en Chair room.
6. Library, Bath house, Dining hall met hun sloten.
7. Wisselen van kamers, nachtbril, toeter, bezem, voordeur met dynamiet.

# 11. Klaar als
- Solo en met 4 spelers speel je 3 nachten zonder vastzitten.
- Alle 180 spawnplekken zijn bereikbaar (maak een debugknop die ze allemaal toont).
- Elke deur, knop en schuilplek werkt.
- Na een nacht willen de testers nog een keer.


# 12. De zes kamers
Plaatsen en coördinaten hieronder zijn ideeën, geen vaste waarheid.

# Arched corridor (open, 7 stukken)

## Kort
Stenen gang, 4 m breed, 19 m lang (z -10 tot 10), 5,9 m hoog. Twaalf paar bogen (vrije breedte ongeveer 3,3 m), een deur aan elk einde, een derde deur links in het midden. Natte loper van z 5,3 tot 8,9 en een rooster rechts.

## Sfeer
Koud, smal en eindeloos. Je ziet door poort na poort en denkt dat er achterin iets beweegt. Water drupt. Hier ben je kwetsbaar: weinig uitwijken, dus luisteren voor je oversteekt.

## Textures, licht en geluid
- Ruwe donkere natuursteen met zoutuitslag en zwarte voegen.
- Versleten rode loper, aan het einde doorweekt en bijna zwart.
- Kaarsen vooral in de eerste helft; achteraan blauwgroen maanlicht door twee smalle ramen.
- Druppels, sopgeluid op de natte loper (hoorbaar voor de demon, 4 m), tocht.

## Binnenkomen
Via Previous, Next of de haldeur, afhankelijk van de ring. Deur opent in 0,5 s.

## Zo speelt het
- Snelle kamer: weinig loot, kort binnen en buiten.
- De demon komt van een van de einden; de bogen en nissen zijn je dekking.
- De deur met de ketting blijft dicht; je mag kloppen (bestaand), dat is geluid.
- Het rooster mag door 1 speler geopend worden met 1 klik (oude puzzel uit).

## Schuilplekken
| # | x | z | Plek | Wie |
|---|---|---|---|---|
| S1 | -1.7 | -6 | Oude wandkast (NIEUW) | iedereen |
| S2 | 1.7 | -2 | Donkere nis achter boogpijler | iedereen |
| S3 | -1.7 | 4.5 | Oude wandkast (NIEUW) | iedereen |
| S4 | 1.7 | 1 | Lage stenen bank (NIEUW) | Driver |
| S5 | -1.75 | 7 | Spleet tussen pijler en muur | Nerd |

## 30 spawnplekken (ideeën)
| # | x | z | hoogte m | Plek | Type | Max maat |
|---|---|---|---|---|---|---|
| 01 | 0.75 | -8 | 0 | Onder de hoek van de loper (maak de hoek optilbaar) | onder | K |
| 02 | -1.5 | -9.2 | 0 | Naast de begindeur | open | M |
| 03 | 1.6 | -9 | 1.0 | Kaarsennis | open | K |
| 04 | -1.6 | -7.5 | 0 | Achter de eerste pijler | achter | M |
| 05 | 1.6 | -6.5 | 0.5 | Lade van consoletafel (NIEUW) | in | K |
| 06 | 1.6 | -6.5 | 0.9 | Blad van consoletafel | open | M |
| 07 | -1.6 | -5 | 1.2 | Vensterbankje in nis | open | K |
| 08 | 1.6 | -4 | 0 | Achter boogpijler rechts | achter | M |
| 09 | -1.5 | -3 | 0 | Onder houten bank (NIEUW) | onder | M |
| 10 | -1.6 | -1.5 | 0.8 | Kistje met klepdeksel (NIEUW) | in | M |
| 11 | -1.8 | 0 | 0 | Voor de derde deur | open | M |
| 12 | 1.7 | 0 | 0 | Open stuk zonder bogen, rechts | open | G |
| 13 | -1.7 | 1.2 | 1.4 | Haak aan de muur | open | K |
| 14 | 1.7 | 2.6 | 0 | Naast de deur met de ketting | open | M |
| 15 | 1.9 | 2.9 | 1.1 | Door de kier van de kettingdeur | in | K |
| 16 | -1.95 | 2.6 | 0 | Muur ertegenover, losse steen | in | K |
| 17 | -1.6 | 3.8 | 0 | Achter pijler links | achter | M |
| 18 | 1.6 | 4.2 | 0.6 | Lage kast, klepje (NIEUW) | in | M |
| 19 | 0 | 5.4 | 0 | Rand van de natte loper | open | K |
| 20 | -1.3 | 6 | 0 | Onder omgevallen stoel (NIEUW) | onder | M |
| 21 | 1.6 | 6.4 | 0 | Achter boogpijler rechts | achter | M |
| 22 | 0 | 7.1 | 0 | Onder de natte loper | onder | K |
| 23 | -1.6 | 7.8 | 1.0 | Vensterbank onder maanlicht | open | M |
| 24 | 1.05 | 8.3 | -0.2 | In de afvoer onder het rooster | in | K |
| 25 | 1.7 | 8.8 | 0 | Hoek achter het rooster | achter | M |
| 26 | -1.7 | 9 | 0 | Lege paraplubak (NIEUW) | in | M |
| 27 | 1.5 | 9.4 | 0.9 | Blad van tafeltje (NIEUW) | open | M |
| 28 | -1.5 | 9.6 | 0 | Achter de einddeur, links | achter | M |
| 29 | 0.8 | -9.6 | 0 | Onder de drempelmat | onder | K |
| 30 | -1.6 | 2 | 0 | Grote lege nis | open | G |


# Portrait gallery (open, 8 stukken)

## Kort
Lange galerij, 7 m breed, 23 m lang (z -11,5 tot 11,5). Previous onderaan, Next bovenaan, haldeur midden links. Lege lijst midden rechts, twee banken op de loper.

## Sfeer
Een te stille museumgang. Tientallen ogen volgen je. Je voelt je betrapt, ook als er niemand is.

## Textures, licht en geluid
- Donkergroen verschoten behang, zwarte houten lambrisering.
- Doffe vergulde lijsten, craquelé verf.
- Vier zwakke warme wandlampen en koud maanlicht door dakramen.
- Krakende planken naast de loper (hoorbaar 4 m), stil op de loper.

## Binnenkomen
Vanuit de hal zie je meteen de lege lijst.

## Zo speelt het
- Lange zichtlijn: gevaarlijk om gezien te worden, goed om hem te zien komen.
- De ogen van de portretten draaien mee. Alleen sfeer, geen straf.
- De banken breken de zichtlijn.
- Lage portretten klappen open als luikjes.

## Schuilplekken
| # | x | z | Plek | Wie |
|---|---|---|---|---|
| S1 | -3.2 | -8 | Smalle kast (NIEUW) | iedereen |
| S2 | 3.2 | -4 | Gordijnnis (NIEUW) | iedereen |
| S3 | 0 | -3.8 | Onder bank 1 | Driver |
| S4 | 0 | 3.8 | Onder bank 2 | Driver |
| S5 | -3.3 | 7 | Spleet tussen twee hoge vitrines (NIEUW) | Nerd |
| S6 | 2.8 | 9.2 | Achter het doek bij de ezel | iedereen |

## 30 spawnplekken (ideeën)
| # | x | z | hoogte m | Plek | Type | Max maat |
|---|---|---|---|---|---|---|
| 01 | -2.05 | 9.55 | 1.0 | Onder het doek op de ezel | onder | M |
| 02 | 0.88 | -9.98 | 0 | Onder de losse hoek van de loper | onder | K |
| 03 | 3.46 | 4.54 | 2.0 | Achter laag portret rechts | achter | M |
| 04 | -3.46 | -6.55 | 2.1 | Achter laag portret links | achter | M |
| 05 | 3.46 | -7 | 1.9 | Achter laag portret rechtsonder | achter | K |
| 06 | -3.46 | 3.5 | 1.9 | Achter laag portret linksboven | achter | K |
| 07 | 3.5 | 0 | 0.8 | In de lege lijst | open | M |
| 08 | 2.3 | 9.9 | 1.0 | Tussen de kaarsen | open | K |
| 09 | 0 | -3.8 | 0.5 | Op bank 1 | open | M |
| 10 | 0 | 3.8 | 0.5 | Op bank 2 | open | M |
| 11 | 0.3 | -3.8 | 0.3 | Onder het kussen van bank 1 | onder | K |
| 12 | -0.3 | 3.8 | 0 | Onder bank 2 | onder | M |
| 13 | -3.1 | -10.5 | 0 | Hoek linksonder | open | G |
| 14 | 3.1 | -10.5 | 0.9 | Zuil met blad (NIEUW) | open | M |
| 15 | -3.1 | -9 | 0.6 | Lade van wandtafel (NIEUW) | in | K |
| 16 | -3.1 | -9 | 0.9 | Blad van wandtafel | open | M |
| 17 | 3.2 | -6 | 0 | Achter schuin staand schilderij (NIEUW) | achter | M |
| 18 | -3.2 | -3 | 1.1 | Vitrine met deurtje (NIEUW) | in | M |
| 19 | 3.2 | -2 | 0.5 | Kistje (NIEUW) | in | M |
| 20 | -3.2 | -1.5 | 0 | Naast de haldeur | open | M |
| 21 | 3.1 | 1.6 | 0 | Onder tafeltje (NIEUW) | onder | M |
| 22 | -3.2 | 2 | 1.3 | Vensterbankje | open | K |
| 23 | 3.2 | 5.8 | 0 | Voetstuk zonder beeld | open | G |
| 24 | -3.2 | 5 | 1.1 | Vitrine met deurtje (NIEUW) | in | M |
| 25 | 0 | 0 | 0 | Onder de loper in het midden (flap) | onder | K |
| 26 | 3.1 | 7.5 | 0.8 | Gueridon (NIEUW) | open | M |
| 27 | -3.1 | 8.5 | 0 | Achter opgerold tapijt (NIEUW) | achter | M |
| 28 | 3.2 | 10.5 | 0 | Hoek rechtsboven | open | G |
| 29 | -1 | 10.8 | 0 | Naast de Next-deur | open | M |
| 30 | -1 | -11 | 0 | Onder de mat bij de Previous-deur | onder | K |


# Chair room (open, 8 stukken)

## Kort
Zaal 13 bij 15 m. Vloer stijgt vanaf z -2,6 met 0,8 m naar een raam bovenaan. Deuren onderaan. Ruim 200 stoelen, een slingerpad, stapels stoelen, een schone stoel in een schijnwerper.

## Sfeer
Een theater vol lege plaatsen dat op jou wacht. Kijk je weg, dan zijn de stoelen gedraaid. Hout kraakt ergens waar je niet kijkt.

## Textures, licht en geluid
- Dof donker hout, gescheurde biezen en vaal fluweel; dik stof met sleepsporen.
- Kale lamp aan lang snoer, harde schijnwerper op de schone stoel, de rest diepe schaduw.
- Kraken, schuiven; tegen een stoel botsen is hoorbaar (6 m).

## Binnenkomen
Altijd onderaan; je kijkt de helling op.

## Zo speelt het
- Doolhof van stoelen: traag van het pad af, veel dekking.
- Stoelen draaien alleen buiten beeld (bestaand).
- **Iedereen kan elke losse stoel omkantelen** met 1 klik [TEAM]; dat maakt geluid (5 m) en toont wat eronder ligt.
- Koorden mogen blijven hangen als decor; aantrekken maakt geluid.

## Schuilplekken
| # | x | z | Plek | Wie |
|---|---|---|---|---|
| S1 | -5.8 | -2 | Grote kast (NIEUW) | iedereen |
| S2 | 5.8 | 2 | Grote kast (NIEUW) | iedereen |
| S3 | -4 | -3 | Onder stoelenrij links | Driver |
| S4 | 4 | 3 | Onder stoelenrij rechts | Driver |
| S5 | 2.4 | -1.5 | Tussen lage stapel en muur | Nerd |
| S6 | -1.5 | 7 | Achter het gordijn | iedereen |

## 30 spawnplekken (ideeën)
| # | x | z | hoogte m | Plek | Type | Max maat |
|---|---|---|---|---|---|---|
| 01 | 2.61 | -2.93 | 0 | Onder een stoel bij zoekplek 1 | onder | K |
| 02 | -2.8 | 1.65 | 0.5 | Op een zitting bij zoekplek 2 | open | M |
| 03 | 2.56 | 4.94 | 0.6 | Onder een stoel bij zoekplek 3 | onder | M |
| 04 | -0.61 | 5.53 | 1.3 | Op een zitting bij het raam | open | M |
| 05 | 0.5 | 0.9 | 1.0 | Op de schone stoel | open | M |
| 06 | 2.4 | -1.5 | 0 | Achter de lage stapel | achter | M |
| 07 | -1.5 | 6.95 | 0.8 | Op het kleine stoeltje achter het gordijn | open | M |
| 08 | 0.06 | -3.56 | 0 | Onder de stoel bij koord 1 | onder | K |
| 09 | -3.13 | -0.29 | 0 | Onder de stoel bij koord 2 | onder | K |
| 10 | 0.08 | 4.26 | 0.5 | Onder de stoel bij koord 3 | onder | K |
| 11 | -5.8 | -4.5 | 0 | Hoek linksonder | open | G |
| 12 | 5.8 | -4.5 | 0 | Hoek rechtsonder | open | G |
| 13 | -5 | -1 | 0 | Onder stoelen links | onder | M |
| 14 | 5 | -0.5 | 0 | Onder stoelen rechts | onder | M |
| 15 | -6 | 0.5 | 1.2 | Vensterbankje links | open | K |
| 16 | 6 | 0 | 0 | Achter hoge stapel | achter | M |
| 17 | -4.5 | 2.8 | 0.7 | Op een zitting | open | M |
| 18 | 4.2 | 1.2 | 0.2 | Onder omgevallen stoel | onder | M |
| 19 | -2 | 3 | 0.5 | Onder een zitkussen | onder | K |
| 20 | 3.2 | 5.8 | 0.9 | Tussen gestapelde stoelen | in | M |
| 21 | -5.5 | 4.5 | 0 | Voet van hoge stapel | achter | G |
| 22 | 5.5 | 4.5 | 1.0 | Kistje op een stapel (NIEUW) | in | K |
| 23 | -4 | 6 | 0 | Schuine hoek linksboven | open | G |
| 24 | 4 | 6 | 0 | Schuine hoek rechtsboven | open | G |
| 25 | 0 | 7.2 | 1.5 | Vensterbank onder het raam | open | M |
| 26 | -1 | -5.5 | 0 | Luik in de vloer (NIEUW) | in | K |
| 27 | 1.5 | -6 | 0.5 | Lade van een kleine kast (NIEUW) | in | K |
| 28 | -3 | -6 | 0 | Kapstok met jaszakken (NIEUW) | in | K |
| 29 | 3.5 | -5 | 0 | Onder stoelen bij de zijdeur | onder | M |
| 30 | -1.8 | 1 | 0.5 | Achter een rugleuning | achter | K |


# Library (slot: magisch zegel, 30, 9 stukken)

## Kort
Achthoek van 17 m, galerij op 4,7 m, groot boek in het midden, trap in een boog achter het boek, ladder aan de wand rechtsonder, geheime kast linksonder met nis.

## Sfeer
Warm op het eerste gezicht, fout bij het tweede. Het grote boek schrijft mee. Boven lopen voetstappen waar niemand is.

## Textures, licht en geluid
- Donker eiken, gebarsten leren ruggen, vergeeld papier.
- Groene leeslampen, maanlicht door de koepel op het boek, galerij half donker.
- Bladzijden die omslaan, krakende trap (hoorbaar 6 m).

## Binnenkomen
Deur met gloeiende tekens zolang ze dicht is. Na openen blijven de tekens dof zichtbaar.

## Zo speelt het
- Twee verdiepingen: je kunt hem van boven bekijken.
- Trap: test dat je met elk personage vlot op en af kunt [TEAM bug].
- Boeken zijn geen loot; een boek kan maar 1 keer genomen worden per nacht [TEAM bug].
- De ladder duwt elke speler. De demon gebruikt de trap ook; zorg dat er boven schuilplekken zijn.

## Schuilplekken
| # | x | z | Plek | Wie |
|---|---|---|---|---|
| S1 | -7.32 | -6.82 | De nis achter de geheime kast | iedereen |
| S2 | 7 | 3 | Kast beneden (NIEUW) | iedereen |
| S3 | -6.5 | 3 | Spleet tussen twee boekenkasten | Nerd |
| S4 | 2.5 | -2 | Onder de leestafel | Driver |
| S5 | -2.5 | -2 | Onder de andere leestafel | Driver |
| S6 | 0 | -7.3 | Kast op de galerij (NIEUW) | iedereen |

## 30 spawnplekken (ideeën)
| # | x | z | hoogte m | Plek | Type | Max maat |
|---|---|---|---|---|---|---|
| 01 | 0 | 0 | 0 | Onder de lessenaar van het grote boek | onder | M |
| 02 | 6.47 | -4.77 | 1.35 | Trede van de ladder | open | K |
| 03 | 4.28 | -7.39 | 3.2 | Gat achter het losse boek (via ladder) | achter | K |
| 04 | -3.75 | 4.16 | 0 | Voet van de trap | open | M |
| 05 | -2 | 5.8 | 0 | Kastje onder de trap (NIEUW) | in | M |
| 06 | 4.6 | 5.16 | 4.7 | Boven aan de trap | open | M |
| 07 | 0 | -7 | 4.7 | Galerij boven de haldeur | open | M |
| 08 | -7.32 | -6.82 | 0.8 | Bureaublad in de nis | open | M |
| 09 | -7.1 | -6.6 | 0.6 | Bureaulade in de nis | in | K |
| 10 | -5.92 | -5.04 | 0 | Achter de kier | achter | M |
| 11 | 3.2 | 1.9 | 1.0 | In de wereldbol (klapt open) | in | K |
| 12 | 0 | 7.93 | 4.7 | Voet van de oude klok boven | open | G |
| 13 | 0.3 | 7.93 | 5.6 | In de oude klok | in | K |
| 14 | 2.5 | -2 | 0.8 | Op de leestafel rechts | open | M |
| 15 | -2.5 | -2 | 0.8 | Op de leestafel links | open | M |
| 16 | 2.5 | -2 | 0.6 | Lade van de leestafel rechts | in | K |
| 17 | -2.5 | -2 | 0 | Onder de leestafel links | onder | M |
| 18 | 7.8 | 0 | 1.2 | Boekenplank rechts, achter boeken | achter | K |
| 19 | -7.8 | 0 | 1.2 | Boekenplank links, achter boeken | achter | K |
| 20 | 6 | 6 | 0 | Hoek rechtsboven beneden | open | G |
| 21 | -6 | 6 | 0 | Hoek linksboven beneden | open | G |
| 22 | 7.5 | 3.5 | 0.5 | Onderkast met deurtje | in | M |
| 23 | -7.5 | 3.5 | 0.5 | Onderkast met deurtje | in | M |
| 24 | 0 | 7.8 | 0.5 | Onderkast achter de trap | in | M |
| 25 | 1.2 | 1 | 0 | Onder het ronde tapijt (NIEUW) | onder | K |
| 26 | 7.3 | 0 | 4.7 | Galerij rechts | open | M |
| 27 | -7.3 | 0 | 4.7 | Galerij links | open | M |
| 28 | -5 | 5 | 5.6 | Boekenplank boven | achter | K |
| 29 | 5.2 | -5.2 | 4.7 | Kist op de galerij (NIEUW) | in | M |
| 30 | -3 | -7.5 | 0 | Naast de haldeur | open | M |


# Bath house (slot: metaal, lasser, 70, 8 stukken)

## Kort
Ruimte 15 bij 11 m. Verzonken bad 8,4 bij 4,6 m, 1,5 m diep, trap links. Zes hokjes langs de bovenwand, kraan linksboven, ketel.

## Sfeer
Vochtig en ziek groen. Alles echoot. Achter een hokdeur staan schoenen van iemand die er niet is.

## Textures, licht en geluid
- Gebarsten groene tegels, bruine voegen, roest, kalk.
- Beslagen matte spiegels, koper met groene aanslag.
- Koud groen licht door het dakraam, een warme lantaarn, gloed van de ketel.
- Druppels, leidingen die kloppen; plassen zijn hoorbaar (6 m).

## Binnenkomen
Metaalplaten op de deur. Lassen duurt 4 s, maakt vonken en lawaai (12 m); de demon kan komen.

## Zo speelt het
- Water stijgt niet in deze test: bad staat leeg.
- Het bad is een val: diep, maar 1 trap eruit. Spelers kunnen er ook langs de rand uit klimmen.
- Hokjes zijn de beste en de meest voorspelbare schuilplek: de demon kijkt er eerder (1 op 3).

## Schuilplekken
| # | x | z | Plek | Wie |
|---|---|---|---|---|
| S1 | 3.05 | 4.9 | Laatste hokje | iedereen |
| S2 | -2.15 | 4.9 | Tweede hokje, naast de schoenen | iedereen |
| S3 | 0.9 | 4.9 | Derde hokje | iedereen |
| S4 | -6.8 | -4 | Linnenkast (NIEUW) | iedereen |
| S5 | 6.6 | 1 | Spleet tussen ketel en muur | Nerd |
| S6 | -4 | -4.2 | Onder de houten badbank (NIEUW) | Driver |

## 30 spawnplekken (ideeën)
| # | x | z | hoogte m | Plek | Type | Max maat |
|---|---|---|---|---|---|---|
| 01 | -6.9 | 2.55 | 0 | Onder het rode wiel | open | M |
| 02 | -7.2 | 1.99 | 1.2 | Gat naast het wiel | in | K |
| 03 | 6.73 | -4.23 | 2.3 | Plank in de hoek rechtsonder | open | K |
| 04 | 0 | -0.15 | -1.5 | Bodem van het bad | open | G |
| 05 | 4.0 | -0.15 | -0.7 | Richel onder de uren | open | K |
| 06 | 3.05 | 5.26 | 2.25 | Op de stortbak | open | K |
| 07 | 3.05 | 5.1 | 0 | Achter het toilet in het laatste hokje | achter | M |
| 08 | -2.15 | 4.5 | 0 | Tussen de schoenen in hokje 2 | open | K |
| 09 | -3.8 | 5.1 | 0.4 | In de stortbak van hokje 1 | in | K |
| 10 | -0.7 | 5.1 | 0 | Achter het toilet hokje 3 | achter | M |
| 11 | 1.7 | 0.95 | -1.0 | Op een stoel in het bad | open | M |
| 12 | -3.5 | -1.5 | -1.5 | Onder losse tegel in het bad | onder | K |
| 13 | 3 | 1.5 | -1.5 | Hoek van het bad | open | M |
| 14 | -2.5 | 1.8 | -1.5 | Onder een natte doek in het bad | onder | M |
| 15 | 0 | -2.6 | 0 | Badrand onderaan | open | M |
| 16 | -5 | 0 | 0 | Naast de badtrap | open | M |
| 17 | -6.8 | -4 | 1.2 | Linnenkast plank | in | M |
| 18 | -5.5 | -4.8 | 0.8 | Wastafel | open | M |
| 19 | -5.5 | -4.8 | 0.4 | Kastje onder de wastafel | in | M |
| 20 | -4 | -4.2 | 0 | Onder de badbank | onder | M |
| 21 | -3 | -4.8 | 0.5 | Wasmand met deksel (NIEUW) | in | M |
| 22 | 2 | -4.8 | 1.3 | Achter de beslagen spiegel | achter | K |
| 23 | 4 | -4.5 | 0 | Stapel handdoeken (NIEUW) | onder | M |
| 24 | 6.8 | -2 | 0 | Kist (NIEUW) | in | M |
| 25 | 6.8 | 2.5 | 0 | Naast de ketel | open | G |
| 26 | 6.6 | 4 | 0 | Hoek rechtsboven | open | G |
| 27 | -6.8 | 4.5 | 0 | Hoek linksboven | open | G |
| 28 | -6 | 3.8 | 0.3 | Emmer (NIEUW) | in | K |
| 29 | 5 | -4.8 | 0 | Achter de leidingen | achter | K |
| 30 | 0 | -4.6 | 0 | Onder het badmatje | onder | K |


# Dining hall (slot: planken, koevoet, 120, 10 stukken)

## Kort
Grote zaal langs de z-as (deur z -16, ronde nis achteraan). Tafel 18 m bij 2,4 m, blad op 1 m, 8 stoelen per kant, kroonluchter, dressoir links, 10 harnassen, 4 vuurkorven.

## Sfeer
Het feestmaal is nooit opgeruimd. Alles ruikt naar rot. Aan het hoofd staat zijn lege stoel en je verwacht dat hij erin zit. De rijkste en gevaarlijkste kamer.

## Textures, licht en geluid
- Dak als omgekeerd schip, zwarte balken. Ingang duidelijk en cool, niet overdreven [TEAM]: grote donkere dubbele deur, 2 vuurkorven, 2 harnassen.
- Vlekkerig linnen, dof zilver, gestold kaarsvet.
- Rood vuurlicht langs de wanden, koud maanlicht achter de stoel.
- Stemmengeroezemoes staat uit; vliegen, houtgekraak, vallend bestek (8 m).

## Binnenkomen
Planken wegbreken duurt 5 s en is hoorbaar (12 m).

## Zo speelt het
- Onder de tafel door sluipen (Driver gebukt; anderen via de zijkanten).
- **Iedereen kan stoelen kantelen** [TEAM].
- Deksels openen met 1 klik, maakt een tik (4 m).
- Oude dinerpuzzel en scènes staan uit.

## Schuilplekken
| # | x | z | Plek | Wie |
|---|---|---|---|---|
| S1 | -8 | -6 | Grote kast (NIEUW) | iedereen |
| S2 | 8 | 8 | Grote kast (NIEUW) | iedereen |
| S3 | 0 | -4 | Onder de tafel | Driver |
| S4 | 0 | 5 | Onder de tafel | Driver |
| S5 | -8.2 | 3 | Spleet naast het dressoir | Nerd |
| S6 | 8 | -10 | Achter een gordijn (NIEUW) | iedereen |
| S7 | 0 | 13 | Achter de grote stoel in de nis | iedereen |

## 30 spawnplekken (ideeën)
| # | x | z | hoogte m | Plek | Type | Max maat |
|---|---|---|---|---|---|---|
| 01 | -1.72 | -0.08 | 0 | Onder stoel 6 | onder | K |
| 02 | 1.72 | -0.08 | 1.05 | Bord op plaats 7 | open | K |
| 03 | 0 | -3.3 | 1.05 | Onder deksel 1 | in | M |
| 04 | 0 | -0.5 | 1.05 | Onder deksel 2 | in | M |
| 05 | 0 | 2.5 | 1.05 | Onder deksel 3 | in | M |
| 06 | 0 | 5.3 | 1.05 | Onder deksel 4 | in | M |
| 07 | 0 | 8.55 | 1.05 | Naast het snurkende deksel | open | M |
| 08 | 0 | -8.35 | 1.05 | Uiteinde van de tafel | open | M |
| 09 | 0 | -6 | 1.05 | Midden op de tafel | open | M |
| 10 | -0.6 | 7 | 1.05 | Op de tafel achteraan | open | M |
| 11 | 0 | 11.2 | 0.5 | Op de stoel van de gastheer | open | M |
| 12 | 0 | 11.2 | 0 | Onder de stoel van de gastheer | onder | M |
| 13 | -1.72 | 4.22 | 0 | Onder stoel 10 | onder | M |
| 14 | 1.72 | 8.53 | 0 | Onder stoel 15 | onder | M |
| 15 | 0 | -2 | 0 | Onder het midden van de tafel | onder | M |
| 16 | 0 | 3 | 0 | Onder de tafel achteraan | onder | K |
| 17 | -8.05 | 1 | 1.0 | Blad van het dressoir | open | M |
| 18 | -8.05 | 1 | 0.5 | Deur van het dressoir | in | M |
| 19 | -8.05 | 1.4 | 0.8 | Lade van het dressoir | in | K |
| 20 | -8.2 | -1 | 0 | Achter het dressoir | achter | M |
| 21 | -8 | -12 | 0 | Voet van een harnas links | open | M |
| 22 | 8 | -12 | 0 | Achter een harnas rechts | achter | M |
| 23 | -8 | 9 | 1.6 | Schild van een harnas | achter | K |
| 24 | 8 | 3 | 0 | Bij een vuurkorf | open | M |
| 25 | 8 | -3 | 0.9 | Buffettafel (NIEUW) | open | M |
| 26 | 8 | -3 | 0 | Onder de buffettafel | onder | M |
| 27 | -6 | 13 | 0 | Nis links | open | G |
| 28 | 6 | 13 | 0 | Nis rechts | open | G |
| 29 | -8 | 13 | 0.5 | Kist met deksel (NIEUW) | in | M |
| 30 | 3 | -15 | 0 | Naast de ingangsdeur | open | G |
