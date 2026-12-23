# All In: hoe het spel er nu voor staat

Stand van 23 december 2026. Dit is het startpunt om op verder te bouwen: wat het spel is, het verhaal, wat er al werkt en wat nog open ligt.
De exacte dialogen en scènes staan in `script.md`, de technische aanpak in `techniques.md`, de werkregels en commando's in `CLAUDE.md`.

**Status:** ✅ werkt en getest · 🔨 wordt nu gemaakt · 💡 voorstel, nog niet beslist · ⬜ nog niet begonnen

---

## 1. Het spel in het kort

Een psychologische horror-escapegame voor 2 tot 4 vrienden, met voicechat die zachter wordt naarmate je verder van elkaar staat. Je huurt voor negentien euro per nacht een kasteel. Je raakt er niet meer uit, tenzij je **je eigen lichaamsdelen vergokt**.

**De toon**
- Grappig en overdreven van vorm, maar echt eng van gevoel. Weinig schrikmomenten, veel twijfel: "stond die stoel daar daarnet ook?"
- Het kasteel is een **façade**. Op het eerste gezicht netjes en deftig, bij de tweede blik versleten en verkeerd.
- **Eigen idee van het kasteel:** het eet zijn gasten op. Dat zegt niemand, je ziet het: de loper is een tong, de gewelven zijn ribben, de spijlen lijken op tanden, de klok is een oog.
- Niet bloederig. Verloren lichaamsdelen zijn proper, vreemd en grappig.

**Vaste afspraken**
- Alles in het spel is in het Engels. Geen AI-stemmen: de personages brabbelen, de ondertitels zeggen wat ze bedoelen.
- Alle modellen maken we zelf, met een eigen bouwdoos in code. Eenvoudige, stevige vormen.
- Puzzels zijn echte puzzels, niet enkel codes zoeken.
- Spelers die er niet zijn, worden door de computer gespeeld.

---

## 2. De personages

| Wie | Karakter | Ooghoogte |
|---|---|---|
| **The big one** (chauffeur) | Rustig, denkt aan eten. **Dit ben jij** in de huidige versie | 1,40 m |
| **The IT nerd** | Ziet overal een valstrik en heeft gelijk. Laat zijn koffer nooit los | 1,76 m |
| **The tiny tourist** | Fotografeert alles, merkt vreemde dingen op en vindt ze leuk | 1,25 m |
| **The gym bro** | Gaat overal voor. Gokt later altijd all in | 1,57 m |
| **The host** | Beleefd, geel, te veel tanden, knippert nooit. Zegt in de film enkel "Welcome, welcome! You are exactly on time." en "Dinner is at midnight." | 1,90 m |
| **Gerald** | De enige reviewer: "So fun! I never left!" Een toerist die uit andere stukken is samengenaaid, met parasols als vleugels | |

**Bewaren voor later:** dat Gerald rondvliegt, is een onthulling verderop in het spel. In de film staat hij enkel op de review.

---

## 3. Het verhaal

1. **De rit** ✅ Vier vrienden rijden in de herfst naar een spotgoedkoop kasteel. Eén review, vijf sterren.
2. **De aankomst** ✅ Het hek valt achter hen dicht. De host wacht hen op, "exactly on time", terwijl niemand een uur had doorgegeven. De lampen en kaarsen vallen even uit. Diner is om middernacht.
3. **Naar binnen** ✅ Koffers uit, één voor één de trap op. De host gaat als laatste, zwaait en de deuren gaan dicht.
4. **De hal** 🔨 Vanaf hier speel je zelf. De deur gaat niet meer open en binnen is alles groter dan het kasteel van buiten kan zijn.
5. **Middernacht in de hal** 🔨 De grote klok slaat twaalf keer en bij elke slag gaan er lampen uit. De klok draait om, en op de achterkant zit het gezicht.
6. **De slaapkamer** ⬜ Er is maar één bed. De groep gokt wie waar slaapt: in bed, op de vloer, naast het verstopte toilet of onder het bed.
7. **Het gas** ⬜ Groen en paars gas, je ogen vallen dicht en het geluid zakt weg.
8. **De bezoeker** ⬜ Iedereen hoort voetstappen. Alleen wie onder het bed ligt, ziet de voeten en even het gezicht. De bezoeker is de host in hetzelfde uniform.
9. **Wakker worden** ⬜ Nog te beslissen.

> **Let op, dit botst:** in het oude script sloeg het middernacht in de slaapkamer. Nu gebeurt dat in de hal.
> 💡 Voorstel: middernacht is in de hal, want dan is het "diner". De kleine klok in de slaapkamer lacht om **drie uur**. Zo versterken de twee klokken elkaar.

---

## 4. Wat er al is

### De openingsfilm ✅
- 73,7 seconden, 14 shots, met muziek, geluid en ondertitels. Elk shot is een apart bestand en kan los opnieuw opgenomen worden.
- **Al verbeterd, maar nog niet opnieuw opgenomen:** de kaarsen flikkeren mee met de lampen, de glitch in de vloer achter de deur is weg, en door de open deuren zie je straks de echte hal.

### Van film naar spel ✅
- `Start.unity` speelt de film en laadt intussen de hal. Overslaan doe je door spatie een seconde ingedrukt te houden.
- In `Hall.unity` begin je in het donker met de deur die dichtslaat. Daarna komt het beeld op en krijg je de besturing.

### Besturing
| Toets | Doet | Status |
|---|---|---|
| ZQSD of pijltjes, muis | lopen en kijken | ✅ |
| Shift | rennen | ✅ |
| Ctrl of C | bukken | Ctrl ✅, C 🔨 |
| Spatie | springen | 🔨 |
| E of klik | gebruiken | gebouwd, nog niet getest |
| Escape | muis vrijgeven | gebouwd, nog niet getest |

Voetstappen klinken anders op steen dan op hout.

### De hal
- **Maten:** 26 bij 27 meter en 14 meter hoog, met een brede trap, een bordes en een galerij rondom. ✅
- **Nieuw uiterlijk** in dezelfde steen als de buitenkant, met een roulettewiel vol lichaamsdelen in de vloer. 🔨
- **Achter de trap** een gewelfde nis met goktafel, prijzenkast en kelderluik. 🔨
- **Meubels**, vier portretten, kroonluchter, spinnenwebben, kaarsen en een spin. Gemaakt, de nieuwste versie staat nog niet in de scène. 🔨
- **Deuren** links, rechts en boven zijn op slot. Daar komen de volgende kamers achter.

### Kleine dingen die niet kloppen (gebouwd, nog niet in het spel nagekeken)
- De ogen van de portretten volgen je, behalve als je er recht naar kijkt.
- De host staat bij het begin op de galerij. Kijk je even en dan weg, dan is die verdwenen.
- Stoelen draaien langzaam naar de voordeur, maar enkel als niemand kijkt.
- De staande klok loopt achteruit als je niet kijkt.
- Er kraakt af en toe iets achter je.

### Nu in de maak 🔨
Licht dat weerkaatst, betere materialen, vrienden die ademen en je volgen, een eigen zichtbaar lichaam en de grote klok.

---

## 5. Gokken met je lichaam 💡

De kern van het spel. De gevolgen moeten **speelbaar** blijven: vervelend en eng, nooit frustrerend.

| Kwijt | Gevolg | Status |
|---|---|---|
| **Tong** | Je microfoon wordt gemompel: moeilijk te verstaan, niet stil | beslist |
| **Oog** | Eén helft van je beeld is wazig, niet zwart | beslist |
| **Oor** | Eén kant klinkt dof, met af en toe gefluister | voorstel |
| **Hand** | Je kunt maar één ding vasthouden en je lamp trilt | voorstel |

**Tekstkeuzes:** iedereen kiest zelf een antwoord en ziet waar de anderen over twijfelen. Bij gelijke stand beslist de dobbelsteen. Je keuze verandert de reactie en de inzet, niet het hele verhaal.

---

## 6. Eerste level: "Check-in" 💡

Ongeveer vijf minuten in de hal, en het leert je alles wat je nodig hebt.

1. De deur zit dicht. De host vraagt jullie namen: de eerste tekstkeuze.
2. Jullie zoeken de kamersleutel. De volgorde hangt aan een schilderij links, de bellen hangen rechts, te ver om elkaar te horen. Iemand moet het doorgeven.
3. De waarborg: jullie vergokken samen één vinger aan de goktafel.
4. Middernacht. Het licht valt uit, de klok draait om, en jullie vluchten naar de slaapkamer.

**Computerspelers** volgen, houden iets vast als je het vraagt en gokken dom. Ze lossen nooit een puzzel voor je op.

---

## 7. Samen spelen ⬜

- **Plan:** één speler host, vrienden komen erbij met een code. Voicechat loopt via Vivox.
- **Kosten:** gratis zolang je onder de limieten blijft, en dat is ruim genoeg om met vrienden te testen.
- **Wat jij moet doen:** een Unity Cloud-project aanmaken en Vivox aanzetten. De stappen staan in `Drafts/Hall/multiplayer.md`.
- **💡 Idee:** het kasteel onthoudt wat je vrienden zeggen en speelt het later af vanuit een lege gang. Dat mag enkel als die persoon vooraf ja zegt, en het wordt nooit bewaard.
- **💡 Idee:** iedereen ziet iets anders. "Jullie zagen dat toch ook?"

---

## 8. Nog te beslissen

1. Klopt het voorstel van middernacht in de hal en drie uur in de slaapkamer?
2. Waarom gok je: omdat het moet, of om sterker te worden?
3. Wie krijgt welk personage als je samen speelt?
4. Waar word je wakker, en wat zie je als eerste?
5. Is er dan al iemand een lichaamsdeel kwijt?
6. Wat gebeurt er als niemand onder het bed slaapt?
7. Mogen de pakketten voor samen spelen geïnstalleerd worden?

---

## 9. Volgorde van bouwen 💡

1. De hal afwerken en de film opnieuw opnemen.
2. Samen in de hal kunnen rondlopen met een code, daarna voicechat.
3. Tekstkeuzes en de eerste gok aan de goktafel.
4. "Check-in" van begin tot eind speelbaar.
5. De slaapkamer.

---

## 10. Waar staat wat

| Wat | Waar |
|---|---|
| Verhaal en dialogen | `script.md` |
| Timing en tekst van de film | `Assets/Scripts/Plan.cs` |
| Speler, aankomst, enge details | `Assets/Scripts/Player.cs`, `Arrive.cs`, `Unease.cs` |
| Opbouw van de hal-scène | `Assets/Editor/HallScene.cs` |
| Modellen | `Assets/Editor/Models/` |
| Geluiden | `Assets/Editor/Sounds/` |
| Werk dat nog in het spel moet | `Drafts/Hall/` |
| Scènes | `Start` (film), `Hall` (spel), `Arrival` (filmset), `Lineup` (modellen bekijken) |

**Spelen:** open `Assets/Scenes/Start.unity` en druk op Play, of open `Hall.unity` om meteen in de hal te beginnen.
