# Uitbrengen op Steam: wat het kost en vraagt (24-12-2026)
Alles is vandaag opgezocht. **Gok** betekent: onze inschatting, geen bron.

## Kort
- Zeker te betalen: **100 dollar**, één keer per spel. De rest kan gratis.
- Van aanmelden tot verkopen duurt het minstens een kleine maand. De winkelpagina moet er veel langer staan.
- **Eerst de naam**: "All In" bestaat al op Steam. Zie NAME.md.
- **Spelen via internet: neem Steam.** Unity Relay verbiedt voicechat, en praten is de kern van ons spel.
- De Next Fest van februari 2027 is geschrapt. **Mik op 14 tot 21 juni 2027. Aanmelden kan tot 25 april.**
- Reken niet op een hit. De mediaan op de laatste Next Fest was 60 wishlists in een week.

## 1. Geld
| Wat | Prijs | Bron |
|---|---|---|
| Steam Direct | 100 dollar per spel. Niet terug te vragen, wel verrekend na 1.000 dollar omzet | [Valve](https://partner.steamgames.com/doc/gettingstarted/appfee) |
| Demo | eigen App ID, Valve noemt geen kosten | [Valve](https://partner.steamgames.com/doc/store/application/demos) |
| Playtest | gratis | [Valve](https://partner.steamgames.com/doc/features/playtest) |
| Deel van Steam | 30%, en 25% boven 10 miljoen dollar (tarief uit 2018, geen nieuwere bron gevonden) | [Fortune](https://fortune.com/2018/12/01/steam-valve-developer-revenue-agreement/) |
| Unity Personal | gratis onder 200.000 dollar inkomsten. Daarboven Pro: 2.310 dollar per jaar per persoon | [Unity](https://unity.com/products/pricing-updates) |
| Lettertype van de titel | gratis, Open Font License | `Assets/Resources/Fonts/Title license.txt` |

**Rekenvoorbeeld (gok over de prijs):** 7,99 euro in België. Min 21% btw is 6,60. Min 30% voor Steam is **4,62 euro per spel**. Korting, terugbetaling, bankkosten en eigen belasting gaan daar nog af.
Ter vergelijking op Steam in België: [R.E.P.O.](https://store.steampowered.com/app/3241660/REPO/) 9,49, [Lethal Company](https://store.steampowered.com/app/1966720/Lethal_Company/) 9,75 en [Content Warning](https://store.steampowered.com/app/2881650/) 7,49 euro.

## 2. Papieren
- **Wie tekent?** Eén persoon of één firma. Echte naam, identiteitscontrole en een bankrekening op dezelfde naam ([Valve](https://partner.steamgames.com/doc/gettingstarted/onboarding)). Al het geld komt bij die ene toe. Schrijf vooraf samen op wie wat krijgt en wie het spel bezit.
- **Leeftijd.** Valve noemt op die pagina's geen minimumleeftijd. Op fora staan 16 en 18 door elkaar. In België sluit je contracten in principe zelf vanaf 18 ([Testaankoop](https://www.test-aankoop.be/familie-prive/consumentenrechten/dossier/rechten-van-jongeren)). Advies: laat iemand van 18 of ouder tekenen. Is niemand 18, vraag het eerst aan Steam Support.
- **Amerikaanse belasting.** Je vult het formulier W-8BEN in met je rijksregisternummer als buitenlands fiscaal nummer (dat laatste is een gok). Zonder verdrag houdt Valve 30% in op Amerikaanse inkomsten ([Valve](https://partner.steamgames.com/doc/finance/taxfaq)). Tussen België en de VS worden royalty's in principe alleen in het thuisland belast ([Amerikaanse Senaat over het verdrag](https://www.govinfo.gov/content/pkg/CRPT-110erpt2/html/CRPT-110erpt2.htm)). Dat zou 0% zijn. Doe dit goed vóór de eerste betaling: Valve geeft ingehouden geld niet terug.
- **Btw voor de kopers** int Valve en stort Valve door ([Valve](https://partner.steamgames.com/doc/finance/taxfaq)).
- **Belgische belasting.** Inkomsten moet je aangeven. Voor kleine ondernemingen is er een btw-vrijstelling tot 25.000 euro omzet in 2026 en 26.000 euro in 2027 ([SBB](https://www.sbb.be/nl/node/4627)). Of jullie zelfstandige in bijberoep moeten worden, of het inkomsten uit auteursrecht zijn en of die vrijstelling hier past, weten we **niet**. Eén gesprek met een boekhouder vóór de verkoop is de moeite. Prijs onbekend.
- **AI.** Vertellen is verplicht. De tekst staat in STEAMPAGE.md. Hoe sterk auteursrecht op AI-werk is, is onzeker. Niet onderzocht.
- **GitHub.** De repo is openbaar en het spel staat er gratis. Beslis vóór de winkelpagina of dat zo blijft. Een licentiebestand vonden we niet in de hoofdmap.

## 3. Spelen via internet zonder Tailscale
Wij gebruiken Netcode for GameObjects met Unity Transport. Onze eigen voicechat loopt daar ook door (`TalkNet.cs`).

| Weg | Prijs | Goed | Slecht |
|---|---|---|---|
| **Steam Datagram Relay** | gratis voor Steam-ontwikkelaars, zei Valve in 2019 ([MCV](https://www.mcvuk.com/steams-networking-sockets-apis-give-developers-free-access-to-faster-and-more-secure-connections/)) | vrienden uitnodigen via Steam, geen code, [relay standaard aan](https://partner.steamgames.com/doc/features/multiplayer/networking) | alleen met Steam; andere transportlaag. Die is [van de gemeenschap](https://github.com/Unity-Technologies/multiplayer-community-contributions) en noemt onze versie van Netcode niet |
| **Unity Relay en Lobby** | gratis tot gemiddeld 50 spelers tegelijk, daarna 0,16 dollar per speler per maand. Data: 3 GiB per speler gratis, daarna 0,09 dollar per GiB in Europa ([Unity](https://unity.com/products/gaming-services/pricing)) | past nu al bij onze code, werkt met een code en zonder Steam | **[voicechat mag er niet over](https://docs.unity.com/en-us/mps-sdk/networking/fair-usage)** |
| Unity Vivox, voor de stem naast Relay | gratis tot 5.000 spelers tegelijk ([Unity](https://unity.com/products/gaming-services/pricing)) | bestaat al, met afstand | een tweede systeem voor iets wat we al hebben; onze demon moet blijven meeluisteren |
| Epic Online Services | gratis volgens [Epic](https://onlineservices.epicgames.com/news/epic-online-services-launches-two-new-free-services), voor elke winkel | ook buiten Steam | extra pakket en een account bij Epic |
| Photon Fusion | gratis tot 100 spelers tegelijk, daarna vanaf 125 dollar per maand voor 500 ([Photon](https://ai.photonengine.com/pricing.md)) | bekend | al ons netwerkwerk opnieuw |

**Advies**
1. Nu, voor vrienden: Unity Relay met een code en bellen via Discord. Dat ligt klaar in `Drafts/Round12/online`.
2. Voor Steam: Steam-relay met onze eigen stem erover. Of Valve grenzen stelt aan spraak vonden we niet. Eerst een kleine proef: twee huizen, één uur, met stem. Lukt de transportlaag niet, dan is Relay met Vivox plan B.
3. Zet "Online Co-op" pas op de pagina als dit werkt.

## 4. Volgorde
De datums volgen uit Next Fest juni. **De weken werk zijn een gok.**

| Wanneer | Wat | Klaar als |
|---|---|---|
| Januari 2027 | De nacht leuk en heel maken. Tien avonden met echte mensen van buiten de groep | ze vragen zelf om nog een nacht |
| Januari | Naam kiezen. Afspraken op papier. Boekhouder | iedereen heeft getekend |
| Begin februari | Steam Direct: betalen, bank, belasting. Controle duurt tot 30 dagen | er is een App ID |
| Februari | Proef met Steam-relay en stem | één uur zonder wegvallen |
| Begin maart | Pagina indienen, minstens 7 werkdagen vooraf. Prent, 5 beelden, korte trailer, AI-tekst | "binnenkort" staat online |
| Maart en april | Steam Playtest met vreemden. Oude computers meten | systeemeisen zijn gemeten |
| **25 april** | **Laatste dag aanmelden voor Next Fest** | aangemeld |
| **10 mei** | Demo en pagina ter controle, voor de persvoorproef | goedgekeurd |
| 24 mei | Laatste dag voor alle andere controles | goedgekeurd |
| 3 juni | Persvoorproef. Demo naar kleine streamers | demo staat live |
| **14 tot 21 juni** | **Next Fest** | elke dag fouten herstellen |
| Juli of later | Uitbrengen, of eerst Early Access | zie hieronder |

Bronnen: [Next Fest juni 2027](https://partner.steamgames.com/doc/marketing/upcoming_events/nextfest/june_2027), [aanmelden](https://partner.steamgames.com/steamdirect), [pagina "binnenkort"](https://partner.steamgames.com/doc/store/coming_soon), [controle](https://partner.steamgames.com/doc/store/review_process).

**Harde regels van Steam**
- 21 dagen tussen betalen en uitbrengen, bij je eerste spellen.
- De pagina staat minstens 2 weken op "binnenkort". Controle duurt 1 tot 5 dagen, zegt Valve. Reken op meer: volgens [de pers](https://godisageek.com/2026/12/steam-next-fest-cancelled-february-2027/) is er een achterstand, en is februari daarom [geschrapt](https://partner.steamgames.com/doc/marketing/upcoming_events/nextfest/feb_2027).
- Elk spel mag **één keer** meedoen aan Next Fest, en alleen vóór het uitkomt ([Valve](https://partner.steamgames.com/doc/marketing/upcoming_events/nextfest)). Is de demo in april niet goed, wacht dan op oktober.
- Early Access moet meteen echt speelbaar zijn. Beloof geen datums of onderdelen ([Valve](https://partner.steamgames.com/doc/store/earlyaccess)).

**De demo:** twee nachten, drie kamers, alle vier de vrienden, dezelfde stem. Stop net na de eerste keer dat hij een volledige demon is. De demo mag één keer een mail sturen naar iedereen met het spel op de wishlist, binnen 2 weken ([Valve](https://partner.steamgames.com/doc/store/application/demos)).

## 5. Wat werkte bij anderen
Dit zijn de winnaars. De duizenden die niemand zag, staan er niet bij.

| Spel | Wat er gebeurde | Les |
|---|---|---|
| **Lethal Company** (oktober 2023) | Eén maker, zijn 20ste spel. Piek van 611 spelers op dag één, 43.268 drie weken later. Geschat 10 miljoen verkocht ([Push to Talk](https://www.pushtotalk.gg/p/how-lethal-company-sold-10-million-copies)) | Het groeide door vrienden en filmpjes, niet door de start |
| **Content Warning** (april 2024) | 24 uur gratis: 6,2 miljoen mensen. Daarna 1 miljoen verkocht in twee weken, voor 8 dollar ([Game Developer](https://www.gamedeveloper.com/business/content-warning-sells-1-million-copies-following-launch-giveaway)) | Hele groepen tegelijk binnen. De maker had wel al bekende spellen |
| **R.E.P.O.** (februari 2025) | Early Access. Klein team, vorige spel nam zes jaar en verkocht matig ([PC Gamer](https://www.pcgamer.com/games/horror/lets-just-fail-quickly-this-time-semiwork-took-a-big-risk-on-repo-after-its-first-game-took-6-years-to-make-and-didnt-sell-very-well)). Meer dan 230.000 spelers tegelijk ([80.lv](https://80.lv/articles/this-indie-co-op-horror-goes-viral-seeing-over-230k-concurrent-players)) | Zware spullen samen dragen is grappig om te zien. Dat hebben wij ook |
| **PEAK** (2025) | Begon als game jam van een maand. 2 miljoen in 9 dagen ([PC Gamer](https://www.pcgamer.com/games/adventure/peak-has-now-sold-2-million-copies-in-just-9-days-as-the-devs-reveal-whats-next-for-this-co-op-climbing-game-lets-talk-about-what-were-cooking)), later 11 miljoen ([GamesRadar](https://www.gamesradar.com/au/games/co-op/after-a-few-months-of-work-led-to-11-million-copies-sold-on-steam-peak-devs-embrace-what-many-companies-refuse-to-learn-were-not-going-to-continually-have-a-graph-go-up/)) | Klein, goedkoop en samen is genoeg |

Hoeveel van die verkopen door één streamer kwamen, vonden we nergens. Ook hun wishlists vóór de start vonden we niet.

**Next Fest in cijfers**
- Oktober 2026: 7.319 demo's, 67% meer dan in juni. Mediaan **60** wishlists in 7 dagen, bij de beste 10% was dat 2.756. Bij de meest gespeelde demo's zaten veel co-opspellen voor vrienden ([GameDiscoverCo](https://gamedevreports.substack.com/p/gamediscoverco-results-of-the-october)).
- Februari 2026: ruim 3.500 demo's, mediaan misschien 200 wishlists ([GameDiscoverCo](https://newsletter.gamediscover.co/p/who-won-february-2026s-steam-next)).
- Richtgetal voor de start: spellen die 10.000 tot 249.000 dollar opbrachten, hadden rond 8.000 wishlists. Een goede demo wordt daar 18 minuten gespeeld ([How To Market A Game](https://howtomarketagame.com/benchmarks/)).

**Gok voor ons:** zonder filmpje dat rondgaat halen we 50 tot 500 wishlists op Next Fest. Dat is een paar honderd euro, geen loon. Doe het dus omdat het leuk is.

**Streamers, wat we zouden doen (gok)**
- Niet de grootsten. Vijftig kleine kanalen die al met vier vrienden horror spelen.
- Stuur vier sleutels tegelijk, een filmpje van 15 seconden en één zin.
- Maak elke week één kort filmpje van een echte avond: skelet door de deur, demon achter de stoel.
- Zorg dat hun vrienden binnen een minuut meedoen. Daarom gaat de relay vóór de reclame.

## 6. Eerst beslissen
1. **Welke naam?** Advies: Haul Inn. Zonder naam kan er geen pagina zijn.
2. Wie tekent, en hoe delen jullie?
3. Juni of oktober? Advies: beslis op 10 april. Vragen vreemden dan zelf om nog een nacht, dan juni.
