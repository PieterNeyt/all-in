# Het Bos, achter de Slokkop: regie, versie 2 (27-12-2026, met Pieter)

Vervangt B15 en de regels over betalen en terugkomen in B13. Beelden in `HotelAgents/all/Plan/beelden/`: `boom1.png` (de mens in de boom), `boom2.png` (de uil), `slokkop.png`. Enkel sfeer, eigen ontwerp. Pieter zei ja op 27-12 om 18:32.

## Beslist [TEAM]
- Eén keer in het hele spel, in 1 stuk, ongeveer 5 minuten. Niet later bijkomen, niet nog eens.
- De hele groep samen: de mond gaat pas dicht als iedereen erin staat. **Ze blijven heel de tijd samen, nooit opgesplitst.**
- Veel enger: psychologische horror en vieze dingen.
- **Geen extra speler en geen nagemaakte stemmen.**
- De mens die in de boomstam gegroeid is, is het hoogtepunt.
- Wie te laat is bij de vlucht, wordt dood uitgespuugd.
- Het hart is het duurste stuk van het spel. Wie het draagt hoort het heel de nacht kloppen, en de demon hoort het ook.

- **Eng en realistisch [TEAM]:** driehoeken waar je van dichtbij kijkt, sparen waar niemand kijkt. Het ene nooit ten koste van het andere.

## Voorstel [CLAUDE]
- De klok van de nacht staat stil zolang ze binnen zijn.
- **Vergroeien:** elke speler ziet schors groeien op handen, nek en gezicht van zijn vrienden, nooit op zichzelf. Hoe dieper, hoe erger. Bij de mens in de boom ziet hij het ook op zijn eigen handen. Na de vlucht is het weg; wie dood uitgespuugd wordt, ligt er helemaal vergroeid bij.
- Alleen of met 2 en 3 moet het ook kunnen: evenveel wortels als spelers.

## Verloop, ongeveer 5 minuten
| Tijd | Wat |
|---|---|
| 0:00 | **De keel**, 25 s. Kruipen door nat vlees dat slikt, langs tanden, haar en half verteerde gasten. Eén opent zijn ogen |
| 0:25 | **Stilte**, 20 s. Een bos in de nacht. Je hoort niets, ook je eigen stappen niet. Dan ademt alles 1 keer. De maan is een oog, regen valt omhoog |
| 0:45 | **Het pad liegt**, 45 s. Rechtdoor, en 3 keer dezelfde boom: een schoen, een hand, iemand. De bomen zijn gasten: takken breken, bloeden en smeken |
| 1:30 | **Je eigen gat**, 30 s. Stammen met gaten in de vorm van mensen, 1 per speler naast elkaar, naam erboven. Samen erin, het wordt nauwer, samen eruit |
| 2:00 | **Vergroeien** begint. Schors op je vrienden; bij jezelf zie je niets. Alleen: je ziet het in de plassen |
| 2:00 | **De uil**, 30 s. 14 m gestapeld hout, vuur, kappen met hun rug naar jou, zang. Zijn kop draait helemaal rond |
| 2:30 | **De mens in de boom**, 90 s. Zie hieronder |
| 4:00 | **Vluchten**, 30 s. De uil staat op en opent brandende vleugels. Het bos vouwt dicht als papier. De kappen staan dichter, telkens als je omkijkt. Een toon blijft stijgen |
| 4:30 | **Thuis?**, 20 s. Wakker in de slaapkamer, alles normaal, maar de deur heeft geen klink en je vrienden staan met hun gezicht naar de muur. Dan pas spuugt hij iedereen echt uit |

## De mens in de boom
1. Van ver: een doorgezaagde reuzenboom, zo hoog als een huis, rode aders die uit het midden kloppen. Hij lijkt een beeld.
2. Dichterbij leeft hij. Armen en benen lopen over in hout, huid half schors. Hij ademt en alle bomen ademen mee: het bos is zijn lichaam.
3. Hij was de eerste gast. Hij smeekt: "Take it out. Please."
4. Uit zijn borst groeit 1 wortel per speler. Ze moeten er ALLEMAAL SAMEN en tegelijk aan trekken; laat er 1 los, dan kruipt alles terug. Hij gilt, en elke boom gilt mee.
5. Bij elke ruk lijkt hij meer op jou: elke speler ziet zijn eigen gezicht.
6. Eén neemt het hart, arm erin tot de elleboog. Hij grijpt je pols: "Now it needs another." Alles valt stil, midden in een noot.

Daarna blijft er iets hangen: soms staat later in het kasteel heel even een boom waar er geen hoort.

## Regels
- Betalen zoals nu: 20 + 15 munten waarde per speler, onthouden over de nachten. Barsten zijn de teller. Vol: hij gilt en de kaak zakt uit tot op de vloer.
- Hij gaat pas dicht als iedereen die nog leeft erin staat. Daarna is het voorbij, voor altijd: hij slaapt en gaat nooit meer open. Niet op de laatste dag.
- De klok van de nacht, demon en poetsvrouw staan stil zolang ze binnen zijn.
- Uit Chase: wie bij het einde niet in de mond is, ligt dood en vergroeid in de kamer van de Slokkop, volgens de gewone regels voor een dode. Is iedereen te laat, dan is dat zoals elke nacht waarin iedereen sterft. Het hart blijft bij wie het droeg.
- Wegvallen: het bos gaat door, met een wortel minder. Bewaren gebeurt niet binnen; wie stopt, staat na CONTINUE weer voor de open mond.

## Vorm
- Eigen plek ver van het kasteel in de scène van de nacht, volledig uit als er niemand binnen is. Het hele kasteel is dan uit.
- Rood, zwart en 1 warme bron: het vuur. Mist, geschilderde verte. Niets wit of vlak verlicht. Trage, zware beweging, nooit grappig of goedkoop.
- Videokaart van Pieter is ingebouwd (Intel Arc 140T): streef naar hoogstens 450.000 driehoeken in beeld, 3 lampen met schaduw, weinig doorzichtige lagen. Kwaliteit gaat naar wat je van dichtbij ziet.
- Camera blijft recht; `WoodsMoment.Calm` dempt vouwen, schudden en flitsen.
- Alles volgt uit `WoodsMoment`, dus elke computer ziet hetzelfde. Per speler: blik van maan en uil, schors, gezicht van de man, kappen, spiegelbeeld in plassen.

## Wie maakt wat
| Tak, map | Deel | Bestanden |
|---|---|---|
| `woods`, slokkop | kern: betalen, mond, stadia, netwerk, samen trekken, hart, dood, bewaren, opbouw | `Woods.cs`, `WoodsState.cs`, `WoodsRules.cs`, `Glutton*.cs`, `Assets/Editor/WoodsSetup.cs` |
| `woods-place`, items | grond, bomen, ringen, gastbomen, muur met gaten, plassen, regen, maan, mist, licht | `WoodsPlace*.cs`, `Assets/Editor/Models/WoodsLand*.cs`, `WoodsPlaceSetup.cs` |
| `woods-trunk`, nights | de mens in de boom, wortels, hart | `WoodsTrunk*.cs`, `Assets/Editor/Models/WoodsTrunk*.cs`, `WoodsTrunkSetup.cs` |
| `woods-owl`, mirror | uil, vuur, vleugels, kappen | `WoodsOwl*.cs`, `WoodsHoods*.cs`, `Assets/Editor/Models/WoodsOwl*.cs`, `WoodsOwlSetup.cs` |
| `woods-fold`, limit | keel (binnen en buiten), vergroeien, dichtvouwen, vonken, slaapkamer Thuis? | `WoodsThroat*.cs`, `WoodsBark*.cs`, `WoodsFold*.cs`, `WoodsHome*.cs`, `Assets/Shaders/Woods*.hlsl`, `WoodsFoldSetup.cs` |
| `woods-sound`, music | alle geluid en muziek | `WoodsSounds.cs`, `Assets/Editor/Sounds/WoodsSound.cs`, `WoodsSoundSetup.cs` |

Modellen komen uit een statische `All()`; elk deel uit `public static WoodsPart[] Add(Transform woods)` in zijn Setup. De kern roept die op. Gedeelde bestanden `WoodsMap`, `WoodsTimes`, `WoodsPart` wijzigt enkel de kern, en meldt dat.
