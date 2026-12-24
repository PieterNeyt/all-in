# Is het leuk? De eerste vijf nachten

Voor de makers, 24-12. Dit komt uit de code in `Merged` (13.12 uur), de cijfers van `balance` en de beelden van `fourthplay`. **Er heeft nog geen mens gespeeld.** Wat hier over gevoel staat, is mijn oordeel als ontwerper en geen meting.

## Kort
- **De basis klopt.** Eén helder doel, een klok, een vijand die erger wordt, stemmen op afstand. Dat is ook de kern van de spellen die werken.
- **Het grootste gevaar is herhaling.** Elke nacht begint hetzelfde en er is één soort gevaar. Alleen de volgorde van vijf kamers en de plek van de loot wisselen.
- **Het tweede gevaar is stil liggen.** Wie met vrienden vroeg gepakt wordt, ligt tot vier minuten in bed en kan alleen rondkijken en praten.
- **De beste momenten waren onzichtbaar.** Een vriend wordt gegrepen en niemand wist wie of waar. Dat is nu gebouwd, met nog twee kleine dingen.

## Drie vrienden, minuut voor minuut
Munten en kansen komen uit de simulatie van `balance`, met de prijzen van nu in `Merged`.

### Nacht 1
| Tijd | Wat er gebeurt | Oordeel |
|---|---|---|
| Vóór de nacht | Iemand zegt "We have to get out of here". Samen de sleutel zoeken op zes plekken | **Goed.** Iedereen leert klikken zonder uitleg |
| De blik | Hij staat 5 seconden in de hal en loopt weg | **Goed idee.** In het eerste beeld is hij wel klein: hij staat bijna 10 m ver. Het beeld zoomt daarna in |
| 0.00 tot 0.45 | Trap op, twee deuren. Hij jaagt nog niet | Goed om te leren, maar niemand weet dat het veilig is |
| 0.45 tot 2.00 | Laden open, pop en koffer mee. Hij zoekt nog zelden iemand op | **Kans op saai.** Wie hem niet tegenkomt, kent alleen de blik in de hal |
| 2.00 tot 4.00 | Hij komt vaker in de buurt en gaat sneller | **Hier begint het spel echt** |
| 4.00 tot 5.00 | Twaalf slagen, lampen uit, hij rent even snel als jij | **Sterk.** Dit is de minuut waarin vrienden roepen |
| Gepakt | 2 s schrik, dan slepen. Samen 8 s. De anderen hoorden een schreeuw | **Onduidelijk.** Wie? Waar? Wat kan ik doen? Nu opgelost |
| Thuis | Deur dicht, "The night is over" | **Vlak.** Geen woord over wie gepakt werd of wat het opbracht. Nu opgelost |

Volgens de simulatie ongeveer 41 munten na nacht 1.

### Nacht 2 tot 5
- **Nacht 2:** het zegel (30 munten) is al te betalen. Goed: meteen iets nieuws. De toeter (25) en de bezem (10) zijn het leukste speelgoed, maar kosten elk een van je drie vakken.
- **Nacht 3:** de bibliotheek is meestal open. De dynamiet ligt er voor 100. Wie alleen daarvoor spaart, is in ongeveer 4 nachten klaar en heeft de helft van het kasteel nooit gezien.
- **Nacht 4 en 5:** badhuis en eetzaal gaan open. Dat houdt het vers. Hij doet zelf niets nieuws meer: hij groeit elke nacht op dezelfde manier.
- In 68% van de nachten wordt met drie iemand gepakt, in 1% iedereen. **Dat is een goede verhouding:** vaak drama, zelden alles kwijt.

## Alleen
- **Nacht 1:** ongeveer 16 munten. Genoeg voor een zaklamp en een bezem, niet voor een kamer.
- **Nacht 2 en 3:** dezelfde drie kamers, niets nieuws. De bibliotheek komt pas rond **nacht 4**, het badhuis rond 7, de eetzaal rond 11. Hier haken mensen af.
- **Gepakt is meteen het einde van de nacht**, in 36% van de nachten. Gemiddeld ben je 10 munten aan loot kwijt. Dat is hard maar eerlijk, als je weet waarom. Dat stond er niet. Nu wel.
- Alleen is het enger en veel minder grappig. Dat is normaal voor dit soort spel. Ik zou het niet als grootste publiek zien.

## Wat ontbreekt er waar?
| | |
|---|---|
| **Saai** | De eerste twee minuten. Nacht 2 en 3 alleen. Vastliggen |
| **Onduidelijk** | Wie hij heeft en waar. Waarom een nacht goed of slecht was |
| **Oneerlijk** | Na het uur haalt alleen nog 15% de kamer. Dat is de keuze van het plan, maar een nieuwe speler moet de slagen dan wel snappen |
| **Elke nacht gelijk** | Begin, route naar boven, 45 s rust, vijf soorten loot in de meeste kamers, één gedrag |

| Moment om te lachen of te gillen | Wat er nog mist |
|---|---|
| Een vriend wordt weggesleept | Wie en waar. **Gebouwd** |
| Iemand belt aan de balie, en hij komt | De vrienden hoorden de bel niet. **Gebouwd** |
| Met een gouden stoel door de deur, terwijl hij komt | Niets. Vooral laten zo |
| Een vriend slaan met de bezem | Hij wankelt, en het maakt lawaai. Werkt al |
| Vast in bed liggen en roepen | Niemand hoort je, want stemmen dragen niet ver. Zie 8 |
| De voordeur vliegt open | Hij komt niet, en daarna is er alleen zwart. Zie 5 en 10 |

## De tien verbeteringen, beste eerst
Volgorde: effect per uur werk. De uren zijn mijn schatting. **[TEAM]** = eerst beslissen.

| # | Wat | Wat de speler merkt | Code | Kost |
|---|---|---|---|---|
| 1 | **Wie heeft hij?** GEBOUWD | "He has THE NERD in the chair room! A horn or a broom makes him let go." Je rent erheen of je laat hem liggen. Beide zijn grappig | `Hunter.HearTaking` | klaar |
| 2 | **Slot van de nacht.** GEBOUWD | Wie gepakt werd, wat de loot waard is, en na een vangst één les. "He hears you run from ten metres. Crouched, from one." | `NightWords`, `NightRules`, `Bags` | klaar |
| 3 | **De bel in de hal.** GEBOUWD | Iedereen hoort ze, ook ver weg. Je lokt hem weg voor een vriend, of je doet het om te pesten | `Bell`, `Night` | klaar |
| 4 | **Prijzen per speler. [TEAM]** | Alleen is er al in nacht 3 een nieuwe kamer in plaats van nacht 4, en de eetzaal in nacht 5 in plaats van 11 | `balance/FIXES.md` ligt klaar | 0,5 uur, plus de prijskaartjes opnieuw |
| 5 | **De knal roept hem.** Staat in het plan, werkt nog niet: in de eerste 45 s negeert hij elk geluid | De voordeur openen wordt een vlucht en geen wandeling | nieuwe kleine functie in `HunterRules`, geroepen door `GreatDoor` | 1 uur |
| 6 | **Gerald reageert** | Hij heeft nu 5 losse zinnen en zegt er elke 22 tot 48 s een. Na een paar minuten ken je ze. Geef hem er 15 bij: na een vangst, na een lege nacht, bij het eerste zeldzame stuk | `gerald.json`, `Shop.Say`, stemmen opnieuw maken | 2 uur |
| 7 | **Elke nacht één ding anders. [TEAM]** | Vanaf nacht 2 trekt het spel één kaart. Voorbeelden: in één kamer branden geen lampen, hij begint in de hal, één kamer heeft meer loot. Vrienden zeggen: "o nee, die nacht weer" | `NightState`, `LootSpawn`, `HunterRules.Begin`, `NightClock` | 5 uur voor drie kaarten |
| 8 | **Iets te doen in bed. [TEAM]** | Nu wacht je. Voorstel: je kunt jezelf losrukken. Dat duurt 45 s en maakt lawaai. Een vriend blijft veel sneller (3 s) | `NightTied`, `NightRules` | 3 uur |
| 9 | **Een zekere eerste ontmoeting. [TEAM]** | In nacht 1 loopt hij rond 1.15 een keer door de kamer waar jullie zijn, zonder te jagen. Je leert kruipen en schuilen zonder te verliezen | `HunterRules.Choose` | 2 uur, plus de simulatie opnieuw |
| 10 | **Een echt slot na de voordeur. [TEAM]** | Nu wordt het zwart en sta je in het menu. Eén blad is genoeg: hoeveel nachten, hoeveel munten, wie het vaakst gepakt werd | `GreatDoor.Leave`, `NightSave` | 3 uur |

**Mijn advies:** zet 1, 2 en 3 erin. Beslis 4 en 8 vandaag. Bouw 5 en 6. Speel dan met echte mensen, en kies pas daarna uit 7, 9 en 10. Als er maar één groot ding kan, neem 7: herhaling is de vaakst genoemde klacht in dit genre.

## Buiten deze lijst, maar belangrijker
- **Samen spelen moet lukken.** Zonder Unity Cloud is er geen code en moet iedereen Tailscale hebben (`firsttime/WALK.md`, punt B). Dat kan de avond stoppen voor ze begint.
- **Beelden per seconde.** In de beelden van `fourthplay` staat de teller tussen 19 en 66. Bij 20 voelt vluchten oneerlijk. Er wordt al aan gewerkt.

## Wat ik gebouwd heb
`FIXES.md`, 15 blokken, achteraan in `parts.txt`. Geen prijs, snelheid of tijd is veranderd. Er hoeft geen model, geluid of scène opnieuw.

- **Compileert:** 0 fouten, met alle delen uit `parts.txt` eronder.
- **Nagerekend buiten Unity:** wie gepakt en losgemaakt wordt, staat toch op het slotblad. De volgende nacht begint schoon. 6 van 6 proeven goed. Ze gaan alleen over `NightRules`, niet over de teksten, de melding en de bel.
- **Niet bewezen:** er is niets in Unity gedraaid, en niets op twee computers. Nog te bekijken: of de langste regel past, en of de bel ver weg hard genoeg klinkt.
- **Mijn keuzes:** de melding noemt ook de kamer. Dat haalt iets van het raden weg, maar in 8 seconden is er geen tijd om te zoeken. Wil het team het enger, haal dan alleen de kamer weg.
- Bij CONTINUE toont het slotblad ook de waarde van de loot in de kamer. Wie toen gepakt werd, wordt niet bewaard.

## Wat andere spellen leren
| Les | Bron | Voor ons |
|---|---|---|
| Een simpel doel, dat je samen haalt | [COGconnected over Lethal Company](https://cogconnected.com/feature/what-makes-lethal-company-so-good/) | Hebben we |
| Stemmen op afstand zijn "both hilarious and horrifying" | zelfde | Hebben we |
| Doodgaan is er ook leuk: wie dood is, praat verder met de andere doden | zelfde | **Missen we**, zie 8 |
| Spelers prijzen vooral samen spelen, dan de mix van humor en horror, dan de vele soorten vijanden | [Vaporlens, samenvatting van Steam-reviews](https://vaporlens.app/app/1966720/lethal_company) | Eén vijand, dus variatie moet van elders komen, zie 7 |
| De grootste klacht, ook daar: saai en herhaling (27 keer genoemd) | zelfde | Zie 7 |
| Verrassingen slijten snel. Na ongeveer 8 tot 10 uur is het nieuwe eraf. Een duidelijk eindpunt helpt, zoals in Peak | [ComicBook](https://comicbook.com/gaming/feature/multiplayer-co-op-games-have-gotten-out-of-hand-for-one-key-reason/) | De voordeur is ons eindpunt, zie 5 en 10 |
| Een verslag na elke ronde, met grappige titels zoals de speler die het meest rondkeek | [Dot Esports](https://dotesports.com/indies/news/lethal-companys-employee-notes-explained), alleen de samenvatting van de zoekmachine gelezen | Kleine versie gebouwd, zie 2 |
| Dragen en botsen met dure spullen is zelf al een grap | [PC Gamer over R.E.P.O.](https://www.pcgamer.com/games/horror/an-usd8-cooperative-horror-game-is-rocketing-up-steams-top-sellers-list-never-occurred-to-me-lethal-company-was-missing-physics-until-i-played-this), alleen de samenvatting gelezen | De grote stukken doen dit. Bewaren |
| Content Warning werkt doordat mensen een rol gaan spelen | [Aftermath](https://aftermath.site/content-warning-game-aftermath-hours-podcast/), alleen de samenvatting gelezen | Vier uitgesproken figuren helpen daarbij |

**Niet gevonden:** cijfers over het eerste halfuur, over terugbetalingen, of over waarom spelers precies stoppen. Over Phasmophobia vond ik niets bruikbaars over het begin van een ronde. Wat ik daarover schrijf, is dus mijn eigen oordeel.
