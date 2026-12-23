# De keuze, de gok en het inchecken

Stand 23 december 2026. Gebouwd als concept, nog niet in de scène en nog niet op het scherm bekeken.

## De keuze (`Choice.cs`)
- De host stelt een vraag met 2 tot 4 antwoorden. Iedereen kiest zelf, met 1 tot 4, de muis of pijltjes en Enter.
- Je ziet de namen van de anderen bij het antwoord waar ze over twijfelen (met `?`) of dat ze kozen. Kiezen is definitief.
- Is de tijd om, dan telt het antwoord waar je bij stond. Stond je nergens, dan stem je niet mee.
- De meeste stemmen winnen. Bij gelijke stand rolt de dobbelsteen; bij elk antwoord staat op welke ogen het wint.
- Computer: de nerd kiest het voorzichtigste, de toerist het grappigste, de bro het stoutste, de dikke volgt de anderen.

## De gok: de stenen mond (`Gamble.cs`)
**In één zin:** laat je vinger in de mond of trek hem terug: bijt de mond, dan verliest wie bleef een kaars, bijt hij niet, dan verliest wie terugtrok er een.
- Iedereen beslist tegelijk en in het geheim, in hoogstens 15 seconden. Niets doen is blijven.
- De kans op een beet is 1 op 6 en stijgt elke beurt met één. Na een beet begint ze opnieuw.
- Elke beurt fluistert de mond de waarheid tegen één speler. Iedereen ziet wie, enkel die speler weet wat. Liegen mag.
- Zonder microfoon kan die speler ook "It bites." of "It sleeps." laten zeggen met een toets.
- Iedereen heeft drie kaarsen, met twee spelers twee. Wie eerst op nul staat, verliest de vinger; bij meer dan één beslist de dobbelsteen.
- Niemand ligt er ooit uit: het spel stopt zodra er een verliezer is, en die speelt verder zonder vinger.

**Waarom dit spel:** het is durven zoals in Incan Gold: iedereen beslist tegelijk, dus niemand wacht en de bro kan altijd all in gaan zonder de beurt van een ander af te pakken.
Eén speler weet de waarheid en moet ze vertellen of liegen, dus het echte spel zit in de voicechat. Skull is officieel pas vanaf 3 spelers.

**Computer:** de bro blijft altijd en zegt altijd dat de mond slaapt. De nerd zegt de waarheid en gelooft je tot je één keer gelogen hebt. De toerist doet maar wat.

**Getest met 1.000 gesimuleerde spellen per opstelling:**
- Vier computerspelers: mediaan 103 s, 7 beurten. Verliezer: bro 42%, toerist 28%, nerd 21%, de dikke 9%.
- Vier gesimuleerde mensen of computers door elkaar: mediaan 83 tot 149 s. Twee mensen: mediaan 132 s, maar 1 op 20 duurt langer dan 4,5 minuten.
- Liegen loont: wie altijd liegt, verliest zelf 3%, en de nerd dan 48%.
- Bekend zwak punt: met enkel jou en de bro verliest de bro in ongeveer 9 op 10 spellen.

## Het inchecken (`CheckIn.cs`)
Bel, namen in het gastenboek (de eerste keuze), uitnodiging, wachten tot je aan de tafel bent, de mond, dank u.

## Nog een voorstel
- De mond als eerste gok, de kaarsen, de tijden en alle Engelse tekst.
- Er is precies één verliezer. Wat een vinger kwijt zijn doet, is nog niet beslist (voorstel: je lamp trilt licht).
- De keuze verandert nu enkel de reactie van de host; `BookAnswer` onthoudt ze voor later.
